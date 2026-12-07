import { act, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { Chess } from 'chess.js'
import { Provider } from 'react-redux'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { store } from '../../app/store'
import { sessionExpired, sessionPreferencesUpdated } from '../auth/authSlice'
import { defaultUserPreferences } from '../auth/preferences'
import { PracticeChessBoard } from './PracticeChessBoard'
import { validateChessMove } from './chessApi'
import { FeedbackProvider } from '../../components/FeedbackDialog'

vi.mock('./chessApi', () => ({ validateChessMove: vi.fn() }))

const { playChessBoardSound, prepareChessBoardSound } = vi.hoisted(() => ({ playChessBoardSound: vi.fn(), prepareChessBoardSound: vi.fn() }))
vi.mock('./chessBoardSound', () => ({ playChessBoardSound, prepareChessBoardSound }))

const { stockfishAnalyze, stockfishBotMove } = vi.hoisted(() => ({ stockfishAnalyze: vi.fn(), stockfishBotMove: vi.fn() }))
vi.mock('./stockfishEngine', () => ({ StockfishEngine: class { analyze = stockfishAnalyze; getBotMove = stockfishBotMove; dispose = vi.fn() } }))
vi.mock('./ClassroomAnalysisPanel', () => ({
  ClassroomAnalysisPanel: ({ fen }: { fen: string }) => <output data-testid="inline-practice-analysis">{fen}</output>,
}))

const mockedValidateMove = vi.mocked(validateChessMove)
const renderBoard = (board: React.ReactNode) => render(<Provider store={store}><FeedbackProvider>{board}</FeedbackProvider></Provider>)

describe('PracticeChessBoard', () => {
  beforeEach(() => {
    window.localStorage.clear()
    stockfishAnalyze.mockReset()
    stockfishBotMove.mockReset()
    stockfishBotMove.mockResolvedValue({ from: 'g8', to: 'f6' })
    mockedValidateMove.mockReset()
    playChessBoardSound.mockReset()
    prepareChessBoardSound.mockReset()
    mockedValidateMove.mockImplementation(async ({ fen, from, to, promotion }) => {
      const game = new Chess(fen)
      const move = game.move({ from, to, promotion })
      const fenParts = game.fen().split(' ')
      if (from === 'e2' && to === 'e4') fenParts[3] = 'e3'
      return { san: move.san, fenAfter: fenParts.join(' '), pgnAfter: game.pgn(), isGameOver: game.isGameOver(), result: null }
    })
  })

  afterEach(() => {
    window.localStorage.removeItem('chessface.practice.standard.v1')
    window.localStorage.removeItem('chessface.practice.bot.bot-42.3+2.v1')
    window.localStorage.removeItem('chessface.practice.bot.bot-finished.10+0.v1')
    window.localStorage.removeItem('chessface.practice.bot.bot-fresh.10+0.v1')
    window.localStorage.removeItem('chessface.practice.bot.bot-quit.10+0.v1')
    store.dispatch(sessionPreferencesUpdated(defaultUserPreferences()))
    store.dispatch(sessionExpired())
  })

  it('accepts a server-validated move and exposes the resulting position', async () => {
    renderBoard(<PracticeChessBoard />)

    expect(screen.getByRole('tab', { name: 'Jugadas', selected: true })).toBeInTheDocument()

    fireEvent.click(screen.getByRole('gridcell', { name: 'Peón blanco en e2' }))
    fireEvent.click(screen.getByRole('gridcell', { name: 'Casilla e4' }))

    expect(await screen.findByRole('gridcell', { name: 'Peón blanco en e4' })).toBeInTheDocument()
    expect(screen.getByText('e4')).toBeInTheDocument()
    expect(screen.getByText(/Negras juegan/)).toBeInTheDocument()
    expect(mockedValidateMove).toHaveBeenCalledWith(expect.objectContaining({ from: 'e2', to: 'e4' }))
    expect(playChessBoardSound).toHaveBeenCalledWith('move')
    expect(prepareChessBoardSound).toHaveBeenCalledTimes(1)
  })

  it('renders the legacy-specific hill and three-check objectives in practice', () => {
    const hill = renderBoard(<PracticeChessBoard variant="kingofthehill" />)
    expect(screen.getByLabelText('Objetivo rey de la colina')).toHaveTextContent('d4, e4, d5 o e5')
    hill.unmount()

    renderBoard(<PracticeChessBoard variant="threecheck" />)
    expect(screen.getByLabelText('Contador de tres jaques')).toHaveTextContent('Blancas: 0/3')
    expect(screen.getByLabelText('Contador de tres jaques')).toHaveTextContent('Negras: 0/3')
  })

  it('applies the blind and ghost visual modes without changing orthodox move validation', () => {
    const blind = renderBoard(<PracticeChessBoard variant="blind" />)
    expect(document.querySelector('.practice-variant-blind')).toBeInTheDocument()
    blind.unmount()

    renderBoard(<PracticeChessBoard variant="ghost" />)
    expect(document.querySelector('.practice-variant-ghost')).toBeInTheDocument()
  })

  it('replays the local move history without mutating it', async () => {
    renderBoard(<PracticeChessBoard />)
    fireEvent.click(screen.getByRole('gridcell', { name: 'Peón blanco en e2' }))
    fireEvent.click(screen.getByRole('gridcell', { name: 'Casilla e4' }))
    await screen.findByRole('gridcell', { name: 'Peón blanco en e4' })

    fireEvent.click(screen.getByRole('button', { name: 'Ir al inicio' }))
    expect(screen.getByRole('gridcell', { name: 'Peón blanco en e2' })).toBeInTheDocument()
    expect(screen.getByText(/Revisando jugada 0\/1/)).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Ir al final' }))
    expect(screen.getByRole('gridcell', { name: 'Peón blanco en e4' })).toBeInTheDocument()
  })

  it('uses the legacy F and arrow shortcuts in practice and bot boards', async () => {
    renderBoard(<PracticeChessBoard />)
    const board = screen.getByRole('grid', { name: 'Tablero de ajedrez' })
    expect(board.querySelector('[role="gridcell"]')).toHaveAttribute('data-square', 'a8')

    fireEvent.keyDown(document, { key: 'f', shiftKey: false, ctrlKey: false, altKey: false, metaKey: false })
    expect(board.querySelector('[role="gridcell"]')).toHaveAttribute('data-square', 'h1')

    fireEvent.click(screen.getByRole('gridcell', { name: 'Peón blanco en e2' }))
    fireEvent.click(screen.getByRole('gridcell', { name: 'Casilla e4' }))
    await waitFor(() => expect(mockedValidateMove).toHaveBeenCalledTimes(1))
    await waitFor(() => expect(screen.getByRole('button', { name: 'Ver jugada anterior' })).toBeEnabled())
    expect(screen.getByRole('gridcell', { name: 'Peón blanco en e4' })).toBeInTheDocument()

    fireEvent.keyDown(document, { key: 'ArrowLeft' })
    await waitFor(() => expect(screen.getByRole('gridcell', { name: 'Peón blanco en e2' })).toBeInTheDocument())
    fireEvent.keyDown(document, { key: 'ArrowRight' })
    await waitFor(() => expect(screen.getByRole('gridcell', { name: 'Peón blanco en e4' })).toBeInTheDocument())
  })

  it('projects FEN, PGN and analysis for the selected historical ply rather than the final position', async () => {
    renderBoard(<PracticeChessBoard initialPgn="1. e4 e5" />)

    fireEvent.click(screen.getByRole('button', { name: 'Ir al inicio' }))
    fireEvent.click(screen.getByRole('tab', { name: 'Información' }))
    fireEvent.click(screen.getByText('Datos de la posición'))
    expect(screen.getByDisplayValue('rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1')).toBeInTheDocument()

    fireEvent.click(screen.getByRole('tab', { name: 'Análisis' }))
    expect(screen.getByTestId('inline-practice-analysis')).toHaveTextContent('rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1')
    expect(screen.getByRole('region', { name: 'Posiciones de la partida' })).toBeInTheDocument()

    fireEvent.click(screen.getByRole('tab', { name: 'Jugadas' }))
    fireEvent.click(screen.getByRole('button', { name: 'Ir al final' }))
    fireEvent.click(screen.getByRole('tab', { name: 'Información' }))
    expect(screen.getByDisplayValue(/e4\s+e5/)).toBeInTheDocument()
  })

  it('shows configured bot artwork and keeps the selected move visible while navigating', async () => {
    const scrollIntoView = vi.fn()
    Object.defineProperty(HTMLElement.prototype, 'scrollIntoView', { configurable: true, value: scrollIntoView })
    renderBoard(<PracticeChessBoard initialPgn="1. e4 e5" opponent={{ name: 'Centinela', difficulty: 1, rating: 1200, imageUrl: '/assets/chess/bots/centinela.png' }} />)

    expect(document.querySelector('.practice-avatar img')).toHaveAttribute('src', '/assets/chess/bots/centinela.png')
    await waitFor(() => expect(scrollIntoView).toHaveBeenCalledWith({ block: 'nearest', behavior: 'smooth' }))
    fireEvent.click(screen.getByRole('button', { name: 'Ir al inicio' }))
    expect(screen.getByText(/Revisando jugada 0\/2/)).toBeInTheDocument()
  })

  it('restores a finished bot practice with its complete history in analysis mode', () => {
    renderBoard(<PracticeChessBoard analysisMode initialFen="rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1" initialPgn="1. e4 e5 2. Nf3 Nc6" analysisPlayers={{ white: { name: 'Begseg', detail: 'Tú' }, black: { name: 'Centinela', detail: 'Bot · dificultad 1' } }} />)

    fireEvent.click(screen.getByRole('tab', { name: 'Jugadas' }))
    expect(screen.getByText('e4')).toBeInTheDocument()
    expect(screen.getByText('Nc6')).toBeInTheDocument()
    expect(screen.getByRole('gridcell', { name: 'Caballo negro en c6' })).toBeInTheDocument()
    fireEvent.click(screen.getByRole('tab', { name: 'Análisis' }))
    expect(screen.getByRole('heading', { name: 'Análisis' })).toBeInTheDocument()
    expect(screen.getByText('Posiciones de la partida')).toBeInTheDocument()
    expect(screen.getByText('Begseg')).toBeInTheDocument()
    expect(screen.getByText('Centinela')).toBeInTheDocument()
  })

  it('follows legacy annulment before the first move rather than silently resetting', () => {
    const onReturn = vi.fn()
    const onPlay = vi.fn()
    const onAnalyze = vi.fn()
    renderBoard(<PracticeChessBoard onReturn={onReturn} onPlay={onPlay} onAnalyze={onAnalyze} />)

    fireEvent.click(screen.getByRole('button', { name: 'Anular' }))
    expect(screen.getByRole('alertdialog', { name: '¿Seguro que deseas suspender la partida?' })).toHaveClass('is-game-confirmation')
    expect(screen.getByRole('gridcell', { name: 'Peón blanco en e2' })).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Confirmar anulación' }))
    expect(screen.getByRole('alertdialog', { name: 'Partida anulada' })).toHaveClass('is-game-result')
    expect(screen.getByRole('gridcell', { name: 'Peón blanco en e2' })).toBeDisabled()
    expect(screen.getByText(/No se generó resultado competitivo/)).toBeInTheDocument()

    const resultDialog = screen.getByRole('alertdialog', { name: 'Partida anulada' })
    fireEvent.click(within(resultDialog).getByRole('button', { name: 'Analizar' }))
    expect(screen.queryByRole('alertdialog', { name: 'Partida anulada' })).not.toBeInTheDocument()
    expect(screen.getByRole('tab', { name: 'Análisis', selected: true })).toBeInTheDocument()
    expect(screen.getByRole('gridcell', { name: 'Peón blanco en e2' })).toBeDisabled()
    fireEvent.click(screen.getByRole('button', { name: 'Abrir análisis completo de la partida' }))
    expect(onAnalyze).toHaveBeenCalledWith(expect.objectContaining({ fen: expect.stringContaining('rnbqkbnr/pppppppp') }))
  })

  it('changes Anular to Abandonar after the first move and keeps the final position', async () => {
    renderBoard(<PracticeChessBoard />)
    fireEvent.click(screen.getByRole('gridcell', { name: 'Peón blanco en e2' }))
    fireEvent.click(screen.getByRole('gridcell', { name: 'Casilla e4' }))
    await screen.findByRole('gridcell', { name: 'Peón blanco en e4' })

    fireEvent.click(screen.getByRole('button', { name: 'Abandonar' }))
    expect(screen.getByRole('alertdialog', { name: '¿Seguro que quieres rendirte?' })).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Confirmar abandono' }))

    expect(screen.getByRole('alertdialog', { name: 'Práctica abandonada' })).toBeInTheDocument()
    expect(screen.getByRole('gridcell', { name: 'Peón blanco en e4' })).toBeDisabled()
    expect(screen.getByText(/práctica terminó por abandono/i)).toBeInTheDocument()

    fireEvent.click(screen.getByRole('button', { name: 'Cerrar resultado y revisar la práctica' }))
    expect(screen.queryByRole('alertdialog', { name: 'Práctica abandonada' })).not.toBeInTheDocument()
    expect(screen.getByRole('gridcell', { name: 'Peón blanco en e4' })).toBeDisabled()
    expect(screen.getByRole('tab', { name: 'Jugadas', selected: true })).toBeInTheDocument()
  })

  it('starts a new local practice from the outcome dialog', async () => {
    renderBoard(<PracticeChessBoard />)
    fireEvent.click(screen.getByRole('gridcell', { name: 'Peón blanco en e2' }))
    fireEvent.click(screen.getByRole('gridcell', { name: 'Casilla e4' }))
    await screen.findByRole('gridcell', { name: 'Peón blanco en e4' })
    fireEvent.click(screen.getByRole('button', { name: 'Abandonar' }))
    fireEvent.click(screen.getByRole('button', { name: 'Confirmar abandono' }))

    fireEvent.click(screen.getByRole('button', { name: 'Nueva práctica' }))
    expect(screen.queryByRole('alertdialog', { name: 'Práctica abandonada' })).not.toBeInTheDocument()
    expect(screen.getByRole('gridcell', { name: 'Peón blanco en e2' })).toBeInTheDocument()
    expect(screen.getByRole('gridcell', { name: 'Casilla e4' })).toBeInTheDocument()
  })

  it('restores an unfinished standard practice after remounting the board', async () => {
    const first = renderBoard(<PracticeChessBoard />)
    fireEvent.click(screen.getByRole('gridcell', { name: 'Peón blanco en e2' }))
    fireEvent.click(screen.getByRole('gridcell', { name: 'Casilla e4' }))
    await screen.findByRole('gridcell', { name: 'Peón blanco en e4' })
    await waitFor(() => expect(window.localStorage.getItem('chessface.practice.standard.v1')).toContain('e4'))
    first.unmount()

    renderBoard(<PracticeChessBoard />)
    expect(screen.getByRole('gridcell', { name: 'Peón blanco en e4' })).toBeInTheDocument()
    expect(screen.getByText('e4')).toBeInTheDocument()
  })

  it('reports and locks a terminal checkmate position', () => {
    renderBoard(<PracticeChessBoard initialFen="7k/6Q1/6K1/8/8/8/8/8 b - - 0 1" />)

    expect(screen.getByText(/Jaque mate\. Ganan blancas\./)).toBeInTheDocument()
    expect(screen.getByRole('gridcell', { name: /Rey negro en h8/ })).toBeDisabled()
  })

  it('explains when a player attempts to move an opponent piece on the active turn', () => {
    renderBoard(<PracticeChessBoard />)
    fireEvent.click(screen.getByRole('gridcell', { name: 'Peón negro en e7' }))
    expect(screen.getByRole('alertdialog')).toHaveTextContent('No es el turno de esa pieza')
    expect(screen.getByRole('alertdialog')).toHaveTextContent('Juegan blancas')
  })

  it('opens the complete legacy-compatible board configuration from Jugadas', () => {
    renderBoard(<PracticeChessBoard />)
    fireEvent.click(screen.getByRole('tab', { name: 'Información' }))
    fireEvent.click(screen.getByRole('button', { name: 'Configurar tablero' }))
    const dialog = screen.getByRole('dialog', { name: 'Tablero' })
    expect(dialog).toBeInTheDocument()
    expect(screen.getByLabelText('Piezas')).toBeInTheDocument()
    expect(screen.getByLabelText('Tema de tablero')).toBeInTheDocument()
    expect(screen.getByLabelText('Tamaño de piezas')).toBeInTheDocument()
    expect(screen.getByLabelText('Promocionar autodama')).toBeInTheDocument()
  })

  it('replies with the selected practice bot after a validated player move', async () => {
    renderBoard(<PracticeChessBoard opponent={{ name: 'Caballo Curioso', difficulty: 2, rating: 850 }} />)

    fireEvent.click(screen.getByRole('gridcell', { name: 'Peón blanco en e2' }))
    fireEvent.click(screen.getByRole('gridcell', { name: 'Casilla e4' }))

    await waitFor(() => expect(mockedValidateMove).toHaveBeenCalledTimes(2))
    expect(screen.getByText('Caballo Curioso')).toBeInTheDocument()
    expect(screen.getByText(/Bot · dificultad 2 · Elo 850 · 10 \+ 0/)).toBeInTheDocument()
    expect(screen.getByRole('status', { name: 'Reloj del bot' })).toHaveTextContent('10:00')
    expect(screen.getByText(/Blancas juegan|Negras juegan/)).toBeInTheDocument()
  })

  it('releases validation while the bot thinks and executes a queued drag premove', async () => {
    let resolveFirstBotMove!: (move: { from: string; to: string }) => void
    let resolveSecondBotMove!: (move: { from: string; to: string }) => void
    stockfishBotMove
      .mockImplementationOnce(() => new Promise((resolve) => { resolveFirstBotMove = resolve }))
      .mockImplementationOnce(() => new Promise((resolve) => { resolveSecondBotMove = resolve }))
    renderBoard(<PracticeChessBoard opponent={{ name: 'Caballo Curioso', difficulty: 2, rating: 850 }} />)

    fireEvent.click(screen.getByRole('gridcell', { name: 'Peón blanco en e2' }))
    fireEvent.click(screen.getByRole('gridcell', { name: 'Casilla e4' }))

    await screen.findByRole('gridcell', { name: 'Peón blanco en e4' })
    expect(await screen.findByText('El bot está pensando. Puedes preparar un premove.')).toBeInTheDocument()
    expect(screen.queryByText('Validando jugada…')).not.toBeInTheDocument()

    const source = screen.getByRole('gridcell', { name: 'Caballo blanco en g1' })
    const target = screen.getByRole('gridcell', { name: 'Casilla f3' })
    const original = document.elementFromPoint
    Object.defineProperty(document, 'elementFromPoint', { configurable: true, value: () => target })
    fireEvent.pointerDown(source, { pointerType: 'mouse', pointerId: 22, button: 0, clientX: 20, clientY: 20 })
    fireEvent.pointerMove(source, { pointerType: 'mouse', pointerId: 22, buttons: 1, clientX: 40, clientY: 40 })
    fireEvent.pointerUp(source, { pointerType: 'mouse', pointerId: 22, button: 0, clientX: 40, clientY: 40 })
    fireEvent.click(source)
    Object.defineProperty(document, 'elementFromPoint', { configurable: true, value: original })

    expect(screen.getByRole('gridcell', { name: 'Caballo blanco en g1' })).toHaveClass('premove-origin')
    expect(screen.getByRole('gridcell', { name: 'Casilla f3' })).toHaveClass('premove-target')
    expect(screen.getByText('El bot está pensando. Premove en cola.')).toBeInTheDocument()

    await act(async () => { resolveFirstBotMove({ from: 'g8', to: 'f6' }) })
    expect(await screen.findByRole('gridcell', { name: 'Caballo blanco en f3' })).toBeInTheDocument()
    expect(mockedValidateMove).toHaveBeenCalledWith(expect.objectContaining({ from: 'g1', to: 'f3' }))

    await act(async () => { resolveSecondBotMove({ from: 'b8', to: 'c6' }) })
    expect(await screen.findByRole('gridcell', { name: 'Caballo negro en c6' })).toBeInTheDocument()
  })

  it('keeps the position and exposes a retry when the bot engine is temporarily unavailable', async () => {
    stockfishBotMove.mockRejectedValueOnce(new Error('worker unavailable'))
    renderBoard(<PracticeChessBoard opponent={{ name: 'Caballo Curioso', difficulty: 2, rating: 850 }} />)

    fireEvent.click(screen.getByRole('gridcell', { name: 'Peón blanco en e2' }))
    fireEvent.click(screen.getByRole('gridcell', { name: 'Casilla e4' }))

    expect(await screen.findByRole('alertdialog')).toHaveTextContent('Stockfish no está disponible')
    fireEvent.click(screen.getByRole('button', { name: 'Aceptar' }))
    expect(screen.getByText('e4')).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Reintentar jugada del bot' }))

    await waitFor(() => expect(mockedValidateMove).toHaveBeenCalledTimes(2))
    expect(screen.getByText('Nf6')).toBeInTheDocument()
  })

  it('keeps a bot game separate from free practice and restores it for the same bot and time control', async () => {
    const first = renderBoard(<PracticeChessBoard opponentId="bot-42" timeControl="3+2" opponent={{ name: 'Caballo Curioso', difficulty: 2, rating: 850 }} />)
    fireEvent.click(screen.getByRole('gridcell', { name: 'Peón blanco en e2' }))
    fireEvent.click(screen.getByRole('gridcell', { name: 'Casilla e4' }))
    await waitFor(() => expect(mockedValidateMove).toHaveBeenCalledTimes(2))
    await waitFor(() => expect(window.localStorage.getItem('chessface.practice.bot.bot-42.3+2.v1')).toContain('e4'))
    first.unmount()

    renderBoard(<PracticeChessBoard opponentId="bot-42" timeControl="3+2" opponent={{ name: 'Caballo Curioso', difficulty: 2, rating: 850 }} />)
    expect(screen.getByText('e4')).toBeInTheDocument()
    expect(screen.getByText('Nf6')).toBeInTheDocument()
    expect(screen.getByRole('status', { name: 'Tu reloj' })).toHaveTextContent('03:02')
  })

  it('does not revive a completed bot game when the same bot is selected again', () => {
    const storageKey = 'chessface.practice.bot.bot-finished.10+0.v1'
    window.localStorage.setItem(storageKey, JSON.stringify({ pgn: '1. f3 e5 2. g4 Qh4#', whiteSeconds: 311, blackSeconds: 329 }))

    renderBoard(<PracticeChessBoard opponentId="bot-finished" timeControl="10+0" opponent={{ name: 'Centinela', difficulty: 1, rating: 0 }} />)

    expect(screen.getByRole('gridcell', { name: 'Peón blanco en e2' })).toBeInTheDocument()
    expect(screen.queryByText(/Jaque mate\. Ganan negras/)).not.toBeInTheDocument()
    expect(window.localStorage.getItem(storageKey)).not.toContain('Qh4')
  })

  it('starts fresh when the caller explicitly requests a new bot practice', () => {
    window.localStorage.setItem('chessface.practice.bot.bot-fresh.10+0.v1', JSON.stringify({ pgn: '1. e4 e5', whiteSeconds: 590, blackSeconds: 599 }))

    renderBoard(<PracticeChessBoard startFresh opponentId="bot-fresh" timeControl="10+0" opponent={{ name: 'Centinela', difficulty: 1, rating: 0 }} />)

    expect(screen.getByRole('gridcell', { name: 'Peón blanco en e2' })).toBeInTheDocument()
    expect(screen.queryByText('e4')).not.toBeInTheDocument()
  })

  it('does not restore an abandoned bot game when the same bot starts another match', async () => {
    const storageKey = 'chessface.practice.bot.bot-quit.10+0.v1'
    const first = renderBoard(<PracticeChessBoard opponentId="bot-quit" timeControl="10+0" opponent={{ name: 'Centinela', difficulty: 1, rating: 0 }} />)

    fireEvent.click(screen.getByRole('gridcell', { name: 'Peón blanco en e2' }))
    fireEvent.click(screen.getByRole('gridcell', { name: 'Casilla e4' }))
    await waitFor(() => expect(window.localStorage.getItem(storageKey)).toContain('e4'))
    fireEvent.click(screen.getByRole('button', { name: 'Abandonar' }))
    fireEvent.click(screen.getByRole('button', { name: 'Confirmar abandono' }))

    await waitFor(() => expect(window.localStorage.getItem(storageKey)).toBeNull())
    first.unmount()

    renderBoard(<PracticeChessBoard opponentId="bot-quit" timeControl="10+0" opponent={{ name: 'Centinela', difficulty: 1, rating: 0 }} />)
    expect(screen.getByRole('gridcell', { name: 'Peón blanco en e2' })).toBeInTheDocument()
    expect(screen.queryByText('e4')).not.toBeInTheDocument()
  })

  it('does not move a piece to an illegal square', () => {
    renderBoard(<PracticeChessBoard />)

    fireEvent.click(screen.getByRole('gridcell', { name: 'Peón blanco en e2' }))
    fireEvent.click(screen.getByRole('gridcell', { name: 'Casilla e5' }))

    expect(screen.getByRole('gridcell', { name: 'Peón blanco en e2' })).toBeInTheDocument()
    expect(mockedValidateMove).not.toHaveBeenCalled()
  })

  it('ignores a free click on an empty square and still explains an illegal destination', () => {
    renderBoard(<PracticeChessBoard />)

    fireEvent.click(screen.getByRole('gridcell', { name: 'Casilla e4' }))
    expect(screen.queryByRole('alertdialog')).not.toBeInTheDocument()

    fireEvent.click(screen.getByRole('gridcell', { name: 'Peón blanco en e2' }))
    fireEvent.click(screen.getByRole('gridcell', { name: 'Casilla e5' }))
    expect(screen.getByRole('alertdialog')).toHaveTextContent('Movimiento no válido')
    expect(mockedValidateMove).not.toHaveBeenCalled()
  })

  it('keeps the position unchanged when server validation fails', async () => {
    mockedValidateMove.mockRejectedValueOnce(new Error('offline'))
    renderBoard(<PracticeChessBoard />)

    fireEvent.click(screen.getByRole('gridcell', { name: 'Peón blanco en e2' }))
    fireEvent.click(screen.getByRole('gridcell', { name: 'Casilla e4' }))

    const dialog = await screen.findByRole('alertdialog')
    expect(dialog).toHaveTextContent('No se pudo validar la jugada')
    expect(dialog).toHaveTextContent('La posición no cambió. Inténtalo nuevamente.')
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
    expect(screen.getByRole('gridcell', { name: 'Peón blanco en e2' })).toBeInTheDocument()
  })

  it('asks which piece to promote instead of automatically choosing a queen', async () => {
    renderBoard(<PracticeChessBoard initialFen="8/P7/8/8/8/8/8/k6K w - - 0 1" />)

    fireEvent.click(screen.getByRole('gridcell', { name: 'Peón blanco en a7' }))
    fireEvent.click(screen.getByRole('gridcell', { name: 'Casilla a8' }))
    expect(screen.getByRole('dialog', { name: 'Seleccionar pieza' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Promocionar a Dama' })).toHaveClass('is-default')
    expect(screen.getByRole('button', { name: 'Promocionar a Dama' }).querySelector('img.chess-promotion-piece-image')).toHaveAttribute('src', '/assets/chess/pieces/classic/white/Queen/Queen.png')
    expect(mockedValidateMove).not.toHaveBeenCalled()

    fireEvent.click(screen.getByRole('button', { name: 'Promocionar a Torre' }))
    await waitFor(() => expect(mockedValidateMove).toHaveBeenCalledWith(expect.objectContaining({ from: 'a7', to: 'a8', promotion: 'r' })))
  })

  it('uses the configured automatic queen promotion', async () => {
    store.dispatch(sessionPreferencesUpdated({ ...defaultUserPreferences(), autoQueenPromotion: true }))
    renderBoard(<PracticeChessBoard initialFen="4k3/P7/8/8/8/8/8/4K3 w - - 0 1" />)

    fireEvent.click(screen.getByRole('gridcell', { name: 'Peón blanco en a7' }))
    fireEvent.click(screen.getByRole('gridcell', { name: 'Casilla a8' }))

    await waitFor(() => expect(mockedValidateMove).toHaveBeenCalledWith(expect.objectContaining({ from: 'a7', to: 'a8', promotion: 'q' })))
    expect(screen.queryByRole('dialog', { name: 'Seleccionar pieza' })).not.toBeInTheDocument()
  })

  it('applies a legal drag-and-drop move through the same server validation path', async () => {
    renderBoard(<PracticeChessBoard />)
    const source = screen.getByRole('gridcell', { name: 'Peón blanco en e2' })
    const target = screen.getByRole('gridcell', { name: 'Casilla e4' })
    const original = document.elementFromPoint
    Object.defineProperty(document, 'elementFromPoint', { configurable: true, value: () => target })
    fireEvent.pointerDown(source, { pointerType: 'mouse', pointerId: 8, button: 0, clientX: 20, clientY: 20 })
    fireEvent.pointerMove(source, { pointerType: 'mouse', pointerId: 8, buttons: 1, clientX: 40, clientY: 40 })
    fireEvent.pointerUp(source, { pointerType: 'mouse', pointerId: 8, button: 0, clientX: 40, clientY: 40 })
    fireEvent.click(source)
    Object.defineProperty(document, 'elementFromPoint', { configurable: true, value: original })

    expect(await screen.findByRole('gridcell', { name: 'Peón blanco en e4' })).toBeInTheDocument()
    expect(mockedValidateMove).toHaveBeenCalledWith(expect.objectContaining({ from: 'e2', to: 'e4' }))
  })

  it('shows the complete shared analysis workspace without requiring a session', () => {
    renderBoard(<PracticeChessBoard />)

    fireEvent.click(screen.getByRole('tab', { name: 'Análisis' }))
    expect(screen.getByRole('heading', { name: 'Análisis' })).toBeInTheDocument()
    expect(screen.getByTestId('inline-practice-analysis')).toHaveTextContent('rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1')
    expect(screen.getByText('Posiciones de la partida')).toBeInTheDocument()
    expect(screen.getByText('Posición 0/0')).toBeInTheDocument()
  })
})
