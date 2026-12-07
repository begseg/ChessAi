import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { configureStore } from '@reduxjs/toolkit'
import { Provider } from 'react-redux'
import { FeedbackProvider } from '../components/FeedbackDialog'
import { apiClient } from '../infrastructure/http/apiClient'
import { authReducer } from '../features/auth/authSlice'
import { MessagesPage } from './MessagesPage'

vi.mock('../infrastructure/http/apiClient', () => ({ apiClient: { get: vi.fn(), post: vi.fn() } }))

const { connection } = vi.hoisted(() => ({
  connection: { on: vi.fn(), off: vi.fn(), onreconnected: vi.fn(), invoke: vi.fn().mockResolvedValue(undefined), start: vi.fn().mockResolvedValue(undefined), stop: vi.fn().mockResolvedValue(undefined) },
}))

vi.mock('@microsoft/signalr', () => ({
  HubConnectionBuilder: class { withUrl() { return this } withAutomaticReconnect() { return this } configureLogging() { return this } build() { return connection } },
  LogLevel: { Warning: 2 },
}))

function renderMessages() {
  const store = configureStore({ reducer: { auth: authReducer }, preloadedState: { auth: { user: { userId: 'student-1', email: 'student@local.test', displayName: 'Alumno', roles: ['Player'] }, accessToken: 'test-token', status: 'authenticated' as const, error: null, preferences: { boardOrientation: 'White' as const, reducedMotion: false } } } })
  return render(<Provider store={store}><MemoryRouter><FeedbackProvider><MessagesPage /></FeedbackProvider></MemoryRouter></Provider>)
}

afterEach(() => { vi.mocked(apiClient.get).mockReset(); vi.mocked(apiClient.post).mockReset(); connection.on.mockClear(); connection.off.mockClear(); connection.onreconnected.mockClear(); connection.invoke.mockClear(); connection.start.mockClear(); connection.stop.mockClear() })

