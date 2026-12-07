import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { useNavigate, useSearchParams } from 'react-router-dom'
import { useAppSelector } from '../app/hooks'
import { useFeedback } from '../components/FeedbackDialog'
import { apiClient } from '../infrastructure/http/apiClient'
import { playChessBoardSound, prepareChessBoardSound } from '../features/chess/chessBoardSound'
import { readAnalysisPlaySetup } from '../features/chess/analysisPlay'
import './BattlePage.css'

type BattleTab = 'friend' | 'player' | 'bot'
type Bot = { id: string; name: string; description?: string; categoryId: string; categoryName: string; categoryImageUrl?: string; difficulty: number; rating: number; imageUrl?: string }
type BotCategory = { id: string; name: string; imageUrl?: string; count: number }
type Player = { userId: string; displayName: string; isOnline?: boolean }
type PersonalRating = { rating: number; gamesPlayed: number }
type Challenge = { id: string; challengerUserId: string; challengerName: string; opponentUserId?: string | null; opponentName?: string | null; timeControl: string; variant?: string; status: string; gameId?: string; expiresAtUtc: string; minimumRating?: number | null; maximumRating?: number | null; isOpen?: boolean }
type PlayerGame = { id: string; status: string }
type GameVariant = { code: string; name: string; description: string; isActive: boolean; isRulesComplete: boolean; supportsChallenges: boolean; supportsMatchmaking: boolean; isRated: boolean }

// Legacy exposes this exact family in its "Crear juego" selector.  The API
// remains authoritative for what can actually be created locally.
const legacyVariantOrder = ['kingofthehill', 'chess960', 'threecheck', 'crazyhouse', 'handicap', 'standard', 'blind', 'ghost']
const botPracticeVariants = new Set(['standard', 'kingofthehill', 'chess960', 'threecheck', 'handicap', 'blind', 'ghost'])
const incompleteVisualVariants = new Set(['crazyhouse'])
const visualPracticeVariants = new Set(['blind', 'ghost'])
const variantLabels: Record<string, string> = {
  kingofthehill: 'Rey de la colina',
  chess960: 'Ajedrez 960',
  threecheck: '3 Jaques',
  crazyhouse: 'Crazyhouse',
  handicap: 'Posición personalizada / Hándicap',
  standard: 'Estándar',
  blind: 'Ajedrez ciego',
  ghost: 'Ajedrez fantasma',
}

const fallbackVariants: GameVariant[] = [
  { code: 'kingofthehill', name: 'Rey de la colina', description: 'Gana quien lleva su rey al centro.', isActive: true, isRulesComplete: true, supportsChallenges: true, supportsMatchmaking: true, isRated: false },
  { code: 'chess960', name: 'Ajedrez960', description: 'Posición Fischer Random y enroque Chess960.', isActive: true, isRulesComplete: true, supportsChallenges: true, supportsMatchmaking: true, isRated: false },
  { code: 'threecheck', name: 'Tres jaques', description: 'Gana quien da tres jaques.', isActive: true, isRulesComplete: true, supportsChallenges: true, supportsMatchmaking: true, isRated: false },
  { code: 'handicap', name: 'Handicap', description: 'Partida desde una posición FEN personalizada.', isActive: true, isRulesComplete: true, supportsChallenges: true, supportsMatchmaking: false, isRated: false },
  { code: 'standard', name: 'Estándar', description: 'Ajedrez clásico.', isActive: true, isRulesComplete: true, supportsChallenges: true, supportsMatchmaking: true, isRated: false },
  { code: 'blind', name: 'Ajedrez ciego', description: 'Práctica visual sin piezas visibles; juega mediante coordenadas y notación.', isActive: true, isRulesComplete: true, supportsChallenges: false, supportsMatchmaking: false, isRated: false },
  { code: 'ghost', name: 'Ajedrez fantasma', description: 'Práctica visual con piezas translúcidas para lectura fantasma.', isActive: true, isRulesComplete: true, supportsChallenges: false, supportsMatchmaking: false, isRated: false },
]

const standardInitialFen = 'rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1'
type HandicapPiece = '' | 'K' | 'Q' | 'R' | 'B' | 'N' | 'P' | 'k' | 'q' | 'r' | 'b' | 'n' | 'p'
type HandicapPosition = { squares: HandicapPiece[][]; sideToMove: 'w' | 'b'; castling: string }
const handicapPieces: ReadonlyArray<{ value: HandicapPiece; label: string; symbol: string }> = [
  { value: '', label: 'Vaciar casilla', symbol: '×' },
  { value: 'K', label: 'Rey blanco', symbol: '♔' }, { value: 'Q', label: 'Dama blanca', symbol: '♕' }, { value: 'R', label: 'Torre blanca', symbol: '♖' }, { value: 'B', label: 'Alfil blanco', symbol: '♗' }, { value: 'N', label: 'Caballo blanco', symbol: '♘' }, { value: 'P', label: 'Peón blanco', symbol: '♙' },
  { value: 'k', label: 'Rey negro', symbol: '♚' }, { value: 'q', label: 'Dama negra', symbol: '♛' }, { value: 'r', label: 'Torre negra', symbol: '♜' }, { value: 'b', label: 'Alfil negro', symbol: '♝' }, { value: 'n', label: 'Caballo negro', symbol: '♞' }, { value: 'p', label: 'Peón negro', symbol: '♟' },
]

function parseHandicapFen(fen: string): HandicapPosition | null {
  const [placement, sideToMove = 'w', castling = '-'] = fen.trim().split(/\s+/)
  const ranks = placement?.split('/')
  if (ranks?.length !== 8 || (sideToMove !== 'w' && sideToMove !== 'b')) return null
  const squares: HandicapPiece[][] = []
  for (const rank of ranks) {
    const values: HandicapPiece[] = []
    for (const value of rank) {
      if (/^[1-8]$/.test(value)) values.push(...Array<HandicapPiece>(Number(value)).fill(''))
      else if ('KQRBNPkqrbnp'.includes(value)) values.push(value as HandicapPiece)
      else return null
    }
    if (values.length !== 8) return null
    squares.push(values)
  }
  return { squares, sideToMove, castling: /^[KQkq]+$/.test(castling) ? castling : '-' }
}

