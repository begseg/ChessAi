import { faBell, faChessKnight, faCheck, faEnvelope, faHeart, faSearch, faUserMinus, faUserPlus, faUsers } from '@fortawesome/free-solid-svg-icons'
import { FontAwesomeIcon } from '@fortawesome/react-fontawesome'
import { useCallback, useEffect, useMemo, useRef, useState, type FormEvent } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { useFeedback } from '../components/FeedbackDialog'
import { apiClient } from '../infrastructure/http/apiClient'
import { useAppSelector } from '../app/hooks'
import { mergeClassroomMessages } from '../features/classroom/classroomMessages'
import { acceptRealtimeEvent } from '../features/realtime/realtimeEvent'
import { createAuthenticatedHubConnection } from '../infrastructure/realtime/realtimeClient'
import './MessagesPage.css'

type ClassroomMessage = { id: string; classroomSessionId: string; senderUserId: string; senderName: string; body: string; sentAtUtc: string }
type ClassroomSession = { id: string; startsAtUtc: string; status: string }
type Enrollment = { academyName: string; offeringName: string; sessions: ClassroomSession[] }
type Conversation = ClassroomSession & { academyName: string; offeringName: string }
type Friend = { userId: string; displayName: string; avatarUrl?: string; rating: number; addedAtUtc: string }
type FriendCandidate = { userId: string; displayName: string; avatarUrl?: string }
type FriendCandidatePage = { items: FriendCandidate[]; page: number; pageSize: number; totalCount: number; totalPages: number }
type FriendRequest = { id: string; requesterUserId: string; requesterName: string; requesterAvatarUrl?: string; recipientUserId: string; recipientName: string; recipientAvatarUrl?: string; createdAtUtc: string; isIncoming: boolean }
type Notification = { id: string; type: string; title: string; body: string; targetPath?: string; createdAtUtc: string; readAtUtc?: string }
type Challenge = { id: string; challengerUserId: string; challengerName: string; opponentUserId: string; opponentName: string; timeControl: string; variant?: string; status: string; gameId?: string; expiresAtUtc: string }
type SocialTab = 'bandeja' | 'chat' | 'amigos' | 'invitaciones'

