import {
  fireEvent,
  render,
  screen,
  waitFor,
  within,
} from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { ProfilePage } from "./ProfilePage";

const { auth, feedback, authApi } = vi.hoisted(() => ({
  auth: {
    user: {
      userId: "player-1",
      email: "player@local.test",
      displayName: "Jugador",
      roles: ["Player"],
      avatarUrl: null as string | null,
    },
  },
  feedback: { error: vi.fn(), info: vi.fn(), success: vi.fn() },
  authApi: {
    getProfileDashboard: vi.fn(),
    listFriends: vi.fn(),
    listCountries: vi.fn(),
    updateProfile: vi.fn(),
    requestEmailChange: vi.fn(),
    uploadAvatar: vi.fn(),
    removeAvatar: vi.fn(),
    changePassword: vi.fn(),
    findFriendCandidates: vi.fn(),
    addFriend: vi.fn(),
    removeFriend: vi.fn(),
  },
}));
vi.mock("../app/hooks", () => ({
  useAppDispatch: () => vi.fn(),
  useAppSelector: (selector: (state: { auth: typeof auth }) => unknown) =>
    selector({ auth }),
}));
vi.mock("../features/auth/authApi", () => ({ authApi }));
vi.mock("../components/FeedbackDialog", () => ({
  useFeedback: () => feedback,
}));

const dashboard = {
  displayName: "Jugador",
  userName: "jugador",
  email: "player@local.test",
  firstName: "Juan",
  lastName: "Pérez",
  countryId: "country-1",
  countryName: "Perú",
  countryFlagPath: null,
  documentType: "DNI",
  documentNumber: "12345678",
  phoneNumber: "999888777",
  avatarUrl: null,
  memberSinceUtc: "2026-11-01T00:00:00Z",
  followers: 2,
  friendCount: 1,
  completedGames: 3,
  completedLessons: 1,
  standardRating: {
    rating: 1216,
    gamesPlayed: 3,
    updatedAtUtc: "2026-11-03T12:00:00Z",
  },
  rhythmActivity: [],
  ratingPools: [
    {
      key: "rapid",
      name: "Rápidas",
      rating: 1216,
      gamesPlayed: 3,
      hasRecord: true,
    },
  ],
  recentGames: [
    {
      gameId: "game-1",
      opponentName: "Rival",
      result: "Victoria",
      score: "1 - 0",
      moveCount: 42,
      finishedAtUtc: "2026-11-03T12:00:00Z",
      ratingAfter: 1216,
    },
  ],
  tournamentTrophies: [
    {
      tournamentId: "tournament-1",
      tournamentName: "Copa ChessFace",
      rank: 1,
      score: 5,
      finishedAtUtc: "2026-11-02T12:00:00Z",
    },
  ],
  tournamentParticipations: [
    {
      tournamentId: "tournament-1",
      tournamentName: "Copa ChessFace",
      tournamentStatus: "Finished",
      participantStatus: "Active",
      type: "Swiss",
      gameMode: "Standard",
      variant: "standard",
      startsAtUtc: "2026-11-01T12:00:00Z",
      endsAtUtc: "2026-11-02T12:00:00Z",
      score: 5,
      rank: 1,
    },
  ],
  academyMemberships: [
    {
      academyId: "academy-1",
      academyName: "Academia Central",
      academyLogoPath: null,
      relationship: "Inscrito",
      joinedAtUtc: "2026-10-01T12:00:00Z",
    },
  ],
  courseEnrollments: [
    {
      enrollmentId: "enrollment-1",
      academyId: "academy-1",
      academyName: "Academia Central",
      courseId: "course-1",
      courseName: "Curso inicial",
      offeringId: "offering-1",
      offeringName: "Grupo mañana",
      status: "Active",
      startsAtUtc: "2026-11-01T12:00:00Z",
      endsAtUtc: "2026-12-01T12:00:00Z",
      enrolledAtUtc: "2026-10-20T12:00:00Z",
      availableSessions: 4,
    },
  ],
};

