import { useCallback, useEffect, useState, type FormEvent } from "react";
import { isAxiosError } from "axios";
import { useFeedback } from "../components/FeedbackDialog";
import { apiClient } from "../infrastructure/http/apiClient";
import {
  BackofficePagination,
  useBackofficePagination,
} from "../components/Pagination";
import { BackofficeBulkArchiveButton } from "../components/BackofficeBulkArchiveButton";

type Configuration = {
  id: string;
  durationMinutes: number;
  targetExercises: number;
  maximumErrors: number;
  isActive: boolean;
  updatedAtUtc: string;
  revision: number;
};
type Battle = {
  id: string;
  challengerName: string;
  opponentName: string;
  difficulty: string;
  origin: string;
  status: string;
  durationMinutes: number;
  targetExercises: number;
  maximumErrors: number;
  createdAtUtc: string;
  startedAtUtc: string | null;
  endsAtUtc: string | null;
  finishedAtUtc: string | null;
  challengerCorrectAnswers: number;
  opponentCorrectAnswers: number;
  challengerErrors: number;
  opponentErrors: number;
  attemptCount: number;
};

export function AdminBattleRushPage() {
  const feedback = useFeedback();
  const [configuration, setConfiguration] = useState<Configuration | null>(
    null,
  );
  const [durationMinutes, setDurationMinutes] = useState(3);
  const [targetExercises, setTargetExercises] = useState(10);
  const [maximumErrors, setMaximumErrors] = useState(3);
  const [loading, setLoading] = useState(true);
  const [battles, setBattles] = useState<Battle[]>([]);
  const [workingBattleId, setWorkingBattleId] = useState<string | null>(null);
  const load = useCallback(async () => {
    setLoading(true);
    try {
      const [configurationResult, battlesResult] = await Promise.all([
        apiClient.get<Configuration | null>(
          "/admin/training/battle-rush/configuration",
        ),
        apiClient.get<Battle[]>("/admin/training/battle-rush/battles"),
      ]);
      const result = configurationResult.data;
      setConfiguration(result);
      setBattles(battlesResult.data);
      if (result) {
        setDurationMinutes(result.durationMinutes);
        setTargetExercises(result.targetExercises);
        setMaximumErrors(result.maximumErrors);
      }
    } catch {
      feedback.error(
        "No se pudo cargar Battle Rush",
        "Verifica que tu cuenta tenga permisos de administrador.",
      );
    } finally {
      setLoading(false);
    }
  }, [feedback]);
  useEffect(() => {
    void load();
  }, [load]);
  const save = async (event: FormEvent) => {
    event.preventDefault();
    try {
      const result = (
        await apiClient.put<Configuration>(
          "/admin/training/battle-rush/configuration",
          {
            durationMinutes,
            targetExercises,
            maximumErrors,
            expectedRevision: configuration?.revision ?? null,
          },
        )
      ).data;
      setConfiguration(result);
      feedback.success(
        "Configuración actualizada",
        "Battle Rush ya tiene una única configuración activa.",
      );
    } catch (error) {
      if (isAxiosError(error) && error.response?.status === 409) {
        await load();
        feedback.error(
          "La configuración cambió en otra sesión",
          "Se cargó la versión vigente. Revisa los valores antes de volver a guardar.",
        );
        return;
      }
      feedback.error(
        "No se pudo guardar",
        "Usa valores válidos y vuelve a intentarlo.",
      );
    }
  };
  const cancelBattle = async (battle: Battle) => {
    setWorkingBattleId(battle.id);
    try {
      await apiClient.post(
        `/admin/training/battle-rush/battles/${battle.id}/cancel`,
      );
      await load();
      feedback.success(
        "Batalla cancelada",
        "La operación fue cerrada sin eliminar sus intentos ni su historial.",
      );
    } catch {
      feedback.error(
        "No se pudo cancelar",
        "Una batalla finalizada conserva su resultado y no puede cancelarse.",
      );
    } finally {
      setWorkingBattleId(null);
    }
  };
  const pagination = useBackofficePagination(battles);
  return (
    <div className="admin-page">
      <div className="admin-page-heading">
        <span>Operación de entrenamiento</span>
        <h1>Battle Rush</h1>
        <p>
          Define el tiempo, objetivo y máximo de errores que se copian de forma
          inmutable en cada batalla nueva.
        </p>
      </div>
      <section className="admin-panel record-editor">
        <div className="record-editor-heading">
          <div>
            <span>Configuración activa</span>
            <h2>
              {configuration ? "Reglas vigentes" : "Crear reglas iniciales"}
            </h2>
            <p>
              Los ejercicios deben estar activos y configurados en el modo{" "}
              <code>Battle</code> antes de que un jugador pueda crear una
              batalla.
            </p>
          </div>
        </div>
        {loading ? (
          <p>Cargando configuración…</p>
        ) : (
          <form className="catalog-form" onSubmit={save}>
            <label>
              Duración (minutos)
              <input
                required
                type="number"
                min="1"
                max="60"
                value={durationMinutes}
                onChange={(event) =>
                  setDurationMinutes(Number(event.target.value))
                }
              />
            </label>
            <label>
              Ejercicios objetivo
              <input
                required
                type="number"
                min="1"
                max="100"
                value={targetExercises}
                onChange={(event) =>
                  setTargetExercises(Number(event.target.value))
                }
              />
            </label>
            <label>
              Máximo de errores
              <input
                required
                type="number"
                min="1"
                max="100"
                value={maximumErrors}
                onChange={(event) =>
                  setMaximumErrors(Number(event.target.value))
                }
              />
            </label>
            <div className="record-editor-actions">
              <button className="button button-green" type="submit">
                Guardar configuración
              </button>
            </div>
          </form>
        )}
      </section>
      <section className="admin-panel record-grid-panel">
        <div className="record-editor-heading">
          <div>
            <span>Operación</span>
            <h2>Batallas recientes</h2>
            <p>
              Las cancelaciones administrativas solo aplican a batallas
              pendientes o en curso; una batalla finalizada preserva su
              resultado.
            </p>
          </div>
          <BackofficeBulkArchiveButton selectedCount={0} />
        </div>
        <div className="record-grid-scroll">
          <table className="record-grid">
            <thead>
              <tr>
                <th>Jugadores</th>
                <th>Estado</th>
                <th>Reglas</th>
                <th>Marcador</th>
                <th>Intentos</th>
                <th>Creada</th>
                <th>Acción</th>
              </tr>
            </thead>
            <tbody>
              {pagination.pageItems.map((battle) => (
                <tr key={battle.id}>
                  <td>
                    <strong>{battle.challengerName}</strong>
                    <br />
                    <small>
                      vs. {battle.opponentName} · {battle.difficulty}/
                      {battle.origin}
                    </small>
                  </td>
                  <td>
                    <span
                      className={
                        battle.status === "Pending" ||
                        battle.status === "Running"
                          ? "status-active"
                          : "status-inactive"
                      }
                    >
                      {battle.status}
                    </span>
                  </td>
                  <td>
                    {battle.durationMinutes} min · {battle.targetExercises}{" "}
                    objetivo · {battle.maximumErrors} errores
                  </td>
                  <td>
                    {battle.challengerCorrectAnswers}/{battle.challengerErrors}{" "}
                    · {battle.opponentCorrectAnswers}/{battle.opponentErrors}
                  </td>
                  <td>{battle.attemptCount}</td>
                  <td>
                    {new Date(battle.createdAtUtc).toLocaleString("es-PE")}
                  </td>
                  <td>
                    {battle.status === "Pending" ||
                    battle.status === "Running" ? (
                      <button
                        type="button"
                        className="button button-small button-ghost"
                        disabled={workingBattleId === battle.id}
                        onClick={() => void cancelBattle(battle)}
                      >
                        {workingBattleId === battle.id
                          ? "Cancelando…"
                          : "Cancelar"}
                      </button>
                    ) : (
                      "Sin acción"
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        <BackofficePagination {...pagination} label="batallas" />
        {!loading && battles.length === 0 && (
          <p className="table-empty">No hay batallas registradas.</p>
        )}
      </section>
    </div>
  );
}
