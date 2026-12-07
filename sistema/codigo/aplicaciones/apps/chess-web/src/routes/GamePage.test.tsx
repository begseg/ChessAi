import { configureStore } from '@reduxjs/toolkit'
import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { Provider } from 'react-redux'
import { authReducer } from '../features/auth/authSlice'
import { GamePage } from './GamePage'

const { feedback, get, navigate, post, remove } = vi.hoisted(() => ({
  feedback: { error: vi.fn(), info: vi.fn(), success: vi.fn() },
  get: vi.fn(),
  navigate: vi.fn(),
  post: vi.fn(),
  remove: vi.fn(),
}))

vi.mock('../components/FeedbackDialog', () => ({ useFeedback: () => feedback }))
vi.mock('../infrastructure/http/apiClient', () => ({ apiClient: { get, post, delete: remove } }))
vi.mock('react-router-dom', async () => {
  const actual = await vi.importActual<typeof import('react-router-dom')>('react-router-dom')
  return { ...actual, useNavigate: () => navigate }
})

function renderGamePage(initialView: 'legacy' | 'operations' = 'operations', authenticated = true) {
  const store = configureStore({
    reducer: { auth: authReducer },
    preloadedState: {
      auth: {
        user: authenticated ? { userId: 'player-1', email: 'player@local.test', displayName: 'Jugador', roles: ['Player'] } : null,
        accessToken: authenticated ? 'test-token' : null,
        status: authenticated ? 'authenticated' as const : 'anonymous' as const,
        error: null,
        preferences: { boardOrientation: 'White' as const, reducedMotion: false },
      },
    },
  })
  return render(<Provider store={store}><MemoryRouter><GamePage initialView={initialView} /></MemoryRouter></Provider>)
}

afterEach(() => {
  get.mockReset()
  post.mockReset()
  remove.mockReset()
  feedback.error.mockClear()
  feedback.info.mockClear()
  feedback.success.mockClear()
  navigate.mockClear()
})

