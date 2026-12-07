import { configureStore } from "@reduxjs/toolkit";
import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { Provider } from "react-redux";
import { MemoryRouter, useLocation } from "react-router-dom";
import { describe, expect, it, vi } from "vitest";
import { authReducer } from "../auth/authSlice";
import { BattleRushInvitation } from "./BattleRushInvitation";

const { get, post } = vi.hoisted(() => ({ get: vi.fn(), post: vi.fn() }));

vi.mock("../../infrastructure/http/apiClient", () => ({ apiClient: { get, post } }));

function LocationProbe() {
  const location = useLocation();
  return <output data-testid="location">{location.pathname}{location.search}</output>;
}

describe("BattleRushInvitation", () => {
  it("monta el modal global y al aceptar abre directamente la batalla", async () => {
    get.mockResolvedValue({
      data: [{
        id: "battle-1",
        challengerUserId: "player-2",
        opponentUserId: "player-1",
        difficulty: "Easy",
        status: "Pending",
        durationMinutes: 5,
        targetExercises: 30,
        maximumErrors: 3,
      }],
    });
    post.mockResolvedValue({ data: {} });
    const store = configureStore({
      reducer: { auth: authReducer },
      preloadedState: {
        auth: {
          user: { userId: "player-1", email: "player@local.test", displayName: "Jugador", roles: ["Player"] },
          accessToken: "test-token",
          status: "authenticated" as const,
          error: null,
          preferences: { boardOrientation: "White" as const, reducedMotion: false },
        },
      },
    });
    const previousOverflow = document.body.style.overflow;
    const view = render(<Provider store={store}><MemoryRouter initialEntries={["/mensajes"]}><div style={{ transform: "translateY(10px)" }}><BattleRushInvitation /></div><LocationProbe /></MemoryRouter></Provider>);

    expect(await screen.findByRole("dialog", { name: "Te han retado" })).toBeInTheDocument();
    const backdrop = screen.getByTestId("battle-rush-invitation-backdrop");
    expect(backdrop.parentElement).toBe(document.body);
    expect(document.body.style.overflow).toBe("hidden");

    fireEvent.click(screen.getByRole("button", { name: "¡Acepto el reto!" }));
    await waitFor(() => expect(screen.getByTestId("location")).toHaveTextContent("/entrenar/battle-rush/battle-1"));
    expect(post).toHaveBeenCalledWith("/training/battle-rush/battle-1/accept");
    expect(document.body.style.overflow).toBe(previousOverflow);

    view.unmount();
    expect(document.body.style.overflow).toBe(previousOverflow);
  });
});
