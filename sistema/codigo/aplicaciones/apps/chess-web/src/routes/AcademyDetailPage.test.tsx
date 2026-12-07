import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { Provider } from 'react-redux'
import { configureStore } from '@reduxjs/toolkit'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'
import { AcademyDetailPage } from './AcademyDetailPage'
import { FeedbackProvider } from '../components/FeedbackDialog'
import { PublicLayout } from '../layouts/PublicLayout'
import { store } from '../app/store'
import { authReducer } from '../features/auth/authSlice'
import { defaultUserPreferences } from '../features/auth/preferences'

const { get, post, setAccessToken } = vi.hoisted(() => ({ get: vi.fn<(...args: unknown[]) => Promise<{ data: unknown }>>(() => Promise.resolve({ data: {
  academy: { academyId: 'academy-1', name: 'Academia de prueba', description: 'Aprende ajedrez' },
  courses: [{ courseId: 'course-1', code: 'INICIAL', name: 'Curso inicial', description: 'Contenido', groups: ['Grupo mañana', 'Grupo tarde'] }],
  offerings: [{ offeringId: 'offering-1', courseName: 'Curso inicial', offeringName: 'Edición de verano', offeringDescription: 'Clases en vivo', startsAtUtc: '2026-12-01T12:00:00Z', endsAtUtc: '2026-12-30T12:00:00Z', amount: 120, sessionCount: 8, capacity: 12, enrolledCount: 3, schedule: 'Sábados 10:00' }],
  tournaments: [] as Array<{ tournamentId: string; code: string; name: string; type: string; gameMode: string; variant: string; initialSeconds: number; incrementSeconds: number; rounds: number; maximumPlayers: number; registeredPlayers: number; status: string; startsAtUtc: string; endsAtUtc: string }>,
} })), post: vi.fn(), setAccessToken: vi.fn() }))

vi.mock('../infrastructure/http/apiClient', () => ({ apiClient: { get, post }, setAccessToken }))

const authenticatedStore = () => configureStore({
  reducer: { auth: authReducer },
  preloadedState: { auth: { user: { userId: 'student-1', email: 'student@local.test', displayName: 'Alumno', roles: ['Player'] }, accessToken: 'test-token', status: 'authenticated' as const, error: null, preferences: defaultUserPreferences() } },
})

function renderDetail(route: string) {
  return render(<Provider store={store}><FeedbackProvider><MemoryRouter initialEntries={[route]}><Routes><Route path="/academias/:academyId" element={<AcademyDetailPage />} /></Routes></MemoryRouter></FeedbackProvider></Provider>)
}

