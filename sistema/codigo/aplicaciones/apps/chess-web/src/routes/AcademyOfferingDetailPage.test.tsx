import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { Provider } from 'react-redux'
import { configureStore } from '@reduxjs/toolkit'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'
import { AcademyOfferingDetailPage } from './AcademyOfferingDetailPage'
import { FeedbackProvider } from '../components/FeedbackDialog'
import { store } from '../app/store'
import { authReducer } from '../features/auth/authSlice'
import { defaultUserPreferences } from '../features/auth/preferences'

const { get, post } = vi.hoisted(() => ({ get: vi.fn(), post: vi.fn() }))
get.mockResolvedValue({ data: {
  academyId: 'academy-1', academyName: 'Academia de prueba', academyDescription: '', courseId: 'course-1', courseCode: 'INI', courseName: 'Curso inicial', courseDescription: 'Bases del juego',
  offeringId: 'offering-1', offeringName: 'Grupo sábado', offeringDescription: 'Clases en vivo', startsAtUtc: '2026-12-01T12:00:00Z', endsAtUtc: '2026-12-30T12:00:00Z', amount: 120, sessionCount: 8, capacity: 12, enrolledCount: 3, schedule: 'Sábados 10:00', teacherName: 'Docente ChessFace', paymentMode: 'OneTime',
} })
vi.mock('../infrastructure/http/apiClient', () => ({ apiClient: { get, post } }))

const authenticatedStore = () => configureStore({
  reducer: { auth: authReducer },
  preloadedState: { auth: { user: { userId: 'student-1', email: 'student@local.test', displayName: 'Alumno', roles: ['Player'] }, accessToken: 'test-token', status: 'authenticated' as const, error: null, preferences: defaultUserPreferences() } },
})

const academyOwnerStore = () => configureStore({
  reducer: { auth: authReducer },
  preloadedState: { auth: { user: { userId: 'owner-1', email: 'owner@local.test', displayName: 'Propietario', roles: ['Player', 'AcademyOwner', 'Teacher'] }, accessToken: 'owner-token', status: 'authenticated' as const, error: null, preferences: defaultUserPreferences() } },
})

