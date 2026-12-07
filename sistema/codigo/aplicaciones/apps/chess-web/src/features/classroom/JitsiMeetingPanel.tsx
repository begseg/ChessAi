import { forwardRef, useEffect, useImperativeHandle, useRef, useState } from "react";
import { FontAwesomeIcon } from "@fortawesome/react-fontawesome";
import { faCompress, faDisplay, faExpand, faMicrophone, faMicrophoneSlash, faSpinner, faStop, faVideo, faVideoSlash } from "@fortawesome/free-solid-svg-icons";
import { classroomMeetingUrl, type ClassroomMeetingAvailability } from "./classroomMeeting";

type JitsiApi = {
  dispose: () => void;
  addListener?: (event: string, handler: (payload?: Record<string, unknown>) => void) => void;
  executeCommand?: (command: string) => void;
  isAudioMuted?: () => Promise<boolean>;
  isVideoMuted?: () => Promise<boolean>;
};
type JitsiConstructor = new (domain: string, options: Record<string, unknown>) => JitsiApi;
type JitsiMeetingPanelProps = {
  session: ClassroomMeetingAvailability;
  displayName?: string;
  role?: "trainer" | "student";
  microphoneAuthorized?: boolean;
  handRaised?: boolean;
  onRaiseHand?: () => void;
  onMicrophoneStateChanged?: (enabled: boolean) => void;
  onScreenSharingStateChanged?: (enabled: boolean) => void;
  expanded?: boolean;
  onExpandedChange?: (expanded: boolean) => void;
  allowInactiveMeeting?: boolean;
  onConnected?: () => void;
  onClose?: () => void;
};

export type JitsiMeetingPanelHandle = {
  toggleMicrophone: () => boolean;
};

