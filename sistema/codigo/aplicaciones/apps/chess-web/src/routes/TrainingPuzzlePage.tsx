import { faArrowLeft, faArrowRight, faCheck, faLightbulb, faRotateRight } from "@fortawesome/free-solid-svg-icons";
import { FontAwesomeIcon } from "@fortawesome/react-fontawesome";
import { useCallback, useEffect, useRef, useState } from "react";
import { Link, useNavigate, useSearchParams } from "react-router-dom";
import { useAppSelector } from "../app/hooks";
import { useFeedback } from "../components/FeedbackDialog";
import { ClassroomChessBoard } from "../features/chess/ClassroomChessBoard";
import { applyChessMove } from "../features/chess/chessNotation";
import { apiClient } from "../infrastructure/http/apiClient";
import "./LegacyPuzzlesPage.css";

type Puzzle = {
  id: string; topicId: string; topicName: string; code: string; name: string;
  description: string; fen: string | null; initialMove: string; hint: string;
  sortOrder: number; mode: string; difficulty: string; attemptCount: number;
  maximumAttempts: number; isSolved: boolean; reviewSolution?: string | null;
};
type Progress = { availablePuzzles: number; solvedPuzzles: number; attemptsUsed: number; score: number };
type PuzzleStep = { isAccepted: boolean; automaticMoves: string[]; isComplete: boolean };

function coordinateMove(value: string) {
  const match = /^([a-h][1-8])([a-h][1-8])([qrbn])?$/i.exec(value.trim());
  if (!match) throw new Error("La respuesta automática del ejercicio no tiene un formato válido.");
  return { from: match[1].toLowerCase(), to: match[2].toLowerCase(), promotion: match[3]?.toLowerCase() };
}

