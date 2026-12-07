import { Fragment, useEffect, useRef, useState, type KeyboardEvent as ReactKeyboardEvent } from 'react'
import { createPortal } from 'react-dom'
import { Chess, type Color, type PieceSymbol } from 'chess.js'
import { canPromoteAnalysisVariation, type AnalysisMoveNode, type AnalysisMoveTree } from './analysisMoveTree'

type Props = {
  tree: AnalysisMoveTree
  selectedId: string
  disabled?: boolean
  focusToken?: number
  onSelect: (node: AnalysisMoveNode) => void
  onAddVariation?: (node: AnalysisMoveNode) => void
  onPromote?: (node: AnalysisMoveNode) => void
  onDelete?: (node: AnalysisMoveNode) => void
}

type PositionPreview = { node: AnalysisMoveNode; left: number; top: number; size: number }

const thumbnailPieceGlyph: Record<Color, Record<PieceSymbol, string>> = {
  w: { p: '♙', n: '♘', b: '♗', r: '♖', q: '♕', k: '♔' },
  b: { p: '♟', n: '♞', b: '♝', r: '♜', q: '♛', k: '♚' },
}

function PositionThumbnail({ preview }: { preview: PositionPreview }) {
  let game: Chess
  try { game = new Chess(preview.node.fen) }
  catch { return null }
  const label = `Posición después de ${preview.node.moveNumber}${preview.node.color === 'w' ? '.' : '…'} ${preview.node.san}`
  return createPortal(<aside
    id={`analysis-position-preview-${preview.node.id}`}
    className="analysis-position-preview"
    role="tooltip"
    aria-label={label}
    style={{ left: preview.left, top: preview.top, width: preview.size }}
  >
    <strong>{preview.node.moveNumber}{preview.node.color === 'w' ? '.' : '…'} {preview.node.san}</strong>
    <div className="analysis-position-preview-board" role="img" aria-label={label}>
      {game.board().flatMap((rank, rankIndex) => rank.map((piece, fileIndex) => <span
        aria-hidden="true"
        className={(rankIndex + fileIndex) % 2 === 0 ? 'is-light' : 'is-dark'}
        key={`${rankIndex}-${fileIndex}`}
      >{piece ? thumbnailPieceGlyph[piece.color][piece.type] : ''}</span>))}
    </div>
    <small>{game.turn() === 'w' ? 'Juegan blancas' : 'Juegan negras'}</small>
  </aside>, document.body)
}