export const JitsiMeetingPanel = forwardRef<JitsiMeetingPanelHandle, JitsiMeetingPanelProps>(function JitsiMeetingPanel({ session, displayName, role = "trainer", microphoneAuthorized = false, handRaised = false, onRaiseHand, onMicrophoneStateChanged, onScreenSharingStateChanged, expanded = false, onExpandedChange, allowInactiveMeeting = false, onConnected, onClose }, ref) {
  const mountRef = useRef<HTMLDivElement>(null);
  const apiRef = useRef<JitsiApi | undefined>(undefined);
  const conferenceJoinedRef = useRef(false);
  const leavingRef = useRef(false);
  const closeRef = useRef(onClose);
  const microphoneStateRef = useRef(onMicrophoneStateChanged);
  const screenSharingStateRef = useRef(onScreenSharingStateChanged);
  const connectedRef = useRef(onConnected);
  const audioSyncTimerRef = useRef<number | undefined>(undefined);
  const videoSyncTimerRef = useRef<number | undefined>(undefined);
  const screenSharingTimerRef = useRef<number | undefined>(undefined);
  const sharingScreenRef = useRef(false);
  const sharingPendingRef = useRef(false);
  const [state, setState] = useState<"connecting" | "connected" | "failed">("connecting");
  const [audioMuted, setAudioMuted] = useState(role !== "trainer");
  const [videoMuted, setVideoMuted] = useState(true);
  const [audioAvailable, setAudioAvailable] = useState<boolean | undefined>(undefined);
  const [videoAvailable, setVideoAvailable] = useState<boolean | undefined>(undefined);
  const [audioPending, setAudioPending] = useState(false);
  const [videoPending, setVideoPending] = useState(false);
  const [sharingScreen, setSharingScreen] = useState(false);
  const [sharingPending, setSharingPending] = useState(false);
  const [screenSourceType, setScreenSourceType] = useState("");
  const [remoteSharingCount, setRemoteSharingCount] = useState(0);
  const [diagnostic, setDiagnostic] = useState("");
  const [attempt, setAttempt] = useState(0);
  const issuedMeetingUrl = classroomMeetingUrl(session, allowInactiveMeeting);
  const audioOnly = role === "student" && session.transmissionActive === false;

  useEffect(() => { closeRef.current = onClose; }, [onClose]);
  useEffect(() => { microphoneStateRef.current = onMicrophoneStateChanged; }, [onMicrophoneStateChanged]);
  useEffect(() => { screenSharingStateRef.current = onScreenSharingStateChanged; }, [onScreenSharingStateChanged]);
  useEffect(() => { connectedRef.current = onConnected; }, [onConnected]);

  const clearScreenSharingTimer = () => {
    if (screenSharingTimerRef.current !== undefined) window.clearTimeout(screenSharingTimerRef.current);
    screenSharingTimerRef.current = undefined;
  };

  const applyScreenSharingState = (enabled: boolean, sourceType = "") => {
    const wasPending = sharingPendingRef.current;
    const wasSharing = sharingScreenRef.current;
    clearScreenSharingTimer();
    sharingPendingRef.current = false;
    setSharingPending(false);
    setSharingScreen(enabled);
    setScreenSourceType(enabled ? sourceType : "");
    if (sharingScreenRef.current !== enabled) {
      sharingScreenRef.current = enabled;
      screenSharingStateRef.current?.(enabled);
    }
    if (!enabled && wasPending && !wasSharing) {
      setDiagnostic("No se inició la presentación. Selecciona una pantalla o ventana y autoriza al navegador.");
    }
  };

  const toggleScreenSharing = () => {
    const targetApi = apiRef.current;
    if (!targetApi?.executeCommand || role !== "trainer") return;
    clearScreenSharingTimer();
    sharingPendingRef.current = true;
    setSharingPending(true);
    setDiagnostic("");
    try {
      targetApi.executeCommand("toggleShareScreen");
      screenSharingTimerRef.current = window.setTimeout(() => {
        sharingPendingRef.current = false;
        setSharingPending(false);
        setDiagnostic(sharingScreenRef.current
          ? "Jitsi no confirmó que la presentación haya finalizado. Comprueba el indicador dentro de la sala."
          : "Jitsi no confirmó la pantalla seleccionada. Vuelve a intentarlo y revisa los permisos del navegador.");
      }, 60_000);
    } catch {
      sharingPendingRef.current = false;
      setSharingPending(false);
      setDiagnostic("No se pudo solicitar compartir pantalla a Jitsi.");
    }
  };

  const clearMediaSyncTimer = (media: "audio" | "video") => {
    const timerRef = media === "audio" ? audioSyncTimerRef : videoSyncTimerRef;
    if (timerRef.current !== undefined) window.clearTimeout(timerRef.current);
    timerRef.current = undefined;
  };

  const applyMutedState = (media: "audio" | "video", muted: boolean) => {
    clearMediaSyncTimer(media);
    if (media === "audio") {
      setAudioMuted(muted);
      setAudioPending(false);
      microphoneStateRef.current?.(!muted);
    } else {
      setVideoMuted(muted);
      setVideoPending(false);
    }
  };

  const reconcileMediaState = async (media: "audio" | "video", targetApi = apiRef.current) => {
    const query = media === "audio" ? targetApi?.isAudioMuted : targetApi?.isVideoMuted;
    if (!targetApi || !query) {
      if (media === "audio") setAudioPending(false);
      else setVideoPending(false);
      return;
    }
    try {
      const muted = await query.call(targetApi);
      if (apiRef.current !== targetApi) return;
      if (media === "audio") setAudioAvailable(true);
      else setVideoAvailable(true);
      applyMutedState(media, muted === true);
    } catch {
      if (apiRef.current !== targetApi) return;
      if (media === "audio") setAudioPending(false);
      else setVideoPending(false);
      setDiagnostic(`Jitsi no pudo confirmar el estado de ${media === "audio" ? "micrófono" : "cámara"}.`);
    }
  };

  const toggleMedia = (media: "audio" | "video") => {
    const targetApi = apiRef.current;
    // Jitsi announces the join synchronously, while React publishes the
    // connected state on the following render. The ref prevents losing a
    // toolbar command issued by onConnected during that short boundary.
    if (!targetApi?.executeCommand || !conferenceJoinedRef.current) return false;
    clearMediaSyncTimer(media);
    if (media === "audio") setAudioPending(true);
    else setVideoPending(true);
    try {
      targetApi.executeCommand(media === "audio" ? "toggleAudio" : "toggleVideo");
      const timerRef = media === "audio" ? audioSyncTimerRef : videoSyncTimerRef;
      timerRef.current = window.setTimeout(() => void reconcileMediaState(media, targetApi), 1_500);
      return true;
    } catch {
      if (media === "audio") setAudioPending(false);
      else setVideoPending(false);
      setDiagnostic(`No se pudo cambiar el estado de ${media === "audio" ? "micrófono" : "cámara"}.`);
      return false;
    }
  };

  useImperativeHandle(ref, () => ({
    toggleMicrophone: () => {
      if (role === "student" && !microphoneAuthorized) return false;
      const applied = toggleMedia("audio");
      if (!applied && state === "failed") {
        setState("connecting");
        setAttempt((current) => current + 1);
      }
      return applied;
    },
  }), [microphoneAuthorized, role, state]);

  useEffect(() => {
    if (!issuedMeetingUrl || !mountRef.current) return;
    const mountNode = mountRef.current;
    let api: JitsiApi | undefined;
    let disposed = false;
    let connectTimer: number | undefined;
    const meetingUrl = new URL(issuedMeetingUrl);
    const fail = (message: string) => {
      if (disposed) return;
      if (connectTimer) window.clearTimeout(connectTimer);
      conferenceJoinedRef.current = false;
      const failedApi = api;
      api = undefined;
      apiRef.current = undefined;
      failedApi?.executeCommand?.("hangup");
      failedApi?.dispose();
      mountNode.replaceChildren();
      setDiagnostic(message);
      setState("failed");
    };
    const mount = () => {
      const Jitsi = (window as unknown as { JitsiMeetExternalAPI?: JitsiConstructor }).JitsiMeetExternalAPI;
      if (!Jitsi || disposed) return;
      mountNode.replaceChildren();
      try {
        api = new Jitsi(meetingUrl.host, {
          roomName: decodeURIComponent(meetingUrl.pathname.slice(1)),
          width: "100%",
          height: 620,
          parentNode: mountNode,
          userInfo: displayName?.trim() ? { displayName: displayName.trim() } : undefined,
          configOverwrite: {
            disableDeepLinking: true,
            requireDisplayName: false,
            startWithVideoMuted: true,
            startWithAudioMuted: role !== "trainer",
            startAudioOnly: audioOnly,
            enableWelcomePage: false,
            prejoinPageEnabled: false,
            defaultLanguage: "es",
            disableNoAudioDetection: true,
            disableAudioLevels: false,
            localRecording: { enabled: true, format: "ogg" },
            fileRecordingsServiceEnabled: true,
            liveStreamingEnabled: true,
            toolbarButtons: [],
          },
        });
        apiRef.current = api;
        api.addListener?.("videoConferenceJoined", () => {
          if (connectTimer) window.clearTimeout(connectTimer);
          conferenceJoinedRef.current = true;
          setDiagnostic("");
          setState("connected");
          void reconcileMediaState("audio", api);
          void reconcileMediaState("video", api);
          connectedRef.current?.();
        });
        api.addListener?.("audioMuteStatusChanged", (payload) => applyMutedState("audio", payload?.muted === true));
        api.addListener?.("videoMuteStatusChanged", (payload) => applyMutedState("video", payload?.muted === true));
        api.addListener?.("audioAvailabilityChanged", (payload) => {
          const available = payload?.available === true;
          setAudioAvailable(available);
          if (!available) applyMutedState("audio", true);
        });
        api.addListener?.("videoAvailabilityChanged", (payload) => {
          const available = payload?.available === true;
          setVideoAvailable(available);
          if (!available) applyMutedState("video", true);
        });
        api.addListener?.("screenSharingStatusChanged", (payload) => {
          const details = payload?.details;
          const sourceType = details && typeof details === "object" && "sourceType" in details && typeof details.sourceType === "string"
            ? details.sourceType
            : "";
          applyScreenSharingState(payload?.on === true, sourceType);
        });
        api.addListener?.("contentSharingParticipantsChanged", (payload) => {
          setRemoteSharingCount(Array.isArray(payload?.data) ? payload.data.length : 0);
        });
        api.addListener?.("micError", () => { setAudioAvailable(false); applyMutedState("audio", true); setDiagnostic("Jitsi no pudo acceder al micrófono. Revisa el permiso del navegador."); });
        api.addListener?.("cameraError", () => { setVideoAvailable(false); applyMutedState("video", true); setDiagnostic("Jitsi no pudo acceder a la cámara. Revisa el permiso del navegador."); });
        api.addListener?.("browserSupport", (payload) => { if (payload?.supported === false) { setDiagnostic("Este navegador no admite la videollamada."); setState("failed"); } });
        api.addListener?.("errorOccurred", (payload) => {
          const errorText = [payload?.name, payload?.type, payload?.message]
            .filter((value): value is string => typeof value === "string")
            .join(" ")
            .toLowerCase();
          const isScreenSharingError = sharingPendingRef.current
            && /screen|display|desktop|share|permission|gum/.test(errorText);
          if (isScreenSharingError) {
            clearScreenSharingTimer();
            sharingPendingRef.current = false;
            setSharingPending(false);
            setDiagnostic("No se pudo compartir la pantalla. Revisa el permiso del navegador y vuelve a intentarlo.");
            return;
          }
          fail("Jitsi informó un error de conexión.");
        });
        api.addListener?.("videoConferenceLeft", () => { if (!leavingRef.current) fail("La conexión con la sala finalizó."); });
        api.addListener?.("readyToClose", () => closeRef.current?.());
      } catch {
        fail("No fue posible iniciar el adaptador de Jitsi.");
      }
    };
    leavingRef.current = false;
    setDiagnostic("");
    setAudioMuted(role !== "trainer");
    setVideoMuted(true);
    setAudioAvailable(undefined);
    setVideoAvailable(undefined);
    setAudioPending(false);
    setVideoPending(false);
    sharingPendingRef.current = false;
    sharingScreenRef.current = false;
    setSharingPending(false);
    setSharingScreen(false);
    setScreenSourceType("");
    setRemoteSharingCount(0);
    connectTimer = window.setTimeout(() => fail("La conexión excedió 20 segundos."), 20_000);
    const scriptId = "chess-jitsi-external-api";
    let existing = document.getElementById(scriptId) as HTMLScriptElement | null;
    const expectedScriptUrl = `${meetingUrl.origin}/external_api.js`;
    const existingOriginMatches = existing?.src === expectedScriptUrl;
    if (existing && (!existingOriginMatches || existing.dataset.jitsiState === "failed")) {
      existing.remove();
      existing = null;
    }
    let providerScript = existing;
    const onError = () => {
      const failedScript = document.getElementById(scriptId) as HTMLScriptElement | null;
      if (failedScript) failedScript.dataset.jitsiState = "failed";
      fail("No fue posible cargar el proveedor Jitsi configurado.");
    };
    const onLoad = () => {
      const loadedScript = document.getElementById(scriptId) as HTMLScriptElement | null;
      if (loadedScript) loadedScript.dataset.jitsiState = "loaded";
      mount();
    };
    if ((window as unknown as { JitsiMeetExternalAPI?: JitsiConstructor }).JitsiMeetExternalAPI) mount();
    else if (existing) {
      existing.addEventListener("load", onLoad, { once: true });
      existing.addEventListener("error", onError, { once: true });
    } else {
      const external = document.createElement("script");
      external.id = scriptId;
      external.src = expectedScriptUrl;
      external.async = true;
      external.dataset.jitsiState = "loading";
      external.addEventListener("load", onLoad, { once: true });
      external.addEventListener("error", onError, { once: true });
      document.head.appendChild(external);
      providerScript = external;
    }
    return () => {
      disposed = true;
      conferenceJoinedRef.current = false;
      if (connectTimer) window.clearTimeout(connectTimer);
      clearMediaSyncTimer("audio");
      clearMediaSyncTimer("video");
      clearScreenSharingTimer();
      sharingPendingRef.current = false;
      if (sharingScreenRef.current) screenSharingStateRef.current?.(false);
      sharingScreenRef.current = false;
      providerScript?.removeEventListener("load", onLoad);
      providerScript?.removeEventListener("error", onError);
      if (api && !leavingRef.current) api.executeCommand?.("hangup");
      api?.dispose();
      apiRef.current = undefined;
      mountNode.replaceChildren();
    };
  }, [attempt, audioOnly, displayName, issuedMeetingUrl, role]);

  useEffect(() => {
    if (role === "student" && !microphoneAuthorized && !audioMuted && !audioPending) toggleMedia("audio");
  }, [audioMuted, audioPending, microphoneAuthorized, role]);

  if (!issuedMeetingUrl) return <p className="status-copy">La videollamada estará disponible cuando el aula esté abierta.</p>;
  const execute = (command: string) => apiRef.current?.executeCommand?.(command);
  const close = () => {
    leavingRef.current = true;
    execute("hangup");
    applyScreenSharingState(false);
    if (expanded && role === "trainer") onExpandedChange?.(false);
    onClose?.();
  };
  const audioDisabled = state !== "connected" || audioAvailable === false || audioPending || (role === "student" && !microphoneAuthorized);
  const videoDisabled = state !== "connected" || videoAvailable === false || videoPending;
  const microphoneLabel = audioAvailable === false
    ? "Micrófono no disponible"
    : audioPending
      ? "Actualizando micrófono"
      : audioMuted ? "Activar micrófono" : "Desactivar micrófono";
  const cameraLabel = videoAvailable === false
    ? "Cámara no disponible"
    : videoPending
      ? "Actualizando cámara"
      : videoMuted ? "Activar cámara" : "Desactivar cámara";
  const screenSharingLabel = sharingPending
    ? sharingScreen ? "Finalizando presentación" : "Seleccionando pantalla"
    : sharingScreen ? "Dejar de compartir pantalla" : "Compartir pantalla";
  const screenSharingDescription = sharingScreen
    ? `Presentación activa${screenSourceType ? ` · fuente: ${screenSourceType}` : ""}`
    : remoteSharingCount > 0 ? "El docente está compartiendo pantalla." : "";
  if (audioOnly) return <section className="classroom-meeting is-audio-only" aria-label="Conexión de audio del aula">
    <p className="sr-only" role="status" aria-live="polite">{state === "connected" ? `Audio conectado · micrófono ${audioMuted ? "apagado" : "activo"}.` : state === "failed" ? diagnostic || "No fue posible conectar el audio." : "Conectando el audio del aula…"}</p>
    <div ref={mountRef} className="classroom-meeting-frame" aria-hidden="true" />
  </section>;
  return <section className={`record-detail classroom-meeting${expanded ? " is-expanded" : ""}`} aria-label="Videollamada Jitsi" data-presentation-mode={expanded ? "expanded" : "collapsed"}>
    <div className="meeting-heading"><div><h3>Aula en vivo</h3><p role="status" aria-live="polite">{state === "failed" ? diagnostic || "No fue posible cargar Jitsi. Revisa tu conexión y vuelve a intentar." : state === "connected" ? `Conectado · micrófono ${audioMuted ? "apagado" : "activo"} · cámara ${videoMuted ? "apagada" : "activa"}${sharingScreen ? " · compartiendo pantalla" : remoteSharingCount > 0 ? " · viendo pantalla compartida" : ""}.` : "Conectando a la sala autorizada…"}</p>{screenSharingDescription && <p className="meeting-screen-sharing-status">{screenSharingDescription}</p>}{diagnostic && state !== "failed" && <p className="status-copy">{diagnostic}</p>}</div>{onClose && <button type="button" className="button button-ghost button-small" onClick={close}>Cerrar videollamada</button>}</div>
    <div className="catalog-actions" aria-label="Controles de videollamada">
      {role === "student" && <button type="button" className={`button button-small ${handRaised ? "button-ghost" : "button-gold"}`} aria-pressed={handRaised} disabled={state !== "connected" || handRaised} onClick={onRaiseHand}>{handRaised ? "✋ Solicitud enviada" : "Solicitar participación"}</button>}
      <button type="button" className={`button button-small button-ghost meeting-media-control ${audioAvailable === false ? "is-unavailable" : audioMuted ? "is-off" : "is-active"}${audioPending ? " is-pending" : ""}`} aria-label={microphoneLabel} title={microphoneLabel} aria-pressed={!audioMuted} aria-busy={audioPending} disabled={audioDisabled} onClick={() => toggleMedia("audio")}><FontAwesomeIcon aria-hidden="true" icon={audioPending ? faSpinner : audioMuted || audioAvailable === false ? faMicrophoneSlash : faMicrophone} spin={audioPending} /><span>{microphoneLabel}</span></button>
      <button type="button" className={`button button-small button-ghost meeting-media-control ${videoAvailable === false ? "is-unavailable" : videoMuted ? "is-off" : "is-active"}${videoPending ? " is-pending" : ""}`} aria-label={cameraLabel} title={cameraLabel} aria-pressed={!videoMuted} aria-busy={videoPending} disabled={videoDisabled} onClick={() => toggleMedia("video")}><FontAwesomeIcon aria-hidden="true" icon={videoPending ? faSpinner : videoMuted || videoAvailable === false ? faVideoSlash : faVideo} spin={videoPending} /><span>{cameraLabel}</span></button>
      {role === "trainer" && <button type="button" className={`button button-small button-ghost meeting-media-control ${sharingScreen ? "is-active" : "is-off"}${sharingPending ? " is-pending" : ""}`} aria-label={screenSharingLabel} title={screenSharingLabel} aria-pressed={sharingScreen} aria-busy={sharingPending} disabled={state !== "connected" || sharingPending} onClick={toggleScreenSharing}><FontAwesomeIcon aria-hidden="true" icon={sharingPending ? faSpinner : sharingScreen ? faStop : faDisplay} spin={sharingPending} /><span>{screenSharingLabel}</span></button>}
      {role === "trainer" && <button type="button" className={`button button-small button-ghost meeting-media-control ${expanded ? "is-active" : "is-off"}`} aria-label={expanded ? "Contraer video para todos" : "Expandir video para todos"} title={expanded ? "Contraer video para todos" : "Expandir video para todos"} aria-pressed={expanded} disabled={state !== "connected"} onClick={() => onExpandedChange?.(!expanded)}><FontAwesomeIcon aria-hidden="true" icon={expanded ? faCompress : faExpand} /><span>{expanded ? "Contraer video" : "Expandir video"}</span></button>}
      <a className="button button-small button-ghost" href={issuedMeetingUrl} target="_blank" rel="noreferrer">Abrir en otra pestaña</a>
      {state === "failed" && <button type="button" className="button button-small button-green" onClick={() => { setState("connecting"); setAttempt((current) => current + 1); }}>Reintentar conexión</button>}
    </div>
    <div ref={mountRef} className="classroom-meeting-frame" aria-label="Videoconferencia Jitsi" />
  </section>;
});
