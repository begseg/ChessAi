import { FontAwesomeIcon } from '@fortawesome/react-fontawesome'
import { faBolt, faClock, faPlus, faRobot, faTrophy, faUsers } from '@fortawesome/free-solid-svg-icons'
import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { useAppSelector } from '../app/hooks'
import { useFeedback } from '../components/FeedbackDialog'
import { apiClient } from '../infrastructure/http/apiClient'
import './LegacyGamePage.css'

type Tournament = { id: string; code: string; name: string; startsAtUtc: string; endsAtUtc: string; type: string; gameMode: string; variant: string; initialSeconds: number; incrementSeconds: number; rounds: number; minimumRating: number; maximumRating: number; minimumPlayers: number; maximumPlayers: number; registeredPlayers: number; status: string }
type GameParticipant = { userId: string; displayName: string; avatarUrl?: string }
type SavedGame = { id: string; whitePlayerId: string; blackPlayerId: string; whitePlayer?: GameParticipant; blackPlayer?: GameParticipant; timeControl: string; status: string; result?: string; terminationReason?: string; createdAtUtc?: string; startedAtUtc?: string; finishedAtUtc?: string; moves: { ply: number }[] }
type Player = { userId: string; displayName: string }
type Challenge = { id: string; challengerUserId: string; challengerName: string; opponentUserId: string; opponentName: string; timeControl: string; variant?: string; status: string; gameId?: string; expiresAtUtc: string }
type MatchmakingTicket = { id: string; timeControl: string; variant?: string; status: string; gameId?: string; createdAtUtc: string; expiresAtUtc: string }
type ArenaLobby = { status: string; gameId?: string; opponentName?: string }
type ArenaTournament = { tournamentId: string; code: string; name: string; gameMode: string; variant: string; initialSeconds: number; incrementSeconds: number; endsAtUtc: string; status: string; score: number; rank: number; activePlayers: number; lobby: ArenaLobby }

const terminationLabels: Record<string, string> = {
  Checkmate: 'Jaque mate', Draw: 'Tablas por reglas', Stalemate: 'Tablas por ahogado', InsufficientMaterial: 'Tablas por material insuficiente', FiftyMoveRule: 'Tablas por regla de 50 movimientos', ThreefoldRepetition: 'Tablas por triple repetición', ThreeCheck: 'Victoria por tres jaques', DrawAgreement: 'Tablas acordadas', KingOfTheHill: 'Rey de la Colina', Timeout: 'Tiempo agotado', Resignation: 'Abandono', Cancelled: 'Partida anulada', AdministrativeResolution: 'Resolución arbitral', AdministrativeForfeit: 'Derrota por sanción', AdministrativeCancellation: 'Anulación arbitral', RuleBased: 'Resultado por reglas',
}

const variantLabel = (variant?: string) => ({ kingofthehill: 'Rey de la Colina', threecheck: 'Tres jaques', chess960: 'Ajedrez960', handicap: 'Handicap', blind: 'Ajedrez ciego', ghost: 'Ajedrez fantasma' }[variant?.toLowerCase() ?? ''] ?? 'Estándar')

// HTTP generics document the expected contract, but they do not validate a response at runtime.
// The lobby must remain usable if a stale deployment or proxy returns an envelope/object instead.
function collectionOrEmpty<T>(value: unknown): T[] {
  return Array.isArray(value) ? value as T[] : []
}

type GamePageView = 'legacy' | 'operations'

function QuickGameIcon() {
  return <svg className="legacy-game-animated-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.55" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
    <g className="legacy-game-speed-lines"><path d="M3 8h4" /><path d="M2 12h5" /><path d="M4 16h3" /></g>
    <g className="legacy-game-knight"><path d="M8 20h9" /><path d="M9 20c.5-2.6 1.4-4.5 3.4-5.9" /><path d="m11.2 14.1-2.8-3.1 1.4-5.4 3.6-2.2 4.4 3.1-.8 3.4 2 2.6-1.7 1.8-3.1-.8" /><path d="M12.7 6.9h.1" /></g>
  </svg>
}

function TournamentIcon() {
  return <svg className="legacy-game-animated-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.55" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
    <g className="legacy-game-trophy"><path d="M6.4 8.6H4.8a2.35 2.35 0 0 1 0-4.7h1.6" /><path d="M17.6 8.6h1.6a2.35 2.35 0 0 0 0-4.7h-1.6" /><path d="M5 21h14" /><path d="M9 21c.4-1.8 1.5-2.7 3-3.1 1.5.4 2.6 1.3 3 3.1" /><path d="M10 15.8h4" /><path d="M17.6 2.9H6.4v5.5a5.6 5.6 0 0 0 11.2 0V2.9Z" /></g>
    <g className="legacy-game-crown"><path d="M9 8.1h6" /><path d="m9.5 8.1.7-3.1 1.8 2 1.8-2 .7 3.1" /><path d="M12 4.1v1.1" /></g>
    <path className="legacy-game-trophy-spark" d="M12 11.5v1.8" /><path className="legacy-game-trophy-spark" d="m10.5 12.6 3-1.2" />
  </svg>
}

