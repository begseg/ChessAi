import { render, waitFor } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { NotificationRealtime } from './NotificationRealtime'

const connection = {
  on: vi.fn(),
  off: vi.fn(),
  onreconnected: vi.fn(),
  start: vi.fn().mockResolvedValue(undefined),
  stop: vi.fn().mockResolvedValue(undefined),
}

vi.mock('@microsoft/signalr', () => ({
  HubConnectionBuilder: class {
    withUrl() { return this }
    withAutomaticReconnect() { return this }
    configureLogging() { return this }
    build() { return connection }
  },
  LogLevel: { Warning: 2 },
}))

const feedback = { confirm: vi.fn().mockResolvedValue(true), info: vi.fn(), success: vi.fn(), error: vi.fn() }
vi.mock('../../app/hooks', () => ({
  useAppSelector: (selector: (state: { auth: { accessToken: string; user: { userId: string } } }) => unknown) => selector({ auth: { accessToken: 'local-access-token', user: { userId: 'player-a' } } }),
}))
vi.mock('../../components/FeedbackDialog', () => ({ useFeedback: () => feedback }))

describe('NotificationRealtime', () => {
  afterEach(() => {
    connection.on.mockClear()
    connection.off.mockClear()
    connection.onreconnected.mockClear()
    connection.start.mockClear()
    connection.stop.mockClear()
    feedback.info.mockClear()
    feedback.success.mockClear()
    feedback.error.mockClear()
    feedback.confirm.mockClear().mockResolvedValue(true)
    window.localStorage.clear()
  })

  it('asks the persisted notification collection to recover after SignalR reconnects', async () => {
    const recovered = vi.fn()
    window.addEventListener('chess:notifications-reconnected', recovered)
    const view = render(<NotificationRealtime />)

    await waitFor(() => expect(connection.onreconnected).toHaveBeenCalledTimes(1))
    const onReconnected = connection.onreconnected.mock.calls[0][0] as () => void
    onReconnected()

    expect(recovered).toHaveBeenCalledTimes(1)
    window.removeEventListener('chess:notifications-reconnected', recovered)
    view.unmount()
  })

  it('does not dispatch or present an outbox redelivery already recorded in the browser inbox', async () => {
    const created = vi.fn()
    window.addEventListener('chess:notification-created', created)
    const view = render(<NotificationRealtime />)
    await waitFor(() => expect(connection.on).toHaveBeenCalledWith('notification.created', expect.any(Function)))
    const onCreated = connection.on.mock.calls.find(([name]) => name === 'notification.created')?.[1] as (event: unknown) => void
    const event = { eventName: 'notification.created', version: 1, eventId: 'notification:1', occurredAtUtc: '2026-11-03T00:00:00Z', payload: { id: 'notification-1', title: 'Aula abierta', body: 'Ya puedes ingresar', createdAtUtc: '2026-11-03T00:00:00Z', readAtUtc: null } }

    onCreated(event)
    onCreated({ ...event, eventId: 'notification:1-redelivery' })

    expect(created).toHaveBeenCalledTimes(1)
    expect(feedback.info).toHaveBeenCalledTimes(1)
    window.removeEventListener('chess:notification-created', created)
    view.unmount()
  })

  it('reproduces the legacy attendance prompt and opens the exact classroom in a new tab', async () => {
    const open = vi.spyOn(window, 'open').mockImplementation(() => null)
    const view = render(<NotificationRealtime />)
    await waitFor(() => expect(connection.on).toHaveBeenCalledWith('notification.created', expect.any(Function)))
    const onCreated = connection.on.mock.calls.find(([name]) => name === 'notification.created')?.[1] as (event: unknown) => void

    onCreated({ eventName: 'notification.created', version: 1, eventId: 'notification:classroom', occurredAtUtc: '2026-11-20T18:00:00Z', payload: { id: 'classroom-notice', type: 'classroom.open', title: 'Marca tu asistencia', body: 'El docente ya inició la sesión. Confirma tu asistencia para ingresar al aula.', targetPath: '/academias/aula/enrollment-1', createdAtUtc: '2026-11-20T18:00:00Z', readAtUtc: null } })

    await waitFor(() => expect(feedback.confirm).toHaveBeenCalledWith('Marca tu asistencia', 'El docente ya inició la sesión. Confirma tu asistencia para ingresar al aula.', { confirmLabel: 'Ingresar al aula', cancelLabel: 'Ahora no' }))
    await waitFor(() => expect(open).toHaveBeenCalledWith('/academias/aula/enrollment-1', '_blank', 'noopener,noreferrer'))
    expect(feedback.info).not.toHaveBeenCalled()
    open.mockRestore()
    view.unmount()
  })

  it('leaves rematch decisions to the finished-game dialog instead of showing a false accept notice', async () => {
    const created = vi.fn()
    window.addEventListener('chess:notification-created', created)
    const view = render(<NotificationRealtime />)
    await waitFor(() => expect(connection.on).toHaveBeenCalledWith('notification.created', expect.any(Function)))
    const onCreated = connection.on.mock.calls.find(([name]) => name === 'notification.created')?.[1] as (event: unknown) => void

    onCreated({ eventName: 'notification.created', version: 1, eventId: 'notification:rematch', occurredAtUtc: '2026-11-25T18:00:00Z', payload: { id: 'rematch-notice', type: 'game.rematch_requested', title: 'Revancha solicitada', body: 'Tu rival quiere jugar una revancha contigo.', targetPath: '/jugar/partidas/finished-game', createdAtUtc: '2026-11-25T18:00:00Z', readAtUtc: null } })

    expect(created).toHaveBeenCalledTimes(1)
    expect(feedback.info).not.toHaveBeenCalled()
    expect(feedback.confirm).not.toHaveBeenCalled()
    window.removeEventListener('chess:notification-created', created)
    view.unmount()
  })

  it('announces a friend request without opening an interruptive dialog', async () => {
    const created = vi.fn()
    window.addEventListener('chess:notification-created', created)
    const view = render(<NotificationRealtime />)
    await waitFor(() => expect(connection.on).toHaveBeenCalledWith('notification.created', expect.any(Function)))
    const onCreated = connection.on.mock.calls.find(([name]) => name === 'notification.created')?.[1] as (event: unknown) => void

    onCreated({ eventName: 'notification.created', version: 1, eventId: 'notification:friend', occurredAtUtc: '2026-11-27T18:00:00Z', payload: { id: 'friend-notice', type: 'social.friend_request', title: 'Nueva solicitud de amistad', body: 'Rival quiere agregarte como amigo.', targetPath: '/mensajes?tab=amigos&friendRequestId=request-1', createdAtUtc: '2026-11-27T18:00:00Z', readAtUtc: null } })

    expect(created).toHaveBeenCalledTimes(1)
    expect(feedback.confirm).not.toHaveBeenCalled()
    expect(feedback.info).not.toHaveBeenCalled()
    expect(feedback.error).not.toHaveBeenCalled()
    window.removeEventListener('chess:notification-created', created)
    view.unmount()
  })
})
