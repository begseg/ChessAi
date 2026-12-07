import { useRef, useState, type CSSProperties, type MouseEvent, type PointerEvent } from 'react'
import { createPortal } from 'react-dom'
import { type Chess, type Color, type PieceSymbol, type Square } from 'chess.js'
import { useAppSelector } from '../../app/hooks'
import { useBoardAppearanceCatalog } from './BoardAppearanceProvider'
import { managedBoardAssetPath, resolveBoardAppearance } from './boardAppearance'
import type { UserPreferences } from '../auth/preferences'

const files = ['a', 'b', 'c', 'd', 'e', 'f', 'g', 'h'] as const
const annotationColors = new Set(['red', 'green', 'blue', 'yellow', 'gold'])

function isBoardSquare(value: string | null | undefined): value is Square {
  return Boolean(value && /^[a-h][1-8]$/.test(value))
}

function annotationColor(value: string): string {
  const normalized = value.trim().toLowerCase()
  return annotationColors.has(normalized) ? normalized : 'red'
}

/** Coordinates deliberately mirror legacy Board.drawArrow(): its SVG is an 8×8
 * layer over the board and reverses both axes whenever the board is flipped. */
function annotationSquareCenter(square: Square, orientation: Color) {
  const file = square.charCodeAt(0) - 'a'.charCodeAt(0)
  const rank = Number(square[1])
  return orientation === 'b'
    ? { x: 7 - file + .5, y: rank - 1 + .5 }
    : { x: file + .5, y: 8 - rank + .5 }
}

const normalizedArrowDimensions = {
  bodyWidth: .18,
  headWidth: .48,
  headLength: .34,
  startMargin: .28,
  endMargin: .18,
} as const

function normalizedArrowGeometry(from: Square, to: Square, orientation: Color): { transform: string; points: string } {
  let { x: startX, y: startY } = annotationSquareCenter(from, orientation)
  const { x: endX, y: endY } = annotationSquareCenter(to, orientation)
  const deltaX = endX - startX
  const deltaY = endY - startY
  const distance = Math.sqrt(deltaX * deltaX + deltaY * deltaY)
  const angle = Math.atan2(deltaY, deltaX) * (180 / Math.PI)
  const unitX = deltaX / distance
  const unitY = deltaY / distance
  startX += unitX * normalizedArrowDimensions.startMargin
  startY += unitY * normalizedArrowDimensions.startMargin
  const length = distance - normalizedArrowDimensions.startMargin - normalizedArrowDimensions.endMargin
  const bodyHalf = normalizedArrowDimensions.bodyWidth / 2
  const headHalf = normalizedArrowDimensions.headWidth / 2
  const headBase = length - normalizedArrowDimensions.headLength
  return {
    transform: `translate(${startX}, ${startY}) rotate(${angle})`,
    points: `0,${-bodyHalf} ${headBase},${-bodyHalf} ${headBase},${-headHalf} ${length},0 ${headBase},${headHalf} ${headBase},${bodyHalf} 0,${bodyHalf}`,
  }
}

function checkedKingSquare(game: Chess): Square | null {
  try {
    if (!game.inCheck()) return null
  } catch {
    // The classroom position editor deliberately renders incomplete drafts.
    return null
  }
  const checkedColor = game.turn()
  for (const rank of [1, 2, 3, 4, 5, 6, 7, 8]) {
    for (const file of files) {
      const square = `${file}${rank}` as Square
      const piece = game.get(square)
      if (piece?.type === 'k' && piece.color === checkedColor) return square
    }
  }
  return null
}

export type ChessBoardMode = 'read' | 'practice' | 'game' | 'analysis' | 'classroom' | 'exercise'
export type ChessBoardAnnotation = { id: string; kind: 'Arrow' | 'Square'; fromSquare: string; toSquare?: string | null; color: string }
export type ChessBoardAnnotationIntent = { kind: 'Arrow' | 'Square'; fromSquare: Square; toSquare?: Square; color: string }

/** Exact legacy Board.getStyleFromEvent mapping. */
export function legacyAnnotationColor(event: Pick<MouseEvent, 'shiftKey' | 'ctrlKey' | 'altKey'>): string {
  if (event.shiftKey && event.ctrlKey) return 'gold'
  if (event.shiftKey) return 'green'
  if (event.ctrlKey) return 'blue'
  if (event.altKey) return 'yellow'
  return 'red'
}

