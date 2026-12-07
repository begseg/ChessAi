import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { AdminTournamentOperationsPage } from './AdminTournamentOperationsPage'

const { feedback, get, post } = vi.hoisted(() => ({
  feedback: { error: vi.fn(), success: vi.fn(), confirm: vi.fn().mockResolvedValue(true) },
  get: vi.fn(),
  post: vi.fn(),
}))

vi.mock('../components/FeedbackDialog', () => ({ useFeedback: () => feedback }))
vi.mock('../infrastructure/http/apiClient', () => ({ apiClient: { get, post } }))

afterEach(() => {
  cleanup()
  feedback.error.mockReset()
  feedback.success.mockReset()
  get.mockReset()
  post.mockReset()
})

describe('AdminTournamentOperationsPage', () => {
  it('offers cancellation only before tournament operations start and updates the visible lifecycle state', async () => {
    get.mockImplementation((path: string) => {
      if (path === '/admin/modules') return Promise.resolve({ data: [{ id: 'tournament-1', module: 'Tournament', code: 'CUP-01', name: 'Copa de prueba', status: 'Scheduled', summary: 'Swiss · 3 rondas' }] })
      if (path.endsWith('/rounds/current')) return Promise.resolve({ data: null })
      if (path.endsWith('/standings')) return Promise.resolve({ data: [] })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })
    post.mockResolvedValue({ data: undefined })

    render(<MemoryRouter><AdminTournamentOperationsPage /></MemoryRouter>)

    await waitFor(() => expect(screen.getByRole('button', { name: 'Cancelar torneo' })).toBeTruthy())
    await waitFor(() => {
      expect(get).toHaveBeenCalledWith('/admin/tournaments/tournament-1/rounds/current')
      expect(get).toHaveBeenCalledWith('/admin/tournaments/tournament-1/standings')
    })
    fireEvent.click(screen.getByRole('button', { name: 'Cancelar torneo' }))

    await waitFor(() => expect(post).toHaveBeenCalledWith('/admin/tournaments/tournament-1/cancel'))
    expect(feedback.success).toHaveBeenCalledWith('Torneo cancelado', expect.stringContaining('inscripciones'))
    expect(screen.queryByRole('button', { name: 'Cancelar torneo' })).toBeNull()
    expect(screen.getByRole('option', { name: /Cancelled/ })).toBeTruthy()
  })

  it('starts Arena through its dedicated lobby operation instead of the Swiss rounds endpoint', async () => {
    get.mockImplementation((path: string) => {
      if (path === '/admin/modules') return Promise.resolve({ data: [{ id: 'arena-1', module: 'Tournament', code: 'ARENA-01', name: 'Arena de prueba', status: 'Scheduled', summary: 'Arena', details: { Tipo: 'Arena' } }] })
      if (path.endsWith('/rounds/current')) return Promise.resolve({ data: null })
      if (path.endsWith('/standings')) return Promise.resolve({ data: [] })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })
    post.mockResolvedValue({ data: { status: 'Running' } })

    render(<MemoryRouter><AdminTournamentOperationsPage /></MemoryRouter>)

    expect(await screen.findByText(/lobby con heartbeat/i)).toBeTruthy()
    fireEvent.click(screen.getByRole('button', { name: 'Iniciar Arena' }))
    await waitFor(() => expect(post).toHaveBeenCalledWith('/admin/tournaments/arena-1/arena/start'))
    expect(feedback.success).toHaveBeenCalledWith('Torneo iniciado', expect.stringContaining('lobby'))
  })

  it('shows every tournament registration separately from the active-only standings', async () => {
    get.mockImplementation((path: string) => {
      if (path === '/admin/modules') return Promise.resolve({ data: [{ id: 'tournament-1', module: 'Tournament', code: 'CUP-01', name: 'Copa de prueba', status: 'Running', summary: 'Swiss · 3 rondas' }] })
      if (path.endsWith('/rounds/current')) return Promise.resolve({ data: null })
      if (path.endsWith('/standings')) return Promise.resolve({ data: [{ rank: 1, userId: 'active-player', displayName: 'Activa', score: 2, buchholz: 1, wins: 2, draws: 0, losses: 0, rating: 1500 }] })
      if (path.endsWith('/participants')) return Promise.resolve({ data: [
        { userId: 'active-player', displayName: 'Activa', avatarUrl: '/uploads/avatars/active/avatar.png', status: 'Active', rank: 1, score: 2, wins: 2, draws: 0, losses: 0, streak: 2, rating: 1500, isInArenaLobby: false, hasActiveArenaGame: false },
        { userId: 'withdrawn-player', displayName: 'Retirada', status: 'Archived', rank: 0, score: 0, wins: 0, draws: 0, losses: 0, streak: 0, rating: 1200, isInArenaLobby: false, hasActiveArenaGame: false },
      ] })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })

    render(<MemoryRouter><AdminTournamentOperationsPage /></MemoryRouter>)

    expect((await screen.findAllByText('Activa')).length).toBe(2)
    expect(screen.getByText('Retirada')).toBeTruthy()
    expect(screen.getByText('Retirado')).toBeTruthy()
    expect(document.querySelector('img[src="/uploads/avatars/active/avatar.png"]')).toBeTruthy()
    expect(get).toHaveBeenCalledWith('/admin/tournaments/tournament-1/participants')
  })

  it('uses the idempotent pairing command for Swiss tournaments', async () => {
    get.mockImplementation((path: string) => {
      if (path === '/admin/modules') return Promise.resolve({ data: [{ id: 'swiss-1', module: 'Tournament', code: 'SWISS-01', name: 'Suizo', status: 'Scheduled', summary: 'Swiss', details: { Tipo: 'Swiss' } }] })
      if (path.endsWith('/rounds/current')) return Promise.resolve({ data: null })
      if (path.endsWith('/standings') || path.endsWith('/participants')) return Promise.resolve({ data: [] })
      if (path.endsWith('/overview')) return Promise.resolve({ data: { type: 'Swiss', status: 'Scheduled', visibility: 'Public', minimumPlayers: 2, registeredPlayers: 2, activeParticipants: 2, configuredRounds: 3, completedRounds: 0, totalPairings: 0, completedPairings: 0, canStart: true, canGenerateNextRound: false, blockingReason: null, rounds: [] } })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })
    post.mockResolvedValue({ data: { round: { id: 'round-1', number: 1, status: 'Active', pairings: [] }, outcome: 'TorneoIniciado', createdNewRound: true } })

    render(<MemoryRouter><AdminTournamentOperationsPage /></MemoryRouter>)
    expect(await screen.findByText(/Victoria 2 · tablas 1 · derrota 0 · bye 2/)).toBeTruthy()
    fireEvent.click(await screen.findByRole('button', { name: 'Emparejar' }))
    await waitFor(() => expect(post).toHaveBeenCalledWith('/admin/tournaments/swiss-1/pair'))
  })
})
