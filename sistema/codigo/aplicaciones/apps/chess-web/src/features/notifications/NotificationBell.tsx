import { faBell } from '@fortawesome/free-solid-svg-icons'
import { FontAwesomeIcon } from '@fortawesome/react-fontawesome'
import { useCallback, useEffect, useRef, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { apiClient } from '../../infrastructure/http/apiClient'
import { appendNotification, mergeNotifications, type RealtimeNotification } from './notificationCollection'

type Notification = RealtimeNotification & { targetPath?: string | null }

function formatDate(value: string) {
  const date = new Date(value)
  return Number.isNaN(date.getTime()) ? '' : date.toLocaleString()
}

/** Recipient-scoped inbox shared by every authenticated frontoffice route. */
export function NotificationBell() {
  const [open, setOpen] = useState(false)
  const [notifications, setNotifications] = useState<Notification[]>([])
  const menu = useRef<HTMLDivElement>(null)
  const trigger = useRef<HTMLButtonElement>(null)
  const navigate = useNavigate()
  const unreadCount = notifications.filter((notification) => !notification.readAtUtc).length

  const load = useCallback(async () => {
    try {
      const response = await apiClient.get<Notification[]>('/notifications')
      setNotifications((current) => mergeNotifications(current, response.data))
    } catch {
      // Notifications must never prevent navigation or signing in.
    }
  }, [])

  useEffect(() => { void load() }, [load])
  useEffect(() => {
    const created = (event: Event) => {
      const notification = (event as CustomEvent<Notification>).detail
      if (notification?.id) setNotifications((current) => appendNotification(current, notification))
    }
    const read = (event: Event) => {
      const detail = (event as CustomEvent<{ notificationId?: string; readAtUtc?: string }>).detail
      if (!detail?.notificationId) return
      setNotifications((current) => current.map((notification) => notification.id === detail.notificationId
        ? { ...notification, readAtUtc: detail.readAtUtc ?? new Date().toISOString() }
        : notification))
    }
    const reconnected = () => { void load() }
    window.addEventListener('chess:notification-created', created)
    window.addEventListener('chess:notification-read', read)
    window.addEventListener('chess:notifications-reconnected', reconnected)
    return () => {
      window.removeEventListener('chess:notification-created', created)
      window.removeEventListener('chess:notification-read', read)
      window.removeEventListener('chess:notifications-reconnected', reconnected)
    }
  }, [load])
  useEffect(() => {
    if (!open) return
    const outside = (event: PointerEvent) => {
      if (!menu.current?.contains(event.target as Node)) setOpen(false)
    }
    document.addEventListener('pointerdown', outside)
    return () => document.removeEventListener('pointerdown', outside)
  }, [open])

  const openNotification = async (notification: Notification) => {
    if (!notification.readAtUtc) {
      try {
        await apiClient.post(`/notifications/${notification.id}/read`)
        const readAtUtc = new Date().toISOString()
        setNotifications((current) => current.map((item) => item.id === notification.id ? { ...item, readAtUtc } : item))
        window.dispatchEvent(new CustomEvent('chess:notification-read', { detail: { notificationId: notification.id, readAtUtc } }))
      } catch {
        // Preserve the unread item so the user can retry safely.
        return
      }
    }
    setOpen(false)
    if (notification.type === 'classroom.open' && notification.targetPath?.startsWith('/academias/aula/')) {
      window.open(notification.targetPath, '_blank', 'noopener,noreferrer')
    } else if (notification.targetPath?.startsWith('/')) navigate(notification.targetPath)
  }

  return (
    <div className="notification-menu" ref={menu}>
      <button ref={trigger} type="button" className="notification-trigger" aria-label={unreadCount ? `Notificaciones, ${unreadCount} sin leer` : 'Notificaciones'} aria-haspopup="menu" aria-expanded={open} aria-controls="notification-menu" onClick={() => setOpen((value) => !value)} onKeyDown={(event) => {
        if (event.key === 'Escape') { event.preventDefault(); setOpen(false); trigger.current?.focus() }
      }}>
        <FontAwesomeIcon icon={faBell} />
        {unreadCount > 0 && <span className="notification-badge" aria-hidden="true">{unreadCount > 99 ? '99+' : unreadCount}</span>}
      </button>
      <section id="notification-menu" className={`notification-dropdown ${open ? 'is-open' : ''}`} role="menu" aria-label="Notificaciones">
        <header><strong>Notificaciones</strong><span>{unreadCount ? `${unreadCount} sin leer` : 'Al día'}</span></header>
        {notifications.length === 0 ? <p className="notification-empty">No tienes notificaciones.</p> : <div className="notification-list">
          {notifications.map((notification) => <button key={notification.id} type="button" role="menuitem" className={!notification.readAtUtc ? 'is-unread' : undefined} onClick={() => void openNotification(notification)}>
            <strong>{notification.title}</strong><span>{notification.body}</span><small>{formatDate(notification.createdAtUtc)}</small>
          </button>)}
        </div>}
      </section>
    </div>
  )
}
