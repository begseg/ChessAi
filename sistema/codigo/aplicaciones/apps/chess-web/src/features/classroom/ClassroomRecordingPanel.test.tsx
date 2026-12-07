import { act, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { createRef } from "react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { ClassroomRecordingPanel, type ClassroomRecordingPanelHandle } from "./ClassroomRecordingPanel";

const connection = {
  on: vi.fn(), off: vi.fn(), onreconnected: vi.fn(), start: vi.fn().mockResolvedValue(undefined), stop: vi.fn().mockResolvedValue(undefined), invoke: vi.fn().mockResolvedValue(undefined),
};
const { get, post, put, feedback } = vi.hoisted(() => ({ get: vi.fn(), post: vi.fn(), put: vi.fn(), feedback: { confirm: vi.fn().mockResolvedValue(true), error: vi.fn(), info: vi.fn(), success: vi.fn() } }));

const installCaptureApis = (includeDisplayAudio = true) => {
  const displayVideoTrack = { kind: "video", stop: vi.fn(), addEventListener: vi.fn() };
  const displayAudioTrack = { kind: "audio", stop: vi.fn(), addEventListener: vi.fn() };
  const microphoneTrack = { kind: "audio", stop: vi.fn(), addEventListener: vi.fn() };
  class FakeMediaStream {
    private readonly streamTracks: Array<{ kind: string; stop: () => void; addEventListener: ReturnType<typeof vi.fn> }>;
    constructor(streamTracks: Array<{ kind: string; stop: () => void; addEventListener: ReturnType<typeof vi.fn> }> = []) { this.streamTracks = streamTracks; }
    getTracks() { return this.streamTracks; }
    getVideoTracks() { return this.streamTracks.filter((track) => track.kind === "video"); }
    getAudioTracks() { return this.streamTracks.filter((track) => track.kind === "audio"); }
  }
  const displayStream = new FakeMediaStream(includeDisplayAudio ? [displayVideoTrack, displayAudioTrack] : [displayVideoTrack]);
  const microphoneStream = new FakeMediaStream([microphoneTrack]);
  const getDisplayMedia = vi.fn().mockResolvedValue(displayStream);
  const getUserMedia = vi.fn().mockResolvedValue(microphoneStream);
  vi.stubGlobal("MediaStream", FakeMediaStream);
  Object.defineProperty(navigator, "mediaDevices", { configurable: true, value: { getDisplayMedia, getUserMedia } });
  return { displayStream, displayVideoTrack, displayAudioTrack, microphoneTrack, getDisplayMedia, getUserMedia };
};

vi.mock("@microsoft/signalr", () => ({
  HubConnectionBuilder: class { withUrl() { return this; } withAutomaticReconnect() { return this; } configureLogging() { return this; } build() { return connection; } },
  LogLevel: { Warning: 2 },
}));
vi.mock("../../app/hooks", () => ({ useAppSelector: (selector: (state: { auth: { accessToken: string } }) => unknown) => selector({ auth: { accessToken: "recording-access-token" } }) }));
vi.mock("../../components/FeedbackDialog", () => ({ useFeedback: () => feedback }));
vi.mock("../../infrastructure/http/apiClient", () => ({ apiClient: { get, post, put } }));

describe("ClassroomRecordingPanel", () => {
  afterEach(() => { vi.clearAllMocks(); feedback.confirm.mockResolvedValue(true); get.mockResolvedValue({ data: [] }); vi.unstubAllGlobals(); });

  it("opera como controlador de sesión sin ocupar el área central", async () => {
    get.mockResolvedValue({ data: [] });
    const onCaptureStateChange = vi.fn();
    const panel = createRef<ClassroomRecordingPanelHandle>();
    const view = render(<ClassroomRecordingPanel ref={panel} sessionId="classroom-1" classroomIsOpen controllerOnly onCaptureStateChange={onCaptureStateChange} />);

    expect(view.container).toBeEmptyDOMElement();
    expect(panel.current).not.toBeNull();
    await waitFor(() => expect(onCaptureStateChange).toHaveBeenCalledWith({ status: "idle", displayAudio: null, microphoneAudio: null }));
    view.unmount();
  });

  it("explica que la presentación Jitsi requiere seleccionar la misma pantalla para incluirla en la captura", async () => {
    get.mockResolvedValue({ data: [] });
    const view = render(<ClassroomRecordingPanel sessionId="classroom-1" classroomIsOpen conferenceScreenSharing />);

    expect(await screen.findByText(/La presentación Jitsi está activa/)).toBeTruthy();
    expect(screen.getByText(/permiso independiente del navegador/)).toBeTruthy();
    view.unmount();
  });

  it("joins its private recording channel and applies a durable realtime state update", async () => {
    get.mockResolvedValue({ data: [] });
    const view = render(<ClassroomRecordingPanel sessionId="classroom-1" classroomIsOpen />);

    await waitFor(() => expect(connection.on).toHaveBeenCalledWith("classroom.recording.updated", expect.any(Function)));
    await waitFor(() => expect(connection.invoke).toHaveBeenCalledWith("JoinRecording", "classroom-1"));
    const onUpdated = connection.on.mock.calls.find(([name]) => name === "classroom.recording.updated")?.[1] as (event: unknown) => void;
    onUpdated({ eventName: "classroom.recording.updated", version: 1, eventId: "classroom:classroom-1:recording:recording-1:Completed:2", occurredAtUtc: "2026-11-04T02:00:00Z", payload: { id: "recording-1", classroomSessionId: "classroom-1", status: "Completed", fragmentCount: 2, totalBytes: 2048, startedAtUtc: "2026-11-04T01:55:00Z", completedAtUtc: "2026-11-04T02:00:00Z", expiresAtUtc: "2099-12-04T02:00:00Z" } });

    expect(await screen.findByText("COMPLETED")).toBeTruthy();
    expect(screen.getByText("2 fragmentos · 2 KB")).toBeTruthy();
    view.unmount();
  });

  it("resumes a durable capture at its next fragment sequence after a reload", async () => {
    const recorderInstances: FakeMediaRecorder[] = [];
    class FakeMediaRecorder {
      static isTypeSupported() { return true; }
      state: RecordingState = "inactive";
      ondataavailable: ((event: BlobEvent) => void) | null = null;
      onstop: (() => void) | null = null;
      constructor(_stream: MediaStream, _options?: MediaRecorderOptions) { recorderInstances.push(this); }
      start() { this.state = "recording"; }
      stop() { this.state = "inactive"; }
    }
    installCaptureApis();
    vi.stubGlobal("MediaRecorder", FakeMediaRecorder);
    get.mockResolvedValue({ data: [{ id: "recording-resume", classroomSessionId: "classroom-1", status: "Recording", fragmentCount: 2, totalBytes: 1024, startedAtUtc: "2026-11-04T01:55:00Z", completedAtUtc: null, expiresAtUtc: "2026-12-04T02:00:00Z" }] });
    post.mockResolvedValue({ data: { id: "recording-resume", classroomSessionId: "classroom-1", status: "Recording", fragmentCount: 2, totalBytes: 1024, startedAtUtc: "2026-11-04T01:55:00Z", completedAtUtc: null, expiresAtUtc: "2026-12-04T02:00:00Z" } });
    put.mockResolvedValue({ data: {} });
    const view = render(<ClassroomRecordingPanel sessionId="classroom-1" classroomIsOpen />);

    expect(await screen.findByText(/Hay una captura pendiente con 2 fragmento/)).toBeTruthy();
    fireEvent.click(screen.getByRole("button", { name: "Reanudar captura" }));
    await waitFor(() => expect(post).toHaveBeenCalledWith("/classrooms/classroom-1/recordings"));
    await waitFor(() => expect(recorderInstances).toHaveLength(1));
    recorderInstances[0].ondataavailable?.({ data: new Blob(["next"], { type: "video/webm" }) } as BlobEvent);

    await waitFor(() => expect(put).toHaveBeenCalledWith("/classrooms/classroom-1/recordings/recording-resume/fragments/2", expect.any(Blob), { headers: { "Content-Type": "video/webm" } }));
    expect(feedback.info).toHaveBeenCalledWith("Captura reanudada", "Se retomó la secuencia durable desde el fragmento 3.");
    expect(screen.getByRole("status")).toHaveTextContent("Audio del sistema: incluido · Micrófono: incluido");
    view.unmount();
  });

  it("retries a transient fragment upload before completing the durable recording", async () => {
    const recorderInstances: FakeMediaRecorder[] = [];
    class FakeMediaRecorder {
      static isTypeSupported() { return true; }
      state: RecordingState = "inactive";
      ondataavailable: ((event: BlobEvent) => void) | null = null;
      onstop: (() => void) | null = null;
      constructor(_stream: MediaStream, _options?: MediaRecorderOptions) { recorderInstances.push(this); }
      start() { this.state = "recording"; }
      stop() { this.state = "inactive"; this.onstop?.(); }
    }
    installCaptureApis();
    vi.stubGlobal("MediaRecorder", FakeMediaRecorder);
    get.mockResolvedValue({ data: [] });
    post.mockResolvedValueOnce({ data: { id: "recording-retry", classroomSessionId: "classroom-1", status: "Recording", fragmentCount: 0, totalBytes: 0, startedAtUtc: "2026-11-04T01:55:00Z", completedAtUtc: null, expiresAtUtc: "2026-12-04T02:00:00Z" } }).mockResolvedValueOnce({ data: {} });
    put.mockRejectedValueOnce(new Error("temporary network interruption")).mockResolvedValueOnce({ data: {} });
    const view = render(<ClassroomRecordingPanel sessionId="classroom-1" classroomIsOpen />);

    fireEvent.click(screen.getByRole("button", { name: "Iniciar captura" }));
    await waitFor(() => expect(recorderInstances).toHaveLength(1));
    recorderInstances[0].ondataavailable?.({ data: new Blob(["retry"], { type: "video/webm" }) } as BlobEvent);

    await waitFor(() => expect(put).toHaveBeenCalledTimes(2));
    expect(put.mock.calls[0][0]).toBe("/classrooms/classroom-1/recordings/recording-retry/fragments/0");
    expect(put.mock.calls[1][0]).toBe("/classrooms/classroom-1/recordings/recording-retry/fragments/0");
    fireEvent.click(screen.getByRole("button", { name: "Finalizar captura" }));
    await waitFor(() => expect(post).toHaveBeenCalledWith("/classrooms/classroom-1/recordings/recording-retry/complete"));
    expect(feedback.success).toHaveBeenCalledWith("Captura completada", expect.any(String));
    view.unmount();
  });

  it("preserves confirmed fragments across a sustained interruption and resumes from the durable sequence", async () => {
    const recorderInstances: FakeMediaRecorder[] = [];
    class FakeMediaRecorder {
      static isTypeSupported() { return true; }
      state: RecordingState = "inactive";
      ondataavailable: ((event: BlobEvent) => void) | null = null;
      onstop: (() => void) | null = null;
      constructor(_stream: MediaStream, _options?: MediaRecorderOptions) { recorderInstances.push(this); }
      start() { this.state = "recording"; }
      stop() { this.state = "inactive"; this.onstop?.(); }
    }
    installCaptureApis();
    vi.stubGlobal("MediaRecorder", FakeMediaRecorder);
    const activeAtZero = { id: "recording-interrupted", classroomSessionId: "classroom-1", status: "Recording", fragmentCount: 0, totalBytes: 0, startedAtUtc: "2026-11-04T01:55:00Z", completedAtUtc: null, expiresAtUtc: "2026-12-04T02:00:00Z" };
    const activeAtOne = { ...activeAtZero, fragmentCount: 1, totalBytes: 5 };
    const activeAtTwo = { ...activeAtOne, fragmentCount: 2, totalBytes: 12 };
    get.mockResolvedValueOnce({ data: [] }).mockResolvedValue({ data: [activeAtOne] });
    post.mockImplementation((path: string) => {
      if (path === "/classrooms/classroom-1/recordings") {
        const starts = post.mock.calls.filter(([calledPath]) => calledPath === path).length;
        return Promise.resolve({ data: starts === 1 ? activeAtZero : activeAtOne });
      }
      if (path === "/classrooms/classroom-1/recordings/recording-interrupted/complete") return Promise.resolve({ data: { ...activeAtTwo, status: "Completed" } });
      return Promise.resolve({ data: {} });
    });
    put
      .mockResolvedValueOnce({ data: activeAtOne })
      .mockRejectedValueOnce(new Error("network offline"))
      .mockRejectedValueOnce(new Error("network offline"))
      .mockRejectedValueOnce(new Error("network offline"))
      .mockResolvedValueOnce({ data: activeAtTwo });
    const view = render(<ClassroomRecordingPanel sessionId="classroom-1" classroomIsOpen />);

    fireEvent.click(screen.getByRole("button", { name: "Iniciar captura" }));
    await waitFor(() => expect(recorderInstances).toHaveLength(1));
    recorderInstances[0].ondataavailable?.({ data: new Blob(["first"], { type: "video/webm" }) } as BlobEvent);
    await waitFor(() => expect(put).toHaveBeenCalledWith("/classrooms/classroom-1/recordings/recording-interrupted/fragments/0", expect.any(Blob), { headers: { "Content-Type": "video/webm" } }));
    recorderInstances[0].ondataavailable?.({ data: new Blob(["offline"], { type: "video/webm" }) } as BlobEvent);

    await waitFor(() => expect(feedback.error).toHaveBeenCalledWith(
      "Carga interrumpida",
      "Se conservaron 1 fragmento(s) confirmados por el servidor. Reanuda la captura para continuar desde la siguiente secuencia sin duplicarlos.",
    ), { timeout: 3000 });
    expect(post).not.toHaveBeenCalledWith("/classrooms/classroom-1/recordings/recording-interrupted/abort");
    expect(await screen.findByText(/Hay una captura pendiente con 1 fragmento/)).toBeTruthy();

    fireEvent.click(screen.getByRole("button", { name: "Reanudar captura" }));
    await waitFor(() => expect(recorderInstances).toHaveLength(2));
    recorderInstances[1].ondataavailable?.({ data: new Blob(["resumed"], { type: "video/webm" }) } as BlobEvent);
    await waitFor(() => expect(put).toHaveBeenLastCalledWith("/classrooms/classroom-1/recordings/recording-interrupted/fragments/1", expect.any(Blob), { headers: { "Content-Type": "video/webm" } }));
    fireEvent.click(screen.getByRole("button", { name: "Finalizar captura" }));

    await waitFor(() => expect(post).toHaveBeenCalledWith("/classrooms/classroom-1/recordings/recording-interrupted/complete"));
    expect(feedback.success).toHaveBeenCalledWith("Captura completada", expect.any(String));
    view.unmount();
  });

  it("finalizes an active capture automatically when the classroom closes", async () => {
    const recorderInstances: FakeMediaRecorder[] = [];
    class FakeMediaRecorder {
      static isTypeSupported() { return true; }
      state: RecordingState = "inactive";
      ondataavailable: ((event: BlobEvent) => void) | null = null;
      onstop: (() => void) | null = null;
      constructor(_stream: MediaStream, _options?: MediaRecorderOptions) { recorderInstances.push(this); }
      start() { this.state = "recording"; }
      stop() { this.state = "inactive"; this.onstop?.(); }
    }
    installCaptureApis();
    vi.stubGlobal("MediaRecorder", FakeMediaRecorder);
    get.mockResolvedValue({ data: [] });
    post.mockResolvedValueOnce({ data: { id: "recording-close", classroomSessionId: "classroom-1", status: "Recording", fragmentCount: 0, totalBytes: 0, startedAtUtc: "2026-11-04T01:55:00Z", completedAtUtc: null, expiresAtUtc: "2026-12-04T02:00:00Z" } }).mockResolvedValueOnce({ data: {} });
    put.mockResolvedValue({ data: {} });
    const view = render(<ClassroomRecordingPanel sessionId="classroom-1" classroomIsOpen />);

    fireEvent.click(screen.getByRole("button", { name: "Iniciar captura" }));
    await waitFor(() => expect(recorderInstances).toHaveLength(1));
    recorderInstances[0].ondataavailable?.({ data: new Blob(["final"], { type: "video/webm" }) } as BlobEvent);
    await waitFor(() => expect(put).toHaveBeenCalledWith("/classrooms/classroom-1/recordings/recording-close/fragments/0", expect.any(Blob), { headers: { "Content-Type": "video/webm" } }));
    view.rerender(<ClassroomRecordingPanel sessionId="classroom-1" classroomIsOpen={false} />);

    await waitFor(() => expect(post).toHaveBeenCalledWith("/classrooms/classroom-1/recordings/recording-close/complete"));
    expect(feedback.success).toHaveBeenCalledWith("Captura completada", expect.any(String));
    view.unmount();
  });

  it("drains the pending upload before resolving the classroom recording finalization", async () => {
    const recorderInstances: FakeMediaRecorder[] = [];
    class FakeMediaRecorder {
      static isTypeSupported() { return true; }
      state: RecordingState = "inactive";
      ondataavailable: ((event: BlobEvent) => void) | null = null;
      onstop: ((event: Event) => void) | null = null;
      constructor(_stream: MediaStream, _options?: MediaRecorderOptions) { recorderInstances.push(this); }
      start() { this.state = "recording"; }
      stop() { this.state = "inactive"; this.onstop?.(new Event("stop")); }
    }
    installCaptureApis();
    vi.stubGlobal("MediaRecorder", FakeMediaRecorder);
    get.mockResolvedValue({ data: [] });
    post.mockResolvedValueOnce({ data: { id: "recording-drain", classroomSessionId: "classroom-1", status: "Recording", fragmentCount: 0, totalBytes: 0, startedAtUtc: "2026-11-04T01:55:00Z", completedAtUtc: null, expiresAtUtc: "2026-12-04T02:00:00Z" } }).mockResolvedValueOnce({ data: {} });
    let confirmUpload!: (value: { data: { fragmentCount: number } }) => void;
    put.mockReturnValueOnce(new Promise((resolve) => { confirmUpload = resolve; }));
    const panel = createRef<ClassroomRecordingPanelHandle>();
    const view = render(<ClassroomRecordingPanel ref={panel} sessionId="classroom-1" classroomIsOpen />);

    fireEvent.click(screen.getByRole("button", { name: "Iniciar captura" }));
    await waitFor(() => expect(recorderInstances).toHaveLength(1));
    recorderInstances[0].ondataavailable?.({ data: new Blob(["final"], { type: "video/webm" }) } as BlobEvent);
    let finishing!: Promise<string>;
    act(() => { finishing = panel.current!.finishCapture(); });

    expect(post).not.toHaveBeenCalledWith("/classrooms/classroom-1/recordings/recording-drain/complete");
    confirmUpload({ data: { fragmentCount: 1 } });
    let result: string | undefined;
    await act(async () => { result = await finishing; });

    expect(result).toBe("completed");
    expect(post).toHaveBeenCalledWith("/classrooms/classroom-1/recordings/recording-drain/complete");
    view.unmount();
  });

  it("aborts the active recording after upload retries fail while the classroom is finishing", async () => {
    const recorderInstances: FakeMediaRecorder[] = [];
    class FakeMediaRecorder {
      static isTypeSupported() { return true; }
      state: RecordingState = "inactive";
      ondataavailable: ((event: BlobEvent) => void) | null = null;
      onstop: ((event: Event) => void) | null = null;
      constructor(_stream: MediaStream, _options?: MediaRecorderOptions) { recorderInstances.push(this); }
      start() { this.state = "recording"; }
      stop() { this.state = "inactive"; this.onstop?.(new Event("stop")); }
    }
    installCaptureApis();
    vi.stubGlobal("MediaRecorder", FakeMediaRecorder);
    get.mockResolvedValue({ data: [] });
    post.mockResolvedValueOnce({ data: { id: "recording-abort", classroomSessionId: "classroom-1", status: "Recording", fragmentCount: 0, totalBytes: 0, startedAtUtc: "2026-11-04T01:55:00Z", completedAtUtc: null, expiresAtUtc: "2026-12-04T02:00:00Z" } }).mockResolvedValueOnce({ data: {} });
    put.mockRejectedValue(new Error("network unavailable"));
    const panel = createRef<ClassroomRecordingPanelHandle>();
    const view = render(<ClassroomRecordingPanel ref={panel} sessionId="classroom-1" classroomIsOpen />);

    fireEvent.click(screen.getByRole("button", { name: "Iniciar captura" }));
    await waitFor(() => expect(recorderInstances).toHaveLength(1));
    recorderInstances[0].ondataavailable?.({ data: new Blob(["pending"], { type: "video/webm" }) } as BlobEvent);
    let result: string | undefined;
    await act(async () => { result = await panel.current!.finishCapture(); });

    expect(result).toBe("aborted");
    expect(put).toHaveBeenCalledTimes(3);
    expect(post).toHaveBeenCalledWith("/classrooms/classroom-1/recordings/recording-abort/abort");
    expect(feedback.info).toHaveBeenCalledWith("Captura cerrada con la clase", expect.stringContaining("registro abortado"));
    view.unmount();
  });

  it("aborts an empty durable recording before allowing the classroom to finish", async () => {
    get.mockResolvedValue({ data: [{ id: "recording-empty", classroomSessionId: "classroom-1", status: "Recording", fragmentCount: 0, totalBytes: 0, startedAtUtc: "2026-11-04T01:55:00Z", completedAtUtc: null, expiresAtUtc: "2026-12-04T02:00:00Z" }] });
    post.mockResolvedValue({ data: {} });
    const panel = createRef<ClassroomRecordingPanelHandle>();
    const view = render(<ClassroomRecordingPanel ref={panel} sessionId="classroom-1" classroomIsOpen />);

    expect(await screen.findByText(/Hay una captura pendiente con 0 fragmento/)).toBeTruthy();
    let result: string | undefined;
    await act(async () => { result = await panel.current!.finishCapture(); });

    expect(result).toBe("aborted");
    expect(post).toHaveBeenCalledWith("/classrooms/classroom-1/recordings/recording-empty/abort");
    view.unmount();
  });

  it("keeps the operator ready to retry when screen or audio permission is denied", async () => {
    class AvailableMediaRecorder {
      static isTypeSupported() { return true; }
    }
    vi.stubGlobal("MediaRecorder", AvailableMediaRecorder);
    vi.stubGlobal("MediaStream", class {});
    Object.defineProperty(navigator, "mediaDevices", {
      configurable: true,
      value: { getDisplayMedia: vi.fn().mockRejectedValue(Object.assign(new Error("denied"), { name: "NotAllowedError" })), getUserMedia: vi.fn() },
    });
    get.mockResolvedValue({ data: [] });
    const view = render(<ClassroomRecordingPanel sessionId="classroom-1" classroomIsOpen />);

    fireEvent.click(screen.getByRole("button", { name: "Iniciar captura" }));

    await waitFor(() => expect(feedback.error).toHaveBeenCalledWith(
      "Permiso de pantalla no concedido",
      "No se creó ninguna grabación. Selecciona la pantalla completa, activa el audio compartido y vuelve a intentarlo; la clase puede continuar sin captura.",
    ));
    expect(post).not.toHaveBeenCalledWith("/classrooms/classroom-1/recordings");
    expect(screen.getByRole("button", { name: "Iniciar captura" })).not.toBeDisabled();
    view.unmount();
  });

  it("does not request browser permissions when the operator declines the explicit consent", async () => {
    class AvailableMediaRecorder { static isTypeSupported() { return true; } }
    vi.stubGlobal("MediaRecorder", AvailableMediaRecorder);
    const capture = installCaptureApis();
    feedback.confirm.mockResolvedValueOnce(false);
    get.mockResolvedValue({ data: [] });
    const view = render(<ClassroomRecordingPanel sessionId="classroom-1" classroomIsOpen />);

    fireEvent.click(screen.getByRole("button", { name: "Iniciar captura" }));

    await waitFor(() => expect(feedback.confirm).toHaveBeenCalledWith(
      "Se iniciará la grabación",
      expect.stringContaining("dos permisos"),
      { confirmLabel: "Solicitar permisos", cancelLabel: "Continuar sin grabar" },
    ));
    expect(capture.getDisplayMedia).not.toHaveBeenCalled();
    expect(capture.getUserMedia).not.toHaveBeenCalled();
    expect(post).not.toHaveBeenCalledWith("/classrooms/classroom-1/recordings");
    view.unmount();
  });

  it("requests capture exactly once from the same action that has just opened the classroom", async () => {
    const recorderInstances: FakeMediaRecorder[] = [];
    class FakeMediaRecorder {
      static isTypeSupported() { return true; }
      state: RecordingState = "inactive";
      ondataavailable: ((event: BlobEvent) => void) | null = null;
      onstop: (() => void) | null = null;
      constructor(_stream: MediaStream) { recorderInstances.push(this); }
      start() { this.state = "recording"; }
      stop() { this.state = "inactive"; }
    }
    vi.stubGlobal("MediaRecorder", FakeMediaRecorder);
    const capture = installCaptureApis();
    get.mockResolvedValue({ data: [] });
    post.mockResolvedValueOnce({ data: { id: "recording-auto", classroomSessionId: "classroom-1", status: "Recording", fragmentCount: 0, totalBytes: 0, startedAtUtc: "2026-11-20T20:00:00Z", completedAtUtc: null, expiresAtUtc: "2026-12-20T20:00:00Z" } });
    const panel = createRef<ClassroomRecordingPanelHandle>();
    const view = render(<ClassroomRecordingPanel ref={panel} sessionId="classroom-1" classroomIsOpen={false} />);

    expect(screen.getByRole("button", { name: "Iniciar captura" })).toBeDisabled();
    let firstResult: string | undefined;
    let duplicateResult: string | undefined;
    await act(async () => {
      [firstResult, duplicateResult] = await Promise.all([
        panel.current?.requestCapture(),
        panel.current?.requestCapture(),
      ]);
    });

    expect(firstResult).toBe("started");
    expect(duplicateResult).toBe("skipped");
    expect(feedback.confirm).toHaveBeenCalledTimes(1);
    expect(capture.getDisplayMedia).toHaveBeenCalledTimes(1);
    expect(capture.getUserMedia).toHaveBeenCalledTimes(1);
    expect(post).toHaveBeenCalledTimes(1);
    expect(recorderInstances).toHaveLength(1);
    view.unmount();
  });

  it("releases the selected screen and creates no recording when microphone permission is denied", async () => {
    class AvailableMediaRecorder { static isTypeSupported() { return true; } }
    vi.stubGlobal("MediaRecorder", AvailableMediaRecorder);
    const capture = installCaptureApis();
    capture.getUserMedia.mockRejectedValueOnce(Object.assign(new Error("denied"), { name: "NotAllowedError" }));
    get.mockResolvedValue({ data: [] });
    const view = render(<ClassroomRecordingPanel sessionId="classroom-1" classroomIsOpen />);

    fireEvent.click(screen.getByRole("button", { name: "Iniciar captura" }));

    await waitFor(() => expect(feedback.error).toHaveBeenCalledWith(
      "Permiso de micrófono no concedido",
      "La pantalla se liberó y no se creó ninguna grabación. Autoriza el micrófono y vuelve a intentarlo; la clase puede continuar sin captura.",
    ));
    expect(capture.displayVideoTrack.stop).toHaveBeenCalledTimes(1);
    expect(capture.displayAudioTrack.stop).toHaveBeenCalledTimes(1);
    expect(post).not.toHaveBeenCalledWith("/classrooms/classroom-1/recordings");
    expect(screen.getByRole("button", { name: "Iniciar captura" })).toBeEnabled();
    view.unmount();
  });

  it("continues with microphone audio and clearly warns when system audio was not shared", async () => {
    const recorderInstances: FakeMediaRecorder[] = [];
    class FakeMediaRecorder {
      static isTypeSupported() { return true; }
      state: RecordingState = "inactive";
      ondataavailable: ((event: BlobEvent) => void) | null = null;
      onstop: (() => void) | null = null;
      constructor(_stream: MediaStream) { recorderInstances.push(this); }
      start() { this.state = "recording"; }
      stop() { this.state = "inactive"; }
    }
    vi.stubGlobal("MediaRecorder", FakeMediaRecorder);
    installCaptureApis(false);
    get.mockResolvedValue({ data: [] });
    post.mockResolvedValueOnce({ data: { id: "recording-microphone", classroomSessionId: "classroom-1", status: "Recording", fragmentCount: 0, totalBytes: 0, startedAtUtc: "2026-11-20T20:00:00Z", completedAtUtc: null, expiresAtUtc: "2026-12-20T20:00:00Z" } });
    const view = render(<ClassroomRecordingPanel sessionId="classroom-1" classroomIsOpen />);

    fireEvent.click(screen.getByRole("button", { name: "Iniciar captura" }));

    await waitFor(() => expect(recorderInstances).toHaveLength(1));
    expect(feedback.info).toHaveBeenCalledWith("Audio compartido no seleccionado", expect.stringContaining("voz del micrófono"));
    expect(screen.getByRole("status")).toHaveTextContent("Audio del sistema: no compartido · Micrófono: incluido");
    view.unmount();
  });

  it("previsualiza sólo una grabación completada mediante la descarga autorizada", async () => {
    const createObjectURL = vi.fn(() => "blob:recording-preview");
    const revokeObjectURL = vi.fn();
    Object.defineProperty(URL, "createObjectURL", { configurable: true, value: createObjectURL });
    Object.defineProperty(URL, "revokeObjectURL", { configurable: true, value: revokeObjectURL });
    get.mockImplementation((path: string) => Promise.resolve({ data: path.endsWith("/download") ? new Blob(["webm"], { type: "video/webm" }) : [{ id: "completed-1", classroomSessionId: "classroom-1", status: "Completed", fragmentCount: 1, totalBytes: 4, manifestChecksum: "ABCDEF0123456789", startedAtUtc: "2026-11-04T01:55:00Z", completedAtUtc: "2026-11-04T02:00:00Z", expiresAtUtc: "2099-12-04T02:00:00Z" }] }));
    const view = render(<ClassroomRecordingPanel sessionId="classroom-1" classroomIsOpen />);
    expect(await screen.findByRole("button", { name: "Previsualizar" })).toBeTruthy();
    fireEvent.click(screen.getByRole("button", { name: "Previsualizar" }));
    await waitFor(() => expect(get).toHaveBeenCalledWith("/classrooms/classroom-1/recordings/completed-1/download", { responseType: "blob" }));
    expect(await screen.findByLabelText("Previsualización de grabación completed-1")).toBeTruthy();
    expect(screen.getByText("Manifiesto verificado: ABCDEF012345…")).toBeTruthy();
    fireEvent.click(screen.getByRole("button", { name: "Cerrar vista previa" }));
    expect(revokeObjectURL).toHaveBeenCalledWith("blob:recording-preview");
    view.unmount();
  });

  it("exporta el WebM con el nombre autorizado por el servidor y libera el Blob después de iniciar la descarga", async () => {
    const createObjectURL = vi.fn(() => "blob:recording-download");
    const revokeObjectURL = vi.fn();
    Object.defineProperty(URL, "createObjectURL", { configurable: true, value: createObjectURL });
    Object.defineProperty(URL, "revokeObjectURL", { configurable: true, value: revokeObjectURL });
    let clickedAnchor: HTMLAnchorElement | null = null;
    const click = vi.spyOn(HTMLAnchorElement.prototype, "click").mockImplementation(function (this: HTMLAnchorElement) { clickedAnchor = this; });
    const completed = { id: "completed-download", classroomSessionId: "classroom-1", status: "Completed", fragmentCount: 2, totalBytes: 8, manifestChecksum: "ABCDEF0123456789", startedAtUtc: "2026-11-20T20:00:00Z", completedAtUtc: "2026-11-20T20:05:00Z", expiresAtUtc: "2026-12-20T20:00:00Z" };
    get.mockImplementation((path: string) => Promise.resolve(path.endsWith("/download")
      ? { data: new Blob(["webm-data"], { type: "application/octet-stream" }), headers: { "content-disposition": "attachment; filename*=UTF-8''aula-autorizada.webm" } }
      : { data: [completed] }));
    const view = render(<ClassroomRecordingPanel sessionId="classroom-1" classroomIsOpen />);

    fireEvent.click(await screen.findByRole("button", { name: "Exportar WebM" }));

    await waitFor(() => expect(clickedAnchor).not.toBeNull());
    expect(clickedAnchor!.download).toBe("aula-autorizada.webm");
    expect(clickedAnchor!.href).toBe("blob:recording-download");
    expect(createObjectURL).toHaveBeenCalledWith(expect.objectContaining({ type: "video/webm" }));
    await waitFor(() => expect(revokeObjectURL).toHaveBeenCalledWith("blob:recording-download"));
    expect(clickedAnchor!.isConnected).toBe(false);
    click.mockRestore();
    view.unmount();
  });

  it("cierra la vista previa y explica cómo exportar cuando el navegador no puede decodificar WebM", async () => {
    const createObjectURL = vi.fn(() => "blob:recording-invalid-preview");
    const revokeObjectURL = vi.fn();
    Object.defineProperty(URL, "createObjectURL", { configurable: true, value: createObjectURL });
    Object.defineProperty(URL, "revokeObjectURL", { configurable: true, value: revokeObjectURL });
    get.mockImplementation((path: string) => Promise.resolve({ data: path.endsWith("/download") ? new Blob(["webm"], { type: "video/webm" }) : [{ id: "completed-invalid", classroomSessionId: "classroom-1", status: "Completed", fragmentCount: 1, totalBytes: 4, manifestChecksum: "ABCDEF0123456789", startedAtUtc: "2026-11-04T01:55:00Z", completedAtUtc: "2026-11-04T02:00:00Z", expiresAtUtc: "2099-12-04T02:00:00Z" }] }));
    const view = render(<ClassroomRecordingPanel sessionId="classroom-1" classroomIsOpen />);

    fireEvent.click(await screen.findByRole("button", { name: "Previsualizar" }));
    const video = await screen.findByLabelText("Previsualización de grabación completed-invalid");
    fireEvent.error(video);

    await waitFor(() => expect(screen.queryByLabelText("Previsualización de grabación completed-invalid")).toBeNull());
    expect(revokeObjectURL).toHaveBeenCalledWith("blob:recording-invalid-preview");
    expect(feedback.error).toHaveBeenCalledWith("No se pudo reproducir", expect.stringContaining("exportarla"));
    view.unmount();
  });

  it("bloquea una segunda acción mientras prepara la vista autorizada", async () => {
    let resolveDownload!: (value: { data: Blob }) => void;
    const completed = { id: "completed-pending", classroomSessionId: "classroom-1", status: "Completed", fragmentCount: 1, totalBytes: 4, manifestChecksum: "ABCDEF0123456789", startedAtUtc: "2026-11-04T01:55:00Z", completedAtUtc: "2026-11-04T02:00:00Z", expiresAtUtc: "2099-12-04T02:00:00Z" };
    get.mockImplementation((path: string) => path.endsWith("/download")
      ? new Promise((resolve) => { resolveDownload = resolve; })
      : Promise.resolve({ data: [completed] }));
    Object.defineProperty(URL, "createObjectURL", { configurable: true, value: vi.fn(() => "blob:pending-preview") });
    Object.defineProperty(URL, "revokeObjectURL", { configurable: true, value: vi.fn() });
    const view = render(<ClassroomRecordingPanel sessionId="classroom-1" classroomIsOpen />);

    fireEvent.click(await screen.findByRole("button", { name: "Previsualizar" }));
    const pendingPreview = await screen.findByRole("button", { name: "Preparando vista…" });
    const exportButton = screen.getByRole("button", { name: "Exportar WebM" });
    expect(pendingPreview).toBeDisabled();
    expect(exportButton).toBeDisabled();
    fireEvent.click(exportButton);
    expect(get.mock.calls.filter(([path]) => String(path).endsWith("/download"))).toHaveLength(1);

    resolveDownload({ data: new Blob(["webm"], { type: "video/webm" }) });
    expect(await screen.findByLabelText("Previsualización de grabación completed-pending")).toBeTruthy();
    view.unmount();
  });

  it("marca una grabación vencida y no ofrece reproducción ni descarga", async () => {
    get.mockResolvedValue({ data: [{ id: "expired-recording", classroomSessionId: "classroom-1", status: "Completed", fragmentCount: 3, totalBytes: 8192, manifestChecksum: "ABCDEF0123456789", startedAtUtc: "2020-01-01T10:00:00Z", completedAtUtc: "2020-01-01T10:30:00Z", expiresAtUtc: "2020-01-31T10:00:00Z" }] });
    const view = render(<ClassroomRecordingPanel sessionId="classroom-1" classroomIsOpen />);

    expect(await screen.findByText("RETENCIÓN VENCIDA")).toBeTruthy();
    expect(screen.getByText(/ya no está disponible para reproducción ni descarga/)).toBeTruthy();
    expect(screen.queryByRole("button", { name: "Previsualizar" })).toBeNull();
    expect(screen.queryByRole("button", { name: "Exportar WebM" })).toBeNull();
    view.unmount();
  });
});
