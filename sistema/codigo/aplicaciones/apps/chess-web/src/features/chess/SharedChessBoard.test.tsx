import { act, fireEvent, render, screen } from '@testing-library/react'
import { Chess } from 'chess.js'
import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import { Provider } from 'react-redux'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { store } from '../../app/store'
import { sessionPreferencesUpdated } from '../auth/authSlice'
import { defaultUserPreferences } from '../auth/preferences'
import { expectCssFragment } from '../../test/cssContract'
import { SharedChessBoard } from './SharedChessBoard'

const renderBoard = (board: React.ReactNode) => render(<Provider store={store}>{board}</Provider>)
const boardStyles = readFileSync(resolve(process.cwd(), 'src/index.css'), 'utf8')
const candidateMarker = readFileSync(resolve(process.cwd(), 'public/assets/chess/markers/candidate.svg'), 'utf8')
const captureMarker = readFileSync(resolve(process.cwd(), 'public/assets/chess/markers/capture-candidate.svg'), 'utf8')

describe('SharedChessBoard', () => {
  afterEach(() => store.dispatch(sessionPreferencesUpdated(defaultUserPreferences())))
  it('preserves accessible coordinates and exposes the declared consumer mode', () => {
    const select = vi.fn()
    renderBoard(<SharedChessBoard mode="analysis" game={new Chess()} orientation="b" title="Análisis" onSquareSelect={select} />)

    const square = screen.getByRole('gridcell', { name: 'Torre blanco en h1' })
    expect(screen.getByRole('grid')).toHaveAttribute('data-chess-board-mode', 'analysis')
    square.click()
    expect(select).toHaveBeenCalledWith('h1')
  })

  it('makes all squares inert when the consumer marks the board disabled', () => {
    renderBoard(<SharedChessBoard mode="read" game={new Chess()} orientation="w" title="Lectura" disabled />)

    expect(screen.getByRole('gridcell', { name: 'Peón blanco en e2' })).toBeDisabled()
  })

  it('keeps the legacy selection marker above the last-move marker', () => {
    renderBoard(
      <SharedChessBoard
        mode="game"
        game={new Chess()}
        orientation="w"
        title="Partida"
        selected="e2"
        lastMove={{ from: 'e2', to: 'e4' }}
      />,
    )

    const selectedOrigin = screen.getByRole('gridcell', { name: 'Peón blanco en e2' })
    expect(selectedOrigin).toHaveClass('selected', 'last-move-origin')
    expect(selectedOrigin).toHaveAttribute('aria-selected', 'true')
  })

  it('renders the legacy premove endpoints with piece-sensitive identities', () => {
    renderBoard(<SharedChessBoard mode="game" game={new Chess()} orientation="w" title="Partida" premove={{ from: 'e7', to: 'e5' }} />)

    const origin = screen.getByRole('gridcell', { name: 'Peón negro en e7' })
    const target = screen.getByRole('gridcell', { name: 'Casilla e5' })
    expect(origin).toHaveClass('premove-origin', 'premove-has-piece')
    expect(origin).toHaveAttribute('data-premove', 'origin')
    expect(origin).toHaveAttribute('data-premove-has-piece', 'true')
    expect(target).toHaveClass('premove-target')
    expect(target).not.toHaveClass('premove-has-piece')
    expect(target).toHaveAttribute('data-premove', 'target')
  })

  it('keeps the occupied premove destination blue and distinct from selection/last move', () => {
    const game = new Chess('4k3/8/8/3p4/4P3/8/8/4K3 w - - 0 1')
    renderBoard(<SharedChessBoard mode="game" game={game} orientation="w" title="Partida" selected="e4" lastMove={{ from: 'e4', to: 'd5' }} premove={{ from: 'e4', to: 'd5' }} />)

    const origin = screen.getByRole('gridcell', { name: 'Peón blanco en e4' })
    const target = screen.getByRole('gridcell', { name: 'Peón negro en d5' })
    expect(origin).toHaveClass('selected', 'last-move-origin', 'premove-origin', 'premove-has-piece')
    expect(target).toHaveClass('last-move-target', 'premove-target', 'premove-has-piece')
  })

  it('pins the legacy premove colors, opacity and dark outline style contract', () => {
    expectCssFragment(boardStyles, '.practice-square.premove-origin::after, .practice-square.premove-target::after { position: absolute; z-index: 2; inset: 0; width: 100%; height: 100%; background: none; background-color: #92908f; content: \'\'; opacity: .7; pointer-events: none; }')
    expectCssFragment(boardStyles, '.practice-square.premove-origin::before, .practice-square.premove-target::before { position: absolute; z-index: 3; inset: 0; box-sizing: border-box; border: var(--b-size, 5px) solid #21345f; content: \'\'; pointer-events: none; }')
    expectCssFragment(boardStyles, '.practice-square.premove-origin.premove-has-piece::after, .practice-square.premove-target.premove-has-piece::after { background-color: #305494; }')
  })

  it('marks an empty legal destination with the dedicated legacy candidate state', () => {
    renderBoard(
      <SharedChessBoard
        mode="practice"
        game={new Chess()}
        orientation="w"
        title="Práctica"
        selected="e2"
        legalTargets={new Set(['e3', 'e4'])}
      />,
    )

    const e3 = screen.getByRole('gridcell', { name: 'Casilla e3' })
    expect(e3).toHaveClass('target', 'move-target')
    expect(e3).not.toHaveClass('capture-target')
  })

  it('pins the legacy candidate asset contract: 80% centered SVG marker on an empty target', () => {
    expect(candidateMarker).toContain('<svg')
    expect(candidateMarker).toMatch(/<circle|<path/)
    expectCssFragment(boardStyles, "background-image: url('/assets/chess/markers/candidate.svg')")
    expect(boardStyles).toContain('background-position: center')
    expect(boardStyles).toContain('background-size: 80%')
  })

  it('marks a legal occupied destination as a separate capture candidate', () => {
    const game = new Chess('8/8/8/3p4/4P3/8/8/4K2k w - - 0 1')
    renderBoard(
      <SharedChessBoard
        mode="practice"
        game={game}
        orientation="w"
        title="Captura"
        selected="e4"
        legalTargets={new Set(['d5'])}
      />,
    )

    const d5 = screen.getByRole('gridcell', { name: 'Peón negro en d5' })
    expect(d5).toHaveClass('target', 'capture-target')
    expect(d5).not.toHaveClass('move-target')
  })

  it('pins the legacy capture asset and its three-second spin/pulse contract', () => {
    expect(captureMarker).toContain('<svg')
    expect(captureMarker).toMatch(/#(?:d|e|f)[0-9a-f]{2}/i)
    expectCssFragment(boardStyles, "background-image: url('/assets/chess/markers/capture-candidate.svg')")
    expect(boardStyles).toContain('animation: chess-capture-candidate 3s linear infinite')
    expectCssFragment(boardStyles, '@keyframes chess-capture-candidate { 0% { transform: rotate(0deg) scale(1); } 50% { transform: rotate(180deg) scale(1.4); } 100% { transform: rotate(360deg) scale(1); } }')
  })

  it('moves with mouse pointer drag and highlights the last move without native image dragging', () => {
    const onMoveIntent = vi.fn()
    renderBoard(<SharedChessBoard mode="practice" game={new Chess()} orientation="w" title="Práctica" lastMove={{ from: 'e2', to: 'e4' }} onMoveIntent={onMoveIntent} />)

    const source = screen.getByRole('gridcell', { name: 'Peón blanco en e2' })
    const target = screen.getByRole('gridcell', { name: 'Casilla e4' })
    const original = document.elementFromPoint
    Object.defineProperty(document, 'elementFromPoint', { configurable: true, value: () => target })
    fireEvent.pointerDown(source, { pointerType: 'mouse', pointerId: 2, button: 0, clientX: 20, clientY: 20 })
    expect(screen.queryByTestId('shared-board-drag-image')).toBeNull()
    fireEvent.pointerMove(source, { pointerType: 'mouse', pointerId: 2, buttons: 1, clientX: 40, clientY: 40 })

    expect(source).toHaveClass('drag-origin')
    expect(target).toHaveClass('drag-over')
    const dragImage = screen.getByTestId('shared-board-drag-image')
    expect(dragImage).toHaveStyle({ left: '40px', top: '40px' })
    expect(dragImage.querySelector('.chess-piece')).not.toBeNull()
    expect(dragImage.parentElement).toBe(document.body)

    fireEvent.pointerUp(source, { pointerType: 'mouse', pointerId: 2, button: 0, clientX: 40, clientY: 40 })
    fireEvent.click(source)
    Object.defineProperty(document, 'elementFromPoint', { configurable: true, value: original })

    expect(onMoveIntent).toHaveBeenCalledWith('e2', 'e4')
    expect(source).not.toHaveClass('drag-origin')
    expect(target).not.toHaveClass('drag-over')
    expect(screen.queryByTestId('shared-board-drag-image')).toBeNull()
    expect(source).toHaveClass('last-move-origin')
    expect(target).toHaveClass('last-move-target')
    expect(source).toHaveAttribute('data-last-move', 'origin')
    expect(target).toHaveAttribute('data-last-move', 'target')
    expect(target.querySelector('.chess-piece-just-moved')).toBeNull()
    expect(source).toHaveAttribute('draggable', 'false')
    expect(source.querySelector('img')).toHaveAttribute('draggable', 'false')
  })

  it('keeps the dropped piece on its destination while authoritative validation is pending', async () => {
    let finishValidation: (() => void) | undefined
    const onMoveIntent = vi.fn(() => new Promise<void>((resolve) => { finishValidation = resolve }))
    renderBoard(<SharedChessBoard mode="game" game={new Chess()} orientation="w" title="Partida pendiente" onMoveIntent={onMoveIntent} />)

    const source = screen.getByRole('gridcell', { name: 'Peón blanco en e2' })
    const target = screen.getByRole('gridcell', { name: 'Casilla e4' })
    const original = document.elementFromPoint
    Object.defineProperty(document, 'elementFromPoint', { configurable: true, value: () => target })
    fireEvent.pointerDown(source, { pointerType: 'mouse', pointerId: 8, button: 0, clientX: 20, clientY: 20 })
    fireEvent.pointerMove(source, { pointerType: 'mouse', pointerId: 8, buttons: 1, clientX: 40, clientY: 40 })
    fireEvent.pointerUp(source, { pointerType: 'mouse', pointerId: 8, button: 0, clientX: 40, clientY: 40 })
    Object.defineProperty(document, 'elementFromPoint', { configurable: true, value: original })

    expect(onMoveIntent).toHaveBeenCalledWith('e2', 'e4')
    expect(screen.getByRole('gridcell', { name: 'Casilla e2' })).toHaveClass('optimistic-drop-origin')
    expect(screen.getByRole('gridcell', { name: 'Peón blanco en e4' })).toHaveClass('optimistic-drop-target')
    expect(screen.queryByTestId('shared-board-drag-image')).toBeNull()

    await act(async () => { finishValidation?.() })
    expect(screen.getByRole('gridcell', { name: 'Peón blanco en e2' })).not.toHaveClass('optimistic-drop-origin')
    expect(screen.getByRole('gridcell', { name: 'Casilla e4' })).not.toHaveClass('optimistic-drop-target')
  })

  it('uses legacy blue only where the last move still contains the viewer piece', () => {
    const game = new Chess()
    game.move({ from: 'e2', to: 'e4' })
    renderBoard(<SharedChessBoard mode="game" game={game} orientation="w" title="Partida" lastMove={{ from: 'e2', to: 'e4' }} playerColor="w" />)

    const origin = screen.getByRole('gridcell', { name: 'Casilla e2' })
    const target = screen.getByRole('gridcell', { name: 'Peón blanco en e4' })
    expect(origin).toHaveClass('last-move-origin')
    expect(origin).not.toHaveClass('last-move-mine')
    expect(target).toHaveClass('last-move-target', 'last-move-mine')
    expect(target).toHaveAttribute('data-last-move-owned', 'true')
  })

  it('pins the legacy selection and last-move color precedence in the style contract', () => {
    expectCssFragment(boardStyles, '.practice-square.selected { box-shadow: inset 0 0 0 5px #21345f, inset 0 0 0 999px rgba(10,65,216,.5); }')
    expectCssFragment(boardStyles, '.practice-square.last-move-origin, .practice-square.last-move-target { box-shadow: inset 0 0 0 999px rgba(146,144,143,.7); }')
    expectCssFragment(boardStyles, '.practice-square.last-move-mine { box-shadow: inset 0 0 0 999px #305494; }')
    expectCssFragment(boardStyles, '.practice-square.selected.last-move-origin, .practice-square.selected.last-move-target')
  })

  it('pins the legacy floating drag-piece effect and hidden origin contract', () => {
    expectCssFragment(boardStyles, '.practice-square.drag-origin .chess-piece { visibility: hidden; }')
    expectCssFragment(boardStyles, '.shared-board-drag-image { position: fixed; z-index: 100000;')
    expect(boardStyles).toContain('transform: translate(-50%, -58%) scale(1.35)')
    expect(boardStyles).toContain('animation: shared-board-drag-pulse 1s ease-in-out infinite')
    expectCssFragment(boardStyles, '@keyframes shared-board-drag-pulse { 0%, 100% { transform: translate(-50%, -58%) scale(1.35); } 50% { transform: translate(-50%, -58%) scale(1.5); } }')
  })

  it('contains non-square catalogue artwork without distorting or overflowing at normal size', () => {
    expectCssFragment(boardStyles, '.chess-piece { position: relative; z-index: 1; font-family: Georgia,serif; font-size: clamp(1.9rem,5vw,4.2rem); line-height: 1;')
    expectCssFragment(boardStyles, 'scale: var(--piece-size,1); translate: 0 -1%;')
    expectCssFragment(boardStyles, '.chess-piece-image { display: block; width: 82%; height: 82%; max-width: none; max-height: none; object-fit: contain; object-position: center;')
    expectCssFragment(boardStyles, '.practice-square > .chess-piece-image { position: absolute; inset: 9%; width: 82%; height: 82%; }')
    expectCssFragment(boardStyles, '.practice-square { position: relative; min-width: 0; padding: 0; display: grid; place-items: center; overflow: clip;')
    expect(boardStyles).not.toContain('calc(82% * var(--piece-size, 1))')
    expect(boardStyles).not.toContain('calc(88% * var(--piece-size, 1))')
  })

  it('keeps an opponent last-move target in legacy gray for the viewer', () => {
    const game = new Chess()
    game.move({ from: 'e2', to: 'e4' })
    game.move({ from: 'e7', to: 'e5' })
    renderBoard(<SharedChessBoard mode="game" game={game} orientation="w" title="Partida" lastMove={{ from: 'e7', to: 'e5' }} playerColor="w" />)

    expect(screen.getByRole('gridcell', { name: 'Peón negro en e5' })).toHaveClass('last-move-target')
    expect(screen.getByRole('gridcell', { name: 'Peón negro en e5' })).not.toHaveClass('last-move-mine')
  })

  it('marks the moved destination piece for the reusable legacy arrival animation', () => {
    const moved = new Chess()
    moved.move({ from: 'e2', to: 'e4' })
    renderBoard(<SharedChessBoard mode="practice" game={moved} orientation="w" title="Práctica" lastMove={{ from: 'e2', to: 'e4' }} />)

    expect(screen.getByRole('gridcell', { name: 'Peón blanco en e4' }).querySelector('.chess-piece-just-moved')).not.toBeNull()
  })

  it('moves a piece through touch/pointer drag without relying on desktop HTML drag events', () => {
    const onMoveIntent = vi.fn()
    renderBoard(<SharedChessBoard mode="practice" game={new Chess()} orientation="w" title="Práctica táctil" onMoveIntent={onMoveIntent} />)

    const source = screen.getByRole('gridcell', { name: 'Peón blanco en e2' })
    const target = screen.getByRole('gridcell', { name: 'Casilla e4' })
    const original = document.elementFromPoint
    Object.defineProperty(document, 'elementFromPoint', { configurable: true, value: () => target })
    fireEvent.pointerDown(source, { pointerType: 'touch', pointerId: 4, clientX: 20, clientY: 20 })
    fireEvent.pointerMove(source, { pointerType: 'touch', pointerId: 4, clientX: 40, clientY: 40 })
    expect(source).toHaveClass('drag-origin')
    expect(target).toHaveClass('drag-over')
    fireEvent.pointerUp(source, { pointerType: 'touch', pointerId: 4, clientX: 40, clientY: 40 })
    fireEvent.click(target)
    Object.defineProperty(document, 'elementFromPoint', { configurable: true, value: original })

    expect(onMoveIntent).toHaveBeenCalledTimes(1)
    expect(onMoveIntent).toHaveBeenCalledWith('e2', 'e4')
    expect(source).not.toHaveClass('drag-origin')
    expect(target).not.toHaveClass('drag-over')
  })

  it('keeps a normal mouse click as one selection instead of treating it as a move', () => {
    const onSquareSelect = vi.fn()
    const onMoveIntent = vi.fn()
    renderBoard(<SharedChessBoard mode="game" game={new Chess()} orientation="w" title="Partida" onSquareSelect={onSquareSelect} onMoveIntent={onMoveIntent} />)

    const source = screen.getByRole('gridcell', { name: 'Peón blanco en e2' })
    const original = document.elementFromPoint
    Object.defineProperty(document, 'elementFromPoint', { configurable: true, value: () => source })
    fireEvent.pointerDown(source, { pointerType: 'mouse', pointerId: 5, button: 0, clientX: 20, clientY: 20 })
    fireEvent.pointerUp(source, { pointerType: 'mouse', pointerId: 5, button: 0, clientX: 20, clientY: 20 })
    fireEvent.click(source)
    Object.defineProperty(document, 'elementFromPoint', { configurable: true, value: original })

    expect(onSquareSelect).toHaveBeenCalledTimes(1)
    expect(onSquareSelect).toHaveBeenCalledWith('e2')
    expect(onMoveIntent).not.toHaveBeenCalled()
  })

  it('pins legacy drag origin and hover colors independently from the move state', () => {
    expectCssFragment(boardStyles, '.practice-square.drag-origin { box-shadow: inset 0 0 0 5px #21345f, inset 0 0 0 999px #305494; }')
    expectCssFragment(boardStyles, '.practice-square.drag-over { box-shadow: inset 0 0 0 999px #e4d4d5; }')
    expectCssFragment(boardStyles, '.practice-square[data-movable="true"] { cursor: grab; touch-action: none; }')
  })

  it('marks the king in check with the legacy-style visual state', () => {
    const game = new Chess('4k3/4R3/8/8/8/8/8/4K3 b - - 0 1')
    renderBoard(<SharedChessBoard mode="game" game={game} orientation="w" title="Partida" />)

    const checkedKing = screen.getByRole('gridcell', { name: 'Rey negro en e8 — en jaque' })
    expect(checkedKing).toHaveClass('in-check')
    expect(checkedKing).toHaveAttribute('aria-selected', 'false')
  })

  it('keeps selection above the check marker, as legacy does', () => {
    const game = new Chess('4k3/4R3/8/8/8/8/8/4K3 b - - 0 1')
    renderBoard(<SharedChessBoard mode="game" game={game} orientation="w" title="Partida" selected="e8" />)

    expect(screen.getByRole('gridcell', { name: 'Rey negro en e8 — en jaque' })).toHaveClass('in-check', 'selected')
  })

  it('pins the legacy check radial and one-second pulse style contract', () => {
    expectCssFragment(boardStyles, '.practice-square.in-check:not(.selected)::before { position: absolute; z-index: 1; inset: 0; pointer-events: none; background: radial-gradient(ellipse at center, red 30%, transparent 70%); content: \'\'; animation: chess-check-pulse 1s ease-in-out infinite; }')
    expectCssFragment(boardStyles, '@keyframes chess-check-pulse { 0%,100% { transform: scale(1); } 50% { transform: scale(1.3); } }')
  })

  it('renders Ciego last-move markers with distinct origin and destination identities', () => {
    const game = new Chess()
    game.move({ from: 'e2', to: 'e4' })
    renderBoard(<SharedChessBoard mode="practice" variant="ciego" game={game} orientation="w" title="Ciego" lastMove={{ from: 'e2', to: 'e4' }} />)

    expect(screen.getByRole('gridcell', { name: 'Casilla e2' }).querySelector('.legacy-blind-last-move-origin')).not.toBeNull()
    expect(screen.getByRole('gridcell', { name: 'Peón blanco en e4' }).querySelector('.legacy-blind-last-move-target')).not.toBeNull()
    expect(screen.getByRole('grid', { name: 'Ciego' })).toHaveClass('chess-variant-blind')
    expect(screen.getByRole('grid', { name: 'Ciego' })).toHaveAttribute('data-chess-variant', 'ciego')
  })

  it('applies Fantasma to the shared PvP board instead of limiting it to practice wrappers', () => {
    renderBoard(<SharedChessBoard mode="game" variant="ghost" game={new Chess()} orientation="w" title="Fantasma PvP" />)

    const board = screen.getByRole('grid', { name: 'Fantasma PvP' })
    expect(board).toHaveClass('chess-variant-ghost', 'practice-variant-ghost')
    expect(board).toHaveAttribute('data-chess-variant', 'ghost')
    expectCssFragment(boardStyles, '.chess-variant-ghost .chess-piece')
  })

  it('uses the split legacy marker when Ciego origin and destination overlap', () => {
    renderBoard(<SharedChessBoard mode="practice" variant="blind" game={new Chess()} orientation="w" title="Ciego" lastMove={{ from: 'e2', to: 'e2' }} />)

    expect(screen.getByRole('gridcell', { name: 'Peón blanco en e2' }).querySelector('.legacy-blind-last-move-overlap')).not.toBeNull()
  })

  it('pins the distinct Ciego origin, target and diagonal-overlap colors', () => {
    expectCssFragment(boardStyles, '.legacy-blind-last-move-origin { background-color: #ffc107; box-shadow: inset 0 0 0 4px #fff3b0; }')
    expectCssFragment(boardStyles, '.legacy-blind-last-move-target { background-color: #00b8d4; box-shadow: inset 0 0 0 4px #b2f5ff; }')
    expectCssFragment(boardStyles, '.legacy-blind-last-move-overlap { background: linear-gradient(135deg, #ffc107 0 50%, #00b8d4 50% 100%)')
  })

  it('renders legacy square annotations as translucent color layers instead of text markers', () => {
    renderBoard(<SharedChessBoard mode="classroom" game={new Chess()} orientation="w" title="Aula" annotations={[{ id: 'square-gold', kind: 'Square', fromSquare: 'd4', color: 'gold' }]} />)

    const d4 = screen.getByRole('gridcell', { name: 'Casilla d4' })
    expect(d4.querySelector('[data-annotation-id="square-gold"]')).toHaveClass('shared-board-square-annotation', 'shared-board-annotation-gold')
    expect(d4).not.toHaveTextContent('●')
  })

  it('keeps the legacy selection and check priority above a square annotation', () => {
    const game = new Chess('4k3/4R3/8/8/8/8/8/4K3 b - - 0 1')
    renderBoard(<SharedChessBoard mode="classroom" game={game} orientation="w" title="Aula" selected="e8" annotations={[{ id: 'checked', kind: 'Square', fromSquare: 'e8', color: 'red' }]} />)

    const annotation = screen.getByRole('gridcell', { name: 'Rey negro en e8 — en jaque' }).querySelector('[data-annotation-id="checked"]')
    expect(annotation).not.toBeNull()
    expect(screen.getByRole('gridcell', { name: 'Rey negro en e8 — en jaque' })).toHaveClass('selected', 'in-check')
  })

  it('renders legacy SVG arrows above the board and reverses their geometry when flipped', () => {
    const annotations = [{ id: 'arrow-green', kind: 'Arrow' as const, fromSquare: 'e2', toSquare: 'e4', color: 'green' }]
    const { rerender } = renderBoard(<SharedChessBoard mode="classroom" game={new Chess()} orientation="w" title="Aula" annotations={annotations} />)

    const forward = document.querySelector('[data-annotation-id="arrow-green"]')
    expect(document.querySelector('.shared-board-annotation-overlay polygon')).not.toBeNull()
    expect(forward).toHaveClass('shared-board-annotation-arrow', 'shared-board-annotation-green')
    expect(forward).toHaveAttribute('data-from-square', 'e2')
    const whiteTransform = forward?.getAttribute('transform')

    rerender(<Provider store={store}><SharedChessBoard mode="classroom" game={new Chess()} orientation="b" title="Aula" annotations={annotations} /></Provider>)
    expect(document.querySelector('[data-annotation-id="arrow-green"]')?.getAttribute('transform')).not.toBe(whiteTransform)
  })

  it('keeps one normalized shaft and arrowhead size in every direction and distance', () => {
    const annotations = [
      { id: 'horizontal', kind: 'Arrow' as const, fromSquare: 'b4', toSquare: 'd4', color: 'blue' },
      { id: 'vertical', kind: 'Arrow' as const, fromSquare: 'd2', toSquare: 'd4', color: 'yellow' },
      { id: 'long', kind: 'Arrow' as const, fromSquare: 'f2', toSquare: 'f5', color: 'green' },
    ]
    renderBoard(<SharedChessBoard mode="game" game={new Chess()} orientation="w" title="Partida" annotations={annotations} />)

    for (const id of ['horizontal', 'vertical', 'long']) {
      const arrow = document.querySelector(`[data-annotation-id="${id}"]`)
      expect(arrow).toHaveAttribute('data-body-width', '0.18')
      expect(arrow).toHaveAttribute('data-head-width', '0.48')
      expect(arrow).toHaveAttribute('data-head-length', '0.34')
    }
  })

  it('pins the five-color translucent annotation and SVG overlay contract from legacy', () => {
    expectCssFragment(boardStyles, 'background-color: color-mix(in hsl, var(--board-annotation-color), transparent 45%)')
    expectCssFragment(boardStyles, '.shared-board-annotation-red { --board-annotation-color: red; }.shared-board-annotation-green { --board-annotation-color: #36c56b; }.shared-board-annotation-blue { --board-annotation-color: blue; }.shared-board-annotation-yellow { --board-annotation-color: yellow; }.shared-board-annotation-gold { --board-annotation-color: #d8a63b; }')
    expectCssFragment(boardStyles, '.shared-board-annotation-overlay { position: absolute; z-index: 1000;')
    expectCssFragment(boardStyles, 'fill: color-mix(in hsl, var(--board-annotation-color), transparent 50%); stroke: color-mix(in hsl, var(--board-annotation-color), transparent 40%);')
    expectCssFragment(boardStyles, 'stroke-width: .05;')
    expect(boardStyles).not.toContain('stroke-width: .05px; vector-effect: non-scaling-stroke;')
  })

  it('copies the legacy right-click square and right-drag arrow gestures with modifier colors', () => {
    const onAnnotationIntent = vi.fn()
    renderBoard(<SharedChessBoard mode="classroom" game={new Chess()} orientation="w" title="Aula" onAnnotationIntent={onAnnotationIntent} />)
    const d4 = screen.getByRole('gridcell', { name: 'Casilla d4' })
    const e5 = screen.getByRole('gridcell', { name: 'Casilla e5' })

    fireEvent.mouseDown(d4, { button: 2 })
    fireEvent.mouseUp(d4, { button: 2 })
    expect(onAnnotationIntent).toHaveBeenLastCalledWith({ kind: 'Square', fromSquare: 'd4', color: 'red' })

    fireEvent.mouseDown(d4, { button: 2 })
    fireEvent.mouseUp(e5, { button: 2, shiftKey: true })
    expect(onAnnotationIntent).toHaveBeenLastCalledWith({ kind: 'Arrow', fromSquare: 'd4', toSquare: 'e5', color: 'green' })

    fireEvent.mouseDown(d4, { button: 2 })
    fireEvent.mouseUp(e5, { button: 2, ctrlKey: true })
    expect(onAnnotationIntent).toHaveBeenLastCalledWith({ kind: 'Arrow', fromSquare: 'd4', toSquare: 'e5', color: 'blue' })

    fireEvent.mouseDown(d4, { button: 2 })
    fireEvent.mouseUp(e5, { button: 2, altKey: true })
    expect(onAnnotationIntent).toHaveBeenLastCalledWith({ kind: 'Arrow', fromSquare: 'd4', toSquare: 'e5', color: 'yellow' })

    fireEvent.mouseDown(d4, { button: 2 })
    fireEvent.mouseUp(e5, { button: 2, shiftKey: true, ctrlKey: true })
    expect(onAnnotationIntent).toHaveBeenLastCalledWith({ kind: 'Arrow', fromSquare: 'd4', toSquare: 'e5', color: 'gold' })
  })

  it('provides local legacy annotations in every game board and preserves gold on a normal click', () => {
    renderBoard(<SharedChessBoard mode="game" game={new Chess()} orientation="w" title="Partida" />)
    const d4 = screen.getByRole('gridcell', { name: 'Casilla d4' })
    const e5 = screen.getByRole('gridcell', { name: 'Casilla e5' })

    fireEvent.mouseDown(d4, { button: 2 })
    fireEvent.mouseUp(e5, { button: 2, shiftKey: true })
    expect(document.querySelector('.shared-board-annotation-green')).not.toBeNull()

    fireEvent.mouseDown(d4, { button: 2 })
    fireEvent.mouseUp(d4, { button: 2, shiftKey: true, ctrlKey: true })
    expect(d4.querySelector('.shared-board-annotation-gold')).not.toBeNull()

    fireEvent.mouseDown(e5, { button: 0 })
    expect(document.querySelector('.shared-board-annotation-green')).toBeNull()
    expect(d4.querySelector('.shared-board-annotation-gold')).not.toBeNull()

    fireEvent.mouseDown(d4, { button: 2 })
    fireEvent.mouseUp(d4, { button: 2, shiftKey: true, ctrlKey: true })
    expect(d4.querySelector('.shared-board-annotation-gold')).toBeNull()
  })

  it('applies saved board coordinates and piece size to every shared board consumer', () => {
    store.dispatch(sessionPreferencesUpdated({ ...defaultUserPreferences(), boardCoordinates: 'None', pieceSize: 1.25 }))
    renderBoard(<SharedChessBoard mode="game" game={new Chess()} orientation="w" title="Partida" />)

    const board = screen.getByRole('grid', { name: 'Partida' })
    expect(board.querySelectorAll('.rank-label, .file-label')).toHaveLength(0)
    expect(board).toHaveStyle({ '--piece-size': '1.25' })
  })

  it('keeps the 8 by 8 board intact while rendering outer and inner coordinates distinctly', () => {
    store.dispatch(sessionPreferencesUpdated({ ...defaultUserPreferences(), boardCoordinates: 'Outer' }))
    const { rerender } = renderBoard(<SharedChessBoard mode="game" game={new Chess()} orientation="w" title="Partida" />)

    const board = screen.getByRole('grid', { name: 'Partida' })
    expect(board).toHaveAttribute('data-board-coordinates', 'Outer')
    expect(board.querySelectorAll('[role="gridcell"]')).toHaveLength(64)
    expect(document.querySelectorAll('.outer-rank-labels small, .outer-file-labels small')).toHaveLength(16)
    expect(board.querySelectorAll('.rank-label, .file-label')).toHaveLength(0)

    store.dispatch(sessionPreferencesUpdated({ ...defaultUserPreferences(), boardCoordinates: 'Inner' }))
    rerender(<Provider store={store}><SharedChessBoard mode="game" game={new Chess()} orientation="w" title="Partida" /></Provider>)
    expect(screen.getByRole('grid', { name: 'Partida' })).toHaveAttribute('data-board-coordinates', 'Inner')
    expect(document.querySelectorAll('.outer-rank-labels, .outer-file-labels')).toHaveLength(0)
    expect(screen.getByRole('grid', { name: 'Partida' }).querySelectorAll('.rank-label, .file-label')).toHaveLength(16)
  })

  it('automatically contrasts external coordinates over an illustrated board border', () => {
    expectCssFragment(boardStyles, '.shared-chess-board-frame.has-board-border-image.has-outer-coordinates .outer-rank-labels,')
    expectCssFragment(boardStyles, '.shared-chess-board-frame.has-board-border-image.has-outer-coordinates .outer-file-labels {')
    expect(boardStyles).toContain('mix-blend-mode: difference;')
    expectCssFragment(boardStyles, 'drop-shadow(0 0 1px rgba(0,0,0,.95)) drop-shadow(0 0 1px rgba(255,255,255,.72))')
  })

  it('composes the opponent visual configuration into their board half like legacy', () => {
    const opponentPreferences = { ...defaultUserPreferences(), pieceSize: 1.25 }
    renderBoard(<SharedChessBoard mode="game" game={new Chess()} orientation="w" title="Partida con apariencia rival" opponentPreferences={opponentPreferences} opponentColor="b" />)

    const board = screen.getByRole('grid', { name: 'Partida con apariencia rival' })
    expect(board.closest('.shared-chess-board-frame')).toHaveAttribute('data-opponent-appearance', 'true')
    expect(screen.getByRole('gridcell', { name: 'Torre negro en a8' })).toHaveAttribute('data-player-appearance', 'opponent')
    expect(screen.getByRole('gridcell', { name: 'Torre blanco en a1' })).toHaveAttribute('data-player-appearance', 'local')
    expect(screen.getByRole('gridcell', { name: 'Torre negro en a8' }).querySelector('.chess-piece')).toHaveAttribute('data-player-appearance', 'opponent')
    expect(screen.getByRole('gridcell', { name: 'Torre negro en a8' }).querySelector('.chess-piece')).toHaveStyle({ '--piece-size': '1.25' })
    expectCssFragment(boardStyles, 'background-image: var(--board-border-image-top,none);')
    expectCssFragment(boardStyles, 'background-image: var(--board-border-image-bottom,none);')
  })

  it('renders the legacy complete coordinate mode on every square without changing the grid', () => {
    store.dispatch(sessionPreferencesUpdated({ ...defaultUserPreferences(), boardCoordinates: 'Full', pieceSize: 1.5 }))
    renderBoard(<SharedChessBoard mode="analysis" game={new Chess()} orientation="w" title="Coordenadas completas" />)

    const board = screen.getByRole('grid', { name: 'Coordenadas completas' })
    expect(board).toHaveAttribute('data-board-coordinates', 'Full')
    expect(board.querySelectorAll('[role="gridcell"]')).toHaveLength(64)
    expect(board.querySelectorAll('.full-coordinate-label')).toHaveLength(64)
    expect(board.querySelector('[data-square="a8"] .full-coordinate-label')).toHaveTextContent('a8')
    expect(board).toHaveStyle({ '--piece-size': '1.5' })
  })

  it('reverses files and ranks together when the board is oriented for black', () => {
    store.dispatch(sessionPreferencesUpdated({ ...defaultUserPreferences(), boardCoordinates: 'Outer' }))
    renderBoard(<SharedChessBoard mode="game" game={new Chess()} orientation="b" title="Negras abajo" />)

    const board = screen.getByRole('grid', { name: 'Negras abajo' })
    expect(board.querySelector('[data-square="h1"]')).not.toBeNull()
    expect(document.querySelector('.outer-rank-labels small')?.textContent).toBe('1')
    expect(document.querySelector('.outer-file-labels small')?.textContent).toBe('h')
  })

  it('falls back to the built-in piece glyph when a managed piece asset cannot load', () => {
    renderBoard(<SharedChessBoard mode="game" game={new Chess()} orientation="w" title="Partida" />)

    const rookSquare = screen.getByRole('gridcell', { name: 'Torre blanco en a1' })
    const image = rookSquare.querySelector('img')
    expect(image).not.toBeNull()
    fireEvent.error(image!)
    expect(rookSquare.querySelector('img')).toBeNull()
    expect(rookSquare).toHaveTextContent('♖')
  })
})
