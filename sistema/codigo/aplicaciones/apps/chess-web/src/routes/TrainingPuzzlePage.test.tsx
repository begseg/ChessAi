import { act, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { afterEach, describe, expect, it, vi } from "vitest";
import { TrainingPuzzlePage } from "./TrainingPuzzlePage";

const { feedback, get, post, boardState } = vi.hoisted(() => ({
  feedback: { success: vi.fn(), error: vi.fn(), info: vi.fn() }, get: vi.fn(), post: vi.fn(), boardState: { props: null as null | Record<string, unknown> },
}));

vi.mock("../components/FeedbackDialog", () => ({ useFeedback: () => feedback }));
vi.mock("../app/hooks", () => ({ useAppSelector: (selector: (state: unknown) => unknown) => selector({ auth: { user: { displayName: "Paul Begazo" } } }) }));
vi.mock("../features/chess/ClassroomChessBoard", () => ({ ClassroomChessBoard: (props: { displayOrientation?: string; playerColor?: string; controllableColors?: string[]; whitePlayerName?: string; blackPlayerName?: string }) => { boardState.props = props as unknown as Record<string, unknown>; return <div data-testid="exercise-board" data-orientation={props.displayOrientation} data-player-color={props.playerColor} data-controllable-colors={props.controllableColors?.join(",")} data-white-player={props.whitePlayerName} data-black-player={props.blackPlayerName} />; } }));
vi.mock("../infrastructure/http/apiClient", () => ({ apiClient: { get, post } }));

const puzzle = { id: "puzzle-1", topicId: "topic-1", topicName: "Táctica", code: "TAC-01", name: "Ataque doble", description: "Encuentra la jugada decisiva.", fen: null, initialMove: "e4", hint: "Mira al rey.", sortOrder: 0, mode: "Normal", difficulty: "Normal", attemptCount: 0, maximumAttempts: 2, isSolved: false, reviewSolution: null };

function renderPage() {
  return render(<MemoryRouter initialEntries={["/entrenar/ejercicios?topicId=topic-1&difficulty=Normal"]}><TrainingPuzzlePage /></MemoryRouter>);
}

afterEach(() => { get.mockReset(); post.mockReset(); feedback.success.mockReset(); feedback.error.mockReset(); feedback.info.mockReset(); });

describe("TrainingPuzzlePage", () => {
  it("presenta un único ejercicio con pista, intentos y retorno", async () => {
    get.mockImplementation((path: string) => path.startsWith("/training/puzzles") ? Promise.resolve({ data: [puzzle] }) : Promise.resolve({ data: { availablePuzzles: 1, solvedPuzzles: 0, attemptsUsed: 0, score: 0 } }));
    renderPage();
    expect(await screen.findByRole("heading", { name: "Ataque doble" })).toBeInTheDocument();
    expect(screen.getByText("Modo ejercicios")).toBeInTheDocument();
    expect(screen.getByText("Intentos: 0/2")).toBeInTheDocument();
    fireEvent.click(screen.getByRole("button", { name: /Ver pista/i }));
    expect(screen.getByText("Mira al rey.")).toBeInTheDocument();
    expect(screen.getByRole("link", { name: /Volver/i })).toHaveAttribute("href", "/entrenar");
  });

  it("valida la secuencia una vez y habilita siguiente después del resultado", async () => {
    get.mockImplementation((path: string) => path.startsWith("/training/puzzles") ? Promise.resolve({ data: [puzzle] }) : Promise.resolve({ data: { availablePuzzles: 1, solvedPuzzles: 0, attemptsUsed: 0, score: 0 } }));
    post.mockResolvedValue({ data: { isCorrect: true, attemptNumber: 1 } });
    renderPage();
    fireEvent.change(await screen.findByLabelText("Respuesta para Ataque doble"), { target: { value: "e2e4" } });
    fireEvent.click(screen.getByRole("button", { name: "Validar secuencia" }));
    await waitFor(() => expect(post).toHaveBeenCalledWith("/training/puzzles/puzzle-1/attempts", expect.objectContaining({ answer: "e2e4", commandId: expect.any(String) })));
    expect(await screen.findByRole("button", { name: /Siguiente/i })).toBeInTheDocument();
    expect(feedback.success).toHaveBeenCalled();
  });

  it("avanza al siguiente ejercicio cuando el modo automático está seleccionado", async () => {
    const nextPuzzle = { ...puzzle, id: "puzzle-2", code: "TAC-02", name: "Mate inmediato", initialMove: "d4" };
    get.mockImplementation((path: string) => path.startsWith("/training/puzzles") ? Promise.resolve({ data: [puzzle, nextPuzzle] }) : Promise.resolve({ data: { availablePuzzles: 2, solvedPuzzles: 0, attemptsUsed: 0, score: 0 } }));
    post.mockResolvedValue({ data: { isCorrect: true, attemptNumber: 1 } });
    renderPage();

    fireEvent.click(await screen.findByRole("checkbox", { name: /Automático/i }));
    fireEvent.change(screen.getByLabelText("Respuesta para Ataque doble"), { target: { value: "e2e4" } });
    fireEvent.click(screen.getByRole("button", { name: "Validar secuencia" }));

    expect(await screen.findByRole("heading", { name: "Mate inmediato" })).toBeInTheDocument();
    expect(screen.getByRole("checkbox", { name: /Automático/i })).toBeChecked();
    expect(feedback.success).toHaveBeenCalled();
  });

  it("coloca abajo el color que mueve y muestra allí el nombre del usuario", async () => {
    const blackPuzzle = { ...puzzle, fen: "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR b KQkq - 0 1" };
    get.mockImplementation((path: string) => path.startsWith("/training/puzzles") ? Promise.resolve({ data: [blackPuzzle] }) : Promise.resolve({ data: { availablePuzzles: 1, solvedPuzzles: 0, attemptsUsed: 0, score: 0 } }));

    renderPage();

    const board = await screen.findByTestId("exercise-board");
    expect(board).toHaveAttribute("data-orientation", "b");
    expect(board).toHaveAttribute("data-player-color", "b");
    expect(board).toHaveAttribute("data-controllable-colors", "b");
    expect(board).toHaveAttribute("data-black-player", "Paul Begazo");
    expect(board).toHaveAttribute("data-white-player", "Blancas");
  });

  it("reanuda en el primer ejercicio pendiente y omite los ya resueltos", async () => {
    const solvedPuzzle = { ...puzzle, isSolved: true, attemptCount: 1 };
    const pendingPuzzle = { ...puzzle, id: "puzzle-2", code: "TAC-02", name: "Mate pendiente" };
    get.mockImplementation((path: string) => path.startsWith("/training/puzzles") ? Promise.resolve({ data: [solvedPuzzle, pendingPuzzle] }) : Promise.resolve({ data: { availablePuzzles: 2, solvedPuzzles: 1, attemptsUsed: 1, score: 10 } }));

    renderPage();

    expect(await screen.findByRole("heading", { name: "Mate pendiente" })).toBeInTheDocument();
    expect(screen.queryByRole("heading", { name: "Ataque doble" })).not.toBeInTheDocument();
  });

  it("valida cada jugada, reproduce la respuesta rival y completa una secuencia de varias jugadas", async () => {
    const sequencePuzzle = { ...puzzle, fen: "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1" };
    get.mockImplementation((path: string) => path.startsWith("/training/puzzles") ? Promise.resolve({ data: [sequencePuzzle] }) : Promise.resolve({ data: { availablePuzzles: 1, solvedPuzzles: 0, attemptsUsed: 0, score: 0 } }));
    post.mockImplementation((path: string, body: { answer?: string }) => path.endsWith("/steps")
      ? Promise.resolve({ data: body.answer === "e2e4" ? { isAccepted: true, automaticMoves: ["e7e5"], isComplete: false } : { isAccepted: true, automaticMoves: [], isComplete: true } })
      : Promise.resolve({ data: { isCorrect: true, attemptNumber: 1 } }));
    renderPage();
    await screen.findByTestId("exercise-board");

    const onClientMove = boardState.props!.onClientMove as (from: string, to: string, promotion: string | undefined, revision: number, fen: string) => Promise<{ fen: string; intermediateFen?: string; moves: string[]; replyDelayMs: number }>;
    let moveResult!: Awaited<ReturnType<typeof onClientMove>>;
    await act(async () => { moveResult = await onClientMove("e2", "e4", undefined, 0, sequencePuzzle.fen); });

    expect(post).toHaveBeenCalledWith("/training/puzzles/puzzle-1/steps", { answer: "e2e4" });
    expect(moveResult.intermediateFen).toBeTruthy();
    expect(moveResult.moves).toEqual(["e2e4", "e7e5"]);
    expect(moveResult.replyDelayMs).toBe(800);

    const onPositionChange = boardState.props!.onPositionChange as (position: { fen: string; moves: string[] }) => void;
    await act(async () => { onPositionChange({ fen: moveResult.fen, moves: moveResult.moves }); });
    const nextClientMove = boardState.props!.onClientMove as typeof onClientMove;
    let lastResult!: Awaited<ReturnType<typeof onClientMove>>;
    await act(async () => { lastResult = await nextClientMove("g1", "f3", undefined, 2, moveResult.fen); });
    expect(post).toHaveBeenCalledWith("/training/puzzles/puzzle-1/steps", { answer: "e2e4 e7e5 g1f3" });
    await act(async () => { (boardState.props!.onPositionChange as typeof onPositionChange)({ fen: lastResult.fen, moves: [...moveResult.moves, ...lastResult.moves] }); });
    await waitFor(() => expect(post).toHaveBeenCalledWith("/training/puzzles/puzzle-1/attempts", expect.objectContaining({ answer: "e2e4 e7e5 g1f3" })));
  });
});