export function TrainingPuzzlePage() {
  const [searchParams] = useSearchParams();
  const navigate = useNavigate();
  const feedback = useFeedback();
  const playerName = useAppSelector((state) => state.auth.user?.displayName) ?? "Jugador";
  const topicId = searchParams.get("topicId") ?? "";
  const difficulty = searchParams.get("difficulty") ?? "Normal";
  const [puzzles, setPuzzles] = useState<Puzzle[]>([]);
  const [progress, setProgress] = useState<Progress | null>(null);
  const [index, setIndex] = useState(0);
  const [moves, setMoves] = useState<string[]>([]);
  const [answer, setAnswer] = useState("");
  const [boardVersion, setBoardVersion] = useState(0);
  const [showHint, setShowHint] = useState(false);
  const [autoAdvance, setAutoAdvance] = useState(false);
  const [resumeComplete, setResumeComplete] = useState(false);
  const [sequenceComplete, setSequenceComplete] = useState(false);
  const [moveFeedback, setMoveFeedback] = useState("");
  const [submitting, setSubmitting] = useState(false);
  const [result, setResult] = useState<{ correct: boolean; attemptNumber: number } | null>(null);
  const commandRef = useRef<{ answer: string; commandId: string } | null>(null);
  const catalogKeyRef = useRef("");
  const pendingSequenceCompleteRef = useRef(false);

  const load = useCallback(async () => {
    const params = new URLSearchParams();
    if (topicId) params.set("topicId", topicId);
    if (difficulty) params.set("difficulty", difficulty);
    const path = `/training/puzzles${params.size ? `?${params.toString()}` : ""}`;
    const [catalog, userProgress] = await Promise.all([
      apiClient.get<Puzzle[]>(path),
      apiClient.get<Progress>("/training/progress"),
    ]);
    setPuzzles(catalog.data);
    setProgress(userProgress.data);
    const catalogKey = `${topicId}|${difficulty}`;
    if (catalogKeyRef.current !== catalogKey) {
      catalogKeyRef.current = catalogKey;
      const firstPending = catalog.data.findIndex((item) => !item.isSolved && item.attemptCount < item.maximumAttempts);
      setResumeComplete(catalog.data.length > 0 && firstPending < 0);
      setIndex(firstPending >= 0 ? firstPending : 0);
      setMoves([]); setAnswer(""); setShowHint(false); setResult(null); setSequenceComplete(false); setMoveFeedback(""); setBoardVersion((current) => current + 1);
    } else {
      setIndex((current) => Math.min(current, Math.max(0, catalog.data.length - 1)));
    }
    return catalog.data;
  }, [difficulty, topicId]);

  useEffect(() => { void load().catch(() => feedback.error("No se pudieron cargar los ejercicios", "Vuelve a intentarlo al recuperar la conexión.")); }, [feedback, load]);

  const puzzle = puzzles[index];
  const puzzleFen = puzzle?.fen ?? "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
  const playerColor = puzzleFen.split(/\s+/)[1] === "b" ? "b" : "w";
  const sequence = puzzle?.fen ? moves.join(" ") : answer.trim();
  const exhausted = Boolean(puzzle && puzzle.attemptCount >= puzzle.maximumAttempts);
  const locked = Boolean(puzzle && (puzzle.isSolved || exhausted));
  const goNext = (catalog = puzzles) => {
    pendingSequenceCompleteRef.current = false;
    if (catalog.length === 0) return;
    const currentIndex = Math.max(0, catalog.findIndex((item) => item.id === puzzle?.id));
    const orderedIndexes = [
      ...catalog.slice(currentIndex + 1).map((_, offset) => currentIndex + 1 + offset),
      ...catalog.slice(0, currentIndex).map((_, itemIndex) => itemIndex),
    ];
    const nextUnsolved = orderedIndexes.find((itemIndex) => !catalog[itemIndex].isSolved && catalog[itemIndex].attemptCount < catalog[itemIndex].maximumAttempts);
    if (nextUnsolved === undefined) setResumeComplete(true);
    else { setResumeComplete(false); setIndex(nextUnsolved); }
    setMoves([]); setAnswer(""); setShowHint(false); setResult(null); setSequenceComplete(false); setMoveFeedback(""); setBoardVersion((current) => current + 1);
  };
  const reset = () => { pendingSequenceCompleteRef.current = false; setMoves([]); setAnswer(""); setResult(null); setSequenceComplete(false); setMoveFeedback(""); setBoardVersion((current) => current + 1); };
  const submit = async () => {
    if (!puzzle || !sequence || locked || submitting) return;
    const prior = commandRef.current;
    const commandId = prior?.answer === sequence ? prior.commandId : crypto.randomUUID();
    commandRef.current = { answer: sequence, commandId };
    setSubmitting(true);
    try {
      const response = await apiClient.post<{ isCorrect: boolean; attemptNumber: number }>(`/training/puzzles/${puzzle.id}/attempts`, { answer: sequence, commandId });
      const attempt = response.data;
      setResult({ correct: attempt.isCorrect, attemptNumber: attempt.attemptNumber });
      commandRef.current = null;
      const updatedCatalog = await load();
      if (attempt.isCorrect) feedback.success("¡Correcto!", `Resolviste el ejercicio en el intento ${attempt.attemptNumber}.`);
      else feedback.info("Inténtalo de nuevo", `Se registró el intento ${attempt.attemptNumber}.`);
      if (autoAdvance && (attempt.isCorrect || attempt.attemptNumber >= puzzle.maximumAttempts)) goNext(updatedCatalog);
    } catch {
      feedback.error("No se pudo validar la secuencia", "Puedes reintentar; la operación conserva su identificador para no duplicar intentos.");
    } finally { setSubmitting(false); }
  };

  useEffect(() => {
    if (sequenceComplete && moves.length > 0 && !locked && !submitting && !result) void submit();
  // submit intentionally depends on the current rendered sequence.
  // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [sequenceComplete, moves, locked, submitting, result]);

  return <main id="main-content" className="legacy-puzzles-page" tabIndex={-1}>
    <header className="legacy-puzzles-header">
      <Link to="/entrenar" className="legacy-puzzles-back"><FontAwesomeIcon icon={faArrowLeft} /> Volver</Link>
      <div><span>Modo ejercicios</span><h1>Entrenamiento táctico</h1></div>
      {progress && <p aria-live="polite">{progress.solvedPuzzles}/{progress.availablePuzzles} resueltos · {progress.attemptsUsed} intentos · {progress.score} puntos</p>}
    </header>
    {puzzles.length === 0 ? <section className="legacy-puzzles-empty"><h2>No hay ejercicios disponibles</h2><p>No existen ejercicios activos para la dificultad o tema seleccionado.</p><button type="button" className="button button-green" onClick={() => navigate("/entrenar")}>Volver a entrenar</button></section> : resumeComplete ? <section className="legacy-puzzles-empty"><h2>No quedan ejercicios pendientes</h2><p>Ya resolviste o completaste los intentos de todos los ejercicios de esta selección.</p><button type="button" className="button button-green" onClick={() => navigate("/entrenar")}>Volver a entrenar</button></section> : puzzle && <section className="legacy-puzzles-layout" aria-labelledby="puzzle-title">
      <div className="legacy-puzzle-board">
        <ClassroomChessBoard
          key={`${puzzle.id}-${boardVersion}`}
          mode="exercise"
          fen={puzzleFen}
          revision={0}
          disabled={locked}
          showSidePanel={false}
          title={`Ejercicio ${puzzle.name}`}
          displayOrientation={playerColor}
          playerColor={playerColor}
          controllableColors={[playerColor]}
          whitePlayerName={playerColor === "w" ? playerName : "Blancas"}
          whitePlayerDetail={playerColor === "w" ? "Selecciona una pieza y su destino" : `Ejercicio ${puzzle.name}`}
          blackPlayerName={playerColor === "b" ? playerName : "Negras"}
          blackPlayerDetail={playerColor === "b" ? "Selecciona una pieza y su destino" : `Ejercicio ${puzzle.name}`}
          onClientMove={async (from, to, promotion, revision, currentFen) => {
            const notation = `${from}${to}${promotion ?? ""}`.toLowerCase();
            const candidate = [...moves, notation];
            const response = await apiClient.post<PuzzleStep>(`/training/puzzles/${puzzle.id}/steps`, { answer: candidate.join(" ") });
            if (!response.data.isAccepted) {
              setMoveFeedback("Esa jugada no corresponde a la solución. Intenta otra vez.");
              return { fen: currentFen, revision, accepted: false };
            }
            const userPosition = applyChessMove(currentFen, { from, to, promotion });
            let finalFen = userPosition.fen;
            let lastMove = { from, to };
            for (const automaticMove of response.data.automaticMoves) {
              const reply = coordinateMove(automaticMove);
              finalFen = applyChessMove(finalFen, reply).fen;
              lastMove = { from: reply.from, to: reply.to };
            }
            setMoveFeedback(response.data.automaticMoves.length > 0 ? "El rival respondió automáticamente. Continúa con tu siguiente jugada." : "");
            pendingSequenceCompleteRef.current = response.data.isComplete;
            return {
              fen: finalFen,
              intermediateFen: response.data.automaticMoves.length > 0 ? userPosition.fen : undefined,
              revision: revision + 1 + response.data.automaticMoves.length,
              accepted: true,
              moves: [notation, ...response.data.automaticMoves],
              replyDelayMs: 800,
              lastMove,
            };
          }}
          onPositionChange={({ moves: selectedMoves }) => {
            setMoves(selectedMoves);
            if (pendingSequenceCompleteRef.current) {
              pendingSequenceCompleteRef.current = false;
              setSequenceComplete(true);
            }
          }}
        />
      </div>
      <aside className="legacy-puzzle-sidebar">
        <span className="legacy-puzzle-topic">{puzzle.topicName} · {puzzle.mode}</span>
        <h2 id="puzzle-title">{puzzle.name}</h2>
        <p>{puzzle.description}</p>
        {puzzle.initialMove && <p className="legacy-puzzle-context">Jugada de contexto: <b>{puzzle.initialMove}</b></p>}
        <div className={`legacy-puzzle-status${puzzle.isSolved || result?.correct ? " is-correct" : exhausted ? " is-exhausted" : ""}`} role="status">
          {puzzle.isSolved || result?.correct ? <><FontAwesomeIcon icon={faCheck} /> Ejercicio resuelto</> : exhausted ? "Intentos agotados" : `Intentos: ${puzzle.attemptCount}/${puzzle.maximumAttempts}`}
        </div>
        {puzzle.hint && <section className="legacy-puzzle-hint"><button type="button" onClick={() => setShowHint((current) => !current)} aria-expanded={showHint}><FontAwesomeIcon icon={faLightbulb} /> {showHint ? "Ocultar pista" : "Ver pista"}</button>{showHint && <p>{puzzle.hint}</p>}</section>}
        {puzzle.fen ? <p className="legacy-puzzle-sequence" aria-live="polite">Secuencia: <b>{moves.join(" ") || "Selecciona una jugada"}</b></p> : <label className="legacy-puzzle-answer">Tu respuesta<input aria-label={`Respuesta para ${puzzle.name}`} value={answer} onChange={(event) => setAnswer(event.target.value)} disabled={locked} placeholder="Ej.: e2e4 e7e5" /></label>}
        {moveFeedback && <p className="legacy-puzzle-feedback" role="status">{moveFeedback}</p>}
        {result && <p className={result.correct ? "legacy-puzzle-feedback correct" : "legacy-puzzle-feedback"}>{result.correct ? `Correcto en el intento ${result.attemptNumber}.` : exhausted ? "No quedan intentos: revisa la solución." : `Aún no es la solución. Intento ${result.attemptNumber}.`}</p>}
        {puzzle.reviewSolution && <section className="legacy-puzzle-solution"><h3>{puzzle.isSolved || result?.correct ? "Solución confirmada" : "Solución para revisar"}</h3><code>{puzzle.reviewSolution}</code></section>}
        <label className="legacy-puzzle-auto">
          <input type="checkbox" checked={autoAdvance} onChange={(event) => setAutoAdvance(event.target.checked)} />
          <span>Automático</span>
          <small>Al completar el ejercicio, continuar con el siguiente.</small>
        </label>
        <footer className="legacy-puzzle-actions">
          <button type="button" className="button button-ghost" onClick={reset} disabled={locked}><FontAwesomeIcon icon={faRotateRight} /> Reiniciar</button>
          <button type="button" className="button button-green" onClick={() => void submit()} disabled={locked || !sequence || submitting}>{submitting ? "Validando…" : "Validar secuencia"}</button>
          {(locked || result) && <button type="button" className="button button-outline" onClick={() => goNext()}>Siguiente <FontAwesomeIcon icon={faArrowRight} /></button>}
        </footer>
      </aside>
    </section>}
  </main>;
}