export function AnalysisMoveTreeList({ tree, selectedId, disabled, focusToken = 0, onSelect, onAddVariation, onPromote, onDelete }: Props) {
  const selected = useRef<HTMLButtonElement | null>(null)
  const container = useRef<HTMLDivElement | null>(null)
  const menu = useRef<HTMLDivElement | null>(null)
  const menuReturnFocus = useRef<HTMLButtonElement | null>(null)
  const [menuId, setMenuId] = useState<string | null>(null)
  const [positionPreview, setPositionPreview] = useState<PositionPreview | null>(null)
  const activePath = new Set<string>()
  let active = tree.nodes.find(node => node.id === selectedId)
  while (active) { activePath.add(active.id); active = active.parent.id === 'root' ? undefined : active.parent as AnalysisMoveNode }
  useEffect(() => {
    selected.current?.scrollIntoView?.({ behavior: 'smooth', block: 'nearest' })
  }, [selectedId])
  useEffect(() => { if (focusToken > 0) (selected.current ?? container.current)?.focus() }, [focusToken])
  useEffect(() => { setMenuId(null) }, [tree])
  useEffect(() => {
    if (!menuId) return
    const timer = window.setTimeout(() => menu.current?.querySelector<HTMLButtonElement>('[role="menuitem"]:not(:disabled)')?.focus(), 0)
    return () => window.clearTimeout(timer)
  }, [menuId])
  useEffect(() => {
    const close = (event: PointerEvent) => { if (!container.current?.contains(event.target as Node)) setMenuId(null) }
    document.addEventListener('pointerdown', close)
    return () => document.removeEventListener('pointerdown', close)
  }, [])
  useEffect(() => {
    if (!positionPreview) return
    const dismiss = () => setPositionPreview(null)
    window.addEventListener('resize', dismiss)
    window.addEventListener('scroll', dismiss, true)
    return () => { window.removeEventListener('resize', dismiss); window.removeEventListener('scroll', dismiss, true) }
  }, [positionPreview])

  const showPositionPreview = (node: AnalysisMoveNode, anchor: HTMLButtonElement) => {
    if (window.matchMedia?.('(max-width: 760px)').matches) return
    const rect = anchor.getBoundingClientRect()
    const size = Math.max(176, Math.min(224, window.innerWidth - 16))
    const totalHeight = size + 52
    const left = rect.left >= size + 16
      ? rect.left - size - 10
      : Math.min(window.innerWidth - size - 8, rect.right + 10)
    const top = Math.max(8, Math.min(window.innerHeight - totalHeight - 8, rect.top + rect.height / 2 - totalHeight / 2))
    setPositionPreview({ node, left: Math.max(8, left), top, size })
  }

  const closeMenu = (returnFocus = false) => {
    setMenuId(null)
    if (returnFocus) window.setTimeout(() => menuReturnFocus.current?.focus(), 0)
  }

  const navigateMenu = (event: ReactKeyboardEvent<HTMLDivElement>) => {
    const items = [...event.currentTarget.querySelectorAll<HTMLButtonElement>('[role="menuitem"]:not(:disabled)')]
    if (!items.length) return
    const current = items.indexOf(document.activeElement as HTMLButtonElement)
    if (event.key === 'Escape') { event.preventDefault(); event.stopPropagation(); closeMenu(true); return }
    if (event.key === 'Tab') { setMenuId(null); return }
    let next = -1
    if (event.key === 'ArrowDown') next = current < 0 ? 0 : (current + 1) % items.length
    if (event.key === 'ArrowUp') next = current < 0 ? items.length - 1 : (current - 1 + items.length) % items.length
    if (event.key === 'Home') next = 0
    if (event.key === 'End') next = items.length - 1
    if (next >= 0) { event.preventDefault(); event.stopPropagation(); items[next].focus() }
  }

  const renderLine = (start: AnalysisMoveNode, variation: boolean, depth: number) => {
    const content = []
    let current: AnalysisMoveNode | undefined = start
    while (current) {
      const node: AnalysisMoveNode = current
      const isSelected = selectedId === node.id
      const isTabStop = isSelected || (selectedId === 'root' && node.id === tree.root.children[0]?.id)
      const alternatives = node.parent.children.slice(1)
      content.push(<Fragment key={node.id}>
        <div className="analysis-move-row" role="none">
          <span className="analysis-move-number">{node.moveNumber}{node.color === 'w' ? '.' : '…'}</span>
          <button ref={isSelected ? selected : undefined} tabIndex={isTabStop ? 0 : -1} role="treeitem" aria-level={depth + 1} aria-selected={isSelected} aria-expanded={node.children.length ? true : undefined} type="button" disabled={disabled} className={`analysis-move${variation ? ' is-variation' : ''}${activePath.has(node.id) ? ' is-active-path' : ''}${isSelected ? ' is-current' : ''}`} aria-current={isSelected ? 'step' : undefined} aria-label={`${node.moveNumber}${node.color === 'w' ? '.' : '…'} ${node.san}${variation ? ', variante' : ''}`} aria-describedby={positionPreview?.node.id === node.id ? `analysis-position-preview-${node.id}` : undefined} onMouseEnter={(event) => showPositionPreview(node, event.currentTarget)} onMouseLeave={() => setPositionPreview(null)} onFocus={(event) => showPositionPreview(node, event.currentTarget)} onBlur={() => setPositionPreview(null)} onClick={() => onSelect(node)} onContextMenu={(event) => { if (disabled) return; event.preventDefault(); setPositionPreview(null); onSelect(node); menuReturnFocus.current = event.currentTarget; setMenuId(node.id) }} onKeyDown={(event) => { if (event.key === 'ContextMenu' || (event.shiftKey && event.key === 'F10')) { event.preventDefault(); setPositionPreview(null); menuReturnFocus.current = event.currentTarget; setMenuId(node.id) } }}><span>{node.san}</span>{node.nags.length > 0 && <small>{node.nags.join(' ')}</small>}</button>
          {node.comment && <span className="analysis-move-comment">{node.comment}</span>}
          {(onAddVariation || onPromote || onDelete) && <div className="analysis-variation-actions">
            <button tabIndex={isTabStop ? 0 : -1} className="analysis-variation-trigger" type="button" disabled={disabled} aria-haspopup="menu" aria-controls={menuId === node.id ? `analysis-variation-menu-${node.id}` : undefined} aria-expanded={menuId === node.id} aria-label={`Acciones de ${node.san}`} title="Acciones de variante" onClick={(event) => { menuReturnFocus.current = event.currentTarget; setMenuId(current => current === node.id ? null : node.id) }}>⋮</button>
            {menuId === node.id && <div ref={menu} id={`analysis-variation-menu-${node.id}`} className="analysis-variation-menu" role="menu" aria-label={`Acciones de ${node.san}`} onKeyDown={navigateMenu}>
              {onAddVariation && <button tabIndex={-1} type="button" role="menuitem" onClick={() => { setMenuId(null); onAddVariation(node) }}>Agregar variante</button>}
              {onPromote && <button tabIndex={-1} type="button" role="menuitem" disabled={!canPromoteAnalysisVariation(node)} onClick={() => { setMenuId(null); onPromote(node) }}>Promover a principal</button>}
              {onDelete && <button tabIndex={-1} type="button" role="menuitem" className="is-danger" onClick={() => { setMenuId(null); onDelete(node) }}>Eliminar rama</button>}
            </div>}
          </div>}
        </div>
        {node.parent.children[0] === node && alternatives.map((alternative: AnalysisMoveNode) => <div className="analysis-variation-block" role="group" data-depth={depth + 1} key={alternative.id}>{renderLine(alternative, true, depth + 1)}</div>)}
      </Fragment>)
      current = node.children[0]
    }
    return content
  }

  if (!tree.root.children[0]) return <p className="analysis-empty-moves">Importa o carga un PGN para navegar sus jugadas.</p>
  return <><div ref={container} className="analysis-move-tree" role="tree" aria-label="Árbol de jugadas" tabIndex={-1} onKeyDown={event => { if (event.key === 'Escape' && (menuId || positionPreview)) { event.preventDefault(); setPositionPreview(null); if (menuId) closeMenu(true) } }}>{renderLine(tree.root.children[0], false, 0)}</div>{positionPreview && <PositionThumbnail preview={positionPreview} />}</>
}
