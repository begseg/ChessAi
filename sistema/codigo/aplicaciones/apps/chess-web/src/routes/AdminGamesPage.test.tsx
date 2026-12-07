import { fireEvent, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { AdminGamesPage } from "./AdminGamesPage";

const { get, feedback } = vi.hoisted(() => ({
  get: vi.fn(),
  feedback: { error: vi.fn(), success: vi.fn() },
}));
vi.mock("../infrastructure/http/apiClient", () => ({ apiClient: { get } }));
vi.mock("../components/FeedbackDialog", () => ({
  useFeedback: () => feedback,
}));

const game = {
  id: "game-1",
  whitePlayerId: "white-1",
  blackPlayerId: "black-1",
  whitePlayerName: "Blancas",
  blackPlayerName: "Negras",
  variant: "standard",
  timeControl: "5+0",
  status: "Active",
  isClockPaused: false,
  clockPausedAtUtc: null,
  expectedPly: 3,
  whiteTimeMs: 240000,
  blackTimeMs: 260000,
  result: null,
  createdAtUtc: "2026-11-09T12:00:00Z",
  startedAtUtc: "2026-11-09T12:00:00Z",
  finishedAtUtc: null,
  isTournamentGame: true,
  tournamentName: "Copa local",
  origin: "Challenge",
  terminationReason: null,
};
const detail = {
  game,
  initialFen: "initial",
  currentFen: "current",
  pgn: "1. e4 e5",
  moves: [{ ply: 1, san: "e4", createdAtUtc: "2026-11-09T12:00:00Z" }],
  actions: [],
};

describe("AdminGamesPage", () => {
  afterEach(() => vi.clearAllMocks());
  it("opens an active game as a read-only query with its replay evidence", async () => {
    get.mockImplementation((path: string) =>
      Promise.resolve({
        data:
          path === "/admin/games"
            ? { items: [game], totalCount: 1, page: 1, pageSize: 100 }
            : detail,
      }),
    );
    render(<AdminGamesPage />);
    expect(await screen.findByText(/Blancas.*Negras/)).toBeTruthy();
    fireEvent.click(screen.getByText(/Blancas.*Negras/).closest("tr")!);
    expect(await screen.findByText("Movimientos registrados")).toBeTruthy();
    expect(screen.getByText("Consulta de solo lectura")).toBeTruthy();
    expect(screen.getByText("Challenge")).toBeTruthy();
    expect(screen.getByText("Motivo de fin")).toBeTruthy();
    expect(screen.getByText("initial")).toBeTruthy();
    expect(screen.getByDisplayValue("1. e4 e5")).toHaveAttribute("readonly");
    expect(
      screen.queryByRole("button", {
        name: /Pausar|Reanudar|Resolver|Sancionar|Anular/,
      }),
    ).toBeNull();
  });
});
