import { useEffect, useRef } from 'react'
import { useAppSelector } from '../../app/hooks'
import { useFeedback } from '../../components/FeedbackDialog'
import { acceptRealtimeEvent } from '../realtime/realtimeEvent'
import type { RealtimeNotification } from './notificationCollection'
import { acceptNotificationDelivery } from './notificationInbox'
import { createAuthenticatedHubConnection } from '../../infrastructure/realtime/realtimeClient'

type NotificationEvent = RealtimeNotification

export function NotificationRealtime() {
  const accessToken = useAppSelector((state) => state.auth.accessToken)
  const userId = useAppSelector((state) => state.auth.user?.userId)
  const feedback = useFeedback()
  const seenRealtimeEvents = useRef(new Set<string>())

  useEffect(() => {
    if (!accessToken) return
    const connection = createAuthenticatedHubConnection('/hubs/notifications', () => accessToken)
    connection.on('notification.created', (event: unknown) => {
      const notification = acceptRealtimeEvent<NotificationEvent>(event, 'notification.created', seenRealtimeEvents.current)
      if (notification && notification.id && notification.title && notification.body && acceptNotificationDelivery(userId, notification.id)) {
        window.dispatchEvent(new CustomEvent<NotificationEvent>('chess:notification-created', { detail: notification }))
        if (notification.type === 'social.friend_request') {
          // The header and Messages badge announce the pending request. The
          // decision is made in Messages → Amigos, where its durable state is visible.
          return
        } else if (notification.type === 'classroom.open' && notification.targetPath?.startsWith('/academias/aula/')) {
          void feedback.confirm(notification.title, notification.body, { confirmLabel: 'Ingresar al aula', cancelLabel: 'Ahora no' }).then((accepted) => {
            if (accepted) window.open(notification.targetPath!, '_blank', 'noopener,noreferrer')
          })
        } else if (!notification.type?.startsWith('game.rematch_')) {
          // The finished-game dialog owns the rematch decision and transition.
          // Showing a second informational modal here made its generic
          // "Aceptar" button look like the real acceptance action.
          feedback.info(notification.title, notification.body)
        }
      }
    })
    connection.onreconnected(() => {
      // AcademyPage reloads the recipient-scoped persisted collection after a disconnect.
      window.dispatchEvent(new Event('chess:notifications-reconnected'))
    })
    void connection.start().catch(() => undefined)
    return () => {
      connection.off('notification.created')
      void connection.stop()
    }
  }, [accessToken, feedback, userId])

  return null
}
