import { FontAwesomeIcon } from '@fortawesome/react-fontawesome'
import { faMagnifyingGlass } from '@fortawesome/free-solid-svg-icons'
import { Link } from 'react-router-dom'
import { useCallback, useEffect, useState } from 'react'
import { useAppSelector } from '../app/hooks'
import { apiClient } from '../infrastructure/http/apiClient'
import './LegacyHomePage.css'

const actions = [
  { title: 'Jugar', description: 'Disfruta partidas en línea contra jugadores de todo el mundo y mejora tu nivel compitiendo.', to: '/jugar', tone: 'gold' },
  { title: 'Puzzles', description: 'Resuelve desafíos tácticos diarios pensados para agudizar tu visión y rapidez en el tablero.', to: '/entrenar', tone: 'blue' },
  { title: 'Estudia', description: 'Aprende aperturas, finales y estrategias con lecciones interactivas creadas por expertos.', to: '/estudios', tone: 'red' },
]
type HomeEnrollment = {
  enrollmentId: string
  academyId?: string | null
  academyName: string
  academyLogoPath?: string | null
  academyDescription?: string | null
}
type HomeAnnouncement = { id: string; title: string; shortDescription: string; description: string; imagePath?: string | null; endsAtUtc?: string }
type HomeBroadcast = { id: string; title: string; description: string; linkUrl: string; imagePath?: string | null }

function HomeActionIcon({ action }: { action: string }) {
  if (action === 'Jugar') return <svg className="legacy-home-animated-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.55" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><path d="M12 18.5Q10 21 10.5 23M12 18.5Q14 21 13.5 23M12 19Q11 21.5 12 23.5"/><path d="M10.5 16Q12 19.5 13.5 16Z" fill="currentColor" fillOpacity=".3"/><g className="legacy-home-rocket-body"><path d="M12 2.5L9 7.5V14.5Q9 16.5 12 16.5Q15 16.5 15 14.5V7.5Z"/><path d="M9 13L6.5 16L9 15.5Z"/><path d="M15 13L17.5 16L15 15.5Z"/><circle cx="12" cy="9.5" r="2"/><circle cx="12" cy="9.5" r="1.2"/></g></svg>
  if (action === 'Puzzles') return <svg className="legacy-home-animated-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.55" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><path className="legacy-home-puzzle-a" d="M3 3H9V5C11.5 5 11.5 7 9 7V9H3Z"/><path className="legacy-home-puzzle-b" d="M15 3H21V9H19C19 11.5 17 11.5 17 9H15Z"/><path className="legacy-home-puzzle-a" d="M3 15H9V21H3V19C0.5 19 0.5 17 3 17Z"/><path className="legacy-home-puzzle-b" d="M15 15H17C17 12.5 19 12.5 19 15H21V21H15Z"/><path d="M12 2v-1M12 23v1M2 12H1M23 12h1"/></svg>
  return <svg className="legacy-home-animated-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.55" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><path className="legacy-home-book-left" d="M12 4.5v16M4 6.5c0-1.1.9-2 2-2h6v16H6c-1.1 0-2-.9-2-2z"/><path className="legacy-home-book-right" d="M12 4.5h6c1.1 0 2 .9 2 2v12c0 1.1-.9 2-2 2h-6z"/><path className="legacy-home-book-line" d="M6.8 8.5h3.2M6.8 11h3.2M6.8 13.5h2.5M14.5 8.5h3.2M14.5 11h3.2M14.5 13.5h2.5"/></svg>
}

function readableDate(value?: string) {
  if (!value) return ''
  const date = new Date(value)
  return Number.isNaN(date.getTime()) ? '' : date.toLocaleDateString('es-PE', { day: '2-digit', month: 'long', year: 'numeric' })
}

function canEmbedBroadcast(linkUrl: string) {
  try {
    const url = new URL(linkUrl)
    return url.protocol === 'https:' && !url.username && !url.password
  } catch {
    return false
  }
}

