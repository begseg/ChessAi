import { render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { AdminTechnicalConfigurationPage } from './AdminTechnicalConfigurationPage'

const { feedback, get } = vi.hoisted(() => ({ feedback: { error: vi.fn() }, get: vi.fn() }))
vi.mock('../components/FeedbackDialog', () => ({ useFeedback: () => feedback }))
vi.mock('../infrastructure/http/apiClient', () => ({ apiClient: { get } }))

afterEach(() => { feedback.error.mockReset(); get.mockReset() })

describe('AdminTechnicalConfigurationPage', () => {
  it('muestra entidades como catálogo seguro y no como editor genérico', async () => {
    get.mockResolvedValue({ data: [{ code: 'identity', name: 'Identidad', description: 'Usuarios y roles.', access: 'Seguridad', route: '/admin/usuarios' }] })
    render(<MemoryRouter><AdminTechnicalConfigurationPage section="entities" /></MemoryRouter>)
    expect(await screen.findByRole('heading', { name: 'Entidades' })).toBeTruthy()
    expect(screen.getByText('Identidad')).toBeTruthy()
    expect(screen.getByRole('link', { name: 'Abrir' })).toHaveAttribute('href', '/admin/usuarios')
    expect(screen.queryByRole('button', { name: /editar|guardar|eliminar/i })).toBeNull()
  })

  it('muestra aplicación sin secretos ni valores de configuración', async () => {
    get.mockResolvedValue({ data: { environment: 'Development', applicationVersion: '1.2.3.4', runtime: '.NET 10', isDevelopment: true } })
    render(<MemoryRouter><AdminTechnicalConfigurationPage section="application" /></MemoryRouter>)
    expect(await screen.findByRole('heading', { name: 'Aplicación' })).toBeTruthy()
    expect(screen.getByText('Development')).toBeTruthy()
    expect(screen.getByText(/no expone cadenas de conexión/i)).toBeTruthy()
  })
})
