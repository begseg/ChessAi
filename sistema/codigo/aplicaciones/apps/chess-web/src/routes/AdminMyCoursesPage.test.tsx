import { fireEvent, render, screen } from '@testing-library/react'
import { createMemoryRouter, MemoryRouter, RouterProvider } from 'react-router-dom'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { AdminMyCoursesPage } from './AdminMyCoursesPage'

const { auth, feedback, get } = vi.hoisted(() => ({ auth: { user: { roles: ['Player'] } }, feedback: { error: vi.fn() }, get: vi.fn() }))
vi.mock('../app/hooks', () => ({ useAppSelector: (selector: (state: unknown) => unknown) => selector({ auth }) }))
vi.mock('../components/FeedbackDialog', () => ({ useFeedback: () => feedback }))
vi.mock('../infrastructure/http/apiClient', () => ({ apiClient: { get } }))

afterEach(() => { auth.user = { roles: ['Player'] }; feedback.error.mockReset(); get.mockReset() })

describe('AdminMyCoursesPage', () => {
  it('muestra el resumen personal de matrículas sin exponer administración', async () => {
    get.mockImplementation((path: string) => path === '/learning/mine'
      ? Promise.resolve({ data: [{ enrollmentId: 'enrollment-1', academyName: 'Academia Norte', courseName: 'Táctica', offeringName: 'Grupo A', startsAtUtc: '2026-11-10T12:00:00Z', endsAtUtc: '2026-12-10T12:00:00Z', availableSessions: 4, sessions: [{ id: 'session-1', startsAtUtc: '2026-11-12T12:00:00Z', endsAtUtc: '2026-11-12T13:00:00Z', status: 'Scheduled', assignments: [] }], content: [{ categories: [{ activities: [{ sheets: [{ id: 'sheet-1' }] }] }] }] }] })
      : Promise.resolve({ data: [] }))
    render(<MemoryRouter><AdminMyCoursesPage /></MemoryRouter>)
    expect(await screen.findByRole('heading', { name: 'Mis cursos' })).toBeTruthy()
    expect(screen.getByText('Academia Norte')).toBeTruthy()
    expect(screen.getByText('1 ficha de contenido')).toBeTruthy()
    expect(screen.getByText('Academia Norte').closest('tr')).toHaveAttribute('tabindex', '0')
    expect(screen.queryByRole('link', { name: 'Abrir curso' })).toBeNull()
    expect(screen.queryByText('Nuevo curso')).toBeNull()
  })

  it('muestra un grupo docente sin sesiones y abre su programación para el propietario', async () => {
    auth.user = { roles: ['Player', 'Teacher', 'AcademyOwner'] }
    get.mockImplementation((path: string) => path === '/teaching/groups'
      ? Promise.resolve({ data: [{ offeringId: 'offering-1', academyId: 'academy-1', academyName: 'Academia propia', courseId: 'course-1', courseName: 'Curso de principiantes', offeringName: 'Prueba de aula virtual', startsAtUtc: '2026-12-01T12:00:00Z', endsAtUtc: '2026-12-20T12:00:00Z', sessionCount: 5, sessions: [] }] })
      : Promise.resolve({ data: [] }))
    const router = createMemoryRouter([
      { path: '/admin/mis-cursos', element: <AdminMyCoursesPage /> },
      { path: '/admin/aula-virtual/configurar', element: <p>Editor contextual del aula</p> },
    ], { initialEntries: ['/admin/mis-cursos'] })

    render(<RouterProvider router={router} />)

    expect(await screen.findByText('Curso de principiantes')).toBeTruthy()
    expect(screen.getByText('Docente')).toBeTruthy()
    expect(screen.getByText('0 de 5 programadas')).toBeTruthy()
    fireEvent.click(screen.getByText('Curso de principiantes').closest('tr')!)
    expect(await screen.findByText('Editor contextual del aula')).toBeTruthy()
    expect(router.state.location.search).toContain('offeringId=offering-1')
    expect(router.state.location.search).toContain('returnTo=%2Fadmin%2Fmis-cursos')
  })
})
