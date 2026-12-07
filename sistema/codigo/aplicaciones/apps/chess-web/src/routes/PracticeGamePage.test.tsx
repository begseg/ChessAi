import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter, useLocation } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { PracticeGamePage } from './PracticeGamePage'

const { get } = vi.hoisted(() => ({ get: vi.fn() }))
const board = vi.fn()
const LocationProbe = () => <output data-testid="location">{useLocation().pathname}{useLocation().search}</output>

vi.mock('../infrastructure/http/apiClient', () => ({ apiClient: { get } }))
vi.mock('../features/chess/PracticeChessBoard', () => ({
  PracticeChessBoard: (props: { onAnalyze?: (snapshot: { initialFen: string; fen: string; pgn: string; whitePlayer: { name: string; detail: string }; blackPlayer: { name: string; detail: string } }) => void }) => {
    board(props)
    return <><div>Tablero de bot</div><button type="button" onClick={() => props.onAnalyze?.({ initialFen: 'rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1', fen: 'rnbqkbnr/pppp1ppp/8/4p3/4P3/8/PPPP1PPP/RNBQKBNR w KQkq - 0 2', pgn: '1. e4 e5', whitePlayer: { name: 'Blancas', detail: 'Tú' }, blackPlayer: { name: 'Centinela', detail: 'Bot' } })}>Abrir análisis</button></>
  },
}))

describe('PracticeGamePage', () => {
  beforeEach(() => {
    vi.clearAllMocks()
  })

  it('loads the selected bot and passes its identity and selected time control to the board', async () => {
    get.mockResolvedValueOnce({ data: { id: 'bot-1', name: 'Caballo Curioso', difficulty: 2, rating: 850 } })
    render(<MemoryRouter initialEntries={['/jugar/practica?bot=bot-1&ritmo=3%2B2']}><PracticeGamePage /></MemoryRouter>)

    await screen.findByText('Tablero de bot')
    expect(get).toHaveBeenCalledWith('/bots/bot-1')
    expect(board).toHaveBeenLastCalledWith(expect.objectContaining({
      opponentId: 'bot-1',
      timeControl: '3+2',
      opponent: { name: 'Caballo Curioso', difficulty: 2, rating: 850 },
    }))
  })

  it('does not silently turn an unavailable bot into a free practice', async () => {
    get.mockRejectedValueOnce(new Error('not found'))
    render(<MemoryRouter initialEntries={['/jugar/practica?bot=missing']}><PracticeGamePage /></MemoryRouter>)

    expect(await screen.findByRole('heading', { name: 'El bot ya no está disponible' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Elegir otro bot' })).toBeInTheDocument()
    await waitFor(() => expect(board).not.toHaveBeenCalled())
  })

  it('passes the selected Chess960 variant and its generated Fischer Random position to the board', async () => {
    get.mockResolvedValueOnce({ data: { id: 'bot-960', name: 'Fischer', difficulty: 5, rating: 1500 } })
    render(<MemoryRouter initialEntries={['/jugar/practica?bot=bot-960&variante=chess960&960=518']}><PracticeGamePage /></MemoryRouter>)

    await screen.findByText('Tablero de bot')
    expect(board).toHaveBeenLastCalledWith(expect.objectContaining({ variant: 'chess960', initialFen: expect.stringContaining(' w KQkq - 0 1') }))
  })

  it('opens the shared analysis workspace with the complete bot game and return route', async () => {
    get.mockResolvedValue({ data: { id: 'bot-1', name: 'Centinela', difficulty: 1, rating: 0 } })
    render(<MemoryRouter initialEntries={['/jugar/practica?bot=bot-1&ritmo=10%2B0']}><PracticeGamePage /><LocationProbe /></MemoryRouter>)

    await screen.findByText('Tablero de bot')
    fireEvent.click(screen.getByRole('button', { name: 'Abrir análisis' }))

    await waitFor(() => expect(screen.getByTestId('location')).toHaveTextContent('/estudios/analizar?'))
    const location = screen.getByTestId('location').textContent ?? ''
    const params = new URL(location, 'https://chessface.local').searchParams
    expect(params.get('source')).toBe('practice')
    expect(params.get('returnTo')).toBe('/jugar/practica?bot=bot-1&ritmo=10%2B0')
    expect(params.get('pgn')).toBe('1. e4 e5')
    expect(params.get('ply')).toBe('2')
  })
})
