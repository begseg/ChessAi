import { forwardRef, useCallback, useEffect, useImperativeHandle, useRef, useState } from "react";
import { useAppSelector } from "../../app/hooks";
import { useFeedback } from "../../components/FeedbackDialog";
import { acceptRealtimeEvent } from "../realtime/realtimeEvent";
import { apiClient } from "../../infrastructure/http/apiClient";
import { createAuthenticatedHubConnection } from "../../infrastructure/realtime/realtimeClient";
import { acquireClassroomRecordingMedia, releaseClassroomRecordingMedia, type ClassroomRecordingMedia, type ClassroomRecordingMediaError } from "./classroomRecordingMedia";

type Recording = {
  id: string;
  classroomSessionId: string;
  status: "Recording" | "Completed" | "Aborted";
  fragmentCount: number;
  totalBytes: number;
  manifestChecksum: string | null;
  startedAtUtc: string;
  completedAtUtc: string | null;
  expiresAtUtc: string;
};

export type ClassroomRecordingCaptureState = {
  status: "idle" | "preparing" | "recording" | "pending";
  displayAudio: boolean | null;
  microphoneAudio: boolean | null;
};

type Props = {
  sessionId: string;
  classroomIsOpen: boolean;
  conferenceScreenSharing?: boolean;
  controllerOnly?: boolean;
  onCaptureStateChange?: (state: ClassroomRecordingCaptureState) => void;
};

export type ClassroomRecordingPanelHandle = {
  requestCapture: () => Promise<"started" | "skipped" | "failed">;
  finishCapture: () => Promise<"completed" | "aborted" | "none" | "failed">;
};

type CaptureFinishResult = "completed" | "aborted" | "retained" | "none" | "failed";
type RecordingAction = { id: string; kind: "preview" | "download" } | null;

const size = (bytes: number) =>
  bytes < 1024 * 1024
    ? `${Math.ceil(bytes / 1024)} KB`
    : `${(bytes / (1024 * 1024)).toFixed(1)} MB`;

const recordingFileName = (contentDisposition: unknown, fallback: string) => {
  if (typeof contentDisposition !== "string") return fallback;
  const encoded = /filename\*=UTF-8''([^;]+)/i.exec(contentDisposition)?.[1];
  if (encoded) {
    try { return decodeURIComponent(encoded); } catch { return fallback; }
  }
  return /filename="?([^";]+)"?/i.exec(contentDisposition)?.[1] ?? fallback;
};

const responseHeader = (headers: unknown, name: string) => {
  if (!headers || typeof headers !== "object") return undefined;
  const candidate = headers as Record<string, unknown> & { get?: (headerName: string) => unknown };
  return candidate[name] ?? candidate[name.toLowerCase()] ?? candidate.get?.(name);
};

const captureStartFailure = (error: unknown) => {
  const captureStage = (error as ClassroomRecordingMediaError | null)?.captureStage;
  const name = error instanceof Error ? error.name : "";
  if (name === "NotAllowedError" || name === "SecurityError") {
    return captureStage === "microphone"
      ? ["Permiso de micrófono no concedido", "La pantalla se liberó y no se creó ninguna grabación. Autoriza el micrófono y vuelve a intentarlo; la clase puede continuar sin captura."] as const
      : ["Permiso de pantalla no concedido", "No se creó ninguna grabación. Selecciona la pantalla completa, activa el audio compartido y vuelve a intentarlo; la clase puede continuar sin captura."] as const;
  }
  if (name === "NotFoundError") {
    return ["Fuente de captura no disponible", "No se encontró una pantalla o fuente de audio compatible. Conecta o habilita una fuente y vuelve a intentarlo."] as const;
  }
  if (name === "NotReadableError" || name === "AbortError") {
    return ["Captura interrumpida", "El navegador no pudo abrir la fuente compartida. Cierra otras capturas y vuelve a solicitar los permisos."] as const;
  }
  return ["No se inició la captura", "Debes aprobar compartir pantalla y audio, y el aula debe seguir abierta."] as const;
};

const transientUploadFailure = (error: unknown) => {
  if (!error || typeof error !== "object" || !("response" in error)) return true;
  const response = error.response;
  if (!response || typeof response !== "object" || !("status" in response) || typeof response.status !== "number") return true;
  return response.status === 408 || response.status === 429 || response.status >= 500;
};

