import { useEffect, useMemo, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { type Square } from 'chess.js'
import { useFeedback } from '../components/FeedbackDialog'
import { SharedChessBoard } from '../features/chess/SharedChessBoard'
import { createLegacyLessonPosition } from '../features/chess/chessNotation'
import { apiClient } from '../infrastructure/http/apiClient'
import './LessonDetailPage.css'

type LessonCategory = { id: string; code: string; name: string; description: string; sortOrder: number }
type Lesson = { id: string; categoryId: string; categoryName: string; code: string; name: string; description: string; fen: string; maximumMoves: number }

function lessonFenWithWhiteTurn(fen: string) {
  const fields = fen.split(' ')
  if (fields.length >= 2) fields[1] = 'w'
  return fields.join(' ')
}

export function LessonDetailPage() {
  const { lessonId = '' } = useParams()
  const navigate = useNavigate()
  const feedback = useFeedback()
  const [categories, setCategories] = useState<LessonCategory[]>([])
  const [lessons, setLessons] = useState<Lesson[]>([])
  const [loading, setLoading] = useState(true)
  const [currentFen, setCurrentFen] = useState<string | null>(null)
  const [selectedSquare, setSelectedSquare] = useState<Square | null>(null)
  const [movesUsed, setMovesUsed] = useState(0)
  const [lastMove, setLastMove] = useState<{ from: Square; to: Square } | null>(null)
  const [status, setStatus] = useState('Selecciona una pieza blanca para comenzar.')

  useEffect(() => {
    let active = true
    Promise.all([apiClient.get<LessonCategory[]>('/public/lesson-categories'), apiClient.get<Lesson[]>('/public/lessons')])
      .then(([categoryResult, lessonResult]) => {
        if (!active) return
        setCategories(categoryResult.data)
        setLessons(lessonResult.data)
      })
      .catch(() => { if (active) feedback.error('No se pudo cargar la lección', 'Inténtalo nuevamente al recuperar la conexión.') })
      .finally(() => { if (active) setLoading(false) })
    return () => { active = false }
  }, [feedback])

  const lesson = lessons.find(item => item.id === lessonId) ?? null
  const category = categories.find(item => item.id === lesson?.categoryId) ?? null
  const categoryLessons = useMemo(() => lesson
    ? lessons.filter(item => item.categoryId === lesson.categoryId).sort((left, right) => left.code.localeCompare(right.code, 'es'))
    : [], [lesson, lessons])
  const lessonIndex = lesson ? categoryLessons.findIndex(item => item.id === lesson.id) : -1
  const maximumMoves = Math.max(0, lesson?.maximumMoves ?? 0)
  const hasMoveLimit = maximumMoves > 0
  const game = useMemo(() => {
    if (!currentFen) return null
    try { return createLegacyLessonPosition(currentFen) } catch { return null }
  }, [currentFen])

  useEffect(() => {
    if (!lesson) return
    setCurrentFen(lesson.fen)
    setSelectedSquare(null)
    setLastMove(null)
    setMovesUsed(0)
    setStatus('Selecciona una pieza blanca para comenzar.')
  }, [lesson?.id])

  const legalTargets = useMemo(() => {
    if (!game || !selectedSquare || (hasMoveLimit && movesUsed >= maximumMoves)) return new Set<Square>()
    try { return new Set(game.moves({ square: selectedSquare, verbose: true }).map(move => move.to as Square)) } catch { return new Set<Square>() }
  }, [game, hasMoveLimit, movesUsed, selectedSquare])

  const selectSquare = (square: Square) => {
    if (!game || (hasMoveLimit && movesUsed >= maximumMoves)) return
    if (selectedSquare && selectedSquare !== square && legalTargets.has(square)) {
      movePiece(selectedSquare, square)
      return
    }
    const piece = game.get(square)
    if (piece?.color === 'w') {
      setSelectedSquare(square)
      setStatus('Selecciona una casilla resaltada.')
    }
  }

  const movePiece = (from: Square, to: Square) => {
    if (!game || (hasMoveLimit && movesUsed >= maximumMoves)) return
    try {
      const next = createLegacyLessonPosition(game.fen())
      const move = next.move({ from, to, promotion: 'q' })
      if (!move) throw new Error('Jugada no disponible.')
      setCurrentFen(lessonFenWithWhiteTurn(next.fen()))
      setMovesUsed(current => current + 1)
      setLastMove({ from, to })
      setSelectedSquare(null)
      const nextMovesUsed = movesUsed + 1
      setStatus(hasMoveLimit && nextMovesUsed >= maximumMoves ? `Límite de ${maximumMoves} movimientos alcanzado. Reintenta la posición o continúa.` : `Movimiento ${move.san} registrado.`)
    } catch {
      setSelectedSquare(null)
      setStatus('Esa jugada no es válida para esta posición guiada.')
    }
  }

  const navigateLesson = (offset: number) => {
    const target = categoryLessons[lessonIndex + offset]
    if (target) navigate(`/aprender/lecciones/${target.id}`)
  }

  const retryPosition = () => {
    if (!lesson) return
    setCurrentFen(lesson.fen)
    setSelectedSquare(null)
    setLastMove(null)
    setMovesUsed(0)
    setStatus('Posición reiniciada. Selecciona una pieza blanca para comenzar.')
  }

  if (loading) return <main id="main-content" className="lesson-detail-page"><p className="lesson-detail-loading" role="status">Preparando lección…</p></main>
  if (!lesson) return <main id="main-content" className="lesson-detail-page"><section className="lesson-detail-not-found"><h1>Lección no encontrada</h1><p>La lección solicitada no está disponible en el catálogo activo.</p><Link className="button button-ghost" to="/aprender">← Volver a lecciones</Link></section></main>

  const remainingMoves = Math.max(0, maximumMoves - movesUsed)
  const progress = categoryLessons.length > 0 ? ((lessonIndex + 1) / categoryLessons.length) * 100 : 0

  return <main id="main-content" className="lesson-detail-page">
    <div className="lesson-detail-shell">
      <header className="lesson-detail-header">
        <nav className="lesson-detail-breadcrumb" aria-label="Ruta de la lección">
          <Link to="/aprender">← Volver</Link><span>Lecciones</span><b aria-hidden="true">›</b><span>{category?.name ?? lesson.categoryName}</span><b aria-hidden="true">›</b><strong>{lesson.name}</strong>
        </nav>
        <div className="lesson-detail-title-row">
          <h1>{lesson.name}</h1>
          <div className="lesson-detail-progress"><span>Lección {Math.max(1, lessonIndex + 1)} de {Math.max(1, categoryLessons.length)}</span><progress value={progress} max="100" aria-label={`Progreso de la lección ${Math.max(1, lessonIndex + 1)} de ${Math.max(1, categoryLessons.length)}`} /></div>
        </div>
      </header>

      <section className="lesson-detail-workspace" aria-label={`Contenido de ${lesson.name}`}>
        <section className="lesson-detail-board-card">
          {game ? <SharedChessBoard mode="exercise" game={game} orientation="w" title={`Tablero de ${lesson.name}`} selected={selectedSquare} legalTargets={legalTargets} lastMove={lastMove} playerColor="w" disabled={hasMoveLimit && movesUsed >= maximumMoves} onSquareSelect={selectSquare} onMoveIntent={movePiece} /> : <p role="alert">La posición de esta lección no es válida.</p>}
        </section>

        <aside className="lesson-detail-sidebar">
          <header><span className="lesson-detail-mark" aria-hidden="true">♞</span><h2>Lección</h2></header>
          <section className="lesson-detail-information">
            <h3>{lesson.name}</h3>
            <p>{lesson.description || 'Sigue la posición guiada y completa el objetivo indicado.'}</p>
            <strong>{hasMoveLimit ? <>Movimientos: {movesUsed} / {maximumMoves} <small>(restan {remainingMoves})</small></> : <>Movimientos: {movesUsed} <small>(sin límite)</small></>}</strong>
            <p className="lesson-detail-status" role="status">{status}</p>
            <button type="button" className="lesson-detail-retry" onClick={retryPosition}>↻ Reintentar posición</button>
          </section>
          <footer>
            <button type="button" className="button button-green" disabled={lessonIndex <= 0} onClick={() => navigateLesson(-1)}>‹ Anterior</button>
            <button type="button" className="button button-green" disabled={lessonIndex < 0 || lessonIndex >= categoryLessons.length - 1} onClick={() => navigateLesson(1)}>Siguiente ›</button>
          </footer>
        </aside>
      </section>
    </div>
  </main>
}
