import { Chess } from 'chess.js'
import { faChartLine } from '@fortawesome/free-solid-svg-icons'
import { FontAwesomeIcon } from '@fortawesome/react-fontawesome'
import { useEffect, useRef, useState } from 'react'
import { StockfishEngine, type ClassroomAnalysisResult } from './stockfishEngine'

type Props = { fen: string; showPositionEvaluation?: boolean }

function terminalMessage(fen: string) {
  try {
    const chess = new Chess(fen)
    if (!chess.isGameOver()) return null
    if (chess.isCheckmate()) return 'Jaque mate. No hay jugadas legales.'
    if (chess.isStalemate()) return 'Tablas por ahogado. No hay jugadas legales.'
    if (chess.isDraw()) return 'Tablas. No hay jugadas legales.'
    return 'Posición final. No hay jugadas legales.'
  } catch {
    return 'Posición no válida para analizar.'
  }
}

export function ClassroomAnalysisPanel({ fen, showPositionEvaluation = false }: Props) {
  const previousFen = useRef<string | null>(null)
  const [result, setResult] = useState<ClassroomAnalysisResult | null>(null)
  const [status, setStatus] = useState('Analizando posición...')
  const [isError, setIsError] = useState(false)

  useEffect(() => {
    const terminal = terminalMessage(fen)
    if (terminal) {
      setResult(null)
      setStatus(terminal)
      setIsError(terminal === 'Posición no válida para analizar.')
      previousFen.current = fen
      return
    }

    const engine = new StockfishEngine()
    const delay = previousFen.current === null ? 0 : 300
    previousFen.current = fen
    let active = true
    setResult(null)
    setStatus('Analizando posición...')
    setIsError(false)
    const timer = window.setTimeout(() => {
      void engine.analyzeClassroom(fen).then(value => {
        if (!active) return
        setResult(value)
        setStatus('')
      }).catch(error => {
        if (!active) return
        setResult(null)
        setStatus(error instanceof Error ? error.message : 'No se pudo iniciar el motor de análisis.')
        setIsError(true)
      })
    }, delay)

    return () => {
      active = false
      window.clearTimeout(timer)
      engine.dispose()
    }
  }, [fen])

  return <section className="classroom-analysis-panel" aria-live="polite" aria-label="Análisis de posición">
    <div className="classroom-analysis-title"><FontAwesomeIcon icon={faChartLine} aria-hidden="true" /> Mejores jugadas</div>
    <div className="classroom-analysis-lines">
      {result
        ? <>
            {showPositionEvaluation && <div className="classroom-analysis-evaluation" aria-label="Evaluación de la posición">
              <span>Evaluación de la posición</span>
              <strong className={`classroom-analysis-eval is-${result.lines[0]?.tone ?? 'neutral'}`}>{result.lines[0]?.evaluation ?? '—'}</strong>
              <small>Un valor positivo favorece a blancas; uno negativo, a negras.</small>
            </div>}
            <div className="classroom-analysis-depth">{result.evaluator} · Profundidad: {result.depth}</div>
            {result.lines.map((line, index) => <div className={`classroom-analysis-line${index === 0 ? ' is-best' : ''}`} key={`${index}:${line.san}:${line.continuation}`}>
              <span className={`classroom-analysis-eval is-${line.tone}`}>{line.evaluation}</span>
              <strong className="classroom-analysis-move">{line.san}</strong>
              <span className="classroom-analysis-pv">{line.continuation}</span>
            </div>)}
          </>
        : <div className={`classroom-analysis-status${isError ? ' is-error' : ''}`}>{status || 'Sin resultados.'}</div>}
    </div>
  </section>
}