describe('AcademyOfferingDetailPage', () => {
  it('renders the public group detail and sends a visitor to login before enrollment', async () => {
    render(<Provider store={store}><FeedbackProvider><MemoryRouter initialEntries={['/academias/grupos/offering-1']}><Routes><Route path="/academias/grupos/:offeringId" element={<AcademyOfferingDetailPage />} /></Routes></MemoryRouter></FeedbackProvider></Provider>)
    expect(await screen.findByRole('heading', { name: 'Grupo sábado' })).toBeTruthy()
    expect(screen.getByText('Docente ChessFace')).toBeTruthy()
    expect(screen.getByText('9 vacante(s) de 12')).toBeTruthy()
    expect(screen.getAllByText('Pago único')).toHaveLength(2)
    expect(screen.getByRole('link', { name: 'Inicia sesión para inscribirte' }).getAttribute('href')).toBe('/login?returnUrl=%2Facademias%2Fgrupos%2Foffering-1')
    expect(screen.getByRole('link', { name: /Volver a Academia de prueba/ }).getAttribute('href')).toBe('/academias/academy-1')
    await waitFor(() => expect(get).toHaveBeenCalledWith('/public/academy-offerings/offering-1'))
  })

  it('shows the existing pending enrollment instead of another enrollment action', async () => {
    get.mockImplementation((path: string) => Promise.resolve({ data: path.endsWith('/enrollment-state') ? { state: 'Pending' } : {
      academyId: 'academy-1', academyName: 'Academia de prueba', academyDescription: '', courseId: 'course-1', courseCode: 'INI', courseName: 'Curso inicial', courseDescription: 'Bases del juego', offeringId: 'offering-pending', offeringName: 'Grupo pendiente', offeringDescription: '', startsAtUtc: '2026-12-01T12:00:00Z', endsAtUtc: '2026-12-30T12:00:00Z', amount: 120, sessionCount: 8, capacity: 12, enrolledCount: 3, schedule: 'Sábados 10:00', paymentMode: 'OneTime',
    } }))
    render(<Provider store={authenticatedStore()}><FeedbackProvider><MemoryRouter initialEntries={['/academias/grupos/offering-pending']}><Routes><Route path="/academias/grupos/:offeringId" element={<AcademyOfferingDetailPage />} /></Routes></MemoryRouter></FeedbackProvider></Provider>)

    expect(await screen.findByRole('heading', { name: 'Grupo pendiente' })).toBeTruthy()
    expect(await screen.findByText('Tu inscripción está siendo evaluada')).toBeTruthy()
    expect(screen.queryByRole('button', { name: 'Inscribirme' })).toBeNull()
    await waitFor(() => expect(get).toHaveBeenCalledWith('/learning/academy-offerings/offering-pending/enrollment-state'))
  })

  it('explains the owner restriction in the conditions card and offers the management action', async () => {
    get.mockImplementation((path: string) => Promise.resolve({ data: path.endsWith('/enrollment-state') ? { state: 'Owner' } : {
      academyId: 'academy-owner', academyName: 'Academia propia', academyDescription: '', courseId: 'course-owner', courseCode: 'OWN', courseName: 'Curso propio', courseDescription: 'Curso para todos los roles', offeringId: 'offering-owner', offeringName: 'Grupo propio', offeringDescription: '', startsAtUtc: '2026-12-01T12:00:00Z', endsAtUtc: '2026-12-30T12:00:00Z', amount: 0, sessionCount: 5, capacity: 12, enrolledCount: 3, schedule: 'Mañana', paymentMode: 'OneTime',
    } }))
    render(<Provider store={academyOwnerStore()}><FeedbackProvider><MemoryRouter initialEntries={['/academias/grupos/offering-owner']}><Routes><Route path="/academias/grupos/:offeringId" element={<AcademyOfferingDetailPage />} /></Routes></MemoryRouter></FeedbackProvider></Provider>)

    expect(await screen.findByRole('heading', { name: 'Grupo propio' })).toBeTruthy()
    expect(await screen.findByText('No puedes inscribirte como alumno porque eres propietario de esta academia.')).toBeTruthy()
    expect(screen.getByRole('link', { name: 'Administrar academia' })).toHaveAttribute('href', '/admin/academias/academy-owner')
    expect(screen.queryByRole('button', { name: 'Inscribirme' })).toBeNull()
  })

  it('replaces a failed academy logo with the local fallback', async () => {
    get.mockResolvedValueOnce({ data: {
      academyId: '11111111-1111-1111-1111-111111111111', academyName: 'Academia sin logo', academyDescription: '', academyLogoPath: '/uploads/academies/11111111111111111111111111111111/logo.png', courseId: 'course-1', courseCode: 'INI', courseName: 'Curso inicial', courseDescription: '', offeringId: 'offering-logo', offeringName: 'Grupo con logo', offeringDescription: '', startsAtUtc: '2026-12-01T12:00:00Z', endsAtUtc: '2026-12-30T12:00:00Z', amount: 0, sessionCount: 1, capacity: 0, enrolledCount: 0, schedule: '', paymentMode: 'OneTime',
    } })
    const view = render(<Provider store={store}><FeedbackProvider><MemoryRouter initialEntries={['/academias/grupos/offering-logo']}><Routes><Route path="/academias/grupos/:offeringId" element={<AcademyOfferingDetailPage />} /></Routes></MemoryRouter></FeedbackProvider></Provider>)

    const image = await view.findByRole('img', { name: 'Logo de Academia sin logo' })
    fireEvent.error(image)
    expect(screen.getByRole('img', { name: 'Sin imagen para Academia sin logo' })).toBeTruthy()
  })
})