const retryUpload = async <T,>(upload: () => Promise<T>): Promise<T> => {
  for (let attempt = 0; attempt < 3; attempt += 1) {
    try {
      return await upload();
    } catch (error) {
      if (!transientUploadFailure(error) || attempt === 2) throw error;
      await new Promise<void>((resolve) => window.setTimeout(resolve, (attempt + 1) * 250));
    }
  }
  throw new Error("Recording fragment retry budget exhausted.");
};

export const ClassroomRecordingPanel = forwardRef<ClassroomRecordingPanelHandle, Props>(function ClassroomRecordingPanel({ sessionId, classroomIsOpen, conferenceScreenSharing = false, controllerOnly = false, onCaptureStateChange }, ref) {
  const accessToken = useAppSelector((state) => state.auth.accessToken);
  const feedback = useFeedback();
  const [recordings, setRecordings] = useState<Recording[]>([]);
  const [capturing, setCapturing] = useState(false);
  const [preparingCapture, setPreparingCapture] = useState(false);
  const [captureAudio, setCaptureAudio] = useState<{ display: boolean; microphone: boolean } | null>(null);
  const [preview, setPreview] = useState<{ id: string; url: string } | null>(null);
  const [recordingAction, setRecordingAction] = useState<RecordingAction>(null);
  const recordingActionPending = useRef(false);
  const recorder = useRef<MediaRecorder | null>(null);
  const captureMedia = useRef<ClassroomRecordingMedia | null>(null);
  const captureStartPending = useRef(false);
  const captureStartGeneration = useRef(0);
  const recordingId = useRef<string | null>(null);
  const retainedRecording = useRef<Recording | null>(null);
  const sequence = useRef(0);
  const fragments = useRef(0);
  const uploadQueue = useRef<Promise<void>>(Promise.resolve());
  const uploadFailed = useRef(false);
  const forceAbortOnFailure = useRef(false);
  const finalizationTask = useRef<Promise<CaptureFinishResult> | null>(null);
  const seenRealtimeEvents = useRef(new Set<string>());
  const previewUrl = useRef<string | null>(null);
  const onCaptureStateChangeRef = useRef(onCaptureStateChange);
  const durableActiveRecording = recordings.find((item) => item.status === "Recording");
  const captureStatus: ClassroomRecordingCaptureState["status"] = preparingCapture ? "preparing" : capturing ? "recording" : durableActiveRecording ? "pending" : "idle";

  useEffect(() => { onCaptureStateChangeRef.current = onCaptureStateChange; }, [onCaptureStateChange]);

  useEffect(() => {
    onCaptureStateChangeRef.current?.({
      status: captureStatus,
      displayAudio: captureAudio?.display ?? null,
      microphoneAudio: captureAudio?.microphone ?? null,
    });
  }, [captureAudio?.display, captureAudio?.microphone, captureStatus]);

  const load = useCallback(async () => {
    const response = await apiClient.get<Recording[]>(`/classrooms/${sessionId}/recordings`);
    setRecordings(response.data);
  }, [sessionId]);

  useEffect(() => {
    void load().catch(() => setRecordings([]));
    return () => {
      if (recorder.current?.state !== "inactive") recorder.current?.stop();
      void releaseClassroomRecordingMedia(captureMedia.current);
      if (previewUrl.current) URL.revokeObjectURL(previewUrl.current);
    };
  }, [load]);

  useEffect(() => {
    if (!accessToken) return;
    const connection = createAuthenticatedHubConnection("/hubs/classrooms", () => accessToken);
    const join = () => connection.invoke("JoinRecording", sessionId);
    const refresh = () => apiClient.get<Recording[]>(`/classrooms/${sessionId}/recordings`).then((response) => setRecordings(response.data)).catch(() => undefined);
    connection.on("classroom.recording.updated", (event: unknown) => {
      const recording = acceptRealtimeEvent<Recording>(event, "classroom.recording.updated", seenRealtimeEvents.current);
      if (!recording || recording.classroomSessionId !== sessionId) return;
      setRecordings((current) => current.some((item) => item.id === recording.id)
        ? current.map((item) => item.id === recording.id ? recording : item)
        : [recording, ...current]);
    });
    connection.onreconnected(() => { void join().then(refresh).catch(() => undefined); });
    void connection.start().then(join).catch(() => undefined);
    return () => { connection.off("classroom.recording.updated"); void connection.stop(); };
  }, [accessToken, sessionId]);

  const releaseMedia = () => {
    const media = captureMedia.current;
    captureMedia.current = null;
    void releaseClassroomRecordingMedia(media);
    recorder.current = null;
    setCaptureAudio(null);
  };

  const finalize = async (): Promise<CaptureFinishResult> => {
    const currentId = recordingId.current;
    if (!currentId) return "none";
    let outcome: CaptureFinishResult = "failed";
    try {
      await uploadQueue.current;
      if (uploadFailed.current) {
        if (forceAbortOnFailure.current) {
          await apiClient.post(`/classrooms/${sessionId}/recordings/${currentId}/abort`);
          feedback.info("Captura cerrada con la clase", `La carga no pudo completarse; se conservaron ${fragments.current} fragmento(s) en el registro abortado y el aula puede finalizar de forma consistente.`);
          outcome = "aborted";
        } else {
          feedback.error(
            "Carga interrumpida",
            `Se conservaron ${fragments.current} fragmento(s) confirmados por el servidor. Reanuda la captura para continuar desde la siguiente secuencia sin duplicarlos.`,
          );
          retainedRecording.current = retainedRecording.current
            ? { ...retainedRecording.current, fragmentCount: fragments.current }
            : null;
          outcome = "retained";
        }
      } else if (fragments.current === 0) {
        await apiClient.post(`/classrooms/${sessionId}/recordings/${currentId}/abort`);
        feedback.error(
          "Captura no completada",
          "No se guardó una grabación reproducible. Revisa permisos, conexión y vuelve a intentarlo.",
        );
        outcome = "aborted";
      } else {
        await apiClient.post(`/classrooms/${sessionId}/recordings/${currentId}/complete`);
        feedback.success(
          "Captura completada",
          "Los fragmentos WebM se verificaron y quedaron disponibles para exportación autorizada.",
        );
        outcome = "completed";
      }
    } catch {
      try {
        await apiClient.post(`/classrooms/${sessionId}/recordings/${currentId}/abort`);
        outcome = "aborted";
        feedback.error(
          "Captura cerrada sin completar",
          "La grabación se marcó como abortada para evitar una exportación incompleta.",
        );
      } catch {
        outcome = "failed";
        feedback.error(
          "No se pudo cerrar la captura",
          "El servidor no confirmó ni la finalización ni el aborto de la grabación. Vuelve a intentar antes de abandonar el aula.",
        );
      }
    } finally {
      recordingId.current = null;
      if (outcome !== "retained" && outcome !== "failed") retainedRecording.current = null;
      forceAbortOnFailure.current = false;
      releaseMedia();
      setCapturing(false);
      void load().catch(() => undefined);
    }
    return outcome;
  };

  const beginFinalization = () => {
    if (finalizationTask.current) return finalizationTask.current;
    const task = finalize().finally(() => {
      if (finalizationTask.current === task) finalizationTask.current = null;
    });
    finalizationTask.current = task;
    return task;
  };

  const start = async (sessionJustOpened = false): Promise<"started" | "skipped" | "failed"> => {
    if (captureStartPending.current || capturing) return "skipped";
    if (!classroomIsOpen && !sessionJustOpened) {
      feedback.info("Aula todavía cerrada", "Abre la sesión antes de solicitar compartir pantalla y audio.");
      return "failed";
    }
    if (!navigator.mediaDevices?.getDisplayMedia || !navigator.mediaDevices?.getUserMedia || !window.MediaRecorder || !window.MediaStream) {
      feedback.error("Captura no disponible", "Este navegador no ofrece las API necesarias para grabar pantalla, audio compartido y micrófono en WebM.");
      return "failed";
    }
    captureStartPending.current = true;
    const startGeneration = ++captureStartGeneration.current;
    setPreparingCapture(true);
    let startedRecordingId: string | null = null;
    try {
      const accepted = await feedback.confirm(
        "Se iniciará la grabación",
        "El navegador solicitará dos permisos. Selecciona Pantalla completa y activa Compartir audio; después autoriza el micrófono. La grabación sólo se crea cuando ambos permisos terminan correctamente.",
        { confirmLabel: "Solicitar permisos", cancelLabel: "Continuar sin grabar" },
      );
      if (!accepted) return "skipped";
      if (startGeneration !== captureStartGeneration.current) return "skipped";
      const media = await acquireClassroomRecordingMedia();
      if (startGeneration !== captureStartGeneration.current) {
        await releaseClassroomRecordingMedia(media);
        return "skipped";
      }
      captureMedia.current = media;
      setCaptureAudio({ display: media.includesDisplayAudio, microphone: media.includesMicrophoneAudio });
      if (!media.includesDisplayAudio) {
        feedback.info("Audio compartido no seleccionado", "La captura continuará con la voz del micrófono. Para incluir el sonido del sistema, finaliza y vuelve a seleccionar Compartir audio.");
      }
      const stream = media.stream;
      const mimeType = ["video/webm;codecs=vp9,opus", "video/webm;codecs=vp8,opus", "video/webm"].find((value) => MediaRecorder.isTypeSupported(value));
      const mediaRecorder = mimeType ? new MediaRecorder(stream, { mimeType }) : new MediaRecorder(stream);
      const started = await apiClient.post<Recording>(`/classrooms/${sessionId}/recordings`);
      startedRecordingId = started.data.id;
      if (startGeneration !== captureStartGeneration.current) {
        await apiClient.post(`/classrooms/${sessionId}/recordings/${started.data.id}/abort`).catch(() => undefined);
        releaseMedia();
        return "skipped";
      }
      recordingId.current = started.data.id;
      retainedRecording.current = started.data;
      sequence.current = started.data.fragmentCount;
      fragments.current = started.data.fragmentCount;
      uploadFailed.current = false;
      uploadQueue.current = Promise.resolve();
      recorder.current = mediaRecorder;
      mediaRecorder.ondataavailable = ({ data }) => {
        if (!data.size || !recordingId.current) return;
        const currentSequence = sequence.current++;
        uploadQueue.current = uploadQueue.current
          .then(async () => {
            if (uploadFailed.current) return;
            const confirmed = await retryUpload(() => apiClient.put<Recording>(
              `/classrooms/${sessionId}/recordings/${recordingId.current}/fragments/${currentSequence}`,
              data,
              { headers: { "Content-Type": data.type || "video/webm" } },
            ));
            fragments.current = typeof confirmed.data.fragmentCount === "number"
              ? confirmed.data.fragmentCount
              : Math.max(fragments.current, currentSequence + 1);
            retainedRecording.current = confirmed.data;
          })
          .catch(() => {
            uploadFailed.current = true;
            if (mediaRecorder.state !== "inactive") mediaRecorder.stop();
          });
      };
      mediaRecorder.onstop = () => void beginFinalization();
      media.displayStream.getVideoTracks().forEach((track) => track.addEventListener("ended", () => {
        if (mediaRecorder.state !== "inactive") mediaRecorder.stop();
      }));
      mediaRecorder.start(5000);
      setCapturing(true);
      feedback.info(started.data.fragmentCount > 0 ? "Captura reanudada" : "Captura iniciada", started.data.fragmentCount > 0 ? `Se retomó la secuencia durable desde el fragmento ${started.data.fragmentCount + 1}.` : "Se graba la pantalla compartida en fragmentos WebM de cinco segundos.");
      return "started";
    } catch (error) {
      if (startedRecordingId) {
        await apiClient.post(`/classrooms/${sessionId}/recordings/${startedRecordingId}/abort`).catch(() => undefined);
      }
      recordingId.current = null;
      retainedRecording.current = null;
      releaseMedia();
      const [title, message] = captureStartFailure(error);
      feedback.error(title, message);
      return "failed";
    } finally {
      captureStartPending.current = false;
      setPreparingCapture(false);
    }
  };

  const stop = () => {
    if (recorder.current?.state === "recording") recorder.current.stop();
  };

  const settleDurableRecording = async (active: Recording): Promise<"completed" | "aborted" | "failed"> => {
    try {
      if (active.fragmentCount > 0) {
        await apiClient.post(`/classrooms/${sessionId}/recordings/${active.id}/complete`);
        retainedRecording.current = null;
        feedback.success("Captura completada", "Los fragmentos confirmados quedaron cerrados antes de terminar el aula.");
        return "completed";
      }
      await apiClient.post(`/classrooms/${sessionId}/recordings/${active.id}/abort`);
      retainedRecording.current = null;
      feedback.info("Captura vacía descartada", "El registro sin fragmentos se abortó antes de terminar el aula.");
      return "aborted";
    } catch {
      try {
        await apiClient.post(`/classrooms/${sessionId}/recordings/${active.id}/abort`);
        retainedRecording.current = null;
        feedback.error("Captura cerrada sin completar", "Los fragmentos no pudieron completarse y el registro se marcó como abortado.");
        return "aborted";
      } catch {
        feedback.error("No se pudo cerrar la captura", "El servidor no confirmó el cierre de la grabación. Vuelve a intentar la finalización del aula.");
        return "failed";
      }
    } finally {
      void load().catch(() => undefined);
    }
  };

  const finishCapture = async (): Promise<"completed" | "aborted" | "none" | "failed"> => {
    captureStartGeneration.current += 1;
    forceAbortOnFailure.current = true;
    const activeRecorder = recorder.current;
    if (activeRecorder?.state === "recording") {
      const completion = new Promise<CaptureFinishResult>((resolve) => {
        const previousOnStop = activeRecorder.onstop;
        activeRecorder.onstop = (event) => {
          previousOnStop?.call(activeRecorder, event);
          const pending = finalizationTask.current;
          if (pending) void pending.then(resolve);
          else resolve("failed");
        };
      });
      activeRecorder.stop();
      const result = await completion;
      return result === "retained" ? "failed" : result;
    }
    if (finalizationTask.current) {
      const result = await finalizationTask.current;
      return result === "retained" ? "failed" : result;
    }
    const pendingDurableRecording = retainedRecording.current ?? durableActiveRecording;
    if (pendingDurableRecording) return settleDurableRecording(pendingDurableRecording);
    forceAbortOnFailure.current = false;
    return "none";
  };

  useImperativeHandle(ref, () => ({
    requestCapture: () => start(true),
    finishCapture,
  }));

  useEffect(() => {
    if (!classroomIsOpen) void finishCapture();
  }, [classroomIsOpen]);

  const fetchRecording = async (item: Recording) => {
    const response = await apiClient.get<Blob>(`/classrooms/${sessionId}/recordings/${item.id}/download`, { responseType: "blob" });
    const received = response.data;
    if (!(received instanceof Blob) || received.size === 0) throw new Error("empty-recording");
    const blob = received.type === "video/webm" ? received : new Blob([received], { type: "video/webm" });
    const fallback = `aula-${sessionId.slice(0, 8)}-${item.startedAtUtc.replace(/[^0-9]/g, "").slice(0, 12)}.webm`;
    return {
      blob,
      fileName: recordingFileName(responseHeader(response.headers, "content-disposition"), fallback),
    };
  };

  const download = async (item: Recording) => {
    if (recordingActionPending.current) return;
    recordingActionPending.current = true;
    setRecordingAction({ id: item.id, kind: "download" });
    try {
      const recording = await fetchRecording(item);
      const url = URL.createObjectURL(recording.blob);
      const anchor = document.createElement("a");
      anchor.style.display = "none";
      anchor.href = url;
      anchor.download = recording.fileName;
      document.body.appendChild(anchor);
      anchor.click();
      window.setTimeout(() => {
        anchor.remove();
        URL.revokeObjectURL(url);
      }, 100);
    } catch {
      feedback.error("No se pudo exportar", "La captura debe estar completa y seguir dentro de su retención local.");
    } finally {
      recordingActionPending.current = false;
      setRecordingAction(null);
    }
  };

  const previewRecording = async (item: Recording) => {
    if (recordingActionPending.current) return;
    recordingActionPending.current = true;
    setRecordingAction({ id: item.id, kind: "preview" });
    try {
      const recording = await fetchRecording(item);
      if (previewUrl.current) URL.revokeObjectURL(previewUrl.current);
      const url = URL.createObjectURL(recording.blob);
      previewUrl.current = url;
      setPreview({ id: item.id, url });
    } catch {
      feedback.error("No se pudo previsualizar", "La captura debe estar completa, verificada y dentro de su retención local.");
    } finally {
      recordingActionPending.current = false;
      setRecordingAction(null);
    }
  };

  const closePreview = () => {
    if (previewUrl.current) URL.revokeObjectURL(previewUrl.current);
    previewUrl.current = null;
    setPreview(null);
  };

  const previewFailed = () => {
    closePreview();
    feedback.error("No se pudo reproducir", "El navegador no pudo decodificar esta captura WebM. Puedes exportarla para revisarla con un reproductor compatible.");
  };

  if (controllerOnly) return null;

  return (
    <section className="admin-panel">
      <h3>Captura WebM de la sesión</h3>
      <p>La grabación requiere consentimiento explícito para compartir la pantalla completa con su audio y autorizar por separado el micrófono. Los fragmentos se suben en orden y se validan antes de exportarse.</p>
      <ul className="classroom-recording-consent-list">
        <li>Pantalla completa: selecciona la pantalla, no una pestaña aislada.</li>
        <li>Audio del sistema: activa “Compartir audio” en el selector del navegador.</li>
        <li>Voz del docente: autoriza el micrófono en el segundo permiso.</li>
      </ul>
      {conferenceScreenSharing && <p className="status-copy classroom-capture-sharing-note" role="status">La presentación Jitsi está activa. Para incluirla en la grabación, inicia o reanuda la captura y selecciona esa misma pantalla o ventana en el permiso independiente del navegador.</p>}
      {durableActiveRecording && !capturing && <p className="status-copy" role="status">Hay una captura pendiente con {durableActiveRecording.fragmentCount} fragmento(s). Reanúdala para volver a autorizar la pantalla y continuar desde la siguiente secuencia.</p>}
      <div className="catalog-actions">
        <button type="button" className="button button-green" onClick={() => void start(false)} disabled={capturing || preparingCapture || !classroomIsOpen}>
          {preparingCapture ? "Solicitando permisos…" : durableActiveRecording && !capturing ? "Reanudar captura" : "Iniciar captura"}
        </button>
        <button type="button" className="button button-ghost" onClick={stop} disabled={!capturing}>
          Finalizar captura
        </button>
      </div>
      {capturing && captureAudio && <p className="status-copy" role="status">Grabando pantalla completa · Audio del sistema: {captureAudio.display ? "incluido" : "no compartido"} · Micrófono: {captureAudio.microphone ? "incluido" : "no disponible"}</p>}
      <div className="catalog-list">
        {recordings.length === 0 ? <p>Aún no hay capturas de esta aula.</p> : recordings.map((item) => {
          const retained = new Date(item.expiresAtUtc).getTime() > Date.now();
          return <article key={item.id}>
            <b>{retained ? item.status.toUpperCase() : "RETENCIÓN VENCIDA"}</b>
            <strong>{item.fragmentCount} fragmentos · {size(item.totalBytes)}</strong>
            <small>Inicio: {new Date(item.startedAtUtc).toLocaleString()}</small>
            <small>Retención local hasta: {new Date(item.expiresAtUtc).toLocaleDateString()}</small>
            {item.status === "Completed" && retained && <><small>Manifiesto verificado: {item.manifestChecksum ? `${item.manifestChecksum.slice(0, 12)}…` : "pendiente"}</small><div className="catalog-actions"><button type="button" className="button button-small button-ghost" disabled={recordingAction !== null} aria-busy={recordingAction?.id === item.id && recordingAction.kind === "preview"} onClick={() => void previewRecording(item)}>{recordingAction?.id === item.id && recordingAction.kind === "preview" ? "Preparando vista…" : "Previsualizar"}</button><button type="button" className="button button-small button-ghost" disabled={recordingAction !== null} aria-busy={recordingAction?.id === item.id && recordingAction.kind === "download"} onClick={() => void download(item)}>{recordingAction?.id === item.id && recordingAction.kind === "download" ? "Preparando descarga…" : "Exportar WebM"}</button></div></>}
            {!retained && <small>La política de retención venció. El archivo ya no está disponible para reproducción ni descarga.</small>}
          </article>;
        })}
      </div>
      {preview && <div className="record-detail classroom-recording-preview"><div className="meeting-heading"><div><strong>Previsualización autorizada</strong><p>Se reproduce temporalmente en este navegador; no crea una copia adicional en el sistema.</p></div><button type="button" className="button button-small button-ghost" onClick={closePreview}>Cerrar vista previa</button></div><video controls playsInline preload="metadata" src={preview.url} onError={previewFailed} aria-label={`Previsualización de grabación ${preview.id}`} /></div>}
    </section>
  );
});
