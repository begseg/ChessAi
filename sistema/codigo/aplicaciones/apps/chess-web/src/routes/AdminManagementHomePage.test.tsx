import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { Provider } from 'react-redux'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { store } from '../app/store'
import { sessionExpired, sessionProfileUpdated } from '../features/auth/authSlice'
import { AdminManagementHomePage } from './AdminManagementHomePage'

const { get, post } = vi.hoisted(() => ({ get: vi.fn(), post: vi.fn() }))

vi.mock('../infrastructure/http/apiClient', () => ({
  apiClient: { get, post },
  requestErrorDetail: vi.fn(),
  setAccessToken: vi.fn(),
}))

describe('AdminManagementHomePage', () => {
  beforeEach(() => {
    get.mockImplementation((url: string) => Promise.resolve({ data: url === '/management/countries' ? [{ id: 'country-pe', code: 'PE', name: 'Perú' }] : [] }))
    post.mockResolvedValue({ data: { id: 'academy-created', code: '000001', name: 'Academia completa', description: '', isActive: false } })
    store.dispatch(sessionProfileUpdated({ userId: 'player-1', email: 'player@local.test', displayName: 'Jugador', roles: ['Player'] }))
  })

  afterEach(() => {
    store.dispatch(sessionExpired())
    vi.clearAllMocks()
  })

  it('ofrece crear la primera academia sin mostrar recursos ajenos', async () => {
    render(
      <Provider store={store}>
        <MemoryRouter>
          <AdminManagementHomePage />
        </MemoryRouter>
      </Provider>,
    )

    expect(await screen.findByRole('button', { name: 'Crear mi academia' })).toBeInTheDocument()
    expect(screen.getByText('No tienes matrículas activas. Explora el catálogo público para encontrar una academia o un curso.')).toBeInTheDocument()
    expect(get).toHaveBeenCalledWith('/management/academies')
    expect(get).toHaveBeenCalledWith('/learning/mine')
    expect(get).toHaveBeenCalledWith('/management/countries')
  })

  it('permite crear otra academia cuando el propietario ya tiene una propia', async () => {
    get.mockImplementation((url: string) => Promise.resolve({ data: url === '/management/academies'
      ? [{ id: 'academy-1', code: '000001', name: 'Academia propia', description: '', isActive: true }]
      : [] }))

    render(
      <Provider store={store}>
        <MemoryRouter>
          <AdminManagementHomePage />
        </MemoryRouter>
      </Provider>,
    )

    expect(await screen.findByText('Academia propia')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Crear otra academia' })).toBeInTheDocument()
  })

  it('abre directamente el formulario cuando llega desde Academias del frontoffice', async () => {
    render(
      <Provider store={store}>
        <MemoryRouter initialEntries={['/admin/mi-gestion?crear=academia']}>
          <AdminManagementHomePage />
        </MemoryRouter>
      </Provider>,
    )

    expect(await screen.findByRole('heading', { name: 'Crea tu espacio de gestión' })).toBeInTheDocument()
    expect(screen.getByLabelText('Nombre de la academia')).toBeInTheDocument()
    expect(screen.getByLabelText('País')).toBeInTheDocument()
    expect(screen.getByLabelText('Enlace web')).toBeInTheDocument()
    expect(screen.getByLabelText('Logo (PNG, JPG o WebP; máx. 5 MB)')).toBeInTheDocument()
    expect(screen.getByLabelText('Nombres')).toBeInTheDocument()
    expect(screen.getByLabelText('Correo institucional')).toBeInTheDocument()
    expect(screen.getByLabelText('Titular de la cuenta')).toBeInTheDocument()
  })

  it('envía todos los datos ingresados al crear la academia', async () => {
    render(<Provider store={store}><MemoryRouter initialEntries={['/admin/mi-gestion?crear=academia']}><AdminManagementHomePage /></MemoryRouter></Provider>)

    await screen.findByRole('heading', { name: 'Crea tu espacio de gestión' })
    fireEvent.change(screen.getByLabelText('Nombre de la academia'), { target: { value: 'Academia completa' } })
    fireEvent.change(screen.getByLabelText('País'), { target: { value: 'country-pe' } })
    fireEvent.change(screen.getByLabelText('Enlace web'), { target: { value: 'https://academia.example.test' } })
    fireEvent.change(screen.getByLabelText('Nombres'), { target: { value: 'Ana' } })
    fireEvent.change(screen.getByLabelText('Apellidos'), { target: { value: 'Pérez' } })
    fireEvent.change(screen.getByLabelText('Correo institucional'), { target: { value: 'contacto@academia.test' } })
    fireEvent.change(screen.getByLabelText('Titular de la cuenta'), { target: { value: 'Academia Completa SAC' } })
    fireEvent.change(screen.getByLabelText('Código interbancario (CCI)'), { target: { value: '00212345678901234567' } })
    fireEvent.click(screen.getByRole('button', { name: 'Crear academia' }))

    await waitFor(() => expect(post).toHaveBeenCalledWith('/management/academies', expect.objectContaining({
      name: 'Academia completa',
      countryId: 'country-pe',
      websiteUrl: 'https://academia.example.test',
      contactFirstName: 'Ana',
      contactLastName: 'Pérez',
      contactEmail: 'contacto@academia.test',
      accountHolder: 'Academia Completa SAC',
      interbankCode: '00212345678901234567',
    })))
  })
})