export function GamePage({ initialView = 'legacy' }: { initialView?: GamePageView }) {
  const user = useAppSelector(state => state.auth.user)
  const navigate = useNavigate()
  const feedback = useFeedback()
  const [tournaments, setTournaments] = useState<Tournament[]>([])
  const [loading, setLoading] = useState(true)
  const [tournamentSearch, setTournamentSearch] = useState('')
  const [tournamentType, setTournamentType] = useState('')
  const [tournamentDate, setTournamentDate] = useState('')
  const [registering, setRegistering] = useState<string | null>(null)
  const [registered, setRegistered] = useState<string[]>([])
  const [games, setGames] = useState<SavedGame[]>([])
  const [challengeOpen, setChallengeOpen] = useState(false)
  const [players, setPlayers] = useState<Player[]>([])
  const [opponentSearch, setOpponentSearch] = useState('')
  const [challenges, setChallenges] = useState<Challenge[]>([])
  const [opponentId, setOpponentId] = useState('')
  const [challengeTimeControl, setChallengeTimeControl] = useState('10+0')
  const [challengeVariant, setChallengeVariant] = useState('standard')
  const [challenging, setChallenging] = useState(false)
  const [respondingChallengeId, setRespondingChallengeId] = useState<string | null>(null)
  const [challengeClock, setChallengeClock] = useState(() => Date.now())
  const [matchmakingOpen, setMatchmakingOpen] = useState(false)
  const [matchmakingTimeControl, setMatchmakingTimeControl] = useState('10+0')
  const [matchmakingVariant, setMatchmakingVariant] = useState('standard')
  const [matchmaking, setMatchmaking] = useState<MatchmakingTicket | null>(null)
  const [joiningMatchmaking, setJoiningMatchmaking] = useState(false)
  const [arenas, setArenas] = useState<ArenaTournament[]>([])
  const [joiningArena, setJoiningArena] = useState<string | null>(null)
  const [view, setView] = useState<GamePageView>(initialView)
  const gamesRequestVersion = useRef(0)
  const challengesRequestVersion = useRef(0)
  const directoryRequestVersion = useRef(0)
  const matchmakingRequestVersion = useRef(0)

  const visibleTournaments = useMemo(() => tournaments.filter(tournament => {
    const search = tournamentSearch.trim().toLocaleLowerCase('es-PE')
    const matchesSearch = !search || tournament.name.toLocaleLowerCase('es-PE').includes(search) || tournament.code.toLocaleLowerCase('es-PE').includes(search)
    const matchesType = !tournamentType || tournament.type === tournamentType
    const matchesDate = !tournamentDate || tournament.startsAtUtc.slice(0, 10) === tournamentDate
    return matchesSearch && matchesType && matchesDate
  }), [tournamentDate, tournamentSearch, tournamentType, tournaments])

  useEffect(() => {
    apiClient.get<Tournament[]>('/public/tournaments').then(({ data }) => setTournaments(collectionOrEmpty<Tournament>(data))).catch(() => feedback.error('No se pudieron cargar los torneos', 'Intenta actualizar la página en unos momentos.')).finally(() => setLoading(false))
  }, [feedback])

  const loadChallenges = useCallback(async () => {
    if (!user) return
    const requestVersion = ++challengesRequestVersion.current
    const directoryVersion = ++directoryRequestVersion.current
    try {
      const [directory, mine] = await Promise.all([apiClient.get<Player[]>('/game-challenges/players'), apiClient.get<Challenge[]>('/game-challenges/mine')])
      if (requestVersion !== challengesRequestVersion.current) return
      const challenges = collectionOrEmpty<Challenge>(mine.data)
      const players = collectionOrEmpty<Player>(directory.data)
      setChallenges(challenges)
      if (directoryVersion !== directoryRequestVersion.current) return
      setPlayers(players); setOpponentId(current => current || players[0]?.userId || '')
    } catch { if (requestVersion !== challengesRequestVersion.current) return; feedback.error('No se pudieron cargar los desafíos', 'Intenta actualizar la sala de juego.') }
  }, [feedback, user])

  const loadGames = useCallback(async () => {
    if (!user) return
    const requestVersion = ++gamesRequestVersion.current
    try { const { data } = await apiClient.get<SavedGame[]>('/games/mine'); if (requestVersion === gamesRequestVersion.current) setGames(collectionOrEmpty<SavedGame>(data)) }
    catch { if (requestVersion === gamesRequestVersion.current) feedback.error('No se pudieron cargar tus partidas', 'Intenta actualizar la sala de juego.') }
  }, [feedback, user])

  useEffect(() => {
    if (!user) { gamesRequestVersion.current += 1; challengesRequestVersion.current += 1; directoryRequestVersion.current += 1; matchmakingRequestVersion.current += 1; setGames([]); setChallenges([]); setPlayers([]); setMatchmaking(null); setArenas([]); return }
    void loadGames()
    void loadChallenges()
  }, [loadChallenges, loadGames, user])

  const loadArenas = useCallback(async () => {
    if (!user) return
    try { const { data } = await apiClient.get<ArenaTournament[]>('/tournaments/arena/mine'); setArenas(collectionOrEmpty<ArenaTournament>(data)) }
    catch { /* An Arena is optional to the general game lobby. */ }
  }, [user])

  useEffect(() => { void loadArenas() }, [loadArenas])

  useEffect(() => {
    if (!user) return
    const refreshArenaFromNotification = (event: Event) => {
      const notification = (event as CustomEvent<{ type?: string }>).detail
      if (notification?.type === 'tournament.arena_matched') void loadArenas()
    }
    const refreshArenaAfterReconnect = () => void loadArenas()
    window.addEventListener('chess:notification-created', refreshArenaFromNotification)
    window.addEventListener('chess:notifications-reconnected', refreshArenaAfterReconnect)
    return () => {
      window.removeEventListener('chess:notification-created', refreshArenaFromNotification)
      window.removeEventListener('chess:notifications-reconnected', refreshArenaAfterReconnect)
    }
  }, [loadArenas, user])

  useEffect(() => {
    if (!user) return
    const waitingArenaIds = arenas.filter(item => item.lobby.status === 'Waiting').map(item => item.tournamentId)
    if (waitingArenaIds.length === 0) return
    const interval = globalThis.setInterval(() => {
      void Promise.all(waitingArenaIds.map(async tournamentId => {
        try {
          const { data } = await apiClient.post<ArenaLobby>(`/tournaments/arena/${tournamentId}/lobby/heartbeat`)
          setArenas(current => current.map(item => item.tournamentId === tournamentId ? { ...item, lobby: data } : item))
          if (data.status === 'Matched' && data.gameId) navigate(`/jugar/partidas/${data.gameId}`)
        } catch { /* A later manual action or refresh presents the server state. */ }
      }))
    }, 20_000)
    return () => globalThis.clearInterval(interval)
  }, [arenas, navigate, user])

  const enterArena = async (arena: ArenaTournament) => {
    setJoiningArena(arena.tournamentId)
    try {
      const { data } = await apiClient.post<ArenaLobby>(`/tournaments/arena/${arena.tournamentId}/lobby/heartbeat`)
      setArenas(current => current.map(item => item.tournamentId === arena.tournamentId ? { ...item, lobby: data } : item))
      if (data.status === 'Matched' && data.gameId) { feedback.success('Rival encontrado', `Tu partida Arena contra ${data.opponentName ?? 'tu rival'} está lista.`); navigate(`/jugar/partidas/${data.gameId}`) }
      else feedback.success('Esperando rival', 'Tu presencia en el lobby Arena fue confirmada durante 30 segundos.')
    } catch (error) {
      const detail = typeof error === 'object' && error !== null && 'response' in error ? (error as { response?: { data?: { detail?: string } } }).response?.data?.detail : undefined
      feedback.error('No se pudo entrar al Arena', detail ?? 'El torneo pudo haber terminado o tu inscripción ya no está activa.')
    } finally { setJoiningArena(null) }
  }

  const leaveArena = async (arena: ArenaTournament) => {
    setJoiningArena(arena.tournamentId)
    try {
      await apiClient.delete(`/tournaments/arena/${arena.tournamentId}/lobby/me`)
      setArenas(current => current.map(item => item.tournamentId === arena.tournamentId ? { ...item, lobby: { status: 'Idle' } } : item))
      feedback.success('Saliste del lobby Arena', 'Ya no participarás en el emparejamiento continuo.')
    } catch (error) {
      const detail = typeof error === 'object' && error !== null && 'response' in error ? (error as { response?: { data?: { detail?: string } } }).response?.data?.detail : undefined
      feedback.error('No se pudo salir del Arena', detail ?? 'No puedes salir mientras tienes una partida Arena activa.')
    } finally { setJoiningArena(null) }
  }

  useEffect(() => {
    if (!user) return
    const refreshChallenges = (event: Event) => {
      const notification = (event as CustomEvent<{ type?: string }>).detail
      if (notification?.type?.startsWith('game.challenge_')) {
        if (notification.type === 'game.challenge_requested') feedback.info('Nuevo desafío', 'Tienes una invitación pendiente en la sala de juego.')
        void loadChallenges(); void loadGames()
      }
    }
    const refreshAfterReconnect = () => { void loadChallenges(); void loadGames() }
    window.addEventListener('chess:notification-created', refreshChallenges)
    window.addEventListener('chess:notifications-reconnected', refreshAfterReconnect)
    return () => {
      window.removeEventListener('chess:notification-created', refreshChallenges)
      window.removeEventListener('chess:notifications-reconnected', refreshAfterReconnect)
    }
  }, [loadChallenges, loadGames, user])

  useEffect(() => {
    if (!user) return
    const timer = globalThis.setInterval(() => setChallengeClock(Date.now()), 15_000)
    return () => globalThis.clearInterval(timer)
  }, [user])

  useEffect(() => {
    if (!user) return
    let active = true
    const refresh = async () => {
      const requestVersion = ++matchmakingRequestVersion.current
      try {
        const { data } = await apiClient.get<MatchmakingTicket | null>('/game-matchmaking/mine')
        if (!active || requestVersion !== matchmakingRequestVersion.current) return
        setMatchmaking(data)
        if (data?.status === 'Matched' && data.gameId) {
          feedback.success('Rival encontrado', 'La partida está lista para jugar.')
          navigate(`/jugar/partidas/${data.gameId}`)
        }
      } catch { /* The lobby remains usable when the periodic check cannot complete. */ }
    }
    void refresh()
    const refreshMatchmakingFromNotification = (event: Event) => {
      const notification = (event as CustomEvent<{ type?: string }>).detail
      if (notification?.type === 'game.matchmaking_matched') void refresh()
    }
    const refreshMatchmakingAfterReconnect = () => void refresh()
    window.addEventListener('chess:notification-created', refreshMatchmakingFromNotification)
    window.addEventListener('chess:notifications-reconnected', refreshMatchmakingAfterReconnect)
    const timer = globalThis.setInterval(() => { void refresh() }, 3000)
    return () => {
      active = false
      globalThis.clearInterval(timer)
      window.removeEventListener('chess:notification-created', refreshMatchmakingFromNotification)
      window.removeEventListener('chess:notifications-reconnected', refreshMatchmakingAfterReconnect)
    }
  }, [feedback, navigate, user])

  const enroll = async (tournament: Tournament) => {
    if (!user) { navigate('/login', { state: { from: '/jugar' } }); return }
    setRegistering(tournament.id)
    try { const { data } = await apiClient.post<{ registeredPlayers: number }>(`/tournaments/${tournament.id}/registrations/me`); setRegistered(current => current.includes(tournament.id) ? current : [...current, tournament.id]); setTournaments(current => current.map(item => item.id === tournament.id ? { ...item, registeredPlayers: data.registeredPlayers } : item)); feedback.success('Inscripción confirmada', `Tu cupo está reservado. Participantes: ${data.registeredPlayers}/${tournament.maximumPlayers}.`) }
    catch (error) { const detail = typeof error === 'object' && error !== null && 'response' in error ? (error as { response?: { data?: { detail?: string } } }).response?.data?.detail : undefined; feedback.error('No se pudo completar la inscripción', detail ?? 'El torneo ya no está disponible.') }
    finally { setRegistering(null) }
  }
  const withdraw = async (tournament: Tournament) => {
    setRegistering(tournament.id)
    try { const { data } = await apiClient.delete<{ registeredPlayers: number }>(`/tournaments/${tournament.id}/registrations/me`); setRegistered(current => current.filter(id => id !== tournament.id)); setTournaments(current => current.map(item => item.id === tournament.id ? { ...item, registeredPlayers: data.registeredPlayers } : item)); feedback.success('Inscripción retirada', `Tu cupo fue liberado. Participantes: ${data.registeredPlayers}/${tournament.maximumPlayers}.`) }
    catch (error) { const detail = typeof error === 'object' && error !== null && 'response' in error ? (error as { response?: { data?: { detail?: string } } }).response?.data?.detail : undefined; feedback.error('No se pudo retirar la inscripción', detail ?? 'El torneo pudo haber iniciado.') }
    finally { setRegistering(null) }
  }

  const openChallenge = () => { if (!user) { navigate('/login', { state: { from: '/jugar' } }); return }; setView('operations'); setChallengeOpen(value => !value) }
  const searchOpponents = async (value: string) => {
    setOpponentSearch(value)
    if (!user) return
    const requestVersion = ++directoryRequestVersion.current
    try {
      const search = value.trim()
      const { data } = await apiClient.get<Player[]>('/game-challenges/players', search ? { params: { search } } : undefined)
      if (requestVersion !== directoryRequestVersion.current) return
      const players = collectionOrEmpty<Player>(data)
      setPlayers(players)
      setOpponentId(current => players.some(player => player.userId === current) ? current : (players[0]?.userId ?? ''))
    } catch {
      if (requestVersion === directoryRequestVersion.current) feedback.error('No se pudo buscar el oponente', 'Intenta nuevamente al recuperar la conexión.')
    }
  }
  const openMatchmaking = () => { if (!user) { navigate('/login', { state: { from: '/jugar' } }); return }; setView('operations'); setMatchmakingOpen(value => !value) }
  const openBattle = () => {
    if (!user) { navigate('/login', { state: { from: '/jugar/batalla' } }); return }
    navigate('/jugar/batalla')
  }
  const openTournaments = () => {
    navigate('/torneos')
  }
  const joinMatchmaking = async () => {
    setJoiningMatchmaking(true)
    const requestVersion = ++matchmakingRequestVersion.current
    try {
      const { data } = await apiClient.post<MatchmakingTicket>('/game-matchmaking', { timeControl: matchmakingTimeControl, variant: matchmakingVariant })
      if (requestVersion !== matchmakingRequestVersion.current) return
      setMatchmaking(data)
      if (data.status === 'Matched' && data.gameId) { feedback.success('Rival encontrado', 'La partida está lista para jugar.'); navigate(`/jugar/partidas/${data.gameId}`) }
      else feedback.success('Buscando rival', 'Te avisaremos aquí cuando encontremos un jugador con el mismo ritmo.')
    } catch (error) { if (requestVersion !== matchmakingRequestVersion.current) return; const detail = typeof error === 'object' && error !== null && 'response' in error ? (error as { response?: { data?: { detail?: string } } }).response?.data?.detail : undefined; feedback.error('No se pudo iniciar la búsqueda', detail ?? 'Actualiza la sala e inténtalo nuevamente.') }
    finally { setJoiningMatchmaking(false) }
  }
  const cancelMatchmaking = async () => {
    const requestVersion = ++matchmakingRequestVersion.current
    try { const { data } = await apiClient.post<MatchmakingTicket>('/game-matchmaking/cancel'); if (requestVersion !== matchmakingRequestVersion.current) return; setMatchmaking(data); feedback.success('Búsqueda cancelada', 'Ya no aparecerás en la cola de partida rápida.') }
    catch { if (requestVersion !== matchmakingRequestVersion.current) return; feedback.error('No se pudo cancelar la búsqueda', 'La partida pudo haber sido asignada o la solicitud venció.') }
  }
  const createChallenge = async () => {
    if (!opponentId) { feedback.error('Selecciona un oponente', 'Elige un jugador activo para enviar el desafío.'); return }
    setChallenging(true)
    try { await apiClient.post('/game-challenges', { opponentUserId: opponentId, timeControl: challengeTimeControl, variant: challengeVariant }); await loadChallenges(); feedback.success('Desafío enviado', 'El oponente dispone de 30 minutos para aceptar o rechazar.') }
    catch (error) { const detail = typeof error === 'object' && error !== null && 'response' in error ? (error as { response?: { data?: { detail?: string } } }).response?.data?.detail : undefined; feedback.error('No se pudo enviar el desafío', detail ?? 'Verifica el oponente y el ritmo seleccionado.') }
    finally { setChallenging(false) }
  }
  const respondChallenge = async (challenge: Challenge, action: 'accept' | 'decline' | 'cancel') => {
    if (respondingChallengeId) return
    setRespondingChallengeId(challenge.id)
    try { const { data } = await apiClient.post<Challenge>(`/game-challenges/${challenge.id}/${action}`); await loadChallenges(); if (action === 'accept' && data.gameId) { feedback.success('Desafío aceptado', 'La partida fue creada y está lista para jugar.'); navigate(`/jugar/partidas/${data.gameId}`) } else feedback.success(action === 'decline' ? 'Desafío rechazado' : 'Desafío cancelado', 'La otra persona verá el estado actualizado.') }
    catch { feedback.error('No se pudo actualizar el desafío', 'El desafío pudo vencer o ya fue procesado por la otra persona.') }
    finally { setRespondingChallengeId(null) }
  }

  if (view === 'legacy') {
    return <section className="legacy-game-page xt-training-view" data-template="ChessJugar" aria-labelledby="game-portal-title">
      <main className="legacy-game-body xt-body">
        <div className="legacy-game-content xt-cont-body">
          <header className="legacy-game-heading xt-titulo-principal">
            <h1 id="game-portal-title"><span>Domina el tablero</span></h1>
            <p className="xt-subtitle-premium">Elige tu campo de batalla y demuestra tu estrategia</p>
          </header>
          <section className="legacy-game-options-section xt-seccion xt-opciones">
            <div className="xt-cont-sect">
              <div className="legacy-game-options xt-difficulty-selector">
                <button type="button" className="legacy-game-card xt-difficulty-card" aria-describedby="quick-game-description" onClick={openBattle}>
                  <span className="legacy-game-badge xt-card-badge live">Disponible</span>
                  <span className="legacy-game-icon xt-card-icon xt-icon-partida"><QuickGameIcon /></span>
                  <span className="xt-card-title">Partida rápida</span>
                  <span id="quick-game-description" className="xt-card-desc">Enfréntate a rivales de todo el mundo al instante. Elige tu ritmo y pon a prueba tus conocimientos tácticos bajo presión.</span>
                </button>
                <button type="button" className="legacy-game-card xt-difficulty-card" aria-describedby="tournament-description" onClick={openTournaments}>
                  <span className="legacy-game-badge xt-card-badge popular">Destacado</span>
                  <span className="legacy-game-icon xt-card-icon xt-icon-torneo"><TournamentIcon /></span>
                  <span className="xt-card-title">Torneos de élite</span>
                  <span id="tournament-description" className="xt-card-desc">Compite en eventos exclusivos por la gloria y el ranking. Asciende de liga y conviértete en una leyenda de nuestra comunidad.</span>
                </button>
              </div>
            </div>
          </section>
        </div>
      </main>
    </section>
  }

  return <div className="workspace-page game-operations"><div className="page-container">
    <div className="workspace-heading"><span className="eyebrow">Sala de juego</span><h1>Encuentra tu próxima partida</h1><p>Practica, desafía a un jugador o revisa los torneos programados.</p></div>
    <div className="game-lobby-grid"><section className="lobby-main">
      <div className="quick-actions"><button type="button" onClick={openMatchmaking}><FontAwesomeIcon icon={faBolt} /><span><strong>Partida rápida</strong><small>{matchmaking?.status === 'Queued' ? 'Buscando rival…' : user ? 'Encuentra un rival' : 'Inicia sesión para jugar'}</small></span></button><button type="button" onClick={openChallenge}><FontAwesomeIcon icon={faPlus} /><span><strong>Crear desafío</strong><small>{user ? 'Invita a un jugador' : 'Inicia sesión para jugar'}</small></span></button><Link to="/jugar/practica"><FontAwesomeIcon icon={faRobot} /><span><strong>Tablero de práctica</strong><small>Juega una partida local</small></span></Link></div>
      {arenas.length > 0 && <section className="lobby-panel"><h2><FontAwesomeIcon icon={faTrophy} /> Arena en curso</h2><p className="lobby-loading">Puntuación Arena: victoria 2, tablas 1 y derrota 0, más la bonificación de racha configurada. El lobby se renueva automáticamente cada 20 segundos.</p><div className="tournament-list">{arenas.map(arena => <article className="tournament-card" key={arena.tournamentId}><div><span className="tournament-code">{arena.code}</span><h3>{arena.name}</h3><p>{arena.gameMode} · {arena.variant} · {Math.floor(arena.initialSeconds / 60)}+{arena.incrementSeconds}</p><small>Posición #{arena.rank}/{arena.activePlayers} · {arena.score} puntos · {arena.lobby.status === 'Matched' ? `Partida asignada contra ${arena.lobby.opponentName ?? 'un rival'}` : arena.lobby.status === 'Waiting' ? 'Buscando rival en el lobby…' : `Termina ${new Date(arena.endsAtUtc).toLocaleTimeString('es-PE', { timeStyle: 'short' })}`}</small></div><div className="tournament-actions">{arena.lobby.status === 'Matched' && arena.lobby.gameId ? <Link className="button button-green button-small" to={`/jugar/partidas/${arena.lobby.gameId}`}>Abrir partida</Link> : <><button className="button button-green button-small" type="button" disabled={joiningArena === arena.tournamentId} onClick={() => void enterArena(arena)}>{joiningArena === arena.tournamentId ? 'Buscando…' : arena.lobby.status === 'Waiting' ? 'Renovar lobby' : 'Entrar al lobby'}</button>{arena.lobby.status === 'Waiting' && <button className="button button-ghost button-small" type="button" disabled={joiningArena === arena.tournamentId} onClick={() => void leaveArena(arena)}>Salir del lobby</button>}</>}</div></article>)}</div></section>}
      {matchmakingOpen && user && <div className="lobby-panel"><h2>Partida rápida</h2>{matchmaking?.status === 'Queued' ? <><p className="lobby-loading">Buscando rival con ritmo {matchmaking.timeControl} · {variantLabel(matchmaking.variant)}. La búsqueda vence {new Date(matchmaking.expiresAtUtc).toLocaleTimeString('es-PE', { timeStyle: 'short' })}.</p><small>Rango Elo actual: ±{Math.min(400, 100 + Math.floor(Math.max(0, challengeClock - new Date(matchmaking.createdAtUtc).getTime()) / 60_000) * 50)}. Inicia en ±100 y se amplía ±50 por minuto, hasta ±400.</small><button type="button" className="button button-ghost" onClick={() => void cancelMatchmaking()}>Cancelar búsqueda</button></> : <div className="challenge-form"><label>Ritmo<select value={matchmakingTimeControl} onChange={event => setMatchmakingTimeControl(event.target.value)}><option value="3+0">3+0 Blitz</option><option value="5+3">5+3 Blitz</option><option value="10+0">10+0 Rápida</option><option value="15+10">15+10 Rápida</option></select></label><label>Variante<select aria-label="Variante de partida rápida" value={matchmakingVariant} onChange={event => setMatchmakingVariant(event.target.value)}><option value="standard">Estándar</option><option value="kingofthehill">Rey de la Colina</option><option value="threecheck">Tres jaques</option><option value="chess960">Ajedrez960</option><option value="blind">Ajedrez ciego</option><option value="ghost">Ajedrez fantasma</option></select></label><small>Las variantes no estándar no alteran tu Elo estándar.</small><button type="button" className="button button-green" disabled={joiningMatchmaking} onClick={() => void joinMatchmaking()}>{joiningMatchmaking ? 'Buscando…' : 'Buscar rival'}</button></div>}</div>}
      {challengeOpen && user && <div className="lobby-panel"><h2>Desafío directo</h2><p className="lobby-loading">El desafío vence en 30 minutos. El rival será blancas al aceptar.</p><div className="challenge-form"><label className="wide">Buscar oponente<input value={opponentSearch} onChange={event => { void searchOpponents(event.target.value) }} placeholder="Nombre del jugador" autoComplete="off" /></label><label>Oponente<select aria-label="Oponente" value={opponentId} onChange={event => setOpponentId(event.target.value)}>{players.length === 0 ? <option value="">No hay otros jugadores activos</option> : players.map(player => <option key={player.userId} value={player.userId}>{player.displayName}</option>)}</select></label><label>Ritmo<select aria-label="Ritmo del desafío" value={challengeTimeControl} onChange={event => setChallengeTimeControl(event.target.value)}><option value="3+0">3+0 Blitz</option><option value="5+3">5+3 Blitz</option><option value="10+0">10+0 Rápida</option><option value="15+10">15+10 Rápida</option></select></label><label>Variante<select aria-label="Variante del desafío" value={challengeVariant} onChange={event => setChallengeVariant(event.target.value)}><option value="standard">Estándar</option><option value="kingofthehill">Rey de la Colina</option><option value="threecheck">Tres jaques</option><option value="chess960">Ajedrez960</option><option value="blind">Ajedrez ciego</option><option value="ghost">Ajedrez fantasma</option></select></label><small>Las variantes no estándar no puntúan Elo estándar.</small><button type="button" className="button button-green" disabled={challenging || players.length === 0} onClick={() => void createChallenge()}>{challenging ? 'Enviando…' : 'Enviar desafío'}</button></div></div>}
      {user && <div className="lobby-panel"><h2>Desafíos</h2>{challenges.length === 0 ? <p className="lobby-loading">No tienes desafíos recientes.</p> : <div className="tournament-list">{challenges.map(challenge => {
        const expired = challenge.status === 'Pending' && new Date(challenge.expiresAtUtc).getTime() <= challengeClock
        const status = expired ? 'Vencido' : challenge.status
        const responding = respondingChallengeId === challenge.id
        return <article className="tournament-card" key={challenge.id}><div><span className="tournament-code">{status}</span><h3>{challenge.challengerUserId === user.userId ? `A ${challenge.opponentName}` : `De ${challenge.challengerName}`}</h3><p>{challenge.timeControl} · {variantLabel(challenge.variant)} · vence {new Date(challenge.expiresAtUtc).toLocaleString('es-PE')}</p>{expired && <small>Este desafío venció y ya no admite acciones.</small>}</div><div className="tournament-actions">{!expired && challenge.status === 'Pending' && challenge.opponentUserId === user.userId && <><button type="button" className="button button-green button-small" disabled={responding} onClick={() => void respondChallenge(challenge, 'accept')}>{responding ? 'Procesando…' : 'Aceptar'}</button><button type="button" className="button button-ghost button-small" disabled={responding} onClick={() => void respondChallenge(challenge, 'decline')}>Rechazar</button></>}{!expired && challenge.status === 'Pending' && challenge.challengerUserId === user.userId && <button type="button" className="button button-ghost button-small" disabled={responding} onClick={() => void respondChallenge(challenge, 'cancel')}>{responding ? 'Procesando…' : 'Cancelar'}</button>}{challenge.status === 'Accepted' && challenge.gameId && <Link className="button button-ghost button-small" to={`/jugar/partidas/${challenge.gameId}`}>Abrir partida</Link>}</div></article>
      })}</div>}</div>}
      {user && <div className="lobby-panel"><h2>Mis partidas guardadas</h2>{games.length === 0 ? <p className="lobby-loading">Todavía no tienes partidas guardadas.</p> : <div className="tournament-list">{games.map(game => {
        const white = game.whitePlayer?.displayName ?? (game.whitePlayerId ? `Jugador ${game.whitePlayerId.slice(0, 8)}` : 'Blancas')
        const black = game.blackPlayer?.displayName ?? (game.blackPlayerId ? `Jugador ${game.blackPlayerId.slice(0, 8)}` : 'Negras')
        const termination = game.terminationReason ? terminationLabels[game.terminationReason] ?? 'Cierre registrado' : null
        const activityAt = game.finishedAtUtc ?? game.startedAtUtc ?? game.createdAtUtc
        const activityLabel = activityAt && !Number.isNaN(Date.parse(activityAt)) ? new Date(activityAt).toLocaleString('es-PE', { dateStyle: 'medium', timeStyle: 'short' }) : null
        const activityPrefix = game.finishedAtUtc ? 'Finalizada' : game.startedAtUtc ? 'Iniciada' : 'Creada'
        return <article className="tournament-card" key={game.id}><div><span className="tournament-code">{game.status}</span><h3>{white} vs. {black}</h3><p>{game.timeControl} · {game.moves.length} jugadas</p><small>{game.result ? `Resultado: ${game.result}${termination ? ` · ${termination}` : ''}` : 'Partida en curso'}{activityLabel ? <> · {activityPrefix}: <time dateTime={activityAt}>{activityLabel}</time></> : null}</small></div><Link className="button button-ghost button-small" to={`/jugar/partidas/${game.id}`}>Ver replay</Link></article>
      })}</div>}</div>}
      <div id="game-tournaments" className="lobby-panel"><h2><FontAwesomeIcon icon={faTrophy} /> Torneos públicos</h2><p className="lobby-loading">Calendario de eventos públicos. Los torneos privados no se muestran en esta sala.</p><div className="challenge-form"><label className="wide">Buscar torneo<input aria-label="Buscar torneo" value={tournamentSearch} onChange={event => setTournamentSearch(event.target.value)} placeholder="Nombre o código" /></label><label>Tipo<select aria-label="Tipo de torneo" value={tournamentType} onChange={event => setTournamentType(event.target.value)}><option value="">Todos</option>{[...new Set(tournaments.map(item => item.type))].sort().map(type => <option key={type} value={type}>{type}</option>)}</select></label><label>Fecha<input aria-label="Fecha del torneo" type="date" value={tournamentDate} onChange={event => setTournamentDate(event.target.value)} /></label><button type="button" className="button button-ghost" onClick={() => { setTournamentSearch(''); setTournamentType(''); setTournamentDate('') }}>Limpiar</button></div>{loading ? <p className="lobby-loading">Cargando torneos…</p> : tournaments.length === 0 ? <div className="empty-state compact"><FontAwesomeIcon icon={faClock} /><h3>Aún no hay torneos disponibles</h3><p>El administrador puede programarlos desde Backoffice → Torneos.</p><Link className="button button-green" to="/jugar/practica">Abrir tablero</Link></div> : visibleTournaments.length === 0 ? <p className="lobby-loading">No hay torneos que coincidan con el calendario o los filtros.</p> : <div className="tournament-list">{visibleTournaments.map(tournament => <article className="tournament-card" key={tournament.id}><div><span className="tournament-code">{tournament.status === 'Running' ? 'En curso' : tournament.code}</span><h3>{tournament.name}</h3><p>{tournament.type} · {tournament.gameMode} · {tournament.variant} · {Math.floor(tournament.initialSeconds / 60)}+{tournament.incrementSeconds}</p><small>{tournament.status === 'Running' ? 'En curso' : `Inicia ${new Date(tournament.startsAtUtc).toLocaleString('es-PE', { dateStyle: 'medium', timeStyle: 'short' })}`} · {tournament.rounds} rondas</small></div><div className="tournament-actions"><span><FontAwesomeIcon icon={faUsers} /> {tournament.registeredPlayers}/{tournament.maximumPlayers}</span><Link className="button button-ghost button-small" to={`/torneos/${tournament.id}`}>Ver detalle</Link>{registered.includes(tournament.id) ? <button className="button button-ghost button-small" type="button" disabled={registering === tournament.id} onClick={() => { void withdraw(tournament) }}>{registering === tournament.id ? 'Retirando…' : 'Retirar inscripción'}</button> : <button className="button button-green button-small" type="button" disabled={registering === tournament.id || tournament.registeredPlayers >= tournament.maximumPlayers || tournament.status !== 'Scheduled'} onClick={() => { void enroll(tournament) }}>{tournament.status !== 'Scheduled' ? 'En curso' : registering === tournament.id ? 'Inscribiendo…' : 'Inscribirme'}</button>}</div></article>)}</div>}</div>
    </section><aside className="lobby-aside"><h2>Tu actividad</h2><div className="stat-row"><span>Blitz</span><strong>—</strong></div><div className="stat-row"><span>Rápida</span><strong>—</strong></div><div className="stat-row"><span>Clásica</span><strong>—</strong></div></aside></div>
  </div></div>
}
