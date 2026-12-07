import { useCallback, useEffect, useState } from "react";
import { createPortal } from "react-dom";
import { useNavigate } from "react-router-dom";
import { useAppSelector } from "../../app/hooks";
import { apiClient } from "../../infrastructure/http/apiClient";
import "./BattleRushInvitation.css";

type PendingBattle = { id: string; challengerUserId: string; opponentUserId: string; difficulty: string; status: string; durationMinutes: number; targetExercises: number; maximumErrors: number };

// Mounted by the public shell so a challenge is actionable from every
// authenticated frontoffice route, just as the legacy Main layout modal was.
export function BattleRushInvitation() {
  const user = useAppSelector((state) => state.auth.user);
  const navigate = useNavigate();
  const [invitation, setInvitation] = useState<PendingBattle | null>(null);
  const [busy, setBusy] = useState(false);
  const load = useCallback(async () => {
    if (!user) { setInvitation(null); return; }
    const result = await apiClient.get<PendingBattle[]>("/training/battle-rush");
    setInvitation(result.data.find((battle) => battle.status === "Pending" && battle.opponentUserId === user.userId) ?? null);
  }, [user]);
  useEffect(() => {
    void load().catch(() => undefined);
    const timer = globalThis.setInterval(() => void load().catch(() => undefined), 4000);
    return () => globalThis.clearInterval(timer);
  }, [load]);
  useEffect(() => {
    if (!invitation) return;
    const previousOverflow = document.body.style.overflow;
    document.body.style.overflow = "hidden";
    return () => { document.body.style.overflow = previousOverflow; };
  }, [invitation]);
  if (!invitation) return null;
  const respond = async (accepted: boolean) => {
    if (busy) return;
    setBusy(true);
    try {
      await apiClient.post(`/training/battle-rush/${invitation.id}/${accepted ? "accept" : "cancel"}`);
      setInvitation(null);
      if (accepted) navigate(`/entrenar/battle-rush/${encodeURIComponent(invitation.id)}`);
    } finally { setBusy(false); }
  };
  return createPortal(<div className="battle-invitation-backdrop" data-testid="battle-rush-invitation-backdrop" role="presentation"><section className="battle-invitation" role="dialog" aria-modal="true" aria-labelledby="battle-invitation-title"><span>Battle Rush</span><h2 id="battle-invitation-title">Te han retado</h2><p>Un jugador te invita a una batalla de dificultad <strong>{({ Easy: "Fácil", Normal: "Normal", Hard: "Difícil" })[invitation.difficulty] ?? invitation.difficulty}</strong>.</p><dl><div><dt>Tiempo</dt><dd>{invitation.durationMinutes} min</dd></div><div><dt>Ejercicios</dt><dd>{invitation.targetExercises}</dd></div><div><dt>Errores máximos</dt><dd>{invitation.maximumErrors}</dd></div></dl><p className="battle-invitation-note">Al aceptar, ambos jugadores reciben una cuenta regresiva sincronizada de 3 segundos.</p><footer><button type="button" className="button button-ghost" disabled={busy} onClick={() => void respond(false)}>Rechazar</button><button type="button" className="button button-green" disabled={busy} onClick={() => void respond(true)}>{busy ? "Procesando…" : "¡Acepto el reto!"}</button></footer></section></div>, document.body);
}
