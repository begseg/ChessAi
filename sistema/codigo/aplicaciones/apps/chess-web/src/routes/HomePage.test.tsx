import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { Provider } from 'react-redux'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { store } from '../app/store'
import { sessionExpired } from '../features/auth/authSlice'
import { sessionProfileUpdated } from '../features/auth/authSlice'
import { HomePage } from './HomePage'
import { PublicLayout } from '../layouts/PublicLayout'
import { FeedbackProvider } from '../components/FeedbackDialog'

const { get, setAccessToken } = vi.hoisted(() => ({
  get: vi.fn<(path: string) => Promise<{ data: unknown }>>(() => Promise.resolve({ data: [] })),
  setAccessToken: vi.fn(),
}))
vi.mock('../infrastructure/http/apiClient', () => ({ apiClient: { get }, setAccessToken }))

describe('HomePage', () => {
  afterEach(() => { cleanup(); store.dispatch(sessionExpired()); get.mockReset(); get.mockResolvedValue({ data: [] }); setAccessToken.mockClear() })

  it('reproduce la jerarquía inicial de ChessInicio y mantiene los destinos heredados', () => {
    const view = render(<Provider store={store}><MemoryRouter><HomePage /></MemoryRouter></Provider>)

    expect(view.container.querySelector('.legacy-home-atmosphere')).toBeNull()
    expect(view.container.querySelector('.chess-inicio-page > .xt-cont-body > .xt-titulo-principal')).toBeInTheDocument()
    expect(view.container.querySelector('.chess-inicio-page > .xt-cont-body > .xt-seccion')).toBeInTheDocument()
    expect(view.container.querySelector('.xt-opciones .xt-cont-options')).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: 'Lleva tu ajedrez al siguiente nivel' })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: /Jugar/i })).toHaveAttribute('href', '/jugar')
    expect(screen.getByRole('link', { name: /Puzzles/i })).toHaveAttribute('href', '/entrenar')
    expect(screen.getByRole('link', { name: /Estudia/i })).toHaveAttribute('href', '/estudios')
    expect(screen.getByRole('link', { name: /Busca más academias/i })).toHaveAttribute('href', '/academias')
    expect(view.container.querySelector('.xt-seccion-academias .xt-cont-academias')).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: 'Top del momento' })).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: '¡Mira y aprende!' })).toBeInTheDocument()
  })

  it('usa la única región principal global cuando se monta dentro del shell público', () => {
    render(<Provider store={store}><FeedbackProvider><MemoryRouter initialEntries={['/inicio']}><Routes><Route element={<PublicLayout />}><Route path="/inicio" element={<HomePage />} /></Route></Routes></MemoryRouter></FeedbackProvider></Provider>)

    expect(screen.getAllByRole('main')).toHaveLength(1)
    expect(screen.getByRole('main')).toHaveAttribute('id', 'main-content')
  })

  it('conserva el encabezado fijo del template para un usuario autenticado', () => {
    get.mockResolvedValueOnce({ data: [{ enrollmentId: 'enrollment-1', academyName: 'Academia local', courseName: 'Curso inicial', offeringName: 'Grupo de mañana', availableSessions: 3 }] })
    store.dispatch(sessionProfileUpdated({ userId: 'owner', email: 'owner@local.test', displayName: 'Ana', roles: ['Player', 'AcademyOwner', 'Teacher'] }))
    render(<Provider store={store}><MemoryRouter><HomePage /></MemoryRouter></Provider>)
    expect(screen.getByRole('heading', { name: 'Lleva tu ajedrez al siguiente nivel' })).toBeInTheDocument()
    expect(screen.queryByRole('link', { name: /Backoffice/i })).not.toBeInTheDocument()
  })

  it('muestra las academias como las tarjetas de imagen, nombre y descripción del template', async () => {
    const academyName = 'Academia Internacional de Formación Táctica y Alto Rendimiento'
    get.mockResolvedValueOnce({ data: [{ enrollmentId: 'enrollment-2', academyName, academyLogoPath: '/uploads/academies/tactica/logo.webp', academyDescription: 'Entrenamiento táctico', courseName: 'Táctica I', offeringName: 'Noches', availableSessions: 2 }] })
    store.dispatch(sessionProfileUpdated({ userId: 'student', email: 'student@local.test', displayName: 'Luis', roles: ['Player'] }))
    render(<Provider store={store}><MemoryRouter><HomePage /></MemoryRouter></Provider>)

    const academyTitle = await screen.findByText(academyName)
    expect(academyTitle).toHaveAttribute('title', academyName)
    expect(academyTitle).toHaveClass('xt-academia-title')
    expect(screen.getByRole('img', { name: `Logo de ${academyName}` })).toHaveAttribute('src', '/uploads/academies/tactica/logo.webp')
    expect(screen.getByText('Entrenamiento táctico')).toBeInTheDocument()
    expect(screen.queryByText('Táctica I')).not.toBeInTheDocument()
    expect(screen.getByRole('link', { name: new RegExp(academyName, 'i') })).toHaveAttribute('href', '/academias/enrollment-2')
    expect(get).toHaveBeenCalledWith('/learning/mine')
  })

  it('no mezcla el progreso ni el aula dentro de Inicio', async () => {
    get.mockResolvedValueOnce({ data: [{ enrollmentId: 'enrollment-progress', academyName: 'Academia táctica', courseName: 'Táctica II', offeringName: 'Tardes', availableSessions: 1, sessions: [{ id: 'classroom-open', startsAtUtc: '2026-11-09T15:00:00Z', status: 'Open' }], content: [{ categories: [{ activities: [{ sheets: [{ completed: true }, { completed: false }, { completed: true }] }] }] }] }] })
    store.dispatch(sessionProfileUpdated({ userId: 'student-progress', email: 'progress@local.test', displayName: 'María', roles: ['Player'] }))
    render(<Provider store={store}><MemoryRouter><HomePage /></MemoryRouter></Provider>)

    expect(await screen.findByText('Academia táctica')).toBeInTheDocument()
    expect(screen.queryByText('Progreso del curso: 2/3 contenido(s) completado(s)')).not.toBeInTheDocument()
    expect(screen.queryByText('Aula abierta ahora')).not.toBeInTheDocument()
  })

  it('conserva sólo el acceso a buscar academias si no hay matrículas cargadas', async () => {
    get.mockImplementation((path: string) => path === '/learning/mine' ? Promise.reject(new Error('offline')) : Promise.resolve({ data: [] }))
    store.dispatch(sessionProfileUpdated({ userId: 'student-recovery', email: 'student@local.test', displayName: 'Laura', roles: ['Player'] }))
    render(<Provider store={store}><MemoryRouter><HomePage /></MemoryRouter></Provider>)

    await waitFor(() => expect(get).toHaveBeenCalledWith('/learning/mine'))
    expect(screen.getByRole('link', { name: 'Busca más academias' })).toBeInTheDocument()
    expect(screen.queryByText('No se pudieron cargar tus academias.')).not.toBeInTheDocument()
  })

  it('proyecta el detalle expandible de anuncios y la transmisión embebida segura de ChessInicio', async () => {
    get.mockImplementation((path: string) => {
      if (path === '/learning/mine') return Promise.resolve({ data: [] })
      if (path.endsWith('/announcements')) return Promise.resolve({ data: [{ id: 'announcement-1', title: 'Arena semanal', shortDescription: 'Inscripciones abiertas', description: 'Torneo abierto todos los sábados.', endsAtUtc: '2026-12-31T00:00:00Z', imagePath: null }] })
      return Promise.resolve({ data: [{ id: 'broadcast-1', title: 'Final en vivo', description: 'Sigue la partida.', linkUrl: 'https://example.test/live', imagePath: null }] })
    })
    render(<Provider store={store}><MemoryRouter><HomePage /></MemoryRouter></Provider>)

    expect(await screen.findByText('Arena semanal')).toBeInTheDocument()
    expect(screen.getByText('Inscripciones abiertas')).toBeInTheDocument()
    const announcement = screen.getByRole('button', { name: /Arena semanal/i })
    expect(announcement).toHaveAttribute('aria-expanded', 'false')
    fireEvent.click(announcement)
    expect(announcement).toHaveAttribute('aria-expanded', 'true')
    expect(announcement.closest('.xt-destacado')).toHaveClass('xt-expanded')
    expect(screen.getByText('Torneo abierto todos los sábados.')).toBeInTheDocument()
    expect(screen.getByText(/Válido hasta/i)).toBeInTheDocument()
    expect(screen.getByTitle('Transmisión: Final en vivo')).toHaveAttribute('src', 'https://example.test/live')
    expect(screen.queryByRole('link', { name: /Final en vivo/i })).not.toBeInTheDocument()
  })

  it('mantiene el contenedor de transmisiones del template aun sin contenido remoto', async () => {
    render(<Provider store={store}><MemoryRouter><HomePage /></MemoryRouter></Provider>)

    expect(await screen.findByRole('heading', { name: '¡Mira y aprende!' })).toBeInTheDocument()
    expect(document.querySelector('.xt-seccion-transmision > .xt-cont-sect > .xt-cont-transmision')).toBeInTheDocument()
  })
})