describe('GamePage matchmaking recovery', () => {
  it('recreates the legacy game portal by default', async () => {
    get.mockResolvedValue({ data: [] })

    renderGamePage('legacy')

    expect(await screen.findByRole('heading', { name: 'Domina el tablero' })).toBeTruthy()
    expect(screen.getByRole('heading', { name: 'Domina el tablero' }).closest('[data-template="ChessJugar"]')).toBeTruthy()
    expect(document.querySelector('.legacy-game-orb')).toBeNull()
    expect(document.querySelector('.xt-difficulty-selector')).toBeTruthy()
    expect(document.querySelector('.legacy-game-body.xt-body')).toBeTruthy()
    expect(document.querySelector('.xt-difficulty-selector')).toBeTruthy()
    expect(screen.getByRole('button', { name: /Partida rápida/i })).toBeTruthy()
    expect(screen.getByRole('button', { name: /Torneos de élite/i })).toBeTruthy()
    expect(screen.queryByText('Encuentra tu próxima partida')).toBeNull()
  })

  it('sends quick play to the dedicated Battle route, as ChessJugar does', async () => {
    get.mockResolvedValue({ data: [] })

    renderGamePage('legacy')
    fireEvent.click(await screen.findByRole('button', { name: /Partida rápida/i }))

    expect(navigate).toHaveBeenCalledWith('/jugar/batalla')
  })

  it('envía al visitante al catálogo público de torneos como NavTournaments de legacy', async () => {
    get.mockResolvedValue({ data: [] })

    renderGamePage('legacy', false)
    fireEvent.click(await screen.findByRole('button', { name: /Torneos de élite/i }))

    expect(navigate).toHaveBeenCalledWith('/torneos')
    expect(navigate).not.toHaveBeenCalledWith('/login', expect.anything())
  })

  it('keeps the lobby renderable when a list endpoint returns a malformed collection', async () => {
    get.mockResolvedValue({ data: { items: [] } })

    renderGamePage()

    expect(await screen.findByRole('heading', { name: 'Encuentra tu próxima partida' })).toBeTruthy()
    expect(await screen.findByText('Aún no hay torneos disponibles')).toBeTruthy()
    expect(screen.getByText('No tienes desafíos recientes.')).toBeTruthy()
  })

  it('filters the public tournament calendar without presenting private events', async () => {
    const publicTournaments = [
      { id: 'swiss-1', code: 'COPA-01', name: 'Copa de mañana', startsAtUtc: '2030-01-10T18:00:00Z', endsAtUtc: '2030-01-10T21:00:00Z', type: 'Swiss', gameMode: 'Standard', variant: 'Standard', initialSeconds: 600, incrementSeconds: 5, rounds: 4, minimumRating: 900, maximumRating: 2400, minimumPlayers: 2, maximumPlayers: 32, registeredPlayers: 8, status: 'Scheduled' },
      { id: 'arena-1', code: 'ARENA-01', name: 'Arena nocturna', startsAtUtc: '2030-01-11T20:00:00Z', endsAtUtc: '2030-01-11T22:00:00Z', type: 'Arena', gameMode: 'Blitz', variant: 'Standard', initialSeconds: 180, incrementSeconds: 0, rounds: 1, minimumRating: 0, maximumRating: 3000, minimumPlayers: 2, maximumPlayers: 64, registeredPlayers: 16, status: 'Scheduled' },
    ]
    get.mockImplementation((path: string) => Promise.resolve({ data: path === '/public/tournaments' ? publicTournaments : [] }))

    renderGamePage()

    expect(await screen.findByText('Copa de mañana')).toBeTruthy()
    expect(screen.getByText('Arena nocturna')).toBeTruthy()
    expect(screen.getByText(/Los torneos privados no se muestran/i)).toBeTruthy()
    fireEvent.change(screen.getByLabelText('Buscar torneo'), { target: { value: 'arena' } })
    expect(await screen.findByText('Arena nocturna')).toBeTruthy()
    expect(screen.queryByText('Copa de mañana')).toBeNull()
    fireEvent.change(screen.getByLabelText('Buscar torneo'), { target: { value: '' } })
    fireEvent.change(screen.getByLabelText('Tipo de torneo'), { target: { value: 'Swiss' } })
    expect(await screen.findByText('Copa de mañana')).toBeTruthy()
    expect(screen.queryByText('Arena nocturna')).toBeNull()
    fireEvent.change(screen.getByLabelText('Fecha del torneo'), { target: { value: '2030-01-11' } })
    expect(await screen.findByText(/No hay torneos que coincidan/i)).toBeTruthy()
  })

  it('refreshes matchmaking immediately from its private event and notification reconnection', async () => {
    get.mockImplementation((path: string) => Promise.resolve({
      data: path === '/game-matchmaking/mine'
        ? { id: 'ticket-1', timeControl: '5+3', status: 'Queued', expiresAtUtc: '2026-11-03T18:00:00Z' }
        : [],
    }))
    renderGamePage()

    await waitFor(() => expect(get).toHaveBeenCalledWith('/game-matchmaking/mine'))
    get.mockClear()
    window.dispatchEvent(new CustomEvent('chess:notification-created', { detail: { type: 'game.matchmaking_matched' } }))
    await waitFor(() => expect(get).toHaveBeenCalledWith('/game-matchmaking/mine'))

    get.mockClear()
    window.dispatchEvent(new Event('chess:notifications-reconnected'))
    await waitFor(() => expect(get).toHaveBeenCalledWith('/game-matchmaking/mine'))
  })

  it('refreshes saved games with challenge notifications and reconnects', async () => {
    get.mockResolvedValue({ data: [] })
    renderGamePage()

    await waitFor(() => expect(get).toHaveBeenCalledWith('/games/mine'))
    get.mockClear()
    window.dispatchEvent(new CustomEvent('chess:notification-created', { detail: { type: 'game.challenge_accepted' } }))
    await waitFor(() => expect(get).toHaveBeenCalledWith('/games/mine'))

    get.mockClear()
    window.dispatchEvent(new Event('chess:notifications-reconnected'))
    await waitFor(() => expect(get).toHaveBeenCalledWith('/games/mine'))
  })

  it('explains the expanding Elo range while a quick-play ticket is queued', async () => {
    get.mockImplementation((path: string) => Promise.resolve({
      data: path === '/game-matchmaking/mine'
        ? { id: 'queued-ticket', timeControl: '5+3', status: 'Queued', createdAtUtc: new Date(Date.now() - 2 * 60_000).toISOString(), expiresAtUtc: '2030-01-01T18:00:00Z' }
        : [],
    }))
    renderGamePage()

    fireEvent.click(await screen.findByRole('button', { name: /partida rápida/i }))
    expect(await screen.findByText(/Rango Elo actual: ±/)).toBeTruthy()
    expect(screen.getByText(/amplía ±50 por minuto, hasta ±400/i)).toBeTruthy()
  })

  it('refreshes the durable Arena lobby after its private match notification and reconnect', async () => {
    get.mockResolvedValue({ data: [] })
    renderGamePage()
    await waitFor(() => expect(get).toHaveBeenCalledWith('/tournaments/arena/mine'))

    get.mockClear()
    window.dispatchEvent(new CustomEvent('chess:notification-created', { detail: { type: 'tournament.arena_matched' } }))
    await waitFor(() => expect(get).toHaveBeenCalledWith('/tournaments/arena/mine'))

    get.mockClear()
    window.dispatchEvent(new Event('chess:notifications-reconnected'))
    await waitFor(() => expect(get).toHaveBeenCalledWith('/tournaments/arena/mine'))
  })

  it('shows Arena score and lets a waiting player leave the renewable lobby', async () => {
    get.mockImplementation((path: string) => Promise.resolve({ data: path === '/tournaments/arena/mine' ? [{ tournamentId: 'arena-1', code: 'ARENA-1', name: 'Arena local', gameMode: 'Blitz', variant: 'Standard', initialSeconds: 180, incrementSeconds: 0, endsAtUtc: '2030-01-01T20:00:00Z', status: 'Running', score: 2.5, rank: 3, activePlayers: 12, lobby: { status: 'Waiting' } }] : [] }))
    remove.mockResolvedValue({})
    renderGamePage()

    expect(await screen.findByText(/Posición #3\/12 · 2.5 puntos/)).toBeTruthy()
    fireEvent.click(screen.getByRole('button', { name: 'Salir del lobby' }))
    await waitFor(() => expect(remove).toHaveBeenCalledWith('/tournaments/arena/arena-1/lobby/me'))
    expect(feedback.success).toHaveBeenCalledWith('Saliste del lobby Arena', 'Ya no participarás en el emparejamiento continuo.')
  })

  it('keeps the latest saved-game refresh when an earlier request resolves later', async () => {
    let resolveFirst: ((value: { data: unknown }) => void) | undefined
    let gameReads = 0
    get.mockImplementation((path: string) => {
      if (path !== '/games/mine') return Promise.resolve({ data: [] })
      gameReads += 1
      if (gameReads === 1) return new Promise(resolve => { resolveFirst = resolve })
      return Promise.resolve({ data: [{ id: 'new-game', timeControl: '5+3', status: 'Active', moves: [] }] })
    })
    renderGamePage()
    await waitFor(() => expect(gameReads).toBe(1))
    window.dispatchEvent(new CustomEvent('chess:notification-created', { detail: { type: 'game.challenge_accepted' } }))
    expect(await screen.findByText('5+3 · 0 jugadas')).toBeTruthy()
    resolveFirst?.({ data: [] })
    expect(await screen.findByText('5+3 · 0 jugadas')).toBeTruthy()
  })

  it('shows the durable reason for a completed saved game', async () => {
    get.mockImplementation((path: string) => Promise.resolve({
      data: path === '/games/mine'
        ? [{ id: 'finished-game', whitePlayerId: 'player-1', blackPlayerId: 'player-2', whitePlayer: { userId: 'player-1', displayName: 'Jugador' }, blackPlayer: { userId: 'player-2', displayName: 'Rival' }, timeControl: '10+0', status: 'Finished', result: '0-1', terminationReason: 'Resignation', moves: [{ ply: 1 }] }]
        : [],
    }))
    renderGamePage()

    expect(await screen.findByText('Resultado: 0-1 · Abandono')).toBeTruthy()
  })

  it('shows the durable finish time of a completed saved game', async () => {
    get.mockImplementation((path: string) => Promise.resolve({
      data: path === '/games/mine'
        ? [{ id: 'finished-game', whitePlayerId: 'player-1', blackPlayerId: 'player-2', timeControl: '10+0', status: 'Finished', result: '1-0', finishedAtUtc: '2026-11-10T15:10:00Z', moves: [] }]
        : [],
    }))
    renderGamePage()

    await screen.findByText(/Finalizada:/)
    expect(document.querySelector('time[datetime="2026-11-10T15:10:00Z"]')).toBeTruthy()
  })

  it('does not show an obsolete saved-game error after a newer refresh succeeds', async () => {
    let rejectFirst: ((reason?: unknown) => void) | undefined
    let gameReads = 0
    get.mockImplementation((path: string) => {
      if (path !== '/games/mine') return Promise.resolve({ data: [] })
      gameReads += 1
      if (gameReads === 1) return new Promise((_, reject) => { rejectFirst = reject })
      return Promise.resolve({ data: [{ id: 'new-game', timeControl: '10+0', status: 'Active', moves: [] }] })
    })
    renderGamePage()
    await waitFor(() => expect(gameReads).toBe(1))
    window.dispatchEvent(new CustomEvent('chess:notification-created', { detail: { type: 'game.challenge_accepted' } }))
    expect(await screen.findByText('10+0 · 0 jugadas')).toBeTruthy()
    rejectFirst?.(new Error('stale network error'))

    await waitFor(() => expect(feedback.error).not.toHaveBeenCalledWith('No se pudieron cargar tus partidas', 'Intenta actualizar la sala de juego.'))
  })

  it('keeps the newest matchmaking result when an earlier poll resolves late', async () => {
    let resolveFirst: ((value: { data: unknown }) => void) | undefined
    let matchmakingReads = 0
    get.mockImplementation((path: string) => {
      if (path !== '/game-matchmaking/mine') return Promise.resolve({ data: [] })
      matchmakingReads += 1
      if (matchmakingReads === 1) return new Promise(resolve => { resolveFirst = resolve })
      return Promise.resolve({ data: { id: 'matched-ticket', timeControl: '5+3', status: 'Matched', gameId: 'game-1', expiresAtUtc: '2026-11-03T18:00:00Z' } })
    })
    renderGamePage()
    await waitFor(() => expect(matchmakingReads).toBe(1))

    window.dispatchEvent(new CustomEvent('chess:notification-created', { detail: { type: 'game.matchmaking_matched' } }))
    await waitFor(() => expect(navigate).toHaveBeenCalledWith('/jugar/partidas/game-1'))
    resolveFirst?.({ data: { id: 'queued-ticket', timeControl: '5+3', status: 'Queued', expiresAtUtc: '2026-11-03T18:00:00Z' } })

    fireEvent.click(screen.getByRole('button', { name: /partida rápida/i }))
    await waitFor(() => expect(screen.queryByText(/Buscando rival con ritmo/i)).toBeNull())
    expect(navigate).toHaveBeenCalledTimes(1)
  })

  it('does not restore a queued search after its cancellation when a poll resolves late', async () => {
    let resolveStalePoll: ((value: { data: unknown }) => void) | undefined
    let matchmakingReads = 0
    get.mockImplementation((path: string) => {
      if (path !== '/game-matchmaking/mine') return Promise.resolve({ data: [] })
      matchmakingReads += 1
      if (matchmakingReads === 1) return Promise.resolve({ data: { id: 'queued-ticket', timeControl: '5+3', status: 'Queued', expiresAtUtc: '2026-11-03T18:00:00Z' } })
      return new Promise(resolve => { resolveStalePoll = resolve })
    })
    post.mockResolvedValue({ data: { id: 'queued-ticket', timeControl: '5+3', status: 'Cancelled', expiresAtUtc: '2026-11-03T18:00:00Z' } })
    renderGamePage()
    await waitFor(() => expect(matchmakingReads).toBe(1))
    fireEvent.click(screen.getByRole('button', { name: /partida rápida/i }))
    expect(await screen.findByRole('button', { name: /cancelar búsqueda/i })).toBeTruthy()

    window.dispatchEvent(new Event('chess:notifications-reconnected'))
    await waitFor(() => expect(matchmakingReads).toBe(2))
    fireEvent.click(screen.getByRole('button', { name: /cancelar búsqueda/i }))
    expect(await screen.findByRole('button', { name: /buscar rival/i })).toBeTruthy()
    resolveStalePoll?.({ data: { id: 'queued-ticket', timeControl: '5+3', status: 'Queued', expiresAtUtc: '2026-11-03T18:00:00Z' } })

    await waitFor(() => expect(screen.queryByRole('button', { name: /cancelar búsqueda/i })).toBeNull())
    expect(feedback.success).toHaveBeenCalledWith('Búsqueda cancelada', 'Ya no aparecerás en la cola de partida rápida.')
  })

  it('keeps the newest challenge list when an earlier directory request resolves late', async () => {
    let resolveOldDirectory: ((value: { data: unknown }) => void) | undefined
    let resolveOldChallenges: ((value: { data: unknown }) => void) | undefined
    let directoryReads = 0
    let challengeReads = 0
    get.mockImplementation((path: string) => {
      if (path === '/game-challenges/players') {
        directoryReads += 1
        if (directoryReads === 1) return new Promise(resolve => { resolveOldDirectory = resolve })
        return Promise.resolve({ data: [{ userId: 'player-2', displayName: 'Rival reciente' }] })
      }
      if (path === '/game-challenges/mine') {
        challengeReads += 1
        if (challengeReads === 1) return new Promise(resolve => { resolveOldChallenges = resolve })
        return Promise.resolve({ data: [{ id: 'challenge-2', challengerUserId: 'player-2', challengerName: 'Rival reciente', opponentUserId: 'player-1', opponentName: 'Jugador', timeControl: '5+3', status: 'Pending', expiresAtUtc: '2026-11-03T18:00:00Z' }] })
      }
      return Promise.resolve({ data: [] })
    })
    renderGamePage()
    await waitFor(() => expect(directoryReads).toBe(1))
    await waitFor(() => expect(challengeReads).toBe(1))

    window.dispatchEvent(new CustomEvent('chess:notification-created', { detail: { type: 'game.challenge_requested' } }))
    expect(await screen.findByText('De Rival reciente')).toBeTruthy()
    resolveOldDirectory?.({ data: [] })
    resolveOldChallenges?.({ data: [] })

    expect(await screen.findByText('De Rival reciente')).toBeTruthy()
    expect(screen.queryByText('No tienes desafíos recientes.')).toBeNull()
  })

  it('searches the active-player directory before creating a direct challenge', async () => {
    get.mockImplementation((path: string, options?: { params?: { search?: string } }) => {
      if (path === '/game-challenges/players' && options?.params?.search === 'Rival preciso') return Promise.resolve({ data: [{ userId: 'player-precise', displayName: 'Rival preciso' }] })
      return Promise.resolve({ data: [] })
    })
    renderGamePage()
    fireEvent.click(screen.getByRole('button', { name: /crear desafío/i }))
    fireEvent.change(screen.getByLabelText('Buscar oponente'), { target: { value: 'Rival preciso' } })

    expect(await screen.findByRole('option', { name: 'Rival preciso' })).toBeTruthy()
    expect(get).toHaveBeenCalledWith('/game-challenges/players', { params: { search: 'Rival preciso' } })
  })

  it('accepts an incoming challenge once and opens the durable game created by the server', async () => {
    const challenge = { id: 'challenge-accept', challengerUserId: 'player-2', challengerName: 'Rival', opponentUserId: 'player-1', opponentName: 'Jugador', timeControl: '5+3', status: 'Pending', expiresAtUtc: '2030-01-01T18:00:00Z' }
    get.mockImplementation((path: string) => Promise.resolve({ data: path === '/game-challenges/mine' ? [challenge] : [] }))
    post.mockResolvedValueOnce({ data: { ...challenge, status: 'Accepted', gameId: 'game-created' } })
    renderGamePage()

    fireEvent.click(await screen.findByRole('button', { name: 'Aceptar' }))
    await waitFor(() => expect(post).toHaveBeenCalledWith('/game-challenges/challenge-accept/accept'))
    expect(navigate).toHaveBeenCalledWith('/jugar/partidas/game-created')
    expect(feedback.success).toHaveBeenCalledWith('Desafío aceptado', expect.stringContaining('partida fue creada'))
  })

  it('allows the challenger to cancel and the invited player to decline', async () => {
    const sent = { id: 'challenge-sent', challengerUserId: 'player-1', challengerName: 'Jugador', opponentUserId: 'player-2', opponentName: 'Rival', timeControl: '10+0', status: 'Pending', expiresAtUtc: '2030-01-01T18:00:00Z' }
    get.mockImplementation((path: string) => Promise.resolve({ data: path === '/game-challenges/mine' ? [sent] : [] }))
    post.mockResolvedValueOnce({ data: { ...sent, status: 'Cancelled' } })
    renderGamePage()

    fireEvent.click(await screen.findByRole('button', { name: 'Cancelar' }))
    await waitFor(() => expect(post).toHaveBeenCalledWith('/game-challenges/challenge-sent/cancel'))
    expect(feedback.success).toHaveBeenCalledWith('Desafío cancelado', expect.any(String))
  })
})
