import { useEffect, useRef, useState, type FormEvent } from "react";
import { FontAwesomeIcon } from "@fortawesome/react-fontawesome";
import {
  faBookOpen,
  faBuildingColumns,
  faCamera,
  faKey,
  faMedal,
  faTrash,
  faTrophy,
  faUser,
  faUserGroup,
} from "@fortawesome/free-solid-svg-icons";
import { Link, useNavigate } from "react-router-dom";
import { useAppDispatch, useAppSelector } from "../app/hooks";
import { useFeedback } from "../components/FeedbackDialog";
import {
  authApi,
  type ProfileCountry,
  type ProfileDashboard,
  type UpdateProfileInput,
} from "../features/auth/authApi";
import type { Friend } from "../features/auth/types";
import {
  sessionExpired,
  sessionProfileUpdated,
} from "../features/auth/authSlice";
import { requestErrorDetail } from "../infrastructure/http/apiClient";

const MAXIMUM_AVATAR_BYTES = 10 * 1024 * 1024;

const emptyProfile: UpdateProfileInput = {
  displayName: "",
  firstName: "",
  lastName: "",
  countryId: null,
  documentType: null,
  documentNumber: null,
  phoneNumber: null,
};

/** Mirrors the active legacy Templex view: Chess:Views.Profile. */
export function ProfilePage() {
  const user = useAppSelector((state) => state.auth.user);
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const feedback = useFeedback();
  const avatarInput = useRef<HTMLInputElement>(null);
  const [dashboard, setDashboard] = useState<ProfileDashboard | null>(null);
  const [friends, setFriends] = useState<Friend[]>([]);
  const [countries, setCountries] = useState<ProfileCountry[]>([]);
  const [editOpen, setEditOpen] = useState(false);
  const [passwordOpen, setPasswordOpen] = useState(false);
  const [form, setForm] = useState<UpdateProfileInput>(emptyProfile);
  const [email, setEmail] = useState("");
  const [emailPassword, setEmailPassword] = useState("");
  const [passwords, setPasswords] = useState({
    current: "",
    next: "",
    confirmation: "",
  });
  const [saving, setSaving] = useState(false);
  const [pendingAvatar, setPendingAvatar] = useState<File | null>(null);
  const [pendingAvatarRemoval, setPendingAvatarRemoval] = useState(false);
  const [avatarPreviewUrl, setAvatarPreviewUrl] = useState<string | null>(null);

  useEffect(() => {
    if (!pendingAvatar || typeof URL.createObjectURL !== "function") {
      setAvatarPreviewUrl(null);
      return;
    }
    const objectUrl = URL.createObjectURL(pendingAvatar);
    setAvatarPreviewUrl(objectUrl);
    return () => URL.revokeObjectURL(objectUrl);
  }, [pendingAvatar]);

  const loadDashboard = async () =>
    setDashboard(await authApi.getProfileDashboard());
  useEffect(() => {
    void loadDashboard().catch(() =>
      feedback.error(
        "No se pudo cargar el perfil",
        "Actualiza la página o vuelve a iniciar sesión.",
      ),
    );
    void authApi
      .listFriends()
      .then(setFriends)
      .catch(() =>
        feedback.error(
          "No se pudieron cargar los amigos",
          "Actualiza la página o vuelve a iniciar sesión.",
        ),
      );
    void authApi
      .listCountries()
      .then(setCountries)
      .catch(() => setCountries([]));
  }, []);

  const profile = dashboard ?? {
    displayName: user?.displayName ?? "Jugador",
    userName: user?.userName ?? "",
    email: user?.email ?? "",
    firstName: "",
    lastName: "",
    countryId: null,
    countryName: null,
    countryFlagPath: null,
    documentType: null,
    documentNumber: null,
    phoneNumber: null,
    avatarUrl: user?.avatarUrl ?? null,
    memberSinceUtc: "",
    followers: 0,
    friendCount: 0,
    completedGames: 0,
    completedLessons: 0,
    standardRating: { rating: 1500, gamesPlayed: 0, updatedAtUtc: null },
    rhythmActivity: [],
    ratingPools: [],
    recentGames: [],
    tournamentTrophies: [],
    tournamentParticipations: [],
    academyMemberships: [],
    courseEnrollments: [],
  };
  const ratings = profile.ratingPools.length
    ? profile.ratingPools
    : defaultRatings;

  const openEdit = () => {
    setForm({
      displayName: profile.displayName,
      firstName: profile.firstName,
      lastName: profile.lastName,
      countryId: profile.countryId,
      documentType: profile.documentType,
      documentNumber: profile.documentNumber,
      phoneNumber: profile.phoneNumber,
    });
    setEmail(profile.email);
    setEmailPassword("");
    setPendingAvatar(null);
    setPendingAvatarRemoval(false);
    if (avatarInput.current) avatarInput.current.value = "";
    setEditOpen(true);
  };
  const closeEdit = () => {
    setPendingAvatar(null);
    setPendingAvatarRemoval(false);
    if (avatarInput.current) avatarInput.current.value = "";
    setEditOpen(false);
  };
  const changeForm = (key: keyof UpdateProfileInput, value: string | null) =>
    setForm((current) => ({ ...current, [key]: value }));
  const saveProfile = async (event: FormEvent) => {
    event.preventDefault();
    const validationMessage = validateProfile(form);
    if (validationMessage) {
      feedback.error("Revisa los datos obligatorios", validationMessage);
      return;
    }
    if (
      email.trim().toLowerCase() !== profile.email.toLowerCase() &&
      !emailPassword
    ) {
      feedback.error(
        "Falta tu contraseña actual",
        "La contraseña es necesaria para verificar el cambio de correo.",
      );
      return;
    }
    setSaving(true);
    try {
      let updated = await authApi.updateProfile(form);
      if (pendingAvatar) updated = await authApi.uploadAvatar(pendingAvatar);
      else if (pendingAvatarRemoval) updated = await authApi.removeAvatar();
      dispatch(sessionProfileUpdated(updated));
      if (email.trim().toLowerCase() !== profile.email.toLowerCase())
        await authApi.requestEmailChange({
          newEmail: email.trim(),
          currentPassword: emailPassword,
        });
      await loadDashboard();
      closeEdit();
      feedback.success(
        "Perfil actualizado",
        email.trim().toLowerCase() === profile.email.toLowerCase()
          ? "Tus datos fueron guardados."
          : "Tus datos fueron guardados. Revisa el nuevo correo para confirmar el cambio.",
      );
    } catch (error) {
      feedback.error(
        "No se pudo actualizar el perfil",
        requestErrorDetail(error) ??
          "Revisa los datos, la imagen y tu contraseña actual e inténtalo nuevamente.",
      );
    } finally {
      setSaving(false);
    }
  };
  const selectAvatar = (file?: File) => {
    if (!file) return;
    if (
      !["image/png", "image/jpeg", "image/webp"].includes(file.type) ||
      file.size > MAXIMUM_AVATAR_BYTES
    ) {
      feedback.error("Imagen no válida", "Usa PNG, JPG o WebP de hasta 10 MB.");
      return;
    }
    setPendingAvatar(file);
    setPendingAvatarRemoval(false);
    if (avatarInput.current) avatarInput.current.value = "";
  };
  const stageAvatarRemoval = () => {
    setPendingAvatar(null);
    setPendingAvatarRemoval(true);
    if (avatarInput.current) avatarInput.current.value = "";
  };
  const changePassword = async (event: FormEvent) => {
    event.preventDefault();
    if (passwords.next !== passwords.confirmation) {
      feedback.error(
        "Las contraseñas no coinciden",
        "Confirma exactamente la nueva contraseña.",
      );
      return;
    }
    setSaving(true);
    try {
      await authApi.changePassword({
        currentPassword: passwords.current,
        newPassword: passwords.next,
      });
      setPasswordOpen(false);
      dispatch(sessionExpired());
      feedback.success(
        "Contraseña actualizada",
        "Por seguridad, vuelve a iniciar sesión con tu nueva contraseña.",
      );
      navigate("/login", { replace: true });
    } catch {
      feedback.error(
        "No se pudo cambiar la contraseña",
        "Verifica la contraseña actual y que la nueva incluya mayúscula, tres números y dos símbolos.",
      );
    } finally {
      setSaving(false);
    }
  };

  return (
    <main
      className="profile-page profile-progress-page profile-ordered-layout"
      data-template="ChessProfile"
      data-templex="Chess:Views.Profile"
    >
      <div className="page-container profile-container xt-cont-body">
        <section className="profile-page-hero">
          <div>
            <span className="profile-eyebrow">Perfil ChessFace</span>
            <h1>Tu sala de progreso</h1>
            <p>
              Revisa tu actividad, partidas, amigos y trofeos en un tablero más
              claro y ordenado.
            </p>
          </div>
        </section>
        <div className="profile-dashboard-layout xt-contain">
          <section className="profile-dashboard-main xt-contain-left">
            <article className="profile-dashboard-card profile-identity-dashboard profile-card-container profile-identity-section">
              {managedAvatar(profile.avatarUrl) ? (
                <img
                  className="profile-dashboard-avatar"
                  src={profile.avatarUrl ?? undefined}
                  alt={`Foto de ${profile.displayName}`}
                />
              ) : (
                <span className="profile-dashboard-avatar profile-dashboard-avatar-fallback">
                  <FontAwesomeIcon icon={faUser} />
                </span>
              )}
              <div className="profile-dashboard-identity identity-info">
                <div className="profile-name-row">
                  <h2>{profile.displayName}</h2>
                  <span className="profile-presence" aria-label="Offline" />
                </div>
                <div className="profile-tags">
                  <span>@{profile.userName || profile.displayName}</span>
                  {profile.countryName && <span>{profile.countryName}</span>}
                  <span>Offline</span>
                </div>
                <section
                  className="profile-rhythm-panel profile-elo-standard"
                  aria-labelledby="rating-title"
                >
                  <div
                    id="rating-title"
                    className="profile-section-label profile-elo-title"
                  >
                    ELO por ritmo
                  </div>
                  <div className="profile-rhythm-grid profile-elo-grid">
                    {ratings.map((pool) => (
                      <article
                        key={pool.key}
                        className={
                          pool.hasRecord ? undefined : "profile-rating-default"
                        }
                      >
                        <span>{pool.name}</span>
                        <strong>{pool.rating}</strong>
                        <small>
                          {pool.gamesPlayed === 0
                            ? "0 partidas (base)"
                            : pool.gamesPlayed === 1
                              ? "1 partida"
                              : `${pool.gamesPlayed} partidas`}
                        </small>
                      </article>
                    ))}
                  </div>
                </section>
                <div className="profile-actions">
                  <button
                    className="button button-green button-small"
                    type="button"
                    onClick={openEdit}
                  >
                    Editar perfil
                  </button>
                  <button
                    className="button button-ghost button-small"
                    type="button"
                    onClick={() => {
                      setPasswords({ current: "", next: "", confirmation: "" });
                      setPasswordOpen(true);
                    }}
                  >
                    <FontAwesomeIcon icon={faKey} /> Cambiar contraseña
                  </button>
                </div>
              </div>
            </article>
            <div className="profile-summary-grid profile-stats-summary-row">
              <article>
                <span>Miembro desde</span>
                <strong>
                  {profile.memberSinceUtc
                    ? new Date(profile.memberSinceUtc).toLocaleDateString(
                        "es-PE",
                      )
                    : "—"}
                </strong>
              </article>
              <article>
                <span>Seguidores</span>
                <strong>{profile.followers}</strong>
              </article>
            </div>
            <section
              className="profile-dashboard-card profile-games-panel section-box"
              aria-labelledby="completed-games-heading"
            >
              <div className="profile-card-title">
                <h2 id="completed-games-heading">Partidas completadas</h2>
                <Link
                  className="button button-green button-small"
                  to="/perfil/partidas"
                >
                  Ver todas
                </Link>
              </div>
              <div className="profile-games-table xt-partidas-history-table-content">
                <table className="system-table xt-partidas-history-table">
                  <thead>
                    <tr>
                      <th>ELO</th>
                      <th>Oponente</th>
                      <th>Resultado</th>
                      <th>Marcador</th>
                      <th>Movs</th>
                      <th>Fecha</th>
                      <th>Acciones</th>
                    </tr>
                  </thead>
                  <tbody>
                    {profile.recentGames.length === 0 ? (
                      <tr>
                        <td colSpan={7}>Sin partidas.</td>
                      </tr>
                    ) : (
                      profile.recentGames.map((game) => (
                        <tr key={game.gameId}>
                          <td>{game.ratingAfter ?? "—"}</td>
                          <td>{game.opponentName}</td>
                          <td
                            className={`profile-result-${game.result.toLowerCase()}`}
                          >
                            {game.result}
                          </td>
                          <td>{game.score}</td>
                          <td>{game.moveCount}</td>
                          <td>
                            {new Date(game.finishedAtUtc).toLocaleDateString(
                              "es-PE",
                            )}
                          </td>
                          <td>
                            <Link
                              className="button button-ghost button-small"
                              to={`/jugar/partidas/${game.gameId}`}
                            >
                              Ver
                            </Link>
                          </td>
                        </tr>
                      ))
                    )}
                  </tbody>
                </table>
              </div>
            </section>
            <section
              className="profile-dashboard-card profile-games-panel section-box"
              aria-labelledby="profile-tournaments-heading"
            >
              <div className="profile-card-title">
                <h2 id="profile-tournaments-heading">
                  <FontAwesomeIcon icon={faTrophy} /> Torneos participados
                </h2>
                <span>{profile.tournamentParticipations.length}</span>
              </div>
              <div className="profile-games-table xt-partidas-history-table-content">
                <table className="system-table xt-partidas-history-table">
                  <thead>
                    <tr>
                      <th>Torneo</th>
                      <th>Formato</th>
                      <th>Estado</th>
                      <th>Resultado</th>
                      <th>Fecha</th>
                      <th>Acciones</th>
                    </tr>
                  </thead>
                  <tbody>
                    {profile.tournamentParticipations.length === 0 ? (
                      <tr>
                        <td colSpan={6}>Aún no has participado en torneos.</td>
                      </tr>
                    ) : (
                      profile.tournamentParticipations.map((tournament) => (
                        <tr key={tournament.tournamentId}>
                          <td data-label="Torneo">
                            <strong>{tournament.tournamentName}</strong>
                          </td>
                          <td data-label="Formato">
                            {tournament.type} · {tournament.gameMode}
                          </td>
                          <td data-label="Estado">
                            <span
                              className={`profile-record-status is-${(tournament.participantStatus === "Archived" ? "Archived" : tournament.tournamentStatus).toLowerCase()}`}
                            >
                              {tournamentStatusLabel(
                                tournament.tournamentStatus,
                                tournament.participantStatus,
                              )}
                            </span>
                          </td>
                          <td data-label="Resultado">
                            {tournament.rank
                              ? `Puesto ${tournament.rank} · `
                              : ""}
                            {tournament.score} pts.
                          </td>
                          <td data-label="Fecha">
                            {new Date(
                              tournament.startsAtUtc,
                            ).toLocaleDateString("es-PE")}
                          </td>
                          <td data-label="Acciones">
                            <Link
                              className="button button-ghost button-small"
                              to={`/torneos/${tournament.tournamentId}`}
                            >
                              Ver torneo
                            </Link>
                          </td>
                        </tr>
                      ))
                    )}
                  </tbody>
                </table>
              </div>
            </section>
            <section
              className="profile-dashboard-card profile-games-panel section-box"
              aria-labelledby="profile-courses-heading"
            >
              <div className="profile-card-title">
                <h2 id="profile-courses-heading">
                  <FontAwesomeIcon icon={faBookOpen} /> Cursos inscritos
                </h2>
                <span>{profile.courseEnrollments.length}</span>
              </div>
              <div className="profile-games-table xt-partidas-history-table-content">
                <table className="system-table xt-partidas-history-table">
                  <thead>
                    <tr>
                      <th>Curso</th>
                      <th>Academia</th>
                      <th>Grupo</th>
                      <th>Estado</th>
                      <th>Vigencia</th>
                      <th>Acciones</th>
                    </tr>
                  </thead>
                  <tbody>
                    {profile.courseEnrollments.length === 0 ? (
                      <tr>
                        <td colSpan={6}>Aún no tienes cursos inscritos.</td>
                      </tr>
                    ) : (
                      profile.courseEnrollments.map((enrollment) => (
                        <tr key={enrollment.enrollmentId}>
                          <td data-label="Curso">
                            <strong>{enrollment.courseName}</strong>
                          </td>
                          <td data-label="Academia">
                            {enrollment.academyName}
                          </td>
                          <td data-label="Grupo">{enrollment.offeringName}</td>
                          <td data-label="Estado">
                            <span
                              className={`profile-record-status is-${enrollment.status.toLowerCase()}`}
                            >
                              {enrollmentStatusLabel(enrollment.status)}
                            </span>
                          </td>
                          <td data-label="Vigencia">
                            {new Date(
                              enrollment.startsAtUtc,
                            ).toLocaleDateString("es-PE")}{" "}
                            –{" "}
                            {new Date(enrollment.endsAtUtc).toLocaleDateString(
                              "es-PE",
                            )}
                          </td>
                          <td data-label="Acciones">
                            <Link
                              className="button button-ghost button-small"
                              to={`/academias/grupos/${enrollment.offeringId}`}
                            >
                              Ver curso
                            </Link>
                          </td>
                        </tr>
                      ))
                    )}
                  </tbody>
                </table>
              </div>
            </section>
          </section>
          <aside className="profile-dashboard-side xt-contain-right">
            <section className="profile-dashboard-card section-box">
              <h2>Estadísticas</h2>
              <div className="profile-stat-list stats-grid">
                <span>
                  Partidas <strong>{profile.completedGames}</strong>
                </span>
                <span>
                  Lecciones <strong>{profile.completedLessons}</strong>
                </span>
              </div>
            </section>
            <section className="profile-dashboard-card section-box">
              <div className="profile-card-title">
                <h2>Amigos</h2>
                <Link
                  className="button button-green button-small"
                  to="/mensajes?tab=amigos"
                >
                  <FontAwesomeIcon icon={faUserGroup} /> Gestionar
                </Link>
              </div>
              {friends.length === 0 ? (
                <p className="profile-empty-state">
                  No tienes amigos agregados.
                </p>
              ) : (
                <div
                  className="profile-friend-preview friends-grid-layout"
                  aria-label="Amigos registrados"
                >
                  {friends.slice(0, 6).map((friend) => (
                    <Link
                      className="profile-friend-card"
                      key={friend.userId}
                      to={`/mensajes?tab=amigos&friend=${friend.userId}`}
                      title={`${friend.displayName} · ${friend.isOnline ? "Conectado" : "Desconectado"}`}
                      aria-label={`${friend.displayName}, ${friend.isOnline ? "conectado" : "desconectado"}`}
                    >
                      <span className="profile-friend-avatar-wrap">
                        {managedAvatar(friend.avatarUrl) ? (
                          <img
                            className="profile-friend-avatar"
                            src={friend.avatarUrl ?? undefined}
                            alt=""
                          />
                        ) : (
                          <span
                            className="profile-friend-avatar profile-friend-avatar-fallback"
                            aria-hidden="true"
                          >
                            {friend.displayName.slice(0, 1).toUpperCase()}
                          </span>
                        )}
                        <span
                          className={`profile-friend-presence ${friend.isOnline ? "is-online" : "is-offline"}`}
                        />
                      </span>
                      <span className="profile-friend-copy">
                        <strong>{friend.displayName}</strong>
                        <small
                          className={
                            friend.isOnline ? "is-online" : "is-offline"
                          }
                        >
                          {friend.isOnline ? "Conectado" : "Desconectado"}
                        </small>
                      </span>
                    </Link>
                  ))}
                </div>
              )}
            </section>
            <section className="profile-dashboard-card section-box profile-memberships">
              <div className="profile-card-title">
                <h2>
                  <FontAwesomeIcon icon={faBuildingColumns} /> Academias inscritas
                </h2>
                <span>{profile.academyMemberships.length}</span>
              </div>
              {profile.academyMemberships.length === 0 ? (
                <p className="profile-empty-state">
                  Aún no estás inscrito en una academia.
                </p>
              ) : (
                <div className="profile-membership-list">
                  {profile.academyMemberships.map((membership) => (
                    <Link
                      key={membership.academyId}
                      to={`/academias/${membership.academyId}`}
                      className="profile-membership-card"
                    >
                      {membership.academyLogoPath ? (
                        <img src={membership.academyLogoPath} alt="" />
                      ) : (
                        <span aria-hidden="true">
                          <FontAwesomeIcon icon={faBuildingColumns} />
                        </span>
                      )}
                      <span>
                        <strong>{membership.academyName}</strong>
                        <small>
                          {membership.relationship} · desde{" "}
                          {new Date(membership.joinedAtUtc).toLocaleDateString(
                            "es-PE",
                          )}
                        </small>
                      </span>
                    </Link>
                  ))}
                </div>
              )}
            </section>
            <section className="profile-dashboard-card section-box profile-trophies">
              <div className="profile-card-title">
                <h2>
                  <FontAwesomeIcon icon={faTrophy} /> Trofeos
                </h2>
                <span>{profile.tournamentTrophies.length}</span>
              </div>
              {profile.tournamentTrophies.length === 0 ? (
                <p className="profile-empty-state">
                  Aún no has obtenido trofeos en torneos finalizados.
                </p>
              ) : (
                <div className="profile-trophy-list">
                  {profile.tournamentTrophies.map((trophy) => (
                    <Link
                      key={trophy.tournamentId}
                      to={`/torneos/${trophy.tournamentId}`}
                      className={`profile-trophy-card rank-${trophy.rank}`}
                    >
                      <FontAwesomeIcon icon={faMedal} />
                      <span>
                        <strong>{trophy.tournamentName}</strong>
                        <small>
                          {medalName(trophy.rank)} · {trophy.score} puntos ·{" "}
                          {new Date(trophy.finishedAtUtc).toLocaleDateString(
                            "es-PE",
                          )}
                        </small>
                      </span>
                    </Link>
                  ))}
                </div>
              )}
            </section>
          </aside>
        </div>
        {editOpen && (
          <div className="profile-modal-backdrop" role="presentation">
            <section
              className="profile-edit-modal profile-details-modal"
              role="dialog"
              aria-modal="true"
              aria-labelledby="edit-profile-title"
            >
              <button
                type="button"
                className="profile-modal-close"
                aria-label="Cerrar"
                onClick={closeEdit}
              >
                ×
              </button>
              <h2 id="edit-profile-title">Editar perfil</h2>
              <p className="profile-required-hint">
                Los campos marcados con <strong>*</strong> son obligatorios.
              </p>
              <form onSubmit={saveProfile}>
                <div className="profile-edit-layout">
                  <aside className="profile-photo-editor">
                    {avatarPreviewUrl ? (
                      <img
                        src={avatarPreviewUrl}
                        alt="Vista previa de la nueva foto"
                      />
                    ) : !pendingAvatarRemoval && managedAvatar(profile.avatarUrl) ? (
                      <img
                        src={profile.avatarUrl ?? undefined}
                        alt="Vista previa de la foto"
                      />
                    ) : (
                      <span>
                        <FontAwesomeIcon icon={faUser} />
                      </span>
                    )}
                    <input
                      ref={avatarInput}
                      hidden
                      type="file"
                      accept="image/png,image/jpeg,image/webp"
                      onChange={(event) => selectAvatar(event.target.files?.[0])}
                    />
                    <button
                      className="button button-green button-small"
                      type="button"
                      disabled={saving}
                      onClick={() => avatarInput.current?.click()}
                    >
                      <FontAwesomeIcon icon={faCamera} />{" "}
                      Cambiar foto
                    </button>
                    {(avatarPreviewUrl ||
                      (!pendingAvatarRemoval && managedAvatar(profile.avatarUrl))) && (
                      <button
                        className="button button-ghost button-small"
                        type="button"
                        disabled={saving}
                        onClick={stageAvatarRemoval}
                      >
                        <FontAwesomeIcon icon={faTrash} /> Eliminar foto
                      </button>
                    )}
                    <small>PNG, JPG o WebP. Máximo 10 MB.</small>
                    {(pendingAvatar || pendingAvatarRemoval) && (
                      <small role="status">La foto se aplicará al guardar los cambios.</small>
                    )}
                  </aside>
                  <div className="profile-edit-fields">
                    <label className="profile-required-field">
                      Nombres
                      <input
                        value={form.firstName}
                        minLength={2}
                        maxLength={80}
                        required
                        onChange={(event) =>
                          changeForm(
                            "firstName",
                            onlyNameCharacters(event.target.value),
                          )
                        }
                      />
                    </label>
                    <label className="profile-required-field">
                      Apellidos
                      <input
                        value={form.lastName}
                        minLength={2}
                        maxLength={80}
                        required
                        onChange={(event) =>
                          changeForm(
                            "lastName",
                            onlyNameCharacters(event.target.value),
                          )
                        }
                      />
                    </label>
                    <label className="profile-required-field">
                      Nombre visible
                      <input
                        value={form.displayName}
                        minLength={2}
                        maxLength={80}
                        required
                        onChange={(event) =>
                          changeForm("displayName", event.target.value)
                        }
                      />
                    </label>
                    <label>
                      Usuario
                      <input value={profile.userName} readOnly />
                    </label>
                    <label className="profile-required-field">
                      País
                      <select
                        required
                        value={form.countryId ?? ""}
                        onChange={(event) =>
                          changeForm("countryId", event.target.value || null)
                        }
                      >
                        <option value="">Selecciona un país</option>
                        {countries.map((country) => (
                          <option key={country.id} value={country.id}>
                            {country.name}
                          </option>
                        ))}
                      </select>
                    </label>
                    <label className="profile-required-field">
                      Tipo de documento
                      <select
                        required
                        value={form.documentType ?? ""}
                        onChange={(event) => {
                          const documentType = event.target.value || null;
                          setForm((current) => ({
                            ...current,
                            documentType,
                            documentNumber: onlyDigits(
                              current.documentNumber ?? "",
                              documentType === "DNI" ? 8 : 13,
                            ),
                          }));
                        }}
                      >
                        <option value="">Selecciona el tipo</option>
                        <option value="DNI">DNI</option>
                        <option value="CE">Carné de extranjería</option>
                      </select>
                    </label>
                    <label className="profile-required-field">
                      Número de documento
                      <input
                        inputMode="numeric"
                        pattern={
                          form.documentType === "DNI"
                            ? "[0-9]{8}"
                            : "[0-9]{9,13}"
                        }
                        minLength={form.documentType === "DNI" ? 8 : 9}
                        maxLength={form.documentType === "DNI" ? 8 : 13}
                        required
                        value={form.documentNumber ?? ""}
                        onChange={(event) =>
                          changeForm(
                            "documentNumber",
                            onlyDigits(
                              event.target.value,
                              form.documentType === "DNI" ? 8 : 13,
                            ),
                          )
                        }
                      />
                      <small>
                        {form.documentType === "DNI"
                          ? "Exactamente 8 dígitos."
                          : "Entre 9 y 13 dígitos."}
                      </small>
                    </label>
                    <label className="profile-required-field">
                      Teléfono
                      <input
                        inputMode="numeric"
                        pattern="[0-9]{7,15}"
                        minLength={7}
                        maxLength={15}
                        required
                        value={form.phoneNumber ?? ""}
                        onChange={(event) =>
                          changeForm(
                            "phoneNumber",
                            onlyDigits(event.target.value, 15),
                          )
                        }
                      />
                      <small>Solo números, entre 7 y 15 dígitos.</small>
                    </label>
                    <label className="profile-field-wide profile-required-field">
                      Correo
                      <input
                        type="email"
                        required
                        value={email}
                        onChange={(event) => setEmail(event.target.value)}
                      />
                      <small>
                        Si lo cambias, enviaremos una verificación al nuevo
                        correo.
                      </small>
                    </label>
                    {email.trim().toLowerCase() !==
                      profile.email.toLowerCase() && (
                      <label className="profile-field-wide">
                        Contraseña actual
                        <input
                          type="password"
                          autoComplete="current-password"
                          required
                          value={emailPassword}
                          onChange={(event) =>
                            setEmailPassword(event.target.value)
                          }
                        />
                      </label>
                    )}
                  </div>
                </div>
                <div className="profile-modal-actions">
                  <button
                    type="button"
                    className="button button-ghost"
                    onClick={closeEdit}
                  >
                    Cancelar
                  </button>
                  <button
                    type="submit"
                    className="button button-green"
                    disabled={saving}
                  >
                    {saving ? "Guardando…" : "Guardar cambios"}
                  </button>
                </div>
              </form>
            </section>
          </div>
        )}
        {passwordOpen && (
          <div className="profile-modal-backdrop" role="presentation">
            <section
              className="profile-edit-modal profile-password-modal"
              role="dialog"
              aria-modal="true"
              aria-labelledby="change-password-title"
            >
              <button
                type="button"
                className="profile-modal-close"
                aria-label="Cerrar"
                onClick={() => setPasswordOpen(false)}
              >
                ×
              </button>
              <h2 id="change-password-title">Cambiar contraseña</h2>
              <p>
                Al guardar se cerrarán tus sesiones activas para proteger tu
                cuenta.
              </p>
              <form onSubmit={changePassword}>
                <label>
                  Contraseña actual
                  <input
                    type="password"
                    autoComplete="current-password"
                    required
                    value={passwords.current}
                    onChange={(event) =>
                      setPasswords((current) => ({
                        ...current,
                        current: event.target.value,
                      }))
                    }
                  />
                </label>
                <label>
                  Nueva contraseña
                  <input
                    type="password"
                    autoComplete="new-password"
                    required
                    value={passwords.next}
                    onChange={(event) =>
                      setPasswords((current) => ({
                        ...current,
                        next: event.target.value,
                      }))
                    }
                  />
                  <small>
                    Debe incluir una mayúscula, tres números y dos símbolos.
                  </small>
                </label>
                <label>
                  Confirmar nueva contraseña
                  <input
                    type="password"
                    autoComplete="new-password"
                    required
                    value={passwords.confirmation}
                    onChange={(event) =>
                      setPasswords((current) => ({
                        ...current,
                        confirmation: event.target.value,
                      }))
                    }
                  />
                </label>
                <div className="profile-modal-actions">
                  <button
                    type="button"
                    className="button button-ghost"
                    onClick={() => setPasswordOpen(false)}
                  >
                    Cancelar
                  </button>
                  <button
                    type="submit"
                    className="button button-green"
                    disabled={saving}
                  >
                    {saving ? "Actualizando…" : "Cambiar contraseña"}
                  </button>
                </div>
              </form>
            </section>
          </div>
        )}
      </div>
    </main>
  );
}

