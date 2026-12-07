import { act, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { Provider } from 'react-redux'
import { MemoryRouter, useLocation } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { store } from '../app/store'
import { FeedbackProvider } from '../components/FeedbackDialog'
import { analyzeChessPosition, cancelChessAnalysis } from '../features/chess/chessApi'
import { PositionAnalysisPage } from './PositionAnalysisPage'

vi.mock('../features/chess/chessApi', () => ({ analyzeChessPosition: vi.fn(), cancelChessAnalysis: vi.fn() }))
const boardProps = vi.hoisted(() => vi.fn())
vi.mock('../features/chess/SharedChessBoard', () => ({ SharedChessBoard: (props: unknown) => { boardProps(props); return <div data-testid="analysis-board" /> } }))

describe('PositionAnalysisPage', () => {
  beforeEach(() => { boardProps.mockClear(); vi.mocked(analyzeChessPosition).mockReset(); vi.mocked(cancelChessAnalysis).mockReset() })
  it('submits a bounded MultiPV request and explains the local result', async () => {
    vi.mocked(analyzeChessPosition).mockResolvedValue({ evaluator: 'Material evaluator (deterministic)', depth: 1, evaluationCentipawns: 120, lines: [{ san: 'e4', fenAfter: 'fen-after', evaluationCentipawns: 120 }] })
    render(<MemoryRouter><Provider store={store}><FeedbackProvider><PositionAnalysisPage /></FeedbackProvider></Provider></MemoryRouter>)
    fireEvent.change(screen.getByRole('combobox', { name: 'Líneas candidatas' }), { target: { value: '5' } })
    fireEvent.click(screen.getByRole('button', { name: 'Analizar posición' }))
    await waitFor(() => expect(analyzeChessPosition).toHaveBeenCalledWith(expect.stringContaining('rnbqkbnr'), 5, expect.objectContaining({ variant: 'standard', signal: expect.any(AbortSignal), onProgress: expect.any(Function) })))
    expect(screen.getByText(/Ventaja para blancas según Stockfish/)).toBeTruthy()
    expect(screen.getByRole('meter', { name: 'Evaluación de la posición' })).toHaveAttribute('aria-valuetext', '+1.20')
    expect(screen.getByTestId('analysis-board')).toBeTruthy()
  })

  it('renders progressive depth, WDL and engine diagnostics while Stockfish searches', async () => {
    vi.mocked(analyzeChessPosition).mockImplementation(async (_fen, _lines, options) => {
      options?.onProgress?.({ evaluator: 'Stockfish 19 Lite', depth: 6, evaluationCentipawns: 15, progress: { depth: 6, targetDepth: 12, nodes: 1234, nps: 45678 }, wdl: { white: 39, draw: 44, black: 17 }, lines: [] })
      return { evaluator: 'Stockfish 19 Lite', depth: 12, evaluationCentipawns: 32, progress: { depth: 12, targetDepth: 12, nodes: 9876, nps: 76543 }, wdl: { white: 45, draw: 40, black: 15 }, lines: [] }
    })
    render(<MemoryRouter><Provider store={store}><FeedbackProvider><PositionAnalysisPage /></FeedbackProvider></Provider></MemoryRouter>)

    fireEvent.click(screen.getByRole('button', { name: 'Analizar posición' }))

    expect(await screen.findByText(/profundidad 12/)).toBeTruthy()
    expect(screen.getByLabelText(/Probabilidad: blancas 45%, tablas 40%, negras 15%/)).toBeTruthy()
    expect(screen.getByText((_content, element) => element?.tagName === 'SPAN' && Boolean(element.textContent?.includes('9.9') && element.textContent.includes('nodos')))).toBeTruthy()
  })

  it('opens a candidate line as a read-only analysis snapshot without writing a game', async () => {
    vi.mocked(analyzeChessPosition).mockResolvedValue({ evaluator: 'Material evaluator (deterministic)', depth: 1, evaluationCentipawns: 0, lines: [{ san: 'e4', fenAfter: 'rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq - 0 1', evaluationCentipawns: 0 }] })
    render(<MemoryRouter><Provider store={store}><FeedbackProvider><PositionAnalysisPage /></FeedbackProvider></Provider></MemoryRouter>)

    fireEvent.click(screen.getByRole('button', { name: 'Analizar posición' }))
    await screen.findByRole('button', { name: 'Ver posición' })
    fireEvent.click(screen.getByRole('button', { name: 'Ver posición' }))

    expect(screen.getByText('Vista previa del motor')).toBeTruthy()
    expect(screen.getByText('Candidata 1: e4', { exact: false })).toBeTruthy()
    expect(screen.getByRole('button', { name: 'Volver al nodo' })).toBeTruthy()
    expect(analyzeChessPosition).toHaveBeenCalledTimes(1)
  })

  it('adds a Stockfish candidate as an editable local variation', async () => {
    vi.mocked(analyzeChessPosition).mockResolvedValue({ evaluator: 'Stockfish 19 Lite', depth: 12, evaluationCentipawns: 30, lines: [{ san: 'e4', from: 'e2', to: 'e4', fenAfter: 'rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq - 0 1', evaluationCentipawns: 30, principalVariation: 'e4 e5' }] })
    render(<MemoryRouter><Provider store={store}><FeedbackProvider><PositionAnalysisPage /></FeedbackProvider></Provider></MemoryRouter>)

    fireEvent.click(screen.getByRole('button', { name: 'Analizar posición' }))
    fireEvent.click(await screen.findByRole('button', { name: 'Añadir variante' }))

    expect(await screen.findByText(/Variante registrada/)).toBeTruthy()
    expect(screen.getByRole('treeitem', { name: '1. e4' })).toHaveAttribute('aria-current', 'step')
    expect((screen.getByRole('textbox', { name: 'PGN registrado' }) as HTMLTextAreaElement).value).toContain('1. e4')
  })

  it('cancels the shared engine when the analysis workspace closes', () => {
    const view = render(<MemoryRouter><Provider store={store}><FeedbackProvider><PositionAnalysisPage /></FeedbackProvider></Provider></MemoryRouter>)
    view.unmount()
    expect(cancelChessAnalysis).toHaveBeenCalledWith('La vista de análisis se cerró.')
  })

  it('downloads the complete PGN and exposes an accessible completion status', async () => {
    const createObjectURL = vi.spyOn(URL, 'createObjectURL').mockReturnValue('blob:analysis')
    const revokeObjectURL = vi.spyOn(URL, 'revokeObjectURL').mockImplementation(() => undefined)
    const click = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => undefined)
    render(<MemoryRouter initialEntries={['/estudios/analizar?fen=rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR%20w%20KQkq%20-%200%201&pgn=1.%20e4%20(1.%20d4%20d5)%20e5%20*']}><Provider store={store}><FeedbackProvider><PositionAnalysisPage /></FeedbackProvider></Provider></MemoryRouter>)

    fireEvent.click(screen.getByRole('button', { name: 'Exportar PGN' }))

    expect(await screen.findByRole('status', { name: '' })).toHaveTextContent('PGN completo exportado correctamente.')
    expect(createObjectURL).toHaveBeenCalledWith(expect.any(Blob))
    expect(revokeObjectURL).toHaveBeenCalledWith('blob:analysis')
    createObjectURL.mockRestore(); revokeObjectURL.mockRestore(); click.mockRestore()
  })

  it('reproduces PGN locally and supports the complete navigation controls', async () => {
    render(<MemoryRouter initialEntries={['/estudios/analizar?fen=rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR%20w%20KQkq%20-%200%201&pgn=1.%20e4%20e5']}><Provider store={store}><FeedbackProvider><PositionAnalysisPage /></FeedbackProvider></Provider></MemoryRouter>)
    expect(await screen.findByText('Posición 1/3')).toBeTruthy()
    expect(screen.getByRole('treeitem', { name: '1. e4' })).toHaveAttribute('tabindex', '0')
    fireEvent.click(screen.getByRole('button', { name: 'Final' }))
    expect(screen.getByText('Posición 3/3')).toBeTruthy()
    fireEvent.click(screen.getByRole('button', { name: 'Inicio' }))
    expect(screen.getByText('Posición 1/3')).toBeTruthy()
    expect(screen.getByText(/no modifica ninguna partida/i)).toBeTruthy()
  })

  it('restores the source ply and returns to the exact originating screen', async () => {
    const entry = '/estudios/analizar?fen=rnbqkbnr%2Fpppppppp%2F8%2F8%2F8%2F8%2FPPPPPPPP%2FRNBQKBNR+w+KQkq+-+0+1&pgn=1.+e4+e5&source=replay&returnTo=%2Fjugar%2Fpartidas%2Fgame-1%3Fpanel%3Djugadas&ply=2&orientation=b&title=Blancas+vs.+Negras'
    render(<MemoryRouter initialEntries={[entry]}><Provider store={store}><FeedbackProvider><PositionAnalysisPage /></FeedbackProvider></Provider></MemoryRouter>)

    expect(await screen.findByText('Posición 3/3')).toBeTruthy()
    expect(screen.getByRole('heading', { name: 'Blancas vs. Negras' })).toBeTruthy()
    expect(screen.getByText('Partida guardada')).toBeTruthy()
    expect(screen.getByRole('link', { name: /Volver/ })).toHaveAttribute('href', '/jugar/partidas/game-1?panel=jugadas')
  })

  it('rejects an external return destination', () => {
    render(<MemoryRouter initialEntries={['/estudios/analizar?returnTo=https%3A%2F%2Fevil.example']}><Provider store={store}><FeedbackProvider><PositionAnalysisPage /></FeedbackProvider></Provider></MemoryRouter>)
    expect(screen.getByRole('link', { name: /Volver/ })).toHaveAttribute('href', '/estudios')
  })

  it('opens the game creator with the visible FEN, turn, variant and exact return route', async () => {
    const visibleFen = '4k3/8/8/8/3pP3/8/8/4K3 b - e3 7 18'
    function LocationProbe() { const current = useLocation(); return <output data-testid="play-location">{current.pathname}{current.search}</output> }
    render(<MemoryRouter initialEntries={[`/estudios/analizar?fen=${encodeURIComponent(visibleFen)}&source=free&title=Prueba`]}><Provider store={store}><FeedbackProvider><PositionAnalysisPage /><LocationProbe /></FeedbackProvider></Provider></MemoryRouter>)

    fireEvent.click(screen.getByRole('button', { name: 'Jugar una partida' }))

    const destination = screen.getByTestId('play-location').textContent ?? ''
    expect(destination).toContain('/jugar/batalla?')
    const query = new URL(destination, 'https://chess.local').searchParams
    expect(query.get('fen')).toBe(visibleFen)
    expect(query.get('variante')).toBe('handicap')
    expect(query.get('varianteOrigen')).toBe('standard')
    expect(query.get('volverA')).toBe(`/estudios/analizar?fen=${encodeURIComponent(visibleFen)}&source=free&title=Prueba`)
  })

  it('exposes the six legacy mobile actions and keeps keyboard focus inside each closable drawer', async () => {
    render(<MemoryRouter><Provider store={store}><FeedbackProvider><PositionAnalysisPage /></FeedbackProvider></Provider></MemoryRouter>)
    const toolbar = screen.getByRole('navigation', { name: 'Acciones del análisis' })
    expect(within(toolbar).getAllByRole('button').map(button => button.textContent)).toEqual(['♟Análisis', '☷Jugadas', '▶Jugar', '⇩PGN', '⧉FEN', '✎Posición'])

    const analysisButton = within(toolbar).getByRole('button', { name: /Análisis/ })
    analysisButton.focus()
    fireEvent.click(analysisButton)
    const analysisDrawer = screen.getByRole('dialog', { name: 'Panel de análisis' })
    const analysisClose = within(analysisDrawer).getByRole('button', { name: 'Cerrar panel' })
    await waitFor(() => expect(analysisClose).toHaveFocus())
    expect(document.body.style.overflow).toBe('hidden')
    fireEvent.keyDown(window, { key: 'Escape' })
    expect(screen.queryByRole('dialog', { name: 'Panel de análisis' })).toBeNull()
    expect(document.body.style.overflow).toBe('')
    expect(analysisButton).toHaveFocus()

    fireEvent.click(within(toolbar).getByRole('button', { name: /Jugadas/ }))
    const drawer = screen.getByRole('dialog', { name: 'Panel de jugadas' })
    expect(drawer.querySelector('.legacy-analysis-panel:not(.is-mobile-panel-hidden)')).toHaveClass('analysis-moves-panel')
    const close = within(drawer).getByRole('button', { name: 'Cerrar panel' })
    await waitFor(() => expect(close).toHaveFocus())
    fireEvent.click(close)
    expect(screen.queryByRole('dialog', { name: 'Panel de jugadas' })).toBeNull()
  })

  it('opens the position editor from the mobile bar and removes the bar while editing', () => {
    render(<MemoryRouter><Provider store={store}><FeedbackProvider><PositionAnalysisPage /></FeedbackProvider></Provider></MemoryRouter>)
    const toolbar = screen.getByRole('navigation', { name: 'Acciones del análisis' })
    fireEvent.click(within(toolbar).getByRole('button', { name: /Posición/ }))
    expect(screen.getByLabelText('Configuración de posición')).toBeTruthy()
    expect(screen.queryByRole('navigation', { name: 'Acciones del análisis' })).toBeNull()
  })

  it('supports keyboard navigation and board orientation without stealing textarea input', async () => {
    render(<MemoryRouter initialEntries={['/estudios/analizar?fen=rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR%20w%20KQkq%20-%200%201&pgn=1.%20e4%20e5']}><Provider store={store}><FeedbackProvider><PositionAnalysisPage /></FeedbackProvider></Provider></MemoryRouter>)
    await screen.findByText('Posición 1/3')
    fireEvent.keyDown(window, { key: 'End' })
    expect(screen.getByText('Posición 3/3')).toBeTruthy()
    fireEvent.keyDown(window, { key: 'ArrowLeft' })
    expect(screen.getByText('Posición 2/3')).toBeTruthy()
    fireEvent.keyDown(window, { key: 'f' })
    expect(boardProps.mock.lastCall?.[0]).toEqual(expect.objectContaining({ orientation: 'b' }))
    fireEvent.keyDown(screen.getByRole('textbox', { name: 'FEN actual' }), { key: 'Home' })
    expect(screen.getByText('Posición 2/3')).toBeTruthy()
  })

  it('edits an isolated position by click, palette, drag and delete', async () => {
    render(<MemoryRouter><Provider store={store}><FeedbackProvider><PositionAnalysisPage /></FeedbackProvider></Provider></MemoryRouter>)
    fireEvent.click(screen.getByRole('button', { name: 'Editar posición' }))
    let props = boardProps.mock.lastCall?.[0] as Record<string, any>
    expect(props.disabled).toBe(false)
    expect(props.editorPalette).toBeTruthy()

    act(() => props.onSquareSelect('e2'))
    props = boardProps.mock.lastCall?.[0] as Record<string, any>
    act(() => props.onSquareSelect('e4'))
    props = boardProps.mock.lastCall?.[0] as Record<string, any>
    expect(props.game.get('e2')).toBeUndefined()
    expect(props.game.get('e4')).toEqual({ color: 'w', type: 'p' })

    act(() => props.editorPalette.onPieceSelect({ color: 'b', type: 'q' }))
    props = boardProps.mock.lastCall?.[0] as Record<string, any>
    act(() => props.onSquareSelect('d5'))
    props = boardProps.mock.lastCall?.[0] as Record<string, any>
    expect(props.game.get('d5')).toEqual({ color: 'b', type: 'q' })

    act(() => props.onMoveIntent('d5', 'd4'))
    props = boardProps.mock.lastCall?.[0] as Record<string, any>
    expect(props.game.get('d4')).toEqual({ color: 'b', type: 'q' })
    act(() => props.onSquareDoubleClick('d4'))
    props = boardProps.mock.lastCall?.[0] as Record<string, any>
    expect(props.game.get('d4')).toBeUndefined()
    expect(screen.getByText(/no modifica ninguna partida/i)).toBeTruthy()
  })

  it('applies only a valid edited copy and detaches it from the imported PGN', async () => {
    render(<MemoryRouter initialEntries={['/estudios/analizar?fen=rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR%20w%20KQkq%20-%200%201&pgn=1.%20e4']}><Provider store={store}><FeedbackProvider><PositionAnalysisPage /></FeedbackProvider></Provider></MemoryRouter>)
    fireEvent.click(screen.getByRole('button', { name: 'Editar posición' }))
    let props = boardProps.mock.lastCall?.[0] as Record<string, any>
    act(() => props.onMoveIntent('e2', 'e4'))
    fireEvent.click(screen.getByRole('button', { name: 'Aplicar posición' }))
    expect(await screen.findByText('Posición aplicada')).toBeTruthy()
    expect(screen.getByDisplayValue('Sin PGN cargado')).toBeTruthy()
    expect(screen.getByText('Posición 1/1')).toBeTruthy()
  })

  it('clears with confirmation and restores the standard initial position', async () => {
    render(<MemoryRouter><Provider store={store}><FeedbackProvider><PositionAnalysisPage /></FeedbackProvider></Provider></MemoryRouter>)
    fireEvent.click(screen.getByRole('button', { name: 'Editar posición' }))
    fireEvent.click(screen.getByRole('button', { name: 'Vaciar' }))
    const confirmation = await screen.findByRole('dialog', { name: '¿Vaciar el tablero?' })
    fireEvent.click(within(confirmation).getByRole('button', { name: 'Vaciar' }))
    await waitFor(() => expect((boardProps.mock.lastCall?.[0] as Record<string, any>).game.board().flat().every((piece: unknown) => !piece)).toBe(true))
    expect(screen.getByText('La posición debe contener exactamente un rey blanco y un rey negro.')).toBeTruthy()
    expect(screen.getByRole('button', { name: 'Aplicar posición' })).toBeDisabled()

    fireEvent.click(screen.getByRole('button', { name: 'Inicial' }))
    await waitFor(() => expect((boardProps.mock.lastCall?.[0] as Record<string, any>).game.get('e1')).toEqual({ color: 'w', type: 'k' }))
    expect(screen.getByText('Posición válida para analizar.')).toBeTruthy()
  })

  it('serializes the selected turn and castling permissions into the editable FEN', () => {
    render(<MemoryRouter><Provider store={store}><FeedbackProvider><PositionAnalysisPage /></FeedbackProvider></Provider></MemoryRouter>)
    fireEvent.click(screen.getByRole('button', { name: 'Editar posición' }))
    fireEvent.change(screen.getByRole('combobox', { name: 'Turno de la posición' }), { target: { value: 'b' } })
    fireEvent.click(screen.getByRole('checkbox', { name: 'Blanco corto' }))
    fireEvent.click(screen.getByRole('checkbox', { name: 'Negro largo' }))
    const props = boardProps.mock.lastCall?.[0] as Record<string, any>
    expect(props.game.fen().split(' ').slice(1, 3)).toEqual(['b', 'Qk'])
  })

  it('shows guided validation for kings, pawns and castling consistency', () => {
    render(<MemoryRouter><Provider store={store}><FeedbackProvider><PositionAnalysisPage /></FeedbackProvider></Provider></MemoryRouter>)
    fireEvent.click(screen.getByRole('button', { name: 'Editar posición' }))
    fireEvent.click(screen.getByRole('button', { name: 'Borrar pieza' }))
    let props = boardProps.mock.lastCall?.[0] as Record<string, any>
    act(() => props.onSquareSelect('e1'))
    expect(screen.getByText('La posición debe contener exactamente un rey blanco y un rey negro.')).toBeTruthy()
    fireEvent.click(screen.getByRole('checkbox', { name: 'Blanco corto' }))
    expect(screen.getByText('El enroque blanco corto requiere rey en e1 y torre en h1.')).toBeTruthy()

    fireEvent.click(screen.getByRole('button', { name: 'Borrar pieza' }))
    props = boardProps.mock.lastCall?.[0] as Record<string, any>
    act(() => props.editorPalette.onPieceSelect({ color: 'w', type: 'p' }))
    props = boardProps.mock.lastCall?.[0] as Record<string, any>
    act(() => props.onSquareSelect('a1'))
    expect(screen.getByText('Los peones no pueden colocarse en la primera ni en la octava fila.')).toBeTruthy()
  })

  it('requires explicit detachment before applying an edited saved game', async () => {
    render(<MemoryRouter initialEntries={['/estudios/analizar?source=replay']}><Provider store={store}><FeedbackProvider><PositionAnalysisPage /></FeedbackProvider></Provider></MemoryRouter>)
    fireEvent.click(screen.getByRole('button', { name: 'Editar posición' }))
    let props = boardProps.mock.lastCall?.[0] as Record<string, any>
    act(() => props.onMoveIntent('e2', 'e4'))
    fireEvent.click(screen.getByRole('button', { name: 'Aplicar posición' }))
    let confirmation = await screen.findByRole('dialog', { name: 'Crear análisis independiente' })
    expect(within(confirmation).getByText(/partida guardada no se modificará/i)).toBeTruthy()
    fireEvent.click(within(confirmation).getByRole('button', { name: 'Cancelar' }))
    expect(screen.getByRole('button', { name: 'Aplicar posición' })).toBeTruthy()

    fireEvent.click(screen.getByRole('button', { name: 'Aplicar posición' }))
    confirmation = await screen.findByRole('dialog', { name: 'Crear análisis independiente' })
    fireEvent.click(within(confirmation).getByRole('button', { name: 'Continuar' }))
    expect(await screen.findByText('Posición aplicada')).toBeTruthy()
    expect(screen.getByText('Posición 1/1')).toBeTruthy()
  })

  it('imports a validated FEN through the modal and keeps all FEN state fields', async () => {
    render(<MemoryRouter><Provider store={store}><FeedbackProvider><PositionAnalysisPage /></FeedbackProvider></Provider></MemoryRouter>)
    fireEvent.click(screen.getByRole('button', { name: 'Importar posición' }))
    const dialog = await screen.findByRole('dialog', { name: 'Importar posición' })
    fireEvent.change(within(dialog).getByRole('textbox', { name: 'Posición FEN' }), { target: { value: '4k3/8/8/8/8/8/4P3/4K3 b - - 7 18' } })
    fireEvent.click(within(dialog).getByRole('button', { name: 'Importar FEN' }))
    expect(await screen.findByText('FEN importado')).toBeTruthy()
    expect(screen.queryByRole('dialog', { name: 'Importar posición' })).toBeNull()
    expect(screen.getByRole('textbox', { name: 'FEN actual' })).toHaveValue('4k3/8/8/8/8/8/4P3/4K3 b - - 7 18')
  })

  it('imports PGN headers, custom FEN, comments and variations while navigating its main line', async () => {
    const customFen = '4k3/8/8/8/8/8/4P3/4K3 w - - 0 1'
    const source = `[Event "Rama"]\n[Variant "Handicap"]\n[FEN "${customFen}"]\n\n1. e4 {principal} (1. Kf2) Kf7 *`
    render(<MemoryRouter><Provider store={store}><FeedbackProvider><PositionAnalysisPage /></FeedbackProvider></Provider></MemoryRouter>)
    fireEvent.click(screen.getByRole('button', { name: 'Importar posición' }))
    const dialog = await screen.findByRole('dialog', { name: 'Importar posición' })
    fireEvent.click(within(dialog).getByRole('tab', { name: 'PGN' }))
    fireEvent.change(within(dialog).getByRole('textbox', { name: 'O pegar PGN' }), { target: { value: source } })
    fireEvent.click(within(dialog).getByRole('button', { name: 'Importar PGN' }))
    expect(await screen.findByText('PGN importado')).toBeTruthy()
    expect(screen.getByText('Posición 3/4')).toBeTruthy()
    expect(screen.getByText(/handicap · PGN cargado/i)).toBeTruthy()
    expect(screen.getByRole('textbox', { name: 'PGN registrado' })).toHaveValue(source)
    expect(boardProps.mock.lastCall?.[0]).toEqual(expect.objectContaining({ variant: 'handicap' }))
    expect(screen.getByRole('tree', { name: 'Árbol de jugadas' })).toBeTruthy()
    expect(screen.getByRole('treeitem', { name: '1. Kf2, variante' })).toBeTruthy()
    fireEvent.click(screen.getByRole('treeitem', { name: '1. e4' }))
    fireEvent.keyDown(window, { key: 'ArrowDown' })
    expect(screen.getByRole('treeitem', { name: '1. Kf2, variante' })).toHaveAttribute('aria-current', 'step')
    expect(document.activeElement).toBe(screen.getByRole('treeitem', { name: '1. Kf2, variante' }))
  })

  it('creates, promotes and deletes an analysis branch without changing the source game', async () => {
    render(<MemoryRouter initialEntries={['/estudios/analizar?fen=rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR%20w%20KQkq%20-%200%201&pgn=1.%20e4%20e5']}><Provider store={store}><FeedbackProvider><PositionAnalysisPage /></FeedbackProvider></Provider></MemoryRouter>)
    fireEvent.click(await screen.findByRole('treeitem', { name: '1. e4' }))
    const props = boardProps.mock.lastCall?.[0] as Record<string, any>
    await act(async () => { props.onMoveIntent('c7', 'c5') })
    expect(await screen.findByText(/Variante registrada/)).toBeTruthy()
    const c5 = screen.getByRole('treeitem', { name: '1… c5, variante' })
    expect(c5).toHaveAttribute('aria-current', 'step')
    fireEvent.click(screen.getByRole('button', { name: 'Promover' }))
    await waitFor(() => expect((screen.getByRole('textbox', { name: 'PGN registrado' }) as HTMLTextAreaElement).value).toMatch(/1\. e4 c5 \(1\.\.\. e5\)/))

    fireEvent.click(screen.getByRole('button', { name: 'Eliminar' }))
    const confirmation = await screen.findByRole('dialog', { name: '¿Eliminar esta rama?' })
    fireEvent.click(within(confirmation).getByRole('button', { name: 'Eliminar rama' }))
    expect(await screen.findByText(/Rama eliminada/)).toBeTruthy()
    expect(screen.queryByRole('treeitem', { name: /c5/ })).toBeNull()
    expect(screen.getByRole('treeitem', { name: '1. e4' })).toHaveAttribute('aria-current', 'step')
  })

  it('opens branch actions with the context menu and resolves promotion in a centered dialog', async () => {
    const fen = '4k3/P7/8/8/8/8/8/4K3 w - - 0 1'
    render(<MemoryRouter initialEntries={[`/estudios/analizar?fen=${encodeURIComponent(fen)}&pgn=1.%20Kd2%20Kf7`]}><Provider store={store}><FeedbackProvider><PositionAnalysisPage /></FeedbackProvider></Provider></MemoryRouter>)
    const kd2 = await screen.findByRole('treeitem', { name: '1. Kd2' })
    kd2.focus()
    fireEvent.contextMenu(kd2)
    const menu = screen.getByRole('menu', { name: 'Acciones de Kd2' })
    const addVariation = within(menu).getByRole('menuitem', { name: 'Agregar variante' })
    await waitFor(() => expect(addVariation).toHaveFocus())
    fireEvent.keyDown(menu, { key: 'ArrowDown' })
    expect(within(menu).getByRole('menuitem', { name: 'Eliminar rama' })).toHaveFocus()
    fireEvent.keyDown(menu, { key: 'Home' })
    expect(addVariation).toHaveFocus()
    fireEvent.keyDown(menu, { key: 'Escape' })
    await waitFor(() => expect(kd2).toHaveFocus())
    fireEvent.contextMenu(kd2)
    fireEvent.click(within(screen.getByRole('menu', { name: 'Acciones de Kd2' })).getByRole('menuitem', { name: 'Agregar variante' }))
    expect(screen.getByRole('status')).toHaveTextContent('posición inicial')

    const props = boardProps.mock.lastCall?.[0] as Record<string, any>
    act(() => props.onMoveIntent('a7', 'a8'))
    const dialog = await screen.findByRole('dialog', { name: 'Elige la promoción' })
    const firstChoice = within(dialog).getByRole('button', { name: 'Promover a caballo' })
    await waitFor(() => expect(firstChoice).toHaveFocus())
    const cancel = within(dialog).getByRole('button', { name: 'Cancelar' })
    cancel.focus()
    fireEvent.keyDown(dialog, { key: 'Tab' })
    expect(firstChoice).toHaveFocus()
    fireEvent.click(within(dialog).getByRole('button', { name: 'Promover a caballo' }))
    expect(await screen.findByText(/Variante registrada/)).toBeTruthy()
    expect(screen.getByRole('treeitem', { name: /a8=N/ })).toBeTruthy()
  })

  it('keeps the import modal open when official-game detachment is cancelled', async () => {
    render(<MemoryRouter initialEntries={['/estudios/analizar?source=replay']}><Provider store={store}><FeedbackProvider><PositionAnalysisPage /></FeedbackProvider></Provider></MemoryRouter>)
    fireEvent.click(screen.getByRole('button', { name: 'Importar posición' }))
    let importer = await screen.findByRole('dialog', { name: 'Importar posición' })
    fireEvent.change(within(importer).getByRole('textbox', { name: 'Posición FEN' }), { target: { value: '4k3/8/8/8/8/8/4P3/4K3 w - - 0 1' } })
    fireEvent.click(within(importer).getByRole('button', { name: 'Importar FEN' }))
    const confirmation = await screen.findByRole('dialog', { name: 'Crear análisis independiente' })
    fireEvent.click(within(confirmation).getByRole('button', { name: 'Cancelar' }))
    importer = screen.getByRole('dialog', { name: 'Importar posición' })
    expect(within(importer).getByRole('textbox', { name: 'Posición FEN' })).toHaveValue('4k3/8/8/8/8/8/4P3/4K3 w - - 0 1')
  })
})
