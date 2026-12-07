import { render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter, Route, Routes, useNavigate } from 'react-router-dom'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { TournamentSpectatorPage } from './TournamentSpectatorPage'

const { connection, feedback, get } = vi.hoisted(() => ({
  connection: {
    on: vi.fn(),
    off: vi.fn(),
    onreconnected: vi.fn(),
    invoke: vi.fn().mockResolvedValue(undefined),
    start: vi.fn().mockResolvedValue(undefined),
    stop: vi.fn().mockResolvedValue(undefined),
  },
  feedback: { error: vi.fn() },
  get: vi.fn(),
}))

vi.mock('@microsoft/signalr', () => ({
  HubConnectionBuilder: class {
    withUrl() { return this }
    withAutomaticReconnect() { return this }
    configureLogging() { return this }
    build() { return connection }
  },
  LogLevel: { Warning: 2 },
}))

vi.mock('../components/FeedbackDialog', () => ({
  useFeedback: () => feedback,
}))
vi.mock('../features/chess/ClassroomChessBoard', () => ({
  ClassroomChessBoard: ({ revision, showSidePanel, blackPlayerName, whitePlayerName, blackPlayerDetail, whitePlayerDetail }: { revision: number; showSidePanel?: boolean; blackPlayerName?: string; whitePlayerName?: string; blackPlayerDetail?: string; whitePlayerDetail?: string }) => <div data-testid="spectator-board">Revisión {revision} · panel={String(showSidePanel)} · {blackPlayerName} ({blackPlayerDetail}) / {whitePlayerName} ({whitePlayerDetail})</div>,
}))
vi.mock('../infrastructure/http/apiClient', () => ({ apiClient: { get } }))

const tournamentId = 'tournament-1'
const gameId = 'game-1'
const initialGame = {
  id: gameId,
  whiteName: 'Blancas',
  blackName: 'Negras',
  variant: 'Standard',
  timeControl: '5+0',
  status: 'Active',
  initialFen: 'rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1',
  currentFen: 'rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq - 0 1',
  pgn: '1. e4',
  expectedPly: 1,
  revision: 1,
  whiteTimeMs: 300_000,
  blackTimeMs: 298_000,
  moves: [{ ply: 1, san: 'e4', fenAfter: 'rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq - 0 1' }],
}

function deferred<T>() {
  let resolve!: (value: T) => void
  let reject!: (reason?: unknown) => void
  const promise = new Promise<T>((resolvePromise, rejectPromise) => { resolve = resolvePromise; reject = rejectPromise })
  return { promise, resolve, reject }
}

function RouteSwitch() {
  const navigate = useNavigate()
  return <><button type="button" onClick={() => navigate(`/torneos/${tournamentId}/partidas/game-2`)}>Cambiar partida</button><TournamentSpectatorPage /></>
}

afterEach(() => {
  get.mockReset()
  connection.on.mockClear()
  connection.off.mockClear()
  connection.onreconnected.mockClear()
  connection.invoke.mockClear()
  connection.start.mockClear()
  connection.stop.mockClear()
})