describe('AcademyDetailPage', () => {
  it('shows only courses initially and reveals their offered groups after selecting a course', async () => {
    renderDetail('/academias/academy-1')

    expect(await screen.findByRole('heading', { name: 'Academia de prueba' })).toBeTruthy()
    await waitFor(() => expect(document.title).toBe('Academia de prueba | ChessFace'))
    expect(screen.getByRole('heading', { name: 'Cursos disponibles' })).toBeTruthy()
    expect(screen.getByRole('button', { name: /Curso inicial/ })).toHaveAttribute('aria-expanded', 'false')
    expect(screen.queryByText('Edición de verano')).toBeNull()

    fireEvent.click(screen.getByRole('button', { name: /Curso inicial/ }))

    expect(screen.getByRole('button', { name: /Curso inicial/ })).toHaveAttribute('aria-expanded', 'true')
    expect(screen.getByText('Edición de verano')).toBeTruthy()
    expect(screen.getByText('9 de 12')).toBeTruthy()
    expect(screen.getByText('Sesiones')).toBeTruthy()
    expect(screen.getByText('8')).toBeTruthy()
    expect(screen.getByRole('link', { name: 'Ver detalle e inscripción' }).getAttribute('href')).toBe('/academias/grupos/offering-1')
    expect(screen.getByRole('link', { name: /Volver/ }).getAttribute('href')).toBe('/academias')
    await waitFor(() => expect(get).toHaveBeenCalledWith('/public/academies/academy-1'))
  })

  it('does not show an internal ChessFace contact in the public academy detail', async () => {
    get.mockResolvedValueOnce({ data: {
      academy: { academyId: 'academy-contact', name: 'Academia con contacto', description: '' }, courses: [], offerings: [], tournaments: [],
    } })
    renderDetail('/academias/academy-contact')

    expect(await screen.findByRole('heading', { name: 'Academia con contacto' })).toBeTruthy()
    expect(screen.queryByText('Contacto ChessFace')).toBeNull()
  })

  it('replaces a failed public academy logo with the local visual fallback', async () => {
    get.mockResolvedValueOnce({ data: {
      academy: { academyId: '11111111-1111-1111-1111-111111111111', name: 'Academia sin imagen', description: '', logoPath: '/uploads/academies/11111111111111111111111111111111/logo.png' } as never, courses: [], offerings: [], tournaments: [],
    } })
    const view = renderDetail('/academias/11111111-1111-1111-1111-111111111111')

    const image = await view.findByRole('img', { name: 'Logo de Academia sin imagen' })
    fireEvent.error(image)
    expect(screen.getByRole('img', { name: 'Sin imagen para Academia sin imagen' })).toBeTruthy()
    expect(view.container.querySelector('img[src="/uploads/academies/11111111111111111111111111111111/logo.png"]')).toBeNull()
  })

  it('muestra los torneos públicos ligados a la academia y conserva su ruta de inscripción', async () => {
    get.mockResolvedValueOnce({ data: {
      academy: { academyId: 'academy-tournament', name: 'Academia competitiva', description: '' }, courses: [], offerings: [],
      tournaments: [{ tournamentId: 'tournament-1', code: 'COPA-01', name: 'Copa de academia', type: 'Swiss', gameMode: 'Standard', variant: 'standard', initialSeconds: 600, incrementSeconds: 5, rounds: 3, maximumPlayers: 16, registeredPlayers: 4, status: 'Scheduled', startsAtUtc: '2026-12-01T12:00:00Z', endsAtUtc: '2026-12-01T18:00:00Z' }],
    } })
    renderDetail('/academias/academy-tournament')

    expect(await screen.findByRole('heading', { name: 'Torneos de la academia' })).toBeTruthy()
    expect(screen.getByText('Copa de academia')).toBeTruthy()
    expect(screen.getByRole('link', { name: 'Ver torneo' }).getAttribute('href')).toBe('/torneos/tournament-1')
  })

  it('preserves the legacy academy video CTA safely and makes an offered group navigable', async () => {
    get.mockResolvedValueOnce({ data: {
      academy: { academyId: 'academy-video', name: 'Academia audiovisual', description: '', websiteUrl: 'https://video.example.test/academy' } as never, tournaments: [],
      courses: [{ courseId: 'course-video', code: 'VIDEO', name: 'Curso audiovisual', description: '', groups: ['Grupo de video'] }],
      offerings: [{ offeringId: 'offering-video', courseName: 'Curso audiovisual', offeringName: 'Grupo de video', offeringDescription: '', startsAtUtc: '2026-12-01T12:00:00Z', endsAtUtc: '2026-12-30T12:00:00Z', amount: 0, sessionCount: 1, capacity: 0, enrolledCount: 0, schedule: '' }],
    } })
    renderDetail('/academias/academy-video')

    expect(await screen.findByRole('heading', { name: 'Academia audiovisual' })).toBeTruthy()
    expect(screen.getByRole('link', { name: 'Ver presentación de la academia' })).toHaveAttribute('href', 'https://video.example.test/academy')
    expect(screen.queryByText('Grupo de video')).toBeNull()
    fireEvent.click(screen.getByRole('button', { name: /Curso audiovisual/ }))
    expect(screen.getByRole('heading', { name: 'Grupo de video' })).toBeTruthy()
    expect(screen.getByRole('link', { name: 'Ver detalle e inscripción' })).toHaveAttribute('href', '/academias/grupos/offering-video')
  })

  it('does not render a non-http academy presentation link', async () => {
    get.mockResolvedValueOnce({ data: { academy: { academyId: 'academy-unsafe-video', name: 'Academia segura', description: '', websiteUrl: 'javascript:alert(1)' } as never, courses: [], offerings: [], tournaments: [] } })
    renderDetail('/academias/academy-unsafe-video')

    expect(await screen.findByRole('heading', { name: 'Academia segura' })).toBeTruthy()
    expect(screen.queryByRole('link', { name: 'Ver presentación de la academia' })).toBeNull()
  })

  it('no ofrece inscripción para una edición sin vacantes', async () => {
    get.mockResolvedValueOnce({ data: {
      academy: { academyId: 'academy-full', name: 'Academia completa', description: '' }, courses: [{ courseId: 'course-full', code: 'FULL', name: 'Curso lleno', description: '', groups: [] }], tournaments: [],
      offerings: [{ offeringId: 'offering-full', courseName: 'Curso lleno', offeringName: 'Edición completa', offeringDescription: '', startsAtUtc: '2026-12-01T12:00:00Z', endsAtUtc: '2026-12-30T12:00:00Z', amount: 120, sessionCount: 4, capacity: 2, enrolledCount: 2, schedule: '' }],
    } })
    renderDetail('/academias/academy-full')

    expect(await screen.findByRole('heading', { name: 'Academia completa' })).toBeTruthy()
    fireEvent.click(screen.getByRole('button', { name: /Curso lleno/ }))
    expect(screen.getByText('Cupo completo')).toBeTruthy()
    expect(screen.getByRole('link', { name: 'Ver detalle' })).toHaveAttribute('href', '/academias/grupos/offering-full')
  })

  it('se monta bajo una única región principal del shell público', async () => {
    render(<Provider store={store}><MemoryRouter initialEntries={['/academias/academy-1']}><FeedbackProvider><Routes><Route element={<PublicLayout />}><Route path="/academias/:academyId" element={<AcademyDetailPage />} /></Route></Routes></FeedbackProvider></MemoryRouter></Provider>)

    expect(await screen.findByRole('heading', { name: 'Academia de prueba' })).toBeTruthy()
    expect(screen.getAllByRole('main')).toHaveLength(1)
  })

  it('keeps the originating academy search while returning to the directory', async () => {
    renderDetail('/academias/academy-1?buscar=estrategia&pagina=2')

    expect(await screen.findByRole('heading', { name: 'Academia de prueba' })).toBeTruthy()
    expect(screen.getByRole('link', { name: /Volver/ }).getAttribute('href')).toBe('/academias?buscar=estrategia&pagina=2')
    fireEvent.click(screen.getByRole('button', { name: /Curso inicial/ }))
    expect(screen.getByRole('link', { name: 'Ver detalle e inscripción' }).getAttribute('href')).toBe('/academias/grupos/offering-1')
  })

  it('distinguishes a temporary detail failure and allows the visitor to retry', async () => {
    const callCount = get.mock.calls.length
    get.mockRejectedValueOnce(new Error('offline')).mockResolvedValueOnce({ data: {
      academy: { academyId: 'academy-1', name: 'Academia recuperada', description: '' }, courses: [], offerings: [], tournaments: [],
    } })
    renderDetail('/academias/academy-1')

    expect(await screen.findByRole('heading', { name: 'No se pudo cargar la academia' })).toBeTruthy()
    fireEvent.click(screen.getByRole('button', { name: 'Reintentar' }))
    await waitFor(() => expect(get.mock.calls).toHaveLength(callCount + 2))
    expect(await screen.findByRole('heading', { name: 'Academia recuperada' })).toBeTruthy()
  })

  it('permite unirse a una academia aunque no tenga cursos u ofertas', async () => {
    get.mockImplementation((...args: unknown[]) => {
      const path = typeof args[0] === 'string' ? args[0] : ''
      return Promise.resolve({ data: path.endsWith('/membership-state') ? { state: 'Available' } : {
        academy: { academyId: 'academy-open', name: 'Academia abierta', description: 'Comunidad abierta' }, courses: [], offerings: [], tournaments: [],
      } })
    })
    post.mockResolvedValueOnce({ data: { academyId: 'academy-open' } })
    render(<Provider store={authenticatedStore()}><FeedbackProvider><MemoryRouter initialEntries={['/academias/academy-open']}><Routes><Route path="/academias/:academyId" element={<AcademyDetailPage />} /></Routes></MemoryRouter></FeedbackProvider></Provider>)

    expect(await screen.findByRole('heading', { name: 'Academia abierta' })).toBeTruthy()
    expect(screen.queryByRole('link', { name: 'Explorar academias' })).toBeNull()
    fireEvent.click(await screen.findByRole('button', { name: 'Unirme a la academia' }))
    await waitFor(() => expect(post).toHaveBeenCalledWith('/learning/academies/academy-open/join'))
    expect(await screen.findByText('Ya perteneces a esta academia')).toBeTruthy()
  })
})
