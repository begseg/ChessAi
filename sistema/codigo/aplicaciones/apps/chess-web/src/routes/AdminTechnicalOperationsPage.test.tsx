import { render, screen } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { AdminTechnicalOperationsPage } from './AdminTechnicalOperationsPage'

const { feedback, get } = vi.hoisted(() => ({ feedback: { error: vi.fn() }, get: vi.fn() }))
vi.mock('../components/FeedbackDialog', () => ({ useFeedback: () => feedback }))
vi.mock('../infrastructure/http/apiClient', () => ({ apiClient: { get } }))

const createResponses = () => [
  { data: { status: 'Healthy', checks: [{ name: 'API', status: 'Healthy', description: 'Disponible' }] } },
  { data: { canConnect: true, isRelational: true, appliedMigrationCount: 12, pendingMigrationCount: 0 } },
  { data: { pendingCount: 2, deferredRetryCount: 1, leasedCount: 0, deliveredCount: 7, failedAttemptCount: 0, oldestPendingAtUtc: null } },
  { data: { totalRequests: 34, serverErrors: 0 } },
  { data: { recoveryDrillReady: true, blockingReasons: [] } },
]

afterEach(() => { feedback.error.mockReset(); get.mockReset() })

describe('AdminTechnicalOperationsPage', () => {
  it('consulta sólo resúmenes técnicos seguros y no ofrece mutaciones', async () => {
    const responses = createResponses()
    get.mockImplementation(() => Promise.resolve(responses.shift()))
    render(<AdminTechnicalOperationsPage />)
    expect(await screen.findByRole('heading', { name: 'Operación técnica local' })).toBeTruthy()
    expect(screen.getByText('Healthy')).toBeTruthy()
    expect(screen.getByText('12')).toBeTruthy()
    expect(screen.getByText(/no ejecuta migraciones ni expone secretos/i)).toBeTruthy()
    expect(screen.queryByRole('button', { name: /guardar|eliminar|ejecutar/i })).toBeNull()
    expect(get).toHaveBeenCalledTimes(5)
  })

  it('conserva los bloques que sí respondieron cuando falla una consulta', async () => {
    const responses = createResponses()
    get.mockImplementation((url: string) => {
      if (url.includes('health')) return Promise.reject(new Error('No disponible'))
      if (url.includes('database-schema')) return Promise.resolve(responses[1])
      if (url.includes('notification-outbox')) return Promise.resolve(responses[2])
      if (url.includes('metrics')) return Promise.resolve(responses[3])
      return Promise.resolve(responses[4])
    })
    render(<AdminTechnicalOperationsPage />)
    expect(await screen.findByText('Conectada')).toBeTruthy()
    expect(screen.getByText('Sin información de salud disponible.')).toBeTruthy()
    expect(feedback.error).toHaveBeenCalledWith('Parte del estado técnico no está disponible', expect.any(String))
  })
})
