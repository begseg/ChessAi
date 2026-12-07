import { FontAwesomeIcon } from '@fortawesome/react-fontawesome'
import { faBolt, faBook, faBullseye, faCalendarDays, faClock, faCrosshairs, faDisplay, faGraduationCap, faTrophy, faUser, faUserPlus, faUsers } from '@fortawesome/free-solid-svg-icons'
import { Link, Navigate } from 'react-router-dom'
import { type MouseEvent, useEffect, useState } from 'react'
import './LegacyLandingPlay.css'
import { BrandLogo } from '../components/BrandLogo'
import { useAppSelector } from '../app/hooks'
import { useDocumentTitle } from '../features/navigation/useDocumentTitle'

export const studyPosition = [
  // Posición decorativa de ChessLandingPlay.xml; se mantiene en filas de ocho
  // para hacer verificable su fidelidad visual respecto de legacy.
  '♜', '', '♝', '♛', '♚', '♝', '♞', '♜',
  '♟', '♟', '♟', '♟', '', '♟', '♟', '♟',
  '', '', '♞', '', '', '', '', '',
  '', '', '', '', '♟', '', '', '',
  '', '', '♕', '', '♗', '', '', '',
  '', '', '', '', '', '♘', '', '',
  '♙', '♙', '♙', '♙', '', '♙', '♙', '♙',
  '♖', '♘', '♗', '♕', '♔', '', '', '♖',
]
const files = ['a', 'b', 'c', 'd', 'e', 'f', 'g', 'h']
const ranks = ['8', '7', '6', '5', '4', '3', '2', '1']
// ChessLandingPlay is a marketing template. These values are deliberately
// stable because its reference HTML publishes the same sample cards.
const landingRanking = [
  { rank: 1, displayName: 'Jugador Elite', rating: '2884' },
  { rank: 2, displayName: 'Maestro Blitz', rating: '2801' },
  { rank: 3, displayName: 'Finalista Pro', rating: '2784' },
  { rank: 4, displayName: 'Rival Táctico', rating: '2766' },
  { rank: 23, displayName: 'Tu progreso', rating: '2458' },
]
const upcomingTournaments = [
  { icon: faBolt, name: 'Arena Blitz', date: 'Hoy, 18:00', prize: '1,000' },
  { icon: faBullseye, name: 'Suizo Clásico', date: 'Mañana, 16:00', prize: '2,000' },
  { icon: faClock, name: 'Bullet Arena', date: 'Sab, 20:00', prize: '500' },
]

// `verificarInicio()` in ChessLandingPlay sends a visitor to login and lets an
// authenticated player continue in the application. The landing itself is
// intentionally anonymous in ChessAI, therefore every action below preserves
// that legacy decision through the safe login return path.
function landingLoginPath(destination: string) {
  return `/login?returnUrl=${encodeURIComponent(destination)}`
}