const defaultRatings = [
  {
    key: "bullet",
    name: "Bala",
    rating: 1500,
    gamesPlayed: 0,
    hasRecord: false,
  },
  {
    key: "blitz",
    name: "Blitz",
    rating: 1500,
    gamesPlayed: 0,
    hasRecord: false,
  },
  {
    key: "rapid",
    name: "Rápidas",
    rating: 1500,
    gamesPlayed: 0,
    hasRecord: false,
  },
  {
    key: "classical",
    name: "Clásica",
    rating: 1500,
    gamesPlayed: 0,
    hasRecord: false,
  },
];
const managedAvatar = (value?: string | null) =>
  Boolean(
    value &&
    /^\/uploads\/avatars\/[0-9a-f]{32}\/avatar(?:-[0-9a-f]{32})?\.(png|jpg|webp)$/i.test(
      value,
    ),
  );
const medalName = (rank: number) =>
  rank === 1 ? "Oro" : rank === 2 ? "Plata" : "Bronce";

const tournamentStatusLabel = (status: string, participantStatus: string) => {
  if (participantStatus === "Archived") return "Retirado";
  return (
    (
      {
        Draft: "Borrador",
        Scheduled: "Programado",
        Running: "En curso",
        Finished: "Finalizado",
        Cancelled: "Cancelado",
      } as Record<string, string>
    )[status] ?? status
  );
};

