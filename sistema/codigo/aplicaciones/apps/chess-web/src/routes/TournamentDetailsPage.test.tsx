import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'
import { TournamentDetailsPage } from './TournamentDetailsPage'

const { error, get, post, remove, user, feedbackApi } = vi.hoisted(() => {
  const error = vi.fn()
  const confirm = vi.fn().mockResolvedValue(true)
  return { error, confirm, get: vi.fn(), post: vi.fn(), remove: vi.fn(), user: { current: null as { userId: string } | null }, feedbackApi: { error, confirm, success: vi.fn() } }
})

vi.mock('../components/FeedbackDialog', () => ({ useFeedback: () => feedbackApi }))
vi.mock('../infrastructure/http/apiClient', () => ({ apiClient: { get, post, delete: remove } }))
vi.mock('../app/hooks', () => ({ useAppSelector: () => user.current }))
vi.mock('../infrastructure/realtime/realtimeClient', () => ({
  createAuthenticatedHubConnection: () => ({
    on: vi.fn(),
    off: vi.fn(),
    onreconnected: vi.fn(),
    start: vi.fn().mockResolvedValue(undefined),
    invoke: vi.fn().mockResolvedValue(undefined),
    stop: vi.fn().mockResolvedValue(undefined),
  }),
}))

describe('TournamentDetailsPage', () => {
  it('shows the public tournament configuration before rounds are generated', async () => {
    get.mockImplementation((path: string) => {
      if (path === '/public/tournaments/tournament-1') return Promise.resolve({ data: { code: 'COPA-01', name: 'Copa pública', startsAtUtc: '2030-01-10T18:00:00Z', endsAtUtc: '2030-01-10T21:00:00Z', type: 'Swiss', gameMode: 'Standard', variant: 'Standard', initialSeconds: 600, incrementSeconds: 5, rounds: 4, minimumRating: 900, maximumRating: 2400, minimumPlayers: 2, maximumPlayers: 32, registeredPlayers: 8, status: 'Scheduled' } })
      return Promise.reject(new Error('No round yet'))
    })

    render(<MemoryRouter initialEntries={['/torneos/tournament-1']}><Routes><Route path="/torneos/:tournamentId" element={<TournamentDetailsPage />} /></Routes></MemoryRouter>)

    expect((await screen.findAllByRole('heading', { name: 'Copa pública' })).length).toBeGreaterThan(0)
    expect(screen.getByText('Detalle del torneo')).toBeTruthy()
    expect(screen.getByText('8/32')).toBeTruthy()
    expect(screen.getByText(/Elo permitido:/)).toBeTruthy()
    expect(screen.getByText('No hay resultados disponibles')).toBeTruthy()
    await waitFor(() => expect(get).toHaveBeenCalledWith('/public/tournaments/tournament-1'))
    expect(get).toHaveBeenCalledWith('/public/tournaments/tournament-1/rounds')
    expect(error).not.toHaveBeenCalled()
  })

  it('shows eligibility and confirms the authenticated player registration from the detail', async () => {
    user.current = { userId: 'player-1' }
    get.mockImplementation((path: string) => {
      if (path === '/public/tournaments/tournament-1') return Promise.resolve({ data: { code: 'COPA-01', name: 'Copa pública', startsAtUtc: '2030-01-10T18:00:00Z', endsAtUtc: '2030-01-10T21:00:00Z', type: 'Swiss', gameMode: 'Standard', variant: 'Standard', initialSeconds: 600, incrementSeconds: 5, rounds: 4, minimumRating: 900, maximumRating: 2400, minimumPlayers: 2, maximumPlayers: 32, registeredPlayers: 8, status: 'Scheduled' } })
      if (path === '/tournaments/tournament-1/registrations/me') return Promise.resolve({ data: { isRegistered: false, registeredPlayers: 8, maximumPlayers: 32, playerRating: 1200, minimumRating: 900, maximumRating: 2400, canRegister: true } })
      return Promise.reject(new Error('No round yet'))
    })
    post.mockResolvedValue({ data: { registeredPlayers: 9, maximumPlayers: 32 } })

    render(<MemoryRouter initialEntries={['/torneos/tournament-1']}><Routes><Route path="/torneos/:tournamentId" element={<TournamentDetailsPage />} /></Routes></MemoryRouter>)

    expect(await screen.findByText(/Tu Elo:/)).toBeTruthy()
    expect(screen.getByText(/Elo permitido:/)).toBeTruthy()
    fireEvent.click(screen.getByRole('button', { name: 'Unirse' }))
    await waitFor(() => expect(post).toHaveBeenCalledWith('/tournaments/tournament-1/registrations/me'))
    expect(await screen.findByRole('button', { name: /Salir/ })).toBeTruthy()
    user.current = null
  })

  it('explains the exact registration requirement and the same-day conflict', async () => {
    user.current = { userId: 'player-1' }
    get.mockImplementation((path: string) => {
      if (path === '/public/tournaments/tournament-1') return Promise.resolve({ data: { code: 'COPA-01', name: 'Copa pública', startsAtUtc: '2030-01-10T18:00:00Z', endsAtUtc: '2030-01-10T21:00:00Z', type: 'Swiss', gameMode: 'Standard', variant: 'Standard', initialSeconds: 600, incrementSeconds: 5, rounds: 4, minimumRating: 900, maximumRating: 2400, minimumPlayers: 2, maximumPlayers: 32, registeredPlayers: 8, status: 'Scheduled' } })
      if (path === '/tournaments/tournament-1/registrations/me') return Promise.resolve({ data: { isRegistered: false, registeredPlayers: 8, maximumPlayers: 32, playerRating: 1200, minimumRating: 900, maximumRating: 2400, canRegister: false, reasonCode: 'tournament.same_day_conflict', reasonDetail: 'Ya estás inscrito en otro torneo programado para el mismo día: COPA-LEGACY.', conflictingTournamentCode: 'COPA-LEGACY', completedGames: 1, minimumGames: 3 } })
      return Promise.reject(new Error('No round yet'))
    })

    render(<MemoryRouter initialEntries={['/torneos/tournament-1']}><Routes><Route path="/torneos/:tournamentId" element={<TournamentDetailsPage />} /></Routes></MemoryRouter>)

    expect(await screen.findByText('Ya estás inscrito en otro torneo programado para el mismo día: COPA-LEGACY.')).toBeTruthy()
    expect(screen.getByText(/Partidas finalizadas:/)).toBeTruthy()
    expect(screen.getByText(/1\/3/)).toBeTruthy()
    expect(screen.queryByRole('button', { name: 'Unirse' })).toBeNull()
    user.current = null
  })

  it('renders the legacy podium, player table and published round from public data', async () => {
    get.mockImplementation((path: string) => {
      if (path === '/public/tournaments/tournament-1') return Promise.resolve({ data: { code: 'COPA-01', name: 'Copa pública', startsAtUtc: '2030-01-10T18:00:00Z', endsAtUtc: '2030-01-10T21:00:00Z', type: 'Swiss', gameMode: 'Standard', variant: 'Standard', initialSeconds: 600, incrementSeconds: 5, rounds: 4, minimumRating: 900, maximumRating: 2400, minimumPlayers: 2, maximumPlayers: 32, registeredPlayers: 3, status: 'Finished' } })
      if (path === '/public/tournaments/tournament-1/standings') return Promise.resolve({ data: [{ rank: 1, userId: 'one', displayName: 'Ana Reyes', score: 3, buchholz: 2, wins: 3, draws: 0, losses: 0, rating: 1700 }, { rank: 2, userId: 'two', displayName: 'Bruno Paz', score: 2, buchholz: 1, wins: 2, draws: 0, losses: 1, rating: 1600 }] })
      if (path === '/public/tournaments/tournament-1/rounds') return Promise.resolve({ data: [{ number: 1, status: 'Finished', pairings: [{ id: 'pairing-1', whiteName: 'Ana Reyes', blackName: 'Bruno Paz', whiteScore: 1, blackScore: 0, isCompleted: true, result: '1-0' }] }] })
      return Promise.reject(new Error('unexpected request'))
    })
    render(<MemoryRouter initialEntries={['/torneos/tournament-1']}><Routes><Route path="/torneos/:tournamentId" element={<TournamentDetailsPage />} /></Routes></MemoryRouter>)
    expect((await screen.findAllByText('Ana Reyes')).length).toBeGreaterThan(0)
    expect(screen.getByText('Partidas jugadas')).toBeTruthy()
    expect(screen.getByText('Ronda 1 · Finished')).toBeTruthy()
    expect(screen.getByText('1-0')).toBeTruthy()
  })

  it('opens the assigned live game for the authenticated tournament player', async () => {
    user.current = { userId: 'player-1' }
    get.mockImplementation((path: string) => {
      if (path === '/public/tournaments/tournament-1') return Promise.resolve({ data: { code: 'COPA-01', name: 'Copa pública', startsAtUtc: '2030-01-10T18:00:00Z', endsAtUtc: '2030-01-10T21:00:00Z', type: 'Swiss', gameMode: 'Standard', variant: 'Standard', initialSeconds: 300, incrementSeconds: 0, rounds: 1, minimumRating: 0, maximumRating: 3500, minimumPlayers: 2, maximumPlayers: 2, registeredPlayers: 2, status: 'Running' } })
      if (path === '/public/tournaments/tournament-1/live') return Promise.resolve({ data: { status: 'Running', generatedAtUtc: '2030-01-10T18:00:00Z', registeredPlayers: 2, activeParticipants: 2, playersInLobby: 1, activeGames: 0, completedGames: 0, totalMoves: 0, players: [{ userId: 'PLAYER-1', displayName: 'Jugador uno', status: 'Lobby', rank: 1, score: 0, wins: 0, draws: 0, losses: 0, streak: 0, rating: 1500, activeGameId: null }], games: [] } })
      if (path === '/tournaments/tournament-1/registrations/me') return Promise.resolve({ data: { isRegistered: true, registeredPlayers: 2, maximumPlayers: 2, playerRating: 1500, minimumRating: 0, maximumRating: 3500, canRegister: false } })
      return Promise.reject(new Error('optional projection unavailable'))
    })
    post.mockResolvedValue({ data: { status: 'Running', generatedAtUtc: '2030-01-10T18:00:03Z', registeredPlayers: 2, activeParticipants: 2, playersInLobby: 2, activeGames: 1, completedGames: 0, totalMoves: 0, players: [{ userId: 'PLAYER-1', displayName: 'Jugador uno', status: 'Playing', rank: 1, score: 0, wins: 0, draws: 0, losses: 0, streak: 0, rating: 1500, activeGameId: 'game-1' }], games: [] } })

    render(<MemoryRouter initialEntries={['/torneos/tournament-1']}><Routes><Route path="/torneos/:tournamentId" element={<TournamentDetailsPage />} /><Route path="/jugar/partidas/:gameId" element={<div>Partida asignada abierta</div>} /></Routes></MemoryRouter>)

    await waitFor(() => expect(post).toHaveBeenCalledWith('/tournaments/tournament-1/lobby/heartbeat'))
    expect(await screen.findByText('Partida asignada abierta')).toBeTruthy()
    user.current = null
  })

  it('renders durable tournament chat history as plain text and keeps a finished chat read-only', async () => {
    user.current = null
    get.mockImplementation((path: string) => {
      if (path === '/public/tournaments/tournament-1') return Promise.resolve({ data: { code: 'COPA-01', name: 'Copa pública', startsAtUtc: '2030-01-10T18:00:00Z', endsAtUtc: '2030-01-10T21:00:00Z', type: 'Swiss', gameMode: 'Standard', variant: 'Standard', initialSeconds: 600, incrementSeconds: 5, rounds: 4, minimumRating: 900, maximumRating: 2400, minimumPlayers: 2, maximumPlayers: 32, registeredPlayers: 3, status: 'Finished' } })
      if (path === '/public/tournaments/tournament-1/chat?limit=50') return Promise.resolve({ data: { items: [{ id: 'message-1', tournamentId: 'tournament-1', authorUserId: 'one', authorName: 'Ana Reyes', text: '<b>jaque</b>', sentAtUtc: '2030-01-10T19:00:00Z', isDeleted: false, canModerate: false }], nextBeforeMessageId: null } })
      return Promise.reject(new Error('optional projection unavailable'))
    })
    const { container } = render(<MemoryRouter initialEntries={['/torneos/tournament-1']}><Routes><Route path="/torneos/:tournamentId" element={<TournamentDetailsPage />} /></Routes></MemoryRouter>)
    expect(await screen.findByText('<b>jaque</b>')).toBeTruthy()
    expect(container.querySelector('.tournament-chat-message b')).toBeNull()
    expect(screen.getByText('El chat permanece visible y está cerrado para nuevos mensajes.')).toBeTruthy()
    expect(screen.queryByLabelText('Mensaje para el chat del torneo')).toBeNull()
  })
})