describe("ProfilePage", () => {
  beforeEach(() => {
    authApi.getProfileDashboard.mockResolvedValue(dashboard);
    authApi.listFriends.mockResolvedValue([]);
    authApi.listCountries.mockResolvedValue([
      { id: "country-1", code: "PE", name: "Perú", flagImagePath: null },
    ]);
    authApi.updateProfile.mockResolvedValue(auth.user);
    authApi.uploadAvatar.mockResolvedValue({ ...auth.user, avatarUrl: "/uploads/avatars/11111111111111111111111111111111/avatar.jpg" });
    authApi.removeAvatar.mockResolvedValue({ ...auth.user, avatarUrl: null });
    authApi.findFriendCandidates.mockResolvedValue({
      items: [{ userId: "friend-2", displayName: "Amiga", avatarUrl: null }],
      page: 1,
      pageSize: 10,
      totalCount: 1,
      totalPages: 1,
    });
    authApi.addFriend.mockResolvedValue({
      userId: "friend-2",
      displayName: "Amiga",
      avatarUrl: null,
      rating: 1500,
      addedAtUtc: "2026-11-01T00:00:00Z",
      isOnline: false,
    });
    authApi.removeFriend.mockResolvedValue(undefined);
  });
  afterEach(() => vi.clearAllMocks());
  it("renders only the ChessProfile legacy hierarchy", async () => {
    render(
      <MemoryRouter>
        <ProfilePage />
      </MemoryRouter>,
    );
    expect(
      await screen.findByRole("heading", { name: "Tu sala de progreso" }),
    ).toBeTruthy();
    expect(
      document.querySelector(
        '[data-template="ChessProfile"][data-templex="Chess:Views.Profile"]',
      ),
    ).toBeTruthy();
    for (const text of [
      "Partidas completadas",
      "Amigos",
      "Trofeos",
      "Estadísticas",
      "ELO por ritmo",
    ])
      expect(screen.getByText(text)).toBeTruthy();
    expect(
      screen.getByRole("button", { name: /Cambiar contraseña/ }),
    ).toBeTruthy();
    for (const text of [
      "Configuración de cuenta",
      "Sesiones activas",
      "Preferencias",
    ])
      expect(screen.queryByText(text)).toBeNull();
  });
  it("keeps the active legacy completed-games columns and the durable local data", async () => {
    render(
      <MemoryRouter>
        <ProfilePage />
      </MemoryRouter>,
    );
    const [table] = await screen.findAllByRole("table");
    for (const text of [
      "Oponente",
      "Marcador",
      "Movs",
      "Fecha",
      "Acciones",
      "Rival",
      "Victoria",
    ])
      expect(within(table).getByText(text)).toBeTruthy();
    expect(within(table).getByRole("link", { name: "Ver" })).toHaveAttribute(
      "href",
      "/jugar/partidas/game-1",
    );
  });
  it("loads only profile projection and friends", async () => {
    render(
      <MemoryRouter>
        <ProfilePage />
      </MemoryRouter>,
    );
    expect(await screen.findByText("Rápidas")).toBeTruthy();
    expect(authApi.getProfileDashboard).toHaveBeenCalledTimes(1);
    expect(authApi.listFriends).toHaveBeenCalledTimes(1);
  });
  it("opens the legacy edit-profile continuation and persists the visible name", async () => {
    render(
      <MemoryRouter>
        <ProfilePage />
      </MemoryRouter>,
    );
    fireEvent.click(
      await screen.findByRole("button", { name: "Editar perfil" }),
    );
    const dialog = screen.getByRole("dialog", { name: "Editar perfil" });
    fireEvent.change(within(dialog).getByLabelText("Nombre visible"), {
      target: { value: "Nuevo nombre" },
    });
    fireEvent.click(
      within(dialog).getByRole("button", { name: "Guardar cambios" }),
    );
    await waitFor(() =>
      expect(authApi.updateProfile).toHaveBeenCalledWith({
        displayName: "Nuevo nombre",
        firstName: "Juan",
        lastName: "Pérez",
        countryId: "country-1",
        documentType: "DNI",
        documentNumber: "12345678",
        phoneNumber: "999888777",
      }),
    );
    expect(feedback.success).toHaveBeenCalledWith(
      "Perfil actualizado",
      "Tus datos fueron guardados.",
    );
  });
  it("shows the 10 MB avatar limit in the profile editor", async () => {
    render(
      <MemoryRouter>
        <ProfilePage />
      </MemoryRouter>,
    );
    fireEvent.click(
      await screen.findByRole("button", { name: "Editar perfil" }),
    );
    expect(
      within(screen.getByRole("dialog", { name: "Editar perfil" })).getByText(
        "PNG, JPG o WebP. Máximo 10 MB.",
      ),
    ).toBeTruthy();
  });
  it("stages the selected avatar and uploads it only when the full profile is saved", async () => {
    render(
      <MemoryRouter>
        <ProfilePage />
      </MemoryRouter>,
    );
    fireEvent.click(
      await screen.findByRole("button", { name: "Editar perfil" }),
    );
    const dialog = screen.getByRole("dialog", { name: "Editar perfil" });
    const file = new File(["jpeg"], "avatar.jpg", { type: "image/jpeg" });
    const input = dialog.querySelector('input[type="file"]');
    expect(input).not.toBeNull();

    fireEvent.change(input!, { target: { files: [file] } });

    expect(authApi.uploadAvatar).not.toHaveBeenCalled();
    expect(within(dialog).getByRole("status")).toHaveTextContent(
      "La foto se aplicará al guardar los cambios.",
    );

    fireEvent.click(
      within(dialog).getByRole("button", { name: "Guardar cambios" }),
    );
    await waitFor(() => expect(authApi.updateProfile).toHaveBeenCalledTimes(1));
    await waitFor(() => expect(authApi.uploadAvatar).toHaveBeenCalledWith(file));
  });
  it("discards a staged avatar when the profile editor is cancelled", async () => {
    render(
      <MemoryRouter>
        <ProfilePage />
      </MemoryRouter>,
    );
    fireEvent.click(
      await screen.findByRole("button", { name: "Editar perfil" }),
    );
    const dialog = screen.getByRole("dialog", { name: "Editar perfil" });
    const input = dialog.querySelector('input[type="file"]');
    fireEvent.change(input!, {
      target: {
        files: [new File(["jpeg"], "avatar.jpg", { type: "image/jpeg" })],
      },
    });
    fireEvent.click(within(dialog).getByRole("button", { name: "Cancelar" }));

    expect(authApi.uploadAvatar).not.toHaveBeenCalled();
    expect(screen.queryByRole("dialog", { name: "Editar perfil" })).toBeNull();
  });
  it("blocks incompatible characters in names, document and phone fields", async () => {
    render(
      <MemoryRouter>
        <ProfilePage />
      </MemoryRouter>,
    );
    fireEvent.click(
      await screen.findByRole("button", { name: "Editar perfil" }),
    );
    const dialog = screen.getByRole("dialog", { name: "Editar perfil" });
    fireEvent.change(within(dialog).getByLabelText("Nombres"), {
      target: { value: "Ju4n!" },
    });
    fireEvent.change(within(dialog).getByLabelText(/Número de documento/), {
      target: { value: "12AB345678" },
    });
    fireEvent.change(within(dialog).getByLabelText(/Teléfono/), {
      target: { value: "999abc888777" },
    });
    expect(within(dialog).getByLabelText("Nombres")).toHaveValue("Jun");
    expect(within(dialog).getByLabelText(/Número de documento/)).toHaveValue(
      "12345678",
    );
    expect(within(dialog).getByLabelText(/Teléfono/)).toHaveValue("999888777");
  });
  it("shows tournament trophies from final standings", async () => {
    render(
      <MemoryRouter>
        <ProfilePage />
      </MemoryRouter>,
    );
    const trophy = await screen.findByRole("link", { name: /Copa ChessFace/ });
    expect(trophy).toHaveAttribute("href", "/torneos/tournament-1");
    expect(within(trophy).getByText(/Oro/)).toBeTruthy();
  });
  it("shows tournament, academy and course history with direct detail links", async () => {
    render(
      <MemoryRouter>
        <ProfilePage />
      </MemoryRouter>,
    );
    expect(
      await screen.findByRole("heading", { name: /Torneos participados/ }),
    ).toBeTruthy();
    expect(
      screen.getByRole("heading", { name: /Cursos inscritos/ }),
    ).toBeTruthy();
    expect(
      screen.getByRole("heading", { name: /Academias inscritas/ }),
    ).toBeTruthy();
    expect(screen.getByRole("link", { name: "Ver torneo" })).toHaveAttribute(
      "href",
      "/torneos/tournament-1",
    );
    expect(screen.getByRole("link", { name: "Ver curso" })).toHaveAttribute(
      "href",
      "/academias/grupos/offering-1",
    );
    expect(
      screen.getByRole("link", { name: /Academia Central/ }),
    ).toHaveAttribute("href", "/academias/academy-1");
    expect(
      screen.getByRole("link", { name: /Academia Central/ }),
    ).toHaveTextContent(/Inscrito/);
  });
  it("opens the friend-management continuation on the full community screen", async () => {
    render(
      <MemoryRouter>
        <ProfilePage />
      </MemoryRouter>,
    );
    const link = await screen.findByRole("link", { name: /Gestionar/ });
    expect(link.getAttribute("href")).toBe("/mensajes?tab=amigos");
  });
  it("shows each friend name and its real connection state in an accessible card", async () => {
    authApi.listFriends.mockResolvedValue([
      {
        userId: "friend-1",
        displayName: "Ana María del Valle",
        avatarUrl: null,
        rating: 1500,
        addedAtUtc: "2026-11-01T00:00:00Z",
        isOnline: true,
      },
      {
        userId: "friend-2",
        displayName: "Luis Offline",
        avatarUrl: null,
        rating: 1500,
        addedAtUtc: "2026-11-01T00:00:00Z",
        isOnline: false,
      },
    ]);
    render(
      <MemoryRouter>
        <ProfilePage />
      </MemoryRouter>,
    );
    const online = await screen.findByRole("link", {
      name: "Ana María del Valle, conectado",
    });
    const offline = screen.getByRole("link", {
      name: "Luis Offline, desconectado",
    });
    expect(within(online).getByText("Ana María del Valle")).toBeTruthy();
    expect(within(online).getByText("Conectado")).toBeTruthy();
    expect(
      online.querySelector(".profile-friend-presence.is-online"),
    ).toBeTruthy();
    expect(within(offline).getByText("Desconectado")).toBeTruthy();
    expect(
      offline.querySelector(".profile-friend-presence.is-offline"),
    ).toBeTruthy();
  });
});
