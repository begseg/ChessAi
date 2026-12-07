import { act, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { createRef } from "react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { JitsiMeetingPanel, type JitsiMeetingPanelHandle } from "./JitsiMeetingPanel";

describe("JitsiMeetingPanel", () => {
  afterEach(() => {
    vi.useRealTimers();
    vi.unstubAllGlobals();
    document.getElementById("chess-jitsi-external-api")?.remove();
  });

  it("aplica el timeout aunque el script del proveedor no llegue a cargar", async () => {
    vi.useFakeTimers();
    const sessionId = "c91ae3f3-48e5-40f3-8d2d-482e655eb55e";
    render(<JitsiMeetingPanel session={{ id: sessionId, status: "Open", meetingUrl: `https://jitsi.example.test/XT.Lexon.Session.C_8387ef37d63c4b8f9107aec68a72db76_S_${sessionId.replaceAll("-", "")}` }} />);
    await act(async () => { vi.advanceTimersByTime(20_000); });
    expect(screen.getByText("La conexión excedió 20 segundos.")).toBeTruthy();
    expect(screen.getByRole("button", { name: "Reintentar conexión" })).toBeTruthy();
  });

  it("no carga proveedor para una sesión que aún no está abierta", () => {
    render(<JitsiMeetingPanel session={{ id: "c91ae3f3-48e5-40f3-8d2d-482e655eb55e", status: "Scheduled", meetingUrl: "https://jitsi.example.test/XT.Lexon.Session.C_8387ef37d63c4b8f9107aec68a72db76_S_c91ae3f348e548f38d2d482e655eb55e" }} />);
    expect(screen.getByText("La videollamada estará disponible cuando el aula esté abierta.")).toBeTruthy();
    expect(document.getElementById("chess-jitsi-external-api")).toBeNull();
  });

  it("monta únicamente la sala HTTPS emitida para la sesión y libera el adaptador", async () => {
    const dispose = vi.fn();
    const executeCommand = vi.fn();
    const onConnected = vi.fn();
    let joined: (() => void) | undefined;
    const Jitsi = vi.fn(function JitsiMock() { return { dispose, executeCommand, addListener: vi.fn((event: string, handler: () => void) => { if (event === "videoConferenceJoined") joined = handler; }) }; });
    vi.stubGlobal("JitsiMeetExternalAPI", Jitsi);
    const sessionId = "c91ae3f3-48e5-40f3-8d2d-482e655eb55e";
    const session = { id: sessionId, status: "Open", meetingUrl: `https://jitsi.example.test/XT.Lexon.Session.C_8387ef37d63c4b8f9107aec68a72db76_S_${sessionId.replaceAll("-", "")}` };
    const view = render(<JitsiMeetingPanel session={session} displayName="Docente local" onConnected={onConnected} />);
    await waitFor(() => expect(Jitsi).toHaveBeenCalledWith("jitsi.example.test", expect.objectContaining({ roomName: `XT.Lexon.Session.C_8387ef37d63c4b8f9107aec68a72db76_S_${sessionId.replaceAll("-", "")}`, userInfo: { displayName: "Docente local" } })));
    joined?.();
    expect(onConnected).toHaveBeenCalledOnce();
    expect(await screen.findByText("Conectado · micrófono activo · cámara apagada.")).toBeTruthy();
    fireEvent.click(screen.getByRole("button", { name: "Desactivar micrófono" }));
    fireEvent.click(screen.getByRole("button", { name: "Activar cámara" }));
    fireEvent.click(screen.getByRole("button", { name: "Compartir pantalla" }));
    expect(executeCommand).toHaveBeenNthCalledWith(1, "toggleAudio");
    expect(executeCommand).toHaveBeenNthCalledWith(2, "toggleVideo");
    expect(executeCommand).toHaveBeenNthCalledWith(3, "toggleShareScreen");
    view.unmount();
    expect(executeCommand).toHaveBeenNthCalledWith(4, "hangup");
    expect(dispose).toHaveBeenCalledOnce();
  });

  it("permite al docente preconectarse sin publicar todavía la transmisión", async () => {
    const listeners = new Map<string, () => void>();
    const Jitsi = vi.fn(function JitsiMock() { return { dispose: vi.fn(), executeCommand: vi.fn(), addListener: vi.fn((event: string, handler: () => void) => listeners.set(event, handler)) }; });
    vi.stubGlobal("JitsiMeetExternalAPI", Jitsi);
    const sessionId = "c91ae3f3-48e5-40f3-8d2d-482e655eb55e";
    const session = { id: sessionId, status: "Open", transmissionActive: false, meetingUrl: `https://jitsi.example.test/XT.Lexon.Session.C_8387ef37d63c4b8f9107aec68a72db76_S_${sessionId.replaceAll("-", "")}` };
    const onConnected = vi.fn();

    render(<JitsiMeetingPanel session={session} role="trainer" allowInactiveMeeting onConnected={onConnected} />);

    await waitFor(() => expect(Jitsi).toHaveBeenCalledOnce());
    expect(onConnected).not.toHaveBeenCalled();
    listeners.get("videoConferenceJoined")?.();
    expect(onConnected).toHaveBeenCalledOnce();
  });

  it("mantiene oculta la conexión de solo audio del alumno y permite controlarla desde la barra del aula", async () => {
    const listeners = new Map<string, (payload?: Record<string, unknown>) => void>();
    const executeCommand = vi.fn();
    const Jitsi = vi.fn(function JitsiMock() { return { dispose: vi.fn(), executeCommand, addListener: vi.fn((event: string, handler: (payload?: Record<string, unknown>) => void) => listeners.set(event, handler)) }; });
    vi.stubGlobal("JitsiMeetExternalAPI", Jitsi);
    const sessionId = "c91ae3f3-48e5-40f3-8d2d-482e655eb55e";
    const session = { id: sessionId, status: "Open", transmissionActive: false, meetingUrl: `https://jitsi.example.test/XT.Lexon.Session.C_8387ef37d63c4b8f9107aec68a72db76_S_${sessionId.replaceAll("-", "")}` };
    const control = createRef<JitsiMeetingPanelHandle>();

    render(<JitsiMeetingPanel ref={control} session={session} role="student" allowInactiveMeeting microphoneAuthorized />);

    await waitFor(() => expect(Jitsi).toHaveBeenCalledWith("jitsi.example.test", expect.objectContaining({ configOverwrite: expect.objectContaining({ startAudioOnly: true, startWithAudioMuted: true }) })));
    expect(screen.getByRole("region", { name: "Conexión de audio del aula" })).toHaveClass("is-audio-only");
    await act(async () => { listeners.get("videoConferenceJoined")?.(); });
    expect(control.current?.toggleMicrophone()).toBe(true);
    expect(executeCommand).toHaveBeenCalledWith("toggleAudio");
  });

  it("aplica el primer clic de micrófono cuando la sala termina de conectarse", async () => {
    const listeners = new Map<string, (payload?: Record<string, unknown>) => void>();
    const executeCommand = vi.fn();
    const Jitsi = vi.fn(function JitsiMock() { return { dispose: vi.fn(), executeCommand, addListener: vi.fn((event: string, handler: (payload?: Record<string, unknown>) => void) => listeners.set(event, handler)) }; });
    vi.stubGlobal("JitsiMeetExternalAPI", Jitsi);
    const sessionId = "c91ae3f3-48e5-40f3-8d2d-482e655eb55e";
    const control = createRef<JitsiMeetingPanelHandle>();
    const onConnected = vi.fn(() => control.current?.toggleMicrophone());

    render(<JitsiMeetingPanel ref={control} session={{ id: sessionId, status: "Open", meetingUrl: `https://jitsi.example.test/XT.Lexon.Session.C_8387ef37d63c4b8f9107aec68a72db76_S_${sessionId.replaceAll("-", "")}` }} role="student" microphoneAuthorized onConnected={onConnected} />);

    await waitFor(() => expect(Jitsi).toHaveBeenCalledOnce());
    await act(async () => { listeners.get("videoConferenceJoined")?.(); });
    expect(onConnected).toHaveBeenCalledOnce();
    expect(executeCommand).toHaveBeenCalledWith("toggleAudio");
  });

  it("permite reintentar la carga del proveedor sin modificar la sala emitida", async () => {
    const sessionId = "c91ae3f3-48e5-40f3-8d2d-482e655eb55e";
    const session = { id: sessionId, status: "Open", meetingUrl: `https://jitsi.example.test/XT.Lexon.Session.C_8387ef37d63c4b8f9107aec68a72db76_S_${sessionId.replaceAll("-", "")}` };
    render(<JitsiMeetingPanel session={session} />);
    const script = document.getElementById("chess-jitsi-external-api") as HTMLScriptElement;
    const originalSource = script.src;
    fireEvent.error(script);
    expect(await screen.findByRole("button", { name: "Reintentar conexión" })).toBeTruthy();
    fireEvent.click(screen.getByRole("button", { name: "Reintentar conexión" }));
    expect(await screen.findByText("Conectando a la sala autorizada…")).toBeTruthy();
    const replacement = document.getElementById("chess-jitsi-external-api") as HTMLScriptElement;
    expect(replacement).not.toBe(script);
    expect(replacement.src).toBe(originalSource);
    expect(replacement.dataset.jitsiState).toBe("loading");
  });

  it("descarta un cargador perteneciente a otro proveedor y mantiene la sala canónica", async () => {
    const foreign = document.createElement("script");
    foreign.id = "chess-jitsi-external-api";
    foreign.src = "https://otro-jitsi.example.test/external_api.js";
    document.head.appendChild(foreign);
    const sessionId = "c91ae3f3-48e5-40f3-8d2d-482e655eb55e";
    const room = `XT.Lexon.Session.C_8387ef37d63c4b8f9107aec68a72db76_S_${sessionId.replaceAll("-", "")}`;
    render(<JitsiMeetingPanel session={{ id: sessionId, status: "Open", meetingUrl: `https://jitsi.example.test/${room}` }} />);
    const provider = document.getElementById("chess-jitsi-external-api") as HTMLScriptElement;
    expect(provider).not.toBe(foreign);
    expect(provider.src).toBe("https://jitsi.example.test/external_api.js");
  });

  it("mantiene silenciado al alumno hasta que el docente lo invita y reporta el estado", async () => {
    const executeCommand = vi.fn();
    const onRaiseHand = vi.fn();
    const onMicrophoneStateChanged = vi.fn();
    const listeners = new Map<string, (payload?: Record<string, unknown>) => void>();
    const Jitsi = vi.fn(function JitsiMock() { return { dispose: vi.fn(), executeCommand, addListener: vi.fn((event: string, handler: (payload?: Record<string, unknown>) => void) => listeners.set(event, handler)) }; });
    vi.stubGlobal("JitsiMeetExternalAPI", Jitsi);
    const sessionId = "c91ae3f3-48e5-40f3-8d2d-482e655eb55e";
    const session = { id: sessionId, status: "Open", meetingUrl: `https://jitsi.example.test/XT.Lexon.Session.C_8387ef37d63c4b8f9107aec68a72db76_S_${sessionId.replaceAll("-", "")}` };
    const view = render(<JitsiMeetingPanel session={session} role="student" onRaiseHand={onRaiseHand} onMicrophoneStateChanged={onMicrophoneStateChanged} />);
    await waitFor(() => expect(Jitsi).toHaveBeenCalledWith("jitsi.example.test", expect.objectContaining({ configOverwrite: expect.objectContaining({ startWithAudioMuted: true, startWithVideoMuted: true, toolbarButtons: [] }) })));
    listeners.get("videoConferenceJoined")?.();
    const microphone = await screen.findByRole("button", { name: "Activar micrófono" });
    expect(microphone).toHaveProperty("disabled", true);
    fireEvent.click(screen.getByRole("button", { name: "Solicitar participación" }));
    expect(onRaiseHand).toHaveBeenCalledOnce();

    view.rerender(<JitsiMeetingPanel session={session} role="student" microphoneAuthorized onRaiseHand={onRaiseHand} onMicrophoneStateChanged={onMicrophoneStateChanged} />);
    expect(screen.getByRole("button", { name: "Activar micrófono" })).toHaveProperty("disabled", false);
    expect(screen.queryByRole("button", { name: "Compartir pantalla" })).toBeNull();
    await act(async () => { listeners.get("audioMuteStatusChanged")?.({ muted: false }); });
    expect(onMicrophoneStateChanged).toHaveBeenCalledWith(true);
    expect(await screen.findByRole("button", { name: "Desactivar micrófono" })).toHaveAttribute("aria-pressed", "true");
  });

  it("expone el control de micrófono para la barra exterior del aula", async () => {
    const executeCommand = vi.fn();
    const listeners = new Map<string, (payload?: Record<string, unknown>) => void>();
    const Jitsi = vi.fn(function JitsiMock() { return { dispose: vi.fn(), executeCommand, addListener: vi.fn((event: string, handler: (payload?: Record<string, unknown>) => void) => listeners.set(event, handler)) }; });
    vi.stubGlobal("JitsiMeetExternalAPI", Jitsi);
    const sessionId = "c91ae3f3-48e5-40f3-8d2d-482e655eb55e";
    const control = createRef<JitsiMeetingPanelHandle>();
    render(<JitsiMeetingPanel ref={control} session={{ id: sessionId, status: "Open", meetingUrl: `https://jitsi.example.test/XT.Lexon.Session.C_8387ef37d63c4b8f9107aec68a72db76_S_${sessionId.replaceAll("-", "")}` }} />);
    await waitFor(() => expect(Jitsi).toHaveBeenCalledOnce());
    await act(async () => { listeners.get("videoConferenceJoined")?.(); });
    act(() => control.current?.toggleMicrophone());
    expect(executeCommand).toHaveBeenCalledWith("toggleAudio");
  });

  it("sincroniza al ingresar los estados reales de micrófono y cámara antes de mostrarlos", async () => {
    const listeners = new Map<string, (payload?: Record<string, unknown>) => void>();
    const executeCommand = vi.fn();
    const isAudioMuted = vi.fn().mockResolvedValue(true);
    const isVideoMuted = vi.fn().mockResolvedValue(false);
    const Jitsi = vi.fn(function JitsiMock() {
      return {
        dispose: vi.fn(),
        executeCommand,
        isAudioMuted,
        isVideoMuted,
        addListener: vi.fn((event: string, handler: (payload?: Record<string, unknown>) => void) => listeners.set(event, handler)),
      };
    });
    vi.stubGlobal("JitsiMeetExternalAPI", Jitsi);
    const sessionId = "c91ae3f3-48e5-40f3-8d2d-482e655eb55e";
    render(<JitsiMeetingPanel session={{ id: sessionId, status: "Open", meetingUrl: `https://jitsi.example.test/XT.Lexon.Session.C_8387ef37d63c4b8f9107aec68a72db76_S_${sessionId.replaceAll("-", "")}` }} />);

    await waitFor(() => expect(Jitsi).toHaveBeenCalledOnce());
    await act(async () => { listeners.get("videoConferenceJoined")?.(); });

    const microphone = await screen.findByRole("button", { name: "Activar micrófono" });
    const camera = await screen.findByRole("button", { name: "Desactivar cámara" });
    expect(isAudioMuted).toHaveBeenCalledOnce();
    expect(isVideoMuted).toHaveBeenCalledOnce();
    expect(microphone.getAttribute("aria-pressed")).toBe("false");
    expect(camera.getAttribute("aria-pressed")).toBe("true");

    fireEvent.click(microphone);
    expect(executeCommand).toHaveBeenCalledWith("toggleAudio");
    expect(screen.getByRole("button", { name: "Actualizando micrófono" }).getAttribute("aria-pressed")).toBe("false");
    await act(async () => { listeners.get("audioMuteStatusChanged")?.({ muted: false }); });
    expect(await screen.findByRole("button", { name: "Desactivar micrófono" })).toHaveAttribute("aria-pressed", "true");
  });

  it("refleja dispositivos no disponibles y errores de permisos sin fingir que están activos", async () => {
    const listeners = new Map<string, (payload?: Record<string, unknown>) => void>();
    const Jitsi = vi.fn(function JitsiMock() {
      return {
        dispose: vi.fn(),
        executeCommand: vi.fn(),
        addListener: vi.fn((event: string, handler: (payload?: Record<string, unknown>) => void) => listeners.set(event, handler)),
      };
    });
    vi.stubGlobal("JitsiMeetExternalAPI", Jitsi);
    const sessionId = "c91ae3f3-48e5-40f3-8d2d-482e655eb55e";
    render(<JitsiMeetingPanel session={{ id: sessionId, status: "Open", meetingUrl: `https://jitsi.example.test/XT.Lexon.Session.C_8387ef37d63c4b8f9107aec68a72db76_S_${sessionId.replaceAll("-", "")}` }} />);

    await waitFor(() => expect(Jitsi).toHaveBeenCalledOnce());
    await act(async () => {
      listeners.get("videoConferenceJoined")?.();
      listeners.get("audioAvailabilityChanged")?.({ available: false });
      listeners.get("cameraError")?.({ type: "permission_denied" });
    });

    const microphone = await screen.findByRole("button", { name: "Micrófono no disponible" });
    const camera = await screen.findByRole("button", { name: "Cámara no disponible" });
    expect(microphone).toHaveProperty("disabled", true);
    expect(camera).toHaveProperty("disabled", true);
    expect(microphone.getAttribute("aria-pressed")).toBe("false");
    expect(camera.getAttribute("aria-pressed")).toBe("false");
    expect(screen.getByText("Jitsi no pudo acceder a la cámara. Revisa el permiso del navegador.")).toBeTruthy();
  });

  it("confirma con Jitsi el inicio y fin de la presentación del docente", async () => {
    const listeners = new Map<string, (payload?: Record<string, unknown>) => void>();
    const executeCommand = vi.fn();
    const onScreenSharingStateChanged = vi.fn();
    const Jitsi = vi.fn(function JitsiMock() {
      return {
        dispose: vi.fn(),
        executeCommand,
        addListener: vi.fn((event: string, handler: (payload?: Record<string, unknown>) => void) => listeners.set(event, handler)),
      };
    });
    vi.stubGlobal("JitsiMeetExternalAPI", Jitsi);
    const sessionId = "c91ae3f3-48e5-40f3-8d2d-482e655eb55e";
    render(<JitsiMeetingPanel session={{ id: sessionId, status: "Open", meetingUrl: `https://jitsi.example.test/XT.Lexon.Session.C_8387ef37d63c4b8f9107aec68a72db76_S_${sessionId.replaceAll("-", "")}` }} onScreenSharingStateChanged={onScreenSharingStateChanged} />);

    await waitFor(() => expect(Jitsi).toHaveBeenCalledOnce());
    await act(async () => { listeners.get("videoConferenceJoined")?.(); });
    fireEvent.click(await screen.findByRole("button", { name: "Compartir pantalla" }));
    expect(executeCommand).toHaveBeenCalledWith("toggleShareScreen");
    expect(screen.getByRole("button", { name: "Seleccionando pantalla" })).toHaveAttribute("aria-busy", "true");

    await act(async () => { listeners.get("screenSharingStatusChanged")?.({ on: true, details: { sourceType: "window" } }); });
    expect(await screen.findByRole("button", { name: "Dejar de compartir pantalla" })).toHaveAttribute("aria-pressed", "true");
    expect(screen.getByText("Presentación activa · fuente: window")).toBeTruthy();
    expect(onScreenSharingStateChanged).toHaveBeenCalledWith(true);

    fireEvent.click(screen.getByRole("button", { name: "Dejar de compartir pantalla" }));
    expect(screen.getByRole("button", { name: "Finalizando presentación" })).toHaveAttribute("aria-busy", "true");
    await act(async () => { listeners.get("screenSharingStatusChanged")?.({ on: false }); });
    expect(await screen.findByRole("button", { name: "Compartir pantalla" })).toHaveAttribute("aria-pressed", "false");
    expect(onScreenSharingStateChanged).toHaveBeenLastCalledWith(false);
    expect(screen.queryByText(/No se inició la presentación/)).toBeNull();
  });

  it("muestra al alumno una presentación remota sin exponerle el control docente", async () => {
    const listeners = new Map<string, (payload?: Record<string, unknown>) => void>();
    const Jitsi = vi.fn(function JitsiMock() {
      return {
        dispose: vi.fn(),
        executeCommand: vi.fn(),
        addListener: vi.fn((event: string, handler: (payload?: Record<string, unknown>) => void) => listeners.set(event, handler)),
      };
    });
    vi.stubGlobal("JitsiMeetExternalAPI", Jitsi);
    const sessionId = "c91ae3f3-48e5-40f3-8d2d-482e655eb55e";
    render(<JitsiMeetingPanel role="student" session={{ id: sessionId, status: "Open", meetingUrl: `https://jitsi.example.test/XT.Lexon.Session.C_8387ef37d63c4b8f9107aec68a72db76_S_${sessionId.replaceAll("-", "")}` }} />);

    await waitFor(() => expect(Jitsi).toHaveBeenCalledOnce());
    await act(async () => {
      listeners.get("videoConferenceJoined")?.();
      listeners.get("contentSharingParticipantsChanged")?.({ data: ["teacher-id"] });
    });

    expect(await screen.findByText("El docente está compartiendo pantalla.")).toBeTruthy();
    expect(screen.getByText(/viendo pantalla compartida/)).toBeTruthy();
    expect(screen.queryByRole("button", { name: "Compartir pantalla" })).toBeNull();
  });

  it("mantiene la videollamada conectada si se cancela o deniega compartir pantalla", async () => {
    const listeners = new Map<string, (payload?: Record<string, unknown>) => void>();
    const Jitsi = vi.fn(function JitsiMock() {
      return {
        dispose: vi.fn(),
        executeCommand: vi.fn(),
        addListener: vi.fn((event: string, handler: (payload?: Record<string, unknown>) => void) => listeners.set(event, handler)),
      };
    });
    vi.stubGlobal("JitsiMeetExternalAPI", Jitsi);
    const sessionId = "c91ae3f3-48e5-40f3-8d2d-482e655eb55e";
    render(<JitsiMeetingPanel session={{ id: sessionId, status: "Open", meetingUrl: `https://jitsi.example.test/XT.Lexon.Session.C_8387ef37d63c4b8f9107aec68a72db76_S_${sessionId.replaceAll("-", "")}` }} />);

    await waitFor(() => expect(Jitsi).toHaveBeenCalledOnce());
    await act(async () => { listeners.get("videoConferenceJoined")?.(); });
    fireEvent.click(await screen.findByRole("button", { name: "Compartir pantalla" }));
    await act(async () => { listeners.get("errorOccurred")?.({ type: "screen_share_permission_denied" }); });

    expect(await screen.findByText("No se pudo compartir la pantalla. Revisa el permiso del navegador y vuelve a intentarlo.")).toBeTruthy();
    expect(screen.getByRole("button", { name: "Compartir pantalla" })).toHaveProperty("disabled", false);
    expect(screen.queryByRole("button", { name: "Reintentar conexión" })).toBeNull();
  });

  it("aplica el modo expandido sincronizado y reserva su control al docente", async () => {
    const listeners = new Map<string, (payload?: Record<string, unknown>) => void>();
    const onExpandedChange = vi.fn();
    const Jitsi = vi.fn(function JitsiMock() {
      return {
        dispose: vi.fn(),
        executeCommand: vi.fn(),
        addListener: vi.fn((event: string, handler: (payload?: Record<string, unknown>) => void) => listeners.set(event, handler)),
      };
    });
    vi.stubGlobal("JitsiMeetExternalAPI", Jitsi);
    const sessionId = "c91ae3f3-48e5-40f3-8d2d-482e655eb55e";
    const session = { id: sessionId, status: "Open", meetingUrl: `https://jitsi.example.test/XT.Lexon.Session.C_8387ef37d63c4b8f9107aec68a72db76_S_${sessionId.replaceAll("-", "")}` };
    const view = render(<JitsiMeetingPanel session={session} expanded={false} onExpandedChange={onExpandedChange} />);

    await waitFor(() => expect(Jitsi).toHaveBeenCalledOnce());
    await act(async () => { listeners.get("videoConferenceJoined")?.(); });
    fireEvent.click(await screen.findByRole("button", { name: "Expandir video para todos" }));
    expect(onExpandedChange).toHaveBeenCalledWith(true);

    view.rerender(<JitsiMeetingPanel session={session} expanded onExpandedChange={onExpandedChange} />);
    const panel = screen.getByRole("region", { name: "Videollamada Jitsi" });
    expect(panel.classList.contains("is-expanded")).toBe(true);
    expect(panel.getAttribute("data-presentation-mode")).toBe("expanded");
    expect(screen.getByRole("button", { name: "Contraer video para todos" })).toHaveAttribute("aria-pressed", "true");
    fireEvent.click(screen.getByRole("button", { name: "Contraer video para todos" }));
    expect(onExpandedChange).toHaveBeenLastCalledWith(false);

    view.rerender(<JitsiMeetingPanel session={session} role="student" expanded />);
    expect(screen.getByRole("region", { name: "Videollamada Jitsi" }).classList.contains("is-expanded")).toBe(true);
    expect(screen.queryByRole("button", { name: /video para todos/i })).toBeNull();
  });
});