export const chessPieceGlyph: Record<Color, Record<PieceSymbol, string>> = {
  w: { p: '♙', n: '♘', b: '♗', r: '♖', q: '♕', k: '♔' },
  b: { p: '♟', n: '♞', b: '♝', r: '♜', q: '♛', k: '♚' },
}

export const chessPieceName: Record<PieceSymbol, string> = {
  p: 'Peón', n: 'Caballo', b: 'Alfil', r: 'Torre', q: 'Dama', k: 'Rey',
}

type Props = {
  mode: ChessBoardMode
  /** Visual variant; rules remain owned by the calling flow/server. */
  variant?: string
  game: Chess
  orientation: Color
  title: string
  selected?: Square | null
  legalTargets?: ReadonlySet<Square>
  lastMove?: { from: Square; to: Square } | null
  /** One local future move queued while the rival owns the turn. */
  premove?: { from: Square; to: Square } | null
  /** Color controlled by the viewer; remaining own pieces use legacy blue. */
  playerColor?: Color | null
  disabled?: boolean
  showCoordinates?: boolean
  annotations?: readonly ChessBoardAnnotation[]
  onAnnotationIntent?: (annotation: ChessBoardAnnotationIntent) => void
  onClearTransientAnnotations?: () => void
  preferences?: UserPreferences
  /** Legacy ChessBattle composes the opponent's visual choices into their half
   * of the same board instead of opening a second board. */
  opponentPreferences?: UserPreferences
  opponentColor?: Color | null
  onSquareSelect?: (square: Square) => void
  onSquareDoubleClick?: (square: Square) => void
  onMoveIntent?: (from: Square, to: Square) => void | Promise<void>
  editorPalette?: {
    selectedPiece: { color: Color; type: PieceSymbol } | null
    onPieceSelect: (piece: { color: Color; type: PieceSymbol }) => void
  }
}

/**
 * Presentational, accessible chessboard shared by practice, game, study, classroom and exercises.
 * It never calls an API or mutates a game: wrappers own interaction, authority and persistence.
 */
