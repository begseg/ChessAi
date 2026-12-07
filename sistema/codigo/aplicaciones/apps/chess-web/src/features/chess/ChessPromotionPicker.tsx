import { type Color, type PieceSymbol } from 'chess.js'
import { useEffect, useMemo, useRef } from 'react'
import { createPortal } from 'react-dom'
import { useAppSelector } from '../../app/hooks'
import { managedBoardAssetPath, resolveBoardAppearance } from './boardAppearance'
import { useBoardAppearanceCatalog } from './BoardAppearanceProvider'
import { chessPieceGlyph, chessPieceName } from './SharedChessBoard'
import { isChessBoardKeyboardEditableTarget } from './replayKeyboard'

// ChessBattle builds these four cards in this exact visual order and marks
// queen as the initial choice. Selection is immediate, so the highlight is a
// clear default rather than a separate confirmation state.
const promotionPieces = ['r', 'b', 'n', 'q'] as const satisfies readonly PieceSymbol[]
const assetPieceName: Record<(typeof promotionPieces)[number], 'Queen' | 'Rook' | 'Bishop' | 'Knight'> = {
  q: 'Queen', r: 'Rook', b: 'Bishop', n: 'Knight',
}

type Props = {
  color: Color
  disabled?: boolean
  onSelect: (piece: PieceSymbol) => void
  onCancel: () => void
}

/**
 * Shared legacy-shaped promotion chooser. It deliberately resolves images from
 * the same selected collection/variant as the board, with glyphs only as the
 * safe fallback when an administrator has not supplied an asset.
 */
export function ChessPromotionPicker({ color, disabled = false, onSelect, onCancel }: Props) {
  const preferences = useAppSelector((state) => state.auth.preferences)
  const catalog = useBoardAppearanceCatalog()
  const queenButton = useRef<HTMLButtonElement>(null)
  const selectionCommitted = useRef(false)
  const appearance = useMemo(() => resolveBoardAppearance(preferences, catalog), [catalog, preferences])

  useEffect(() => {
    const previousBodyOverflow = document.body.style.overflow
    document.body.style.overflow = 'hidden'
    queenButton.current?.focus()
    const onKeyDown = (event: KeyboardEvent) => {
      if (isChessBoardKeyboardEditableTarget(event.target)) return
      if (event.isComposing || selectionCommitted.current) return
      if (event.key === 'Escape') {
        event.preventDefault()
        onCancel()
        return
      }
      const piece = ({ q: 'q', r: 'r', b: 'b', n: 'n' } as const)[event.key.toLowerCase() as 'q' | 'r' | 'b' | 'n']
      if (!piece || disabled) return
      event.preventDefault()
      selectionCommitted.current = true
      onSelect(piece)
    }
    window.addEventListener('keydown', onKeyDown)
    return () => {
      window.removeEventListener('keydown', onKeyDown)
      document.body.style.overflow = previousBodyOverflow
    }
  }, [disabled, onCancel, onSelect])

  return createPortal(
    <div className="chess-promotion-backdrop" data-testid="chess-promotion-backdrop">
      <div className="chess-promotion-picker" role="dialog" aria-modal="true" aria-label="Seleccionar pieza" aria-describedby="chess-promotion-help">
        <strong>Seleccionar pieza</strong>
        <p id="chess-promotion-help" className="sr-only">Elige dama, torre, alfil o caballo. Usa Q, R, B, N o Escape para cancelar.</p>
        <div className="chess-promotion-options">{promotionPieces.map((piece) => {
          const imagePath = managedBoardAssetPath(appearance.pieceAssets.find((asset) => asset.color === (color === 'w' ? 'White' : 'Black') && asset.piece === assetPieceName[piece])?.imagePath)
          return <button ref={piece === 'q' ? queenButton : undefined} className={`chess-promotion-choice${piece === 'q' ? ' is-default' : ''}`} key={piece} type="button" disabled={disabled} aria-label={`Promocionar a ${chessPieceName[piece]}`} title={chessPieceName[piece]} onClick={() => onSelect(piece)}>
            {imagePath ? <img className="chess-promotion-piece-image" src={imagePath} alt="" style={{ filter: appearance.pieceVariant.cssFilter || undefined }} /> : <span className={`chess-piece ${color === 'w' ? 'white' : 'black'}`} aria-hidden="true">{chessPieceGlyph[color][piece]}</span>}
          </button>
        })}</div>
        <button className="button button-ghost button-small chess-promotion-cancel" type="button" disabled={disabled} onClick={onCancel}>Cancelar</button>
      </div>
    </div>,
    document.body,
  )
}
