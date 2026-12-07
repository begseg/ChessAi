import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { FeedbackProvider } from '../components/FeedbackDialog'
import { AdminDashboardPage } from './AdminDashboardPage'

const { get } = vi.hoisted(() => ({ get: vi.fn() }))

vi.mock('../infrastructure/http/apiClient', () => ({ apiClient: { get } }))

describe('AdminDashboardPage', () => {
  afterEach(() => vi.clearAllMocks())

  it('uses the central dialog for a failed summary and retains a retry action', async () => {
    get.mockRejectedValue(new Error('offline'))
    render(<FeedbackProvider><AdminDashboardPage /></FeedbackProvider>)

    const dialog = await screen.findByRole('alertdialog')
    expect(dialog).toHaveTextContent('No se pudo cargar el resumen operativo')
    expect(dialog).toHaveTextContent('Verifica la conexión o vuelve a ingresar al panel.')
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
    expect(get).toHaveBeenCalledTimes(1)

    fireEvent.click(screen.getByRole('button', { name: 'Reintentar carga del resumen' }))
    await waitFor(() => expect(get).toHaveBeenCalledTimes(2))
  })

  it('shows the business summary without exposing process metrics on Inicio', async () => {
    get.mockResolvedValueOnce({ data: { activeUsers: 2, totalUsers: 3, activeGames: 1, openChallenges: 0 } })

    render(<FeedbackProvider><AdminDashboardPage /></FeedbackProvider>)

    expect(await screen.findByText('Usuarios activos')).toBeTruthy()
    expect(screen.getByText('Usuarios totales')).toBeTruthy()
    expect(screen.queryByRole('heading', { name: 'Alertas operativas locales' })).toBeNull()
    expect(screen.queryByRole('heading', { name: 'Métricas del proceso' })).toBeNull()
    expect(get).toHaveBeenCalledOnce()
    expect(get).toHaveBeenCalledWith('/admin/summary')
  })

  it('refreshes only the general summary', async () => {
    get.mockResolvedValue({ data: { activeUsers: 2, totalUsers: 3, activeGames: 1, openChallenges: 4 } })

    render(<FeedbackProvider><AdminDashboardPage /></FeedbackProvider>)

    await screen.findByText('Usuarios activos')
    fireEvent.click(screen.getByRole('button', { name: 'Actualizar resumen' }))
    await waitFor(() => expect(get).toHaveBeenCalledTimes(2))
    expect(get).toHaveBeenNthCalledWith(2, '/admin/summary')
  })
})
