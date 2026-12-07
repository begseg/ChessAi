import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { Chess } from 'chess.js'
import { describe, expect, it, vi } from 'vitest'
import { Provider } from 'react-redux'
import { configureStore } from '@reduxjs/toolkit'
import { authReducer } from '../auth/authSlice'
import { ClassroomChessBoard } from './ClassroomChessBoard'
import { findClassroomPgnNode, parseClassroomPgn } from './classroomPgn'
import { FeedbackProvider } from '../../components/FeedbackDialog'

const { playChessBoardSound, prepareChessBoardSound } = vi.hoisted(() => ({ playChessBoardSound: vi.fn(), prepareChessBoardSound: vi.fn() }))
vi.mock('./chessBoardSound', () => ({ playChessBoardSound, prepareChessBoardSound }))

const renderBoard = (board: React.ReactNode, boardOrientation: 'White' | 'Black' = 'White', autoQueenPromotion = false) => {
  const store = configureStore({
    reducer: { auth: authReducer },
    preloadedState: {
      auth: {
        user: null,
        accessToken: null,
        status: 'anonymous' as const,
        error: null,
        preferences: { boardOrientation, reducedMotion: false, autoQueenPromotion },
      },
    },
  })
  return render(<Provider store={store}><FeedbackProvider>{board}</FeedbackProvider></Provider>)
}

