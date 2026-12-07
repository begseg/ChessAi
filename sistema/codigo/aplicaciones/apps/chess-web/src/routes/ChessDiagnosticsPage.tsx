import { useMemo, useState } from 'react'
import { useFeedback } from '../components/FeedbackDialog'
import { SharedChessBoard } from '../features/chess/SharedChessBoard'
import { useBoardAppearanceCatalog } from '../features/chess/BoardAppearanceProvider'
import { createChessPosition } from '../features/chess/chessNotation'
import { defaultUserPreferences, type UserPreferences } from '../features/auth/preferences'

const standardFen = 'rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1'
type Snapshot = { fen: string; pgn: string; label: string }
type DiagnosticTab = 'board' | 'rating' | 'external-rating'

function glickoResult(rating: number, rd: number, volatility: number, inactiveDays: number, opponentRating: number, opponentRd: number, result: number, scale = 173.7178, tau = .5) {
  // Same isolated Glicko-2 reference equations as legacy CUtils.js. This is
  // deliberately a diagnostic calculation: it never updates a real rating.
  const decayedRd = inactiveDays <= 0 ? rd : Math.min(Math.sqrt(rd ** 2 + ((volatility * 50) * (inactiveDays / 30)) ** 2), 600)
  const q = Math.log(10) / 400
  const mu = (rating - 1500) / scale
  const opponentMu = (opponentRating - 1500) / scale
  const phi = decayedRd / scale
  const opponentPhi = opponentRd / scale
  const g = 1 / Math.sqrt(1 + (3 * q ** 2 * opponentPhi ** 2) / Math.PI ** 2)
  const expected = 1 / (1 + Math.exp(-g * (mu - opponentMu)))
  const variance = 1 / (g ** 2 * expected * (1 - expected))
  const delta = q * phi ** 2 * g * (result - expected)
  const nextPhi = Math.sqrt(1 / ((1 / phi ** 2) + (1 / variance)))
  const a = Math.log(volatility ** 2)
  const f = (value: number) => {
    const exp = Math.exp(value)
    return (exp * (delta ** 2 - phi ** 2 - variance - exp)) / (2 * (phi ** 2 + variance + exp) ** 2) - ((value - a) / tau ** 2)
  }
  let lower = a
  let upper = delta ** 2 > phi ** 2 + variance ? Math.log(delta ** 2 - phi ** 2 - variance) : a - 1
  while (f(upper) < 0) upper -= 1
  let lowerValue = f(lower)
  let upperValue = f(upper)
  for (let step = 0; step < 40 && Math.abs(upper - lower) > .000001; step++) {
    const middle = lower + ((lower - upper) * lowerValue) / (upperValue - lowerValue)
    const middleValue = f(middle)
    if (middleValue * upperValue < 0) { lower = upper; lowerValue = upperValue } else lowerValue /= 2
    upper = middle; upperValue = middleValue
  }
  const nextVolatility = Math.exp(lower / 2)
  return { expected, decayedRd, delta: delta * scale, rating: rating + delta * scale, rd: nextPhi * scale, volatility: nextVolatility }
}

