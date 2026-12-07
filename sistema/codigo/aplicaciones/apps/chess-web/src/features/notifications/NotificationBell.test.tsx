import { act, cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { NotificationBell } from './NotificationBell'

const { get, post } = vi.hoisted(() => ({ get: vi.fn(), post: vi.fn() }))
vi.mock('../../infrastructure/http/apiClient', () => ({ apiClient: { get, post } }))

describe('NotificationBell', () => {
  afterEach(() => { cleanup(); get.mockReset(); post.mockReset() })
  it('recovers private notifications, announces unread count and marks one read before following its target', async () => {
    get.mockResolvedValueOnce({ data: [{ id: 'notice-1', type: 'classroom.open', title: 'Aula abierta', body: 'Puedes ingresar.', targetPath: '/academias', createdAtUtc: '2026-11-09T12:00:00Z', readAtUtc: null }] })
    post.mockResolvedValueOnce({ data: undefined })
    render(<MemoryRouter><NotificationBell /></MemoryRouter>)

    const trigger = await screen.findByRole('button', { name: 'Notificaciones, 1 sin leer' })
    fireEvent.click(trigger)
    expect(screen.getByRole('menu', { name: 'Notificaciones' })).toHaveTextContent('Aula abierta')
    fireEvent.click(screen.getByRole('menuitem', { name: /Aula abierta/i }))
    await waitFor(() => expect(post).toHaveBeenCalledWith('/notifications/notice-1/read'))
    expect(trigger).toHaveAttribute('aria-label', 'Notificaciones')
  })

  it('adds a realtime item without duplicating the persisted collection', async () => {
    get.mockResolvedValueOnce({ data: [] })
    render(<MemoryRouter><NotificationBell /></MemoryRouter>)
    await waitFor(() => expect(get).toHaveBeenCalledWith('/notifications'))
    await act(async () => {
      window.dispatchEvent(new CustomEvent('chess:notification-created', { detail: { id: 'notice-live', title: 'Rival encontrado', body: 'Tu partida está lista.', createdAtUtc: '2026-11-09T12:01:00Z', readAtUtc: null } }))
    })
    fireEvent.click(screen.getByRole('button', { name: 'Notificaciones, 1 sin leer' }))
    expect(screen.getAllByText('Rival encontrado')).toHaveLength(1)
  })

  it('clears the global alert when the inbox marks a notification as read', async () => {
    get.mockResolvedValueOnce({ data: [{ id: 'notice-inbox', type: 'system', title: 'Aviso pendiente', body: 'Revisa tu bandeja.', createdAtUtc: '2026-12-07T12:00:00Z', readAtUtc: null }] })
    render(<MemoryRouter><NotificationBell /></MemoryRouter>)

    const trigger = await screen.findByRole('button', { name: 'Notificaciones, 1 sin leer' })
    await act(async () => {
      window.dispatchEvent(new CustomEvent('chess:notification-read', { detail: { notificationId: 'notice-inbox', readAtUtc: '2026-12-07T12:01:00Z' } }))
    })

    expect(trigger).toHaveAttribute('aria-label', 'Notificaciones')
    expect(post).not.toHaveBeenCalled()
  })

  it('recovers an offline classroom notice and opens its exact aula independently', async () => {
    const open = vi.spyOn(window, 'open').mockImplementation(() => null)
    get.mockResolvedValueOnce({ data: [{ id: 'classroom-notice', type: 'classroom.open', title: 'Marca tu asistencia', body: 'El docente ya inició la sesión. Confirma tu asistencia para ingresar al aula.', targetPath: '/academias/aula/enrollment-1', createdAtUtc: '2026-11-20T18:00:00Z', readAtUtc: null }] })
    post.mockResolvedValueOnce({ data: undefined })
    render(<MemoryRouter><NotificationBell /></MemoryRouter>)

    fireEvent.click(await screen.findByRole('button', { name: 'Notificaciones, 1 sin leer' }))
    fireEvent.click(screen.getByRole('menuitem', { name: /Marca tu asistencia/i }))

    await waitFor(() => expect(post).toHaveBeenCalledWith('/notifications/classroom-notice/read'))
    expect(open).toHaveBeenCalledWith('/academias/aula/enrollment-1', '_blank', 'noopener,noreferrer')
    open.mockRestore()
  })
})
