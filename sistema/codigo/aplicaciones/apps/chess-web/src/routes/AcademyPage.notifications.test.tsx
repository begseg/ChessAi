import { act, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { AcademyPage } from './AcademyPage'

const { auth, connection, feedback, get, post, toggleMicrophone } = vi.hoisted(() => ({
  auth: { user: { userId: 'student', roles: ['Player'] }, accessToken: 'local-access-token' },
  feedback: { error: vi.fn(), info: vi.fn(), success: vi.fn(), warning: vi.fn(), confirm: vi.fn().mockResolvedValue(true) },
  connection: {
    on: vi.fn(),
    off: vi.fn(),
    onreconnected: vi.fn(),
    onclose: vi.fn(),
    invoke: vi.fn().mockResolvedValue(undefined),
    start: vi.fn().mockResolvedValue(undefined),
    stop: vi.fn().mockResolvedValue(undefined),
  },
  get: vi.fn<(path: string) => Promise<{ data: unknown }>>((path: string) => {
    if (path === '/learning/mine' || path === '/public/academy-offerings' || path === '/public/academies' || path === '/notifications') {
      return Promise.resolve({ data: [] })
    }
    return Promise.reject(new Error(`Unexpected GET ${path}`))
  }),
  post: vi.fn<(path: string, body?: unknown) => Promise<{ data: unknown }>>(() => Promise.resolve({ data: { status: 'Active', availableSessions: 1 } })),
  toggleMicrophone: vi.fn(),
}))

vi.mock('@microsoft/signalr', () => ({
  HubConnectionBuilder: class {
    withUrl() { return this }
    withAutomaticReconnect() { return this }
    configureLogging() { return this }
    build() { return connection }
  },
  LogLevel: { Warning: 2 },
}))

vi.mock('../app/hooks', () => ({
  useAppSelector: (selector: (state: unknown) => unknown) => selector({ auth: { ...auth, preferences: { boardOrientation: 'white', autoQueenPromotion: false } } }),
}))
vi.mock('../components/FeedbackDialog', () => ({
  useFeedback: () => feedback,
}))
vi.mock('../infrastructure/http/apiClient', () => ({ apiClient: { get, post } }))
vi.mock('../features/classroom/JitsiMeetingPanel', async () => {
  const React = await import('react')
  return {
    JitsiMeetingPanel: React.forwardRef(({ session, onConnected }: { session: { id: string }; onConnected?: () => void }, ref) => {
      React.useImperativeHandle(ref, () => ({ toggleMicrophone }))
      React.useEffect(() => { onConnected?.() }, [onConnected])
      return <div data-testid="meeting-panel">Aula {session.id}</div>
    }),
  }
})

afterEach(() => {
  window.sessionStorage.clear()
  auth.user = { userId: 'student', roles: ['Player'] }
  auth.accessToken = 'local-access-token'
  get.mockClear()
  post.mockClear()
  feedback.error.mockClear()
  feedback.info.mockClear()
  feedback.success.mockClear()
  feedback.warning.mockClear()
  feedback.confirm.mockClear().mockResolvedValue(true)
  connection.on.mockClear()
  connection.off.mockClear()
  connection.onreconnected.mockClear()
  connection.onclose.mockClear()
  connection.invoke.mockReset().mockResolvedValue(undefined)
  connection.start.mockClear()
  connection.stop.mockClear()
  toggleMicrophone.mockClear()
})

describe('AcademyPage notification recovery', () => {
  it('does not remind the student about free-access classrooms', async () => {
    const startsAtUtc = new Date(Date.now() + 5 * 60_000).toISOString()
    const endsAtUtc = new Date(Date.now() + 65 * 60_000).toISOString()
    get.mockImplementation((path: string) => {
      if (path === '/learning/mine') return Promise.resolve({ data: [
        {
          enrollmentId: 'enrollment-scheduled', offeringId: 'offering-scheduled', academyId: 'academy', academyName: 'Academia', courseName: 'Curso programado', offeringName: 'Grupo programado', availableSessions: 1, isFreeCourse: false, classroomMode: 'Scheduled', content: [],
          sessions: [{ id: 'session-scheduled', startsAtUtc, endsAtUtc, status: 'Scheduled', meetingUrl: '', joinedAtUtc: null, leftAtUtc: null, assignments: [] }],
        },
        {
          enrollmentId: 'enrollment-free-access', offeringId: 'offering-free-access', academyId: 'academy', academyName: 'Academia', courseName: 'Curso con acceso libre', offeringName: 'Grupo libre', availableSessions: 1, isFreeCourse: false, classroomMode: 'Free', content: [],
          sessions: [{ id: 'session-free-access', startsAtUtc, endsAtUtc, status: 'Scheduled', meetingUrl: '', joinedAtUtc: null, leftAtUtc: null, assignments: [] }],
        },
      ] })
      if (path === '/notifications' || path === '/public/academy-offerings') return Promise.resolve({ data: [] })
      if (path.startsWith('/public/academy-directory')) return Promise.resolve({ data: { items: [], page: 1, pageSize: 6, totalCount: 0, totalPages: 1 } })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })

    render(<MemoryRouter initialEntries={['/academias']}><AcademyPage /></MemoryRouter>)

    await waitFor(() => expect(feedback.info).toHaveBeenCalledTimes(1))
    expect(feedback.info).toHaveBeenCalledWith(
      'Recordatorio de aula',
      expect.stringMatching(/^Comienza en [45] min\. Revisa tu calendario y entra al aula cuando sea abierta\.$/),
    )
  })

  it('projects the teacher activity selection into the student central workspace', async () => {
    get.mockImplementation((path: string) => {
      if (path === '/learning/mine') return Promise.resolve({ data: [{
        enrollmentId: 'enrollment-activity', offeringId: 'offering-activity', academyId: 'academy-activity', academyName: 'Academia', courseName: 'Curso', offeringName: 'Grupo', availableSessions: 1,
        content: [{ id: 'module-activity', name: 'Módulo', categories: [{ id: 'category-activity', name: 'Categoría', description: '', activities: [
          { id: 'activity-board', name: 'Tablero', description: '', activityType: 'board', estimatedMinutes: 0, sheets: [] },
          { id: 'activity-lesson', name: 'Lección central', description: 'Contenido proyectado', activityType: 'lesson', estimatedMinutes: 5, sheets: [{ id: 'sheet-lesson', name: 'Tema uno', description: 'Descripción del tema', text1: 'Texto visible para el alumno', score: 0, isCompleted: false, questionType: 'UnaOpcion', timeLimitMinutes: 0, options: [] }] },
        ] }] }],
        sessions: [{ id: 'session-activity', startsAtUtc: new Date().toISOString(), endsAtUtc: new Date(Date.now() + 60_000).toISOString(), status: 'Open', meetingUrl: '', joinedAtUtc: new Date().toISOString(), leftAtUtc: null, assignments: [] }],
      }] })
      if (path === '/notifications' || path === '/public/academy-offerings') return Promise.resolve({ data: [] })
      if (path.startsWith('/public/academy-directory')) return Promise.resolve({ data: { items: [], page: 1, pageSize: 6, totalCount: 0, totalPages: 1 } })
      if (path.includes('/board')) return Promise.resolve({ data: path.endsWith('/annotations') ? { classroomSessionId: 'session-activity', revision: 0, annotations: [] } : { classroomSessionId: 'session-activity', fen: '8/8/8/8/8/8/8/K6k w - - 0 1', revision: 0 } })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })

    const { container } = render(<MemoryRouter initialEntries={['/academias/aula/enrollment-activity']}><Routes><Route path="/academias/aula/:enrollmentId" element={<AcademyPage classroomOnly />} /></Routes></MemoryRouter>)
    const registration = await waitFor(() => {
      const value = connection.on.mock.calls.find(([name]) => name === 'classroom.activity.selected')
      expect(value).toBeTruthy()
      return value
    })
    await act(async () => registration?.[1]({ classroomSessionId: 'session-activity', activityId: 'activity-lesson', activityType: 'lesson', changedAtUtc: new Date().toISOString() }))

    expect(await screen.findByText('Texto visible para el alumno')).toBeTruthy()
    expect(screen.getByRole('button', { name: /Lección central/ })).toHaveAttribute('aria-pressed', 'true')

    await act(async () => registration?.[1]({ classroomSessionId: 'session-activity', activityId: 'activity-board', activityType: 'board', changedAtUtc: new Date().toISOString() }))
    await waitFor(() => expect(get).toHaveBeenCalledWith('/learning/classroom-sessions/session-activity/board'))
    await waitFor(() => expect(get).toHaveBeenCalledWith('/learning/classroom-sessions/session-activity/board/annotations'))
    await waitFor(() => expect(container.querySelector('.academy-classroom-board')).toBeTruthy())
    expect(screen.getByRole('button', { name: /Tablero/ })).toHaveAttribute('aria-pressed', 'true')
  })

  it('registers attendance automatically when the student opens a classroom already started by the teacher', async () => {
    const startsAtUtc = new Date(Date.now() + 30 * 24 * 60 * 60_000).toISOString()
    const endsAtUtc = new Date(Date.now() + 30 * 24 * 60 * 60_000 + 60 * 60_000).toISOString()
    get.mockImplementation((path: string) => {
      if (path === '/notifications' || path === '/public/academy-offerings') return Promise.resolve({ data: [] })
      if (path === '/learning/mine') return Promise.resolve({ data: [{
        enrollmentId: 'enrollment-future', offeringId: 'offering-future', academyName: 'Academia', courseName: 'Curso', offeringName: 'Grupo', availableSessions: 1, content: [], sessions: [{ id: 'session-future', startsAtUtc, endsAtUtc, status: 'Open', meetingUrl: '', joinedAtUtc: null, leftAtUtc: null, assignments: [] }],
      }] })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })

    render(<MemoryRouter initialEntries={['/academias/aula/enrollment-future']}><Routes><Route path="/academias/aula/:enrollmentId" element={<AcademyPage classroomOnly />} /></Routes></MemoryRouter>)

    await waitFor(() => expect(post).toHaveBeenCalledWith('/learning/classroom-sessions/session-future/attendance/join'))
    expect(await screen.findByTestId('meeting-panel')).toHaveTextContent('Aula session-future')
  })

  it('keeps the student outside the classroom until the teacher starts it', async () => {
    get.mockImplementation((path: string) => {
      if (path === '/notifications' || path === '/public/academy-offerings') return Promise.resolve({ data: [] })
      if (path === '/learning/mine') return Promise.resolve({ data: [{
        enrollmentId: 'enrollment-waiting', offeringId: 'offering-waiting', academyName: 'Academia', courseName: 'Curso', offeringName: 'Grupo', availableSessions: 1, content: [], sessions: [{ id: 'session-waiting', startsAtUtc: new Date().toISOString(), endsAtUtc: new Date(Date.now() + 60_000).toISOString(), status: 'Scheduled', meetingUrl: '', joinedAtUtc: null, leftAtUtc: null, assignments: [] }],
      }] })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })

    render(<MemoryRouter initialEntries={['/academias/aula/enrollment-waiting']}><Routes><Route path="/academias/aula/:enrollmentId" element={<AcademyPage classroomOnly />} /></Routes></MemoryRouter>)

    expect(await screen.findByRole('heading', { name: 'Esperando al docente' })).toBeTruthy()
    expect(screen.queryByText('Calendario de sesiones')).toBeNull()
    expect(post).not.toHaveBeenCalledWith('/learning/classroom-sessions/session-waiting/attendance/join')
  })

  it('projects the student classroom into the legacy header, sidebar and workspace regions', async () => {
    get.mockImplementation((path: string) => {
      if (path === '/learning/mine') return Promise.resolve({ data: [{
        enrollmentId: 'enrollment-layout', offeringId: 'offering-layout', academyId: 'academy-layout', academyName: 'Academia', courseName: 'Curso', offeringName: 'Grupo', availableSessions: 1,
        content: [{ id: 'module-layout', name: 'Módulo', categories: [] }],
        sessions: [{ id: 'session-layout', startsAtUtc: new Date().toISOString(), endsAtUtc: new Date(Date.now() + 60_000).toISOString(), status: 'Open', meetingUrl: '', joinedAtUtc: new Date().toISOString(), leftAtUtc: null, assignments: [] }],
      }] })
      if (path === '/notifications' || path === '/public/academy-offerings') return Promise.resolve({ data: [] })
      if (path.startsWith('/public/academy-directory')) return Promise.resolve({ data: { items: [], page: 1, pageSize: 6, totalCount: 0, totalPages: 1 } })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })

    const { container } = render(<MemoryRouter initialEntries={['/academias/aula/enrollment-layout']}><Routes><Route path="/academias/aula/:enrollmentId" element={<AcademyPage classroomOnly />} /></Routes></MemoryRouter>)

    await screen.findByText('Curso')
    expect(container.querySelector('.academy-classroom-page')).toBeTruthy()
    expect(container.querySelector('.academy-classroom-shell')).toBeTruthy()
    expect(container.querySelector('.academy-classroom-course-header')).toBeTruthy()
    expect(container.querySelector('.academy-classroom-sidebar')).toBeTruthy()
    expect(container.querySelector('.academy-classroom-workspace')).toBeTruthy()
    expect(screen.getByRole('navigation', { name: 'Herramientas del aula del alumno' })).toBeTruthy()
    expect(screen.getAllByRole('tab').map((tab) => tab.textContent)).toEqual(['Sesión'])
    const requestParticipation = screen.getByRole('button', { name: 'Solicitar' })
    expect(requestParticipation).toBeEnabled()
    feedback.info.mockClear()
    fireEvent.click(requestParticipation)
    await waitFor(() => expect(connection.invoke).toHaveBeenCalledWith('RaiseHand', 'session-layout'))
    expect(feedback.info).not.toHaveBeenCalled()
    expect(screen.queryByRole('tab', { name: 'Presentación' })).toBeNull()
    expect(screen.queryByRole('tab', { name: 'Tablero' })).toBeNull()
    expect(screen.queryByRole('tab', { name: 'Asignación' })).toBeNull()
  })

  it('removes a disabled evaluation immediately and reconciles the authoritative student projection', async () => {
    let learningReads = 0
    let finishReconciliation: ((value: { data: unknown }) => void) | undefined
    get.mockImplementation((path: string) => {
      if (path === '/learning/mine') {
        learningReads += 1
        if (learningReads === 1) return Promise.resolve({ data: [{
          enrollmentId: 'enrollment-visibility', offeringId: 'offering-visibility', academyId: 'academy-visibility', academyName: 'Academia', courseName: 'Curso', offeringName: 'Grupo', availableSessions: 1,
          sessions: [{ id: 'session-visibility', startsAtUtc: new Date().toISOString(), endsAtUtc: new Date(Date.now() + 60_000).toISOString(), status: 'Open', meetingUrl: '', joinedAtUtc: new Date().toISOString(), leftAtUtc: null, assignments: [] }],
          content: [{ id: 'module-visibility', name: 'Módulo', categories: [{ id: 'category-visibility', name: 'Categoría', description: '', activities: [{ id: 'activity-visibility', name: 'Evaluación habilitable', description: '', activityType: 'test', estimatedMinutes: 10, sheets: [{ id: 'sheet-visibility', name: 'Pregunta', description: '', score: 1, isCompleted: false, questionType: 'UnaOpcion', timeLimitMinutes: 0, options: [{ id: 'option-visibility', name: 'Respuesta', description: '', sortOrder: 1 }] }] }] }] }],
        }] })
        return new Promise<{ data: unknown }>((resolve) => { finishReconciliation = resolve })
      }
      if (path === '/notifications' || path === '/public/academy-offerings') return Promise.resolve({ data: [] })
      if (path.startsWith('/public/academy-directory')) return Promise.resolve({ data: { items: [], page: 1, pageSize: 6, totalCount: 0, totalPages: 1 } })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })

    render(<MemoryRouter initialEntries={['/academias/aula/enrollment-visibility']}><Routes><Route path="/academias/aula/:enrollmentId" element={<AcademyPage classroomOnly />} /></Routes></MemoryRouter>)

    const evaluationLabel = (_: string, element: Element | null) => element?.tagName === 'SMALL' && element.textContent?.includes('Evaluación habilitable') === true
    expect(await screen.findByText(evaluationLabel)).toBeTruthy()
    const registration = await waitFor(() => {
      const value = connection.on.mock.calls.find(([eventName]) => eventName === 'classroom.content.visibility.updated')
      expect(value).toBeTruthy()
      return value
    })
    await act(async () => {
      registration?.[1]({
        eventName: 'classroom.content.visibility.updated', version: 1, eventId: 'visibility-hidden-1', occurredAtUtc: new Date().toISOString(),
        payload: { classroomSessionId: 'session-visibility', courseId: 'course-visibility', activityId: 'activity-visibility', isVisible: false, changedAtUtc: new Date().toISOString() },
      })
    })

    expect(screen.queryByText(evaluationLabel)).toBeNull()
    expect(feedback.info).toHaveBeenCalledWith('Actividad deshabilitada', 'El docente ocultó una actividad del curso.')
    expect(learningReads).toBe(2)
    await act(async () => finishReconciliation?.({ data: [{ enrollmentId: 'enrollment-visibility', offeringId: 'offering-visibility', academyId: 'academy-visibility', academyName: 'Academia', courseName: 'Curso', offeringName: 'Grupo', availableSessions: 1, sessions: [], content: [] }] }))
  })

  it('restores a validated classroom exercise in the embedded workspace and never exposes a manual sequence field', async () => {
    const assignment = {
      id: 'assignment-exercise', puzzleCode: 'EX-04', puzzleName: 'Mate en uno', dueAtUtc: null, startsAtUtc: null,
      durationMinutes: 0, maximumAttempts: 3, attemptCount: 0, isCompleted: false, teacherFeedback: '', correctScore: 10,
      incorrectScore: 0, hint: 'Busca el jaque mate', initialMove: '',
      initialFen: '7k/8/5KQ1/8/8/8/8/8 w - - 0 1', currentFen: '7k/8/5KQ1/8/8/8/8/8 w - - 0 1',
      sequenceMoves: 'g6g7', sequenceRevision: 1, instructions: 'Resuelve en el tablero', rubricCriteria: [], latestScore: null,
      rubricScores: [], source: 'Preloaded', exercisePgn: '', returnBoardFen: '', returnBoardPgn: '', returnBoardPgnSelectedPath: '', returnBoardRevision: 0,
    }
    get.mockImplementation((path: string) => {
      if (path === '/learning/mine') return Promise.resolve({ data: [{ enrollmentId: 'enrollment-exercise', offeringId: 'offering-exercise', academyName: 'Academia', academyId: 'academy', courseName: 'Curso', offeringName: 'Grupo', availableSessions: 1, content: [], sessions: [{ id: 'session-exercise', startsAtUtc: new Date().toISOString(), endsAtUtc: new Date(Date.now() + 60_000).toISOString(), status: 'Open', meetingUrl: '', joinedAtUtc: new Date().toISOString(), leftAtUtc: null, assignments: [assignment] }] }] })
      if (path === '/notifications' || path === '/public/academy-offerings') return Promise.resolve({ data: [] })
      if (path.startsWith('/public/academy-directory')) return Promise.resolve({ data: { items: [], page: 1, pageSize: 6, totalCount: 0, totalPages: 1 } })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })

    render(<MemoryRouter initialEntries={['/academias/aula/enrollment-exercise']}><Routes><Route path="/academias/aula/:enrollmentId" element={<AcademyPage classroomOnly />} /></Routes></MemoryRouter>)

    expect(await screen.findByRole('heading', { name: 'Mate en uno' })).toBeTruthy()
    expect(screen.getByText(/Jugadas validadas:/).closest('p')).toHaveTextContent('g6g7')
    expect(screen.queryByRole('textbox', { name: 'Respuesta para Mate en uno' })).toBeNull()
    await waitFor(() => expect(window.sessionStorage.getItem('chessai:classroom:enrollment-exercise:exercise')).toBe('assignment-exercise'))

    fireEvent.click(screen.getByRole('button', { name: 'Volver al tablero' }))
    await waitFor(() => expect(screen.queryByRole('heading', { name: 'Mate en uno' })).toBeNull())
    fireEvent.click(screen.getByRole('button', { name: 'Continuar ejercicio' }))
    expect(await screen.findByRole('heading', { name: 'Mate en uno' })).toBeTruthy()
  })

  it('shows every assigned teaching group and opens its classroom without requiring a student enrollment', async () => {
    auth.user = { userId: 'teacher', roles: ['Player', 'Teacher'] }
    get.mockImplementation((path: string) => {
      if (path === '/learning/mine' || path === '/notifications' || path === '/public/academy-offerings' || path.startsWith('/public/academy-directory')) return Promise.resolve({ data: path.startsWith('/public/academy-directory') ? { items: [], page: 1, pageSize: 6, totalCount: 0, totalPages: 1 } : [] })
      if (path === '/teaching/groups') return Promise.resolve({ data: [{ offeringId: 'offering-teacher', academyId: 'academy-teacher', academyName: 'Academia Mercado Pago Local', courseId: 'course-teacher', courseCode: 'DOC', courseName: 'Curso de prueba Mercado Pago', offeringName: 'Grupo de prueba', offeringDescription: 'Grupo asignado al docente', startsAtUtc: '2026-11-01T12:00:00Z', endsAtUtc: '2026-12-01T12:00:00Z', schedule: 'Tardes', status: 'Open', sessionCount: 4, sessions: [{ id: 'session-teacher', startsAtUtc: '2026-11-21T20:00:00Z', endsAtUtc: '2026-11-21T21:00:00Z', status: 'Open', meetingUrl: '' }] }] })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })

    render(<MemoryRouter><AcademyPage /></MemoryRouter>)

    expect(await screen.findByRole('heading', { name: 'Mis cursos' })).toBeTruthy()
    expect(screen.getByText('Curso de prueba Mercado Pago')).toBeTruthy()
    expect(screen.getByText('Docente · Grupo de prueba · 1 de 4 sesión(es) programada(s)')).toBeTruthy()
    const teacherClassroomLink = screen.getByRole('link', { name: 'Entrar al aula' })
    expect(teacherClassroomLink).toHaveAttribute('href', '/docente/aula/session-teacher?returnUrl=%2Facademias')
    expect(teacherClassroomLink).toHaveAttribute('target', '_blank')
    expect(teacherClassroomLink).toHaveAttribute('rel', 'noopener noreferrer')
    expect(screen.queryByText(/cursos inscritos como alumno/i)).toBeNull()
  })

  it('lets an academy owner program an assigned group that has no classroom sessions yet', async () => {
    auth.user = { userId: 'owner-teacher', roles: ['Player', 'Teacher', 'AcademyOwner'] }
    get.mockImplementation((path: string) => {
      if (path === '/learning/mine' || path === '/notifications' || path === '/public/academy-offerings' || path.startsWith('/public/academy-directory')) return Promise.resolve({ data: path.startsWith('/public/academy-directory') ? { items: [], page: 1, pageSize: 6, totalCount: 0, totalPages: 1 } : [] })
      if (path === '/teaching/groups') return Promise.resolve({ data: [{ offeringId: 'offering-owner', academyId: 'academy-owner', academyName: 'Academia propia', courseId: 'course-owner', courseCode: 'OWN', courseName: 'Curso propio', offeringName: 'Grupo sin programación', offeringDescription: '', startsAtUtc: '2026-12-01T12:00:00Z', endsAtUtc: '2026-12-31T12:00:00Z', schedule: 'Mañanas', status: 'Open', sessionCount: 5, sessions: [] }] })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })

    render(<MemoryRouter><AcademyPage /></MemoryRouter>)

    expect(await screen.findByText('Docente · Grupo sin programación · 0 de 5 sesión(es) programada(s)')).toBeTruthy()
    expect(screen.queryByRole('button', { name: 'Sin aula programada' })).toBeNull()
    expect(screen.getByRole('link', { name: 'Programar aula' })).toHaveAttribute(
      'href',
      '/admin/aula-virtual/configurar?academyId=academy-owner&courseId=course-owner&offeringId=offering-owner&returnTo=%2Facademias#configuracion-aula',
    )
  })
  it('does not render an unmanaged academy logo returned by stale public catalog state', async () => {
    get.mockImplementation((path: string) => {
      if (path === '/learning/mine' || path === '/notifications') return Promise.resolve({ data: [] })
      if (path === '/public/academies') return Promise.resolve({ data: [{ academyId: '11111111-1111-1111-1111-111111111111', name: 'Academia segura', description: '', logoPath: 'https://untrusted.example/logo.png' }] })
      if (path === '/public/academy-offerings') return Promise.resolve({ data: [{ academyId: '11111111-1111-1111-1111-111111111111', academyName: 'Academia segura', academyDescription: '', academyLogoPath: 'https://untrusted.example/logo.png', courseId: 'course-1', courseCode: 'SAFE', courseName: 'Curso seguro', courseDescription: '', offeringId: 'offering-1', offeringName: 'Oferta segura', offeringDescription: '', startsAtUtc: '2026-12-01T12:00:00Z', endsAtUtc: '2026-12-31T12:00:00Z', amount: 0, sessionCount: 1, capacity: 0, enrolledCount: 0, schedule: '' }] })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })

    const view = render(<MemoryRouter><AcademyPage /></MemoryRouter>)

    expect(await view.findByText('Academia segura')).toBeTruthy()
    expect(screen.getByRole('link', { name: 'Ver' }).getAttribute('href')).toBe('/academias/11111111-1111-1111-1111-111111111111')
    expect(view.container.querySelector('img[src="https://untrusted.example/logo.png"]')).toBeNull()
  })

  it('lists an active academy even when it has no current public offering', async () => {
    get.mockImplementation((path: string) => {
      if (path === '/learning/mine' || path === '/notifications' || path === '/public/academy-offerings') return Promise.resolve({ data: [] })
      if (path === '/public/academies') return Promise.resolve({ data: [{ academyId: 'academy-without-offering', name: 'Academia sin oferta', description: 'Visible en directorio' }] })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })

    render(<MemoryRouter><AcademyPage /></MemoryRouter>)

    expect(await screen.findByText('Academia sin oferta')).toBeTruthy()
    expect(screen.getByRole('link', { name: 'Unirse' })).toHaveAttribute('href', '/academias/academy-without-offering')
  })

  it('excludes academies where the current user already participates from the public search', async () => {
    get.mockImplementation((path: string) => {
      if (path === '/notifications' || path === '/public/academy-offerings') return Promise.resolve({ data: [] })
      if (path === '/learning/mine') return Promise.resolve({ data: [{
        enrollmentId: 'enrollment-existing', offeringId: 'offering-existing', academyId: 'academy-existing', academyName: 'Academia actual', academyDescription: 'Ya pertenece a esta academia', courseName: 'Curso actual', offeringName: 'Grupo actual', availableSessions: 2, sessions: [], content: [],
      }] })
      if (path === '/public/academy-directory?page=1&pageSize=6') return Promise.resolve({ data: {
        items: [
          { academyId: 'academy-existing', name: 'Academia actual', description: 'No debe repetirse' },
          { academyId: 'academy-new', name: 'Academia nueva', description: 'Disponible para descubrir' },
        ],
        page: 1, pageSize: 6, totalCount: 2, totalPages: 1,
      } })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })

    const view = render(<MemoryRouter><AcademyPage /></MemoryRouter>)

    expect(await screen.findByText('Academia nueva')).toBeTruthy()
    const cards = Array.from(view.container.querySelectorAll('.academy-directory-card'))
    expect(cards).toHaveLength(1)
    expect(cards[0]).toHaveTextContent('Academia nueva')
    expect(cards[0]).not.toHaveTextContent('Academia actual')
  })

  it('reloads the academy directory after the authenticated session is restored', async () => {
    auth.accessToken = ''
    let directoryRequests = 0
    get.mockImplementation((path: string) => {
      if (path === '/notifications' || path === '/public/academy-offerings' || path === '/learning/mine') return Promise.resolve({ data: [] })
      if (path === '/public/academy-directory?page=1&pageSize=6') {
        directoryRequests += 1
        return Promise.resolve({ data: directoryRequests === 1
          ? { items: [
            { academyId: 'academy-enrolled', name: 'Academia matriculada', description: '' },
            { academyId: 'academy-visible', name: 'Academia disponible', description: '' },
          ], page: 1, pageSize: 6, totalCount: 2, totalPages: 1 }
          : { items: [
            { academyId: 'academy-visible', name: 'Academia disponible', description: '' },
          ], page: 1, pageSize: 6, totalCount: 1, totalPages: 1 } })
      }
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })

    const view = render(<MemoryRouter><AcademyPage /></MemoryRouter>)
    expect(await screen.findByText('2 academias disponibles')).toBeTruthy()

    auth.accessToken = 'restored-access-token'
    view.rerender(<MemoryRouter><AcademyPage /></MemoryRouter>)

    expect(await screen.findByText('1 academias disponibles')).toBeTruthy()
    expect(get.mock.calls.filter(([path]) => path === '/public/academy-directory?page=1&pageSize=6')).toHaveLength(2)
  })

  it('keeps a teacher academy visible when the user has no active student enrollment there', async () => {
    auth.user = { userId: 'teacher', roles: ['Player', 'Teacher'] }
    get.mockImplementation((path: string) => {
      if (path === '/notifications' || path === '/public/academy-offerings' || path === '/learning/mine') return Promise.resolve({ data: [] })
      if (path === '/teaching/groups') return Promise.resolve({ data: [{
        offeringId: 'offering-teacher', academyId: 'academy-teacher', academyName: 'Academia docente', courseId: 'course-teacher', courseCode: 'DOCENTE', courseName: 'Curso docente', offeringName: 'Grupo docente', offeringDescription: '', startsAtUtc: '2026-11-01T12:00:00Z', endsAtUtc: '2026-12-01T12:00:00Z', schedule: '', status: 'Open', sessionCount: 1, sessions: [],
      }] })
      if (path === '/public/academy-directory?page=1&pageSize=6') return Promise.resolve({ data: {
        items: [{ academyId: 'academy-teacher', name: 'Academia docente', description: 'Visible para descubrir como alumno' }], page: 1, pageSize: 6, totalCount: 1, totalPages: 1,
      } })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })

    const view = render(<MemoryRouter><AcademyPage /></MemoryRouter>)

    await waitFor(() => expect(get).toHaveBeenCalledWith('/teaching/groups'))
    const cards = Array.from(view.container.querySelectorAll('.academy-directory-card'))
    expect(cards).toHaveLength(1)
    expect(cards[0]).toHaveTextContent('Academia docente')
  })

  it('selects the offering requested from the public academy detail', async () => {
    get.mockImplementation((path: string) => {
      if (path === '/learning/mine' || path === '/notifications') return Promise.resolve({ data: [] })
      if (path === '/public/academy-directory?page=1&pageSize=6') return Promise.resolve({ data: { items: [{ academyId: 'academy-1', name: 'Academia destino', description: '' }], page: 1, pageSize: 6, totalCount: 1, totalPages: 1 } })
      if (path === '/public/academy-offerings') return Promise.resolve({ data: [{ academyId: 'academy-1', academyName: 'Academia destino', academyDescription: '', courseId: 'course-1', courseCode: 'INICIAL', courseName: 'Curso inicial', courseDescription: '', offeringId: 'offering-target', offeringName: 'Edición seleccionada', offeringDescription: '', startsAtUtc: '2026-12-01T12:00:00Z', endsAtUtc: '2026-12-31T12:00:00Z', amount: 0, sessionCount: 1, capacity: 12, enrolledCount: 3, schedule: '' }] })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })

    const view = render(<MemoryRouter initialEntries={['/academias?oferta=offering-target']}><AcademyPage /></MemoryRouter>)

    expect(await screen.findByText(/Oferta seleccionada:/)).toBeTruthy()
    expect(screen.getByRole('status').textContent).toContain('Edición seleccionada')
    expect(view.container.querySelector('.academy-directory-card-selected')).toBeTruthy()
    fireEvent.click(screen.getByRole('button', { name: 'Unirse' }))
    await waitFor(() => expect(post).toHaveBeenCalledWith('/learning/academy-offerings/offering-target/enroll'))
  })

  it('keeps the selected academy actionable when it is outside the current directory page', async () => {
    get.mockImplementation((path: string) => {
      if (path === '/learning/mine' || path === '/notifications') return Promise.resolve({ data: [] })
      if (path === '/public/academy-directory?page=1&pageSize=6') return Promise.resolve({ data: { items: [], page: 1, pageSize: 6, totalCount: 24, totalPages: 2 } })
      if (path === '/public/academy-offerings') return Promise.resolve({ data: [{ academyId: 'academy-on-page-two', academyName: 'Academia página dos', academyDescription: 'Oferta enlazada', courseId: 'course-1', courseCode: 'INTERMEDIO', courseName: 'Curso intermedio', courseDescription: '', offeringId: 'offering-page-two', offeringName: 'Edición remota', offeringDescription: '', startsAtUtc: '2026-12-01T12:00:00Z', endsAtUtc: '2026-12-31T12:00:00Z', amount: 30, sessionCount: 1, capacity: 8, enrolledCount: 0, schedule: '' }] })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })

    render(<MemoryRouter initialEntries={['/academias?oferta=offering-page-two']}><AcademyPage /></MemoryRouter>)

    expect(await screen.findByText('Academia página dos')).toBeTruthy()
    expect(screen.getByRole('button', { name: 'Unirse' })).toBeTruthy()
  })

  it('takes an enrolled student to the existing classroom instead of offering a duplicate enrollment', async () => {
    get.mockImplementation((path: string) => {
      if (path === '/notifications') return Promise.resolve({ data: [] })
      if (path === '/learning/mine') return Promise.resolve({ data: [{ enrollmentId: 'enrollment-existing', offeringId: 'offering-existing', academyName: 'Academia actual', courseName: 'Curso actual', offeringName: 'Grupo actual', availableSessions: 2, sessions: [], content: [] }] })
      if (path === '/public/academy-directory?page=1&pageSize=6') return Promise.resolve({ data: { items: [{ academyId: 'academy-existing', name: 'Academia actual', description: '' }], page: 1, pageSize: 6, totalCount: 1, totalPages: 1 } })
      if (path === '/public/academy-offerings') return Promise.resolve({ data: [{ academyId: 'academy-existing', academyName: 'Academia actual', academyDescription: '', courseId: 'course-existing', courseCode: 'ACTUAL', courseName: 'Curso actual', courseDescription: '', offeringId: 'offering-existing', offeringName: 'Grupo actual', offeringDescription: '', startsAtUtc: '2026-12-01T12:00:00Z', endsAtUtc: '2026-12-31T12:00:00Z', amount: 0, sessionCount: 1, capacity: 12, enrolledCount: 3, schedule: '' }] })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })

    render(<MemoryRouter initialEntries={['/academias?oferta=offering-existing']}><AcademyPage /></MemoryRouter>)

    const classroomLink = await screen.findByRole('link', { name: 'Ver mi aula' })
    expect(classroomLink).toHaveAttribute('href', '/academias/aula/enrollment-existing?returnUrl=%2Facademias%3Foferta%3Doffering-existing')
    expect(classroomLink).toHaveAttribute('target', '_blank')
    expect(classroomLink).toHaveAttribute('rel', 'noopener noreferrer')
    expect(screen.getByRole('status')).toHaveTextContent('Ya estás inscrito:')
    expect(post).not.toHaveBeenCalled()
  })

  it('separates academy membership from the student course and its classroom actions', async () => {
    get.mockImplementation((path: string) => {
      if (path === '/notifications' || path === '/public/academy-offerings') return Promise.resolve({ data: [] })
      if (path === '/learning/mine') return Promise.resolve({ data: [{ enrollmentId: 'enrollment-identity', academyId: '11111111-1111-1111-1111-111111111111', academyName: 'Academia identidad', academyDescription: 'Descripción publicada', academyLogoPath: '/uploads/academies/11111111111111111111111111111111/logo.png', courseName: 'Curso actual', offeringId: 'offering-identity', offeringName: 'Grupo actual', availableSessions: 2, sessions: [], content: [] }] })
      if (path === '/public/academy-directory?page=1&pageSize=6') return Promise.resolve({ data: { items: [], page: 1, pageSize: 6, totalCount: 0, totalPages: 1 } })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })

    const view = render(<MemoryRouter><AcademyPage /></MemoryRouter>)

    expect((await screen.findAllByText('Descripción publicada')).length).toBe(2)
    expect(screen.getByRole('heading', { name: 'Mis academias' })).toBeTruthy()
    expect(screen.getByRole('heading', { name: 'Mis cursos' })).toBeTruthy()
    expect(screen.getByRole('link', { name: 'Ver detalle' })).toHaveAttribute('href', '/academias/11111111-1111-1111-1111-111111111111')
    expect(screen.queryByRole('link', { name: 'Ver academia' })).toBeNull()
    expect(screen.getByRole('button', { name: 'Esperando al docente' })).toBeDisabled()
    expect(screen.getByRole('button', { name: 'Salir del curso' })).toBeTruthy()
    expect(view.container.querySelector('img[src="/uploads/academies/11111111111111111111111111111111/logo.png"]')).toBeTruthy()
    expect(screen.getByRole('link', { name: 'Crear mi academia' })).toHaveAttribute('href', '/admin/mi-gestion?crear=academia')
  })

  it('fits one or two academies and courses inside their section without enabling horizontal navigation', async () => {
    get.mockImplementation((path: string) => {
      if (path === '/notifications' || path === '/public/academy-offerings' || path === '/learning/academy-memberships') return Promise.resolve({ data: [] })
      if (path === '/learning/mine') return Promise.resolve({ data: [
        { enrollmentId: 'enrollment-fit-1', academyId: 'academy-fit-1', academyName: 'Academia uno', academyDescription: 'Primera academia', courseName: 'Curso uno', offeringId: 'offering-fit-1', offeringName: 'Grupo uno', availableSessions: 2, sessions: [], content: [] },
        { enrollmentId: 'enrollment-fit-2', academyId: 'academy-fit-2', academyName: 'Academia dos', academyDescription: 'Segunda academia', courseName: 'Curso dos', offeringId: 'offering-fit-2', offeringName: 'Grupo dos', availableSessions: 2, sessions: [], content: [] },
      ] })
      if (path === '/public/academy-directory?page=1&pageSize=6') return Promise.resolve({ data: { items: [], page: 1, pageSize: 6, totalCount: 0, totalPages: 1 } })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })

    render(<MemoryRouter><AcademyPage /></MemoryRouter>)

    const academySection = (await screen.findByRole('heading', { name: 'Mis academias' })).closest('section')!
    const courseSection = screen.getByRole('heading', { name: 'Mis cursos' }).closest('section')!
    expect(academySection.querySelector('.academy-carousel')).toHaveClass('academy-carousel-contained')
    expect(courseSection.querySelector('.academy-carousel')).toHaveClass('academy-carousel-contained')
    expect(academySection.querySelectorAll('.academy-membership-card')).toHaveLength(2)
    expect(courseSection.querySelectorAll('.academy-membership-card')).toHaveLength(2)
    expect(screen.queryByRole('button', { name: 'Academias anteriores' })).toBeNull()
    expect(screen.queryByRole('button', { name: 'Siguientes academias' })).toBeNull()
    expect(screen.queryByRole('button', { name: 'Cursos anteriores' })).toBeNull()
    expect(screen.queryByRole('button', { name: 'Siguientes cursos' })).toBeNull()
  })

  it('shows an assigned teaching course to an academy owner without requiring the global Teacher role', async () => {
    auth.user = { userId: 'owner-teacher', roles: ['Player', 'AcademyOwner'] }
    get.mockImplementation((path: string) => {
      if (path === '/notifications' || path === '/learning/mine' || path === '/learning/academy-memberships' || path === '/public/academy-offerings') return Promise.resolve({ data: [] })
      if (path === '/teaching/groups') return Promise.resolve({ data: [{ offeringId: 'offering-teacher', academyId: 'academy-teacher', academyName: 'Academia docente', courseId: 'course-teacher', courseCode: 'DOC-1', courseName: 'Curso para dictar', offeringName: 'Grupo mañana', offeringDescription: 'Grupo asignado', startsAtUtc: '2026-12-01T12:00:00Z', endsAtUtc: '2026-12-31T12:00:00Z', schedule: 'Mañanas', status: 'Published', sessionCount: 1, sessions: [{ id: 'session-teacher', startsAtUtc: '2026-12-02T12:00:00Z', endsAtUtc: '2026-12-02T13:00:00Z', status: 'Open', meetingUrl: '' }] }] })
      if (path === '/public/academy-directory?page=1&pageSize=6') return Promise.resolve({ data: { items: [], page: 1, pageSize: 6, totalCount: 0, totalPages: 1 } })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })

    render(<MemoryRouter><AcademyPage /></MemoryRouter>)

    expect(await screen.findByRole('heading', { name: 'Mis cursos' })).toBeTruthy()
    expect(screen.getByRole('link', { name: 'Entrar al aula' })).toHaveAttribute('href', '/docente/aula/session-teacher?returnUrl=%2Facademias')
    expect(screen.queryByRole('link', { name: 'Ver academia' })).toBeNull()
  })

  it('envía al Backoffice a quien ya tiene permisos operativos', async () => {
    auth.user = { userId: 'owner', roles: ['Player', 'AcademyOwner'] }
    get.mockImplementation((path: string) => {
      if (path === '/notifications' || path === '/learning/mine' || path === '/public/academy-offerings') return Promise.resolve({ data: [] })
      if (path === '/public/academy-directory?page=1&pageSize=6') return Promise.resolve({ data: { items: [], page: 1, pageSize: 6, totalCount: 0, totalPages: 1 } })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })

    render(<MemoryRouter><AcademyPage /></MemoryRouter>)

    expect(await screen.findByRole('link', { name: 'Ir al Backoffice' })).toHaveAttribute('href', '/admin')
    expect(screen.queryByRole('link', { name: 'Crear mi academia' })).not.toBeInTheDocument()
  })

  it('renders only the requested enrollment in the dedicated classroom route', async () => {
    get.mockImplementation((path: string) => {
      if (path === '/notifications' || path === '/public/academy-offerings') return Promise.resolve({ data: [] })
      if (path === '/learning/mine') return Promise.resolve({ data: [
        { enrollmentId: 'enrollment-target', offeringId: 'offering-target', academyName: 'Academia destino', courseName: 'Curso destino', offeringName: 'Grupo destino', availableSessions: 0, sessions: [], content: [] },
        { enrollmentId: 'enrollment-other', offeringId: 'offering-other', academyName: 'Otra academia', courseName: 'Otro curso', offeringName: 'Otro grupo', availableSessions: 0, sessions: [], content: [] },
      ] })
      if (path === '/public/academy-directory?page=1&pageSize=6') return Promise.resolve({ data: { items: [], page: 1, pageSize: 6, totalCount: 0, totalPages: 1 } })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })

    render(<MemoryRouter initialEntries={['/academias/aula/enrollment-target?returnUrl=%2Facademias%3Foferta%3Doffering-target%26pagina%3D2']}><Routes><Route path="/academias/aula/:enrollmentId" element={<AcademyPage classroomOnly />} /></Routes></MemoryRouter>)

    expect(await screen.findByRole('heading', { name: 'Curso destino' })).toBeTruthy()
    expect(screen.getByText('Curso:')).toBeTruthy()
    expect(screen.getByText('Academia destino · Grupo destino · Sesiones disponibles: 0')).toBeTruthy()
    expect(screen.queryByText('Otro curso')).toBeNull()
    expect(screen.queryByRole('heading', { name: 'Academias' })).toBeNull()
    expect(screen.getByRole('link', { name: /Volver/ })).toHaveAttribute('href', '/academias?oferta=offering-target&pagina=2')
  })

  it('recovers the student role and closed session context after a direct-route refresh', async () => {
    get.mockImplementation((path: string) => {
      if (path === '/notifications' || path === '/public/academy-offerings') return Promise.resolve({ data: [] })
      if (path === '/learning/mine') return Promise.resolve({ data: [{ enrollmentId: 'enrollment-closed', offeringId: 'offering-closed', academyName: 'Academia histórica', courseName: 'Curso finalizado', offeringName: 'Grupo finalizado', availableSessions: 0, content: [], sessions: [{ id: 'session-closed', startsAtUtc: '2026-11-18T15:00:00Z', endsAtUtc: '2026-11-18T16:00:00Z', status: 'Closed', meetingUrl: '', joinedAtUtc: '2026-11-18T15:01:00Z', leftAtUtc: '2026-11-18T16:00:00Z', assignments: [] }] }] })
      if (path === '/learning/classroom-sessions/session-closed/board') return Promise.resolve({ data: { classroomSessionId: 'session-closed', fen: '8/8/8/8/8/8/8/K6k w - - 0 1', revision: 2, whiteControllerUserId: 'teacher', blackControllerUserId: 'teacher' } })
      if (path === '/learning/classroom-sessions/session-closed/board/annotations') return Promise.resolve({ data: { classroomSessionId: 'session-closed', revision: 0, annotations: [] } })
      if (path === '/learning/classroom-sessions/session-closed/messages' || path === '/learning/classroom-sessions/session-closed/activity-rankings/latest') return Promise.resolve({ data: [] })
      if (path === '/learning/classroom-sessions/session-closed/exercise-results/latest') return Promise.resolve({ data: null })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })

    render(<MemoryRouter initialEntries={['/academias/aula/enrollment-closed']}><Routes><Route path="/academias/aula/:enrollmentId" element={<AcademyPage classroomOnly />} /></Routes></MemoryRouter>)

    expect(await screen.findByRole('heading', { name: 'Curso finalizado' })).toBeTruthy()
    expect(screen.getByText('Curso:')).toBeTruthy()
    expect(screen.getByText('Academia histórica · Grupo finalizado · Sesiones disponibles: 0')).toBeTruthy()
    expect(screen.getByText(/Esta sesión ya finalizó/)).toBeTruthy()
    expect(screen.queryByRole('button', { name: 'Ingresar al aula' })).toBeNull()
    await waitFor(() => expect(get).toHaveBeenCalledWith('/learning/classroom-sessions/session-closed/board'))
    expect(document.querySelector('.academy-classroom-board')).toBeTruthy()
  })

  it('shows the student access gate when the enrollment authorization was revoked', async () => {
    get.mockImplementation((path: string) => {
      if (path === '/learning/mine') return Promise.reject({ response: { status: 403 } })
      if (path === '/notifications' || path === '/public/academy-offerings') return Promise.resolve({ data: [] })
      if (path.startsWith('/public/academy-directory')) return Promise.resolve({ data: { items: [], page: 1, pageSize: 6, totalCount: 0, totalPages: 1 } })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })

    render(<MemoryRouter initialEntries={['/academias/aula/enrollment-revoked']}><Routes><Route path="/academias/aula/:enrollmentId" element={<AcademyPage classroomOnly />} /></Routes></MemoryRouter>)

    expect(await screen.findByRole('heading', { name: 'Acceso al aula no disponible' })).toBeTruthy()
    expect(screen.getByText('Tu cuenta ya no tiene una matrícula autorizada para esta aula.')).toBeTruthy()
  })

  it('registers attendance and opens the classroom with one action', async () => {
    const startsAtUtc = new Date(Date.now() - 5 * 60_000).toISOString()
    const endsAtUtc = new Date(Date.now() + 55 * 60_000).toISOString()
    get.mockImplementation((path: string) => {
      if (path === '/notifications' || path === '/public/academy-offerings') return Promise.resolve({ data: [] })
      if (path === '/learning/mine') return Promise.resolve({ data: [{
        enrollmentId: 'enrollment-live', offeringId: 'offering-live', academyName: 'Academia en vivo', courseName: 'Curso en vivo', offeringName: 'Grupo en vivo', availableSessions: 1, content: [], sessions: [{ id: 'session-live', startsAtUtc, endsAtUtc, status: 'Open', meetingUrl: 'https://meet.jit.si/chess-live', joinedAtUtc: null, leftAtUtc: null, assignments: [] }],
      }] })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })

    render(<MemoryRouter initialEntries={['/academias/aula/enrollment-live']}><Routes><Route path="/academias/aula/:enrollmentId" element={<AcademyPage classroomOnly />} /></Routes></MemoryRouter>)

    await waitFor(() => expect(post).toHaveBeenCalledWith('/learning/classroom-sessions/session-live/attendance/join'))
    expect(await screen.findByTestId('meeting-panel')).toHaveTextContent('Aula session-live')
  })

  it('keeps a confirmed attendance when realtime presence reconnects', async () => {
    const startsAtUtc = new Date(Date.now() - 5 * 60_000).toISOString()
    const endsAtUtc = new Date(Date.now() + 55 * 60_000).toISOString()
    post.mockResolvedValueOnce({ data: { joinedAtUtc: new Date().toISOString(), arrivalMinutes: 0, arrivalStatus: 'OnTime', isNewRegistration: true } })
    connection.invoke.mockRejectedValue(new Error('Hub reconnecting'))
    get.mockImplementation((path: string) => {
      if (path === '/notifications' || path === '/public/academy-offerings') return Promise.resolve({ data: [] })
      if (path === '/learning/mine') return Promise.resolve({ data: [{
        enrollmentId: 'enrollment-reconnecting', offeringId: 'offering-reconnecting', academyName: 'Academia', courseName: 'Curso', offeringName: 'Grupo', availableSessions: 1, content: [], sessions: [{ id: 'session-reconnecting', startsAtUtc, endsAtUtc, status: 'Open', meetingUrl: '', joinedAtUtc: null, leftAtUtc: null, assignments: [] }],
      }] })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })

    render(<MemoryRouter initialEntries={['/academias/aula/enrollment-reconnecting']}><Routes><Route path="/academias/aula/:enrollmentId" element={<AcademyPage classroomOnly />} /></Routes></MemoryRouter>)

    await waitFor(() => expect(post).toHaveBeenCalledWith('/learning/classroom-sessions/session-reconnecting/attendance/join'))
    expect(await screen.findByTestId('meeting-panel')).toHaveTextContent('Aula session-reconnecting')
    expect(feedback.error).not.toHaveBeenCalledWith('No se pudo ingresar al aula', expect.any(String))
  })

  it('shows the legacy tardiness warning returned by the attendance API', async () => {
    const startsAtUtc = new Date(Date.now() - 6 * 60_000).toISOString()
    const endsAtUtc = new Date(Date.now() + 54 * 60_000).toISOString()
    post.mockResolvedValueOnce({ data: { joinedAtUtc: new Date().toISOString(), arrivalMinutes: 6, arrivalStatus: 'Late', isNewRegistration: true } })
    get.mockImplementation((path: string) => {
      if (path === '/notifications' || path === '/public/academy-offerings') return Promise.resolve({ data: [] })
      if (path === '/learning/mine') return Promise.resolve({ data: [{
        enrollmentId: 'enrollment-late', offeringId: 'offering-late', academyName: 'Academia', courseName: 'Curso', offeringName: 'Grupo', availableSessions: 1, content: [], sessions: [{ id: 'session-late', startsAtUtc, endsAtUtc, status: 'Open', meetingUrl: '', joinedAtUtc: null, leftAtUtc: null, assignments: [] }],
      }] })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })

    render(<MemoryRouter initialEntries={['/academias/aula/enrollment-late']}><Routes><Route path="/academias/aula/:enrollmentId" element={<AcademyPage classroomOnly />} /></Routes></MemoryRouter>)
    await waitFor(() => expect(feedback.warning).toHaveBeenCalledWith(
      'Tardanza',
      'Tu asistencia NO ha sido considerada por ingresar con 6 minutos de tardanza. Justifica tu tardanza de considerarlo necesario enviando un FUT.',
    ))
  })

  it('shows the legacy re-entry message without consuming a second attendance', async () => {
    const startsAtUtc = new Date(Date.now() - 5 * 60_000).toISOString()
    const endsAtUtc = new Date(Date.now() + 55 * 60_000).toISOString()
    post.mockResolvedValueOnce({ data: { joinedAtUtc: startsAtUtc, arrivalMinutes: 0, arrivalStatus: 'OnTime', isNewRegistration: false } })
    get.mockImplementation((path: string) => {
      if (path === '/notifications' || path === '/public/academy-offerings') return Promise.resolve({ data: [] })
      if (path === '/learning/mine') return Promise.resolve({ data: [{
        enrollmentId: 'enrollment-reentry', offeringId: 'offering-reentry', academyName: 'Academia', courseName: 'Curso', offeringName: 'Grupo', availableSessions: 1, content: [], sessions: [{ id: 'session-reentry', startsAtUtc, endsAtUtc, status: 'Open', meetingUrl: '', joinedAtUtc: null, leftAtUtc: null, assignments: [] }],
      }] })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })

    render(<MemoryRouter initialEntries={['/academias/aula/enrollment-reentry']}><Routes><Route path="/academias/aula/:enrollmentId" element={<AcademyPage classroomOnly />} /></Routes></MemoryRouter>)
    await waitFor(() => expect(feedback.info).toHaveBeenCalledWith('En sesión', 'Has regresado a la sesión.'))
  })

  it('blocks an exhausted paid enrollment with the same explicit legacy message', async () => {
    const startsAtUtc = new Date(Date.now() - 5 * 60_000).toISOString()
    const endsAtUtc = new Date(Date.now() + 55 * 60_000).toISOString()
    get.mockImplementation((path: string) => {
      if (path === '/notifications' || path === '/public/academy-offerings') return Promise.resolve({ data: [] })
      if (path === '/learning/mine') return Promise.resolve({ data: [{ enrollmentId: 'enrollment-empty', offeringId: 'offering-empty', academyName: 'Academia', courseName: 'Curso', offeringName: 'Grupo pagado', availableSessions: 0, isFreeCourse: false, content: [], sessions: [{ id: 'session-empty', startsAtUtc, endsAtUtc, status: 'Open', meetingUrl: '', joinedAtUtc: null, leftAtUtc: null, assignments: [] }] }] })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })

    render(<MemoryRouter initialEntries={['/academias/aula/enrollment-empty']}><Routes><Route path="/academias/aula/:enrollmentId" element={<AcademyPage classroomOnly />} /></Routes></MemoryRouter>)

    expect(await screen.findByRole('status')).toHaveTextContent('No cuenta con sesiones disponibles para este grupo. Por favor, comuníquese con soporte.')
    expect(screen.queryByRole('button', { name: 'Ingresar al aula' })).toBeNull()
    expect(post).not.toHaveBeenCalledWith('/learning/classroom-sessions/session-empty/attendance/join')
  })

  it('labels a free course and permits attendance without a session balance', async () => {
    const startsAtUtc = new Date(Date.now() - 5 * 60_000).toISOString()
    const endsAtUtc = new Date(Date.now() + 55 * 60_000).toISOString()
    get.mockImplementation((path: string) => {
      if (path === '/notifications' || path === '/public/academy-offerings') return Promise.resolve({ data: [] })
      if (path === '/learning/mine') return Promise.resolve({ data: [{ enrollmentId: 'enrollment-free', offeringId: 'offering-free', academyName: 'Academia', courseName: 'Curso gratuito', offeringName: 'Grupo libre', availableSessions: 0, isFreeCourse: true, content: [], sessions: [{ id: 'session-free', startsAtUtc, endsAtUtc, status: 'Open', meetingUrl: '', joinedAtUtc: null, leftAtUtc: null, assignments: [] }] }] })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })

    render(<MemoryRouter initialEntries={['/academias/aula/enrollment-free']}><Routes><Route path="/academias/aula/:enrollmentId" element={<AcademyPage classroomOnly />} /></Routes></MemoryRouter>)

    expect(await screen.findByText(/Grupo libre · Curso gratuito/)).toBeTruthy()
    await waitFor(() => expect(post).toHaveBeenCalledWith('/learning/classroom-sessions/session-free/attendance/join'))
  })

  it('recovers an attended open classroom after refresh without consuming attendance again', async () => {
    const recoveredSessionId = '22222222-2222-2222-2222-222222222222'
    const startsAtUtc = new Date(Date.now() - 5 * 60_000).toISOString()
    const endsAtUtc = new Date(Date.now() + 55 * 60_000).toISOString()
    get.mockImplementation((path: string) => {
      if (path === '/notifications' || path === '/public/academy-offerings') return Promise.resolve({ data: [] })
      if (path === '/learning/mine') return Promise.resolve({ data: [{
        enrollmentId: 'enrollment-recovered', offeringId: 'offering-recovered', academyName: 'Academia recuperada', courseName: 'Curso recuperado', offeringName: 'Grupo recuperado', availableSessions: 1, content: [], sessions: [{ id: recoveredSessionId, startsAtUtc, endsAtUtc, status: 'Open', meetingUrl: 'https://jitsi2.lexonlms.com/XT.Lexon.Session.C_00000000000000000000000000000000_S_22222222222222222222222222222222', joinedAtUtc: startsAtUtc, leftAtUtc: null, assignments: [] }],
      }] })
      if (path === `/learning/classroom-sessions/${recoveredSessionId}/messages`) return Promise.resolve({ data: [] })
      if (path === `/learning/classroom-sessions/${recoveredSessionId}/board`) return Promise.resolve({ data: { classroomSessionId: recoveredSessionId, fen: '8/8/8/8/8/8/8/K6k w - - 0 1', revision: 3 } })
      if (path === `/learning/classroom-sessions/${recoveredSessionId}/board/annotations`) return Promise.resolve({ data: { classroomSessionId: recoveredSessionId, revision: 1, annotations: [] } })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })
    connection.invoke.mockImplementation(((method: string, sessionId: string) => Promise.resolve(method === 'GetClassroomModerationSnapshot'
      ? { classroomSessionId: sessionId, raisedStudentUserIds: [], microphoneStudentUserId: 'student', microphoneEnabled: false }
      : undefined)) as never)

    render(<MemoryRouter initialEntries={['/academias/aula/enrollment-recovered']}><Routes><Route path="/academias/aula/:enrollmentId" element={<AcademyPage classroomOnly />} /></Routes></MemoryRouter>)

    expect(await screen.findByTestId('meeting-panel')).toHaveTextContent(`Aula ${recoveredSessionId}`)
    await waitFor(() => expect(connection.invoke).toHaveBeenCalledWith('JoinClassroom', recoveredSessionId))
    await waitFor(() => expect(connection.invoke).toHaveBeenCalledWith('EnterClassroomPresence', recoveredSessionId))
    await waitFor(() => expect(get).toHaveBeenCalledWith(`/learning/classroom-sessions/${recoveredSessionId}/board`))
    expect(get).toHaveBeenCalledWith(`/learning/classroom-sessions/${recoveredSessionId}/messages`)
    expect(get).toHaveBeenCalledWith(`/learning/classroom-sessions/${recoveredSessionId}/board/annotations`)
    await waitFor(() => expect(feedback.confirm).toHaveBeenCalledWith('Invitación para hablar', 'El docente te invita a activar el micrófono.', { confirmLabel: 'Aceptar invitación', cancelLabel: 'Ahora no' }))
    expect(post).not.toHaveBeenCalledWith(`/learning/classroom-sessions/${recoveredSessionId}/attendance/join`)
  })

  it('connects and toggles the student microphone after accepting an invitation even without active transmission', async () => {
    const sessionId = '77777777-7777-7777-7777-777777777777'
    const startsAtUtc = new Date(Date.now() - 5 * 60_000).toISOString()
    const endsAtUtc = new Date(Date.now() + 55 * 60_000).toISOString()
    get.mockImplementation((path: string) => {
      if (path === '/notifications' || path === '/public/academy-offerings') return Promise.resolve({ data: [] })
      if (path === '/learning/mine') return Promise.resolve({ data: [{
        enrollmentId: 'enrollment-microphone', offeringId: 'offering-microphone', academyName: 'Academia', courseName: 'Curso', offeringName: 'Grupo', availableSessions: 1, content: [], sessions: [{ id: sessionId, startsAtUtc, endsAtUtc, status: 'Open', meetingUrl: 'https://meet.jit.si/XT.Lexon.Session.C_00000000000000000000000000000000_S_77777777777777777777777777777777', joinedAtUtc: startsAtUtc, leftAtUtc: null, assignments: [], transmissionActive: false }],
      }] })
      if (path === `/learning/classroom-sessions/${sessionId}/messages`) return Promise.resolve({ data: [] })
      if (path === `/learning/classroom-sessions/${sessionId}/board`) return Promise.resolve({ data: { classroomSessionId: sessionId, fen: '8/8/8/8/8/8/8/K6k w - - 0 1', revision: 0 } })
      if (path === `/learning/classroom-sessions/${sessionId}/board/annotations`) return Promise.resolve({ data: { classroomSessionId: sessionId, revision: 0, annotations: [] } })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })
    connection.invoke.mockImplementation(((method: string, requestedSessionId: string) => Promise.resolve(method === 'GetClassroomModerationSnapshot'
      ? { classroomSessionId: requestedSessionId, raisedStudentUserIds: [], microphoneStudentUserId: null, microphoneEnabled: false }
      : undefined)) as never)

    render(<MemoryRouter initialEntries={['/academias/aula/enrollment-microphone']}><Routes><Route path="/academias/aula/:enrollmentId" element={<AcademyPage classroomOnly />} /></Routes></MemoryRouter>)

    await waitFor(() => expect(connection.on).toHaveBeenCalledWith('classroom.microphone.invitation', expect.any(Function)))
    const invitation = connection.on.mock.calls.find(([name]) => name === 'classroom.microphone.invitation')?.[1] as (event: object) => void
    invitation({ classroomSessionId: sessionId, studentUserId: 'student', enabled: true })
    await waitFor(() => expect(feedback.confirm).toHaveBeenCalled())
    const microphone = screen.getByRole('button', { name: 'Micrófono' })
    await waitFor(() => expect(microphone).toBeEnabled())
    fireEvent.click(microphone)

    expect(await screen.findByTestId('meeting-panel')).toHaveTextContent(`Aula ${sessionId}`)
    await waitFor(() => expect(toggleMicrophone).toHaveBeenCalledTimes(1))
  })

  it('does not announce classroom presence while the student only browses the academy catalog', async () => {
    const sessionId = '66666666-6666-6666-6666-666666666666'
    get.mockImplementation((path: string) => {
      if (path === '/learning/mine') return Promise.resolve({ data: [{
        enrollmentId: 'enrollment-catalog', offeringId: 'offering-catalog', academyName: 'Academia', courseName: 'Curso', offeringName: 'Grupo', availableSessions: 1, content: [], sessions: [{ id: sessionId, startsAtUtc: new Date().toISOString(), endsAtUtc: new Date(Date.now() + 60_000).toISOString(), status: 'Open', meetingUrl: '', joinedAtUtc: new Date().toISOString(), leftAtUtc: null, assignments: [] }],
      }] })
      if (path === '/notifications' || path === '/public/academy-offerings') return Promise.resolve({ data: [] })
      if (path === '/public/academy-directory?page=1&pageSize=6') return Promise.resolve({ data: { items: [], page: 1, pageSize: 6, totalCount: 0, totalPages: 1 } })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })

    render(<MemoryRouter initialEntries={['/academias']}><AcademyPage /></MemoryRouter>)

    await waitFor(() => expect(connection.invoke).toHaveBeenCalledWith('JoinClassroom', sessionId))
    expect(connection.invoke).not.toHaveBeenCalledWith('EnterClassroomPresence', sessionId)
  })

  it('applies the teacher session-end signal immediately and closes the live classroom tools', async () => {
    const startsAtUtc = new Date(Date.now() - 5 * 60_000).toISOString()
    const endsAtUtc = new Date(Date.now() + 55 * 60_000).toISOString()
    get.mockImplementation((path: string) => {
      if (path === '/notifications' || path === '/public/academy-offerings') return Promise.resolve({ data: [] })
      if (path === '/learning/classroom-sessions/session-ending/messages') return Promise.resolve({ data: [] })
      if (path === '/learning/mine') return Promise.resolve({ data: [{
        enrollmentId: 'enrollment-ending', offeringId: 'offering-ending', academyName: 'Academia en vivo', courseName: 'Curso en vivo', offeringName: 'Grupo en vivo', availableSessions: 1, content: [], sessions: [{ id: 'session-ending', startsAtUtc, endsAtUtc, status: 'Open', meetingUrl: 'https://meet.jit.si/chess-live', joinedAtUtc: null, leftAtUtc: null, assignments: [] }],
      }] })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })

    render(<MemoryRouter initialEntries={['/academias/aula/enrollment-ending']}><Routes><Route path="/academias/aula/:enrollmentId" element={<AcademyPage classroomOnly />} /><Route path="/academias" element={<div>Frontoffice de academias</div>} /></Routes></MemoryRouter>)

    expect(await screen.findByTestId('meeting-panel')).toHaveTextContent('Aula session-ending')
    fireEvent.click(screen.getByRole('button', { name: 'Ver chat' }))
    fireEvent.change(await screen.findByPlaceholderText('Escribe un mensaje para el aula'), { target: { value: 'Mensaje antes del cierre' } })
    expect(await screen.findByRole('button', { name: 'Enviar' })).toBeEnabled()
    expect(screen.getByRole('button', { name: 'Exportar chat CSV' })).toBeEnabled()
    const onHand = connection.on.mock.calls.find(([name]) => name === 'classroom.hand.raised')?.[1] as (event: object) => void
    const onStar = connection.on.mock.calls.find(([name]) => name === 'classroom.star.granted')?.[1] as (event: object) => void
    const onMicrophone = connection.on.mock.calls.find(([name]) => name === 'classroom.microphone.invitation')?.[1] as (event: object) => void
    const onTransmission = connection.on.mock.calls.find(([name]) => name === 'classroom.transmission.status.updated')?.[1] as (event: object) => void
    onHand({ classroomSessionId: 'session-ending', studentUserId: 'student' })
    onStar({ classroomSessionId: 'session-ending', studentUserId: 'student', grantedAtUtc: '2026-11-20T15:02:01Z' })
    onMicrophone({ classroomSessionId: 'session-ending', studentUserId: 'student', enabled: true })
    onTransmission({ eventName: 'classroom.transmission.status.updated', version: 1, eventId: 'student-transmission-started-1', occurredAtUtc: '2026-11-20T15:02:00Z', payload: { classroomSessionId: 'session-ending', isActive: true, meetingUrl: 'https://meet.jit.si/classroom', changedAtUtc: '2026-11-20T15:02:00Z' } })

    expect(await screen.findByText('Levantaste la mano.')).toBeTruthy()
    expect(screen.getByText('¡El docente te otorgó una estrella!')).toBeTruthy()
    expect(screen.getByText('El docente te invitó a activar el micrófono.')).toBeTruthy()
    expect(screen.getByText('El docente inició la transmisión en vivo.')).toBeTruthy()
    expect(screen.getByRole('list', { name: 'Eventos del aula' })).toBeTruthy()

    await waitFor(() => expect(connection.on).toHaveBeenCalledWith('classroom.session.status.updated', expect.any(Function)))
    const onStatus = connection.on.mock.calls.find(([name]) => name === 'classroom.session.status.updated')?.[1] as (event: unknown) => void
    onStatus({ eventName: 'classroom.session.status.updated', version: 1, eventId: 'classroom:session-ending:status:Closed:1', occurredAtUtc: new Date().toISOString(), payload: { classroomSessionId: 'session-ending', status: 'Closed', changedAtUtc: new Date().toISOString() } })

    expect(await screen.findByText('Frontoffice de academias')).toBeTruthy()
    expect(screen.queryByTestId('meeting-panel')).toBeNull()
    expect(screen.queryByPlaceholderText('Escribe un mensaje para el aula')).toBeNull()
    expect(feedback.info).not.toHaveBeenCalledWith('Sesión finalizada', expect.any(String))
  })

  it('replaces a broken managed academy image with the academy fallback instead of a broken image icon', async () => {
    get.mockImplementation((path: string) => {
      if (path === '/notifications' || path === '/public/academy-offerings') return Promise.resolve({ data: [] })
      if (path === '/learning/mine') return Promise.resolve({ data: [{ enrollmentId: 'enrollment-image', academyId: '11111111-1111-1111-1111-111111111111', academyName: 'Academia con imagen', academyLogoPath: '/uploads/academies/11111111111111111111111111111111/logo.png', courseName: 'Curso', offeringId: 'offering-image', offeringName: 'Grupo', availableSessions: 1, sessions: [], content: [] }] })
      if (path === '/public/academy-directory?page=1&pageSize=6') return Promise.resolve({ data: { items: [], page: 1, pageSize: 6, totalCount: 0, totalPages: 1 } })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })

    const view = render(<MemoryRouter><AcademyPage /></MemoryRouter>)

    const images = await view.findAllByRole('img', { name: 'Logo de Academia con imagen' })
    images.forEach((image) => fireEvent.error(image))
    expect(screen.getAllByRole('img', { name: 'Sin imagen para Academia con imagen' })).toHaveLength(2)
    expect(view.container.querySelector('img[src="/uploads/academies/11111111111111111111111111111111/logo.png"]')).toBeNull()
  })

  it('requires confirmation before cancelling the student enrollment', async () => {
    get.mockImplementation((path: string) => {
      if (path === '/notifications' || path === '/public/academy-offerings') return Promise.resolve({ data: [] })
      if (path === '/learning/mine') return Promise.resolve({ data: [{ enrollmentId: 'enrollment-cancel', offeringId: 'offering-cancel', academyName: 'Academia actual', courseName: 'Curso actual', offeringName: 'Grupo actual', availableSessions: 2, sessions: [], content: [] }] })
      if (path === '/public/academy-directory?page=1&pageSize=6') return Promise.resolve({ data: { items: [], page: 1, pageSize: 6, totalCount: 0, totalPages: 1 } })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })

    render(<MemoryRouter><AcademyPage /></MemoryRouter>)

    fireEvent.click(await screen.findByRole('button', { name: 'Salir del curso' }))
    expect(screen.getByRole('dialog', { name: '¿Cancelar matrícula?' })).toHaveTextContent('Curso actual')
    fireEvent.click(screen.getByRole('button', { name: 'Conservar matrícula' }))
    expect(screen.queryByRole('dialog', { name: '¿Cancelar matrícula?' })).toBeNull()
    expect(post).not.toHaveBeenCalled()

    fireEvent.click(screen.getByRole('button', { name: 'Salir del curso' }))
    fireEvent.click(screen.getByRole('button', { name: 'Cancelar matrícula' }))
    await waitFor(() => expect(post).toHaveBeenCalledWith('/learning/academy-offerings/offering-cancel/cancel-enrollment'))
  })

  it('restores academy search and pagination from a shared URL', async () => {
    get.mockImplementation((path: string) => {
      if (path === '/learning/mine' || path === '/notifications' || path === '/public/academy-offerings') return Promise.resolve({ data: [] })
      if (path === '/public/academy-directory?page=2&pageSize=6&search=estrategia') return Promise.resolve({ data: { items: [{ academyId: 'academy-search', name: 'Estrategia Chess', description: 'Resultados compartibles' }], page: 2, pageSize: 6, totalCount: 25, totalPages: 3 } })
      if (path === '/public/academy-directory?page=3&pageSize=6&search=estrategia') return Promise.resolve({ data: { items: [], page: 3, pageSize: 6, totalCount: 25, totalPages: 3 } })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })

    render(<MemoryRouter initialEntries={['/academias?buscar=estrategia&pagina=2']}><AcademyPage /></MemoryRouter>)

    expect(await screen.findByText('Estrategia Chess')).toBeTruthy()
    expect(screen.getByDisplayValue('estrategia')).toBeTruthy()
    expect(screen.getByText('Página 2 de 3')).toBeTruthy()
    fireEvent.click(screen.getByRole('button', { name: 'Siguiente' }))
    await waitFor(() => expect(get).toHaveBeenCalledWith('/public/academy-directory?page=3&pageSize=6&search=estrategia'))
  })

  it('offers a clear recovery when a shared academy search has no results', async () => {
    get.mockImplementation((path: string) => {
      if (path === '/learning/mine' || path === '/notifications' || path === '/public/academy-offerings') return Promise.resolve({ data: [] })
      if (path === '/public/academy-directory?page=2&pageSize=6&search=inexistente') return Promise.resolve({ data: { items: [], page: 2, pageSize: 6, totalCount: 0, totalPages: 1 } })
      if (path === '/public/academy-directory?page=1&pageSize=6') return Promise.resolve({ data: { items: [{ academyId: 'academy-all', name: 'Academia visible', description: '' }], page: 1, pageSize: 6, totalCount: 1, totalPages: 1 } })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })

    render(<MemoryRouter initialEntries={['/academias?buscar=inexistente&pagina=2']}><AcademyPage /></MemoryRouter>)

    expect(await screen.findByText(/No encontramos academias para/)).toBeTruthy()
    fireEvent.click(screen.getByRole('button', { name: 'Limpiar búsqueda' }))
    await waitFor(() => expect(get).toHaveBeenCalledWith('/public/academy-directory?page=1&pageSize=6'))
    expect(await screen.findByText('Academia visible')).toBeTruthy()
  })

  it('distingue una falla del directorio de una búsqueda sin resultados y permite reintentar', async () => {
    let directoryRequests = 0
    get.mockImplementation((path: string) => {
      if (path === '/learning/mine' || path === '/notifications' || path === '/public/academy-offerings') return Promise.resolve({ data: [] })
      if (path === '/public/academies') return Promise.reject(new Error('offline'))
      if (path === '/public/academy-directory?page=1&pageSize=6') {
        directoryRequests += 1
        return directoryRequests === 1
          ? Promise.reject(new Error('offline'))
          : Promise.resolve({ data: { items: [{ academyId: 'academy-recovered', name: 'Academia recuperada', description: '' }], page: 1, pageSize: 6, totalCount: 1, totalPages: 1 } })
      }
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })

    render(<MemoryRouter><AcademyPage /></MemoryRouter>)

    expect(await screen.findByText('No se pudo cargar el directorio de academias.')).toBeTruthy()
    fireEvent.click(screen.getByRole('button', { name: 'Reintentar' }))
    expect(await screen.findByText('Academia recuperada')).toBeTruthy()
    expect(get.mock.calls.filter(([path]) => path === '/public/academy-directory?page=1&pageSize=6')).toHaveLength(2)
  })

  it('reloads recipient-scoped notifications after the notification hub reconnects', async () => {
    render(<MemoryRouter><AcademyPage /></MemoryRouter>)

    await waitFor(() => expect(get).toHaveBeenCalledWith('/notifications'))
    window.dispatchEvent(new Event('chess:notifications-reconnected'))

    await waitFor(() => expect(get.mock.calls.filter(([path]) => path === '/notifications')).toHaveLength(2))
  })

  it('keeps academy notifications out of the academy catalog', async () => {
    let resolveNotifications: ((value: { data: unknown }) => void) | undefined
    get.mockImplementation((path: string) => {
      if (path === '/learning/mine' || path === '/public/academy-offerings') return Promise.resolve({ data: [] })
      if (path === '/notifications') return new Promise((resolve) => { resolveNotifications = resolve })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })
    const view = render(<MemoryRouter><AcademyPage /></MemoryRouter>)
    await waitFor(() => expect(get).toHaveBeenCalledWith('/notifications'))

    window.dispatchEvent(new CustomEvent('chess:notification-created', { detail: { id: 'notification-1', title: 'Aula abierta', body: 'Ya puedes ingresar', createdAtUtc: '2026-11-03T12:00:00Z', readAtUtc: null } }))
    resolveNotifications?.({ data: [] })

    await waitFor(() => expect(resolveNotifications).toBeDefined())
    expect(view.queryByText('Aula abierta')).toBeNull()
  })

  it('refreshes learning when a classroom assignment arrives in real time', async () => {
    render(<MemoryRouter initialEntries={['/academias/aula/enrollment']}><Routes><Route path="/academias/aula/:enrollmentId" element={<AcademyPage classroomOnly />} /></Routes></MemoryRouter>)
    await waitFor(() => expect(get).toHaveBeenCalledWith('/learning/mine'))

    window.dispatchEvent(new CustomEvent('chess:notification-created', { detail: { id: 'assignment-1', type: 'classroom.assignment', title: 'Nueva tarea', body: 'Resuelve el ejercicio', createdAtUtc: '2026-11-03T12:00:00Z', readAtUtc: null } }))

    await waitFor(() => expect(get.mock.calls.filter(([path]) => path === '/learning/mine')).toHaveLength(2))
  })

  it('rehydrates persisted classroom messages after the classroom hub reconnects', async () => {
    get.mockImplementation((path: string) => {
      if (path === '/learning/mine') return Promise.resolve({ data: [{ enrollmentId: 'enrollment', offeringId: 'offering', academyName: 'Academia', courseName: 'Curso', offeringName: 'Oferta', availableSessions: 1, content: [], sessions: [{ id: 'classroom-1', startsAtUtc: '', endsAtUtc: '', status: 'Open', meetingUrl: '', joinedAtUtc: null, leftAtUtc: null, assignments: [] }] }] })
      if (path === '/learning/classroom-sessions/classroom-1/messages') return Promise.resolve({ data: [{ id: 'message-1', classroomSessionId: 'classroom-1', senderUserId: 'teacher', senderName: 'Docente', body: 'Mensaje recuperado', sentAtUtc: '2026-11-03T12:00:00Z' }] })
      if (path === '/public/academy-offerings' || path === '/notifications') return Promise.resolve({ data: [] })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })
    render(<MemoryRouter initialEntries={['/academias/aula/enrollment']}><Routes><Route path="/academias/aula/:enrollmentId" element={<AcademyPage classroomOnly />} /></Routes></MemoryRouter>)

    await waitFor(() => expect(connection.onreconnected).toHaveBeenCalledTimes(1))
    const onReconnected = connection.onreconnected.mock.calls[0][0] as () => void
    onReconnected()

    await waitFor(() => expect(get).toHaveBeenCalledWith('/learning/classroom-sessions/classroom-1/messages'))
  })

  it('allows an enrolled student to send a managed classroom attachment', async () => {
    get.mockImplementation((path: string) => {
      if (path === '/learning/mine') return Promise.resolve({ data: [{ enrollmentId: 'enrollment', offeringId: 'offering', academyName: 'Academia', courseName: 'Curso', offeringName: 'Oferta', availableSessions: 1, content: [], sessions: [{ id: 'classroom-1', startsAtUtc: '', endsAtUtc: '', status: 'Open', meetingUrl: '', joinedAtUtc: null, leftAtUtc: null, assignments: [] }] }] })
      if (path === '/learning/classroom-sessions/classroom-1/messages' || path === '/public/academy-offerings' || path === '/notifications') return Promise.resolve({ data: [] })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })
    post.mockImplementation((path: string) => {
      if (path === '/classroom-sessions/classroom-1/chat-attachments') return Promise.resolve({ data: { key: 'classroom-1/student/file.png', fileName: 'posición.png', contentType: 'image/png' } })
      if (path === '/learning/classroom-sessions/classroom-1/messages') return Promise.resolve({ data: { id: 'message-with-file', classroomSessionId: 'classroom-1', senderUserId: 'student', senderName: 'Alumno', body: '', sentAtUtc: '2026-11-20T12:00:00Z', attachmentKey: 'classroom-1/student/file.png', attachmentFileName: 'posición.png', attachmentContentType: 'image/png' } })
      return Promise.resolve({ data: {} })
    })
    render(<MemoryRouter initialEntries={['/academias/aula/enrollment']}><Routes><Route path="/academias/aula/:enrollmentId" element={<AcademyPage classroomOnly />} /></Routes></MemoryRouter>)

    fireEvent.click(await screen.findByRole('button', { name: 'Ver chat' }))
    const file = new File([new Uint8Array([137, 80, 78, 71, 13, 10, 26, 10])], 'posición.png', { type: 'image/png', lastModified: 1 })
    fireEvent.change(await screen.findByLabelText('Adjunto de classroom-1'), { target: { files: [file] } })
    fireEvent.click(screen.getByRole('button', { name: 'Enviar' }))

    await waitFor(() => expect(post).toHaveBeenCalledWith('/classroom-sessions/classroom-1/chat-attachments', expect.any(FormData), { headers: { 'Content-Type': 'multipart/form-data' } }))
    await waitFor(() => expect(post).toHaveBeenCalledWith('/learning/classroom-sessions/classroom-1/messages', expect.objectContaining({ body: '', attachmentKey: 'classroom-1/student/file.png', attachmentFileName: 'posición.png', attachmentContentType: 'image/png' })))
    expect(await screen.findByRole('button', { name: 'Descargar posición.png' })).toBeTruthy()
    expect(feedback.success).not.toHaveBeenCalledWith('Mensaje enviado', expect.any(String))
  })

  it('sends student chat with Enter, keeps Shift+Enter for a new line and stays silent on success', async () => {
    get.mockImplementation((path: string) => {
      if (path === '/learning/mine') return Promise.resolve({ data: [{ enrollmentId: 'enrollment', offeringId: 'offering', academyName: 'Academia', courseName: 'Curso', offeringName: 'Oferta', availableSessions: 1, content: [], sessions: [{ id: 'classroom-1', startsAtUtc: '', endsAtUtc: '', status: 'Open', meetingUrl: '', joinedAtUtc: null, leftAtUtc: null, assignments: [] }] }] })
      if (path === '/learning/classroom-sessions/classroom-1/messages' || path === '/public/academy-offerings' || path === '/notifications') return Promise.resolve({ data: [] })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })
    post.mockImplementation((path: string) => {
      if (path === '/learning/classroom-sessions/classroom-1/messages') return Promise.resolve({ data: { id: 'message-enter', classroomSessionId: 'classroom-1', senderUserId: 'student', senderName: 'Alumno', body: 'Mensaje por Enter', sentAtUtc: '2026-11-23T12:00:00Z' } })
      return Promise.resolve({ data: {} })
    })
    render(<MemoryRouter initialEntries={['/academias/aula/enrollment']}><Routes><Route path="/academias/aula/:enrollmentId" element={<AcademyPage classroomOnly />} /></Routes></MemoryRouter>)

    fireEvent.click(await screen.findByRole('button', { name: 'Ver chat' }))
    const input = await screen.findByPlaceholderText('Escribe un mensaje para el aula')
    fireEvent.change(input, { target: { value: 'Mensaje por Enter' } })
    fireEvent.keyDown(input, { key: 'Enter', code: 'Enter', shiftKey: true })
    expect(post).not.toHaveBeenCalledWith('/learning/classroom-sessions/classroom-1/messages', expect.anything())
    fireEvent.keyDown(input, { key: 'Enter', code: 'Enter' })

    await waitFor(() => expect(post).toHaveBeenCalledWith('/learning/classroom-sessions/classroom-1/messages', expect.objectContaining({ body: 'Mensaje por Enter' })))
    expect(feedback.success).not.toHaveBeenCalledWith('Mensaje enviado', expect.any(String))
  })

  it('removes an activity after the teacher marks it internal in real time', async () => {
    let activityIsVisible = true
    get.mockImplementation((path: string) => {
      if (path === '/learning/mine') return Promise.resolve({ data: [{ enrollmentId: 'enrollment', offeringId: 'offering', academyName: 'Academia', courseName: 'Curso', offeringName: 'Oferta', availableSessions: 1, content: [{ id: 'module-1', name: 'Módulo', sortOrder: 1, isVisible: true, categories: [{ id: 'category-1', name: 'Categoría', description: '', sortOrder: 1, isVisible: true, activities: activityIsVisible ? [{ id: 'activity-1', name: 'Evaluación visible', description: '', activityType: 'test', estimatedMinutes: 10, maximumQuestions: 5, sortOrder: 1, isVisible: true, sheets: [] }] : [] }] }], sessions: [{ id: 'classroom-1', startsAtUtc: '', endsAtUtc: '', status: 'Open', meetingUrl: '', joinedAtUtc: null, leftAtUtc: null, assignments: [] }] }] })
      if (path === '/public/academy-offerings' || path === '/notifications') return Promise.resolve({ data: [] })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })
    render(<MemoryRouter initialEntries={['/academias/aula/enrollment']}><Routes><Route path="/academias/aula/:enrollmentId" element={<AcademyPage classroomOnly />} /></Routes></MemoryRouter>)

    expect((await screen.findAllByText(/Evaluación visible/)).length).toBeGreaterThan(0)
    await waitFor(() => expect(connection.on).toHaveBeenCalledWith('classroom.content.visibility.updated', expect.any(Function)))
    const onVisibilityChanged = connection.on.mock.calls.find(([name]) => name === 'classroom.content.visibility.updated')?.[1] as (event: unknown) => void
    activityIsVisible = false
    onVisibilityChanged({ eventId: 'visibility-hidden', eventName: 'classroom.content.visibility.updated', version: 1, payload: { classroomSessionId: 'classroom-1', courseId: 'course-1', activityId: 'activity-1', isVisible: false, changedAtUtc: '2026-11-20T12:00:00Z' } })

    await waitFor(() => expect(screen.queryAllByText(/Evaluación visible/)).toHaveLength(0))
  })

  it('keeps a newer classroom-board realtime snapshot when the manual HTTP read resolves late', async () => {
    let resolveBoard: ((value: { data: unknown }) => void) | undefined
    let boardReads = 0
    const persistedFen = '8/8/8/8/8/8/8/K6k w - - 0 1'
    const realtimeFen = '8/8/8/8/8/8/8/K5k1 w - - 0 1'
    get.mockImplementation((path: string) => {
      if (path === '/learning/mine') return Promise.resolve({ data: [{ enrollmentId: 'enrollment', offeringId: 'offering', academyName: 'Academia', courseName: 'Curso', offeringName: 'Oferta', availableSessions: 1, content: [], sessions: [{ id: 'classroom-1', startsAtUtc: '', endsAtUtc: '', status: 'Open', meetingUrl: '', joinedAtUtc: null, leftAtUtc: null, assignments: [] }] }] })
      if (path === '/learning/classroom-sessions/classroom-1/board') {
        boardReads += 1
        return boardReads === 1
          ? new Promise((resolve) => { resolveBoard = resolve })
          : Promise.resolve({ data: { classroomSessionId: 'classroom-1', fen: realtimeFen, revision: 3 } })
      }
      if (path === '/learning/classroom-sessions/classroom-1/board/annotations') return Promise.resolve({ data: { classroomSessionId: 'classroom-1', revision: 0, annotations: [] } })
      if (path === '/public/academy-offerings' || path === '/notifications') return Promise.resolve({ data: [] })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })
    render(<MemoryRouter initialEntries={['/academias/aula/enrollment']}><Routes><Route path="/academias/aula/:enrollmentId" element={<AcademyPage classroomOnly />} /></Routes></MemoryRouter>)

    await screen.findByRole('button', { name: 'Ver tablero de aula' })
    await waitFor(() => expect(connection.on).toHaveBeenCalledWith('classroom.board.updated', expect.any(Function)))
    fireEvent.click(screen.getByRole('button', { name: 'Ver tablero de aula' }))
    const onBoardUpdated = connection.on.mock.calls.find(([name]) => name === 'classroom.board.updated')?.[1] as (event: unknown) => void
    onBoardUpdated({ eventId: 'classroom-board-race', eventName: 'classroom.board.updated', version: 1, payload: { classroomSessionId: 'classroom-1', fen: realtimeFen, revision: 3 } })
    resolveBoard?.({ data: { classroomSessionId: 'classroom-1', fen: persistedFen, revision: 2 } })

    expect(await screen.findByDisplayValue(realtimeFen)).toBeTruthy()
    await waitFor(() => expect(connection.on).toHaveBeenCalledWith('classroom.board.synchronized', expect.any(Function)))
    const synchronizedFen = '8/8/8/8/8/8/8/K4k2 w - - 0 1'
    const onBoardSynchronized = connection.on.mock.calls.find(([name]) => name === 'classroom.board.synchronized')?.[1] as (event: unknown) => void
    onBoardSynchronized({ eventId: 'classroom-board-sync-1', eventName: 'classroom.board.synchronized', version: 1, payload: {
      synchronizationId: 'sync-1',
      synchronizedAtUtc: '2026-11-20T12:00:00Z',
      board: { classroomSessionId: 'classroom-1', fen: synchronizedFen, revision: 3 },
      annotations: { classroomSessionId: 'classroom-1', revision: 0, annotations: [] },
    } })
    expect(await screen.findByDisplayValue(synchronizedFen)).toBeTruthy()
    expect(feedback.info).toHaveBeenCalledWith('Tablero sincronizado', 'Se restauró el estado autoritativo enviado por el docente.')
    const boardReadsBeforeManualSynchronization = boardReads
    fireEvent.click(screen.getByRole('button', { name: 'Sincronizar' }))
    await waitFor(() => expect(boardReads).toBeGreaterThan(boardReadsBeforeManualSynchronization))
    expect(feedback.success).toHaveBeenCalledWith('Tablero sincronizado', 'Se restauró la posición autoritativa sin crear una jugada nueva.')
  })

  it('shows a loading state instead of the empty enrollment state during initial learning recovery', async () => {
    let resolveLearning: ((value: { data: unknown }) => void) | undefined
    get.mockImplementation((path: string) => {
      if (path === '/learning/mine') return new Promise((resolve) => { resolveLearning = resolve })
      if (path === '/public/academy-offerings' || path === '/notifications') return Promise.resolve({ data: [] })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })

    render(<MemoryRouter initialEntries={['/academias/aula/enrollment']}><Routes><Route path="/academias/aula/:enrollmentId" element={<AcademyPage classroomOnly />} /></Routes></MemoryRouter>)

    expect(await screen.findByRole('heading', { name: 'Cargando tus cursos…' })).toBeTruthy()
    expect(screen.queryByRole('heading', { name: 'Aún no tienes cursos activos' })).toBeNull()
    resolveLearning?.({ data: [] })
    expect(await screen.findByRole('heading', { name: 'No se encontró esta aula' })).toBeTruthy()
  })

  it('persists the authoritative evaluation lifecycle and closes answers after finishing', async () => {
    let learningReads = 0
    const evaluationStates = ['Pending', 'InProgress', 'Answered', 'Finished'] as const
    const learningProjection = (projectionState: typeof evaluationStates[number]) => ({
      enrollmentId: 'enrollment-evaluation', offeringId: 'offering-evaluation', academyName: 'Academia', courseName: 'Curso', offeringName: 'Grupo', availableSessions: 1,
      sessions: [],
      content: [{
        id: 'module-evaluation', name: 'Módulo', sortOrder: 1, isVisible: true,
        categories: [{
          id: 'category-evaluation', name: 'Evaluaciones', description: '', sortOrder: 1, isVisible: true,
          activities: [{
            id: 'activity-evaluation', name: 'Evaluación final', description: '', activityType: 'test', estimatedMinutes: 10, maximumQuestions: 1, sortOrder: 1, isVisible: true,
            evaluationStatus: projectionState === 'Pending' ? 'Pending' : projectionState === 'Finished' ? 'Finished' : 'InProgress',
            evaluationStartedAtUtc: projectionState === 'Pending' ? null : '2026-11-21T12:00:00Z',
            evaluationFinishedAtUtc: projectionState === 'Finished' ? '2026-11-21T12:05:00Z' : null,
            evaluationAnsweredQuestions: projectionState === 'Answered' || projectionState === 'Finished' ? 1 : 0,
            evaluationTotalQuestions: 1,
            evaluationScore: projectionState === 'Answered' || projectionState === 'Finished' ? 10 : 0,
            evaluationMaximumScore: 10,
            sheets: [{
              id: 'sheet-evaluation', name: 'Pregunta final', description: 'Elige una opción', text1: '¿Cuál es la respuesta?', score: 10, sortOrder: 1, isCompleted: projectionState === 'Answered' || projectionState === 'Finished',
              questionType: 'UnaOpcion', timeLimitMinutes: 0,
              options: [{ id: 'option-evaluation', name: 'Opción correcta', description: '', sortOrder: 1 }],
            }],
          }],
        }],
      }],
    })
    get.mockImplementation((path: string) => {
      if (path === '/learning/mine') {
        const state = evaluationStates[Math.min(learningReads, evaluationStates.length - 1)]
        learningReads += 1
        return Promise.resolve({ data: [learningProjection(state)] })
      }
      if (path === '/notifications' || path === '/public/academy-offerings') return Promise.resolve({ data: [] })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })
    post.mockImplementation((path: string) => {
      if (path.endsWith('/evaluation/start')) return Promise.resolve({ data: { status: 'InProgress' } })
      if (path.endsWith('/evaluation/finish')) return Promise.resolve({ data: { status: 'Finished' } })
      if (path === '/learning/course-sheets/sheet-evaluation/responses') return Promise.resolve({ data: { id: 'result', score: 10, isCorrect: true, elapsedSeconds: 1 } })
      return Promise.reject(new Error(`Unexpected POST ${path}`))
    })

    render(<MemoryRouter initialEntries={['/academias/aula/enrollment-evaluation']}><Routes><Route path="/academias/aula/:enrollmentId" element={<AcademyPage classroomOnly />} /></Routes></MemoryRouter>)

    expect(await screen.findByRole('button', { name: 'Iniciar' })).toBeTruthy()
    expect(screen.queryByText('Pregunta final')).toBeNull()
    fireEvent.click(screen.getByRole('button', { name: 'Iniciar' }))
    await waitFor(() => expect(post).toHaveBeenCalledWith('/learning/enrollments/enrollment-evaluation/activities/activity-evaluation/evaluation/start'))
    expect(await screen.findByText('Pregunta final')).toBeTruthy()
    expect(screen.getByText(/Evaluación en proceso/)).toBeTruthy()
    expect(screen.getByRole('radio', { name: /Opción correcta/ })).toBeTruthy()

    expect(screen.getByRole('button', { name: 'Finalizar' })).toBeDisabled()
    fireEvent.click(screen.getByRole('radio', { name: /Opción correcta/ }))
    fireEvent.click(screen.getByRole('button', { name: 'Enviar respuesta' }))
    await waitFor(() => expect(post).toHaveBeenCalledWith('/learning/course-sheets/sheet-evaluation/responses', expect.objectContaining({ enrollmentId: 'enrollment-evaluation' })))
    expect((await screen.findByText(/Progreso:/)).closest('p')).toHaveTextContent('1 de 1')

    fireEvent.click(screen.getByRole('button', { name: 'Finalizar' }))
    await waitFor(() => expect(post).toHaveBeenCalledWith('/learning/enrollments/enrollment-evaluation/activities/activity-evaluation/evaluation/finish'))
    expect(await screen.findByText(/Evaluación finalizada/)).toBeTruthy()
    expect(screen.queryByRole('radio', { name: /Opción correcta/ })).toBeNull()
    expect(screen.queryByRole('button', { name: 'Enviar respuesta' })).toBeNull()
    expect(feedback.success).toHaveBeenCalledWith('Evaluación finalizada', 'Las respuestas quedaron cerradas y ya no pueden modificarse.')
  })

  it('recovers the absolute evaluation deadline and closes an expired attempt without exposing answers', async () => {
    const expiresAt = new Date(Date.now() - 1_000).toISOString()
    get.mockImplementation((path: string) => {
      if (path === '/learning/mine') return Promise.resolve({ data: [{
        enrollmentId: 'enrollment-expired', offeringId: 'offering-expired', academyName: 'Academia', courseName: 'Curso', offeringName: 'Grupo', availableSessions: 1, sessions: [],
        content: [{ id: 'module-expired', name: 'Módulo', categories: [{ id: 'category-expired', name: 'Evaluaciones', description: '', activities: [{
          id: 'activity-expired', name: 'Evaluación vencida', description: '', activityType: 'test', estimatedMinutes: 1,
          evaluationStatus: 'InProgress', evaluationStartedAtUtc: new Date(Date.now() - 61_000).toISOString(), evaluationExpiresAtUtc: expiresAt, evaluationFinishedAtUtc: null,
          sheets: [{ id: 'sheet-expired', name: 'Pregunta vencida', description: '', text1: '', score: 10, isCompleted: false, questionType: 'UnaOpcion', timeLimitMinutes: 1, options: [{ id: 'option-expired', name: 'Respuesta vencida', description: '', sortOrder: 1 }] }],
        }] }] }],
      }] })
      if (path === '/notifications' || path === '/public/academy-offerings') return Promise.resolve({ data: [] })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })
    post.mockResolvedValue({ data: { status: 'Finished', expiresAtUtc: expiresAt, finishedAtUtc: expiresAt } })

    render(<MemoryRouter initialEntries={['/academias/aula/enrollment-expired']}><Routes><Route path="/academias/aula/:enrollmentId" element={<AcademyPage classroomOnly />} /></Routes></MemoryRouter>)

    expect(await screen.findByText('Tiempo finalizado.')).toBeTruthy()
    expect(screen.getByText('Pregunta vencida')).toBeTruthy()
    expect(screen.queryByRole('radio', { name: /Respuesta vencida/ })).toBeNull()
    expect(screen.queryByRole('button', { name: 'Enviar respuesta' })).toBeNull()
    await waitFor(() => expect(post).toHaveBeenCalledWith('/learning/enrollments/enrollment-expired/activities/activity-expired/evaluation/finish'))
  })

  it('shows a recoverable countdown calculated from the persisted deadline', async () => {
    const expiresAt = new Date(Date.now() + 65_000).toISOString()
    get.mockImplementation((path: string) => {
      if (path === '/learning/mine') return Promise.resolve({ data: [{
        enrollmentId: 'enrollment-timed', offeringId: 'offering-timed', academyName: 'Academia', courseName: 'Curso', offeringName: 'Grupo', availableSessions: 1, sessions: [],
        content: [{ id: 'module-timed', name: 'Módulo', categories: [{ id: 'category-timed', name: 'Evaluaciones', description: '', activities: [{
          id: 'activity-timed', name: 'Evaluación con tiempo', description: '', activityType: 'test', estimatedMinutes: 1,
          evaluationStatus: 'InProgress', evaluationStartedAtUtc: new Date().toISOString(), evaluationExpiresAtUtc: expiresAt, evaluationFinishedAtUtc: null, sheets: [],
        }] }] }],
      }] })
      if (path === '/notifications' || path === '/public/academy-offerings') return Promise.resolve({ data: [] })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    })

    render(<MemoryRouter initialEntries={['/academias/aula/enrollment-timed']}><Routes><Route path="/academias/aula/:enrollmentId" element={<AcademyPage classroomOnly />} /></Routes></MemoryRouter>)

    expect(await screen.findByText(/Tiempo restante: 01:0[3-5]/)).toBeTruthy()
    expect(screen.getByRole('button', { name: 'Finalizar' })).toBeTruthy()
  })
})