describe('MessagesPage', () => {
  it('carga las sesiones propias y permite abrir una conversación autorizada', async () => {
    const get = vi.mocked(apiClient.get)
    get.mockImplementation((path: string) => Promise.resolve({ data: path === '/learning/mine' ? [{ academyName: 'Academia Uno', offeringName: 'Curso Inicial', sessions: [{ id: 'session-1', startsAtUtc: '2026-11-05T12:00:00Z', status: 'Open' }] }] : [{ id: 'message-1', classroomSessionId: 'session-1', senderName: 'Docente', body: 'Bienvenido', sentAtUtc: '2026-11-05T12:30:00Z' }] }) as never)

    renderMessages()

    fireEvent.click(screen.getByRole('button', { name: /Chat de aula/i }))
    await waitFor(() => expect(screen.getByRole('button', { name: /Curso Inicial/i })).toBeInTheDocument())
    expect(await screen.findByText('Bienvenido')).toBeInTheDocument()
    fireEvent.change(screen.getByLabelText('Mensaje'), { target: { value: 'Gracias' } })
    expect(screen.getByRole('button', { name: 'Enviar mensaje' })).toBeEnabled()
  })

  it('joins only the selected open classroom and merges a realtime message without duplication', async () => {
    const get = vi.mocked(apiClient.get)
    get.mockImplementation((path: string) => Promise.resolve({ data: path === '/learning/mine' ? [{ academyName: 'Academia Uno', offeringName: 'Curso Inicial', sessions: [{ id: 'session-1', startsAtUtc: '2026-11-05T12:00:00Z', status: 'Open' }] }] : [] }) as never)

    renderMessages()

    fireEvent.click(screen.getByRole('button', { name: /Chat de aula/i }))
    await waitFor(() => expect(connection.invoke).toHaveBeenCalledWith('JoinClassroom', 'session-1'))
    const receive = connection.on.mock.calls.find(([name]) => name === 'classroom.message')?.[1] as (event: unknown) => void
    receive({ eventName: 'classroom.message', version: 1, eventId: 'message-1', occurredAtUtc: '2026-11-05T12:30:00Z', payload: { id: 'message-1', classroomSessionId: 'session-1', senderUserId: 'teacher-1', senderName: 'Docente', body: 'En vivo', sentAtUtc: '2026-11-05T12:30:00Z' } })
    receive({ eventName: 'classroom.message', version: 1, eventId: 'message-1', occurredAtUtc: '2026-11-05T12:30:00Z', payload: { id: 'message-1', classroomSessionId: 'session-1', senderUserId: 'teacher-1', senderName: 'Docente', body: 'En vivo', sentAtUtc: '2026-11-05T12:30:00Z' } })

    expect(await screen.findByText('En vivo')).toBeInTheDocument()
    expect(screen.getAllByText('En vivo')).toHaveLength(1)
  })

  it('shows closed classroom history as read-only instead of submitting a message that the API must reject', async () => {
    const get = vi.mocked(apiClient.get)
    get.mockImplementation((path: string) => Promise.resolve({ data: path === '/learning/mine' ? [{ academyName: 'Academia Uno', offeringName: 'Curso Cerrado', sessions: [{ id: 'session-closed', startsAtUtc: '2026-11-05T12:00:00Z', status: 'Closed' }] }] : [] }) as never)

    renderMessages()

    fireEvent.click(screen.getByRole('button', { name: /Chat de aula/i }))
    expect(await screen.findByText(/Esta aula está cerrada/i)).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Enviar mensaje' })).toBeNull()
    expect(connection.start).not.toHaveBeenCalled()
  })

  it('sends one stable command identifier and prevents a second click while it is pending', async () => {
    const get = vi.mocked(apiClient.get)
    const post = vi.mocked(apiClient.post)
    get.mockImplementation((path: string) => Promise.resolve({ data: path === '/learning/mine' ? [{ academyName: 'Academia Uno', offeringName: 'Curso Inicial', sessions: [{ id: 'session-1', startsAtUtc: '2026-11-05T12:00:00Z', status: 'Open' }] }] : [] }) as never)
    let complete!: (value: { data: unknown }) => void
    post.mockReturnValue(new Promise((resolve) => { complete = resolve }) as never)

    renderMessages()

    fireEvent.click(screen.getByRole('button', { name: /Chat de aula/i }))
    await screen.findByRole('button', { name: /Curso Inicial/i })
    fireEvent.change(screen.getByLabelText('Mensaje'), { target: { value: 'Mensaje reintentable' } })
    fireEvent.click(screen.getByRole('button', { name: 'Enviar mensaje' }))
    expect(screen.getByRole('button', { name: 'Enviando mensaje…' })).toBeDisabled()
    fireEvent.click(screen.getByRole('button', { name: 'Enviando mensaje…' }))
    expect(post).toHaveBeenCalledTimes(1)
    expect(post.mock.calls[0]?.[0]).toBe('/learning/classroom-sessions/session-1/messages')
    expect(post.mock.calls[0]?.[1]).toMatchObject({ body: 'Mensaje reintentable', commandId: expect.any(String) })

    complete({ data: { id: 'message-1', classroomSessionId: 'session-1', senderUserId: 'student-1', senderName: 'Alumno', body: 'Mensaje reintentable', sentAtUtc: '2026-11-05T12:30:00Z' } })
    expect(await screen.findByText('Mensaje reintentable')).toBeInTheDocument()
  })

  it('gestiona amigos y separa las notificaciones no leídas de las conversaciones de aula', async () => {
    const get = vi.mocked(apiClient.get)
    const post = vi.mocked(apiClient.post)
    get.mockImplementation((path: string) => Promise.resolve({ data: path === '/session/friends' ? [{ userId: 'friend-1', displayName: 'Amiga', rating: 1510, addedAtUtc: '2026-11-05T12:00:00Z' }] : path === '/notifications' ? [{ id: 'notice-1', type: 'game.challenge_requested', title: 'Nuevo desafío', body: 'Te invitaron a jugar', createdAtUtc: '2026-11-05T12:00:00Z' }] : path === '/game-challenges/mine' ? [] : [] }) as never)
    post.mockResolvedValue({ data: undefined } as never)

    renderMessages()

    fireEvent.click(screen.getByRole('button', { name: /^Amigos$/i }))
    expect(await screen.findByText('Amiga')).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: /Bandeja/i }))
    expect(await screen.findByText('Nuevo desafío')).toBeInTheDocument()
    fireEvent.click(screen.getByText('Nuevo desafío'))
    await waitFor(() => expect(post).toHaveBeenCalledWith('/notifications/notice-1/read'))
  })

  it('marca automáticamente como leídas todas las notificaciones al entrar a la bandeja', async () => {
    const get = vi.mocked(apiClient.get)
    const post = vi.mocked(apiClient.post)
    get.mockImplementation((path: string) => Promise.resolve({ data: path === '/notifications' ? [
      { id: 'notice-unread-1', type: 'system', title: 'Aviso uno', body: 'Primer aviso', createdAtUtc: '2026-12-07T12:00:00Z' },
      { id: 'notice-unread-2', type: 'system', title: 'Aviso dos', body: 'Segundo aviso', createdAtUtc: '2026-12-07T12:01:00Z' },
      { id: 'notice-read', type: 'system', title: 'Aviso leído', body: 'Ya fue revisado', createdAtUtc: '2026-12-07T11:00:00Z', readAtUtc: '2026-12-07T11:05:00Z' },
    ] : [] }) as never)
    post.mockResolvedValue({ data: undefined } as never)
    const readEvents: string[] = []
    const onRead = (event: Event) => readEvents.push((event as CustomEvent<{ notificationId: string }>).detail.notificationId)
    window.addEventListener('chess:notification-read', onRead)

    renderMessages()

    expect(await screen.findByText('Aviso uno')).toBeInTheDocument()
    await waitFor(() => {
      expect(post).toHaveBeenCalledWith('/notifications/notice-unread-1/read')
      expect(post).toHaveBeenCalledWith('/notifications/notice-unread-2/read')
    })
    expect(post).not.toHaveBeenCalledWith('/notifications/notice-read/read')
    await waitFor(() => expect(screen.getByRole('button', { name: /^Bandeja$/i })).toBeInTheDocument())
    expect(readEvents).toEqual(expect.arrayContaining(['notice-unread-1', 'notice-unread-2']))

    window.removeEventListener('chess:notification-read', onRead)
  })

  it('mantiene la solicitud pendiente hasta que el destinatario la acepta', async () => {
    const get = vi.mocked(apiClient.get)
    const post = vi.mocked(apiClient.post)
    get.mockImplementation((path: string) => Promise.resolve({ data: path === '/session/friend-requests'
      ? [{ id: 'request-1', requesterUserId: 'rival-1', requesterName: 'Rival', recipientUserId: 'student-1', recipientName: 'Alumno', createdAtUtc: '2026-11-27T12:00:00Z', isIncoming: true }]
      : path === '/notifications'
        ? [{ id: 'friend-notice', type: 'social.friend_request', title: 'Nueva solicitud de amistad', body: 'Rival quiere agregarte como amigo.', targetPath: '/mensajes?tab=amigos&friendRequestId=request-1', createdAtUtc: '2026-11-27T12:00:00Z' }]
        : [] }) as never)
    post.mockResolvedValue({ data: { userId: 'rival-1', displayName: 'Rival', rating: 1500, addedAtUtc: '2026-11-27T12:01:00Z', isOnline: true } } as never)

    renderMessages()
    expect(await screen.findByText('Nueva solicitud de amistad')).toBeInTheDocument()
    fireEvent.click(screen.getByText('Nueva solicitud de amistad'))
    expect(await screen.findByText('Solicitudes recibidas')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: /^Amigos$/i })).toHaveClass('active')
    expect(screen.getByText('Quiere agregarte como amigo')).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: /Aceptar/i }))
    await waitFor(() => expect(post).toHaveBeenCalledWith('/session/friend-requests/request-1/accept'))
    await waitFor(() => expect(post).toHaveBeenCalledWith('/notifications/friend-notice/read'))
    expect(await screen.findByText('ELO 1500')).toBeInTheDocument()
  })

  it('separa las invitaciones pendientes de la bandeja y permite responderlas', async () => {
    const get = vi.mocked(apiClient.get)
    const post = vi.mocked(apiClient.post)
    get.mockImplementation((path: string) => Promise.resolve({ data: path === '/game-challenges/mine' ? [{ id: 'challenge-1', challengerUserId: 'rival-1', challengerName: 'Rival', opponentUserId: 'student-1', opponentName: 'Alumno', timeControl: '10+0', variant: 'standard', status: 'Pending', expiresAtUtc: '2099-12-01T12:00:00Z' }] : [] }) as never)
    post.mockResolvedValue({ data: { id: 'challenge-1', challengerUserId: 'rival-1', challengerName: 'Rival', opponentUserId: 'student-1', opponentName: 'Alumno', timeControl: '10+0', variant: 'standard', status: 'Declined', expiresAtUtc: '2099-12-01T12:00:00Z' } } as never)

    renderMessages()

    fireEvent.click(screen.getByRole('button', { name: /Invitaciones/i }))
    expect(await screen.findByText('Rival te desafía')).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Rechazar' }))
    await waitFor(() => expect(post).toHaveBeenCalledWith('/game-challenges/challenge-1/decline'))
  })
})
