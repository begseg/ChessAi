import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { useFeedback } from '../components/FeedbackDialog'
import { authApi, type ProfileDashboard } from '../features/auth/authApi'

/** Dedicated continuation for the legacy "Ver todas" action in Profile.Client.js. */
export function ProfileGamesPage() {
  const feedback = useFeedback()
  const [profile, setProfile] = useState<ProfileDashboard | null>(null)
  useEffect(() => { void authApi.getProfileDashboard().then(setProfile).catch(() => feedback.error('No se pudieron cargar las partidas', 'Actualiza la página o vuelve a iniciar sesión.')) }, [feedback])
  const games = profile?.recentGames ?? []
  return <main className="profile-games-management"><div className="page-container xt-cont-main">
    <header className="profile-games-heading"><Link className="button button-ghost button-small" to="/perfil">← Volver al perfil</Link><span>Perfil ChessFace</span><h1>Partidas completadas</h1><p>Historial de tus partidas finalizadas.</p></header>
    <section className="profile-dashboard-card profile-games-panel section-box"><div className="profile-games-table xt-partidas-history-table-content"><table className="system-table xt-partidas-history-table"><thead><tr><th>ELO</th><th>Oponente</th><th>Resultado</th><th>Marcador</th><th>Movs</th><th>Fecha</th><th>Acciones</th></tr></thead><tbody>{games.length === 0 ? <tr><td colSpan={7}>Sin partidas.</td></tr> : games.map(game => <tr key={game.gameId}><td>{game.ratingAfter ?? '—'}</td><td>{game.opponentName}</td><td className={`profile-result-${game.result.toLowerCase()}`}>{game.result}</td><td>{game.score}</td><td>{game.moveCount}</td><td>{new Date(game.finishedAtUtc).toLocaleDateString('es-PE')}</td><td><Link className="button button-ghost button-small" to={`/jugar/partidas/${game.gameId}`}>Ver</Link></td></tr>)}</tbody></table></div></section>
  </div></main>
}