/** Authenticated entry screen, structurally aligned with legacy ChessInicio. */
export function HomePage() {
  const user = useAppSelector((state) => state.auth.user)
  const [enrollments, setEnrollments] = useState<HomeEnrollment[]>([])
  const [loadingEnrollments, setLoadingEnrollments] = useState(false)
  const [enrollmentsFailed, setEnrollmentsFailed] = useState(false)
  const [announcements, setAnnouncements] = useState<HomeAnnouncement[]>([])
  const [broadcasts, setBroadcasts] = useState<HomeBroadcast[]>([])
  const [messagesFailed, setMessagesFailed] = useState(false)
  const [expandedAnnouncementId, setExpandedAnnouncementId] = useState<string | null>(null)
  const loadEnrollments = useCallback(() => {
    if (!user?.userId) { setEnrollments([]); setLoadingEnrollments(false); setEnrollmentsFailed(false); return }
    setLoadingEnrollments(true)
    setEnrollmentsFailed(false)
    void apiClient.get<HomeEnrollment[]>('/learning/mine')
      .then(({ data }) => setEnrollments(data))
      .catch(() => { setEnrollments([]); setEnrollmentsFailed(true) })
      .finally(() => setLoadingEnrollments(false))
  }, [user?.userId])
  useEffect(() => {
    loadEnrollments()
  }, [loadEnrollments])
  useEffect(() => {
    let active = true
    void Promise.all([apiClient.get<HomeAnnouncement[]>('/messages/catalog/announcements'), apiClient.get<HomeBroadcast[]>('/messages/catalog/broadcasts')])
      .then(([announcementResult, broadcastResult]) => {
        if (!active) return
        setAnnouncements(Array.isArray(announcementResult.data) ? announcementResult.data : [])
        setBroadcasts(Array.isArray(broadcastResult.data) ? broadcastResult.data : [])
        setMessagesFailed(false)
      })
      .catch(() => { if (active) { setAnnouncements([]); setBroadcasts([]); setMessagesFailed(true) } })
    return () => { active = false }
  }, [])
  return <div className="chess-inicio-page"><div className="xt-cont-body">
      <div className="xt-titulo-principal"><h1 id="home-title"><span>Lleva tu ajedrez al siguiente nivel</span></h1></div>
      <section className="xt-seccion xt-opciones" aria-label="Accesos principales">
        <div className="xt-cont-sect"><div className="xt-cont-options">
        {actions.map((action) => <div className="xt-option" key={action.title}><Link className="xt-opciones-link" to={action.to}>
          <span className={`xt-option-icon xt-icon-${action.title === 'Jugar' ? 'jugar' : action.title === 'Puzzles' ? 'puzzles' : 'estudia'}`}><HomeActionIcon action={action.title} /></span>
          <span className="xt-option-title">{action.title}</span><span className="xt-option-desc">{action.description}</span>
        </Link></div>)}
        </div></div>
      </section>
      <section className="xt-seccion xt-seccion-academias" aria-labelledby="home-academies-title">
        <div className="xt-titulo-principal"><h2 id="home-academies-title"><span>Academias en las que participas</span></h2></div>
        <div className="xt-cont-sect"><div className="xt-cont-academias" aria-live="polite">
          {user && (loadingEnrollments ? <p className="xt-home-empty">Cargando tus academias…</p>
            : enrollmentsFailed ? null
              : enrollments.length === 0 ? null
              : enrollments.slice(0, 3).map((enrollment) => {
                return <article key={enrollment.enrollmentId} className="xt-academia xt-academia-member">
                  <Link className="xt-academia-link xt-academia-member-link" to={`/academias/${enrollment.academyId ?? enrollment.enrollmentId}`}>
                    {enrollment.academyLogoPath && <span className="xt-academia-member-image-wrap"><img className="xt-academia-member-image" src={enrollment.academyLogoPath} alt={`Logo de ${enrollment.academyName}`} /></span>}
                    <span className="xt-academia-member-content"><span className="xt-academia-title" title={enrollment.academyName}>{enrollment.academyName}</span><span className="xt-academia-desc">{enrollment.academyDescription || ''}</span></span>
                  </Link>
                </article>
              }))}
          <article className="xt-academia xt-academia-discover"><Link className="xt-academia-link" to="/academias"><span className="xt-academia-discover-icon" aria-hidden="true"><FontAwesomeIcon icon={faMagnifyingGlass} /></span><span className="xt-academia-title">Busca más academias</span></Link></article>
        </div></div>
      </section>
      <section className="xt-seccion xt-seccion-destacados" aria-labelledby="home-featured-title">
        <div className="xt-titulo-principal"><h2 id="home-featured-title"><span>Top del momento</span></h2></div>
        {messagesFailed || announcements.length === 0 ? null
            : <div className="xt-cont-sect"><div className="xt-cont-destacados">{announcements.slice(0, 2).map((announcement) => {
              const expanded = expandedAnnouncementId === announcement.id
              const validUntil = readableDate(announcement.endsAtUtc)
              return <article key={announcement.id} className={`xt-destacado${expanded ? ' xt-expanded' : ''}`}>
                <button className="xt-destacado-link" type="button" aria-expanded={expanded} onClick={() => setExpandedAnnouncementId(expanded ? null : announcement.id)}>
                  {announcement.imagePath && <img className="xt-destacado-img" src={announcement.imagePath} alt=""/>}<span className="xt-destacado-title">{announcement.title}</span><span className="xt-destacado-desc">{announcement.shortDescription || announcement.description || 'Evento recomendado de ChessFace.'}</span>
                  <span className="xt-destacado-extra"><span className="xt-destacado-extra-text">{announcement.description}</span>{validUntil && <small className="xt-destacado-extra-label">Válido hasta {validUntil}</small>}</span>
                </button>
              </article>
            })}</div></div>}
      </section>
      <section className="xt-seccion xt-seccion-transmision" aria-labelledby="home-live-title">
        <div className="xt-titulo-principal"><h2 id="home-live-title"><span>¡Mira y aprende!</span></h2></div>
        <div className="xt-cont-sect"><div className="xt-cont-transmision" aria-live="polite">
          {!messagesFailed && broadcasts.slice(0, 2).map((broadcast) => <article key={broadcast.id} className="xt-transmision">
            <div className="xt-transmision-link">
              <span className="xt-transmision-title">{broadcast.title}</span>
              <span className="xt-transmision-desc">
                {canEmbedBroadcast(broadcast.linkUrl) && <iframe title={`Transmisión: ${broadcast.title}`} src={broadcast.linkUrl} sandbox="allow-scripts allow-same-origin allow-presentation" referrerPolicy="strict-origin-when-cross-origin" allowFullScreen />}
              </span>
            </div>
          </article>)}
        </div></div>
      </section>
  </div></div>
}
