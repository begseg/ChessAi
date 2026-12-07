import { configureStore } from "@reduxjs/toolkit";
import { Provider } from "react-redux";
import { act, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { MemoryRouter, Route, Routes, useNavigate } from "react-router-dom";
import { afterEach, describe, expect, it, vi } from "vitest";
import { authReducer } from "../features/auth/authSlice";
import { GameReplayPage } from "./GameReplayPage";

const { connection, feedback, get, post } = vi.hoisted(() => ({
  connection: {
    on: vi.fn(),
    off: vi.fn(),
    onreconnecting: vi.fn(),
    onreconnected: vi.fn(),
    onclose: vi.fn(),
    invoke: vi.fn().mockResolvedValue(undefined),
    start: vi.fn().mockResolvedValue(undefined),
    stop: vi.fn().mockResolvedValue(undefined),
    state: "Connected",
  },
  feedback: { success: vi.fn(), error: vi.fn(), info: vi.fn(), confirm: vi.fn().mockResolvedValue(true) },
  get: vi.fn(),
  post: vi.fn(),
}));

vi.mock("@microsoft/signalr", () => ({
  HubConnectionBuilder: class {
    withUrl() {
      return this;
    }
    withAutomaticReconnect() {
      return this;
    }
    configureLogging() {
      return this;
    }
    build() {
      return connection;
    }
  },
  LogLevel: { Warning: 2 },
}));
vi.mock("../components/FeedbackDialog", () => ({
  useFeedback: () => feedback,
}));
vi.mock("../features/chess/ClassroomChessBoard", () => ({
  ClassroomChessBoard: ({
    fen,
    onMove,
    onPremoveIntent,
    premoveEnabled,
    premove,
    premoveOrigin,
    onPremoveCancel,
    displayOrientation,
    whitePlayerName,
    whitePlayerDetail,
    whitePlayerClock,
    blackPlayerName,
    blackPlayerDetail,
    blackPlayerClock,
    activePlayerColor,
    playerClockStatus,
    readOnly,
    opponentPreferences,
    opponentColor,
  }: {
    fen: string;
    onMove?: (
      from: string,
      to: string,
      promotion: string | undefined,
      revision: number,
    ) => Promise<unknown>;
    onPremoveIntent?: (from: string, to: string, promotion?: string) => void;
    premoveEnabled?: boolean;
    premove?: { from: string; to: string } | null;
    premoveOrigin?: string | null;
    onPremoveCancel?: (from: string) => void;
    displayOrientation?: string;
    whitePlayerName?: string;
    whitePlayerDetail?: string;
    whitePlayerClock?: string;
    blackPlayerName?: string;
    blackPlayerDetail?: string;
    blackPlayerClock?: string;
    activePlayerColor?: string | null;
    playerClockStatus?: string;
    readOnly?: boolean;
    opponentPreferences?: { pieceSize?: number; boardCoordinates?: string };
    opponentColor?: string | null;
  }) => (
    <>
      <output data-testid="board">{fen}</output>
      <output data-testid="board-identity" data-orientation={displayOrientation} data-active-color={activePlayerColor ?? ""} data-read-only={String(Boolean(readOnly))}>{whitePlayerName}|{whitePlayerDetail}|{whitePlayerClock}|{blackPlayerName}|{blackPlayerDetail}|{blackPlayerClock}|{playerClockStatus}</output>
      <output data-testid="opponent-appearance" data-opponent-color={opponentColor ?? ""} data-piece-size={opponentPreferences?.pieceSize ?? ""}>{opponentPreferences?.boardCoordinates ?? ""}</output>
      {premove && <output data-testid="premove-projection">{premove.from}→{premove.to}</output>}
      {onMove && (
        <button
          type="button"
          onClick={() =>
            void onMove("e2", "e4", undefined, 0).catch(() =>
              feedback.error(
                "No se pudo aplicar la jugada",
                "Actualiza el tablero e inténtalo nuevamente.",
              ),
            )
          }
        >
          Mover e4
        </button>
      )}
      {premoveEnabled && onPremoveIntent && (
        <>
          <button type="button" onClick={() => onPremoveIntent("e7", "e5")}>Premover e7 e5</button>
          <button type="button" onClick={() => onPremoveIntent("g8", "f6")}>Premover g8 f6</button>
          <button type="button" onClick={() => onPremoveIntent("a7", "a8", "q")}>Premover a7 a8 dama</button>
          {premoveOrigin && onPremoveCancel && <button type="button" onDoubleClick={() => onPremoveCancel(premoveOrigin)}>Dobleclic {premoveOrigin}</button>}
        </>
      )}
    </>
  ),
}));
vi.mock("../features/chess/GlobalBoardSettingsDialog", () => ({
  GlobalBoardSettingsDialog: ({ open, onClose }: { open: boolean; onClose: () => void }) =>
    open ? (
      <section role="dialog" aria-label="Configuración del tablero">
        <button type="button" onClick={onClose}>Cerrar configuración</button>
      </section>
    ) : null,
}));
vi.mock("../features/chess/ClassroomAnalysisPanel", () => ({
  ClassroomAnalysisPanel: ({ fen }: { fen: string }) => <output data-testid="inline-game-analysis">{fen}</output>,
}));
vi.mock("../infrastructure/http/apiClient", () => ({
  apiClient: { get, post },
}));

type ReplayGameFixture = {
  id: string;
  whitePlayerId: string;
  blackPlayerId: string;
  whitePlayer?: { userId: string; displayName: string; avatarUrl?: string };
  blackPlayer?: { userId: string; displayName: string; avatarUrl?: string };
  variant: string;
  timeControl: string;
  status: string;
  initialFen: string;
  currentFen: string;
  pgn: string;
  expectedPly: number;
  revision: number;
  result: string;
  terminationReason?: string;
  whiteRatingChange?: { previousRating: number; newRating: number; delta: number } | null;
  blackRatingChange?: { previousRating: number; newRating: number; delta: number } | null;
  tournamentId?: string;
  tournamentName?: string;
  whiteTimeMs: number;
  blackTimeMs: number;
  moves: {
    ply: number;
    playerId: string;
    san: string;
    fenAfter: string;
    createdAtUtc: string;
  }[];
};

const game: ReplayGameFixture = {
  id: "game-1",
  whitePlayerId: "white-1",
  blackPlayerId: "black-1",
  whitePlayer: {
    userId: "white-1",
    displayName: "Blancas históricas",
    avatarUrl: "/uploads/avatars/white/avatar.webp",
  },
  blackPlayer: { userId: "black-1", displayName: "Negras históricas" },
  variant: "standard",
  timeControl: "5+3",
  status: "Finished",
  initialFen: "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1",
  currentFen: "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1",
  pgn: "",
  expectedPly: 0,
  revision: 2,
  result: "1-0",
  whiteTimeMs: 300000,
  blackTimeMs: 300000,
  moves: [],
};
const afterE4Fen = "rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq - 0 1";
const e4Move = { ply: 1, playerId: "white-1", san: "e4", fenAfter: afterE4Fen, createdAtUtc: "2026-11-04T00:00:00Z" };

function renderReplay(value = game, userId = "white-1") {
  const store = configureStore({
    reducer: { auth: authReducer },
    preloadedState: {
      auth: {
        user: {
          userId,
          email: `${userId}@local.test`,
          displayName: userId === "black-1" ? "Negras" : "Blancas",
          roles: ["Player"],
        },
        accessToken: "test-token",
        status: "authenticated" as const,
        error: null,
        preferences: {
          boardOrientation: "White" as const,
          reducedMotion: false,
        },
      },
    },
  });
  return render(
    <Provider store={store}>
      <MemoryRouter initialEntries={[`/jugar/partidas/${value.id}`]}>
        <Routes>
          <Route path="/jugar/partidas/:gameId" element={<GameReplayPage />} />
        </Routes>
      </MemoryRouter>
    </Provider>,
  );
}

function RouteSwitch() {
  const navigate = useNavigate();
  return (
    <button type="button" onClick={() => navigate("/jugar/partidas/game-2")}>
      Cambiar partida
    </button>
  );
}

afterEach(() => {
  globalThis.localStorage.clear();
  get.mockReset();
  post.mockReset();
  connection.on.mockClear();
  connection.off.mockClear();
  connection.onreconnecting.mockClear();
  connection.onreconnected.mockClear();
  connection.onclose.mockClear();
  connection.invoke.mockClear();
  connection.start.mockClear();
  connection.stop.mockClear();
  feedback.success.mockClear();
  feedback.error.mockClear();
  feedback.info.mockClear();
});

describe("GameReplayPage rematch", () => {
  it("replaces the pending premove instead of retaining a queue", async () => {
    const waitingBlack = { ...game, status: "Active", result: "", expectedPly: 0 };
    get.mockImplementation((path: string) => Promise.resolve({ data: path === `/games/${game.id}` ? waitingBlack : [] }));
    renderReplay(waitingBlack, "black-1");

    fireEvent.click(await screen.findByRole("button", { name: "Premover e7 e5" }));
    expect(screen.getByText("Premovimiento preparado: e7 → e5")).toBeInTheDocument();

    fireEvent.click(screen.getByRole("button", { name: "Premover g8 f6" }));
    expect(screen.getByText("Premovimiento preparado: g8 → f6")).toBeInTheDocument();
    expect(screen.queryByText("Premovimiento preparado: e7 → e5")).not.toBeInTheDocument();
  });

  it("cancels a pending premove through the accessible control and the origin double-click", async () => {
    const waitingBlack = { ...game, status: "Active", result: "", expectedPly: 0 };
    get.mockImplementation((path: string) => Promise.resolve({ data: path === `/games/${game.id}` ? waitingBlack : [] }));
    renderReplay(waitingBlack, "black-1");

    fireEvent.click(await screen.findByRole("button", { name: "Premover e7 e5" }));
    fireEvent.click(screen.getByRole("button", { name: "Cancelar premovimiento" }));
    expect(screen.queryByText("Premovimiento preparado: e7 → e5")).not.toBeInTheDocument();

    fireEvent.click(screen.getByRole("button", { name: "Premover e7 e5" }));
    fireEvent.doubleClick(screen.getByRole("button", { name: "Dobleclic e7" }));
    expect(screen.queryByText("Premovimiento preparado: e7 → e5")).not.toBeInTheDocument();
  });

  it("preserves the selected promotion in the premove sent after the rival snapshot", async () => {
    const waitingWhite = {
      ...game,
      status: "Active",
      result: "",
      expectedPly: 1,
      revision: 1,
      initialFen: "4k3/P7/8/8/8/8/4K3/8 w - - 0 1",
      currentFen: "4k3/P7/8/8/8/3K4/8/8 b - - 1 1",
      moves: [{ ply: 1, playerId: "white-1", san: "Kd3", fenAfter: "4k3/P7/8/8/8/3K4/8/8 b - - 1 1", createdAtUtc: "2026-11-16T11:59:59Z" }],
    };
    const afterBlackMove = {
      ...waitingWhite,
      expectedPly: 2,
      revision: 2,
      currentFen: "8/P2k4/8/8/8/3K4/8/8 w - - 2 2",
      moves: [...waitingWhite.moves, { ply: 2, playerId: "black-1", san: "Kd7", fenAfter: "8/P2k4/8/8/8/3K4/8/8 w - - 2 2", createdAtUtc: "2026-11-16T12:00:00Z" }],
    };
    const afterPromotion = {
      ...afterBlackMove,
      expectedPly: 3,
      revision: 3,
      currentFen: "Q7/3k4/8/8/8/3K4/8/8 b - - 0 2",
      moves: [...afterBlackMove.moves, { ply: 3, playerId: "white-1", san: "a8=Q", fenAfter: "Q7/3k4/8/8/8/3K4/8/8 b - - 0 2", createdAtUtc: "2026-11-16T12:00:01Z" }],
    };
    get.mockImplementation((path: string) => Promise.resolve({ data: path === `/games/${game.id}` ? waitingWhite : [] }));
    post.mockResolvedValue({ data: afterPromotion });
    renderReplay(waitingWhite, "white-1");

    fireEvent.click(await screen.findByRole("button", { name: "Premover a7 a8 dama" }));
    expect(screen.getByText("Premovimiento preparado: a7 → a8=Q")).toBeInTheDocument();
    const updatedHandler = connection.on.mock.calls.find(([name]) => name === "game.updated")?.[1] as ((event: unknown) => void) | undefined;
    await act(async () => {
      updatedHandler?.({ eventName: "game.updated", version: 1, eventId: "premove-promotion-1", occurredAtUtc: "2026-11-16T12:00:00Z", payload: afterBlackMove });
    });

    await waitFor(() => expect(post).toHaveBeenCalledWith(
      `/games/${game.id}/moves`,
      expect.objectContaining({ expectedPly: 2, from: "a7", to: "a8", promotion: "q" }),
    ));
  });

  it("submits one pending premove with the authoritative ply when the rival snapshot gives the turn", async () => {
    const waitingBlack = { ...game, status: "Active", result: "", expectedPly: 0, revision: 1 };
    const afterWhiteMove = {
      ...waitingBlack,
      expectedPly: 1,
      revision: 2,
      currentFen: "rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq - 0 1",
      moves: [{ ply: 1, playerId: "white-1", san: "e4", fenAfter: "rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq - 0 1", createdAtUtc: "2026-11-16T12:00:00Z" }],
    };
    const afterPremove = {
      ...afterWhiteMove,
      expectedPly: 2,
      revision: 3,
      currentFen: "rnbqkbnr/pppp1ppp/4p3/8/4P3/8/PPPP1PPP/RNBQKBNR w KQkq - 0 2",
      moves: [...afterWhiteMove.moves, { ply: 2, playerId: "black-1", san: "e5", fenAfter: "rnbqkbnr/pppp1ppp/4p3/8/4P3/8/PPPP1PPP/RNBQKBNR w KQkq - 0 2", createdAtUtc: "2026-11-16T12:00:01Z" }],
    };
    get.mockImplementation((path: string) => Promise.resolve({ data: path === `/games/${game.id}` ? waitingBlack : [] }));
    post.mockResolvedValue({ data: afterPremove });
    renderReplay(waitingBlack, "black-1");

    fireEvent.click(await screen.findByRole("button", { name: "Premover e7 e5" }));
    const updatedHandler = connection.on.mock.calls.find(([name]) => name === "game.updated")?.[1] as ((event: unknown) => void) | undefined;
    expect(updatedHandler).toBeDefined();

    await act(async () => {
      updatedHandler?.({ eventName: "game.updated", version: 1, eventId: "premove-turn-1", occurredAtUtc: "2026-11-16T12:00:00Z", payload: afterWhiteMove });
    });

    await waitFor(() => expect(post).toHaveBeenCalledWith(
      `/games/${game.id}/moves`,
      expect.objectContaining({ expectedPly: 1, from: "e7", to: "e5", promotion: undefined }),
    ));
    expect(post).toHaveBeenCalledTimes(1);
    expect(screen.queryByText("Premovimiento preparado: e7 → e5")).not.toBeInTheDocument();
  });

  it("recovers a rival move through authoritative reconciliation when the realtime event is missed", async () => {
    const waitingWhite = { ...game, status: "Active", result: "", expectedPly: 0, revision: 1 };
    const afterWhiteMove = {
      ...waitingWhite,
      expectedPly: 1,
      revision: 2,
      currentFen: afterE4Fen,
      moves: [e4Move],
    };
    let authoritative = waitingWhite;
    get.mockImplementation((path: string) => Promise.resolve({ data: path === `/games/${game.id}` ? authoritative : [] }));
    renderReplay(waitingWhite, "black-1");

    expect(await screen.findByTestId("board")).toHaveTextContent(waitingWhite.initialFen);
    authoritative = afterWhiteMove;
    await act(async () => document.dispatchEvent(new Event("visibilitychange")));

    await waitFor(() => expect(screen.getByTestId("board")).toHaveTextContent(afterE4Fen));
    expect(post).not.toHaveBeenCalled();
  });

  it("cancels a premove made invalid by the rival snapshot without calling the move endpoint", async () => {
    const waitingBlack = { ...game, status: "Active", result: "", expectedPly: 0, revision: 1 };
    const afterCapture = {
      ...waitingBlack,
      expectedPly: 1,
      revision: 2,
      // White's move removed the black pawn that had been selected on e7.
      currentFen: "4k3/4Q3/8/8/8/8/8/4K3 b - - 0 1",
      moves: [{ ply: 1, playerId: "white-1", san: "Qxe7+", fenAfter: "4k3/4Q3/8/8/8/8/8/4K3 b - - 0 1", createdAtUtc: "2026-11-16T12:00:00Z" }],
    };
    get.mockImplementation((path: string) => Promise.resolve({ data: path === `/games/${game.id}` ? waitingBlack : [] }));
    renderReplay(waitingBlack, "black-1");

    fireEvent.click(await screen.findByRole("button", { name: "Premover e7 e5" }));
    const updatedHandler = connection.on.mock.calls.find(([name]) => name === "game.updated")?.[1] as ((event: unknown) => void) | undefined;
    expect(updatedHandler).toBeDefined();

    await act(async () => {
      updatedHandler?.({ eventName: "game.updated", version: 1, eventId: "premove-invalid-1", occurredAtUtc: "2026-11-16T12:00:00Z", payload: afterCapture });
    });

    await waitFor(() => expect(screen.queryByText("Premovimiento preparado: e7 → e5")).not.toBeInTheDocument());
    expect(post).not.toHaveBeenCalled();
  });

  it("does not expose a premove gesture to a spectator or an unsupported variant", async () => {
    const waitingBlack = { ...game, status: "Active", result: "", expectedPly: 0 };
    get.mockImplementation((path: string) => Promise.resolve({ data: path === `/games/${game.id}` ? waitingBlack : [] }));
    const { unmount } = renderReplay(waitingBlack, "spectator-1");

    await screen.findByTestId("board");
    expect(screen.queryByRole("button", { name: "Premover e7 e5" })).toBeNull();
    unmount();

    const chess960 = { ...waitingBlack, variant: "Chess960" };
    get.mockImplementation((path: string) => Promise.resolve({ data: path === `/games/${game.id}` ? chess960 : [] }));
    renderReplay(chess960, "black-1");

    await screen.findByTestId("board");
    expect(screen.queryByRole("button", { name: "Premover e7 e5" })).toBeNull();
  });

  it("clears a dispatched premove after a server rejection and does not retry it", async () => {
    const waitingBlack = { ...game, status: "Active", result: "", expectedPly: 0, revision: 1 };
    const afterWhiteMove = {
      ...waitingBlack,
      expectedPly: 1,
      revision: 2,
      currentFen: "rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq - 0 1",
      moves: [{ ply: 1, playerId: "white-1", san: "e4", fenAfter: "rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq - 0 1", createdAtUtc: "2026-11-16T12:00:00Z" }],
    };
    // The recovery request following the rejected move can return the prior
    // snapshot. The local intent must still remain cleared.
    get.mockImplementation((path: string) => Promise.resolve({ data: path === `/games/${game.id}` ? waitingBlack : [] }));
    post.mockRejectedValueOnce({ response: { status: 409 } });
    renderReplay(waitingBlack, "black-1");

    fireEvent.click(await screen.findByRole("button", { name: "Premover e7 e5" }));
    expect(screen.getByTestId("premove-projection")).toHaveTextContent("e7→e5");
    const updatedHandler = connection.on.mock.calls.find(([name]) => name === "game.updated")?.[1] as ((event: unknown) => void) | undefined;
    await act(async () => {
      updatedHandler?.({ eventName: "game.updated", version: 1, eventId: "premove-rejected-1", occurredAtUtc: "2026-11-16T12:00:00Z", payload: afterWhiteMove });
    });

    await waitFor(() => expect(post).toHaveBeenCalledWith(
      `/games/${game.id}/moves`,
      expect.objectContaining({ expectedPly: 1, from: "e7", to: "e5" }),
    ));
    await waitFor(() => expect(screen.queryByTestId("premove-projection")).toBeNull());
    await act(async () => {
      updatedHandler?.({ eventName: "game.updated", version: 2, eventId: "premove-rejected-2", occurredAtUtc: "2026-11-16T12:00:01Z", payload: afterWhiteMove });
    });
    expect(post).toHaveBeenCalledTimes(1);
  });

  it("sends a game chat message with Enter from the chat field", async () => {
    const activeGame = { ...game, status: "Active" }
    get.mockImplementation((path: string) => Promise.resolve({ data: path === `/games/${activeGame.id}` ? activeGame : [] }))
    renderReplay(activeGame)

    fireEvent.click(await screen.findByRole("tab", { name: "Chat" }))
    const input = await screen.findByLabelText("Mensaje")
    connection.invoke.mockClear()
    fireEvent.change(input, { target: { value: "Hola rival" } })
    fireEvent.keyDown(input, { key: "Enter", isComposing: true })
    expect(connection.invoke).not.toHaveBeenCalled()
    fireEvent.keyDown(input, { key: "Enter" })

    await waitFor(() => expect(connection.invoke).toHaveBeenCalledWith("SendChatMessage", activeGame.id, "Hola rival"))
    expect(input).toHaveValue("")
    await waitFor(() => expect(input).toHaveFocus())
  })

  it("offers the exact legacy emoji palette and sends the selected emoji", async () => {
    const activeGame = { ...game, status: "Active" }
    get.mockImplementation((path: string) => Promise.resolve({ data: path === `/games/${activeGame.id}` ? activeGame : [] }))
    renderReplay(activeGame)

    fireEvent.click(await screen.findByRole("tab", { name: "Chat" }))
    const input = await screen.findByLabelText("Mensaje")
    fireEvent.click(screen.getByRole("button", { name: "Mostrar emojis" }))
    expect(screen.getByRole("group", { name: "Emojis del chat" }).querySelectorAll("button")).toHaveLength(20)
    fireEvent.click(screen.getByRole("button", { name: "Agregar emoji ♟️" }))

    expect(input).toHaveValue("♟️")
    expect(input).toHaveFocus()
    expect(screen.queryByRole("group", { name: "Emojis del chat" })).toBeNull()
    connection.invoke.mockClear()
    fireEvent.keyDown(input, { key: "Enter" })
    await waitFor(() => expect(connection.invoke).toHaveBeenCalledWith("SendChatMessage", activeGame.id, "♟️"))
  })

  it("renders incoming chat with the sender above the message, without a timestamp, and stores it per game", async () => {
    const activeGame = { ...game, status: "Active" }
    get.mockImplementation((path: string) => Promise.resolve({ data: path === `/games/${activeGame.id}` ? activeGame : [] }))
    renderReplay(activeGame)
    fireEvent.click(await screen.findByRole("tab", { name: "Chat" }))
    await screen.findByLabelText("Mensaje")

    const chatHandler = connection.on.mock.calls.find(([name]) => name === "game.chat")?.[1] as ((event: unknown) => void) | undefined
    const message = { gameId: activeGame.id, senderUserId: "black-1", senderName: "Negras históricas", text: "Hola desde legacy", sentAtUtc: "2026-11-25T12:00:00Z" }
    await act(async () => {
      chatHandler?.({ eventName: "game.chat", version: 1, eventId: "chat-1", occurredAtUtc: message.sentAtUtc, payload: message })
    })

    const chat = screen.getByRole("tabpanel", { name: "Chat de partida" })
    expect(chat.querySelector("time")).toBeNull()
    expect(screen.getByText("Negras históricas").nextElementSibling).toHaveTextContent("Hola desde legacy")
    await waitFor(() => expect(globalThis.localStorage.getItem(`chessface:game-chat:${activeGame.id}`)).toContain("Hola desde legacy"))
  })

  it("removes the ephemeral chat when the game finishes", async () => {
    const activeGame = { ...game, status: "Active" }
    const storageKey = `chessface:game-chat:${activeGame.id}`
    globalThis.localStorage.setItem(storageKey, JSON.stringify([{ gameId: activeGame.id, senderUserId: "black-1", senderName: "Negras", text: "Temporal", sentAtUtc: "2026-11-25T12:00:00Z" }]))
    get.mockImplementation((path: string) => Promise.resolve({ data: path === `/games/${activeGame.id}` ? activeGame : [] }))
    renderReplay(activeGame)
    expect(await screen.findByText("Temporal")).toBeInTheDocument()

    // The live effect is re-registered after the authoritative Active snapshot
    // arrives. Exercise the currently active handler, not the stale first mock
    // registration retained in the call history.
    const updatedHandler = connection.on.mock.calls.filter(([name]) => name === "game.updated").at(-1)?.[1] as ((event: unknown) => void) | undefined
    await act(async () => {
      updatedHandler?.({ eventName: "game.updated", version: 1, eventId: "game-finished-chat", occurredAtUtc: "2026-11-25T12:01:00Z", payload: { ...activeGame, status: "Finished", result: "1-0" } })
    })

    await waitFor(() => expect(globalThis.localStorage.getItem(storageKey)).toBeNull())
    expect(screen.queryByText("Temporal")).toBeNull()
    expect(screen.queryByRole("region", { name: "Chat de partida" })).toBeNull()
  })

  it("switches chat, moves, information and analysis in the board-height side tabs", async () => {
    const activeGame = { ...game, status: "Active" }
    get.mockImplementation((path: string) => Promise.resolve({ data: path === `/games/${activeGame.id}` ? activeGame : [] }))
    renderReplay(activeGame)
    const movesTab = await screen.findByRole("tab", { name: "Jugadas" })
    const chatTab = screen.getByRole("tab", { name: "Chat" })
    const infoTab = screen.getByRole("tab", { name: "Información" })
    const analysisTab = screen.getByRole("tab", { name: "Análisis" })
    expect(movesTab).toHaveAttribute("aria-selected", "true")
    fireEvent.click(chatTab)
    expect(chatTab).toHaveAttribute("aria-selected", "true")
    expect(screen.getByRole("tabpanel", { name: "Chat de partida" })).toBeVisible()
    fireEvent.click(infoTab)
    expect(screen.getByRole("tabpanel", { name: "Información de la partida" })).toBeVisible()
    fireEvent.click(analysisTab)
    expect(screen.getByRole("tabpanel", { name: "Análisis de la partida" })).toBeVisible()
  })

  it("uses the complete analysis area and previews replay positions without changing the board", async () => {
    const replayGame = {
      ...game,
      currentFen: afterE4Fen,
      pgn: "14... Nf5",
      expectedPly: 1,
      moves: [e4Move],
    }
    get.mockImplementation((path: string) => Promise.resolve({ data: path === `/games/${replayGame.id}` ? replayGame : [] }))
    renderReplay(replayGame)

    fireEvent.click(await screen.findByRole("tab", { name: "Análisis" }))

    expect(screen.getByRole("region", { name: "Posiciones de la partida" })).toBeVisible()
    expect(screen.getByRole("navigation", { name: "Navegación del análisis" })).toBeVisible()
    const move = screen.getByRole("treeitem", { name: "1. e4" })
    fireEvent.mouseEnter(move)
    expect(screen.getByRole("tooltip", { name: "Posición después de 1. e4" })).toBeInTheDocument()
    expect(screen.getByText("Pasa el mouse o enfoca una jugada para ver su miniatura.")).toBeInTheDocument()
    expect(screen.getByRole("link", { name: "Abrir análisis completo de la partida" })).toBeVisible()
  })

  it("shows the legacy viewer header and a recoverable state instead of leaving an inaccessible game loading forever", async () => {
    get.mockImplementation((path: string) =>
      path === `/games/${game.id}`
        ? Promise.reject({ response: { status: 403 } })
        : Promise.resolve({ data: [] }),
    );

    renderReplay();

    expect(
      await screen.findByRole("heading", {
        name: "No tienes acceso a esta partida",
      }),
    ).toBeTruthy();
    expect(screen.getByRole("button", { name: "Reintentar" })).toBeTruthy();
    expect(screen.getByRole("link", { name: "Volver a jugar" })).toHaveAttribute(
      "href",
      "/jugar",
    );
  });

  it("preserves legacy 1... notation when a custom initial FEN starts with black to move", async () => {
    const blackStartGame = {
      ...game,
      initialFen: "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR b KQkq - 0 1",
      currentFen: "fen-after-e5",
      expectedPly: 1,
      pgn: "1... e5",
      moves: [
        {
          ply: 1,
          playerId: "black-1",
          san: "e5",
          fenAfter: "fen-after-e5",
          createdAtUtc: "2026-11-13T00:00:00Z",
        },
      ],
    };
    get.mockImplementation((path: string) =>
      Promise.resolve({
        data: path === `/games/${game.id}` ? blackStartGame : [],
      }),
    );

    renderReplay(blackStartGame);

    expect(await screen.findByRole("heading", { name: "Ver partida" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "1... e5" })).toBeTruthy();
    expect(screen.getByText("1...")).toBeTruthy();
  });

  it("shows the server-projected names and managed avatar of both participants", async () => {
    get.mockImplementation((path: string) =>
      Promise.resolve({ data: path === `/games/${game.id}` ? game : [] }),
    );

    renderReplay();

    expect(await screen.findByText("Blancas históricas")).toBeTruthy();
    expect(screen.getByText("Negras históricas")).toBeTruthy();
    expect(screen.getAllByRole("presentation")[0]).toHaveAttribute(
      "src",
      "/uploads/avatars/white/avatar.webp",
    );
  });

  it("shows the opponent visual configuration only when the authenticated preference permits it", async () => {
    const configuredGame = {
      ...game,
      blackBoardAppearance: {
        pieceSize: 1.25,
        boardCoordinates: "Inner" as const,
      },
    };
    get.mockImplementation((path: string) =>
      Promise.resolve({
        data: path === `/games/${game.id}` ? configuredGame : [],
      }),
    );

    renderReplay(configuredGame);

    expect(
      await screen.findByText(
        "Configuración visual del rival: piezas 125% · coordenadas internas.",
      ),
    ).toBeTruthy();
    expect(screen.getByTestId("opponent-appearance")).toHaveAttribute("data-opponent-color", "b");
    expect(screen.getByTestId("opponent-appearance")).toHaveAttribute("data-piece-size", "1.25");
  });

  it("shows durable lifecycle timestamps when the server provides them", async () => {
    const historicalGame = {
      ...game,
      origin: "Tournament",
      isRated: true,
      lastMoveAtUtc: "2026-11-10T15:09:00Z",
      createdAtUtc: "2026-11-10T15:00:00Z",
      startedAtUtc: "2026-11-10T15:01:00Z",
      finishedAtUtc: "2026-11-10T15:10:00Z",
      terminationReason: "Resignation",
    };
    get.mockImplementation((path: string) =>
      Promise.resolve({
        data: path === `/games/${game.id}` ? historicalGame : [],
      }),
    );

    renderReplay(historicalGame);

    await screen.findByText(/Iniciada:/);
    expect(
      document.querySelector('time[datetime="2026-11-10T15:01:00Z"]'),
    ).toBeTruthy();
    expect(
      document.querySelector('time[datetime="2026-11-10T15:10:00Z"]'),
    ).toBeTruthy();
    expect(
      document.querySelector('time[datetime="2026-11-10T15:09:00Z"]'),
    ).toBeTruthy();
    expect(screen.getByText(/Origen: Tournament · Calificada/)).toBeTruthy();
    expect(screen.getByText(/Final: Abandono/)).toBeTruthy();
  });

  it("summarizes a completed result, termination and authoritative Elo outcome", async () => {
    const completedGame = {
      ...game,
      result: "0-1",
      isRated: true,
      terminationReason: "Timeout",
      whiteRatingChange: { previousRating: 1510, newRating: 1498, delta: -12 },
      blackRatingChange: { previousRating: 1490, newRating: 1502, delta: 12 },
    };
    get.mockImplementation((path: string) =>
      Promise.resolve({
        data: path === `/games/${game.id}` ? completedGame : [],
      }),
    );

    renderReplay(completedGame);

    expect(await screen.findByRole("heading", { name: "Resultado de la partida" })).toBeTruthy();
    expect(screen.getAllByText(/Ganan negras · Negras históricas/)).toHaveLength(2);
    expect(screen.getAllByText(/Tiempo agotado/)).toHaveLength(2);
    expect(screen.getByText(/Elo se liquidaron de forma autoritativa/)).toBeTruthy();
    expect(screen.getByText("Blancas · Blancas históricas")).toBeTruthy();
    expect(screen.getByText("Negras · Negras históricas")).toBeTruthy();
    expect(screen.getByText("Elo perdido -12")).toHaveClass("is-negative");
    expect(screen.getByText("Elo ganado +12")).toHaveClass("is-positive");
    expect(screen.getByText((_, element) => element?.textContent === "Elo actual 1498")).toBeTruthy();
    expect(screen.getByText((_, element) => element?.textContent === "Elo actual 1502")).toBeTruthy();
  });

  it("closes the finished result dialog and keeps the board available for review", async () => {
    get.mockImplementation((path: string) =>
      Promise.resolve({ data: path === `/games/${game.id}` ? game : [] }),
    );
    renderReplay();

    expect(await screen.findByRole("dialog", { name: /Ganan blancas/ })).toBeVisible();
    fireEvent.click(screen.getByRole("button", { name: "Cerrar resultado y revisar la partida" }));

    expect(screen.queryByRole("dialog", { name: /Ganan blancas/ })).toBeNull();
    expect(screen.getByTestId("board")).toBeVisible();
    expect(screen.getByTestId("board-identity")).toHaveAttribute("data-read-only", "true");
    expect(screen.getByRole("tab", { name: "Jugadas" })).toHaveAttribute("aria-selected", "true");
    fireEvent.click(screen.getByRole("tab", { name: "Análisis" }));
    expect(screen.getByRole("tabpanel", { name: "Análisis de la partida" })).toBeVisible();
  });

  it("opens analysis inside the same finished game instead of navigating away", async () => {
    const analyzedGame = { ...game, expectedPly: 1, currentFen: afterE4Fen, pgn: "1. e4", moves: [e4Move] };
    get.mockImplementation((path: string) =>
      Promise.resolve({ data: path === `/games/${game.id}` ? analyzedGame : [] }),
    );
    renderReplay(analyzedGame);

    fireEvent.click(await screen.findByRole("button", { name: "Analizar en esta partida" }));

    expect(screen.queryByRole("dialog")).toBeNull();
    expect(screen.getByRole("tab", { name: "Análisis" })).toHaveAttribute("aria-selected", "true");
    expect(screen.getByRole("tabpanel", { name: "Análisis de la partida" })).toBeVisible();
    expect(screen.getByTestId("inline-game-analysis")).toHaveTextContent(afterE4Fen);
    expect(screen.getByTestId("board")).toHaveTextContent(afterE4Fen);
  });

  it("exports the durable closure with a standard PGN termination tag", async () => {
    const timedOutGame = { ...game, terminationReason: "Timeout" };
    const createObjectUrl = vi
      .spyOn(URL, "createObjectURL")
      .mockImplementation(() => "blob:game-pgn");
    const revokeObjectUrl = vi
      .spyOn(URL, "revokeObjectURL")
      .mockImplementation(() => undefined);
    const click = vi
      .spyOn(HTMLAnchorElement.prototype, "click")
      .mockImplementation(() => undefined);
    get.mockImplementation((path: string) =>
      Promise.resolve({
        data: path === `/games/${game.id}` ? timedOutGame : [],
      }),
    );

    renderReplay(timedOutGame);
    fireEvent.click(await screen.findByRole("tab", { name: "Información" }));
    fireEvent.click(
      await screen.findByRole("button", { name: "Descargar PGN" }),
    );

    const exported = createObjectUrl.mock.calls[0]?.[0] as Blob;
    expect(await exported.text()).toContain('[Termination "time forfeit"]');
    createObjectUrl.mockRestore();
    revokeObjectUrl.mockRestore();
    click.mockRestore();
  });

  it("keeps a finished replay on HTTP and does not open a live game subscription", async () => {
    get.mockImplementation((path: string) =>
      Promise.resolve({ data: path === `/games/${game.id}` ? game : [] }),
    );

    renderReplay();

    await waitFor(() =>
      expect(
        screen.getByRole("button", { name: "Revancha" }),
      ).toBeTruthy(),
    );
    expect(connection.start).not.toHaveBeenCalled();
    expect(connection.invoke).not.toHaveBeenCalledWith("JoinGame", game.id);
  });

  it("offers draw through the authoritative game endpoint", async () => {
    const activeGame = { ...game, status: "Active", result: "", expectedPly: 4 };
    const offeredGame = {
      ...activeGame,
      revision: 3,
      drawOfferByPlayerId: "white-1",
      drawOfferCreatedAtUtc: "2026-11-10T15:00:00Z",
    };
    get.mockImplementation((path: string) =>
      Promise.resolve({ data: path === `/games/${game.id}` ? activeGame : [] }),
    );
    post.mockResolvedValueOnce({ data: offeredGame });

    renderReplay(activeGame);
    fireEvent.click(
      await screen.findByRole("button", { name: "Tablas" }),
    );

    await waitFor(() =>
      expect(post).toHaveBeenCalledWith(`/games/${game.id}/draw-offer`),
    );
    expect(feedback.info).toHaveBeenCalledWith(
      "Tablas ofrecidas",
      expect.stringContaining("rival"),
    );
    expect(screen.getByText(/Esperando que tu rival responda/)).toBeTruthy();
  });

  it("allows the player who offered tables to withdraw the pending request", async () => {
    const offeredGame = {
      ...game,
      status: "Active",
      result: "",
      expectedPly: 4,
      drawOfferByPlayerId: "white-1",
    };
    const resumedGame = { ...offeredGame, revision: 3, drawOfferByPlayerId: undefined };
    get.mockImplementation((path: string) =>
      Promise.resolve({ data: path === `/games/${game.id}` ? offeredGame : [] }),
    );
    post.mockResolvedValueOnce({ data: resumedGame });

    renderReplay(offeredGame);
    fireEvent.click(await screen.findByRole("button", { name: "Cancelar solicitud" }));

    await waitFor(() =>
      expect(post).toHaveBeenCalledWith(`/games/${game.id}/draw-offer/withdraw`),
    );
    expect(feedback.info).toHaveBeenCalledWith(
      "Oferta de tablas retirada",
      expect.stringContaining("continúa"),
    );
    expect(screen.queryByRole("button", { name: "Cancelar solicitud" })).toBeNull();
  });

  it("keeps the draw action unavailable until both players have made two moves", async () => {
    const openingGame = { ...game, status: "Active", result: "", expectedPly: 3 };
    get.mockImplementation((path: string) =>
      Promise.resolve({ data: path === `/games/${game.id}` ? openingGame : [] }),
    );

    renderReplay(openingGame);

    expect(await screen.findByText(/Las tablas se habilitan/)).toBeTruthy();
    expect(screen.queryByRole("button", { name: "Tablas" })).toBeNull();
  });

  it("does not expose player annulment or rematch actions for tournament games", async () => {
    const tournamentGame = {
      ...game,
      status: "Active",
      result: "",
      tournamentId: "tournament-1",
      tournamentName: "Copa ChessFace",
      expectedPly: 0,
    };
    get.mockImplementation((path: string) =>
      Promise.resolve({ data: path === `/games/${game.id}` ? tournamentGame : [] }),
    );

    renderReplay(tournamentGame);

    await screen.findByTestId("board");
    expect(document.querySelector(".legacy-gameviewer-page")).toHaveAttribute(
      "data-game-origin",
      "tournament",
    );
    expect(document.querySelector(".legacy-gameviewer-summary")).toBeNull();
    expect(screen.queryByRole("button", { name: "Anular" })).toBeNull();
    expect(screen.queryByRole("button", { name: "Revancha" })).toBeNull();
  });

  it("returns a completed tournament game to its tournament without withdrawing the player", async () => {
    const tournamentGame = {
      ...game,
      tournamentId: "tournament-1",
      tournamentName: "Copa ChessFace",
    };
    get.mockImplementation((path: string) =>
      Promise.resolve({ data: path === `/games/${game.id}` ? tournamentGame : [] }),
    );

    renderReplay(tournamentGame);

    expect(await screen.findByText(/Regresa al torneo para revisar partidas/)).toBeTruthy();
    const tournamentLinks = screen.getAllByRole("link", { name: "Volver al torneo" });
    expect(tournamentLinks).toHaveLength(2);
    tournamentLinks.forEach((link) => expect(link).toHaveAttribute("href", "/torneos/tournament-1"));
    expect(screen.getByRole("link", { name: "Salir a Jugar" })).toHaveAttribute("href", "/jugar");
    expect(screen.queryByRole("button", { name: "Revancha" })).toBeNull();
  });

  it("lets the other participant accept an authoritative draw offer", async () => {
    const offeredGame = {
      ...game,
      status: "Active",
      result: "",
      drawOfferByPlayerId: "white-1",
      drawOfferCreatedAtUtc: "2026-11-10T15:00:00Z",
    };
    const drawnGame = {
      ...offeredGame,
      revision: offeredGame.revision + 1,
      status: "Finished",
      result: "1/2-1/2",
      terminationReason: "DrawAgreement",
      drawOfferByPlayerId: undefined,
    };
    get.mockImplementation((path: string) =>
      Promise.resolve({
        data: path === `/games/${game.id}` ? offeredGame : [],
      }),
    );
    post.mockResolvedValueOnce({ data: drawnGame });

    renderReplay(offeredGame, "black-1");
    fireEvent.click(
      await screen.findByRole("button", { name: "Aceptar tablas" }),
    );

    await waitFor(() =>
      expect(post).toHaveBeenCalledWith(`/games/${game.id}/draw-offer/accept`),
    );
    expect(feedback.success).toHaveBeenCalledWith(
      "Tablas acordadas",
      expect.stringContaining("1/2-1/2"),
    );
    await waitFor(() =>
      expect(screen.queryByRole("button", { name: "Aceptar tablas" })).toBeNull(),
    );
  });

  it("freezes the player-facing clock and labels an administratively paused live game", async () => {
    const pausedGame = {
      ...game,
      status: "Active",
      result: "",
      isClockPaused: true,
      clockPausedAtUtc: "2026-11-10T15:00:00Z",
    };
    get.mockImplementation((path: string) =>
      Promise.resolve({ data: path === `/games/${game.id}` ? pausedGame : [] }),
    );

    renderReplay(pausedGame);

    await screen.findByTestId("live-game-accessibility-status");
    expect(document.querySelector(".legacy-gameviewer-summary")).toBeNull();
    expect(screen.getByTestId("board-identity")).toHaveTextContent("Blancas históricas|Tú · Blancas|05:00|Negras históricas|Negras|05:00|paused");
    expect(screen.getByTestId("board-identity")).toHaveAttribute("data-active-color", "");
  });

  it("identifies the authoritative player to move when the viewer is waiting", async () => {
    const activeGame = {
      ...game,
      status: "Active",
      result: "",
      expectedPly: 1,
      currentFen: afterE4Fen,
      moves: [e4Move],
    };
    get.mockImplementation((path: string) =>
      Promise.resolve({ data: path === `/games/${game.id}` ? activeGame : [] }),
    );

    renderReplay(activeGame, "white-1");

    expect(await screen.findByTestId("live-game-readiness")).toHaveTextContent(
      "Partida en vivo lista · Turno de Negras históricas",
    );
    expect(screen.getByTestId("live-game-accessibility-status")).toHaveClass("sr-only");
    expect(document.querySelector(".legacy-gameviewer-summary")).toBeNull();
    expect(screen.queryByRole("link", { name: "Analizar" })).toBeNull();
  });

  it("identifies the viewer, puts their color at the bottom and projects both player clocks", async () => {
    const activeGame = { ...game, status: "Active", result: "" };
    get.mockImplementation((path: string) => Promise.resolve({ data: path === `/games/${game.id}` ? activeGame : [] }));

    renderReplay(activeGame, "black-1");

    expect(await screen.findByTestId("game-player-identity")).toHaveTextContent("Juegas con negras · Negras históricas");
    expect(screen.getByTestId("game-move-integrity")).toHaveTextContent("Posición sincronizada · ply 0 · 0 jugadas");
    await waitFor(() => expect(screen.getByTestId("board-identity")).toHaveAttribute("data-orientation", "b"));
    expect(screen.getByTestId("board-identity")).toHaveAttribute("data-active-color", "w");
    expect(screen.getByTestId("board-identity")).toHaveTextContent("Blancas históricas|Blancas|05:00|Negras históricas|Tú · Negras|05:00|running");
  });

  it("shows an explicit non-participant identity instead of assigning a color", async () => {
    get.mockImplementation((path: string) => Promise.resolve({ data: path === `/games/${game.id}` ? game : [] }));
    renderReplay(game, "observer-1");

    expect(await screen.findByTestId("game-player-identity")).toHaveTextContent("Vista sin participación: no tienes un color asignado");
  });

  it("blocks a contradictory turn snapshot and offers authoritative recovery", async () => {
    const inconsistent = { ...game, status: "Active", result: "", expectedPly: 1 };
    get.mockImplementation((path: string) => Promise.resolve({ data: path === `/games/${game.id}` ? inconsistent : [] }));
    renderReplay(inconsistent, "white-1");

    expect(await screen.findByTestId("game-identity-warning")).toHaveTextContent("La cantidad de jugadas no coincide con el turno autoritativo");
    expect(screen.getByTestId("live-game-readiness")).toHaveTextContent("Estado desincronizado");
    expect(screen.getByTestId("game-move-integrity")).toHaveTextContent("Integridad pendiente · La cantidad de jugadas no coincide con el turno autoritativo");
    expect(screen.getByTestId("board-identity")).toHaveAttribute("data-read-only", "true");
    expect(screen.getByRole("button", { name: "Recuperar estado" })).toBeInTheDocument();
  });

  it("creates a persisted acceptance request instead of creating a unilateral rematch", async () => {
    get.mockImplementation((path: string) =>
      Promise.resolve({ data: path === `/games/${game.id}` ? game : [] }),
    );
    post.mockResolvedValue({
      data: {
        id: "request-1",
        challengerUserId: "white-1",
        opponentUserId: "black-1",
        status: "Pending",
        rematchOfGameId: game.id,
      },
    });

    renderReplay();

    await waitFor(() =>
      expect(
        screen.getByRole("button", { name: "Revancha" }),
      ).toBeTruthy(),
    );
    fireEvent.click(screen.getByRole("button", { name: "Revancha" }));

    await waitFor(() =>
      expect(post).toHaveBeenCalledWith(`/games/${game.id}/rematch`),
    );
    expect(feedback.success).toHaveBeenCalledWith(
      "Revancha solicitada",
      "Tu rival debe aceptar para crear la nueva partida con colores invertidos.",
    );
    expect(
      screen.getByText(
        "Solicitud de revancha enviada. Esperando a tu rival.",
      ),
    ).toBeTruthy();
  });

  it("lets the invited participant accept or decline a rematch once while the action is pending", async () => {
    const request = {
      id: "request-for-black",
      challengerUserId: "white-1",
      opponentUserId: "black-1",
      status: "Pending",
      rematchOfGameId: game.id,
    };
    get.mockImplementation((path: string) => Promise.resolve({
      data: path === `/games/${game.id}`
        ? game
        : path === "/games/rematch-game"
          ? { ...game, id: "rematch-game", status: "Active", result: "", rematchOfGameId: game.id }
          : path === "/game-challenges/mine"
            ? [request]
            : [],
    }));
    let resolveAccept: ((value: { data: unknown }) => void) | undefined;
    post.mockImplementation(
      () =>
        new Promise((resolve) => {
          resolveAccept = resolve;
        }),
    );
    renderReplay(game, "black-1");

    const accept = await screen.findByRole("button", {
      name: "Aceptar revancha",
    });
    fireEvent.click(accept);
    fireEvent.click(accept);
    expect(post).toHaveBeenCalledTimes(1);
    expect(screen.getByRole("button", { name: "Aceptando…" })).toBeDisabled();
    resolveAccept?.({ data: { ...request, status: "Accepted", gameId: "rematch-game" } });
    await waitFor(() => expect(get).toHaveBeenCalledWith("/games/rematch-game"));
  });

  it("records a rejection from the invited participant without creating another game", async () => {
    const request = {
      id: "request-decline",
      challengerUserId: "white-1",
      opponentUserId: "black-1",
      status: "Pending",
      rematchOfGameId: game.id,
    };
    get.mockImplementation((path: string) =>
      Promise.resolve({
        data:
          path === `/games/${game.id}`
            ? game
            : path === "/game-challenges/mine"
              ? [request]
              : [],
      }),
    );
    post.mockResolvedValueOnce({ data: { ...request, status: "Declined" } });
    renderReplay(game, "black-1");

    fireEvent.click(await screen.findByRole("button", { name: "Rechazar" }));
    await waitFor(() =>
      expect(post).toHaveBeenCalledWith(
        "/game-challenges/request-decline/decline",
      ),
    );
    expect(feedback.info).toHaveBeenCalledWith(
      "Revancha rechazada",
      "No se creó una nueva partida.",
    );
    expect(
      screen.queryByRole("button", { name: "Aceptar revancha" }),
    ).toBeNull();
  });

  it("refreshes the rematch state immediately when its private notification arrives or reconnects", async () => {
    get.mockImplementation((path: string) =>
      Promise.resolve({ data: path === `/games/${game.id}` ? game : [] }),
    );
    renderReplay();

    await waitFor(() =>
      expect(get).toHaveBeenCalledWith("/game-challenges/mine"),
    );
    get.mockClear();
    window.dispatchEvent(
      new CustomEvent("chess:notification-created", {
        detail: { type: "game.rematch_requested" },
      }),
    );
    await waitFor(() =>
      expect(get).toHaveBeenCalledWith("/game-challenges/mine"),
    );

    get.mockClear();
    window.dispatchEvent(new Event("chess:notifications-reconnected"));
    await waitFor(() =>
      expect(get).toHaveBeenCalledWith("/game-challenges/mine"),
    );
  });

  it("opens an accepted rematch immediately for the requesting player", async () => {
    let resolveFirst: ((value: { data: unknown }) => void) | undefined;
    let rematchReads = 0;
    get.mockImplementation((path: string) => {
      if (path === `/games/${game.id}`) return Promise.resolve({ data: game });
      if (path === "/games/rematch-1") return Promise.resolve({ data: { ...game, id: "rematch-1", status: "Active", result: "", rematchOfGameId: game.id } });
      if (path !== "/game-challenges/mine")
        return Promise.resolve({ data: [] });
      rematchReads += 1;
      if (rematchReads === 1)
        return new Promise((resolve) => {
          resolveFirst = resolve;
        });
      return Promise.resolve({
        data: [
          {
            id: "request-1",
            challengerUserId: "white-1",
            opponentUserId: "black-1",
            status: "Accepted",
            gameId: "rematch-1",
            rematchOfGameId: game.id,
          },
        ],
      });
    });
    renderReplay();
    await waitFor(() => expect(rematchReads).toBe(1));

    window.dispatchEvent(
      new CustomEvent("chess:notification-created", {
        detail: { type: "game.rematch_accepted", targetPath: "/jugar/partidas/rematch-1" },
      }),
    );
    await waitFor(() => expect(get).toHaveBeenCalledWith("/games/rematch-1"));
    resolveFirst?.({ data: [] });
    await waitFor(() => expect(screen.getByTestId("board")).toHaveTextContent(game.currentFen));
  });

  it("does not erase a newly requested rematch when an earlier refresh resolves late", async () => {
    let resolveFirst: ((value: { data: unknown }) => void) | undefined;
    get.mockImplementation((path: string) => {
      if (path === `/games/${game.id}`) return Promise.resolve({ data: game });
      if (path === "/game-challenges/mine")
        return new Promise((resolve) => {
          resolveFirst = resolve;
        });
      return Promise.resolve({ data: [] });
    });
    post.mockResolvedValue({
      data: {
        id: "request-1",
        challengerUserId: "white-1",
        opponentUserId: "black-1",
        status: "Pending",
        rematchOfGameId: game.id,
      },
    });
    renderReplay();
    await waitFor(() =>
      expect(get).toHaveBeenCalledWith("/game-challenges/mine"),
    );

    fireEvent.click(
      await screen.findByRole("button", { name: "Revancha" }),
    );
    expect(
      await screen.findByText(
        "Solicitud de revancha enviada. Esperando a tu rival.",
      ),
    ).toBeTruthy();
    resolveFirst?.({ data: [] });

    expect(
      await screen.findByText(
        "Solicitud de revancha enviada. Esperando a tu rival.",
      ),
    ).toBeTruthy();
    expect(feedback.success).toHaveBeenCalledTimes(1);
  });

  it("keeps the newest game snapshot when navigation changes while the earlier request is in flight", async () => {
    let resolveFirst: ((value: { data: unknown }) => void) | undefined;
    const secondGame = {
      ...game,
      id: "game-2",
      timeControl: "10+0",
      initialFen: "fen-game-2",
      currentFen: "fen-game-2",
    };
    get.mockImplementation((path: string) => {
      if (path === "/games/game-1")
        return new Promise((resolve) => {
          resolveFirst = resolve;
        });
      if (path === "/games/game-2")
        return Promise.resolve({ data: secondGame });
      return Promise.resolve({ data: [] });
    });
    const store = configureStore({
      reducer: { auth: authReducer },
      preloadedState: {
        auth: {
          user: {
            userId: "white-1",
            email: "white@local.test",
            displayName: "Blancas",
            roles: ["Player"],
          },
          accessToken: "test-token",
          status: "authenticated" as const,
          error: null,
          preferences: {
            boardOrientation: "White" as const,
            reducedMotion: false,
          },
        },
      },
    });
    render(
      <Provider store={store}>
        <MemoryRouter initialEntries={["/jugar/partidas/game-1"]}>
          <Routes>
            <Route
              path="/jugar/partidas/:gameId"
              element={
                <>
                  <RouteSwitch />
                  <GameReplayPage />
                </>
              }
            />
          </Routes>
        </MemoryRouter>
      </Provider>,
    );

    fireEvent.click(screen.getByRole("button", { name: "Cambiar partida" }));
    expect(await screen.findByTestId("board")).toHaveTextContent("fen-game-2");
    resolveFirst?.({ data: game });

    expect(await screen.findByTestId("board")).toHaveTextContent("fen-game-2");
    expect(feedback.error).not.toHaveBeenCalledWith(
      "No se pudo abrir la partida",
      "Solo los participantes pueden consultar esta partida.",
    );
  });

  it("subscribes after an active HTTP snapshot and keeps a newer realtime snapshot", async () => {
    const activeGame = { ...game, status: "Active", result: "" };
    const realtimeGame = {
      ...activeGame,
      revision: 3,
      expectedPly: 1,
      currentFen: afterE4Fen,
      pgn: "1. e4",
      moves: [e4Move],
    };
    get.mockImplementation((path: string) =>
      Promise.resolve({ data: path === `/games/${game.id}` ? activeGame : [] }),
    );

    renderReplay();
    await waitFor(() =>
      expect(connection.on).toHaveBeenCalledWith(
        "game.updated",
        expect.any(Function),
      ),
    );
    const receive = connection.on.mock.calls.find(
      ([name]) => name === "game.updated",
    )?.[1] as (event: unknown) => void;
    receive({
      eventName: "game.updated",
      version: 1,
      eventId: "game:realtime:3",
      occurredAtUtc: "2026-11-04T00:00:01Z",
      payload: realtimeGame,
    });

    expect(await screen.findByTestId("board")).toHaveTextContent(
      afterE4Fen,
    );
    expect(screen.getByText("Jugada 1/1")).toBeTruthy();
  });

  it("returns immediately to the live position when the rival moves during historical navigation", async () => {
    const afterE5Fen = "rnbqkbnr/pppp1ppp/8/4p3/4P3/8/PPPP1PPP/RNBQKBNR w KQkq - 0 2";
    const afterNf3Fen = "rnbqkbnr/pppp1ppp/8/4p3/4P3/5N2/PPPP1PPP/RNBQKB1R b KQkq - 1 2";
    const activeGame = {
      ...game,
      status: "Active",
      result: "",
      revision: 2,
      expectedPly: 2,
      currentFen: afterE5Fen,
      pgn: "1. e4 e5",
      moves: [
        e4Move,
        { ply: 2, playerId: "black-1", san: "e5", fenAfter: afterE5Fen, createdAtUtc: "2026-11-04T00:01:00Z" },
      ],
    };
    const rivalMove = {
      ...activeGame,
      revision: 3,
      expectedPly: 3,
      currentFen: afterNf3Fen,
      pgn: "1. e4 e5 2. Nf3",
      moves: [
        ...activeGame.moves,
        { ply: 3, playerId: "white-1", san: "Nf3", fenAfter: afterNf3Fen, createdAtUtc: "2026-11-04T00:02:00Z" },
      ],
    };
    get.mockImplementation((path: string) =>
      Promise.resolve({ data: path === `/games/${game.id}` ? activeGame : [] }),
    );

    renderReplay(activeGame, "black-1");
    await waitFor(() => expect(screen.getByText("Jugada 2/2")).toBeTruthy());
    fireEvent.click(screen.getByRole("button", { name: "Inicio" }));
    expect(screen.getByText(/Revisando jugada 0 de 2/)).toBeTruthy();

    await waitFor(() =>
      expect(connection.on).toHaveBeenCalledWith("game.updated", expect.any(Function)),
    );
    const receive = connection.on.mock.calls.find(
      ([name]) => name === "game.updated",
    )?.[1] as (event: unknown) => void;
    act(() => receive({
      eventName: "game.updated",
      version: 1,
      eventId: "game:rival-move:3",
      occurredAtUtc: "2026-11-04T00:02:00Z",
      payload: rivalMove,
    }));

    expect(await screen.findByText("Jugada 3/3")).toBeTruthy();
    expect(screen.getByTestId("board")).toHaveTextContent(afterNf3Fen);
    expect(screen.queryByRole("button", { name: "Volver a posición en vivo" })).toBeNull();
  });

  it("rejoins the private game room and reconciles its snapshot after reconnecting", async () => {
    const activeGame = {
      ...game,
      status: "Active",
      result: "",
      revision: 1,
      expectedPly: 0,
    };
    const recoveredGame = {
      ...activeGame,
      revision: 2,
      expectedPly: 1,
      currentFen: afterE4Fen,
      pgn: "1. e4",
      moves: [e4Move],
    };
    let gameReads = 0;
    get.mockImplementation((path: string) => {
      if (path === `/games/${game.id}`)
        return Promise.resolve({
          data: ++gameReads === 1 ? activeGame : recoveredGame,
        });
      return Promise.resolve({ data: [] });
    });
    renderReplay();

    await waitFor(() =>
      expect(connection.onreconnected).toHaveBeenCalledTimes(1),
    );
    const reconnect = connection.onreconnected.mock.calls[0][0] as () => void;
    reconnect();

    await waitFor(() =>
      expect(connection.invoke).toHaveBeenCalledWith("JoinGame", game.id),
    );
    expect(await screen.findByTestId("board")).toHaveTextContent(
      afterE4Fen,
    );
    expect(screen.getByText("Jugada 1/1")).toBeTruthy();
  });

  it("lets the participant retry a closed realtime connection and reconciles the game", async () => {
    const activeGame = { ...game, status: "Active", result: "" };
    get.mockImplementation((path: string) =>
      Promise.resolve({ data: path === `/games/${game.id}` ? activeGame : [] }),
    );
    connection.start.mockRejectedValueOnce(new Error("temporary transport failure"));

    renderReplay(activeGame);

    fireEvent.click(
      await screen.findByRole("button", { name: "Reintentar conexión" }),
    );
    await waitFor(() => expect(connection.start).toHaveBeenCalledTimes(2));
    expect(connection.invoke).toHaveBeenCalledWith("JoinGame", game.id);
    expect(
      screen.queryByRole("button", { name: "Reintentar conexión" }),
    ).toBeNull();
  });

  it("reconciles the authoritative position after a stale move submission loses its turn race", async () => {
    const activeGame = {
      ...game,
      status: "Active",
      result: "",
      revision: 1,
      expectedPly: 0,
    };
    const rivalMove = {
      ...activeGame,
      revision: 2,
      expectedPly: 1,
      currentFen: afterE4Fen,
      pgn: "1. e4",
      moves: [e4Move],
    };
    let reads = 0;
    get.mockImplementation((path: string) =>
      path === `/games/${game.id}`
        ? Promise.resolve({ data: ++reads === 1 ? activeGame : rivalMove })
        : Promise.resolve({ data: [] }),
    );
    post.mockRejectedValueOnce(new Error("stale expected ply"));
    renderReplay();

    fireEvent.click(await screen.findByRole("button", { name: "Mover e4" }));
    expect(await screen.findByTestId("board")).toHaveTextContent(
      afterE4Fen,
    );
    expect(feedback.error).toHaveBeenCalledWith(
      "No se pudo aplicar la jugada",
      "Actualiza el tablero e inténtalo nuevamente.",
    );
  });

  it("stops a live board and informs the participant when the server revokes realtime access", async () => {
    const activeGame = {
      ...game,
      status: "Active",
      result: "",
      revision: 1,
      expectedPly: 0,
    };
    get.mockImplementation((path: string) =>
      Promise.resolve({ data: path === `/games/${game.id}` ? activeGame : [] }),
    );
    renderReplay(activeGame);

    await waitFor(() =>
      expect(connection.on).toHaveBeenCalledWith(
        "game.access_revoked",
        expect.any(Function),
      ),
    );
    const revoked = connection.on.mock.calls.find(
      ([name]) => name === "game.access_revoked",
    )?.[1] as () => void;
    revoked();

    expect(
      await screen.findByText("El acceso en tiempo real fue revocado."),
    ).toBeTruthy();
    expect(feedback.error).toHaveBeenCalledWith(
      "Acceso de partida revocado",
      expect.stringContaining("sesión o permisos"),
    );
    expect(connection.stop).toHaveBeenCalled();
  });

  it("annuls a persisted game before its first move without showing the resignation action", async () => {
    const activeGame = {
      ...game,
      status: "Active",
      result: "",
      revision: 1,
      expectedPly: 0,
    };
    const cancelledGame = { ...activeGame, status: "Cancelled", revision: 2 };
    get.mockImplementation((path: string) =>
      Promise.resolve({ data: path === `/games/${game.id}` ? activeGame : [] }),
    );
    post.mockResolvedValue({ data: cancelledGame });

    renderReplay();

    fireEvent.click(
      await screen.findByRole("button", { name: "Anular" }),
    );
    fireEvent.click(screen.getByRole("button", { name: "Anular partida" }));
    await waitFor(() =>
      expect(post).toHaveBeenCalledWith(`/games/${game.id}/cancel`),
    );
    expect(feedback.success).toHaveBeenCalledWith(
      "Partida anulada",
      "La partida no tuvo movimientos ni resultado competitivo.",
    );
    expect(
      screen.queryByRole("button", { name: "Abandonar" }),
    ).toBeNull();
  });

  it("does not replace the new replay or announce an old resignation after navigation", async () => {
    let resolveResignation:
      ((value: { data: ReplayGameFixture }) => void) | undefined;
    const firstGame = {
      ...game,
      status: "Active",
      result: "",
      expectedPly: 1,
      initialFen: "fen-game-1",
      currentFen: "fen-game-1",
    };
    const secondGame = {
      ...game,
      id: "game-2",
      status: "Active",
      result: "",
      expectedPly: 1,
      timeControl: "10+0",
      initialFen: "fen-game-2",
      currentFen: "fen-game-2",
    };
    const finishedFirstGame = {
      ...firstGame,
      status: "Finished",
      result: "0-1",
    };
    get.mockImplementation((path: string) => {
      if (path === "/games/game-1") return Promise.resolve({ data: firstGame });
      if (path === "/games/game-2")
        return Promise.resolve({ data: secondGame });
      return Promise.resolve({ data: [] });
    });
    post.mockImplementation((path: string) =>
      path === "/games/game-1/resign"
        ? new Promise((resolve) => {
            resolveResignation = resolve;
          })
        : Promise.resolve({ data: {} }),
    );
    const store = configureStore({
      reducer: { auth: authReducer },
      preloadedState: {
        auth: {
          user: {
            userId: "white-1",
            email: "white@local.test",
            displayName: "Blancas",
            roles: ["Player"],
          },
          accessToken: "test-token",
          status: "authenticated" as const,
          error: null,
          preferences: {
            boardOrientation: "White" as const,
            reducedMotion: false,
          },
        },
      },
    });
    render(
      <Provider store={store}>
        <MemoryRouter initialEntries={["/jugar/partidas/game-1"]}>
          <Routes>
            <Route
              path="/jugar/partidas/:gameId"
              element={
                <>
                  <RouteSwitch />
                  <GameReplayPage />
                </>
              }
            />
          </Routes>
        </MemoryRouter>
      </Provider>,
    );

    fireEvent.click(
      await screen.findByRole("button", { name: "Abandonar" }),
    );
    fireEvent.click(screen.getByRole("button", { name: "Abandonar partida" }));
    fireEvent.click(screen.getByRole("button", { name: "Cambiar partida" }));
    expect(await screen.findByTestId("board")).toHaveTextContent("fen-game-2");
    resolveResignation?.({ data: finishedFirstGame });

    expect(await screen.findByTestId("board")).toHaveTextContent("fen-game-2");
    expect(feedback.success).not.toHaveBeenCalledWith(
      "Partida abandonada",
      "El resultado quedó registrado y puedes solicitar una revancha.",
    );
  });

  it("rebuilds the selected durable position from the saved move sequence without writing a move", async () => {
    const replayGame = {
      ...game,
      pgn: "1. e4 e5",
      expectedPly: 2,
      currentFen: "fen-after-e5",
      moves: [
        {
          ply: 1,
          playerId: "white-1",
          san: "e4",
          fenAfter: "fen-after-e4",
          createdAtUtc: "2026-11-04T00:00:00Z",
        },
        {
          ply: 2,
          playerId: "black-1",
          san: "e5",
          fenAfter: "fen-after-e5",
          createdAtUtc: "2026-11-04T00:01:00Z",
        },
      ],
    };
    get.mockImplementation((path: string) =>
      Promise.resolve({
        data: path === `/games/${replayGame.id}` ? replayGame : [],
      }),
    );

    renderReplay(replayGame);

    await waitFor(() => expect(screen.getByText("Jugada 2/2")).toBeTruthy());
    expect(screen.getByTestId("board").textContent).toBe("fen-after-e5");
    expect(screen.getByRole("button", { name: "1... e5" })).toBeTruthy();
    fireEvent.click(screen.getByRole("button", { name: "Inicio" }));
    expect(screen.getByTestId("board").textContent).toBe(replayGame.initialFen);
    expect(screen.getByText(/Revisando jugada 0 de 2/)).toHaveTextContent(
      "Revisando jugada 0 de 2",
    );
    fireEvent.click(
      screen.getByRole("button", { name: "Volver a posición en vivo" }),
    );
    expect(screen.getByTestId("board").textContent).toBe("fen-after-e5");
    expect(
      screen.queryByRole("button", { name: "Volver a posición en vivo" }),
    ).toBeNull();
    fireEvent.click(screen.getByRole("button", { name: "1. e4" }));
    expect(screen.getByTestId("board").textContent).toBe("fen-after-e4");
    expect(screen.getByText("Posición tras 1. e4")).toBeTruthy();
    expect(screen.getByText(/Blancas: Blancas históricas/)).toBeTruthy();
    expect(screen.getByRole("button", { name: "1. e4" })).toHaveAttribute(
      "aria-current",
      "step",
    );
    expect(post).not.toHaveBeenCalled();
  });

  it("opens board configuration from the competitive game action panel", async () => {
    get.mockImplementation((path: string) =>
      Promise.resolve({ data: path === `/games/${game.id}` ? game : [] }),
    );
    renderReplay();

    const configureBoard = await screen.findByRole("button", { name: "Configurar tablero" });
    expect(configureBoard.closest(".legacy-gameviewer-primary-actions")).toHaveAttribute("aria-label", "Acciones de la partida");
    expect(screen.queryByRole("link", { name: "Analizar partida" })).toBeNull();
    expect(screen.queryByRole("link", { name: "Volver a la sala" })).toBeNull();
    expect(screen.getByRole("button", { name: "Inicio" })).toHaveAttribute("title", "Inicio");
    expect(screen.getByRole("button", { name: "Anterior" })).toHaveAttribute("title", "Anterior");
    expect(screen.getByRole("button", { name: "Siguiente" })).toHaveAttribute("title", "Siguiente");
    expect(screen.getByRole("button", { name: "Final" })).toHaveAttribute("title", "Final");
    fireEvent.click(configureBoard);
    expect(
      screen.getByRole("dialog", { name: "Configuración del tablero" }),
    ).toBeInTheDocument();
    fireEvent.click(screen.getByRole("button", { name: "Cerrar configuración" }));
    expect(
      screen.queryByRole("dialog", { name: "Configuración del tablero" }),
    ).toBeNull();
  });

  it("scrolls the selected replay ply into view when navigation changes", async () => {
    const scrollIntoView = vi.fn();
    Object.defineProperty(HTMLElement.prototype, "scrollIntoView", {
      configurable: true,
      value: scrollIntoView,
    });
    const replayGame = {
      ...game,
      pgn: "1. e4 e5",
      expectedPly: 2,
      moves: [
        {
          ply: 1,
          playerId: "white-1",
          san: "e4",
          fenAfter: "fen-after-e4",
          createdAtUtc: "2026-11-04T00:00:00Z",
        },
        {
          ply: 2,
          playerId: "black-1",
          san: "e5",
          fenAfter: "fen-after-e5",
          createdAtUtc: "2026-11-04T00:01:00Z",
        },
      ],
    };
    get.mockImplementation((path: string) =>
      Promise.resolve({
        data: path === `/games/${replayGame.id}` ? replayGame : [],
      }),
    );

    renderReplay(replayGame);

    await screen.findByRole("button", { name: "1... e5" });
    await waitFor(() =>
      expect(scrollIntoView).toHaveBeenCalledWith({
        block: "nearest",
        behavior: "smooth",
      }),
    );
    fireEvent.click(screen.getByRole("button", { name: "1. e4" }));
    await waitFor(() => expect(scrollIntoView).toHaveBeenCalledTimes(2));
  });

  it("hides SAN, PGN export and study creation for blind or phantom game notation", async () => {
    const blindGame = {
      ...game,
      variant: "blind-chess",
      pgn: "1. e4 e5",
      expectedPly: 2,
      moves: [
        {
          ply: 1,
          playerId: "white-1",
          san: "e4",
          fenAfter: "fen-after-e4",
          createdAtUtc: "2026-11-04T00:00:00Z",
        },
        {
          ply: 2,
          playerId: "black-1",
          san: "e5",
          fenAfter: "fen-after-e5",
          createdAtUtc: "2026-11-04T00:01:00Z",
        },
      ],
    };
    get.mockImplementation((path: string) =>
      Promise.resolve({
        data: path === `/games/${blindGame.id}` ? blindGame : [],
      }),
    );

    renderReplay(blindGame);

    expect(
      await screen.findByRole("button", {
        name: "1. Jugada de blancas oculta",
      }),
    ).toHaveTextContent("•••");
    expect(
      screen.getByRole("button", { name: "1. Jugada de negras oculta" }),
    ).toHaveTextContent("•••");
    expect(screen.queryByRole("button", { name: "1. e4" })).toBeNull();
    expect(
      screen.getByDisplayValue("La notación se oculta para esta modalidad."),
    ).toBeTruthy();
    fireEvent.click(screen.getByRole("tab", { name: "Información" }));
    expect(
      screen.getByRole("button", { name: "Descargar PGN" }),
    ).toBeDisabled();
    fireEvent.click(screen.getByRole("tab", { name: "Análisis" }));
    expect(
      screen.getByRole("button", { name: "Guardar para análisis" }),
    ).toBeDisabled();
  });

  it("copies an authorized replay into a private study for durable analysis", async () => {
    const replayGame = {
      ...game,
      pgn: "1. e4 e5",
      expectedPly: 2,
      moves: [
        {
          ply: 1,
          playerId: "white-1",
          san: "e4",
          fenAfter: "fen-after-e4",
          createdAtUtc: "2026-11-04T00:00:00Z",
        },
        {
          ply: 2,
          playerId: "black-1",
          san: "e5",
          fenAfter: "fen-after-e5",
          createdAtUtc: "2026-11-04T00:01:00Z",
        },
      ],
    };
    get.mockImplementation((path: string) =>
      Promise.resolve({
        data: path === `/games/${replayGame.id}` ? replayGame : [],
      }),
    );
    post
      .mockResolvedValueOnce({ data: { id: "study-1" } })
      .mockResolvedValueOnce({ data: { id: "chapter-1" } });

    renderReplay(replayGame);
    fireEvent.click(await screen.findByRole("tab", { name: "Análisis" }));
    const openAnalysis = screen.getByRole("link", { name: "Abrir análisis completo de la partida" });
    expect(openAnalysis.getAttribute("href")).toContain("source=replay");
    expect(openAnalysis.getAttribute("href")).toContain("returnTo=%2Fjugar%2Fpartidas%2Fgame-1");
    expect(openAnalysis.getAttribute("href")).toContain("ply=2");
    fireEvent.click(
      await screen.findByRole("button", { name: "Guardar para análisis" }),
    );

    await waitFor(() =>
      expect(post).toHaveBeenNthCalledWith(
        1,
        "/studies",
        expect.objectContaining({
          title: "Partida game-1",
          visibility: "Private",
          status: "Active",
        }),
      ),
    );
    expect(post).toHaveBeenNthCalledWith(
      2,
      "/studies/study-1/chapters",
      expect.objectContaining({
        name: "Partida completa",
        fen: replayGame.initialFen,
        pgn: "1. e4 e5",
        orientation: "white",
        sortOrder: 0,
      }),
    );
    expect(feedback.success).toHaveBeenCalledWith(
      "Partida guardada para análisis",
      expect.stringContaining("estudio privado"),
    );
  });
});
