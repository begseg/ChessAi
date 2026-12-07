import { faBackwardStep, faChevronLeft, faChevronRight, faForwardStep } from '@fortawesome/free-solid-svg-icons'
import { FontAwesomeIcon } from '@fortawesome/react-fontawesome'
import type { ReactNode } from 'react'
import { AnalysisMoveTreeList } from './AnalysisMoveTreeList'
import type { AnalysisMoveTree } from './analysisMoveTree'
import { ClassroomAnalysisPanel } from './ClassroomAnalysisPanel'

type Props = {
  fen: string
  moveCount: number
  selectedPly: number
  tree: AnalysisMoveTree | null
  summary: string
  onSelectPly: (ply: number) => void
  actions?: ReactNode
  unavailableMessage?: string
}

export function ReplayAnalysisWorkspace({ fen, moveCount, selectedPly, tree, summary, onSelectPly, actions, unavailableMessage }: Props) {
  const selectedId = selectedPly === 0
    ? 'root'
    : tree?.nodes.find((node) => node.ply === selectedPly)?.id ?? 'root'

  return <>
    <header><h2>Análisis</h2><small>Stockfish analiza la posición seleccionada sin alterar la partida.</small></header>
    <div className="game-analysis-workspace">
      <div className="game-analysis-summary">
        <strong>{moveCount} jugada{moveCount === 1 ? '' : 's'} registrada{moveCount === 1 ? '' : 's'}</strong>
        <p>{summary}</p>
      </div>
      {unavailableMessage
        ? <div className="classroom-analysis-panel"><div className="classroom-analysis-status is-error">{unavailableMessage}</div></div>
        : <ClassroomAnalysisPanel fen={fen} showPositionEvaluation />}
      {!unavailableMessage && <section className="game-analysis-positions" aria-label="Posiciones de la partida">
        <header><strong>Posiciones de la partida</strong><small>Pasa el mouse o enfoca una jugada para ver su miniatura.</small></header>
        <nav className="replay-controls" aria-label="Navegación del análisis">
          <button type="button" className="button button-ghost" aria-label="Inicio del análisis" disabled={selectedPly === 0} onClick={() => onSelectPly(0)}><FontAwesomeIcon icon={faBackwardStep} /></button>
          <button type="button" className="button button-ghost" aria-label="Posición anterior" disabled={selectedPly === 0} onClick={() => onSelectPly(Math.max(0, selectedPly - 1))}><FontAwesomeIcon icon={faChevronLeft} /></button>
          <span>Posición {selectedPly}/{moveCount}</span>
          <button type="button" className="button button-ghost" aria-label="Posición siguiente" disabled={selectedPly === moveCount} onClick={() => onSelectPly(Math.min(moveCount, selectedPly + 1))}><FontAwesomeIcon icon={faChevronRight} /></button>
          <button type="button" className="button button-ghost" aria-label="Final del análisis" disabled={selectedPly === moveCount} onClick={() => onSelectPly(moveCount)}><FontAwesomeIcon icon={faForwardStep} /></button>
        </nav>
        <div className="game-analysis-move-tree">
          {tree
            ? <AnalysisMoveTreeList tree={tree} selectedId={selectedId} onSelect={(node) => onSelectPly(Math.min(moveCount, node.ply))} />
            : <p className="analysis-empty-moves">La partida no tiene posiciones para previsualizar.</p>}
        </div>
      </section>}
    </div>
    {actions && <div className="game-analysis-actions">{actions}</div>}
  </>
}