function serialiseHandicapFen(position: HandicapPosition) {
  const placement = position.squares.map((rank) => {
    let text = ''; let empty = 0
    for (const piece of rank) {
      if (!piece) { empty++; continue }
      if (empty) { text += empty; empty = 0 }
      text += piece
    }
    return `${text}${empty || ''}`
  }).join('/')
  return `${placement} ${position.sideToMove} ${position.castling || '-'} - 0 1`
}

function validateHandicapPosition(position: HandicapPosition) {
  const pieces = position.squares.flat()
  if (pieces.filter((piece) => piece === 'K').length !== 1) return 'La posición debe tener exactamente un rey blanco.'
  if (pieces.filter((piece) => piece === 'k').length !== 1) return 'La posición debe tener exactamente un rey negro.'
  return null
}

function collectionOrEmpty<T>(value: unknown): T[] {
  return Array.isArray(value) ? value as T[] : []
}

function apiDetail(error: unknown) {
  return typeof error === 'object' && error !== null && 'response' in error
    ? (error as { response?: { data?: { detail?: string } } }).response?.data?.detail
    : undefined
}

const timeGroups = [
  { label: 'Rápida', values: ['10 + 0', '15 + 10', '30 + 0'] },
  { label: 'Blitz', values: ['3 + 0', '3 + 2', '5 + 0', '5 + 5'] },
  { label: 'Bala', values: ['1 + 1', '2 + 1', '1 + 0'] },
]

function normalizeTimeControl(value: string) {
  return value.replaceAll(' ', '')
}

function timeControlMode(value: string) {
  const normalized = normalizeTimeControl(value)
  return timeGroups.find((group) => group.values.some((rhythm) => normalizeTimeControl(rhythm) === normalized))?.label ?? ''
}

/**
 * First screen reached by the legacy ChessJugar quick-play card. It is a
 * configuration dialog, not an automatic queue join: no game is created on
 * route entry and no request is sent until a valid game flow is selected.
 */
