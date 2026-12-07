import { fireEvent, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { AdminGameChallengesPage } from "./AdminGameChallengesPage";

const { get, feedback } = vi.hoisted(() => ({
  get: vi.fn(),
  feedback: { error: vi.fn(), success: vi.fn() },
}));
vi.mock("../infrastructure/http/apiClient", () => ({ apiClient: { get } }));
vi.mock("../components/FeedbackDialog", () => ({
  useFeedback: () => feedback,
}));

describe("AdminGameChallengesPage", () => {
  afterEach(() => vi.clearAllMocks());
  it("lists and filters challenges as a read-only administrative query", async () => {
    const pending = {
      id: "challenge-1",
      challengerName: "Retador",
      opponentName: "Rival",
      timeControl: "5+3",
      variant: "standard",
      status: "Pending",
      createdAtUtc: "2026-11-03T12:00:00Z",
      expiresAtUtc: "2026-11-03T12:30:00Z",
      respondedAtUtc: null,
      gameId: null,
      rematchOfGameId: null,
      administrativeCancellationReason: null,
      administrativelyCancelledByName: null,
    };
    get.mockResolvedValue({ data: [pending] });
    render(<AdminGameChallengesPage />);
    expect(await screen.findByText("Retador")).toBeTruthy();
    expect(screen.queryByRole("button", { name: "Cancelar" })).toBeNull();
    fireEvent.change(screen.getByLabelText("Variante"), {
      target: { value: "standard" },
    });
    fireEvent.click(
      screen
        .getAllByText("Retador")
        .find((element) => element.closest("tbody"))!
        .closest("tr")!,
    );
    expect(await screen.findByText("Consulta de solo lectura")).toBeTruthy();
  });
});
