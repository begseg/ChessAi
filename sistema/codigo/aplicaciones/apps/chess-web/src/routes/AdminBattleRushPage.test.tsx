import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { AdminBattleRushPage } from './AdminBattleRushPage'

const { get, post, put, feedback } = vi.hoisted(() => ({ get: vi.fn(), post: vi.fn(), put: vi.fn(), feedback: { error: vi.fn(), success: vi.fn() } }))
vi.mock('../infrastructure/http/apiClient', () => ({ apiClient: { get, post, put } }))
vi.mock('../components/FeedbackDialog', () => ({ useFeedback: () => feedback }))

describe('AdminBattleRushPage', () => {
  afterEach(() => vi.clearAllMocks())

  it('loads operational battles and cancels a running battle without conflating it with configuration', async () => {
    const configuration = { id: 'config-1', durationMinutes: 3, targetExercises: 10, maximumErrors: 3, isActive: true, updatedAtUtc: '2026-11-03T12:00:00Z', revision: 4 }
    const battle = { id: 'battle-1', challengerName: 'Retador', opponentName: 'Rival', difficulty: 'Normal', origin: 'Friend', status: 'Running', durationMinutes: 3, targetExercises: 10, maximumErrors: 3, createdAtUtc: '2026-11-03T12:00:00Z', startedAtUtc: '2026-11-03T12:01:00Z', endsAtUtc: '2026-11-03T12:04:00Z', finishedAtUtc: null, challengerCorrectAnswers: 2, opponentCorrectAnswers: 1, challengerErrors: 0, opponentErrors: 1, attemptCount: 4 }
    get.mockImplementation((url: string) => Promise.resolve({ data: url.endsWith('/configuration') ? configuration : [battle] }))
    post.mockResolvedValue({ data: { ...battle, status: 'Cancelled' } })

    render(<AdminBattleRushPage />)

    expect(await screen.findByText('Retador')).toBeTruthy()
    expect(screen.getByText('Batallas recientes')).toBeTruthy()
    fireEvent.click(screen.getByRole('button', { name: 'Cancelar' }))

    await waitFor(() => expect(post).toHaveBeenCalledWith('/admin/training/battle-rush/battles/battle-1/cancel'))
    expect(feedback.success).toHaveBeenCalledWith('Batalla cancelada', expect.any(String))
  })

  it('reloads the durable configuration after an optimistic-concurrency conflict', async () => {
    const configuration = { id: 'config-1', durationMinutes: 3, targetExercises: 10, maximumErrors: 3, isActive: true, updatedAtUtc: '2026-11-03T12:00:00Z', revision: 4 }
    const battle: never[] = []
    get.mockImplementation((url: string) => Promise.resolve({ data: url.endsWith('/configuration') ? configuration : battle }))
    put.mockRejectedValue({ isAxiosError: true, response: { status: 409 } })

    render(<AdminBattleRushPage />)

    await screen.findByText('Reglas vigentes')
    fireEvent.change(screen.getByLabelText('Duración (minutos)'), { target: { value: '5' } })
    fireEvent.click(screen.getByRole('button', { name: 'Guardar configuración' }))

    await waitFor(() => expect(put).toHaveBeenCalledWith('/admin/training/battle-rush/configuration', { durationMinutes: 5, targetExercises: 10, maximumErrors: 3, expectedRevision: 4 }))
    await waitFor(() => expect(feedback.error).toHaveBeenCalledWith('La configuración cambió en otra sesión', expect.stringContaining('versión vigente')))
    expect(get).toHaveBeenCalledTimes(4)
  })
})