export function BattlePage() {
  const user = useAppSelector((state) => state.auth.user)
  const navigate = useNavigate()
  const [searchParams] = useSearchParams()
  const analysisSetup = useMemo(() => readAnalysisPlaySetup(searchParams), [searchParams])
  const feedback = useFeedback()
  const [tab, setTab] = useState<BattleTab>('friend')
  const [timeControl, setTimeControl] = useState('10 + 0')
  const [variants, setVariants] = useState<GameVariant[]>(fallbackVariants)
  const [variant, setVariant] = useState<string>(analysisSetup?.gameVariant ?? 'standard')
  const [initialFen, setInitialFen] = useState(analysisSetup?.isCustomPosition ? analysisSetup.fen : '')
  const [handicapEditorOpen, setHandicapEditorOpen] = useState(false)
  const [handicapPosition, setHandicapPosition] = useState<HandicapPosition>(() => parseHandicapFen(standardInitialFen)!)
  const [handicapSelectedPiece, setHandicapSelectedPiece] = useState<HandicapPiece>('')
  const [friendQuery, setFriendQuery] = useState('')
  const [onlineOnly, setOnlineOnly] = useState(false)
  const [players, setPlayers] = useState<Player[]>([])
  const [selectedOpponentId, setSelectedOpponentId] = useState<string | null>(null)
  const [playersState, setPlayersState] = useState<'idle' | 'loading' | 'error'>('idle')
  const [blockingPlayer, setBlockingPlayer] = useState(false)
  const [personalRating, setPersonalRating] = useState<PersonalRating>({ rating: 1500, gamesPlayed: 0 })
  const [challenges, setChallenges] = useState<Challenge[]>([])
  const [availableChallenges, setAvailableChallenges] = useState<Challenge[]>([])
  const [challengesState, setChallengesState] = useState<'idle' | 'loading' | 'error'>('idle')
  const [challengeVariantFilter, setChallengeVariantFilter] = useState('')
  const [challengeModeFilter, setChallengeModeFilter] = useState('')
  const [challengeRhythmFilter, setChallengeRhythmFilter] = useState('')
  const [challengeCreateOpen, setChallengeCreateOpen] = useState(false)
  const [challengeCreateVariant, setChallengeCreateVariant] = useState('standard')
  const [challengeCreateTimeControl, setChallengeCreateTimeControl] = useState('10 + 0')
  const [challengeCreateMinimumDelta, setChallengeCreateMinimumDelta] = useState('0')
  const [challengeCreateMaximumDelta, setChallengeCreateMaximumDelta] = useState('0')
  const [respondingChallengeId, setRespondingChallengeId] = useState<string | null>(null)
  const [submitting, setSubmitting] = useState(false)
  const [bots, setBots] = useState<Bot[]>([])
  const [selectedCategoryId, setSelectedCategoryId] = useState<string | null>(null)
  const [selectedBotId, setSelectedBotId] = useState<string | null>(null)
  const [botsState, setBotsState] = useState<'idle' | 'loading' | 'error'>('idle')
  const directoryRequestVersion = useRef(0)
  const challengeRequestVersion = useRef(0)

  const loadChallenges = useCallback(async () => {
    const requestVersion = ++challengeRequestVersion.current
    setChallengesState('loading')
    try {
      const [{ data: mine }, { data: available }, { data: games }] = await Promise.all([
        apiClient.get<Challenge[]>('/game-challenges/mine'),
        apiClient.get<Challenge[]>('/game-challenges/available'),
        apiClient.get<PlayerGame[]>('/games/mine'),
      ])
      if (requestVersion !== challengeRequestVersion.current) return
      const activeGameIds = new Set(collectionOrEmpty<PlayerGame>(games)
        .filter((game) => game.status === 'Active')
        .map((game) => game.id))
      setChallenges(collectionOrEmpty<Challenge>(mine).filter((challenge) =>
        challenge.status !== 'Accepted' || Boolean(challenge.gameId && activeGameIds.has(challenge.gameId))))
      setAvailableChallenges(collectionOrEmpty<Challenge>(available))
      setChallengesState('idle')
    } catch {
      if (requestVersion === challengeRequestVersion.current) setChallengesState('error')
    }
  }, [])

  useEffect(() => {
    let current = true
    apiClient.get<GameVariant[]>('/game-variants').then(({ data }) => {
      if (!current || !Array.isArray(data) || data.length === 0) return
      setVariants(data.filter((item) => item.isActive).slice().sort((left, right) => {
        const leftIndex = legacyVariantOrder.indexOf(left.code)
        const rightIndex = legacyVariantOrder.indexOf(right.code)
        return (leftIndex === -1 ? Number.MAX_SAFE_INTEGER : leftIndex) - (rightIndex === -1 ? Number.MAX_SAFE_INTEGER : rightIndex)
      }))
    }).catch(() => {
      // Keep the legacy-shaped fallback list visible if the public catalog is temporarily unavailable.
    })
    return () => { current = false }
  }, [])

  useEffect(() => {
    const current = variants.find((item) => item.code === variant)
    if (!current) {
      setVariant('standard')
      return
    }
    const available = !incompleteVisualVariants.has(current.code) && (!visualPracticeVariants.has(current.code) || tab === 'bot') && current.isRulesComplete && (tab === 'bot' ? botPracticeVariants.has(current.code) : current.code === 'handicap' ? tab === 'friend' : tab === 'friend' ? current.supportsChallenges : current.supportsMatchmaking)
    if (!available) setVariant('standard')
  }, [tab, variant, variants])

  useEffect(() => {
    if (tab !== 'bot') return
    let current = true
    setBotsState('loading')
    apiClient.get<Bot[]>('/bots').then(({ data }) => {
      if (!current) return
      setBots(Array.isArray(data) ? data : [])
      setBotsState('idle')
    }).catch(() => {
      if (current) setBotsState('error')
    })
    return () => { current = false }
  }, [tab])

  useEffect(() => {
    if (tab !== 'player') return
    let current = true
    apiClient.get<PersonalRating>('/session/rating').then(({ data }) => {
      if (current && Number.isFinite(data?.rating)) setPersonalRating({ rating: data.rating, gamesPlayed: data.gamesPlayed ?? 0 })
    }).catch(() => {
      // The local initial Elo is shown when the rating service is temporarily unavailable.
    })
    return () => { current = false }
  }, [tab])

  useEffect(() => {
    const requestVersion = ++directoryRequestVersion.current
    if (tab !== 'friend') {
      setPlayers([])
      setSelectedOpponentId(null)
      setPlayersState('idle')
      return
    }
    const search = friendQuery.trim()
    if (search.length < 2) {
      setPlayers([])
      setSelectedOpponentId(null)
      setPlayersState('idle')
      return
    }
    setPlayersState('loading')
    const timer = globalThis.setTimeout(() => {
      apiClient.get<Player[]>('/game-challenges/players', { params: { search, onlineOnly } }).then(({ data }) => {
        if (requestVersion !== directoryRequestVersion.current) return
        const available = collectionOrEmpty<Player>(data)
        setPlayers(available)
        setSelectedOpponentId(current => available.some(player => player.userId === current) ? current : null)
        setPlayersState('idle')
      }).catch(() => {
        if (requestVersion === directoryRequestVersion.current) {
          setPlayers([])
          setSelectedOpponentId(null)
          setPlayersState('error')
        }
      })
    }, 250)
    return () => globalThis.clearTimeout(timer)
  }, [friendQuery, onlineOnly, tab])

  useEffect(() => {
    if (tab !== 'player') return
    void loadChallenges()
    const refresh = (event: Event) => {
      const notification = (event as CustomEvent<{ type?: string; targetPath?: string | null }>).detail
      const type = notification?.type
      if (type === 'game.challenge_accepted' && notification.targetPath?.startsWith('/jugar/partidas/')) {
        prepareChessBoardSound()
        playChessBoardSound('modal-accept')
        navigate(notification.targetPath)
        return
      }
      if (!type || type.startsWith('game.challenge_')) void loadChallenges()
    }
    window.addEventListener('chess:notification-created', refresh)
    window.addEventListener('chess:notifications-reconnected', refresh)
    const timer = globalThis.setInterval(() => { void loadChallenges() }, 15_000)
    return () => {
      globalThis.clearInterval(timer)
      window.removeEventListener('chess:notification-created', refresh)
      window.removeEventListener('chess:notifications-reconnected', refresh)
    }
  }, [loadChallenges, navigate, tab])

  const selectedBot = bots.find((bot) => bot.id === selectedBotId)
  const selectedVariant = variants.find((item) => item.code === variant) ?? variants.find((item) => item.code === 'standard') ?? fallbackVariants[5]
  const isVariantAvailableForTab = (item: GameVariant) => !incompleteVisualVariants.has(item.code) && (!visualPracticeVariants.has(item.code) || tab === 'bot') && item.isRulesComplete && (tab === 'bot' ? botPracticeVariants.has(item.code) : item.code === 'handicap' ? tab === 'friend' : item.supportsChallenges)
  const variantAvailability = (item: GameVariant) => {
    if (incompleteVisualVariants.has(item.code)) return 'No disponible: faltan reservas, drops, FEN con pockets y reglas del servidor.'
    if (visualPracticeVariants.has(item.code) && tab !== 'bot') return 'Disponible únicamente para práctica local o contra bot; no se comparte como partida entre jugadores.'
    if (!item.isRulesComplete) return 'Aún no disponible en la implementación local.'
    if (item.code === 'handicap') return tab === 'bot' ? 'Configura una posición inicial opcional para practicar contra el bot.' : tab === 'friend' ? 'Define una posición FEN válida; tu rival la recibirá en el desafío.' : 'La posición personalizada se crea mediante desafío directo.'
    if (tab === 'bot' && !botPracticeVariants.has(item.code)) return 'Esta variante requiere reglas adicionales que todavía no están disponibles para práctica contra bot.'
    if (tab === 'friend' && !item.supportsChallenges) return 'No está disponible para desafíos directos.'
    if (tab === 'player' && !item.supportsChallenges) return 'No está disponible para desafíos públicos.'
    return item.isRated ? 'Partida con rating.' : 'Disponible para esta modalidad.'
  }
  const categories = Array.from(bots.reduce((items, bot) => {
    const category = items.get(bot.categoryId) ?? { id: bot.categoryId, name: bot.categoryName, imageUrl: bot.categoryImageUrl, count: 0 }
    category.count += 1
    items.set(bot.categoryId, category)
    return items
  }, new Map<string, BotCategory>()).values())
  const selectedCategory = categories.find((category) => category.id === selectedCategoryId)
  const categoryBots = selectedCategoryId ? bots.filter((bot) => bot.categoryId === selectedCategoryId) : []
  const selectBattleTab = (nextTab: BattleTab) => {
    if (analysisSetup?.isCustomPosition && nextTab === 'player') return
    setTab(nextTab)
    // Legacy resets the transient opponent/bot choice when the user changes
    // the creation mode.  A bot from a previous visit must never leak into a
    // direct challenge, nor an opponent into a bot practice.
    setSelectedOpponentId(null)
    setSelectedCategoryId(null)
    setSelectedBotId(null)
  }
  const challengeMatchesSelection = useCallback((challenge: Challenge) => {
    const matchesVariant = !challengeVariantFilter || challenge.variant === challengeVariantFilter
    const matchesMode = !challengeModeFilter || timeControlMode(challenge.timeControl) === challengeModeFilter
    const matchesRhythm = !challengeRhythmFilter || normalizeTimeControl(challenge.timeControl) === challengeRhythmFilter
    return matchesVariant && matchesMode && matchesRhythm
  }, [challengeModeFilter, challengeRhythmFilter, challengeVariantFilter])

  const myChallenges = useMemo(() => challenges.filter((challenge) => challenge.challengerUserId === user?.userId
    && challengeMatchesSelection(challenge)
    && ((challenge.status === 'Pending' && challenge.isOpen) || (challenge.status === 'Accepted' && Boolean(challenge.gameId)))), [challengeMatchesSelection, challenges, user?.userId])
  const directChallenges = useMemo(() => challenges.filter((challenge) => !challenge.isOpen && challenge.status === 'Pending'), [challenges])
  const visibleAvailableChallenges = useMemo(() => availableChallenges.filter((challenge) => challenge.status === 'Pending' && challengeMatchesSelection(challenge)), [availableChallenges, challengeMatchesSelection])

  const changeChallengeModeFilter = (mode: string) => {
    setChallengeModeFilter(mode)
    setChallengeRhythmFilter('')
  }

  const clearChallengeFilters = () => {
    setChallengeVariantFilter('')
    setChallengeModeFilter('')
    setChallengeRhythmFilter('')
  }

  const createOpenChallenge = async () => {
    const minimum = Number(challengeCreateMinimumDelta)
    const maximum = Number(challengeCreateMaximumDelta)
    setSubmitting(true)
    try {
      await apiClient.post('/game-challenges/open', {
        timeControl: normalizeTimeControl(challengeCreateTimeControl),
        variant: challengeCreateVariant,
        minimumRatingDelta: minimum,
        maximumRatingDelta: maximum,
      })
      setChallengeCreateOpen(false)
      await loadChallenges()
      feedback.success('Desafío creado', 'Tu desafío ya aparece en la lista y otros jugadores compatibles pueden aceptarlo.')
    } catch (error) {
      feedback.error('No se pudo crear el desafío', apiDetail(error) ?? 'Revisa el rango Elo, la variante y el ritmo seleccionado.')
    } finally { setSubmitting(false) }
  }

  const accept = async () => {
    prepareChessBoardSound()
    if (tab === 'friend' && !selectedOpponentId) {
      feedback.error('Selecciona un oponente', 'Busca y selecciona un amigo antes de crear la partida.')
      return
    }
    if (tab === 'bot') {
      if (!selectedBot) {
        feedback.error('Selecciona un bot', 'Elige uno de los bots activos antes de iniciar la práctica.')
        return
      }
      playChessBoardSound('modal-accept')
      const params = new URLSearchParams({ bot: selectedBot.id, ritmo: timeControl.replaceAll(' ', ''), nueva: '1', variante: variant })
      if (variant === 'handicap' && initialFen.trim()) params.set('fen', initialFen.trim())
      if (variant === 'chess960') params.set('960', String(Math.floor(Math.random() * 960)))
      navigate(`/jugar/practica?${params.toString()}`)
      return
    }
    setSubmitting(true)
    try {
      const normalizedTimeControl = timeControl.replaceAll(' ', '')
      if (tab === 'friend') {
        const normalizedFen = initialFen.trim()
        const request = { opponentUserId: selectedOpponentId, timeControl: normalizedTimeControl, variant, ...(variant === 'handicap' && normalizedFen ? { initialFen: normalizedFen } : {}) }
        await apiClient.post('/game-challenges', request)
        playChessBoardSound('modal-accept')
        feedback.success('Desafío enviado', 'El oponente dispone de 30 minutos para aceptar. La partida se abrirá al confirmarse.')
        navigate('/jugar')
        return
      }
      return
    } catch (error) {
      feedback.error(tab === 'friend' ? 'No se pudo enviar el desafío' : 'No se pudo iniciar la búsqueda', apiDetail(error) ?? 'Verifica la conexión, el oponente y el ritmo seleccionado.')
    } finally {
      setSubmitting(false)
    }
  }

  const returnToGameLobby = () => {
    prepareChessBoardSound()
    playChessBoardSound('modal-cancel')
    navigate(analysisSetup?.returnTo ?? '/jugar')
  }

  const openHandicapEditor = () => {
    setHandicapPosition(parseHandicapFen(initialFen) ?? parseHandicapFen(standardInitialFen)!)
    setHandicapSelectedPiece('')
    setHandicapEditorOpen(true)
  }

  const updateHandicapSquare = (rank: number, file: number) => {
    setHandicapPosition((current) => ({ ...current, squares: current.squares.map((row, rowIndex) => row.map((piece, fileIndex) => rowIndex === rank && fileIndex === file ? handicapSelectedPiece : piece)) }))
  }

  const saveHandicapEditor = () => {
    const error = validateHandicapPosition(handicapPosition)
    if (error) { feedback.validation('Posición inválida', error); return }
    const fen = serialiseHandicapFen(handicapPosition)
    setInitialFen(fen === standardInitialFen ? '' : fen)
    setHandicapEditorOpen(false)
  }

  const blockSelectedPlayer = async () => {
    if (!selectedOpponentId || blockingPlayer) return
    setBlockingPlayer(true)
    try {
      await apiClient.post(`/session/challenge-blocks/${encodeURIComponent(selectedOpponentId)}`)
      setPlayers((current) => current.filter((player) => player.userId !== selectedOpponentId))
      setSelectedOpponentId(null)
      feedback.success('Jugador bloqueado', 'Ya no aparecerá en tu búsqueda ni podrá enviarte desafíos directos.')
    } catch (error) {
      feedback.error('No se pudo bloquear al jugador', apiDetail(error) ?? 'Inténtalo nuevamente.')
    } finally {
      setBlockingPlayer(false)
    }
  }

  const respondChallenge = async (challenge: Challenge, action: 'accept' | 'decline' | 'cancel') => {
    prepareChessBoardSound()
    setRespondingChallengeId(challenge.id)
    try {
      const { data } = await apiClient.post<Challenge>(`/game-challenges/${challenge.id}/${action}`)
      playChessBoardSound(action === 'accept' ? 'modal-accept' : 'modal-cancel')
      if (action === 'accept' && data.gameId) {
        feedback.success('Desafío aceptado', 'La partida fue creada y está lista para jugar.')
        navigate(`/jugar/partidas/${data.gameId}`)
        return
      }
      await loadChallenges()
      feedback.success(action === 'decline' ? 'Desafío rechazado' : 'Desafío cancelado', 'La otra persona verá el estado actualizado.')
    } catch (error) {
      feedback.error('No se pudo actualizar el desafío', apiDetail(error) ?? 'El desafío pudo vencer o ya fue procesado por la otra persona.')
    } finally {
      setRespondingChallengeId(null)
    }
  }

  const filterRhythms = challengeModeFilter ? (timeGroups.find((group) => group.label === challengeModeFilter)?.values ?? []) : []
  const eloText = (value?: number | null, fallback = '∞') => value == null ? fallback : String(value)

  return <main className="legacy-battle-page xt-cont-main" data-template="ChessBattle" aria-labelledby="battle-dialog-title">
    <div className="legacy-battle-canvas" aria-hidden="true">
      <span className="legacy-battle-orb legacy-battle-orb-left" />
      <span className="legacy-battle-orb legacy-battle-orb-bottom" />
      <div className="legacy-battle-board"><span /><span /><span /><span /><span /><span /><span /><span /></div>
      <div className="legacy-battle-sidepanel"><i /><i /><i /><i /></div>
      <div className="legacy-battle-chat"><i /><i /></div>
    </div>
    <section className="legacy-create-game" role="dialog" aria-modal="true" aria-labelledby="battle-dialog-title">
      <header className="legacy-create-titlebar">Crear juego</header>
      <div className="legacy-create-game-body">
        <section className="legacy-quick-match-header" aria-labelledby="battle-dialog-title">
          <div>
            <span className="legacy-quick-match-eyebrow">Partida rápida</span>
            <h1 id="battle-dialog-title">Configura tu próxima partida</h1>
            <p>Elige rival, variante y ritmo para comenzar con el tablero listo.</p>
          </div>
          <div className="legacy-quick-match-badge" aria-hidden="true"><span>Opciones</span><strong>Listas</strong></div>
        </section>
        {analysisSetup && <p className="legacy-analysis-play-origin" role="status"><strong>Posición de análisis cargada.</strong> {analysisSetup.isCustomPosition ? 'Se jugará como Hándicap para conservar exactamente piezas, turno, enroques y captura al paso.' : `Variante ${analysisSetup.gameVariant} preparada desde su posición inicial.`}</p>}
        <div className={`legacy-create-game-grid${tab === 'player' ? ' is-player-lobby' : ''}`}>
          <section className="legacy-create-left" aria-label="Selección de oponente">
            <div className="legacy-battle-tabs" role="tablist" aria-label="Modo de juego">
              <button id="battle-tab-friend" role="tab" aria-controls="battle-panel-friend" aria-selected={tab === 'friend'} type="button" onClick={() => selectBattleTab('friend')}>Jugar con un amigo</button>
              <button id="battle-tab-player" role="tab" aria-controls="battle-panel-player" aria-selected={tab === 'player'} type="button" disabled={Boolean(analysisSetup?.isCustomPosition)} title={analysisSetup?.isCustomPosition ? 'Las posiciones de análisis requieren un desafío directo o una práctica contra bot.' : undefined} onClick={() => selectBattleTab('player')}>Jugar con otro jugador</button>
              <button id="battle-tab-bot" role="tab" aria-controls="battle-panel-bot" aria-selected={tab === 'bot'} type="button" onClick={() => selectBattleTab('bot')}>Jugar contra bots</button>
            </div>
            {tab === 'friend' && <div id="battle-panel-friend" role="tabpanel" aria-labelledby="battle-tab-friend" className="legacy-battle-group"><h2>Oponente</h2><input aria-label="Buscar amigo" value={friendQuery} onChange={(event) => setFriendQuery(event.target.value)} placeholder="Buscar..." autoComplete="off" />
              <label className="legacy-battle-help"><input type="checkbox" checked={onlineOnly} onChange={(event) => setOnlineOnly(event.target.checked)} /> Solo conectados</label>
              {friendQuery.trim().length > 0 && friendQuery.trim().length < 2 && <small className="legacy-battle-help">Escribe al menos 2 caracteres para buscar.</small>}
              {playersState === 'loading' && <small className="legacy-battle-help">Buscando jugadores…</small>}
              {playersState === 'error' && <small className="legacy-battle-help is-error">No se pudo buscar. Corrige el texto o inténtalo de nuevo.</small>}
              {playersState === 'idle' && friendQuery.trim().length >= 2 && players.length === 0 && <small className="legacy-battle-help">No se encontró un jugador disponible.</small>}
              {players.length > 0 && <div className="legacy-player-list" role="listbox" aria-label="Resultados de jugadores">{players.map((player) => <button key={player.userId} type="button" role="option" aria-selected={selectedOpponentId === player.userId} onClick={() => setSelectedOpponentId(player.userId)}><span aria-hidden="true">♟</span><span><strong>{player.displayName}</strong><small>{player.isOnline ? 'Conectado' : 'Disponible'}</small></span></button>)}</div>}
              {selectedOpponentId && <button type="button" className="legacy-inline-action" disabled={blockingPlayer} onClick={() => { void blockSelectedPlayer() }}>{blockingPlayer ? 'Bloqueando…' : 'Bloquear jugador'}</button>}
            </div>}
            {tab === 'player' && <div id="battle-panel-player" role="tabpanel" aria-labelledby="battle-tab-player" className="legacy-challenge-lobby">
              <div className="legacy-challenge-filters">
                <label>Variante<select aria-label="Filtrar desafíos por variante" value={challengeVariantFilter} onChange={(event) => setChallengeVariantFilter(event.target.value)}><option value="">Todas</option>{variants.filter((item) => item.supportsChallenges && item.code !== 'handicap').map((item) => <option key={item.code} value={item.code}>{variantLabels[item.code] ?? item.name}</option>)}</select></label>
                <label>Modalidad<select aria-label="Filtrar desafíos por modalidad" value={challengeModeFilter} onChange={(event) => changeChallengeModeFilter(event.target.value)}><option value="">Todas</option>{timeGroups.map((group) => <option key={group.label} value={group.label}>{group.label}</option>)}</select></label>
                <label>Ritmo<select aria-label="Filtrar desafíos por ritmo" value={challengeRhythmFilter} onChange={(event) => setChallengeRhythmFilter(event.target.value)} disabled={!challengeModeFilter}><option value="">{challengeModeFilter ? 'Todos' : 'Selecciona una modalidad'}</option>{filterRhythms.map((value) => <option key={value} value={normalizeTimeControl(value)}>{value}</option>)}</select></label>
                <button type="button" className="legacy-challenge-icon-button is-primary" aria-label="Buscar desafíos" onClick={() => void loadChallenges()}>⌕</button>
                <button type="button" className="legacy-challenge-icon-button" aria-label="Limpiar filtros" onClick={clearChallengeFilters}>↻</button>
              </div>
              <div className="legacy-challenge-current-elo">Mi Elo: Rápida: {personalRating.rating} · Blitz: {personalRating.rating} · Bala: {personalRating.rating} · Clásica: {personalRating.rating}</div>
              <button type="button" className="legacy-challenge-create-button" onClick={() => setChallengeCreateOpen(true)}>Crear desafío</button>
              {challengesState === 'error' && <p className="legacy-challenge-message is-error">No se pudieron cargar los desafíos. Inténtalo nuevamente.</p>}
              <section className="legacy-challenge-table-section" aria-labelledby="my-challenges-title"><h2 id="my-challenges-title">Mis desafíos</h2><div className="legacy-challenge-table-wrap"><table><thead><tr><th>Jugador</th><th>Elo mínimo</th><th>Elo máximo</th><th>Variante</th><th>Modalidad</th><th>Ritmo</th><th aria-label="Acciones" /></tr></thead><tbody>{myChallenges.length === 0 ? <tr><td colSpan={7}>No tienes desafíos activos.</td></tr> : myChallenges.map((challenge) => <tr key={challenge.id}><td>{challenge.opponentName ?? 'Esperando rival'}</td><td>{eloText(challenge.minimumRating)}</td><td>{eloText(challenge.maximumRating)}</td><td>{variantLabels[challenge.variant ?? 'standard'] ?? challenge.variant}</td><td>{timeControlMode(challenge.timeControl)}</td><td>{challenge.timeControl}</td><td>{challenge.status === 'Accepted' && challenge.gameId ? <button type="button" onClick={() => navigate(`/jugar/partidas/${challenge.gameId}`)}>Entrar</button> : <button type="button" disabled={respondingChallengeId === challenge.id} onClick={() => void respondChallenge(challenge, 'cancel')}>Cancelar desafío</button>}</td></tr>)}</tbody></table></div></section>
              <section className="legacy-challenge-table-section" aria-labelledby="available-challenges-title"><h2 id="available-challenges-title">Desafíos disponibles</h2><div className="legacy-challenge-table-wrap"><table><thead><tr><th>Jugador</th><th>Elo mínimo</th><th>Elo máximo</th><th>Variante</th><th>Modalidad</th><th>Ritmo</th><th aria-label="Acciones" /></tr></thead><tbody>{challengesState === 'loading' ? <tr><td colSpan={7}>Cargando desafíos…</td></tr> : visibleAvailableChallenges.length === 0 ? <tr><td colSpan={7}>No hay desafíos disponibles.</td></tr> : visibleAvailableChallenges.map((challenge) => <tr key={challenge.id}><td>{challenge.challengerName}</td><td>{eloText(challenge.minimumRating)}</td><td>{eloText(challenge.maximumRating)}</td><td>{variantLabels[challenge.variant ?? 'standard'] ?? challenge.variant}</td><td>{timeControlMode(challenge.timeControl)}</td><td>{challenge.timeControl}</td><td><button type="button" disabled={respondingChallengeId === challenge.id} onClick={() => void respondChallenge(challenge, 'accept')}>Jugar</button></td></tr>)}</tbody></table></div></section>
              {directChallenges.length > 0 && <section className="legacy-challenge-panel" aria-labelledby="direct-challenges-title"><div className="legacy-challenge-panel-heading"><h2 id="direct-challenges-title">Invitaciones directas</h2></div><div className="legacy-challenge-list">{directChallenges.map((challenge) => { const incoming = challenge.opponentUserId === user?.userId; const rival = incoming ? challenge.challengerName : challenge.opponentName; return <article key={challenge.id}><div><strong>{incoming ? `De ${rival}` : `Para ${rival}`}</strong><span>{variantLabels[challenge.variant ?? 'standard'] ?? challenge.variant} · {challenge.timeControl}</span></div><div className="legacy-challenge-actions">{incoming ? <><button type="button" onClick={() => void respondChallenge(challenge, 'accept')}>Aceptar</button><button type="button" onClick={() => void respondChallenge(challenge, 'decline')}>Rechazar</button></> : <button type="button" onClick={() => void respondChallenge(challenge, 'cancel')}>Cancelar</button>}</div></article> })}</div></section>}
            </div>}
            {tab === 'bot' && <section id="battle-panel-bot" role="tabpanel" aria-labelledby="battle-tab-bot" className="legacy-bot-picker" aria-label="Seleccionar bot">
              <div className="legacy-bot-picker-heading"><strong>Oponente bot</strong><span>Elige un bot activo para una partida de práctica.</span></div>
              {botsState === 'loading' && <p className="legacy-bot-picker-message">Cargando bots configurados…</p>}
              {botsState === 'error' && <p className="legacy-bot-picker-message is-error">No se pudieron cargar los bots. Vuelve a abrir esta pestaña.</p>}
              {botsState === 'idle' && bots.length === 0 && <p className="legacy-bot-picker-message">No hay bots activos configurados.</p>}
              {!selectedCategory && <div className="legacy-bot-list legacy-bot-categories">{categories.map((category) => <button key={category.id} type="button" className="legacy-bot-category" onClick={() => { setSelectedCategoryId(category.id); setSelectedBotId(null) }}>
                <span className="legacy-bot-category-avatar" aria-hidden="true">{category.imageUrl ? <img src={category.imageUrl} alt="" /> : '♟'}</span><span><strong>{category.name}</strong><small>Seleccionar categoría</small></span><b>{category.count} {category.count === 1 ? 'bot' : 'bots'}</b>
              </button>)}</div>}
              {selectedCategory && <div className="legacy-bot-list legacy-bot-category-detail">
                <div className="legacy-bot-category-back"><button type="button" onClick={() => { setSelectedCategoryId(null); setSelectedBotId(null) }}>← Categorías</button><strong>{selectedCategory.name}</strong><span>{selectedCategory.count} {selectedCategory.count === 1 ? 'bot activo' : 'bots activos'}</span></div>
                {categoryBots.map((bot) => <button key={bot.id} type="button" className="legacy-bot-option" aria-pressed={selectedBotId === bot.id} onClick={() => setSelectedBotId(bot.id)}>
                  <span className="legacy-bot-avatar" aria-hidden="true">{bot.imageUrl || bot.categoryImageUrl ? <img src={bot.imageUrl ?? bot.categoryImageUrl} alt="" /> : '♞'}</span><span><strong>{bot.name}</strong><small>dificultad {bot.difficulty} · Elo {bot.rating || '—'}</small>{bot.description && <em>{bot.description}</em>}</span>
                </button>)}
              </div>}
            </section>}
          </section>
          {tab !== 'player' && <aside className="legacy-create-right">
            <label className="legacy-battle-group"><span>Variante</span><select aria-label="Variante" value={variant} disabled={Boolean(analysisSetup?.isCustomPosition)} onChange={(event) => setVariant(event.target.value)}>{variants.map((item) => <option key={item.code} value={item.code} disabled={!isVariantAvailableForTab(item)}>{variantLabels[item.code] ?? item.name}{isVariantAvailableForTab(item) ? '' : ' — no disponible'}</option>)}</select>{variant === 'handicap' && (tab === 'friend' || tab === 'bot') && <><button type="button" className="legacy-handicap-configure" disabled={Boolean(analysisSetup?.isCustomPosition)} onClick={openHandicapEditor}>Configurar posición</button><textarea aria-label="Posición inicial FEN" value={initialFen} readOnly={Boolean(analysisSetup?.isCustomPosition)} onChange={(event) => setInitialFen(event.target.value)} maxLength={200} rows={3} placeholder="Posición estándar (sin cambios) o FEN personalizado" /><small className="legacy-variant-help">{analysisSetup?.isCustomPosition ? 'Posición protegida por el análisis de origen. Regresa al análisis para modificarla.' : 'Usa el tablero para editar la posición. Si no haces cambios, Handicap inicia desde la posición estándar; el servidor valida cualquier FEN personalizado.'}</small></>}<small className={`legacy-variant-help${isVariantAvailableForTab(selectedVariant) ? '' : ' is-warning'}`}>{selectedVariant.description} {variantAvailability(selectedVariant)}</small></label>
            <section className="legacy-battle-group legacy-time-controls"><h2>Modalidad</h2>{timeGroups.map((group) => <div key={group.label}><span>{group.label}</span><div>{group.values.map((value, index) => <button key={`${group.label}-${value}-${index}`} type="button" className={timeControl === value ? 'is-selected' : ''} onClick={() => setTimeControl(value)}>{value}</button>)}</div></div>)}</section>
            <section className="legacy-battle-group legacy-color-summary" aria-label="Color de la partida"><h2>Color</h2><p>Jugarás con blancas; una revancha invierte los colores.</p></section>
          </aside>}
        </div>
      </div>
      <footer><button type="button" disabled={submitting} onClick={returnToGameLobby}>Volver</button>{tab !== 'player' && <button type="button" className="legacy-create-accept" disabled={submitting} onClick={() => { void accept() }}>{submitting ? 'Procesando…' : 'Aceptar'}</button>}</footer>
    </section>
    {challengeCreateOpen && <div className="legacy-challenge-dialog-overlay" role="dialog" aria-modal="true" aria-labelledby="create-challenge-title">
      <section className="legacy-challenge-dialog">
        <header><h2 id="create-challenge-title">Crear desafío</h2></header>
        <div className="legacy-challenge-dialog-body">
          <div className="legacy-challenge-current-elo">Mi Elo: Rápida: {personalRating.rating}</div>
          <div className="legacy-challenge-rating-fields">
            <label>Elo mínimo<select value={challengeCreateMinimumDelta} onChange={(event) => setChallengeCreateMinimumDelta(event.target.value)}><option value="-400">-400</option><option value="-300">-300</option><option value="-200">-200</option><option value="-100">-100</option><option value="0">∞</option></select></label>
            <label>Elo máximo<select value={challengeCreateMaximumDelta} onChange={(event) => setChallengeCreateMaximumDelta(event.target.value)}><option value="0">∞</option><option value="100">+100</option><option value="200">+200</option><option value="300">+300</option><option value="400">+400</option></select></label>
          </div>
          <label className="legacy-challenge-variant-field">Variante<select value={challengeCreateVariant} onChange={(event) => setChallengeCreateVariant(event.target.value)}>{variants.filter((item) => item.supportsChallenges && item.code !== 'handicap').map((item) => <option key={item.code} value={item.code}>{variantLabels[item.code] ?? item.name}</option>)}</select></label>
          <fieldset className="legacy-challenge-mode-field"><legend>Modalidad</legend><div className="legacy-challenge-mode-groups">{timeGroups.map((group) => <section key={group.label}><strong>{group.label}</strong>{group.values.map((value) => <button key={value} type="button" className={challengeCreateTimeControl === value ? 'is-selected' : ''} onClick={() => setChallengeCreateTimeControl(value)}>{value}</button>)}</section>)}</div></fieldset>
        </div>
        <footer><button type="button" disabled={submitting} onClick={() => setChallengeCreateOpen(false)}>Cancelar</button><button type="button" className="legacy-create-accept" disabled={submitting} onClick={() => void createOpenChallenge()}>{submitting ? 'Creando…' : 'Aceptar'}</button></footer>
      </section>
    </div>}
    {handicapEditorOpen && <div className="legacy-handicap-overlay" role="dialog" aria-modal="true" aria-labelledby="handicap-editor-title">
      <section className="legacy-handicap-dialog">
        <header><div><span>Posición personalizada</span><h2 id="handicap-editor-title">Configurar Hándicap</h2></div><button type="button" aria-label="Cerrar configuración de posición" onClick={() => setHandicapEditorOpen(false)}>×</button></header>
        <div className="legacy-handicap-dialog-body">
          <div className="legacy-handicap-board" aria-label="Tablero para configurar posición">{handicapPosition.squares.map((rank, rankIndex) => rank.map((piece, fileIndex) => <button key={`${rankIndex}-${fileIndex}`} type="button" aria-label={`${'abcdefgh'[fileIndex]}${8 - rankIndex}: ${handicapPieces.find((item) => item.value === piece)?.label ?? 'Vacía'}`} onClick={() => updateHandicapSquare(rankIndex, fileIndex)}>{piece ? handicapPieces.find((item) => item.value === piece)?.symbol : ''}</button>))}</div>
          <div className="legacy-handicap-tools"><strong>Pieza a colocar</strong><div className="legacy-handicap-palette">{handicapPieces.map((piece) => <button key={piece.label} type="button" aria-pressed={handicapSelectedPiece === piece.value} aria-label={piece.label} onClick={() => setHandicapSelectedPiece(piece.value)}>{piece.symbol}</button>)}</div><label>Turno<select aria-label="Turno inicial Handicap" value={handicapPosition.sideToMove} onChange={(event) => setHandicapPosition((current) => ({ ...current, sideToMove: event.target.value as 'w' | 'b' }))}><option value="w">Blancas</option><option value="b">Negras</option></select></label><label>Enroque<input aria-label="Enroque Handicap" value={handicapPosition.castling === '-' ? '' : handicapPosition.castling} onChange={(event) => setHandicapPosition((current) => ({ ...current, castling: event.target.value.replace(/[^KQkq]/g, '') || '-' }))} placeholder="KQkq" maxLength={4} /></label><button type="button" className="legacy-inline-action" onClick={() => { setHandicapPosition(parseHandicapFen(standardInitialFen)!); setHandicapSelectedPiece('') }}>Restablecer posición estándar</button></div>
        </div>
        <footer><button type="button" onClick={() => setHandicapEditorOpen(false)}>Cancelar</button><button type="button" className="legacy-create-accept" onClick={saveHandicapEditor}>Aplicar posición</button></footer>
      </section>
    </div>}
  </main>
}
