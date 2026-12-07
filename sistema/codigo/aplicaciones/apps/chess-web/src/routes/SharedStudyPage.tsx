import { useEffect, useMemo, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import type { Color } from 'chess.js'
import { apiClient } from '../infrastructure/http/apiClient'
import { SharedChessBoard } from '../features/chess/SharedChessBoard'
import { createChessPosition } from '../features/chess/chessNotation'
import { createReplaySnapshots, downloadChessText, readPgnHeader } from '../features/chess/studyReplay'
import { buildAnalysisUrl } from '../features/chess/analysisNavigation'
import './SharedStudyPage.css'

type Chapter = { id: string; name: string; fen: string; pgn: string; orientation: string; sortOrder: number }
type Study = { title: string; description: string; chapters: Chapter[] }

export function SharedStudyPage() {
  const { token = '' } = useParams()
  const [study, setStudy] = useState<Study | null>(null)
  const [failed, setFailed] = useState(false)
  const [chapterId, setChapterId] = useState('')
  const [ply, setPly] = useState(0)
  const [flipped, setFlipped] = useState(false)
  const selectedChapter = useMemo(() => !study ? undefined : study.chapters.find(chapter => chapter.id === chapterId) || [...study.chapters].sort((left, right) => left.sortOrder - right.sortOrder)[0], [study, chapterId])
  const snapshots = useMemo(() => selectedChapter ? createReplaySnapshots(selectedChapter.fen, selectedChapter.pgn) : [], [selectedChapter])
  const selectedSnapshot = snapshots[Math.min(ply, Math.max(0, snapshots.length - 1))]
  const position = useMemo(() => { try { return selectedSnapshot ? createChessPosition(selectedSnapshot.fen) : null } catch { return null } }, [selectedSnapshot])
  const orientation: Color = selectedChapter?.orientation === 'black' ? (flipped ? 'w' : 'b') : (flipped ? 'b' : 'w')
  const white = selectedChapter ? readPgnHeader(selectedChapter.pgn, 'White', 'Blancas') : 'Blancas'
  const black = selectedChapter ? readPgnHeader(selectedChapter.pgn, 'Black', 'Negras') : 'Negras'
  const result = selectedChapter ? readPgnHeader(selectedChapter.pgn, 'Result', '*') : '*'

  useEffect(() => { void apiClient.get<Study>(`/studies/shared/${encodeURIComponent(token)}`).then(response => setStudy(response.data)).catch(() => setFailed(true)) }, [token])
  useEffect(() => { setPly(0); setFlipped(false) }, [selectedChapter?.id])
  if (failed) return <div className="workspace-page shared-study-page"><div className="page-container shared-study-state empty-state"><span className="eyebrow">Estudio compartido</span><h1>Enlace no disponible</h1><p>El enlace es inválido, venció o fue revocado. Solicita al propietario un nuevo enlace si aún necesitas acceso.</p><Link className="button button-ghost" to="/estudios">Volver a Estudios</Link></div></div>
  if (!study) return <div className="workspace-page shared-study-page"><div className="page-container shared-study-state"><span className="eyebrow">Estudio compartido</span><h1>Cargando estudio…</h1><p>Comprobando el enlace temporal y sus permisos de solo lectura.</p></div></div>

  const chooseChapter = (id: string) => { setChapterId(id); setPly(0) }
  const exportPgn = () => selectedChapter && downloadChessText(`${selectedChapter.name.replace(/[^a-z0-9]+/gi, '_').toLowerCase() || 'estudio'}.pgn`, selectedChapter.pgn || '*', 'application/x-chess-pgn;charset=utf-8')

  return <div className="workspace-page shared-study-page"><div className="page-container shared-study-shell">
    <header className="shared-study-heading"><Link className="button button-ghost button-small" to="/estudios">← Volver a Estudios</Link><div><span className="eyebrow">Estudio compartido</span><h1>{study.title}</h1><p>{study.description || 'Sin descripción.'}</p></div></header>
    <div className="shared-study-notice" role="status"><strong>Solo lectura</strong><span>Este enlace temporal permite navegar, girar, exportar y analizar de forma local. No modifica capítulos ni partidas.</span></div>
    <section className="shared-study-layout study-readonly">
      <nav className="shared-study-chapters record-detail" aria-label="Capítulos del estudio"><div className="shared-panel-heading"><span className="eyebrow">Capítulos</span><h2>{study.chapters.length}</h2></div>{study.chapters.length === 0 ? <p>Este estudio todavía no tiene capítulos.</p> : [...study.chapters].sort((left, right) => left.sortOrder - right.sortOrder).map(chapter => <button type="button" key={chapter.id} className={'button button-ghost study-chapter-select' + (selectedChapter?.id === chapter.id ? ' is-active' : '')} onClick={() => chooseChapter(chapter.id)}><span>{chapter.sortOrder}. {chapter.name}</span><small aria-hidden="true">{readPgnHeader(chapter.pgn, 'Result', '*')}</small></button>)}</nav>
      <main className="shared-study-board record-detail">
        {selectedChapter ? <>
          <div className="shared-board-heading"><div><span className="eyebrow">Capítulo</span><h2>{selectedChapter.name}</h2><p>Orientación: {orientation === 'b' ? 'negras' : 'blancas'}.</p></div><div className="study-game-meta" aria-label="Datos de la partida del capítulo"><span>{white}</span><strong>{result}</strong><span>{black}</span></div></div>
          {position ? <SharedChessBoard mode="analysis" game={position} orientation={orientation} title={'Posición de ' + selectedChapter.name} disabled /> : <p className="shared-study-invalid" role="alert">Este capítulo contiene un FEN o PGN que no se puede representar.</p>}
          <div className="shared-study-actions"><button className="button button-ghost button-small" type="button" onClick={() => setFlipped(value => !value)}>Girar tablero</button><button className="button button-ghost button-small" type="button" onClick={exportPgn}>Exportar PGN</button><Link className="button button-green button-small" to={buildAnalysisUrl({ fen: selectedChapter.fen, pgn: selectedChapter.pgn, source: 'study', returnTo: `/estudios/compartido/${token}`, ply, orientation, title: selectedChapter.name })}>Analizar esta posición</Link></div>
        </> : <p>Este estudio todavía no tiene capítulos.</p>}
      </main>
      {selectedChapter && <aside className="shared-study-moves record-detail"><div className="shared-panel-heading"><span className="eyebrow">Jugadas</span><h2>{selectedSnapshot?.label ?? 'Inicio'}</h2></div><div className="replay-controls" aria-label="Navegación de jugadas"><button type="button" className="button button-ghost" disabled={ply === 0} onClick={() => setPly(0)}>⏮</button><button type="button" className="button button-ghost" disabled={ply === 0} onClick={() => setPly(value => value - 1)}>◀</button><button type="button" className="button button-ghost" disabled={ply >= snapshots.length - 1} onClick={() => setPly(value => value + 1)}>▶</button><button type="button" className="button button-ghost" disabled={ply >= snapshots.length - 1} onClick={() => setPly(snapshots.length - 1)}>⏭</button></div>{snapshots.length > 1 ? <ol className="study-move-list" aria-label="Jugadas del capítulo">{snapshots.slice(1).map(snapshot => <li key={snapshot.ply}><button type="button" className={snapshot.ply === ply ? 'is-current' : ''} onClick={() => setPly(snapshot.ply)}>{snapshot.label}</button></li>)}</ol> : <p className="shared-study-empty-moves">El capítulo no tiene jugadas registradas.</p>}<details><summary>Datos de la posición</summary><label>FEN actual<textarea readOnly aria-label={'FEN de ' + selectedChapter.name} value={selectedSnapshot?.fen ?? selectedChapter.fen} /></label><label>PGN del capítulo<textarea readOnly aria-label={'PGN de ' + selectedChapter.name} value={selectedChapter.pgn} /></label></details></aside>}
    </section>
  </div></div>
}