export function LandingPage() {
  useDocumentTitle('Juega, aprende y compite en ajedrez')
  const user = useAppSelector((state) => state.auth.user)
  const [heroVisible, setHeroVisible] = useState(false)
  useEffect(() => {
    const frame = window.requestAnimationFrame(() => setHeroVisible(true))
    return () => window.cancelAnimationFrame(frame)
  }, [])
  const moveToTournaments = (event: MouseEvent<HTMLAnchorElement>) => {
    event.preventDefault()
    const tournaments = document.getElementById('torneos')
    if (!tournaments) return
    window.history.pushState(null, '', '#torneos')
    tournaments.scrollIntoView?.({ behavior: 'smooth', block: 'start' })
    tournaments.focus({ preventScroll: true })
  }
  // Legacy Auth.js and verificarInicio() always resolve an active session to
  // ChessInicio. The marketing landing is only the anonymous entry point.
  if (user) return <Navigate to="/inicio" replace />
  return (
    <div className="legacy-landing cf-landing" id="home">
      <main>
        <section className="cf-hero cf-dark-section">
          <div className="cf-hero-bg" />
          <div className="cf-shell cf-hero-grid">
            <div className={`cf-hero-copy xt-ef-bot-top${heroVisible ? ' xt-ef-visible' : ''}`}>
              <h1>Juega, aprende y <span>compite en ajedrez</span> online</h1>
              <p>Únete a miles de jugadores de todo el mundo y vive la emoción del ajedrez en cada partida.</p>
              <div className="cf-hero-actions">
                <Link className="cf-btn cf-btn-primary" to={landingLoginPath('/jugar')}><FontAwesomeIcon icon={faUser} /> Jugar ahora <span>→</span></Link>
                <a className="cf-btn cf-btn-ghost" href="#torneos" onClick={moveToTournaments}><FontAwesomeIcon icon={faTrophy} /> Explorar torneos</a>
              </div>
              <div className="cf-stats">
                <div><FontAwesomeIcon icon={faUsers} /><strong>100+</strong><span>Jugadores</span></div>
                <div><FontAwesomeIcon icon={faTrophy} /><strong>100+</strong><span>Torneos</span></div>
                <div><FontAwesomeIcon icon={faCalendarDays} /><strong>50+</strong><span>Partidas hoy</span></div>
                <div><FontAwesomeIcon icon={faGraduationCap} /><strong>30+</strong><span>Academias</span></div>
              </div>
            </div>
            <div className={`cf-game-card cf-hero-image-card xt-ef-bot-top${heroVisible ? ' xt-ef-visible' : ''}`} aria-label="Escena realista de ajedrez ChessFace"><img src="/assets/landing/hero-chess-realistic.jpeg" alt="Tablero de ajedrez realista con piezas en una partida" fetchPriority="high" /></div>
          </div>
        </section>

        <section id="juega" className="cf-features cf-light-section"><div className="cf-shell"><div className="cf-section-heading"><h2>Todo lo que necesitas para disfrutar del ajedrez</h2><span /></div><div className="cf-feature-grid">
          <article><FontAwesomeIcon icon={faBolt} /><h3>Partidas rápidas</h3><p>Encuentra oponentes de tu nivel y juega partidas emocionantes en cualquier momento.</p><Link to={landingLoginPath('/jugar')}>Saber más <span>→</span></Link></article>
          <article><FontAwesomeIcon icon={faUsers} /><h3>Retos con amigos</h3><p>Invita a tus amigos, crea partidas privadas y demuestra quién es el mejor en el tablero.</p><Link to={landingLoginPath('/jugar')}>Saber más <span>→</span></Link></article>
          <article><FontAwesomeIcon icon={faDisplay} /><h3>Bots por nivel</h3><p>Enfréntate a bots inteligentes con diferentes niveles y mejora tus habilidades paso a paso.</p><Link to={landingLoginPath('/jugar/practica')}>Saber más <span>→</span></Link></article>
        </div></div></section>

        <section id="aprende" className="cf-learning cf-dark-section"><div className="cf-shell cf-learning-grid">
          <div className="cf-section-copy"><span>Aprende ajedrez</span><h2>Un camino de aprendizaje diseñado para ti</h2><p>Desde los conceptos básicos hasta las técnicas más avanzadas, mejora tu juego con lecciones interactivas y ejercicios prácticos.</p></div>
          <div className="cf-timeline"><div><strong>1</strong><h3>Fundamentos</h3><p>Aprende las reglas, movimientos y principios básicos del ajedrez.</p></div><div><strong>2</strong><h3>Tácticas</h3><p>Desarrolla tu visión táctica con ejercicios y combinaciones.</p></div><div><strong>3</strong><h3>Estrategia avanzada</h3><p>Domina planes estratégicos y lleva tu juego al siguiente nivel.</p></div></div>
          <aside className="cf-learning-showcase"><div className="cf-study-card"><div className="cf-study-head"><span><FontAwesomeIcon icon={faCrosshairs} /> Reto guiado</span><strong>+15 XP</strong></div><h3>Encuentra la mejor jugada</h3><p>Practica una posición corta y descubre patrones tácticos paso a paso.</p><div className="cf-study-board-wrapper"><div className="cf-board-coord top">{files.map((file) => <span key={file}>{file}</span>)}</div><div className="cf-board-coord left">{ranks.map((rank) => <span key={rank}>{rank}</span>)}</div><div className="cf-study-board" aria-label="Tablero táctico de aprendizaje">{studyPosition.map((piece, index) => <span key={index}>{piece}</span>)}</div><div className="cf-board-coord right">{ranks.map((rank) => <span key={rank}>{rank}</span>)}</div><div className="cf-board-coord bottom">{files.map((file) => <span key={file}>{file}</span>)}</div></div><div className="cf-study-actions"><Link to={landingLoginPath('/entrenar')}><FontAwesomeIcon icon={faCrosshairs} /> Resolver reto</Link><span><FontAwesomeIcon icon={faClock} /> 3 min</span></div><div className="cf-study-stats"><span><FontAwesomeIcon icon={faBook} /><b>12</b> Lecciones</span><span><FontAwesomeIcon icon={faTrophy} /><b>4</b> Niveles</span><span><FontAwesomeIcon icon={faBullseye} /><b>98%</b> Práctico</span></div></div></aside>
        </div></section>

        <section id="torneos" className="cf-tournaments cf-light-section" tabIndex={-1}><div className="cf-shell cf-tournament-grid">
          <div className="cf-section-copy dark"><span>Torneo y ranking</span><h2>Compite y alcanza la cima</h2><p>Participa en torneos básicos, gana premios y sube en el ranking global.</p><Link className="cf-outline-link" to={landingLoginPath('/torneos')}>Ver todos los torneos <span>→</span></Link></div>
          <article className="cf-arena-card"><div className="cf-trophy">🏆</div><h3>Torneo Arena</h3><p><i /> En progreso</p><div className="cf-arena-meta"><span>Jugadores<strong>128</strong></span><span>Premio<strong>1,200</strong></span><span>Tiempo<strong>10+5</strong></span></div><Link to={landingLoginPath('/torneos')}>Unirme al torneo</Link></article>
          <article className="cf-panel"><div className="cf-panel-head"><h3>Ranking Global</h3><Link to="/ranking">Ver todo</Link></div><ol className="cf-ranking">{landingRanking.map((entry) => <li key={`${entry.rank}-${entry.displayName}`}><b>{entry.rank}</b><span>{entry.displayName}</span><em>{entry.rating}</em></li>)}</ol></article>
          <article className="cf-panel"><div className="cf-panel-head"><h3>Próximos Torneos</h3><Link to={landingLoginPath('/torneos')}>Ver calendario</Link></div><div className="cf-events">{upcomingTournaments.map((tournament) => <div key={tournament.name}><FontAwesomeIcon icon={tournament.icon} /><span>{tournament.name}<small>{tournament.date}</small></span><b>{tournament.prize}</b></div>)}</div></article>
        </div></section>

        <section id="ensena" className="cf-academy cf-dark-section"><div className="cf-shell cf-academy-grid"><div className="cf-section-copy"><span>Academia</span><h2>Enseña y forma a la próxima generación</h2><p>Crea tu academia, invita estudiantes, asigna lecciones y sigue su progreso desde un panel intuitivo.</p><Link className="cf-outline-link light" to="/registro">Crear mi academia <span>→</span></Link></div><div className="cf-dashboard"><aside><div className="cf-brand-mini"><BrandLogo wordmarkAlt="" /> <small>Academy</small></div><span className="active">Resumen</span><span>Estudiantes</span><span>Clases</span><span>Lecciones</span><span>Tareas</span><span>Análisis</span></aside><div className="cf-dashboard-main"><h3>Resumen de la academia</h3><div className="cf-metrics"><div>Estudiantes<strong>128</strong></div><div>Clases activas<strong>12</strong></div><div>Lecciones<strong>48</strong></div><div>Tareas<strong>23</strong></div></div><div className="cf-students"><h4>Estudiantes recientes</h4><p><span>Sofía Rodríguez</span><b>1850</b><em>En progreso</em></p><p><span>Diego Morales</span><b>1724</b><em>En progreso</em></p><p><span>Martín López</span><b>1680</b><em>En progreso</em></p><p><span>Valentina Pérez</span><b>1602</b><em>En progreso</em></p></div></div><div className="cf-dashboard-side"><h4>Actividad reciente</h4><div className="cf-thumb-board" /><p>Nueva lección completada</p><Link to="/academias">Ver lección</Link><h4>Progreso promedio</h4><div className="cf-progress"><span /></div><strong>78%</strong></div></div></div></section>

        <section className="cf-final-cta"><div className="cf-shell"><div className="cf-piece-left">♔</div><div className="cf-piece-right">♚</div><h2>¿Listo para tu próxima gran jugada?</h2><p>Únete a ChessFace hoy mismo y forma parte de la comunidad de ajedrez más grande del mundo.</p><Link className="cf-btn cf-btn-primary" to="/registro"><FontAwesomeIcon icon={faUserPlus} /> Regístrate gratis</Link><small>Gratis para siempre&nbsp;&nbsp; • &nbsp;&nbsp;Sin tarjeta de crédito&nbsp;&nbsp; • &nbsp;&nbsp;Acceso total</small></div></section>
      </main>
      <footer className="cf-footer"><div className="cf-shell cf-footer-inner"><a className="cf-brand" href="#home"><BrandLogo /></a><div className="cf-footer-copy"><p>El ajedrez nos conecta. La pasión nos une.</p><a className="cf-legal-link" href="#home">Términos y condiciones</a><small>ChessFace Corporation 2026</small></div></div></footer>
    </div>
  )
}
