import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'
import { RankingsPage } from './RankingsPage'

const { get, error } = vi.hoisted(() => ({
  get: vi.fn(),
  error: vi.fn(),
}))

vi.mock('../infrastructure/http/apiClient', () => ({ apiClient: { get } }))
vi.mock('../components/FeedbackDialog', () => ({ useFeedback: () => ({ error }) }))

describe('RankingsPage', () => {
  it('loads the page from the shared URL and keeps pagination in that URL', async () => {
    get.mockImplementation((path: string) => Promise.resolve({ data: path.includes('page=2')
      ? { items: [{ rank: 26, userId: 'player-26', displayName: 'Jugador 26', rating: 1500, gamesPlayed: 10, updatedAtUtc: '2026-11-09T00:00:00Z' }], page: 2, pageSize: 25, totalCount: 60, totalPages: 3 }
      : { items: [{ rank: 27, userId: 'player-27', displayName: 'Jugador 27', rating: 1499, gamesPlayed: 10, updatedAtUtc: '2026-11-09T00:00:00Z' }], page: 3, pageSize: 25, totalCount: 60, totalPages: 3 } }))

    render(<MemoryRouter initialEntries={['/ranking?pagina=2']}><RankingsPage /></MemoryRouter>)

    expect(document.title).toBe('Ranking ChessFace | ChessFace')
    expect(await screen.findByText('Jugador 26')).toBeTruthy()
    fireEvent.click(screen.getByRole('button', { name: 'Siguiente' }))
    await waitFor(() => expect(get).toHaveBeenCalledWith('/public/rankings/standard-page?page=3&pageSize=25'))
    expect(await screen.findByText('Jugador 27')).toBeTruthy()
  })

  it('shows a recoverable state when the ranking cannot be loaded', async () => {
    get.mockReset()
    error.mockClear()
    get.mockRejectedValueOnce(new Error('offline')).mockResolvedValueOnce({ data: { items: [], page: 1, pageSize: 25, totalCount: 0, totalPages: 1 } })

    render(<MemoryRouter><RankingsPage /></MemoryRouter>)

    expect(await screen.findByText('No se pudo actualizar el ranking.')).toBeTruthy()
    expect(error).toHaveBeenCalled()
    expect(screen.getByText('No se pudo cargar el ranking.')).toBeTruthy()
    expect(screen.queryByText('Aún no hay partidas puntuadas.')).toBeNull()
    expect(screen.getByRole('region')).toHaveAttribute('aria-busy', 'false')
    fireEvent.click(screen.getByRole('button', { name: 'Reintentar' }))
    await waitFor(() => expect(get).toHaveBeenCalledTimes(2))
  })

  it('normalizes an out-of-range shared page to the page resolved by the server', async () => {
    get.mockReset()
    get.mockImplementation((path: string) => Promise.resolve({ data: path.includes('page=99')
      ? { items: [{ rank: 26, userId: 'player-26', displayName: 'Última página válida', rating: 1500, gamesPlayed: 10, updatedAtUtc: '2026-11-09T00:00:00Z' }], page: 2, pageSize: 25, totalCount: 40, totalPages: 2 }
      : { items: [{ rank: 26, userId: 'player-26', displayName: 'Última página válida', rating: 1500, gamesPlayed: 10, updatedAtUtc: '2026-11-09T00:00:00Z' }], page: 2, pageSize: 25, totalCount: 40, totalPages: 2 } }))

    render(<MemoryRouter initialEntries={['/ranking?pagina=99']}><RankingsPage /></MemoryRouter>)

    expect(await screen.findByText('Última página válida')).toBeTruthy()
    await waitFor(() => expect(get).toHaveBeenCalledWith('/public/rankings/standard-page?page=2&pageSize=25'))
    expect(screen.getByText('Página 2 de 2')).toBeTruthy()
  })

  it('uses a shareable rhythm and player search query', async () => {
    get.mockResolvedValue({ data: { items: [], page: 1, pageSize: 25, totalCount: 0, totalPages: 1 } })
    render(<MemoryRouter><RankingsPage /></MemoryRouter>)
    await screen.findByText('Aún no hay partidas puntuadas.')
    fireEvent.click(screen.getByRole('tab', { name: 'Rápidas' }))
    await waitFor(() => expect(get).toHaveBeenCalledWith('/public/rankings/standard-page?page=1&pageSize=25&typeCode=2'))
    fireEvent.change(screen.getByLabelText('Buscar jugador en ranking'), { target: { value: 'Ana' } })
    await waitFor(() => expect(get).toHaveBeenCalledWith('/public/rankings/standard-page?page=1&pageSize=25&typeCode=2&search=Ana'))
  })

  it('shows the selected player summary from the authoritative leaderboard entry', async () => {
    get.mockResolvedValue({ data: { items: [{ rank: 4, userId: 'player-4', displayName: 'Carla Torre', rating: 1820, gamesPlayed: 31, updatedAtUtc: '2026-11-09T00:00:00Z' }], page: 1, pageSize: 25, totalCount: 1, totalPages: 1 } })
    render(<MemoryRouter><RankingsPage /></MemoryRouter>)

    await screen.findByText('Carla Torre')
    fireEvent.click(screen.getByRole('button', { name: /Carla Torre/i }))
    const profile = await screen.findByRole('region', { name: 'Perfil de Carla Torre' })
    expect(profile).toHaveTextContent('#4')
    expect(profile).toHaveTextContent('1820')
    expect(profile).toHaveTextContent('31')
    fireEvent.click(screen.getByRole('button', { name: 'Cerrar perfil' }))
    expect(screen.queryByRole('region', { name: 'Perfil de Carla Torre' })).toBeNull()
  })
})