export function MessagesPage() {
  const feedback = useFeedback()
  const accessToken = useAppSelector((state) => state.auth.accessToken)
  const user = useAppSelector((state) => state.auth.user)
  const navigate = useNavigate()
  const [searchParams] = useSearchParams()
  const requestedTab = searchParams.get('tab')
  const [tab, setTab] = useState<SocialTab>(requestedTab === 'amigos' || requestedTab === 'chat' || requestedTab === 'invitaciones' ? requestedTab : 'bandeja')
  const [conversations, setConversations] = useState<Conversation[]>([])
  const [selected, setSelected] = useState<Conversation | null>(null)
  const [messages, setMessages] = useState<ClassroomMessage[]>([])
  const [draft, setDraft] = useState('')
  const [loading, setLoading] = useState(true)
  const [sending, setSending] = useState(false)
  const [friends, setFriends] = useState<Friend[]>([])
  const [friendRequests, setFriendRequests] = useState<FriendRequest[]>([])
  const [friendSearch, setFriendSearch] = useState('')
  const [conversationSearch, setConversationSearch] = useState('')
  const [friendCandidates, setFriendCandidates] = useState<FriendCandidate[]>([])
  const [searchingFriends, setSearchingFriends] = useState(false)
  const [updatingFriendId, setUpdatingFriendId] = useState<string | null>(null)
  const [notifications, setNotifications] = useState<Notification[]>([])
  const [challenges, setChallenges] = useState<Challenge[]>([])
  const seenRealtimeEvents = useRef(new Set<string>())
  const inboxReadRequests = useRef(new Set<string>())
  const messageRequestVersion = useRef(0)
  const selectedConversationId = useRef<string | null>(null)
  const pendingCommand = useRef<{ sessionId: string; body: string; commandId: string } | null>(null)

  useEffect(() => {
    const next = searchParams.get('tab')
    if (next === 'amigos' || next === 'chat' || next === 'invitaciones' || next === 'bandeja') setTab(next)
  }, [searchParams])

  useEffect(() => { selectedConversationId.current = selected?.id ?? null }, [selected?.id])

  useEffect(() => {
    void apiClient.get<Enrollment[]>('/learning/mine').then(({ data }) => {
      const rows = data.flatMap((enrollment) => enrollment.sessions.map((session) => ({ ...session, academyName: enrollment.academyName, offeringName: enrollment.offeringName })))
      setConversations(rows)
      setSelected(rows[0] ?? null)
    }).catch(() => feedback.error('No se pudieron cargar tus mensajes', 'Verifica tu sesión e inténtalo nuevamente.')).finally(() => setLoading(false))
  }, [feedback])

  const loadSocial = useCallback(async () => {
    if (!user) return
    try {
      const [friendsResult, friendRequestResult, notificationResult, challengeResult] = await Promise.all([
        apiClient.get<Friend[]>('/session/friends'),
        apiClient.get<FriendRequest[]>('/session/friend-requests'),
        apiClient.get<Notification[]>('/notifications'),
        apiClient.get<Challenge[]>('/game-challenges/mine'),
      ])
      setFriends(Array.isArray(friendsResult.data) ? friendsResult.data.filter((item): item is Friend => Boolean(item && typeof item.displayName === 'string' && typeof item.userId === 'string')) : [])
      setFriendRequests(Array.isArray(friendRequestResult.data) ? friendRequestResult.data : [])
      setNotifications(Array.isArray(notificationResult.data) ? notificationResult.data.filter((item): item is Notification => Boolean(item && typeof item.title === 'string' && typeof item.id === 'string')) : [])
      setChallenges(Array.isArray(challengeResult.data) ? challengeResult.data.filter((item): item is Challenge => Boolean(item && typeof item.status === 'string' && typeof item.id === 'string')) : [])
    } catch {
      feedback.error('No se pudo cargar tu actividad social', 'Verifica tu conexión e inténtalo nuevamente.')
    }
  }, [feedback, user])

  useEffect(() => { void loadSocial() }, [loadSocial])

  useEffect(() => {
    if (tab !== 'bandeja') return
    const unread = notifications.filter(notification => !notification.readAtUtc && !inboxReadRequests.current.has(notification.id))
    if (unread.length === 0) return

    unread.forEach(notification => inboxReadRequests.current.add(notification.id))
    void Promise.allSettled(unread.map(async notification => {
      try {
        await apiClient.post(`/notifications/${notification.id}/read`)
        const readAtUtc = new Date().toISOString()
        setNotifications(current => current.map(item => item.id === notification.id && !item.readAtUtc ? { ...item, readAtUtc } : item))
        window.dispatchEvent(new CustomEvent('chess:notification-read', { detail: { notificationId: notification.id, readAtUtc } }))
      } finally {
        inboxReadRequests.current.delete(notification.id)
      }
    }))
  }, [notifications, tab])

  useEffect(() => {
    const refreshFriendRequests = () => { void loadSocial() }
    window.addEventListener('chess:friend-request-updated', refreshFriendRequests)
    return () => window.removeEventListener('chess:friend-request-updated', refreshFriendRequests)
  }, [loadSocial])

  const searchFriends = async (event: FormEvent) => {
    event.preventDefault()
    const search = friendSearch.trim()
    if (search.length < 2) { feedback.info('Escribe al menos 2 caracteres', 'Busca por el nombre visible de un jugador.'); return }
    setSearchingFriends(true)
    try {
      const { data } = await apiClient.get<FriendCandidatePage>('/session/friends/candidates', { params: { search, page: 1, pageSize: 10 } })
      setFriendCandidates(Array.isArray(data.items) ? data.items : [])
    } catch {
      feedback.error('No se pudo buscar jugadores', 'Inténtalo nuevamente en unos instantes.')
    } finally { setSearchingFriends(false) }
  }

  const sendFriendRequest = async (candidate: FriendCandidate) => {
    setUpdatingFriendId(candidate.userId)
    try {
      const { data } = await apiClient.post<FriendRequest>('/session/friend-requests', { userId: candidate.userId })
      setFriendRequests(current => current.some(request => request.id === data.id) ? current : [data, ...current])
      setFriendCandidates(current => current.filter(item => item.userId !== candidate.userId))
      feedback.success('Solicitud enviada', `${candidate.displayName} deberá aceptarla antes de aparecer en tu lista de amigos.`)
    } catch {
      feedback.error('No se pudo enviar la solicitud', 'El jugador puede no estar disponible o ya existe una solicitud pendiente.')
    } finally { setUpdatingFriendId(null) }
  }

  const respondFriendRequest = async (request: FriendRequest, action: 'accept' | 'decline') => {
    setUpdatingFriendId(request.id)
    try {
      if (action === 'accept') {
        const { data } = await apiClient.post<Friend>(`/session/friend-requests/${request.id}/accept`)
        setFriends(current => current.some(friend => friend.userId === data.userId) ? current : [data, ...current])
        feedback.success('Solicitud aceptada', `${request.requesterName} ya aparece en tu lista de amigos.`)
      } else {
        await apiClient.post(`/session/friend-requests/${request.id}/decline`)
        feedback.success('Solicitud rechazada', `No se creó una amistad con ${request.requesterName}.`)
      }
      setFriendRequests(current => current.filter(item => item.id !== request.id))
      const relatedNotifications = notifications.filter(notification =>
        !notification.readAtUtc
        && notification.type === 'social.friend_request'
        && notification.targetPath?.includes(`friendRequestId=${request.id}`))
      await Promise.all(relatedNotifications.map(async notification => {
        try {
          await apiClient.post(`/notifications/${notification.id}/read`)
          window.dispatchEvent(new CustomEvent('chess:notification-read', { detail: { notificationId: notification.id } }))
        } catch {
          // La amistad ya fue atendida; una falla al actualizar el indicador no revierte la operación social.
        }
      }))
      if (relatedNotifications.length > 0) {
        const readAtUtc = new Date().toISOString()
        const relatedIds = new Set(relatedNotifications.map(notification => notification.id))
        setNotifications(current => current.map(notification => relatedIds.has(notification.id) ? { ...notification, readAtUtc } : notification))
      }
    } catch {
      feedback.error('No se pudo responder la solicitud', 'La solicitud pudo haber sido atendida previamente.')
    } finally { setUpdatingFriendId(null) }
  }

  const removeFriend = async (friend: Friend) => {
    if (!await feedback.confirm('Eliminar amigo', `¿Eliminar a ${friend.displayName} de tu lista de amigos?`, { confirmLabel: 'Sí, eliminar', cancelLabel: 'Cancelar' })) return
    setUpdatingFriendId(friend.userId)
    try {
      await apiClient.delete(`/session/friends/${friend.userId}`)
      setFriends(current => current.filter(item => item.userId !== friend.userId))
      feedback.success('Amigo eliminado', `${friend.displayName} ya no figura en tu lista.`)
    } catch {
      feedback.error('No se pudo eliminar al amigo', 'Inténtalo nuevamente.')
    } finally { setUpdatingFriendId(null) }
  }

  const readNotification = async (notification: Notification) => {
    if (!notification.readAtUtc) {
      try {
        await apiClient.post(`/notifications/${notification.id}/read`)
        setNotifications(current => current.map(item => item.id === notification.id ? { ...item, readAtUtc: new Date().toISOString() } : item))
        window.dispatchEvent(new CustomEvent('chess:notification-read', { detail: { notificationId: notification.id } }))
      } catch { feedback.error('No se pudo actualizar la notificación', 'Inténtalo nuevamente.') }
    }
    if (notification.type === 'social.friend_request') {
      setTab('amigos')
      const friendRequestId = notification.targetPath ? new URLSearchParams(notification.targetPath.split('?')[1] ?? '').get('friendRequestId') : null
      navigate(friendRequestId ? `/mensajes?tab=amigos&friendRequestId=${encodeURIComponent(friendRequestId)}` : '/mensajes?tab=amigos')
      return
    }
    if (notification.targetPath?.startsWith('/')) navigate(notification.targetPath)
  }

  const respondChallenge = async (challenge: Challenge, action: 'accept' | 'decline' | 'cancel') => {
    setUpdatingFriendId(challenge.id)
    try {
      const { data } = await apiClient.post<Challenge>(`/game-challenges/${challenge.id}/${action}`)
      setChallenges(current => current.map(item => item.id === challenge.id ? data : item))
      if (action === 'accept' && data.gameId) {
        feedback.success('Desafío aceptado', 'La partida está lista para jugar.')
        navigate(`/jugar/partidas/${data.gameId}`)
      } else feedback.success(action === 'decline' ? 'Desafío rechazado' : 'Desafío cancelado', 'La otra persona verá el estado actualizado.')
    } catch {
      feedback.error('No se pudo actualizar el desafío', 'El desafío pudo vencer o ya fue procesado.')
    } finally { setUpdatingFriendId(null) }
  }

  useEffect(() => {
    if (!selected) { setMessages([]); return }
    const requestVersion = ++messageRequestVersion.current
    void apiClient.get<ClassroomMessage[]>(`/learning/classroom-sessions/${selected.id}/messages`).then(({ data }) => {
      if (requestVersion === messageRequestVersion.current) setMessages(data)
    }).catch(() => {
      if (requestVersion === messageRequestVersion.current) feedback.error('No se pudo cargar la conversación', 'La sesión podría no estar disponible para tu cuenta.')
    })
  }, [feedback, selected])

  useEffect(() => {
    if (!accessToken || !selected || selected.status !== 'Open') return
    const sessionId = selected.id
    const connection = createAuthenticatedHubConnection('/hubs/classrooms', () => accessToken)
    const recover = async () => {
      const requestVersion = ++messageRequestVersion.current
      try {
        const { data } = await apiClient.get<ClassroomMessage[]>(`/learning/classroom-sessions/${sessionId}/messages`)
        if (requestVersion === messageRequestVersion.current) setMessages((current) => mergeClassroomMessages(current, data))
      } catch { /* The prior authorized history remains visible while recovery retries later. */ }
    }
    connection.on('classroom.message', (event: unknown) => {
      const message = acceptRealtimeEvent<ClassroomMessage>(event, 'classroom.message', seenRealtimeEvents.current)
      if (message?.classroomSessionId === sessionId) setMessages((current) => mergeClassroomMessages(current, [message]))
    })
    connection.onreconnected(() => { void connection.invoke('JoinClassroom', sessionId).then(recover).catch(() => undefined) })
    void connection.start().then(() => connection.invoke('JoinClassroom', sessionId)).catch(() => undefined)
    return () => { connection.off('classroom.message'); void connection.stop() }
  }, [accessToken, selected])

  const selectedLabel = useMemo(() => selected ? `${selected.academyName} · ${selected.offeringName}` : '', [selected])
  const send = async (event: FormEvent) => {
    event.preventDefault()
    const body = draft.trim()
    if (!selected || !body || sending) return
    const sessionId = selected.id
    const priorCommand = pendingCommand.current
    const commandId = priorCommand?.sessionId === sessionId && priorCommand.body === body
      ? priorCommand.commandId
      : crypto.randomUUID()
    pendingCommand.current = { sessionId, body, commandId }
    setSending(true)
    try {
      const { data } = await apiClient.post<ClassroomMessage>(`/learning/classroom-sessions/${sessionId}/messages`, { body, commandId })
      if (selectedConversationId.current === sessionId) {
        setMessages((current) => mergeClassroomMessages(current, [data]))
        setDraft('')
      }
      pendingCommand.current = null
    } catch {
      if (selectedConversationId.current === sessionId)
        feedback.error('No se pudo enviar el mensaje', 'Puedes reintentar: se conservará la misma operación para evitar duplicados.')
    } finally {
      setSending(false)
    }
  }

  const filteredFriends = friends.filter(friend => friend.displayName.toLocaleLowerCase('es-PE').includes(friendSearch.trim().toLocaleLowerCase('es-PE')))
  const pendingChallenges = challenges.filter(challenge => challenge.status === 'Pending' && new Date(challenge.expiresAtUtc).getTime() > Date.now())
  const unreadNotifications = notifications.filter(notification => !notification.readAtUtc)
  const filteredConversations = conversations.filter(conversation => `${conversation.academyName} ${conversation.offeringName}`.toLocaleLowerCase('es-PE').includes(conversationSearch.trim().toLocaleLowerCase('es-PE')))

  return <div className="workspace-page messages-page"><div className="page-container">
    <header className="workspace-heading"><span className="eyebrow">Comunidad</span><h1>Mensajes y comunidad</h1><p>La bandeja, el chat de aula, los amigos y las invitaciones se muestran por separado, como en las vistas sociales de ChessFace.</p></header>
    <nav className="social-tabs" aria-label="Secciones de comunidad"><button type="button" className={tab === 'bandeja' ? 'active' : ''} onClick={() => setTab('bandeja')}><FontAwesomeIcon icon={faBell} /> Bandeja{unreadNotifications.length > 0 && <span>{unreadNotifications.length}</span>}</button><button type="button" className={tab === 'chat' ? 'active' : ''} onClick={() => setTab('chat')}><FontAwesomeIcon icon={faEnvelope} /> Chat de aula</button><button type="button" className={tab === 'amigos' ? 'active' : ''} onClick={() => setTab('amigos')}><FontAwesomeIcon icon={faUsers} /> Amigos</button><button type="button" className={tab === 'invitaciones' ? 'active' : ''} onClick={() => setTab('invitaciones')}><FontAwesomeIcon icon={faChessKnight} /> Invitaciones{pendingChallenges.length > 0 && <span>{pendingChallenges.length}</span>}</button></nav>
    {tab === 'amigos' && <section className="social-layout" aria-label="Gestión de amigos">
      <div className="social-main">
        {friendRequests.some(request => request.isIncoming) && <section className="social-panel friend-request-panel"><h2><FontAwesomeIcon icon={faUserPlus} /> Solicitudes recibidas</h2><div className="social-candidates">{friendRequests.filter(request => request.isIncoming).map(request => <article key={request.id} className="social-person"><Avatar person={{ displayName: request.requesterName, avatarUrl: request.requesterAvatarUrl }} /><div><strong>{request.requesterName}</strong><small>Quiere agregarte como amigo</small></div><div className="social-actions"><button type="button" className="button button-green button-small" disabled={updatingFriendId === request.id} onClick={() => void respondFriendRequest(request, 'accept')}><FontAwesomeIcon icon={faCheck} /> Aceptar</button><button type="button" className="button button-ghost button-small" disabled={updatingFriendId === request.id} onClick={() => void respondFriendRequest(request, 'decline')}>Rechazar</button></div></article>)}</div></section>}
        <section className="social-panel"><h2><FontAwesomeIcon icon={faSearch} /> Buscar jugadores</h2><form className="social-search" onSubmit={(event) => void searchFriends(event)}><input aria-label="Buscar jugadores" value={friendSearch} onChange={event => setFriendSearch(event.target.value)} placeholder="Buscar por nickname o nombre" /><button className="button button-green" disabled={searchingFriends}>{searchingFriends ? 'Buscando…' : 'Buscar'}</button></form>{friendCandidates.length > 0 && <div className="social-candidates">{friendCandidates.map(candidate => <article key={candidate.userId} className="social-person"><Avatar person={candidate} /><div><strong>{candidate.displayName}</strong><small>Jugador disponible</small></div><button type="button" className="button button-green button-small" disabled={updatingFriendId === candidate.userId} onClick={() => void sendFriendRequest(candidate)}><FontAwesomeIcon icon={faUserPlus} /> Enviar solicitud</button></article>)}</div>}{friendRequests.some(request => !request.isIncoming) && <div className="friend-request-outgoing"><h3>Solicitudes enviadas</h3>{friendRequests.filter(request => !request.isIncoming).map(request => <p key={request.id}><strong>{request.recipientName}</strong><span>Pendiente de aceptación</span></p>)}</div>}</section>
      </div>
      <aside className="social-panel social-friends"><h2><FontAwesomeIcon icon={faHeart} /> Mis amigos</h2><input aria-label="Filtrar amigos" value={friendSearch} onChange={event => setFriendSearch(event.target.value)} placeholder="Filtrar amigos" />{filteredFriends.length === 0 ? <p className="messages-empty">Aún no tienes amigos que coincidan con el filtro.</p> : <div className="social-friend-list">{filteredFriends.map(friend => <article key={friend.userId} className="social-person"><Avatar person={friend} /><div><strong>{friend.displayName}</strong><small>ELO {friend.rating}</small></div><button type="button" className="icon-button social-danger" title="Eliminar amigo" aria-label={`Eliminar a ${friend.displayName}`} disabled={updatingFriendId === friend.userId} onClick={() => void removeFriend(friend)}><FontAwesomeIcon icon={faUserMinus} /></button></article>)}</div>}</aside>
    </section>}
    {tab === 'bandeja' && <section className="social-panel social-activity" aria-label="Bandeja de notificaciones"> <h2><FontAwesomeIcon icon={faBell} /> Bandeja</h2>{notifications.length === 0 ? <p className="messages-empty">No tienes notificaciones por ahora.</p> : <div className="notification-list">{notifications.map(notification => <button type="button" key={notification.id} className={notification.readAtUtc ? 'notification-item' : 'notification-item unread'} onClick={() => void readNotification(notification)}><strong>{notification.title}</strong><span>{notification.body}</span><small>{new Date(notification.createdAtUtc).toLocaleString('es-PE')}</small></button>)}</div>}</section>}
    {tab === 'invitaciones' && <section className="social-panel social-activity" aria-label="Invitaciones de juego"><h2><FontAwesomeIcon icon={faChessKnight} /> Invitaciones de juego</h2>{pendingChallenges.length === 0 ? <p className="messages-empty">No tienes desafíos pendientes. Puedes crear uno desde <Link to="/jugar/operaciones">Jugar</Link>.</p> : <div className="social-candidates">{pendingChallenges.map(challenge => <article key={challenge.id} className="social-person"><div><strong>{challenge.opponentUserId === user?.userId ? `${challenge.challengerName} te desafía` : `Desafío enviado a ${challenge.opponentName}`}</strong><small>{challenge.timeControl} · vence {new Date(challenge.expiresAtUtc).toLocaleString('es-PE')}</small></div>{challenge.opponentUserId === user?.userId ? <div className="social-actions"><button type="button" className="button button-green button-small" disabled={updatingFriendId === challenge.id} onClick={() => void respondChallenge(challenge, 'accept')}><FontAwesomeIcon icon={faCheck} /> Aceptar</button><button type="button" className="button button-ghost button-small" disabled={updatingFriendId === challenge.id} onClick={() => void respondChallenge(challenge, 'decline')}>Rechazar</button></div> : <button type="button" className="button button-ghost button-small" disabled={updatingFriendId === challenge.id} onClick={() => void respondChallenge(challenge, 'cancel')}>Cancelar</button>}</article>)}</div>}</section>}
    {tab === 'chat' && (loading ? <div className="empty-state compact"><p>Cargando conversaciones…</p></div> : <section className="messages-layout" aria-label="Chat de aula">
      <aside className="messages-list" aria-label="Conversaciones"><header><h2><FontAwesomeIcon icon={faEnvelope} /> Mensajes</h2><input aria-label="Buscar conversación" value={conversationSearch} onChange={event => setConversationSearch(event.target.value)} placeholder="Buscar aula…" /></header>{filteredConversations.length === 0 ? <p className="messages-empty">{conversations.length === 0 ? 'Cuando participes en una sesión de aula, sus mensajes aparecerán aquí.' : 'No hay conversaciones que coincidan con la búsqueda.'}</p> : filteredConversations.map((conversation) => <button key={conversation.id} type="button" className={conversation.id === selected?.id ? 'active' : ''} onClick={() => setSelected(conversation)}><ConversationAvatar conversation={conversation} /><span><strong>{conversation.offeringName}</strong><small>{conversation.academyName} · {conversation.status === 'Open' ? 'Abierta' : 'Cerrada'}</small></span></button>)}</aside>
      <div className="messages-thread">{selected ? <><header className="messages-thread-header"><ConversationAvatar conversation={selected} /><div><h2>{selectedLabel}</h2><small>{selected.status === 'Open' ? 'Sesión abierta' : 'Sesión cerrada'}</small></div></header>{messages.length === 0 ? <div className="messages-empty messages-thread-empty"><FontAwesomeIcon icon={faEnvelope} /><h3>Tus mensajes</h3><p>No hay mensajes previos. ¡Di hola!</p></div> : <div className="messages-items">{messages.map((message) => <article className={message.senderUserId === user?.userId ? 'sent' : 'received'} key={message.id}><strong>{message.senderName}</strong><p>{message.body}</p><small>{new Date(message.sentAtUtc).toLocaleString('es-PE')}</small></article>)}</div>}{selected.status === 'Open' ? <form onSubmit={(event) => void send(event)}><label className="sr-only" htmlFor="classroom-message">Mensaje</label><textarea id="classroom-message" value={draft} maxLength={1200} onChange={(event) => { pendingCommand.current = null; setDraft(event.target.value) }} placeholder="Escribe un mensaje…" /><button className="button button-green" disabled={!draft.trim() || sending} aria-label={sending ? 'Enviando mensaje…' : 'Enviar mensaje'}>{sending ? 'Enviando…' : 'Enviar'}</button></form> : <p className="messages-empty">Esta aula está cerrada: puedes consultar el historial, pero ya no enviar mensajes.</p>}</> : <div className="messages-empty messages-thread-empty"><FontAwesomeIcon icon={faEnvelope} /><h3>Tus mensajes</h3><p>Selecciona una conversación para verla.</p></div>}</div>
    </section>)}
  </div></div>
}

function Avatar({ person }: { person: { displayName: string; avatarUrl?: string } }) {
  return person.avatarUrl ? <img className="social-avatar" src={person.avatarUrl} alt="" /> : <span className="social-avatar social-avatar-fallback" aria-hidden="true">{person.displayName.slice(0, 1).toLocaleUpperCase('es-PE')}</span>
}

function ConversationAvatar({ conversation }: { conversation: Conversation }) {
  return <span className="social-avatar social-avatar-fallback conversation-avatar" aria-hidden="true">{conversation.offeringName.slice(0, 1).toLocaleUpperCase('es-PE')}</span>
}