describe('TournamentSpectatorPage', () => {
  it('joins only its public tournament game and applies a newer persisted realtime snapshot', async () => {
    const updatedGame = { ...initialGame, revision: 2, expectedPly: 2, pgn: '1. e4 e5', currentFen: 'rnbqkbnr/pppp1ppp/8/4p3/4P3/8/PPPP1PPP/RNBQKBNR w KQkq - 0 2', moves: [...initialGame.moves, { ply: 2, san: 'e5', fenAfter: 'rnbqkbnr/pppp1ppp/8/4p3/4P3/8/PPPP1PPP/RNBQKBNR w KQkq - 0 2' }] }
    get.mockResolvedValueOnce({ data: initialGame }).mockResolvedValue({ data: updatedGame })

    render(<MemoryRouter initialEntries={[`/torneos/${tournamentId}/partidas/${gameId}`]}><Routes><Route path="/torneos/:tournamentId/partidas/:gameId" element={<TournamentSpectatorPage />} /></Routes></MemoryRouter>)

    await waitFor(() => expect(get).toHaveBeenCalledWith(`/public/tournaments/${tournamentId}/games/${gameId}`))
    await waitFor(() => expect(connection.invoke).toHaveBeenCalledWith('JoinSpectatorGame', tournamentId, gameId))
    expect(screen.getByText('Jugada 1/1')).toBeTruthy()

    const onGameChanged = connection.on.mock.calls.find(([name]) => name === 'tournament.game_changed')?.[1] as ((event: unknown) => void)
    expect(onGameChanged).toBeTypeOf('function')
    onGameChanged({
      eventName: 'tournament.game_changed', version: 1, eventId: 'event-2', occurredAtUtc: '2026-11-03T15:00:00Z',
      payload: { gameId, revision: 2 },
    })

    await waitFor(() => expect(screen.getByText('Jugada 2/2')).toBeTruthy())
    expect(screen.getByText('e5')).toBeTruthy()

    onGameChanged({
      eventName: 'tournament.game_changed', version: 1, eventId: 'event-2', occurredAtUtc: '2026-11-03T15:00:00Z',
      payload: { gameId, revision: 2 },
    })
    await Promise.resolve()
    expect(get.mock.calls.filter(([path]) => path === `/public/tournaments/${tournamentId}/games/${gameId}`)).toHaveLength(2)

    onGameChanged({
      eventName: 'tournament.game_changed', version: 1, eventId: 'event-stale', occurredAtUtc: '2026-11-03T15:00:01Z',
      payload: { gameId, revision: 1 },
    })
    expect(screen.getByText('Jugada 2/2')).toBeTruthy()

    const onReconnected = connection.onreconnected.mock.calls[0][0] as () => void
    onReconnected()
    await waitFor(() => expect(connection.invoke).toHaveBeenCalledTimes(2))
    await waitFor(() => expect(get.mock.calls.filter(([path]) => path === `/public/tournaments/${tournamentId}/games/${gameId}`)).toHaveLength(3))
  })

  it('clears the prior game and ignores its delayed snapshot after navigation', async () => {
    const first = deferred<{ data: typeof initialGame }>()
    const secondGame = { ...initialGame, id: 'game-2', whiteName: 'Otras blancas', blackName: 'Otras negras', moves: [], expectedPly: 0, revision: 1, pgn: '' }
    const second = deferred<{ data: typeof secondGame }>()
    get.mockImplementation((path: string) => path.endsWith('/game-1') ? first.promise : second.promise)

    render(<MemoryRouter initialEntries={[`/torneos/${tournamentId}/partidas/${gameId}`]}><Routes><Route path="/torneos/:tournamentId/partidas/:gameId" element={<RouteSwitch />} /></Routes></MemoryRouter>)
    await waitFor(() => expect(get).toHaveBeenCalledWith(`/public/tournaments/${tournamentId}/games/${gameId}`))
    first.resolve({ data: initialGame })
    await waitFor(() => expect(screen.getByText('Blancas vs Negras')).toBeTruthy())

    screen.getByRole('button', { name: 'Cambiar partida' }).click()
    await waitFor(() => expect(get).toHaveBeenCalledWith(`/public/tournaments/${tournamentId}/games/game-2`))
    expect(screen.queryByText('Blancas vs Negras')).toBeNull()
    second.resolve({ data: secondGame })
    await waitFor(() => expect(screen.getByText('Otras blancas vs Otras negras')).toBeTruthy())

    first.resolve({ data: initialGame })
    expect(screen.queryByText('Blancas vs Negras')).toBeNull()
  })

  it('does not show an obsolete load error after a newer recovery succeeds', async () => {
    const initialLoad = deferred<{ data: typeof initialGame }>()
    get.mockImplementationOnce(() => initialLoad.promise).mockResolvedValueOnce({ data: initialGame })

    render(<MemoryRouter initialEntries={[`/torneos/${tournamentId}/partidas/${gameId}`]}><Routes><Route path="/torneos/:tournamentId/partidas/:gameId" element={<TournamentSpectatorPage />} /></Routes></MemoryRouter>)
    await waitFor(() => expect(connection.onreconnected).toHaveBeenCalled())
    const onReconnected = connection.onreconnected.mock.calls[0][0] as () => void
    onReconnected()
    await waitFor(() => expect(get).toHaveBeenCalledTimes(2))
    await waitFor(() => expect(screen.getByText('Blancas vs Negras')).toBeTruthy())

    initialLoad.reject(new Error('offline'))
    await Promise.resolve()
    expect(feedback.error).not.toHaveBeenCalled()
  })

  it('renders the public clock snapshot and preserves read-only replay navigation', async () => {
    get.mockResolvedValue({ data: initialGame })

    render(<MemoryRouter initialEntries={[`/torneos/${tournamentId}/partidas/${gameId}`]}><Routes><Route path="/torneos/:tournamentId/partidas/:gameId" element={<TournamentSpectatorPage />} /></Routes></MemoryRouter>)

    expect(await screen.findByText(/Blancas · 5:00/)).toBeTruthy()
    expect(screen.getByText(/Negras · 4:58/)).toBeTruthy()
    expect(screen.getByTestId('spectator-board').textContent).toContain('Revisión 1')
    expect(screen.getByTestId('spectator-board').textContent).toContain('panel=false')
    expect(screen.getByTestId('spectator-board').textContent).toContain('Negras (Negras · 4:58)')
    expect(screen.getByTestId('spectator-board').textContent).toContain('Blancas (Blancas · 5:00)')
    expect(screen.getByRole('button', { name: 'Anterior' })).toBeTruthy()
    expect(screen.getByText('MODO ESPECTADOR')).toBeTruthy()
    expect(screen.queryByRole('button', { name: /mover|jugar/i })).toBeNull()
    const analysis = screen.getByRole('link', { name: 'Analizar' })
    expect(analysis.getAttribute('href')).toContain('source=tournament')
    expect(analysis.getAttribute('href')).toContain('returnTo=%2Ftorneos%2Ftournament-1%2Fpartidas%2Fgame-1')
  })

  it('offers a safe exit when the public spectator endpoint rejects access', async () => {
    get.mockRejectedValue(new Error('not public'))

    render(<MemoryRouter initialEntries={[`/torneos/${tournamentId}/partidas/${gameId}`]}><Routes><Route path="/torneos/:tournamentId/partidas/:gameId" element={<TournamentSpectatorPage />} /></Routes></MemoryRouter>)

    const exit = await screen.findByRole('link', { name: 'Volver al torneo' })
    expect(exit.getAttribute('href')).toBe(`/torneos/${tournamentId}`)
    expect(feedback.error).toHaveBeenCalledWith('Partida no disponible', 'Solo se pueden espectar partidas vinculadas a torneos públicos.')
  })
})