describe('ClassroomChessBoard', () => {
  it('keeps the viewing participant in the bottom legacy band and highlights the active clock', () => {
    const { container } = renderBoard(<ClassroomChessBoard fen={new Chess().fen()} revision={0} readOnly showSidePanel={false} displayOrientation="b" playerColor="b" activePlayerColor="w" playerClockStatus="running" whitePlayerName="Jugador blanco" whitePlayerDetail="Blancas" whitePlayerClock="05:00" whitePlayerAvatarUrl="/white.webp" blackPlayerName="Jugador negro" blackPlayerDetail="Tú · Negras" blackPlayerClock="04:58" blackPlayerAvatarUrl="/black.webp" />)

    const bands = container.querySelectorAll('.practice-player')
    expect(bands).toHaveLength(2)
    expect(bands[0]).toHaveAttribute('data-player-color', 'white')
    expect(bands[0]).toHaveClass('is-active')
    expect(bands[0]).toHaveTextContent('Jugador blanco')
    expect(screen.getByTestId('player-clock-white')).toHaveTextContent('05:00')
    expect(screen.getByTestId('player-clock-white')).toHaveClass('is-active')
    expect(screen.getByTestId('player-clock-white')).toHaveAttribute('data-clock-status', 'running')
    expect(bands[1]).toHaveAttribute('data-player-color', 'black')
    expect(bands[1]).toHaveAttribute('data-player-position', 'bottom')
    expect(screen.getByTestId('player-clock-black')).toHaveTextContent('04:58')
    expect(screen.getByTestId('player-clock-black')).not.toHaveClass('is-active')
    expect(bands[1]).toHaveClass('is-self')
    expect(bands[1]).toHaveTextContent('Jugador negro')
    expect(bands[0].querySelector('img')).toHaveAttribute('src', '/white.webp')
    expect(bands[1].querySelector('img')).toHaveAttribute('src', '/black.webp')
  })

  it('keeps the board inside a dedicated size container so responsive layouts use the real available region', () => {
    renderBoard(<ClassroomChessBoard mode="classroom" fen={new Chess().fen()} revision={0} readOnly />)

    expect(screen.getByRole('grid', { name: 'Tablero de aula' }).closest('.classroom-board-stage-slot')).not.toBeNull()
  })

  it('loads a PGN file with headers and variations and reconstructs its mainline history', async () => {
    const pgn = '[Event "Classroom"]\n\n1. e4 (1. d4 d5) e5 2. Nf3 *'
    const final = new Chess(); final.loadPgn('1. e4 e5 2. Nf3 *')
    const onLoadPgn = vi.fn().mockResolvedValue({ fen: final.fen(), revision: 4, pgn, pgnMainlineMoveCount: 3, pgnVariationCount: 1 })
    renderBoard(<ClassroomChessBoard mode="classroom" fen={new Chess().fen()} revision={3} onMove={vi.fn()} onLoadPgn={onLoadPgn} />)

    const file = new File([pgn], 'clase.pgn', { type: 'application/x-chess-pgn' })
    fireEvent.change(screen.getByLabelText('Archivo PGN'), { target: { files: [file] } })

    expect(await screen.findByText('Revisión autoritativa: 4')).toBeInTheDocument()
    expect(onLoadPgn).toHaveBeenCalledWith(pgn, 3, '0/0/0')
    expect(screen.getByText('Secuencia del aula: 3 de 3. Usa ← → ↑ ↓ para navegar.')).toBeInTheDocument()
    expect(screen.getByRole('gridcell', { name: 'Caballo blanco en f3' })).toBeInTheDocument()
  })

  it('selects and broadcasts a PGN variation and exposes the exact legacy branch actions', async () => {
    const pgn = '1. e4 (1. d4 d5) e5 *'
    const parsedBranch = new Chess(); parsedBranch.move('d4')
    const onSelectPgnNode = vi.fn().mockResolvedValue({ fen: parsedBranch.fen(), revision: 2, pgn, pgnSelectedPath: '1' })
    renderBoard(<ClassroomChessBoard mode="classroom" fen={new Chess().fen()} revision={1} pgn={pgn} pgnSelectedPath="0/0" onMove={vi.fn()} onLoadPgn={vi.fn()} onSelectPgnNode={onSelectPgnNode} />)

    const branch = screen.getByRole('button', { name: /1\. d4/ })
    fireEvent.click(branch)
    expect(await screen.findByText('Revisión autoritativa: 2')).toBeInTheDocument()
    expect(onSelectPgnNode).toHaveBeenCalledWith('1', 1)
    expect(screen.getByRole('gridcell', { name: 'Peón blanco en d4' })).toBeInTheDocument()

    fireEvent.contextMenu(branch)
    expect(screen.getByRole('menuitem', { name: 'Agregar variante' })).toBeInTheDocument()
    expect(screen.getByRole('menuitem', { name: 'Promover a principal' })).toBeInTheDocument()
    expect(screen.getByRole('menuitem', { name: 'Eliminar rama' })).toBeInTheDocument()
  })

  it('navigates the durable PGN tree with the four legacy controls and keyboard', async () => {
    const pgn = '1. e4 (1. d4 d5) e5 2. Nf3 *'
    const parsed = parseClassroomPgn(pgn)
    let serverRevision = 1
    const onSelectPgnNode = vi.fn(async (path: string) => {
      const node = findClassroomPgnNode(parsed.tree, path)
      if (!node) throw new Error('missing node')
      return { fen: node.fen, revision: ++serverRevision, pgn, pgnSelectedPath: path }
    })
    renderBoard(<ClassroomChessBoard mode="classroom" fen={findClassroomPgnNode(parsed.tree, '1/0')!.fen} revision={1} pgn={pgn} pgnSelectedPath="1/0" onMove={vi.fn()} onLoadPgn={vi.fn()} onSelectPgnNode={onSelectPgnNode} />)

    expect(screen.getByRole('button', { name: 'Inicio' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Anterior' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Siguiente' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Final' })).toBeInTheDocument()

    fireEvent.click(screen.getByRole('button', { name: 'Anterior' }))
    await waitFor(() => expect(onSelectPgnNode).toHaveBeenLastCalledWith('1', 1))
    expect(screen.getByRole('gridcell', { name: 'Peón blanco en d4' })).toBeInTheDocument()
    await waitFor(() => expect(screen.getByRole('region', { name: 'Tablero de aula' })).toHaveAttribute('aria-busy', 'false'))

    fireEvent.keyDown(document, { key: 'ArrowUp' })
    await waitFor(() => expect(onSelectPgnNode).toHaveBeenLastCalledWith('root', 2))
    expect(screen.getByRole('gridcell', { name: 'Peón blanco en e2' })).toBeInTheDocument()
    await waitFor(() => expect(screen.getByRole('region', { name: 'Tablero de aula' })).toHaveAttribute('aria-busy', 'false'))

    fireEvent.click(screen.getByRole('button', { name: 'Inicio' }))
    fireEvent.click(screen.getByRole('button', { name: /1\. e4/ }))
    await waitFor(() => expect(onSelectPgnNode).toHaveBeenLastCalledWith('0', 3))
    await waitFor(() => expect(screen.getByRole('region', { name: 'Tablero de aula' })).toHaveAttribute('aria-busy', 'false'))

    fireEvent.click(screen.getByRole('button', { name: 'Final' }))
    await waitFor(() => expect(onSelectPgnNode).toHaveBeenLastCalledWith('0/0/0', 4))
    expect(screen.getByRole('gridcell', { name: 'Caballo blanco en f3' })).toBeInTheDocument()
    await waitFor(() => expect(screen.getByRole('region', { name: 'Tablero de aula' })).toHaveAttribute('aria-busy', 'false'))

    fireEvent.keyDown(document, { key: 'ArrowLeft' })
    await waitFor(() => expect(onSelectPgnNode).toHaveBeenLastCalledWith('0/0', 5))
    await waitFor(() => expect(screen.getByRole('region', { name: 'Tablero de aula' })).toHaveAttribute('aria-busy', 'false'))
    fireEvent.keyDown(document, { key: 'ArrowRight' })
    await waitFor(() => expect(onSelectPgnNode).toHaveBeenLastCalledWith('0/0/0', 6))
    await waitFor(() => expect(screen.getByRole('region', { name: 'Tablero de aula' })).toHaveAttribute('aria-busy', 'false'))

    const callCount = onSelectPgnNode.mock.calls.length
    fireEvent.keyDown(screen.getByRole('textbox'), { key: 'ArrowLeft' })
    expect(onSelectPgnNode).toHaveBeenCalledTimes(callCount)
  })

  it('exports the durable classroom PGN for a read-only participant with the legacy filename and UTF-8 blob', () => {
    const createObjectUrl = vi.fn((_blob: Blob) => 'blob:classroom-pgn')
    const revokeObjectUrl = vi.fn()
    Object.defineProperty(URL, 'createObjectURL', { configurable: true, value: createObjectUrl })
    Object.defineProperty(URL, 'revokeObjectURL', { configurable: true, value: revokeObjectUrl })
    let downloadedName = ''
    const click = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(function (this: HTMLAnchorElement) { downloadedName = this.download })
    try {
      renderBoard(<ClassroomChessBoard mode="classroom" readOnly fen={new Chess().fen()} revision={3} pgn={'[Event "Classroom"]\n\n1. e4 (1. d4 d5) e5 *'} />)

      fireEvent.click(screen.getByRole('button', { name: 'Exportar PGN' }))

      expect(createObjectUrl).toHaveBeenCalledTimes(1)
      expect(createObjectUrl.mock.calls[0][0]).toBeInstanceOf(Blob)
      expect(createObjectUrl.mock.calls[0][0].type).toBe('text/plain;charset=utf-8')
      expect(downloadedName).toMatch(/^classroom_pgn_\d{8}_\d{6}\.pgn$/)
      expect(click).toHaveBeenCalledTimes(1)
    } finally {
      click.mockRestore()
    }
  })

  it('explains that there is no PGN instead of downloading an empty file', async () => {
    renderBoard(<ClassroomChessBoard mode="classroom" readOnly fen={new Chess().fen()} revision={0} />)

    fireEvent.click(screen.getByRole('button', { name: 'Exportar PGN' }))

    expect(await screen.findByRole('alertdialog')).toHaveTextContent('No hay PGN para descargar')
  })

  it('loads a normalized FEN from the legacy modal and resets the visible sequence', async () => {
    const loadedFen = '4k3/8/8/8/8/8/8/4K3 b - - 0 1'
    const onLoadFen = vi.fn().mockResolvedValue({ fen: loadedFen, revision: 6 })
    renderBoard(<ClassroomChessBoard mode="classroom" fen={new Chess().fen()} revision={5} onMove={vi.fn()} onLoadFen={onLoadFen} />)

    fireEvent.click(screen.getByRole('button', { name: 'Cargar FEN' }))
    const input = screen.getByRole('textbox', { name: 'FEN' })
    expect(input).toHaveValue(new Chess().fen())
    fireEvent.change(input, { target: { value: ' 4k3/8/8/8/8/8/8/4K3   b ' } })
    fireEvent.click(screen.getByRole('button', { name: 'Aceptar' }))

    expect(onLoadFen).toHaveBeenCalledWith(loadedFen, 5)
    expect(await screen.findByText('Revisión autoritativa: 6')).toBeInTheDocument()
    expect(screen.queryByRole('dialog', { name: 'FEN' })).toBeNull()
    expect(screen.getByRole('gridcell', { name: 'Rey negro en e8' })).toBeInTheDocument()
  })

  it('explains an invalid FEN and does not alter or submit the board', async () => {
    const onLoadFen = vi.fn()
    renderBoard(<ClassroomChessBoard mode="classroom" fen={new Chess().fen()} revision={2} onMove={vi.fn()} onLoadFen={onLoadFen} />)

    fireEvent.click(screen.getByRole('button', { name: 'Cargar FEN' }))
    fireEvent.change(screen.getByRole('textbox', { name: 'FEN' }), { target: { value: '8/8/8/8/8/8/8/8' } })
    fireEvent.click(screen.getByRole('button', { name: 'Aceptar' }))

    expect(await screen.findByRole('alertdialog')).toHaveTextContent('El FEN debe tener exactamente un rey blanco y un rey negro.')
    expect(onLoadFen).not.toHaveBeenCalled()
    expect(screen.getByRole('gridcell', { name: 'Rey blanco en e1' })).toBeInTheDocument()
    expect(screen.getByRole('dialog', { name: 'FEN' })).toBeInTheDocument()
  })

  it('restores the current FEN in the modal without changing the board', () => {
    renderBoard(<ClassroomChessBoard mode="classroom" fen={new Chess().fen()} revision={0} onMove={vi.fn()} onLoadFen={vi.fn()} />)
    fireEvent.click(screen.getByRole('button', { name: 'Cargar FEN' }))
    const input = screen.getByRole('textbox', { name: 'FEN' })
    fireEvent.change(input, { target: { value: 'edited' } })
    fireEvent.click(screen.getByRole('button', { name: 'Restaurar FEN actual' }))
    expect(input).toHaveValue(new Chess().fen())
  })

  it('reproduces the legacy position editor palettes, exclusive eraser and reset actions', async () => {
    renderBoard(<ClassroomChessBoard mode="classroom" fen={new Chess().fen()} revision={2} onMove={vi.fn()} onLoadFen={vi.fn()} />)

    fireEvent.click(screen.getByRole('button', { name: 'Iniciar' }))
    expect(screen.getByLabelText('Piezas blancas')).toBeInTheDocument()
    expect(screen.getByLabelText('Piezas negras')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Borrador' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Limpiar' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Reiniciar' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Configurar' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Finalizar' })).toBeInTheDocument()

    fireEvent.click(screen.getByRole('button', { name: 'Dama blanca' }))
    expect(screen.getByRole('button', { name: 'Dama blanca' })).toHaveAttribute('aria-pressed', 'true')
    fireEvent.click(screen.getByRole('gridcell', { name: 'Casilla a4' }))
    expect(screen.getByRole('gridcell', { name: 'Dama blanco en a4' })).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Borrador' }))
    expect(screen.getByRole('button', { name: 'Dama blanca' })).toHaveAttribute('aria-pressed', 'false')
    fireEvent.click(screen.getByRole('gridcell', { name: 'Dama blanco en a4' }))
    expect(screen.getByRole('gridcell', { name: 'Casilla a4' })).toBeInTheDocument()

    fireEvent.click(screen.getByRole('button', { name: 'Limpiar' }))
    expect(screen.getByRole('gridcell', { name: 'Casilla e1' })).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Reiniciar' }))
    expect(screen.getByRole('gridcell', { name: 'Rey blanco en e1' })).toBeInTheDocument()
  })

  it('configures turn and castling, validates kings and publishes the authoritative edited FEN', async () => {
    const published = '4k3/8/8/8/8/8/8/4K3 b - - 0 1'
    const onLoadFen = vi.fn().mockResolvedValue({ fen: published, revision: 4 })
    renderBoard(<ClassroomChessBoard mode="classroom" fen={published.replace(' b ', ' w ')} revision={3} onMove={vi.fn()} onLoadFen={onLoadFen} />)

    fireEvent.click(screen.getByRole('button', { name: 'Iniciar' }))
    fireEvent.click(screen.getByRole('button', { name: 'Configurar' }))
    expect(screen.getByRole('dialog', { name: 'Configurar tablero' })).toBeInTheDocument()
    fireEvent.click(screen.getByRole('radio', { name: 'Negras' }))
    fireEvent.click(screen.getByRole('button', { name: 'Aceptar' }))
    fireEvent.click(screen.getByRole('button', { name: 'Finalizar' }))

    await waitFor(() => expect(onLoadFen).toHaveBeenCalledWith(published, 3))
    expect(await screen.findByText('Revisión autoritativa: 4')).toBeInTheDocument()
    expect(screen.queryByLabelText('Piezas blancas')).toBeNull()
    expect(screen.getByRole('button', { name: 'Iniciar' })).toBeInTheDocument()
  })

  it('blocks finalization until the editor has exactly one king of each color', async () => {
    const onLoadFen = vi.fn()
    renderBoard(<ClassroomChessBoard mode="classroom" fen={new Chess().fen()} revision={0} onMove={vi.fn()} onLoadFen={onLoadFen} />)
    fireEvent.click(screen.getByRole('button', { name: 'Iniciar' }))
    fireEvent.click(screen.getByRole('button', { name: 'Limpiar' }))
    fireEvent.click(screen.getByRole('button', { name: 'Finalizar' }))
    expect(await screen.findByRole('alertdialog')).toHaveTextContent('Debe existir exactamente 1 rey blanco y 1 rey negro.')
    expect(onLoadFen).not.toHaveBeenCalled()
  })

  it('sends a legal move together with the authoritative revision and renders the returned position', async () => {
    const result = new Chess()
    result.move({ from: 'e2', to: 'e4' })
    const onMove = vi.fn().mockResolvedValue({ fen: result.fen(), revision: 8 })

    renderBoard(<ClassroomChessBoard fen={new Chess().fen()} revision={7} onMove={onMove} />)

    fireEvent.click(screen.getByRole('gridcell', { name: 'Peón blanco en e2' }))
    fireEvent.click(screen.getByRole('gridcell', { name: 'Casilla e4' }))

    expect(await screen.findByRole('gridcell', { name: 'Peón blanco en e4' })).toBeInTheDocument()
    expect(onMove).toHaveBeenCalledWith('e2', 'e4', undefined, 7)
    expect(playChessBoardSound).toHaveBeenCalledWith('move')
    expect(prepareChessBoardSound).toHaveBeenCalledTimes(1)
  })

  it('only enables the classroom color assigned to the current participant', async () => {
    const blackTurn = new Chess(); blackTurn.move('e4')
    const afterE5 = new Chess(blackTurn.fen()); afterE5.move('e5')
    const onMove = vi.fn().mockResolvedValue({ fen: afterE5.fen(), revision: 5 })
    const { rerender } = renderBoard(<ClassroomChessBoard mode="classroom" fen={blackTurn.fen()} revision={4} controllableColors={['w']} onMove={onMove} />)

    fireEvent.click(screen.getByRole('gridcell', { name: 'Peón negro en e7' }))
    fireEvent.click(screen.getByRole('gridcell', { name: 'Casilla e5' }))
    expect(onMove).not.toHaveBeenCalled()

    rerender(<Provider store={configureStore({ reducer: { auth: authReducer } })}><FeedbackProvider><ClassroomChessBoard mode="classroom" fen={blackTurn.fen()} revision={4} controllableColors={['b']} onMove={onMove} /></FeedbackProvider></Provider>)
    fireEvent.click(screen.getByRole('gridcell', { name: 'Peón negro en e7' }))
    fireEvent.click(screen.getByRole('gridcell', { name: 'Casilla e5' }))
    await waitFor(() => expect(onMove).toHaveBeenCalledWith('e7', 'e5', undefined, 4))
  })

  it('sends a legal drag move to the same authoritative game flow', async () => {
    const result = new Chess()
    result.move({ from: 'e2', to: 'e4' })
    const onMove = vi.fn().mockResolvedValue({ fen: result.fen(), revision: 1 })
    renderBoard(<ClassroomChessBoard fen={new Chess().fen()} revision={0} onMove={onMove} />)

    const source = screen.getByRole('gridcell', { name: 'Peón blanco en e2' })
    const target = screen.getByRole('gridcell', { name: 'Casilla e4' })
    const original = document.elementFromPoint
    Object.defineProperty(document, 'elementFromPoint', { configurable: true, value: () => target })
    fireEvent.pointerDown(source, { pointerType: 'mouse', pointerId: 10, button: 0, clientX: 20, clientY: 20 })
    fireEvent.pointerMove(source, { pointerType: 'mouse', pointerId: 10, buttons: 1, clientX: 40, clientY: 40 })
    fireEvent.pointerUp(source, { pointerType: 'mouse', pointerId: 10, button: 0, clientX: 40, clientY: 40 })
    fireEvent.click(source)
    Object.defineProperty(document, 'elementFromPoint', { configurable: true, value: original })

    await screen.findByRole('gridcell', { name: 'Peón blanco en e4' })
    expect(onMove).toHaveBeenCalledWith('e2', 'e4', undefined, 0)
  })

  it('navigates the active classroom sequence with legacy arrows without stealing an editable field', async () => {
    const result = new Chess()
    result.move({ from: 'e2', to: 'e4' })
    const onMove = vi.fn().mockResolvedValue({ fen: result.fen(), revision: 1 })
    renderBoard(<ClassroomChessBoard mode="classroom" fen={new Chess().fen()} revision={0} onMove={onMove} />)

    fireEvent.click(screen.getByRole('gridcell', { name: 'Peón blanco en e2' }))
    fireEvent.click(screen.getByRole('gridcell', { name: 'Casilla e4' }))
    await screen.findByRole('gridcell', { name: 'Peón blanco en e4' })
    await screen.findByText('Secuencia del aula: 1 de 1. Usa ← → ↑ ↓ para navegar.')

    fireEvent.keyDown(document, { key: 'ArrowLeft' })
    expect(screen.getByRole('gridcell', { name: 'Peón blanco en e2' })).toBeInTheDocument()
    fireEvent.keyDown(document, { key: 'ArrowDown' })
    expect(screen.getByRole('gridcell', { name: 'Peón blanco en e4' })).toBeInTheDocument()

    const fen = screen.getByRole('textbox')
    expect(fireEvent.keyDown(fen, { key: 'ArrowLeft' })).toBe(true)
    expect(screen.getByRole('gridcell', { name: 'Peón blanco en e4' })).toBeInTheDocument()
  })

  it('does not submit a move from the student read-only view', () => {
    const onMove = vi.fn()
    renderBoard(<ClassroomChessBoard fen={new Chess().fen()} revision={0} readOnly onMove={onMove} />)

    expect(screen.getByRole('gridcell', { name: 'Peón blanco en e2' })).toBeDisabled()
    expect(screen.getByText('Visualización del alumno')).toBeInTheDocument()
    fireEvent.click(screen.getByRole('gridcell', { name: 'Peón blanco en e2' }))

    expect(onMove).not.toHaveBeenCalled()
  })

  it('collects a click premove for the identified player without submitting a live move', () => {
    const onMove = vi.fn()
    const onPremoveIntent = vi.fn()
    renderBoard(<ClassroomChessBoard mode="game" fen={new Chess().fen()} revision={0} readOnly premoveEnabled playerColor="b" onMove={onMove} onPremoveIntent={onPremoveIntent} />)

    fireEvent.click(screen.getByRole('gridcell', { name: 'Peón negro en e7' }))
    fireEvent.click(screen.getByRole('gridcell', { name: 'Casilla e5' }))

    expect(onPremoveIntent).toHaveBeenCalledWith('e7', 'e5')
    expect(onMove).not.toHaveBeenCalled()
  })

  it('projects a queued premove onto the shared board without changing the position', () => {
    renderBoard(<ClassroomChessBoard mode="game" fen={new Chess().fen()} revision={0} readOnly premoveEnabled premove={{ from: 'e7', to: 'e5' }} premoveOrigin="e7" playerColor="b" onPremoveIntent={vi.fn()} />)

    expect(screen.getByRole('gridcell', { name: 'Peón negro en e7' })).toHaveClass('premove-origin', 'premove-has-piece')
    expect(screen.getByRole('gridcell', { name: 'Casilla e5' })).toHaveClass('premove-target')
  })

  it('collects a drag premove for the identified player without submitting a live move', () => {
    const onMove = vi.fn()
    const onPremoveIntent = vi.fn()
    renderBoard(<ClassroomChessBoard mode="game" fen={new Chess().fen()} revision={0} readOnly premoveEnabled playerColor="b" onMove={onMove} onPremoveIntent={onPremoveIntent} />)

    const source = screen.getByRole('gridcell', { name: 'Peón negro en e7' })
    const target = screen.getByRole('gridcell', { name: 'Casilla e5' })
    const original = document.elementFromPoint
    Object.defineProperty(document, 'elementFromPoint', { configurable: true, value: () => target })
    fireEvent.pointerDown(source, { pointerType: 'mouse', pointerId: 11, button: 0, clientX: 20, clientY: 20 })
    fireEvent.pointerMove(source, { pointerType: 'mouse', pointerId: 11, buttons: 1, clientX: 40, clientY: 40 })
    fireEvent.pointerUp(source, { pointerType: 'mouse', pointerId: 11, button: 0, clientX: 40, clientY: 40 })
    fireEvent.click(source)
    Object.defineProperty(document, 'elementFromPoint', { configurable: true, value: original })

    expect(onPremoveIntent).toHaveBeenCalledWith('e7', 'e5')
    expect(onMove).not.toHaveBeenCalled()
  })

  it('cancels a pending premove only when its origin piece is double-clicked', () => {
    const onPremoveCancel = vi.fn()
    renderBoard(<ClassroomChessBoard mode="game" fen={new Chess().fen()} revision={0} readOnly premoveEnabled premoveOrigin="e7" playerColor="b" onPremoveIntent={vi.fn()} onPremoveCancel={onPremoveCancel} />)

    fireEvent.doubleClick(screen.getByRole('gridcell', { name: 'Peón negro en e7' }))
    expect(onPremoveCancel).toHaveBeenCalledWith('e7')

    fireEvent.doubleClick(screen.getByRole('gridcell', { name: 'Peón negro en d7' }))
    expect(onPremoveCancel).toHaveBeenCalledTimes(1)
  })

  it('asks for the promotion piece before queueing a promotion premove', () => {
    const onPremoveIntent = vi.fn()
    const promotionFen = '4k3/P7/8/8/8/8/8/4K3 b - - 0 1'
    renderBoard(<ClassroomChessBoard mode="game" fen={promotionFen} revision={0} readOnly premoveEnabled playerColor="w" onPremoveIntent={onPremoveIntent} />)

    fireEvent.click(screen.getByRole('gridcell', { name: 'Peón blanco en a7' }))
    fireEvent.click(screen.getByRole('gridcell', { name: 'Casilla a8' }))
    expect(screen.getByRole('dialog', { name: 'Seleccionar pieza' })).toBeInTheDocument()
    expect(onPremoveIntent).not.toHaveBeenCalled()

    fireEvent.click(screen.getByRole('button', { name: 'Promocionar a Caballo' }))
    expect(onPremoveIntent).toHaveBeenCalledWith('a7', 'a8', 'n')
  })

  it('renders persisted player labels and can remove the configuration panel for a spectator', () => {
    renderBoard(<ClassroomChessBoard fen={new Chess().fen()} revision={0} readOnly showSidePanel={false} blackPlayerName="Negras torneo" blackPlayerDetail="Negras · 4:58" whitePlayerName="Blancas torneo" whitePlayerDetail="Blancas · 5:00" />)

    expect(screen.getByText('Negras torneo')).toBeInTheDocument()
    expect(screen.getByText('Blancas torneo')).toBeInTheDocument()
    expect(screen.getByText('Negras · 4:58')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Girar tablero' })).toBeNull()
    expect(screen.queryByText(/FEN actual/i)).toBeNull()
  })

  it('restores the persisted last move when a classroom is reopened', () => {
    const restored = new Chess()
    restored.move({ from: 'e2', to: 'e4' })

    renderBoard(
      <ClassroomChessBoard
        fen={restored.fen()}
        revision={1}
        readOnly
        lastMove={{ from: 'e2', to: 'e4' }}
      />,
    )

    expect(screen.getByRole('gridcell', { name: 'Casilla e2' })).toHaveClass('last-move-origin')
    expect(screen.getByRole('gridcell', { name: 'Peón blanco en e4' })).toHaveClass('last-move-target')
  })

  it('reports a rejected authoritative move in the central feedback dialog', async () => {
    const onMove = vi.fn().mockRejectedValue(new Error('stale revision'))
    renderBoard(<ClassroomChessBoard fen={new Chess().fen()} revision={0} onMove={onMove} />)

    fireEvent.click(screen.getByRole('gridcell', { name: 'Peón blanco en e2' }))
    fireEvent.click(screen.getByRole('gridcell', { name: 'Casilla e4' }))

    const dialog = await screen.findByRole('alertdialog')
    expect(dialog).toHaveTextContent('No se pudo aplicar la jugada')
    expect(dialog).toHaveTextContent('Actualiza el tablero e inténtalo nuevamente.')
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
  })

  it('recovers the authoritative position automatically after a stale move', async () => {
    const recovered = new Chess()
    recovered.move({ from: 'd2', to: 'd4' })
    const onMove = vi.fn().mockRejectedValue(new Error('stale revision'))
    const onRecoverPosition = vi.fn().mockResolvedValue({ fen: recovered.fen(), revision: 4 })
    renderBoard(
      <ClassroomChessBoard
        fen={new Chess().fen()}
        revision={3}
        onMove={onMove}
        onRecoverPosition={onRecoverPosition}
      />,
    )

    fireEvent.click(screen.getByRole('gridcell', { name: 'Peón blanco en e2' }))
    fireEvent.click(screen.getByRole('gridcell', { name: 'Casilla e4' }))

    expect(await screen.findByRole('gridcell', { name: 'Peón blanco en d4' })).toBeInTheDocument()
    expect(onRecoverPosition).toHaveBeenCalledTimes(1)
    const dialog = await screen.findByRole('alertdialog')
    expect(dialog).toHaveTextContent('Tablero sincronizado')
    expect(dialog).toHaveTextContent('se recuperó la posición compartida más reciente')
    expect(screen.getByText('Revisión autoritativa: 4')).toBeInTheDocument()
  })

  it('never replaces a newer local revision with a late recovery response', async () => {
    const stale = new Chess()
    stale.move({ from: 'd2', to: 'd4' })
    const onMove = vi.fn().mockRejectedValue(new Error('stale revision'))
    const onRecoverPosition = vi.fn().mockResolvedValue({ fen: stale.fen(), revision: 2 })
    renderBoard(
      <ClassroomChessBoard
        fen={new Chess().fen()}
        revision={3}
        onMove={onMove}
        onRecoverPosition={onRecoverPosition}
      />,
    )

    fireEvent.click(screen.getByRole('gridcell', { name: 'Peón blanco en e2' }))
    fireEvent.click(screen.getByRole('gridcell', { name: 'Casilla e4' }))

    await screen.findByText('Tablero sincronizado')
    expect(screen.getByRole('gridcell', { name: 'Peón blanco en d2' })).toBeInTheDocument()
    expect(screen.getByText('Revisión autoritativa: 3')).toBeInTheDocument()
  })

  it('requires an explicit promotion piece before forwarding the move', async () => {
    const source = new Chess('8/P7/8/8/8/8/8/k6K w - - 0 1')
    const result = new Chess(source.fen())
    result.move({ from: 'a7', to: 'a8', promotion: 'n' })
    const onMove = vi.fn().mockResolvedValue({ fen: result.fen(), revision: 1 })
    renderBoard(<ClassroomChessBoard fen={source.fen()} revision={0} onMove={onMove} />)

    fireEvent.click(screen.getByRole('gridcell', { name: 'Peón blanco en a7' }))
    fireEvent.click(screen.getByRole('gridcell', { name: 'Casilla a8' }))
    expect(onMove).not.toHaveBeenCalled()
    fireEvent.click(screen.getByRole('button', { name: 'Promocionar a Caballo' }))

    await screen.findByRole('gridcell', { name: 'Caballo blanco en a8' })
    expect(onMove).toHaveBeenCalledWith('a7', 'a8', 'n', 0)
  })

  it('focuses promotion, accepts its keyboard shortcut and allows Escape to cancel', async () => {
    const source = new Chess('8/P7/8/8/8/8/8/k6K w - - 0 1')
    const knight = new Chess(source.fen())
    knight.move({ from: 'a7', to: 'a8', promotion: 'n' })
    const onMove = vi.fn().mockResolvedValue({ fen: knight.fen(), revision: 1 })
    renderBoard(<ClassroomChessBoard fen={source.fen()} revision={0} onMove={onMove} />)

    fireEvent.click(screen.getByRole('gridcell', { name: 'Peón blanco en a7' }))
    fireEvent.click(screen.getByRole('gridcell', { name: 'Casilla a8' }))
    expect(await screen.findByRole('dialog', { name: 'Seleccionar pieza' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Promocionar a Dama' })).toHaveFocus()
    fireEvent.keyDown(window, { key: 'n' })
    await screen.findByRole('gridcell', { name: 'Caballo blanco en a8' })
    expect(onMove).toHaveBeenCalledWith('a7', 'a8', 'n', 0)

  })

  it('cancels a pending promotion with Escape without forwarding a move', async () => {
    const source = new Chess('8/P7/8/8/8/8/8/k6K w - - 0 1')
    const onMove = vi.fn()
    renderBoard(<ClassroomChessBoard fen={source.fen()} revision={0} onMove={onMove} />)

    fireEvent.click(screen.getByRole('gridcell', { name: 'Peón blanco en a7' }))
    fireEvent.click(screen.getByRole('gridcell', { name: 'Casilla a8' }))
    await screen.findByRole('dialog', { name: 'Seleccionar pieza' })
    fireEvent.keyDown(window, { key: 'Escape' })
    expect(screen.queryByRole('dialog', { name: 'Seleccionar pieza' })).not.toBeInTheDocument()
    expect(onMove).not.toHaveBeenCalled()
  })

  it('uses the saved automatic-queen preference for a live game board promotion', async () => {
    const source = new Chess('8/P7/8/8/8/8/8/k6K w - - 0 1')
    const result = new Chess(source.fen())
    result.move({ from: 'a7', to: 'a8', promotion: 'q' })
    const onMove = vi.fn().mockResolvedValue({ fen: result.fen(), revision: 1 })
    renderBoard(<ClassroomChessBoard fen={source.fen()} revision={0} onMove={onMove} />, 'White', true)

    fireEvent.click(screen.getByRole('gridcell', { name: 'Peón blanco en a7' }))
    fireEvent.click(screen.getByRole('gridcell', { name: 'Casilla a8' }))

    await screen.findByRole('gridcell', { name: 'Dama blanco en a8' })
    expect(onMove).toHaveBeenCalledWith('a7', 'a8', 'q', 0)
    expect(screen.queryByRole('dialog', { name: 'Seleccionar pieza' })).not.toBeInTheDocument()
  })

  it('reports the local move sequence without making the board answer visible itself', async () => {
    const onPositionChange = vi.fn()
    const result = new Chess()
    result.move({ from: 'e2', to: 'e4' })
    const onClientMove = vi.fn().mockResolvedValue({ fen: result.fen(), revision: 1 })

    renderBoard(<ClassroomChessBoard fen={new Chess().fen()} revision={0} onClientMove={onClientMove} onPositionChange={onPositionChange} />)

    fireEvent.click(screen.getByRole('gridcell', { name: 'Peón blanco en e2' }))
    fireEvent.click(screen.getByRole('gridcell', { name: 'Casilla e4' }))

    await screen.findByRole('gridcell', { name: 'Peón blanco en e4' })
    expect(onPositionChange).toHaveBeenCalledWith(expect.objectContaining({ moves: ['e2e4'] }))
  })

  it('uses the authenticated account preference as the initial orientation', () => {
    renderBoard(<ClassroomChessBoard fen={new Chess().fen()} revision={0} readOnly />, 'Black')

    expect(screen.getAllByRole('gridcell')[0]).toHaveAccessibleName('Torre blanco en h1')
  })

  it('rotates every board layer without changing the position and reports the teacher visual state', () => {
    const onOrientationChange = vi.fn()
    renderBoard(<ClassroomChessBoard mode="classroom" fen={new Chess().fen()} revision={7} onMove={vi.fn()} onOrientationChange={onOrientationChange} />)
    const before = screen.getByRole('textbox').textContent

    fireEvent.click(screen.getByRole('button', { name: 'Girar tablero' }))

    expect(screen.getAllByRole('gridcell')[0]).toHaveAccessibleName('Torre blanco en h1')
    expect(onOrientationChange).toHaveBeenCalledWith('b')
    expect(screen.getByText('Revisión autoritativa: 7')).toBeInTheDocument()
    expect(screen.getByRole('textbox').textContent).toBe(before)
  })

  it('uses the legacy classroom fullscreen mode, preserves tools and exits with the same control', () => {
    const onFullScreenChange = vi.fn()
    renderBoard(<ClassroomChessBoard mode="classroom" fen={new Chess().fen()} revision={0} onMove={vi.fn()} onFullScreenChange={onFullScreenChange} />)

    fireEvent.click(screen.getByRole('button', { name: 'Pant. Completa' }))
    expect(screen.getByRole('region', { name: 'Tablero de aula' })).toHaveClass('classroom-board-fullscreen')
    expect(screen.getByRole('button', { name: 'Girar tablero' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Salir de pantalla completa' })).toBeInTheDocument()
    expect(onFullScreenChange).toHaveBeenCalledWith(true)

    fireEvent.click(screen.getByRole('button', { name: 'Salir de pantalla completa' }))
    expect(screen.getByRole('region', { name: 'Tablero de aula' })).not.toHaveClass('classroom-board-fullscreen')
    expect(onFullScreenChange).toHaveBeenLastCalledWith(false)
  })

  it('exposes local analysis only to the teacher and never mutates the shared position', () => {
    const { unmount } = renderBoard(<ClassroomChessBoard mode="classroom" fen={new Chess().fen()} revision={11} onMove={vi.fn()} />)
    const fenBefore = (screen.getByRole('textbox') as HTMLTextAreaElement).value

    fireEvent.click(screen.getByRole('button', { name: 'Análisis' }))
    expect(screen.getByRole('button', { name: 'Análisis' })).toHaveAttribute('aria-pressed', 'true')
    expect(screen.getByRole('region', { name: 'Análisis de posición' })).toHaveTextContent('Mejores jugadas')
    expect(screen.getByText('Revisión autoritativa: 11')).toBeInTheDocument()
    expect((screen.getByRole('textbox') as HTMLTextAreaElement).value).toBe(fenBefore)

    fireEvent.click(screen.getByRole('button', { name: 'Análisis' }))
    expect(screen.queryByRole('region', { name: 'Análisis de posición' })).not.toBeInTheDocument()
    unmount()

    renderBoard(<ClassroomChessBoard mode="classroom" fen={new Chess().fen()} revision={11} readOnly />)
    expect(screen.queryByRole('button', { name: 'Análisis' })).not.toBeInTheDocument()
  })

  it('projects the PGN into the classroom live bar and preserves local replay for students', async () => {
    const target = document.createElement('div')
    target.id = 'classroom-livebar-test'
    document.body.appendChild(target)
    const pgn = '[Event "Aula"]\n\n1. e4 e5 2. Nf3 *'

    const view = renderBoard(<ClassroomChessBoard mode="classroom" readOnly fen={new Chess().fen()} revision={3} pgn={pgn} livePanelTargetId="classroom-livebar-test" />)

    expect(await screen.findByRole('region', { name: 'Movimientos del aula' })).toBeInTheDocument()
    expect(target).toHaveTextContent('Movimientos')
    expect(view.container.querySelector('.practice-sidepanel')).not.toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: /1\. e4/ }))
    expect(await screen.findByRole('gridcell', { name: 'Peón blanco en e4' })).toBeInTheDocument()

    view.unmount()
    target.remove()
  })
})