const enrollmentStatusLabel = (status: string) =>
  (
    ({
      Pending: "Pendiente",
      Active: "Activo",
      Suspended: "Suspendido",
      Completed: "Completado",
      Cancelled: "Cancelado",
    }) as Record<string, string>
  )[status] ?? status;

const onlyDigits = (value: string, maximumLength: number) =>
  value.replace(/\D/g, "").slice(0, maximumLength);

const onlyNameCharacters = (value: string) =>
  value.replace(/[^\p{L}\p{M}\s'-]/gu, "").replace(/\s{2,}/g, " ");

const validateProfile = (form: UpdateProfileInput) => {
  if (form.firstName.trim().length < 2) return "Ingresa tus nombres.";
  if (form.lastName.trim().length < 2) return "Ingresa tus apellidos.";
  if (form.displayName.trim().length < 2)
    return "Ingresa un nombre visible válido.";
  if (!form.countryId) return "Selecciona tu país.";
  if (!form.documentType) return "Selecciona el tipo de documento.";
  const documentNumber = form.documentNumber ?? "";
  if (form.documentType === "DNI" && !/^\d{8}$/.test(documentNumber))
    return "El DNI debe tener exactamente 8 dígitos.";
  if (form.documentType === "CE" && !/^\d{9,13}$/.test(documentNumber))
    return "El carné de extranjería debe tener entre 9 y 13 dígitos.";
  if (!/^\d{7,15}$/.test(form.phoneNumber ?? ""))
    return "El teléfono debe tener entre 7 y 15 dígitos.";
  return null;
};