export function ChessDiagnosticsPage() {
  const feedback = useFeedback()
  const catalog = useBoardAppearanceCatalog()
  const [tab, setTab] = useState<DiagnosticTab>('board')
  const [fenInput, setFenInput] = useState(standardFen)
  const [pgnInput, setPgnInput] = useState('')
  const [snapshots, setSnapshots] = useState<Snapshot[]>([{ fen: standardFen, pgn: '', label: 'Posición inicial' }])
  const [snapshotIndex, setSnapshotIndex] = useState(0)
  const [orientation, setOrientation] = useState<'w' | 'b'>('w')
  const [appearance, setAppearance] = useState<UserPreferences>(defaultUserPreferences)
  const [rating, setRating] = useState(1500)
  const [ratingRd, setRatingRd] = useState(350)
  const [volatility, setVolatility] = useState(.06)
  const [inactiveDays, setInactiveDays] = useState(0)
  const [opponentRating, setOpponentRating] = useState(1500)
  const [opponentRd, setOpponentRd] = useState(350)
  const [result, setResult] = useState(1)
  const current = snapshots[snapshotIndex]
  const position = useMemo(() => { try { return createChessPosition(current.fen) } catch { return null } }, [current.fen])
  const ratingResult = glickoResult(rating, ratingRd, volatility, inactiveDays, opponentRating, opponentRd, result)
  const variants = catalog.pieceVariants.filter((item) => !appearance.pieceCollectionId || item.pieceCollectionId === appearance.pieceCollectionId)

  const loadPosition = () => {
    try {
      const initial = createChessPosition(fenInput)
      const next: Snapshot[] = [{ fen: initial.fen(), pgn: '', label: 'Posición inicial' }]
      if (pgnInput.trim()) {
        const loaded = createChessPosition(initial.fen())
        loaded.loadPgn(pgnInput)
        const replay = createChessPosition(initial.fen())
        for (const san of loaded.history()) {
          replay.move(san)
          next.push({ fen: replay.fen(), pgn: replay.pgn(), label: `${next.length}. ${san}` })
        }
      }
      setSnapshots(next)
      setSnapshotIndex(next.length - 1)
    } catch {
      feedback.error('No se pudo cargar el diagnóstico', 'El FEN o PGN no es válido para la posición inicial indicada.')
    }
  }

  return <div className="workspace-page"><div className="page-container">
    <div className="workspace-heading"><span className="eyebrow">Herramientas técnicas</span><h1>Diagnóstico de tablero y Elo</h1><p>Equivalente seguro de ChessBoardTest, ChessBoardEloTest y ChessBoardEloTestExterno. No crea partidas, no consulta usuarios reales ni escribe en la base de datos.</p></div>
    <section className="record-detail diagnostics-workspace">
      <div className="record-tabs" role="tablist" aria-label="Herramienta técnica">
        <button type="button" role="tab" aria-selected={tab === 'board'} className={tab === 'board' ? 'active' : ''} onClick={() => setTab('board')}>Tablero</button>
        <button type="button" role="tab" aria-selected={tab === 'rating'} className={tab === 'rating' ? 'active' : ''} onClick={() => setTab('rating')}>Elo local</button>
        <button type="button" role="tab" aria-selected={tab === 'external-rating'} className={tab === 'external-rating' ? 'active' : ''} onClick={() => setTab('external-rating')}>Elo externo</button>
      </div>

      {tab === 'board' && <section className="diagnostic-board" aria-label="Prueba de tablero">
        <div className="catalog-form"><label>FEN inicial<textarea aria-label="FEN inicial de prueba" value={fenInput} onChange={event => setFenInput(event.target.value)} /></label><label>PGN de prueba<textarea aria-label="PGN de prueba" value={pgnInput} onChange={event => setPgnInput(event.target.value)} placeholder="1. e4 e5 2. Cf3" /></label><div className="analysis-actions"><label>Orientación<select aria-label="Orientación" value={orientation} onChange={event => setOrientation(event.target.value as 'w' | 'b')}><option value="w">Blancas abajo</option><option value="b">Negras abajo</option></select></label><button className="button button-green" type="button" onClick={loadPosition}>Cargar FEN/PGN</button><button className="button button-ghost" type="button" onClick={() => setOrientation(value => value === 'w' ? 'b' : 'w')}>Girar tablero</button></div></div>
        <fieldset className="diagnostic-appearance"><legend>Configuración de tablero</legend><label>Tablero<select aria-label="Tablero de prueba" value={appearance.boardThemeId ?? ''} onChange={event => setAppearance(current => ({ ...current, boardThemeId: event.target.value || null }))}><option value="">Predeterminado</option>{catalog.boardThemes.map(item => <option key={item.id} value={item.id}>{item.name}</option>)}</select></label><label>Borde<select aria-label="Borde de prueba" value={appearance.boardBorderThemeId ?? ''} onChange={event => setAppearance(current => ({ ...current, boardBorderThemeId: event.target.value || null }))}><option value="">Predeterminado</option>{catalog.boardBorders.map(item => <option key={item.id} value={item.id}>{item.name}</option>)}</select></label><label>Piezas<select aria-label="Piezas de prueba" value={appearance.pieceCollectionId ?? ''} onChange={event => setAppearance(current => ({ ...current, pieceCollectionId: event.target.value || null, pieceVariantId: null }))}><option value="">Piezas estándar</option>{catalog.pieceCollections.map(item => <option key={item.id} value={item.id}>{item.name}</option>)}</select></label><label>Filtros<select aria-label="Filtro de piezas" value={appearance.pieceVariantId ?? ''} disabled={!appearance.pieceCollectionId} onChange={event => setAppearance(current => ({ ...current, pieceVariantId: event.target.value || null }))}><option value="">Color estándar</option>{variants.map(item => <option key={item.id} value={item.id}>{item.name}</option>)}</select></label><label>Tamaño<select aria-label="Tamaño de piezas" value={appearance.pieceSize ?? 1} onChange={event => setAppearance(current => ({ ...current, pieceSize: Number(event.target.value) }))}>{[.6,.7,.8,.9,1,1.1,1.2,1.3,1.4,1.5].map(value => <option key={value} value={value}>{value}</option>)}</select></label></fieldset>
        {position && <SharedChessBoard mode="analysis" game={position} orientation={orientation} title="Tablero de diagnóstico" disabled preferences={appearance} />}
        <div className="replay-controls"><button className="button button-ghost" type="button" disabled={snapshotIndex === 0} onClick={() => setSnapshotIndex(0)}>Primera</button><button className="button button-ghost" type="button" disabled={snapshotIndex === 0} onClick={() => setSnapshotIndex(index => index - 1)}>Anterior</button><span>{current.label} · {snapshotIndex + 1}/{snapshots.length}</span><button className="button button-ghost" type="button" disabled={snapshotIndex === snapshots.length - 1} onClick={() => setSnapshotIndex(index => index + 1)}>Siguiente</button><button className="button button-ghost" type="button" disabled={snapshotIndex === snapshots.length - 1} onClick={() => setSnapshotIndex(snapshots.length - 1)}>Última</button></div>
        <details className="position-details" open><summary>Datos de diagnóstico</summary><label>FEN<textarea readOnly value={current.fen} /></label><label>PGN<textarea readOnly value={current.pgn || 'Sin movimientos'} /></label></details>
      </section>}

      {tab !== 'board' && <section className="diagnostic-rating" aria-label={tab === 'rating' ? 'Prueba Elo local' : 'Prueba Elo externo'}><p>{tab === 'rating' ? 'Calculadora Glicko-2 aislada, equivalente al test local legacy.' : 'Calculadora Glicko-2 aislada para referencia externa; no consulta ni sincroniza proveedores.'}</p><div className="catalog-form"><label>Rating del jugador<input aria-label="Rating del jugador" type="number" min="100" max="4000" value={rating} onChange={event => setRating(Number(event.target.value))} /></label><label>Desviación actual (RD)<input aria-label="Desviación actual" type="number" min="1" max="600" step=".1" value={ratingRd} onChange={event => setRatingRd(Number(event.target.value))} /></label><label>Volatilidad (σ)<input aria-label="Volatilidad" type="number" min=".001" max="1" step=".001" value={volatility} onChange={event => setVolatility(Number(event.target.value))} /></label><label>Días de inactividad<input aria-label="Días de inactividad" type="number" min="0" max="3650" value={inactiveDays} onChange={event => setInactiveDays(Number(event.target.value))} /></label><label>{tab === 'rating' ? 'Rating rival' : 'Rating externo'}<input aria-label="Rating rival" type="number" min="100" max="4000" value={opponentRating} onChange={event => setOpponentRating(Number(event.target.value))} /></label><label>Desviación rival (RD)<input aria-label="Desviación rival" type="number" min="1" max="600" step=".1" value={opponentRd} onChange={event => setOpponentRd(Number(event.target.value))} /></label><label>Resultado<select aria-label="Resultado de simulación" value={result} onChange={event => setResult(Number(event.target.value))}><option value={1}>Victoria</option><option value={0.5}>Tablas</option><option value={0}>Derrota</option></select></label></div><section className="stat-grid"><div className="stat-card"><span>Resultado esperado</span><strong>{(ratingResult.expected * 100).toFixed(1)}%</strong></div><div className="stat-card"><span>Cambio de rating</span><strong>{ratingResult.delta > 0 ? '+' : ''}{ratingResult.delta.toFixed(2)}</strong></div><div className="stat-card"><span>Nuevo rating</span><strong>{ratingResult.rating.toFixed(2)}</strong></div><div className="stat-card"><span>Nuevo RD</span><strong>{ratingResult.rd.toFixed(2)}</strong></div><div className="stat-card"><span>Nueva volatilidad</span><strong>{ratingResult.volatility.toFixed(6)}</strong></div><div className="stat-card"><span>RD tras inactividad</span><strong>{ratingResult.decayedRd.toFixed(2)}</strong></div></section><p className="replay-position-caption">Diagnóstico únicamente. El cálculo competitivo real conserva sus reglas de variante, ritmo, elegibilidad y liquidación autoritativa.</p></section>}
    </section>
  </div></div>
}