export function SharedChessBoard({
  mode,
  variant = 'standard',
  game,
  orientation,
  title,
  selected = null,
  legalTargets = new Set<Square>(),
  lastMove = null,
  premove = null,
  playerColor = null,
  disabled = false,
  showCoordinates,
  annotations = [],
  onAnnotationIntent,
  onClearTransientAnnotations,
  preferences: preferenceOverride,
  opponentPreferences,
  opponentColor = null,
  onSquareSelect,
  onSquareDoubleClick,
  onMoveIntent,
  editorPalette,
}: Props) {
  const [dragFrom, setDragFrom] = useState<Square | null>(null)
  const [dragOver, setDragOver] = useState<Square | null>(null)
  const [dragPointer, setDragPointer] = useState<{ x: number; y: number; squareSize: number } | null>(null)
  const [optimisticDrop, setOptimisticDrop] = useState<{
    from: Square
    to: Square
    piece: { color: Color; type: PieceSymbol }
  } | null>(null)
  const [localAnnotations, setLocalAnnotations] = useState<ChessBoardAnnotation[]>([])
  const pointerDragFrom = useRef<Square | null>(null)
  const pointerDragStart = useRef<{ x: number; y: number; squareSize: number } | null>(null)
  const annotationDragFrom = useRef<Square | null>(null)
  const localAnnotationSequence = useRef(0)
  const suppressPointerClick = useRef(false)
  const storedPreferences = useAppSelector((state) => state.auth.preferences)
  const preferences = preferenceOverride ?? storedPreferences
  const catalog = useBoardAppearanceCatalog()
  const ranks = orientation === 'w' ? [8, 7, 6, 5, 4, 3, 2, 1] : [1, 2, 3, 4, 5, 6, 7, 8]
  const boardFiles = orientation === 'w' ? files : [...files].reverse()
  const normalizedVariant = variant.trim().toLowerCase().replace(/[ _]+/g, '-')
  const isBlindVariant = normalizedVariant === 'blind' || normalizedVariant === 'ciego' || normalizedVariant === 'blind-chess'
  const isGhostVariant = normalizedVariant === 'ghost' || normalizedVariant === 'fantasma' || normalizedVariant === 'phantom' || normalizedVariant === 'phantom-chess'

  const appearance = resolveBoardAppearance(preferences, catalog)
  const opponentAppearance = opponentPreferences && opponentColor
    ? resolveBoardAppearance(opponentPreferences, catalog)
    : null
  const theme = appearance.boardTheme
  const border = appearance.boardBorder
  const coordinateMode = showCoordinates === false
    ? 'None'
    : showCoordinates === true
      ? (preferences.boardCoordinates === 'None' ? 'Outer' : preferences.boardCoordinates)
      : preferences.boardCoordinates ?? 'Outer'
  const background = managedBoardAssetPath(theme.backgroundImagePath)
  const borderImage = managedBoardAssetPath(border?.imagePath)
  const opponentBackground = managedBoardAssetPath(opponentAppearance?.boardTheme.backgroundImagePath)
  const opponentBorderImage = managedBoardAssetPath(opponentAppearance?.boardBorder?.imagePath)
  const topColor: Color = orientation === 'w' ? 'b' : 'w'
  const opponentIsTop = opponentColor === topColor
  const topBackground = opponentAppearance && opponentIsTop ? opponentBackground : background
  const bottomBackground = opponentAppearance && !opponentIsTop ? opponentBackground : background
  const topBorderImage = opponentAppearance && opponentIsTop ? opponentBorderImage : borderImage
  const bottomBorderImage = opponentAppearance && !opponentIsTop ? opponentBorderImage : borderImage
  const hasSplitAppearance = Boolean(opponentAppearance)
  const hasBoardBorder = Boolean(topBorderImage || bottomBorderImage)
  const boardStyle = {
    '--board-light': theme.lightSquareColor,
    '--board-dark': theme.darkSquareColor,
    '--board-background': background ? `url('${background}')` : undefined,
    '--board-background-top': topBackground ? `url('${topBackground}')` : undefined,
    '--board-background-bottom': bottomBackground ? `url('${bottomBackground}')` : undefined,
    '--board-border-image': borderImage ? `url('${borderImage}')` : undefined,
    '--board-border-image-top': topBorderImage ? `url('${topBorderImage}')` : 'none',
    '--board-border-image-bottom': bottomBorderImage ? `url('${bottomBorderImage}')` : 'none',
    '--board-border-slice': borderImage ? 30 : undefined,
    '--piece-size': preferences.pieceSize ?? 1,
  } as CSSProperties
  const checkedKing = checkedKingSquare(game)
  const supportsLocalAnnotations = !onAnnotationIntent && (mode === 'practice' || mode === 'game' || mode === 'exercise')
  const canAnnotate = Boolean(onAnnotationIntent) || supportsLocalAnnotations
  const renderedAnnotations = supportsLocalAnnotations ? [...annotations, ...localAnnotations] : annotations
  const squareAnnotations = renderedAnnotations.filter((annotation) => annotation.kind === 'Square' && isBoardSquare(annotation.fromSquare))
  const arrowAnnotations = renderedAnnotations.filter((annotation): annotation is ChessBoardAnnotation & { fromSquare: Square; toSquare: Square } => annotation.kind === 'Arrow' && isBoardSquare(annotation.fromSquare) && isBoardSquare(annotation.toSquare) && annotation.fromSquare !== annotation.toSquare)
  const emitAnnotation = (intent: ChessBoardAnnotationIntent) => {
    if (onAnnotationIntent) {
      onAnnotationIntent(intent)
      return
    }
    if (!supportsLocalAnnotations) return
    setLocalAnnotations((current) => {
      const sameShape = (annotation: ChessBoardAnnotation) => annotation.kind === intent.kind &&
        annotation.fromSquare === intent.fromSquare &&
        (intent.kind === 'Square' || annotation.toSquare === intent.toSquare)
      const existing = current.find(sameShape)
      const remaining = current.filter((annotation) => !sameShape(annotation))
      if (existing?.color === intent.color) return remaining
      localAnnotationSequence.current += 1
      return [...remaining, {
        id: `local-${localAnnotationSequence.current}`,
        kind: intent.kind,
        fromSquare: intent.fromSquare,
        toSquare: intent.toSquare,
        color: intent.color,
      }]
    })
  }
  const clearTransientAnnotations = () => {
    if (supportsLocalAnnotations) setLocalAnnotations((current) => current.filter((annotation) => annotation.color === 'gold'))
    if (renderedAnnotations.some((annotation) => annotation.color !== 'gold')) onClearTransientAnnotations?.()
  }
  const editorPieces: PieceSymbol[] = ['p', 'r', 'n', 'b', 'q', 'k']
  const palette = (color: Color) => editorPalette && <div className={`classroom-position-palette is-${color === 'w' ? 'white' : 'black'}`} aria-label={`Piezas ${color === 'w' ? 'blancas' : 'negras'}`}>
    {editorPieces.map((type) => {
      const active = editorPalette.selectedPiece?.color === color && editorPalette.selectedPiece.type === type
      const feminine = type === 'r' || type === 'q'
      const colorName = color === 'w' ? (feminine ? 'blanca' : 'blanco') : (feminine ? 'negra' : 'negro')
      return <button key={type} type="button" className={active ? 'is-selected' : undefined} aria-pressed={active} aria-label={`${chessPieceName[type]} ${colorName}`} onClick={() => editorPalette.onPieceSelect({ color, type })}>
        <PieceRenderer color={color} type={type} assets={appearance.pieceAssets} cssFilter={appearance.pieceVariant.cssFilter} justMoved={false} />
      </button>
    })}
  </div>
  const draggedPiece = dragFrom ? game.get(dragFrom) : null
  const draggedUsesOpponentAppearance = Boolean(draggedPiece && opponentAppearance && draggedPiece.color === opponentColor)
  const draggedPieceAppearance = draggedUsesOpponentAppearance ? opponentAppearance! : appearance
  const draggedPieceSize = draggedUsesOpponentAppearance ? opponentPreferences?.pieceSize : preferences.pieceSize
  return <>
  <div className={`shared-chess-board-frame${coordinateMode === 'Outer' ? ' has-outer-coordinates' : ''}${hasBoardBorder ? ' has-board-border-image' : ''}${hasSplitAppearance ? ' has-player-appearance-split' : ''}${editorPalette ? ' is-position-editor' : ''}`} style={boardStyle} data-opponent-appearance={hasSplitAppearance || undefined}>
    {palette('w')}
    <div className="shared-chess-board-stage">
      <div className={`practice-board board-theme-${theme.code.toLowerCase()}${hasBoardBorder ? ' has-board-border-image' : ''}${hasSplitAppearance ? ' has-player-appearance-split' : ''}${isBlindVariant ? ' chess-variant-blind practice-variant-blind' : ''}${isGhostVariant ? ' chess-variant-ghost practice-variant-ghost' : ''}`} role="grid" aria-label={title} data-chess-board-mode={mode} data-chess-variant={normalizedVariant} data-board-theme={theme.code} data-piece-collection={appearance.pieceCollection.code} data-piece-variant={appearance.pieceVariant.code} data-board-border={border?.code ?? 'NONE'} data-board-coordinates={coordinateMode} style={boardStyle} onContextMenu={(event) => { if (canAnnotate) event.preventDefault() }} onMouseLeave={() => { annotationDragFrom.current = null }}>
    {ranks.flatMap((rank) => boardFiles.map((file) => {
      const square = `${file}${rank}` as Square
      const actualPiece = game.get(square)
      const piece = optimisticDrop?.from === square
        ? undefined
        : optimisticDrop?.to === square
          ? optimisticDrop.piece
          : actualPiece
      const light = (files.indexOf(file) + rank) % 2 === 1
      const displayedOnTop = ranks.indexOf(rank) < 4
      const squareUsesOpponentAppearance = Boolean(opponentAppearance && displayedOnTop === opponentIsTop)
      const squareAppearance = squareUsesOpponentAppearance ? opponentAppearance! : appearance
      const squareStyle = {
        '--board-light': squareAppearance.boardTheme.lightSquareColor,
        '--board-dark': squareAppearance.boardTheme.darkSquareColor,
      } as CSSProperties
      const baseLabel = piece
        ? `${chessPieceName[piece.type]} ${piece.color === 'w' ? 'blanco' : 'negro'} en ${square}`
        : `Casilla ${square}`
      const isCheckedKing = square === checkedKing
      const label = `${baseLabel}${isCheckedKing ? ' — en jaque' : ''}`
      const isLegalTarget = legalTargets.has(square)
      const startPointerDrag = (event: PointerEvent<HTMLButtonElement>) => {
        if (event.button !== 0 || !piece || disabled || !onMoveIntent) return
        pointerDragFrom.current = square
        const squareBounds = event.currentTarget.getBoundingClientRect()
        pointerDragStart.current = {
          x: event.clientX,
          y: event.clientY,
          squareSize: squareBounds.width || event.currentTarget.clientWidth || 64,
        }
        event.currentTarget.setPointerCapture?.(event.pointerId)
      }
      const updatePointerDragTarget = (event: PointerEvent<HTMLButtonElement>) => {
        const from = pointerDragFrom.current
        const start = pointerDragStart.current
        if (!from || !start) return
        if (!dragPointer && Math.hypot(event.clientX - start.x, event.clientY - start.y) < 4) return
        setDragFrom(from)
        setDragPointer((current) => ({
          x: event.clientX,
          y: event.clientY,
          squareSize: current?.squareSize ?? start.squareSize,
        }))
        const target = typeof document.elementFromPoint === 'function'
          ? document.elementFromPoint(event.clientX, event.clientY)?.closest<HTMLElement>('[data-square]')?.dataset.square as Square | undefined
          : undefined
        setDragOver(target && target !== pointerDragFrom.current ? target : null)
      }
      const finishPointerDrag = (event: PointerEvent<HTMLButtonElement>) => {
        const from = pointerDragFrom.current
        if (!from) return
        pointerDragFrom.current = null
        pointerDragStart.current = null
        setDragFrom(null)
        setDragOver(null)
        setDragPointer(null)
        suppressPointerClick.current = true
        const target = typeof document.elementFromPoint === 'function'
          ? document.elementFromPoint(event.clientX, event.clientY)?.closest<HTMLElement>('[data-square]')?.dataset.square as Square | undefined
          : undefined
        const to = target ?? (event.currentTarget.dataset.square as Square | undefined)
        const movingPiece = game.get(from)
        if (to && from !== to) {
          const isPromotionChoice = movingPiece?.type === 'p' && (to.endsWith('1') || to.endsWith('8'))
          const isImmediateMove = movingPiece?.color === game.turn() && !isPromotionChoice
          if (movingPiece && isImmediateMove) setOptimisticDrop({ from, to, piece: { color: movingPiece.color, type: movingPiece.type } })
          const result = onMoveIntent?.(from, to)
          if (result && typeof result.then === 'function') {
            void Promise.resolve(result).finally(() => setOptimisticDrop(null))
          } else {
            setOptimisticDrop(null)
          }
        } else onSquareSelect?.(from)
      }
      const startAnnotationDrag = (event: MouseEvent<HTMLButtonElement>) => {
        if (event.button === 0) {
          clearTransientAnnotations()
          return
        }
        if (event.button !== 2 || !canAnnotate) return
        event.preventDefault()
        annotationDragFrom.current = square
      }
      const finishAnnotationDrag = (event: MouseEvent<HTMLButtonElement>) => {
        if (event.button !== 2 || !canAnnotate) return
        event.preventDefault()
        const from = annotationDragFrom.current
        annotationDragFrom.current = null
        if (!from) return
        const color = legacyAnnotationColor(event)
        emitAnnotation(from === square
          ? { kind: 'Square', fromSquare: square, color }
          : { kind: 'Arrow', fromSquare: from, toSquare: square, color })
      }
      const isLastMoveOrigin = lastMove?.from === square
      const isLastMoveTarget = lastMove?.to === square
      const isPremoveOrigin = premove?.from === square
      const isPremoveTarget = premove?.to === square
      // Legacy's xt-has-piece is based on the piece currently in the marked
      // square, not on ownership. This makes a queued capture target blue too.
      const isPremovePiece = (isPremoveOrigin || isPremoveTarget) && Boolean(piece)
      // Legacy evaluates xt-mine from the piece that remains in the marked
      // square. Origins are normally empty; a rival destination remains gray.
      const isOwnLastMovePiece =
        (isLastMoveOrigin || isLastMoveTarget) &&
        Boolean(piece && playerColor && piece.color === playerColor)
      const showsBlindLastMove = isBlindVariant && (isLastMoveOrigin || isLastMoveTarget)
      return <button
        key={square}
        className={`practice-square ${light ? 'light' : 'dark'}${selected === square ? ' selected' : ''}${isLegalTarget ? ` target ${actualPiece ? 'capture-target' : 'move-target'}` : ''}${isLastMoveOrigin ? ' last-move-origin' : ''}${isLastMoveTarget ? ' last-move-target' : ''}${isOwnLastMovePiece ? ' last-move-mine' : ''}${isPremoveOrigin ? ' premove-origin' : ''}${isPremoveTarget ? ' premove-target' : ''}${isPremovePiece ? ' premove-has-piece' : ''}${isCheckedKing ? ' in-check' : ''}${dragFrom === square ? ' dragging drag-origin' : ''}${dragOver === square ? ' drag-over' : ''}${optimisticDrop?.from === square ? ' optimistic-drop-origin' : ''}${optimisticDrop?.to === square ? ' optimistic-drop-target' : ''}`}
        type="button"
        role="gridcell"
        aria-label={label}
        aria-selected={selected === square}
        data-square={square}
        data-last-move={isLastMoveOrigin || isLastMoveTarget ? (isLastMoveOrigin ? 'origin' : 'target') : undefined}
        data-last-move-owned={isOwnLastMovePiece || undefined}
        data-premove={isPremoveOrigin || isPremoveTarget ? (isPremoveOrigin ? 'origin' : 'target') : undefined}
        data-premove-has-piece={isPremovePiece || undefined}
        data-player-appearance={squareUsesOpponentAppearance ? 'opponent' : 'local'}
        style={squareStyle}
        draggable={false}
        data-movable={!disabled && Boolean(piece) && Boolean(onMoveIntent) ? 'true' : undefined}
        disabled={disabled}
        onClick={() => {
          if (suppressPointerClick.current) {
            suppressPointerClick.current = false
            return
          }
          if (!disabled) onSquareSelect?.(square)
        }}
        onDoubleClick={(event) => {
          if (!piece) return
          event.preventDefault()
          event.stopPropagation()
          onSquareDoubleClick?.(square)
        }}
        onContextMenu={(event) => { if (canAnnotate) event.preventDefault() }}
        onMouseDown={startAnnotationDrag}
        onMouseUp={finishAnnotationDrag}
        onPointerDown={startPointerDrag}
        onPointerMove={updatePointerDragTarget}
        onPointerUp={finishPointerDrag}
        onPointerCancel={() => { pointerDragFrom.current = null; pointerDragStart.current = null; setDragFrom(null); setDragOver(null); setDragPointer(null) }}
      >
        {coordinateMode === 'Inner' && file === boardFiles[0] && <small className="rank-label">{rank}</small>}
        {coordinateMode === 'Inner' && rank === ranks[ranks.length - 1] && <small className="file-label">{file}</small>}
        {coordinateMode === 'Full' && <small className="full-coordinate-label">{square}</small>}
        {squareAnnotations.filter((annotation) => annotation.fromSquare === square).map((annotation) => (
          <span key={annotation.id} className={`shared-board-square-annotation shared-board-annotation-${annotationColor(annotation.color)}`} data-annotation-id={annotation.id} aria-hidden="true" />
        ))}
        {piece && <PieceRenderer color={piece.color} type={piece.type} assets={opponentAppearance && piece.color === opponentColor ? opponentAppearance.pieceAssets : appearance.pieceAssets} cssFilter={opponentAppearance && piece.color === opponentColor ? opponentAppearance.pieceVariant.cssFilter : appearance.pieceVariant.cssFilter} pieceSize={opponentAppearance && piece.color === opponentColor ? opponentPreferences?.pieceSize : preferences.pieceSize} playerAppearance={opponentAppearance && piece.color === opponentColor ? 'opponent' : 'local'} justMoved={isLastMoveTarget && optimisticDrop?.to !== square} />}
        {showsBlindLastMove && <span className={`legacy-blind-last-move${isLastMoveOrigin ? ' legacy-blind-last-move-origin' : ''}${isLastMoveTarget ? ' legacy-blind-last-move-target' : ''}${isLastMoveOrigin && isLastMoveTarget ? ' legacy-blind-last-move-overlap' : ''}`} aria-hidden="true" />}
      </button>
    }))}
      <svg className="shared-board-annotation-overlay" viewBox="0 0 8 8" preserveAspectRatio="none" aria-hidden="true">
        {arrowAnnotations.map((annotation) => {
          const arrow = normalizedArrowGeometry(annotation.fromSquare, annotation.toSquare, orientation)
          return <g key={annotation.id} className={`shared-board-annotation-arrow shared-board-annotation-${annotationColor(annotation.color)}`} data-annotation-id={annotation.id} data-from-square={annotation.fromSquare} data-to-square={annotation.toSquare} data-body-width={normalizedArrowDimensions.bodyWidth} data-head-width={normalizedArrowDimensions.headWidth} data-head-length={normalizedArrowDimensions.headLength} transform={arrow.transform}>
            <polygon points={arrow.points} />
          </g>
        })}
      </svg>
      </div>
      {coordinateMode === 'Outer' && <>
        <div className="outer-rank-labels" aria-hidden="true">{ranks.map((rank) => <small key={rank}>{rank}</small>)}</div>
        <div className="outer-file-labels" aria-hidden="true">{boardFiles.map((file) => <small key={file}>{file}</small>)}</div>
      </>}
    </div>
    {palette('b')}
  </div>
  {dragPointer && draggedPiece && typeof document !== 'undefined' && createPortal(
    <div
      className="shared-board-drag-image"
      data-testid="shared-board-drag-image"
      aria-hidden="true"
      style={{
        left: dragPointer.x,
        top: dragPointer.y,
        width: dragPointer.squareSize,
        height: dragPointer.squareSize,
      }}
    >
      <PieceRenderer
        color={draggedPiece.color}
        type={draggedPiece.type}
        assets={draggedPieceAppearance.pieceAssets}
        cssFilter={draggedPieceAppearance.pieceVariant.cssFilter}
        pieceSize={draggedPieceSize}
        playerAppearance={draggedUsesOpponentAppearance ? 'opponent' : 'local'}
        justMoved={false}
      />
    </div>,
    document.body,
  )}
  </>
}

