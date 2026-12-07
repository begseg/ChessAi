import { act, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { TeacherPage } from './TeacherPage'

const { connection, feedback, get, put, post, del, requestCapture, finishCapture } = vi.hoisted(() => ({
  connection: { on: vi.fn(), off: vi.fn(), onreconnecting: vi.fn(), onreconnected: vi.fn(), onclose: vi.fn(), invoke: vi.fn().mockResolvedValue(undefined), start: vi.fn().mockResolvedValue(undefined), stop: vi.fn().mockResolvedValue(undefined) },
  feedback: { confirm: vi.fn(() => Promise.resolve(true)), error: vi.fn(), info: vi.fn(), success: vi.fn() },
  get: vi.fn((path: string) => path === '/teaching/mine'
    ? Promise.resolve({ data: [
      { id: 'session-target', academyName: 'Academia destino', courseName: 'Curso destino', offeringName: 'Grupo destino', startsAtUtc: '2026-11-19T15:00:00Z', endsAtUtc: '2026-11-19T16:00:00Z', status: 'Scheduled', meetingUrl: '' },
      { id: 'session-other', academyName: 'Otra academia', courseName: 'Otro curso', offeringName: 'Otro grupo', startsAtUtc: '2026-11-20T15:00:00Z', endsAtUtc: '2026-11-20T16:00:00Z', status: 'Scheduled', meetingUrl: '' },
    ] })
    : path === '/teaching/sessions/session-target/content'
      ? Promise.resolve({ data: [{ id: 'module-1', name: 'Módulo', sortOrder: 1, isVisible: true, categories: [{ id: 'category-1', name: 'Categoría', description: '', sortOrder: 1, isVisible: true, activities: [{ id: 'activity-1', name: 'Evaluación', description: '', activityType: 'test', estimatedMinutes: 10, maximumQuestions: 5, sortOrder: 1, isVisible: false, sheets: [{ id: 'sheet-1', name: 'Pregunta 1', description: '', text1: '¿Cuál es la pieza?', score: 10, sortOrder: 1, questionType: 'UnaOpcion', options: [] }] }, { id: 'activity-board', name: 'Tablero principal', description: '', activityType: 'board', estimatedMinutes: 0, maximumQuestions: null, sortOrder: 2, isVisible: false, sheets: [] }, { id: 'activity-board-pgn', name: 'Tablero con PGN', description: '', activityType: 'board', estimatedMinutes: 0, maximumQuestions: null, sortOrder: 3, isVisible: true, sheets: [{ id: 'sheet-board-pgn', name: 'PGN', description: '', text1: '1. d4 d5 *', score: 0, sortOrder: 1, questionType: 'UnaOpcion', options: [] }] }, { id: 'activity-board-third', name: 'Tablero tercero', description: '', activityType: 'board', estimatedMinutes: 0, maximumQuestions: null, sortOrder: 4, isVisible: true, sheets: [] }] }] }] })
      : path === '/teaching/sessions/session-target/board'
        ? Promise.resolve({ data: { classroomSessionId: 'session-target', fen: '8/8/8/8/8/8/8/K6k w - - 0 1', revision: 0 } })
        : path === '/teaching/sessions/session-target/board/annotations'
          ? Promise.resolve({ data: { classroomSessionId: 'session-target', revision: 0, annotations: [] } })
      : path === '/teaching/sessions/session-target/evaluations/activity-1/results'
        ? Promise.resolve({ data: { classroomSessionId: 'session-target', courseActivityId: 'activity-1', activityName: 'Evaluación', summary: { registeredStudents: 3, submittedStudents: 2, completedStudents: 1, averageScore: 8.5, highestScore: 10, lowestScore: 7 }, students: [{ enrollmentId: 'enrollment-1', studentUserId: 'student-1', studentName: 'Alumna QA', studentEmail: 'alumna@chess.local', status: 'Finished', score: 10, maximumScore: 10, answeredQuestions: 1, totalQuestions: 1, questions: [{ courseSheetId: 'sheet-1', questionNumber: 1, questionName: 'Pregunta 1', score: 10, maximumScore: 10, isCorrect: true, elapsedSeconds: 18, submittedAtUtc: '2026-11-21T12:00:00Z', selectedAnswers: 'Dama' }] }] } })
      : Promise.reject(new Error(`Unexpected GET ${path}`))),
  put: vi.fn((path: string, body?: { fen?: string; pgn?: string }) => path.endsWith('/board/fen')
    ? Promise.resolve({ data: { classroomSessionId: 'session-target', fen: body?.fen, revision: 1 } })
    : path.endsWith('/board/pgn')
      ? Promise.resolve({ data: { classroomSessionId: 'session-target', fen: body?.pgn?.includes('d4') ? '8/8/8/3p4/3P4/8/8/K6k w - - 0 2' : '8/8/8/8/8/8/8/K6k w - - 0 1', pgn: body?.pgn, pgnSelectedPath: '0/0', revision: 2 } })
      : Promise.resolve({ data: {} })),
  post: vi.fn(() => Promise.resolve({ data: [{ id: 'module-2', name: 'Nuevo', sortOrder: 2, categories: [{ id: 'category-2', name: 'Categoría', description: '', sortOrder: 1, activities: [{ id: 'activity-2', name: 'Tablero', description: '', activityType: 'board', estimatedMinutes: 0, maximumQuestions: null, sortOrder: 1, isVisible: true, sheets: [] }] }] }] })),
  del: vi.fn(() => Promise.resolve({ data: [] })),
  requestCapture: vi.fn(() => Promise.resolve('started')),
  finishCapture: vi.fn(() => Promise.resolve('completed')),
}))

vi.mock('../app/hooks', () => ({
  useAppSelector: (selector: (state: unknown) => unknown) => selector({ auth: { accessToken: 'token', user: { userId: 'teacher', displayName: 'Docente' } } }),
}))
vi.mock('../components/FeedbackDialog', () => ({ useFeedback: () => feedback }))
vi.mock('../infrastructure/http/apiClient', () => ({ apiClient: { get, put, post, delete: del } }))
vi.mock('../infrastructure/realtime/realtimeClient', async (importOriginal) => {
  const actual = await importOriginal<typeof import('../infrastructure/realtime/realtimeClient')>()
  return { ...actual, createAuthenticatedHubConnection: () => connection }
})
vi.mock('../features/classroom/ClassroomRecordingPanel', async () => {
  const React = await import('react')
  return {
    ClassroomRecordingPanel: React.forwardRef((_props, ref) => {
      React.useImperativeHandle(ref, () => ({ requestCapture, finishCapture }))
      return null
    }),
  }
})
vi.mock('../features/classroom/JitsiMeetingPanel', () => ({ JitsiMeetingPanel: ({ session }: { session: { id: string } }) => <div data-testid="meeting-panel">Aula {session.id}</div> }))
vi.mock('../features/chess/ClassroomChessBoard', () => ({ ClassroomChessBoard: ({ fen }: { fen: string }) => <div data-testid="classroom-board">{fen}</div> }))

describe('TeacherPage dedicated classroom', () => {
  beforeEach(() => {
    localStorage.clear()
    sessionStorage.clear()
    feedback.confirm.mockClear().mockResolvedValue(true)
    feedback.error.mockClear()
    feedback.info.mockClear()
    feedback.success.mockClear()
    get.mockClear()
    put.mockClear()
    post.mockClear()
    del.mockClear()
    requestCapture.mockClear().mockResolvedValue('started')
    finishCapture.mockClear().mockResolvedValue('completed')
    connection.on.mockClear()
    connection.off.mockClear()
    connection.onreconnecting.mockClear()
    connection.onreconnected.mockClear()
    connection.onclose.mockClear()
    connection.invoke.mockReset().mockResolvedValue(undefined)
    connection.start.mockClear()
    connection.stop.mockClear()
  })

  it('loads the selected non-board activity in the central classroom workspace', async () => {
    const { container } = render(<MemoryRouter initialEntries={['/docente/aula/session-target']}><Routes><Route path="/docente/aula/:sessionId" element={<TeacherPage classroomOnly />} /></Routes></MemoryRouter>)

    expect(await screen.findByRole('heading', { name: 'Evaluación' })).toBeTruthy()
    expect(screen.getByText('¿Cuál es la pieza?')).toBeTruthy()
    expect(screen.getByText('Cuestionario')).toBeTruthy()
    expect(container.querySelector('.teacher-content-activity.is-selected')).toHaveAttribute('aria-pressed', 'true')
    const activity = container.querySelector('.teacher-content-activity.is-selected')!
    const category = activity.closest('.teacher-content-category')
    expect(category).toBeTruthy()
    expect(category?.closest('.teacher-content-module')).toBeTruthy()
  })

  it('loads and displays the board when the teacher selects the board activity', async () => {
    const { container } = render(<MemoryRouter initialEntries={['/docente/aula/session-target']}><Routes><Route path="/docente/aula/:sessionId" element={<TeacherPage classroomOnly />} /></Routes></MemoryRouter>)

    const boardActivity = await screen.findByText('Tablero principal', { selector: '.teacher-content-activity strong' })
    fireEvent.click(boardActivity.closest('.teacher-content-activity')!)

    await waitFor(() => expect(get).toHaveBeenCalledWith('/teaching/sessions/session-target/board'))
    await waitFor(() => expect(get).toHaveBeenCalledWith('/teaching/sessions/session-target/board/annotations'))
    expect(await screen.findByTestId('classroom-board')).toHaveTextContent('rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR')
    expect(container.querySelector('.teacher-classroom-board')).toHaveClass('is-active')
  })

  it('keeps every board activity isolated and restores its own position when selected again', async () => {
    render(<MemoryRouter initialEntries={['/docente/aula/session-target']}><Routes><Route path="/docente/aula/:sessionId" element={<TeacherPage classroomOnly />} /><Route path="/docente" element={<div>Frontoffice docente</div>} /></Routes></MemoryRouter>)

    const first = await screen.findByText('Tablero principal', { selector: '.teacher-content-activity strong' })
    fireEvent.click(first.closest('.teacher-content-activity')!)
    expect(await screen.findByTestId('classroom-board')).toHaveTextContent('rnbqkbnr/pppppppp')

    const second = screen.getByText('Tablero con PGN', { selector: '.teacher-content-activity strong' })
    fireEvent.click(second.closest('.teacher-content-activity')!)
    await waitFor(() => expect(screen.getByTestId('classroom-board')).toHaveTextContent('3p4/3P4'))
    expect(put).toHaveBeenCalledWith('/teaching/sessions/session-target/board/pgn', expect.objectContaining({ pgn: '1. d4 d5 *' }))

    const third = screen.getByText('Tablero tercero', { selector: '.teacher-content-activity strong' })
    fireEvent.click(third.closest('.teacher-content-activity')!)
    await waitFor(() => expect(screen.getByTestId('classroom-board')).toHaveTextContent('rnbqkbnr/pppppppp'))

    fireEvent.click(second.closest('.teacher-content-activity')!)
    await waitFor(() => expect(screen.getByTestId('classroom-board')).toHaveTextContent('3p4/3P4'))
  })

  it('opens each assigned classroom in a separate safe route', async () => {
    render(<MemoryRouter><TeacherPage /></MemoryRouter>)

    const links = await screen.findAllByRole('link', { name: 'Entrar al aula' })
    expect(links[0]).toHaveAttribute('href', '/docente/aula/session-target?returnUrl=%2Fdocente')
    expect(links[0]).toHaveAttribute('target', '_blank')
    expect(links[0]).toHaveAttribute('rel', 'noopener noreferrer')
  })

  it('isolates the requested session in the dedicated classroom route', async () => {
    render(<MemoryRouter initialEntries={['/docente/aula/session-target?returnUrl=%2Facademias%3Fbuscar%3Dmercado']}><Routes><Route path="/docente/aula/:sessionId" element={<TeacherPage classroomOnly />} /></Routes></MemoryRouter>)

    expect(await screen.findByText((_, element) => element?.classList.contains('teacher-session-title') === true && element.textContent?.includes('Curso destino') === true)).toBeTruthy()
    expect(screen.queryByText('Otro curso')).toBeNull()
    expect(screen.getByRole('link', { name: 'Volver' })).toHaveAttribute('href', '/academias?buscar=mercado')
    expect(screen.getByRole('button', { name: 'Iniciar sesión' })).toBeEnabled()
    expect(screen.queryByRole('button', { name: 'Finalizar sesión' })).toBeNull()
  })

  it('uses the legacy LMSCourse header, sidebar, workspace and toolbar zones', async () => {
    const { container } = render(<MemoryRouter initialEntries={['/docente/aula/session-target']}><Routes><Route path="/docente/aula/:sessionId" element={<TeacherPage classroomOnly />} /></Routes></MemoryRouter>)

    await screen.findByText((_, element) => element?.classList.contains('teacher-session-title') === true && element.textContent?.includes('Curso destino') === true)

    expect(container.querySelector('.teacher-classroom-page')).toBeTruthy()
    expect(container.querySelector('.teacher-classroom-container')).toBeTruthy()
    expect(container.querySelector('.teacher-classroom-shell')).toBeTruthy()
    expect(container.querySelector('.teacher-classroom-course-header')).toBeTruthy()
    expect(container.querySelector('.teacher-classroom-toolbar')).toBeTruthy()
    expect(container.querySelector('.teacher-classroom-sidebar')).toBeTruthy()
    expect(container.querySelector('.teacher-classroom-workspace')).toBeTruthy()
    expect(screen.getByRole('tablist', { name: 'Grupos de herramientas' })).toBeTruthy()
    expect(screen.getAllByRole('tab').map((tab) => tab.textContent)).toEqual(['Sesión', 'Tablero', 'Ejercicio', 'Editar'])
    expect(screen.queryByRole('tab', { name: 'Presentación' })).toBeNull()
    expect(screen.queryByRole('tab', { name: 'Interacción' })).toBeNull()
    expect(screen.getByRole('button', { name: 'Iniciar sesión' })).toHaveAttribute('title', 'Iniciar la clase ahora')
    fireEvent.click(screen.getByRole('tab', { name: 'Tablero' }))
    expect(screen.getByRole('tab', { name: 'Tablero' })).toHaveAttribute('aria-selected', 'true')
    expect(screen.getByRole('button', { name: 'Pant. Completa' })).toBeTruthy()
    expect(screen.getByRole('button', { name: 'Girar' })).toBeTruthy()
    expect(screen.getByRole('button', { name: 'Cargar PGN' })).toBeEnabled()
    expect(screen.getByRole('button', { name: 'FEN' })).toBeEnabled()
    expect(screen.getByRole('button', { name: 'Análisis' })).toBeEnabled()
    expect(screen.queryByRole('button', { name: 'Sincronizar' })).toBeNull()
  })

  it('confirms and starts only the assigned classroom through the teaching route', async () => {
    post.mockResolvedValueOnce({ data: { id: 'session-target', academyName: 'Academia destino', courseName: 'Curso destino', offeringName: 'Grupo destino', startsAtUtc: '2026-11-19T15:00:00Z', endsAtUtc: '2026-11-19T16:00:00Z', status: 'Open', meetingUrl: '' } } as never)
    render(<MemoryRouter initialEntries={['/docente/aula/session-target']}><Routes><Route path="/docente/aula/:sessionId" element={<TeacherPage classroomOnly />} /></Routes></MemoryRouter>)

    fireEvent.click(await screen.findByRole('button', { name: 'Iniciar sesión' }))

    await waitFor(() => expect(feedback.confirm).toHaveBeenCalledWith('¿Iniciar sesión?', expect.stringContaining('La videollamada'), { confirmLabel: 'Iniciar sesión', cancelLabel: 'Volver' }))
    await waitFor(() => expect(post).toHaveBeenCalledWith('/teaching/sessions/session-target/open'))
    await waitFor(() => expect(requestCapture).toHaveBeenCalledTimes(1))
    expect(feedback.success).toHaveBeenCalledWith('Sesión iniciada', expect.stringContaining('autoriza la pantalla completa'))
  })

  it('does not start the classroom when the teacher cancels confirmation', async () => {
    feedback.confirm.mockResolvedValueOnce(false)
    render(<MemoryRouter initialEntries={['/docente/aula/session-target']}><Routes><Route path="/docente/aula/:sessionId" element={<TeacherPage classroomOnly />} /></Routes></MemoryRouter>)

    fireEvent.click(await screen.findByRole('button', { name: 'Iniciar sesión' }))

    await waitFor(() => expect(feedback.confirm).toHaveBeenCalled())
    expect(post).not.toHaveBeenCalledWith('/teaching/sessions/session-target/open')
  })

  it('keeps the classroom open when the teacher continues without recording', async () => {
    requestCapture.mockResolvedValueOnce('skipped')
    post.mockResolvedValueOnce({ data: { id: 'session-target', academyName: 'Academia destino', courseName: 'Curso destino', offeringName: 'Grupo destino', startsAtUtc: '2026-11-19T15:00:00Z', endsAtUtc: '2026-11-19T16:00:00Z', status: 'Open', meetingUrl: '' } } as never)
    render(<MemoryRouter initialEntries={['/docente/aula/session-target']}><Routes><Route path="/docente/aula/:sessionId" element={<TeacherPage classroomOnly />} /></Routes></MemoryRouter>)

    fireEvent.click(await screen.findByRole('button', { name: 'Iniciar sesión' }))

    await waitFor(() => expect(requestCapture).toHaveBeenCalledTimes(1))
    expect(post).toHaveBeenCalledWith('/teaching/sessions/session-target/open')
    expect(post).not.toHaveBeenCalledWith('/teaching/sessions/session-target/close')
    expect(feedback.error).not.toHaveBeenCalled()
  })

  it('waits for the recording to reach a terminal state before confirming the closed classroom', async () => {
    let resolveRecording!: (value: string) => void
    finishCapture.mockReturnValueOnce(new Promise((resolve) => { resolveRecording = resolve }))
    get.mockResolvedValueOnce({ data: [{ id: 'session-target', academyName: 'Academia destino', courseName: 'Curso destino', offeringName: 'Grupo destino', startsAtUtc: '2026-11-19T15:00:00Z', endsAtUtc: '2026-11-19T16:00:00Z', status: 'Open', meetingUrl: '' }] })
    post.mockResolvedValueOnce({ data: { id: 'session-target', academyName: 'Academia destino', courseName: 'Curso destino', offeringName: 'Grupo destino', startsAtUtc: '2026-11-19T15:00:00Z', endsAtUtc: '2026-11-19T16:00:00Z', status: 'Closed', meetingUrl: '' } } as never)
    localStorage.setItem('classroom_preloaded_selection_v1:session-target:teacher', JSON.stringify({ difficulty: 'Easy', topicId: 'topic', exerciseId: 'exercise' }))
    render(<MemoryRouter initialEntries={['/docente/aula/session-target']}><Routes><Route path="/docente/aula/:sessionId" element={<TeacherPage classroomOnly />} /><Route path="/docente" element={<div>Frontoffice docente</div>} /></Routes></MemoryRouter>)

    fireEvent.click(await screen.findByRole('button', { name: 'Finalizar sesión' }))

    await waitFor(() => expect(finishCapture).toHaveBeenCalledTimes(1))
    expect(post).not.toHaveBeenCalledWith('/teaching/sessions/session-target/close')
    expect(feedback.success).not.toHaveBeenCalledWith('Sesión finalizada', expect.any(String))
    resolveRecording('completed')
    await waitFor(() => expect(post).toHaveBeenCalledWith('/teaching/sessions/session-target/close'))
    await waitFor(() => expect(feedback.success).toHaveBeenCalledWith('Sesión finalizada', expect.stringContaining('aula quedó cerrada')))
    expect(await screen.findByText('Frontoffice docente')).toBeTruthy()
    expect(screen.queryByRole('button', { name: 'Finalizar sesión' })).toBeNull()
    expect(localStorage.getItem('classroom_preloaded_selection_v1:session-target:teacher')).toBeNull()
  })

  it('keeps the classroom open when the recording cannot complete or abort', async () => {
    finishCapture.mockResolvedValueOnce('failed')
    get.mockResolvedValueOnce({ data: [{ id: 'session-target', academyName: 'Academia destino', courseName: 'Curso destino', offeringName: 'Grupo destino', startsAtUtc: '2026-11-19T15:00:00Z', endsAtUtc: '2026-11-19T16:00:00Z', status: 'Open', meetingUrl: '' }] })
    render(<MemoryRouter initialEntries={['/docente/aula/session-target']}><Routes><Route path="/docente/aula/:sessionId" element={<TeacherPage classroomOnly />} /></Routes></MemoryRouter>)

    fireEvent.click(await screen.findByRole('button', { name: 'Finalizar sesión' }))

    await waitFor(() => expect(finishCapture).toHaveBeenCalledTimes(1))
    expect(post).not.toHaveBeenCalledWith('/teaching/sessions/session-target/close')
    expect(feedback.error).toHaveBeenCalledWith('No se pudo finalizar la clase', expect.stringContaining('aula permanece abierta'))
  })

  it('keeps internal activities visible to the teacher and publishes them from the classroom', async () => {
    render(<MemoryRouter initialEntries={['/docente/aula/session-target']}><Routes><Route path="/docente/aula/:sessionId" element={<TeacherPage classroomOnly />} /></Routes></MemoryRouter>)

    expect(await screen.findAllByText((_, element) => element?.tagName === 'SMALL' && element.textContent?.endsWith('Interno') === true)).toHaveLength(2)
    fireEvent.click(screen.getByRole('button', { name: 'Editar actividad Evaluación' }))
    fireEvent.click(screen.getByRole('button', { name: 'Habilitar' }))

    await waitFor(() => expect(put).toHaveBeenCalledWith('/teaching/sessions/session-target/activities/activity-1/visibility', { isVisible: true }))
    expect(feedback.success).toHaveBeenCalledWith('Actividad habilitada', 'Los alumnos ya pueden verla.')
    expect(screen.getAllByText((_, element) => element?.tagName === 'SMALL' && element.textContent?.endsWith('Público') === true).length).toBeGreaterThan(0)
  })

  it('opens the legacy-style editor as a dialog and lists the selected node children', async () => {
    render(<MemoryRouter initialEntries={['/docente/aula/session-target']}><Routes><Route path="/docente/aula/:sessionId" element={<TeacherPage classroomOnly />} /></Routes></MemoryRouter>)

    fireEvent.click(await screen.findByRole('button', { name: 'Editar módulo Módulo' }))

    const dialog = screen.getByRole('dialog', { name: 'Editar módulo' })
    expect(dialog.parentElement).toHaveClass('teacher-content-editor-backdrop')
    expect(dialog).toHaveTextContent('Categorías')
    expect(dialog).toHaveTextContent('Categoría')
    expect(dialog).toHaveTextContent('4 actividad(es)')
    expect(dialog).toHaveTextContent('1')
  })

  it('offers add, edit and delete actions for every child in the editor', async () => {
    render(<MemoryRouter initialEntries={['/docente/aula/session-target']}><Routes><Route path="/docente/aula/:sessionId" element={<TeacherPage classroomOnly />} /></Routes></MemoryRouter>)

    fireEvent.click(await screen.findByRole('button', { name: 'Editar módulo Módulo' }))
    let dialog = screen.getByRole('dialog', { name: 'Editar módulo' })
    expect(within(dialog).getByRole('button', { name: 'Agregar categoría' })).toBeTruthy()
    expect(within(dialog).getByRole('button', { name: 'Editar categoría Categoría' })).toBeTruthy()
    expect(within(dialog).getByRole('button', { name: 'Eliminar categoría Categoría' })).toBeTruthy()
    fireEvent.click(within(dialog).getByRole('button', { name: 'Editar categoría Categoría' }))
    dialog = screen.getByRole('dialog', { name: 'Editar categoría' })
    expect(within(dialog).getByRole('button', { name: 'Agregar actividad' })).toBeTruthy()
    expect(within(dialog).getByRole('button', { name: 'Eliminar actividad Evaluación' })).toBeTruthy()
    fireEvent.click(within(dialog).getByRole('button', { name: 'Editar actividad Evaluación' }))
    dialog = screen.getByRole('dialog', { name: 'Editar actividad' })
    expect(within(dialog).getByRole('button', { name: 'Agregar hoja' })).toBeTruthy()
    expect(within(dialog).getByRole('button', { name: 'Editar hoja Pregunta 1' })).toBeTruthy()
    fireEvent.click(within(dialog).getByRole('button', { name: 'Eliminar hoja Pregunta 1' }))

    await waitFor(() => expect(feedback.confirm).toHaveBeenCalledWith('¿Eliminar hoja?', expect.stringContaining('Pregunta 1'), { confirmLabel: 'Eliminar', cancelLabel: 'Volver' }))
    await waitFor(() => expect(del).toHaveBeenCalledWith('/teaching/sessions/session-target/content/sheets/sheet-1'))
  })

  it('manages answer options as children inside the sheet editor', async () => {
    render(<MemoryRouter initialEntries={['/docente/aula/session-target']}><Routes><Route path="/docente/aula/:sessionId" element={<TeacherPage classroomOnly />} /></Routes></MemoryRouter>)

    fireEvent.click((await screen.findAllByRole('button', { name: 'Editar hoja' }))[0])
    const dialog = screen.getByRole('dialog', { name: 'Editar hoja' })
    expect(dialog).toHaveTextContent('Opciones')
    fireEvent.click(within(dialog).getByRole('button', { name: 'Agregar opción' }))
    expect(within(dialog).getByRole('heading', { name: 'Nueva opción' })).toBeTruthy()
    expect(within(dialog).getByLabelText('Respuesta del editor')).toBeTruthy()
  })

  it('creates the legacy module, category and board tree in one action', async () => {
    render(<MemoryRouter initialEntries={['/docente/aula/session-target']}><Routes><Route path="/docente/aula/:sessionId" element={<TeacherPage classroomOnly />} /></Routes></MemoryRouter>)

    await screen.findByRole('heading', { name: 'Preparar contenido del aula' })
    fireEvent.click(screen.getByRole('button', { name: 'Nuevo módulo' }))

    await waitFor(() => expect(post).toHaveBeenCalledWith('/teaching/sessions/session-target/content/modules', { name: 'Nuevo', sortOrder: 2 }))
    expect(feedback.success).toHaveBeenCalledWith('Módulo creado', 'Se creó Nuevo con su categoría y su actividad Tablero, igual que en legacy.')
    expect(await screen.findByText('Nuevo')).toBeTruthy()
    expect(screen.getByText('Tablero', { selector: '.teacher-content-activity strong' })).toBeTruthy()
  })

  it('sends chat with Enter while the classroom is scheduled like legacy', async () => {
    post.mockResolvedValueOnce({ data: { id: 'message-1', classroomSessionId: 'session-target', senderUserId: 'teacher', senderName: 'Docente', body: 'Mensaje previo', sentAtUtc: '2026-11-19T14:55:00Z' } } as never)
    render(<MemoryRouter initialEntries={['/docente/aula/session-target']}><Routes><Route path="/docente/aula/:sessionId" element={<TeacherPage classroomOnly />} /></Routes></MemoryRouter>)

    const input = await screen.findByPlaceholderText('Escribe un mensaje para tus alumnos')
    fireEvent.change(input, { target: { value: 'Mensaje previo' } })
    fireEvent.keyDown(input, { key: 'Enter', code: 'Enter', shiftKey: true })
    expect(post).not.toHaveBeenCalledWith('/teaching/sessions/session-target/messages', expect.anything())
    fireEvent.keyDown(input, { key: 'Enter', code: 'Enter' })

    await waitFor(() => expect(post).toHaveBeenCalledWith('/teaching/sessions/session-target/messages', expect.objectContaining({ body: 'Mensaje previo' })))
    expect(feedback.success).not.toHaveBeenCalledWith('Mensaje enviado', expect.any(String))
  })

  it('authors a scored evaluation option inside the assigned classroom', async () => {
    render(<MemoryRouter initialEntries={['/docente/aula/session-target']}><Routes><Route path="/docente/aula/:sessionId" element={<TeacherPage classroomOnly />} /></Routes></MemoryRouter>)

    await screen.findByRole('heading', { name: 'Preparar contenido del aula' })
    fireEvent.click(screen.getByRole('button', { name: 'Nueva opción' }))
    fireEvent.change(screen.getByLabelText('Respuesta'), { target: { value: 'Dama' } })
    fireEvent.click(screen.getByLabelText('Respuesta correcta'))
    fireEvent.click(screen.getByRole('button', { name: 'Guardar opción' }))

    await waitFor(() => expect(post).toHaveBeenCalledWith('/teaching/sessions/session-target/content/sheets/sheet-1/options', { name: 'Dama', description: '', isCorrect: true, sortOrder: 1 }))
    expect(feedback.success).toHaveBeenCalledWith('Opción guardada', 'La respuesta quedó disponible en la evaluación.')
  })

  it('shows the legacy-equivalent evaluation result grid filtered by classroom group', async () => {
    render(<MemoryRouter initialEntries={['/docente/aula/session-target']}><Routes><Route path="/docente/aula/:sessionId" element={<TeacherPage classroomOnly />} /></Routes></MemoryRouter>)

    await screen.findByRole('heading', { name: 'Preparar contenido del aula' })
    fireEvent.click(screen.getByRole('button', { name: 'Editar actividad Evaluación' }))
    fireEvent.click(screen.getByRole('button', { name: 'Resultados' }))

    await waitFor(() => expect(get).toHaveBeenCalledWith('/teaching/sessions/session-target/evaluations/activity-1/results'))
    expect(await screen.findByRole('region', { name: 'Resultados de Evaluación' })).toBeTruthy()
    expect(screen.getByText('Alumna QA')).toBeTruthy()
    expect(screen.getByText('alumna@chess.local')).toBeTruthy()
    expect(screen.getAllByText('10 / 10')).toHaveLength(2)
    expect(screen.getByText('18 s')).toBeTruthy()
    expect(screen.getByText('Dama')).toBeTruthy()
    expect(screen.getByText('Correcta')).toBeTruthy()
    const summary = screen.getByLabelText('Resumen grupal')
    expect(summary).toHaveTextContent('Registrados3')
    expect(summary).toHaveTextContent('Entregaron2')
    expect(summary).toHaveTextContent('Completaron1')
    expect(summary).toHaveTextContent('Promedio8.5')
    expect(summary).toHaveTextContent('Máximo10')
    expect(summary).toHaveTextContent('Mínimo7')
  })

  it('returns to the frontoffice when a closed classroom is opened directly', async () => {
    get.mockResolvedValueOnce({ data: [{ id: 'session-closed', academyName: 'Academia histórica', courseName: 'Curso cerrado', offeringName: 'Grupo finalizado', startsAtUtc: '2026-11-18T15:00:00Z', endsAtUtc: '2026-11-18T16:00:00Z', status: 'Closed', meetingUrl: '' }] })

    render(<MemoryRouter initialEntries={['/docente/aula/session-closed']}><Routes><Route path="/docente/aula/:sessionId" element={<TeacherPage classroomOnly />} /><Route path="/docente" element={<div>Frontoffice docente</div>} /></Routes></MemoryRouter>)

    expect(await screen.findByText('Frontoffice docente')).toBeTruthy()
    expect(screen.queryByText('Curso cerrado')).toBeNull()
    expect(screen.queryByRole('button', { name: 'Iniciar sesión' })).toBeNull()
    expect(screen.queryByRole('button', { name: 'Finalizar sesión' })).toBeNull()
  })

  it('recovers the complete open classroom after a direct-route refresh', async () => {
    const openSessionId = '11111111-1111-1111-1111-111111111111'
    get.mockImplementation(((path: string) => {
      if (path === '/teaching/mine') return Promise.resolve({ data: [{ id: openSessionId, academyName: 'Academia activa', courseName: 'Curso activo', offeringName: 'Grupo activo', startsAtUtc: '2026-11-20T15:00:00Z', endsAtUtc: '2026-11-20T16:00:00Z', status: 'Open', meetingUrl: 'https://jitsi2.lexonlms.com/XT.Lexon.Session.C_00000000000000000000000000000000_S_11111111111111111111111111111111' }] })
      if (path === `/teaching/sessions/${openSessionId}/messages`) return Promise.resolve({ data: [] })
      if (path === `/teaching/sessions/${openSessionId}/board`) return Promise.resolve({ data: { classroomSessionId: openSessionId, fen: 'start-fen', revision: 4 } })
      if (path === `/teaching/sessions/${openSessionId}/board/annotations`) return Promise.resolve({ data: { classroomSessionId: openSessionId, revision: 2, annotations: [] } })
      if (path === `/teaching/sessions/${openSessionId}/students`) return Promise.resolve({ data: [] })
      if (path === `/teaching/sessions/${openSessionId}/attendance`) return Promise.resolve({ data: [] })
      if (path === `/teaching/sessions/${openSessionId}/assignments`) return Promise.resolve({ data: [] })
      if (path === `/teaching/sessions/${openSessionId}/available-puzzles`) return Promise.resolve({ data: [] })
      if (path === `/teaching/sessions/${openSessionId}/content`) return Promise.resolve({ data: [] })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    }) as never)

    render(<MemoryRouter initialEntries={[`/docente/aula/${openSessionId}`]}><Routes><Route path="/docente/aula/:sessionId" element={<TeacherPage classroomOnly />} /></Routes></MemoryRouter>)

    expect(await screen.findByText('Curso activo')).toBeTruthy()
    expect(screen.queryByTestId('meeting-panel')).toBeNull()
    fireEvent.click(screen.getByRole('tab', { name: 'Presentación' }))
    fireEvent.click(screen.getByRole('button', { name: 'Transmitir' }))
    expect(await screen.findByTestId('meeting-panel')).toHaveTextContent(`Aula ${openSessionId}`)
    await waitFor(() => expect(connection.invoke).toHaveBeenCalledWith('JoinClassroom', openSessionId))
    await waitFor(() => expect(get).toHaveBeenCalledWith(`/teaching/sessions/${openSessionId}/board`))
    expect(get).toHaveBeenCalledWith(`/teaching/sessions/${openSessionId}/messages`)
    expect(get).toHaveBeenCalledWith(`/teaching/sessions/${openSessionId}/board/annotations`)
    expect(get).toHaveBeenCalledWith(`/teaching/sessions/${openSessionId}/students`)
    expect(get).toHaveBeenCalledWith(`/teaching/sessions/${openSessionId}/attendance`)
    expect(get).toHaveBeenCalledWith(`/teaching/sessions/${openSessionId}/assignments`)
    expect(get).toHaveBeenCalledWith(`/teaching/sessions/${openSessionId}/content`)

    const onBoardUpdated = connection.on.mock.calls.find(([eventName]) => eventName === 'classroom.board.updated')?.[1] as ((event: unknown) => void) | undefined
    onBoardUpdated?.({ eventId: 'teacher-board-r6', eventName: 'classroom.board.updated', version: 1, payload: { classroomSessionId: openSessionId, fen: 'newer-fen', revision: 6 } })
    onBoardUpdated?.({ eventId: 'teacher-board-r5', eventName: 'classroom.board.updated', version: 1, payload: { classroomSessionId: openSessionId, fen: 'older-fen', revision: 5 } })
    expect(await screen.findByTestId('classroom-board')).toHaveTextContent('newer-fen')

    post.mockResolvedValueOnce({ data: {
      synchronizationId: 'sync-1',
      synchronizedAtUtc: '2026-11-20T15:30:00Z',
      board: { classroomSessionId: openSessionId, fen: 'newer-fen', revision: 6 },
      annotations: { classroomSessionId: openSessionId, revision: 2, annotations: [] },
    } } as never)
    fireEvent.click(screen.getByRole('button', { name: 'Sincronizar' }))
    await waitFor(() => expect(post).toHaveBeenCalledWith(`/teaching/sessions/${openSessionId}/board/synchronize`))
    expect(feedback.success).toHaveBeenCalledWith('Sincronización del tablero', 'Estado del tablero enviado; esperando confirmación de los alumnos conectados.')
  })

  it('shows only the persisted session attendance rows using the legacy table columns', async () => {
    const openSessionId = '22222222-2222-2222-2222-222222222222'
    const onlineId = '33333333-3333-3333-3333-333333333333'
    const offlineId = '44444444-4444-4444-4444-444444444444'
    const absentId = '55555555-5555-5555-5555-555555555555'
    connection.invoke.mockImplementation(((method: string) => Promise.resolve(method === 'GetClassroomParticipantPresence' ? [onlineId] : undefined)) as never)
    get.mockImplementation(((path: string) => {
      if (path === '/teaching/mine') return Promise.resolve({ data: [{ id: openSessionId, academyName: 'Academia activa', courseName: 'Curso activo', offeringName: 'Grupo activo', startsAtUtc: '2026-11-20T15:00:00Z', endsAtUtc: '2026-11-20T16:00:00Z', status: 'Open', meetingUrl: '' }] })
      if (path === `/teaching/sessions/${openSessionId}/students`) return Promise.resolve({ data: [
        { studentUserId: onlineId, studentName: 'Alumno conectado', studentEmail: 'online@local.test', availableSessions: 2 },
        { studentUserId: offlineId, studentName: 'Alumno desconectado', studentEmail: 'offline@local.test', availableSessions: 2 },
        { studentUserId: absentId, studentName: 'Alumno ausente', studentEmail: 'absent@local.test', availableSessions: 2 },
      ] })
      if (path === `/teaching/sessions/${openSessionId}/attendance`) return Promise.resolve({ data: [
        { id: 'attendance-online', studentUserId: onlineId, joinedAtUtc: '2026-11-20T15:00:00Z', leftAtUtc: null },
        { id: 'attendance-offline', studentUserId: offlineId, joinedAtUtc: '2026-11-20T15:01:00Z', leftAtUtc: '2026-11-20T15:20:00Z' },
      ] })
      if (path.endsWith('/messages') || path.endsWith('/assignments') || path.endsWith('/available-puzzles') || path.endsWith('/content')) return Promise.resolve({ data: [] })
      if (path.endsWith('/board')) return Promise.resolve({ data: { classroomSessionId: openSessionId, fen: 'start-fen', revision: 0 } })
      if (path.endsWith('/board/annotations')) return Promise.resolve({ data: { classroomSessionId: openSessionId, revision: 0, annotations: [] } })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    }) as never)

    render(<MemoryRouter initialEntries={[`/docente/aula/${openSessionId}`]}><Routes><Route path="/docente/aula/:sessionId" element={<TeacherPage classroomOnly />} /></Routes></MemoryRouter>)

    fireEvent.click(await screen.findByRole('button', { name: 'Asistentes' }))
    const dialog = await screen.findByRole('dialog', { name: 'Asistentes y asistencia' })
    expect(within(dialog).getByRole('columnheader', { name: 'Alumno' })).toBeTruthy()
    expect(within(dialog).getByRole('columnheader', { name: 'Puntaje' })).toBeTruthy()
    expect(within(dialog).getByRole('columnheader', { name: 'Inicio' })).toBeTruthy()
    expect(within(dialog).getByRole('columnheader', { name: 'Presencia' })).toBeTruthy()
    expect(within(dialog).getByRole('columnheader', { name: 'Fin' })).toBeTruthy()
    expect(within(dialog).getByText('Alumno conectado')).toBeTruthy()
    expect(within(dialog).getByText('Alumno desconectado')).toBeTruthy()
    expect(within(dialog).queryByText('Alumno ausente')).toBeNull()
    expect(within(dialog).getAllByText('Sí')).toHaveLength(2)
    expect(within(dialog).getAllByRole('row')).toHaveLength(3)
    expect(within(dialog).getByRole('button', { name: 'Exportar' })).toBeTruthy()
    expect(within(dialog).queryByRole('button', { name: 'Marcar presente' })).toBeNull()
    expect(within(dialog).queryByRole('button', { name: 'Invitar a hablar' })).toBeNull()
    fireEvent.click(within(dialog).getByRole('button', { name: 'Cerrar asistentes' }))
    await waitFor(() => expect(screen.queryByRole('dialog', { name: 'Asistentes y asistencia' })).toBeNull())
  })

  it('keeps microphone authorization in chat requests and outside the attendance table', async () => {
    const openSessionId = '77777777-7777-7777-7777-777777777777'
    const firstStudentId = '88888888-8888-8888-8888-888888888888'
    const secondStudentId = '99999999-9999-9999-9999-999999999999'
    connection.invoke.mockImplementation(((method: string, sessionId: string, studentUserId?: string, enabled?: boolean) => {
      if (method === 'GetClassroomParticipantPresence') return Promise.resolve([firstStudentId, secondStudentId])
      if (method === 'GetClassroomModerationSnapshot') return Promise.resolve({ classroomSessionId: sessionId, raisedStudentUserIds: [firstStudentId], microphoneStudentUserId: null, microphoneEnabled: false })
      if (method === 'SetMicrophoneParticipant') return Promise.resolve({ classroomSessionId: sessionId, studentUserId: enabled ? studentUserId : null, enabled: false })
      if (method === 'GrantClassroomStar') return Promise.resolve({ classroomSessionId: sessionId, studentUserId, grantedAtUtc: '2026-11-20T15:03:00Z' })
      return Promise.resolve(undefined)
    }) as never)
    get.mockImplementation(((path: string) => {
      if (path === '/teaching/mine') return Promise.resolve({ data: [{ id: openSessionId, academyName: 'Academia', courseName: 'Curso', offeringName: 'Grupo', startsAtUtc: '2026-11-20T15:00:00Z', endsAtUtc: '2026-11-20T16:00:00Z', status: 'Open', meetingUrl: '' }] })
      if (path.endsWith('/students')) return Promise.resolve({ data: [
        { studentUserId: firstStudentId, studentName: 'Primera alumna', studentEmail: 'first@local.test', availableSessions: 2 },
        { studentUserId: secondStudentId, studentName: 'Segundo alumno', studentEmail: 'second@local.test', availableSessions: 2 },
      ] })
      if (path.endsWith('/attendance')) return Promise.resolve({ data: [
        { id: 'attendance-first', studentUserId: firstStudentId, joinedAtUtc: '2026-11-20T15:00:00Z', leftAtUtc: null },
      ] })
      if (path.endsWith('/messages')) return Promise.resolve({ data: [{ id: 'message-first', classroomSessionId: openSessionId, senderUserId: firstStudentId, senderName: 'Primera alumna', body: 'Presente', sentAtUtc: '2026-11-20T15:02:00Z' }] })
      if (path.endsWith('/assignments') || path.endsWith('/available-puzzles') || path.endsWith('/content')) return Promise.resolve({ data: [] })
      if (path.endsWith('/board')) return Promise.resolve({ data: { classroomSessionId: openSessionId, fen: 'start-fen', revision: 0 } })
      if (path.endsWith('/board/annotations')) return Promise.resolve({ data: { classroomSessionId: openSessionId, revision: 0, annotations: [] } })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    }) as never)

    render(<MemoryRouter initialEntries={[`/docente/aula/${openSessionId}`]}><Routes><Route path="/docente/aula/:sessionId" element={<TeacherPage classroomOnly />} /></Routes></MemoryRouter>)

    fireEvent.click(await screen.findByRole('button', { name: 'Asistentes' }))
    const attendanceDialog = await screen.findByRole('dialog', { name: 'Asistentes y asistencia' })
    fireEvent.click(within(attendanceDialog).getByRole('button', { name: 'Cerrar asistentes' }))
    await waitFor(() => expect(get).toHaveBeenCalledWith(`/teaching/sessions/${openSessionId}/students`))
    await waitFor(() => expect(connection.invoke).toHaveBeenCalledWith('GetClassroomModerationSnapshot', openSessionId))
    const handHandler = connection.on.mock.calls.filter(([eventName]) => eventName === 'classroom.hand.raised').at(-1)?.[1] as ((event: object) => void) | undefined
    const moderationHandler = connection.on.mock.calls.filter(([eventName]) => eventName === 'classroom.moderation.snapshot.updated').at(-1)?.[1] as ((event: object) => void) | undefined
    const invitationHandler = connection.on.mock.calls.filter(([eventName]) => eventName === 'classroom.microphone.invitation').at(-1)?.[1] as ((event: object) => void) | undefined
    const transmissionHandler = connection.on.mock.calls.filter(([eventName]) => eventName === 'classroom.transmission.status.updated').at(-1)?.[1] as ((event: object) => void) | undefined
    await act(async () => {
      handHandler?.({ classroomSessionId: openSessionId, studentUserId: firstStudentId })
      moderationHandler?.({ classroomSessionId: openSessionId, raisedStudentUserIds: [firstStudentId], microphoneStudentUserId: null, microphoneEnabled: false, updatedAtUtc: '2026-11-20T15:01:00Z' })
      invitationHandler?.({ classroomSessionId: openSessionId, studentUserId: firstStudentId, enabled: true })
      transmissionHandler?.({ eventName: 'classroom.transmission.status.updated', version: 1, eventId: 'transmission-started-1', occurredAtUtc: '2026-11-20T15:02:00Z', payload: { classroomSessionId: openSessionId, isActive: true, meetingUrl: 'https://meet.jit.si/classroom', changedAtUtc: '2026-11-20T15:02:00Z' } })
    })

    expect(await screen.findByText('Primera alumna levantó la mano.')).toBeTruthy()
    expect(screen.getByText('Invitación de micrófono enviada a Primera alumna.')).toBeTruthy()
    expect(screen.getByText('El docente inició la transmisión en vivo.')).toBeTruthy()
    expect(screen.getByRole('list', { name: 'Eventos del aula' })).toBeTruthy()
    expect(screen.getByText('Primera alumna', { selector: '.classroom-chat-sender' }).closest('.classroom-chat-message')).toHaveClass('has-participant-controls')
    expect(screen.getByText('Presente', { selector: '.classroom-chat-body' })).toBeTruthy()

    expect(screen.getByLabelText('Controles de Primera alumna')).toBeTruthy()
    expect(screen.getAllByText('Ingresó al aula')).toHaveLength(2)
    fireEvent.click(screen.getByRole('button', { name: 'Asignar negras a Primera alumna' }))
    await waitFor(() => expect(put).toHaveBeenCalledWith(`/teaching/sessions/${openSessionId}/board/controllers`, { role: 'black', studentUserId: firstStudentId, expectedRevision: 0 }))
    fireEvent.click(screen.getByRole('button', { name: 'Otorgar estrella a Primera alumna' }))
    await waitFor(() => expect(connection.invoke).toHaveBeenCalledWith('GrantClassroomStar', openSessionId, firstStudentId))
    fireEvent.click(await screen.findByRole('button', { name: 'Autorizar a hablar' }))
    await waitFor(() => expect(connection.invoke).toHaveBeenCalledWith('SetMicrophoneParticipant', openSessionId, firstStudentId, true))

    await act(async () => {
      handHandler?.({ classroomSessionId: openSessionId, studentUserId: secondStudentId })
      moderationHandler?.({ classroomSessionId: openSessionId, raisedStudentUserIds: [secondStudentId], microphoneStudentUserId: firstStudentId, microphoneEnabled: false, updatedAtUtc: '2026-11-20T15:04:00Z' })
    })
    const secondAuthorization = await screen.findByRole('button', { name: 'Autorizar a hablar' })
    expect(secondAuthorization).not.toBeDisabled()
    fireEvent.click(secondAuthorization)
    await waitFor(() => expect(connection.invoke).toHaveBeenCalledWith('SetMicrophoneParticipant', openSessionId, secondStudentId, true))
    fireEvent.click(screen.getByRole('button', { name: 'Asignar micrófono a Primera alumna' }))
    await waitFor(() => expect(connection.invoke).toHaveBeenCalledWith('SetMicrophoneParticipant', openSessionId, firstStudentId, true))
  })

  it('shows a dedicated access gate when the teacher authorization was revoked', async () => {
    get.mockRejectedValueOnce({ response: { status: 403 } })

    render(<MemoryRouter initialEntries={['/docente/aula/session-revoked']}><Routes><Route path="/docente/aula/:sessionId" element={<TeacherPage classroomOnly />} /></Routes></MemoryRouter>)

    expect(await screen.findByRole('heading', { name: 'Acceso al aula no disponible' })).toBeTruthy()
    expect(screen.getByText('Tu cuenta ya no tiene acceso docente a esta aula.')).toBeTruthy()
    expect(screen.getByRole('link', { name: 'Volver' })).toHaveAttribute('href', '/docente')
  })

  it('searches preloaded exercises by difficulty and topic without downloading the full catalog', async () => {
    const sessionId = 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa'
    const topicId = 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb'
    const exerciseId = 'cccccccc-cccc-cccc-cccc-cccccccccccc'
    get.mockImplementation(((path: string) => {
      if (path === '/teaching/mine') return Promise.resolve({ data: [{ id: sessionId, academyName: 'Academia', courseName: 'Curso', offeringName: 'Grupo', startsAtUtc: '2026-11-20T15:00:00Z', endsAtUtc: '2026-11-20T16:00:00Z', status: 'Open', meetingUrl: '' }] })
      if (path === `/teaching/sessions/${sessionId}/assignments`) return Promise.resolve({ data: [] })
      if (path === `/teaching/sessions/${sessionId}/available-puzzle-topics?difficulty=Easy`) return Promise.resolve({ data: [{ id: topicId, name: 'Táctica', exerciseCount: 1 }] })
      if (path === `/teaching/sessions/${sessionId}/available-puzzles?difficulty=Easy&topicId=${topicId}`) return Promise.resolve({ data: [{ id: exerciseId, code: 'PUZ-1', name: 'Captura', topicId, topicName: 'Táctica', difficulty: 'Easy' }] })
      if (path.endsWith('/messages') || path.endsWith('/students') || path.endsWith('/attendance') || path.endsWith('/content')) return Promise.resolve({ data: [] })
      if (path.endsWith('/board')) return Promise.resolve({ data: { classroomSessionId: sessionId, fen: 'start-fen', revision: 0 } })
      if (path.endsWith('/board/annotations')) return Promise.resolve({ data: { classroomSessionId: sessionId, revision: 0, annotations: [] } })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    }) as never)

    render(<MemoryRouter initialEntries={[`/docente/aula/${sessionId}`]}><Routes><Route path="/docente/aula/:sessionId" element={<TeacherPage classroomOnly />} /></Routes></MemoryRouter>)

    fireEvent.click(await screen.findByRole('button', { name: 'Buscar ejercicio' }))
    expect(screen.getByRole('heading', { name: 'Buscar Ejercicio Precargado' })).toBeTruthy()
    expect(get.mock.calls.some(([path]) => String(path).includes('/available-puzzles'))).toBe(false)

    fireEvent.change(screen.getByLabelText('Dificultad'), { target: { value: 'Easy' } })
    await waitFor(() => expect(get).toHaveBeenCalledWith(`/teaching/sessions/${sessionId}/available-puzzle-topics?difficulty=Easy`))
    fireEvent.change(await screen.findByLabelText('Tema'), { target: { value: topicId } })
    await waitFor(() => expect(get).toHaveBeenCalledWith(`/teaching/sessions/${sessionId}/available-puzzles?difficulty=Easy&topicId=${topicId}`))
    fireEvent.change(screen.getByLabelText('Ejercicio'), { target: { value: exerciseId } })
    fireEvent.click(screen.getByRole('button', { name: 'Aceptar' }))

    expect(await screen.findByText('Ejercicio - PUZ-1')).toBeTruthy()
    expect(JSON.parse(localStorage.getItem(`classroom_preloaded_selection_v1:${sessionId}:teacher`) ?? '{}')).toEqual({ difficulty: 'Easy', topicId, exerciseId })
  })

  it('offers the three legacy sources and assigns an uploaded PGN as an immutable exercise', async () => {
    const sessionId = 'dddddddd-dddd-dddd-dddd-dddddddddddd'
    get.mockImplementation(((path: string) => {
      if (path === '/teaching/mine') return Promise.resolve({ data: [{ id: sessionId, academyName: 'Academia', courseName: 'Curso', offeringName: 'Grupo', startsAtUtc: '2026-11-20T15:00:00Z', endsAtUtc: '2026-11-20T16:00:00Z', status: 'Open', meetingUrl: '' }] })
      if (path === `/teaching/sessions/${sessionId}/assignments`) return Promise.resolve({ data: [] })
      if (path.endsWith('/messages') || path.endsWith('/students') || path.endsWith('/attendance') || path.endsWith('/content')) return Promise.resolve({ data: [] })
      if (path.endsWith('/board')) return Promise.resolve({ data: { classroomSessionId: sessionId, fen: 'start-fen', revision: 0 } })
      if (path.endsWith('/board/annotations')) return Promise.resolve({ data: { classroomSessionId: sessionId, revision: 0, annotations: [] } })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    }) as never)

    render(<MemoryRouter initialEntries={[`/docente/aula/${sessionId}`]}><Routes><Route path="/docente/aula/:sessionId" element={<TeacherPage classroomOnly />} /></Routes></MemoryRouter>)

    expect(await screen.findByLabelText('Última grabación realizada')).toBeTruthy()
    expect(screen.getByLabelText('Subir archivo PGN')).toBeTruthy()
    expect(screen.getByLabelText('Buscar Ejercicio Precargado')).toBeTruthy()
    fireEvent.click(screen.getByLabelText('Subir archivo PGN'))
    const file = new File(['1. e4 e5 2. Nf3 *'], 'apertura.pgn', { type: 'application/x-chess-pgn' })
    Object.defineProperty(file, 'text', { value: () => Promise.resolve('1. e4 e5 2. Nf3 *') })
    fireEvent.change(screen.getByLabelText('Archivo PGN'), { target: { files: [file] } })
    expect(await screen.findByText('apertura.pgn')).toBeTruthy()
    fireEvent.click(screen.getByRole('button', { name: 'Asignar ejercicio' }))

    await waitFor(() => expect(post).toHaveBeenCalledWith(`/teaching/sessions/${sessionId}/assignments/pgn`, expect.objectContaining({ source: 'file', pgn: '1. e4 e5 2. Nf3 *', fileName: 'apertura.pgn' })))
  })

  it('attaches homework material and reviews the student delivery from the assigned classroom', async () => {
    get.mockImplementation(((path: string) => {
      if (path === '/teaching/mine') return Promise.resolve({ data: [{ id: 'session-target', academyName: 'Academia', courseName: 'Curso', offeringName: 'Grupo', startsAtUtc: '2026-11-20T15:00:00Z', endsAtUtc: '2026-11-20T16:00:00Z', status: 'Open', meetingUrl: '' }] })
      if (path === '/teaching/sessions/session-target/content') return Promise.resolve({ data: [{ id: 'module-1', name: 'Módulo', sortOrder: 1, categories: [{ id: 'category-1', name: 'Categoría', description: '', sortOrder: 1, activities: [{ id: 'activity-homework', name: 'Tarea', description: '', activityType: 'homework', estimatedMinutes: 20, sortOrder: 1, isVisible: true, sheets: [{ id: 'sheet-homework', name: 'Análisis', description: '', text1: 'Entrega tu análisis', score: 20, sortOrder: 1, questionType: 'UnaOpcion' }] }] }] }] })
      if (path === '/teaching/sessions/session-target/homework/activity-homework/results') return Promise.resolve({ data: { classroomSessionId: 'session-target', courseActivityId: 'activity-homework', activityName: 'Tarea', summary: { registeredStudents: 2, submittedStudents: 1, completedStudents: 0, averageScore: 0, highestScore: 0, lowestScore: 0 }, students: [{ enrollmentId: 'enrollment-1', studentUserId: 'student-1', studentName: 'Alumno QA', studentEmail: 'alumno@chess.local', score: 0, maximumScore: 20, submittedSheets: 1, reviewedSheets: 0, totalSheets: 1, sheets: [{ courseSheetId: 'sheet-homework', sheetName: 'Análisis', maximumScore: 20, status: 'Submitted', submissionId: 'submission-1', fileName: 'tarea.txt', contentType: 'text/plain', fileSize: 12, submittedAtUtc: '2026-11-21T12:00:00Z' }] }, { enrollmentId: 'enrollment-2', studentUserId: 'student-2', studentName: 'Alumno pendiente', studentEmail: 'pendiente@chess.local', score: 0, maximumScore: 20, submittedSheets: 0, reviewedSheets: 0, totalSheets: 1, sheets: [{ courseSheetId: 'sheet-homework', sheetName: 'Análisis', maximumScore: 20, status: 'Pending' }] }] } })
      return Promise.reject(new Error(`Unexpected GET ${path}`))
    }) as never)
    post.mockResolvedValueOnce({ data: { fileName: 'guia.txt', contentType: 'text/plain', fileSize: 4 } } as never)
    put.mockResolvedValueOnce({ data: { id: 'submission-1', enrollmentId: 'enrollment-1', studentUserId: 'student-1', studentName: 'Alumno QA', studentEmail: 'alumno@chess.local', status: 'Reviewed', fileName: 'tarea.txt', contentType: 'text/plain', fileSize: 12, submittedAtUtc: '2026-11-21T12:00:00Z', reviewedAtUtc: '2026-11-21T13:00:00Z', score: 18, feedback: 'Buen análisis' } } as never)

    render(<MemoryRouter initialEntries={['/docente/aula/session-target']}><Routes><Route path="/docente/aula/:sessionId" element={<TeacherPage classroomOnly />} /></Routes></MemoryRouter>)

    const material = new File(['guía'], 'guia.txt', { type: 'text/plain' })
    fireEvent.change(await screen.findByLabelText('Adjuntar material de Análisis'), { target: { files: [material] } })
    await waitFor(() => expect(post).toHaveBeenCalledWith('/teaching/sessions/session-target/content/sheets/sheet-homework/material', expect.any(FormData)))

    fireEvent.click(screen.getByRole('button', { name: 'Editar actividad Tarea' }))
    fireEvent.click(screen.getByRole('button', { name: 'Resultados' }))
    expect(await screen.findByText('Alumno QA')).toBeTruthy()
    expect(screen.getByText('Alumno pendiente')).toBeTruthy()
    expect(screen.getByText('Pendiente · Sin entrega')).toBeTruthy()
    fireEvent.change(screen.getByLabelText('Puntaje de Alumno QA en Análisis'), { target: { value: '18' } })
    fireEvent.change(screen.getByLabelText('Retroalimentación de Alumno QA en Análisis'), { target: { value: 'Buen análisis' } })
    fireEvent.click(screen.getByRole('button', { name: 'Guardar y publicar revisión' }))

    await waitFor(() => expect(put).toHaveBeenCalledWith('/teaching/sessions/session-target/homework/submissions/submission-1/review', { score: 18, feedback: 'Buen análisis' }))
    expect(feedback.success).toHaveBeenCalledWith('Tarea revisada', 'La calificación y la retroalimentación quedaron publicadas al alumno.')
  })
})
