import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'
import { TournamentCatalogPage } from './TournamentCatalogPage'

const { get, post, feedback } = vi.hoisted(() => ({ get: vi.fn(), post: vi.fn(), feedback: { error: vi.fn(), success: vi.fn() } }))
vi.mock('../infrastructure/http/apiClient', () => ({ apiClient: { get, post, delete: vi.fn() } }))
vi.mock('../components/FeedbackDialog', () => ({ useFeedback: () => feedback }))
vi.mock('../app/hooks', () => ({ useAppSelector: () => ({ userId: 'player-1', displayName: 'Jugador' }) }))

const tournament = (id: string, variant = 'Standard') => ({
  id, code: 'TOR-' + id, name: 'Torneo ' + id, startsAtUtc: '2026-12-01T18:00:00Z', endsAtUtc: '2026-12-01T20:00:00Z',
  type: 'Swiss', gameMode: 'Standard', variant, initialSeconds: 600, incrementSeconds: 5, rounds: 5,
  minimumRating: 0, maximumRating: 2500, minimumPlayers: 4, maximumPlayers: 20, registeredPlayers: 3, status: 'Scheduled',
})

describe('TournamentCatalogPage', () => {
  it('recreates the legacy table, summary and filters for the public calendar', async () => {
    get.mockImplementation((path: string) => path === '/public/tournaments'
      ? Promise.resolve({ data: [tournament('1'), { ...tournament('2'), gameMode: 'Arena', type: 'Arena', status: 'Running' }, tournament('960', 'Chess960')] })
      : Promise.resolve({ data: { isRegistered: false } }))
    render(<MemoryRouter><TournamentCatalogPage /></MemoryRouter>)
    await screen.findByText('Torneo 1')
    expect(screen.getByRole('heading', { name: 'Encuentra tu próximo reto' })).toBeTruthy()
    expect(screen.getByText('Torneos disponibles')).toBeTruthy()
    expect(screen.getAllByText('En progreso').length).toBeGreaterThan(0)
    fireEvent.change(screen.getByLabelText('Modalidad de torneo'), { target: { value: 'Arena' } })
    expect(await screen.findByText('Torneo 2')).toBeTruthy()
    expect(screen.queryByText('Torneo 1')).toBeNull()
    fireEvent.click(screen.getByRole('button', { name: 'Limpiar' }))
    expect(await screen.findByText('Torneo 960')).toBeTruthy()
  })

  it('submits an eligible registration from the legacy table action', async () => {
    get.mockImplementation((path: string) => path === '/public/tournaments' ? Promise.resolve({ data: [tournament('1')] }) : Promise.resolve({ data: { isRegistered: false } })); post.mockResolvedValue({ data: { registeredPlayers: 4 } })
    render(<MemoryRouter><TournamentCatalogPage /></MemoryRouter>)
    await screen.findByText('Torneo 1')
    fireEvent.click(screen.getByRole('button', { name: 'Unirse' }))
    await waitFor(() => expect(post).toHaveBeenCalledWith('/tournaments/1/registrations/me'))
  })
})