function PieceRenderer({ color, type, assets, cssFilter, pieceSize, playerAppearance, justMoved }: { color: Color; type: PieceSymbol; assets: readonly { color: 'White' | 'Black'; piece: 'Pawn' | 'Knight' | 'Bishop' | 'Rook' | 'Queen' | 'King'; imagePath: string }[]; cssFilter?: string; pieceSize?: number; playerAppearance?: 'local' | 'opponent'; justMoved: boolean }) {
  const [failedAsset, setFailedAsset] = useState<string | null>(null)
  const names: Record<PieceSymbol, 'Pawn' | 'Knight' | 'Bishop' | 'Rook' | 'Queen' | 'King'> = { p: 'Pawn', n: 'Knight', b: 'Bishop', r: 'Rook', q: 'Queen', k: 'King' }
  const asset = assets.find((item) => item.color === (color === 'w' ? 'White' : 'Black') && item.piece === names[type])
  const src = managedBoardAssetPath(asset?.imagePath)
  const motionClass = justMoved ? ' chess-piece-just-moved' : ''
  const style = { '--piece-size': pieceSize ?? 1, filter: cssFilter || undefined } as CSSProperties
  if (!src || failedAsset === src) return <span className={`chess-piece ${color === 'w' ? 'white' : 'black'}${motionClass}`} style={style} data-player-appearance={playerAppearance} aria-hidden="true">{chessPieceGlyph[color][type]}</span>
  return <img className={`chess-piece chess-piece-image${motionClass}`} src={src} alt="" style={style} data-player-appearance={playerAppearance} aria-hidden="true" draggable={false} onError={() => setFailedAsset(src)} />
}
