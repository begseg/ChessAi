import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter, useLocation } from 'react-router-dom'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { configureStore } from '@reduxjs/toolkit'
import { Provider } from 'react-redux'
import { authReducer } from '../features/auth/authSlice'
import { BattlePage } from './BattlePage'

const feedback = { error: vi.fn(), info: vi.fn(), success: vi.fn(), validation: vi.fn(), confirm: vi.fn() }
const { get, post } = vi.hoisted(() => ({ get: vi.fn(), post: vi.fn() }))
vi.mock('../components/FeedbackDialog', () => ({ useFeedback: () => feedback }))
vi.mock('../infrastructure/http/apiClient', () => ({ apiClient: { get, post } }))

const variants = [
  { code: 'kingofthehill', name: 'Rey de la colina', description: 'Centro.', isActive: true, isRulesComplete: true, supportsChallenges: true, supportsMatchmaking: true, isRated: false },
  { code: 'chess960', name: 'Ajedrez960', description: 'Fischer.', isActive: true, isRulesComplete: true, supportsChallenges: true, supportsMatchmaking: true, isRated: false },
  { code: 'threecheck', name: 'Tres jaques', description: 'Tres.', isActive: true, isRulesComplete: true, supportsChallenges: true, supportsMatchmaking: true, isRated: false },
  { code: 'crazyhouse', name: 'Crazyhouse', description: 'Reservas.', isActive: false, isRulesComplete: false, supportsChallenges: false, supportsMatchmaking: false, isRated: false },
  { code: 'handicap', name: 'Handicap', description: 'FEN.', isActive: true, isRulesComplete: true, supportsChallenges: false, supportsMatchmaking: false, isRated: false },
  { code: 'standard', name: 'Estándar', description: 'Clásico.', isActive: true, isRulesComplete: true, supportsChallenges: true, supportsMatchmaking: true, isRated: false },
  { code: 'blind', name: 'Ajedrez ciego', description: 'Privado.', isActive: true, isRulesComplete: true, supportsChallenges: true, supportsMatchmaking: true, isRated: false },
  { code: 'ghost', name: 'Ajedrez fantasma', description: 'Privado.', isActive: true, isRulesComplete: true, supportsChallenges: true, supportsMatchmaking: true, isRated: false },
]

function LocationProbe() {
  const location = useLocation()
  return <output data-testid="location">{location.pathname}{location.search}</output>
}

function renderBattlePage(initialEntry = '/jugar/batalla') {
  const store = configureStore({
    reducer: { auth: authReducer },
    preloadedState: { auth: { user: { userId: 'player-1', email: 'player@local.test', displayName: 'Jugador', roles: ['Player'] }, accessToken: 'test-token', status: 'authenticated' as const, error: null, preferences: { boardOrientation: 'White' as const, reducedMotion: false } } },
  })
  return render(<Provider store={store}><MemoryRouter initialEntries={[initialEntry]}><BattlePage /><LocationProbe /></MemoryRouter></Provider>)
}

describe('BattlePage', () => {
  afterEach(() => cleanup())
  beforeEach(() => {
    vi.clearAllMocks()
    feedback.confirm.mockResolvedValue(true)
    get.mockImplementation((url: string) => Promise.resolve({ data: url === '/game-variants' ? variants : null }))
  })
  it('loads the legacy quick-game configuration before any game is created', () => {
    renderBattlePage()

    expect(screen.getByRole('dialog', { name: 'Configura tu próxima partida' })).toBeTruthy()
    expect(screen.getByText('Crear juego')).toBeTruthy()
    expect(screen.getByRole('tab', { name: 'Jugar con un amigo' })).toHaveAttribute('aria-selected', 'true')
    expect(screen.getByLabelText('Variante')).toHaveValue('standard')
    expect(screen.getByRole('option', { name: /Rey de la colina/i })).toBeTruthy()
    expect(screen.getByRole('option', { name: /Ajedrez 960/i })).toBeTruthy()
    expect(screen.getByRole('option', { name: /Posición personalizada/i })).toBeTruthy()
    expect(screen.queryByRole('option', { name: /Crazyhouse/i })).toBeNull()
    expect(screen.getByRole('button', { name: '10 + 0' })).toHaveClass('is-selected')
  })

  it('keeps the legacy dialog hierarchy and connects every tab to its visible panel', () => {
    renderBattlePage()

    expect(document.querySelector('[data-template="ChessBattle"]')).toBeTruthy()
    expect(screen.getByText('Partida rápida')).toBeTruthy()
    expect(screen.getByText('Opciones')).toBeTruthy()
    const friendTab = screen.getByRole('tab', { name: 'Jugar con un amigo' })
    expect(friendTab).toHaveAttribute('aria-controls', 'battle-panel-friend')
    expect(screen.getByRole('tabpanel')).toHaveAttribute('id', 'battle-panel-friend')

    fireEvent.click(screen.getByRole('tab', { name: 'Jugar con otro jugador' }))
    expect(screen.getByRole('tabpanel')).toHaveAttribute('id', 'battle-panel-player')
    expect(screen.queryByRole('tabpanel', { name: /Oponente/i })).toBeNull()
  })

  it('changes the visible first-step tab and time control without sending a request', () => {
    renderBattlePage()

    fireEvent.click(screen.getByRole('tab', { name: 'Jugar contra bots' }))
    fireEvent.click(screen.getByRole('button', { name: '3 + 2' }))

    expect(screen.getByText('Oponente bot')).toBeTruthy()
    expect(screen.getByRole('button', { name: '3 + 2' })).toHaveClass('is-selected')
  })

  it('enables every locally complete bot-practice variant and keeps Crazyhouse unavailable', () => {
    renderBattlePage()

    expect(screen.getByRole('option', { name: /Ajedrez ciego/ })).toBeDisabled()
    expect(screen.getByRole('option', { name: /Ajedrez fantasma/ })).toBeDisabled()
    fireEvent.click(screen.getByRole('tab', { name: 'Jugar contra bots' }))
    expect(screen.getByRole('option', { name: 'Rey de la colina' })).not.toBeDisabled()
    expect(screen.getByRole('option', { name: 'Ajedrez 960' })).not.toBeDisabled()
    expect(screen.getByRole('option', { name: '3 Jaques' })).not.toBeDisabled()
    expect(screen.getByRole('option', { name: /Posición personalizada/i })).not.toBeDisabled()
    expect(screen.getByRole('option', { name: /Ajedrez ciego/ })).not.toBeDisabled()
    expect(screen.getByRole('option', { name: /Ajedrez fantasma/ })).not.toBeDisabled()
  })

  it('offers each configured bullet rhythm once', () => {
    renderBattlePage()

    expect(screen.getAllByRole('button', { name: '1 + 1' })).toHaveLength(1)
    expect(screen.getByRole('button', { name: '2 + 1' })).toBeTruthy()
    expect(screen.getByRole('button', { name: '1 + 0' })).toBeTruthy()
  })

  it('groups configured bots by category and reveals only the selected category', async () => {
    get.mockImplementation((url: string) => Promise.resolve({ data: url === '/game-variants' ? variants : url === '/bots' ? [{ id: 'bot-1', name: 'Caballo Curioso', categoryId: 'cat-1', categoryName: 'Principiante', difficulty: 2, rating: 850, description: 'Práctica inicial', imageUrl: '/media/bots/caballo-curioso.webp' }, { id: 'bot-2', name: 'Dragón', categoryId: 'cat-2', categoryName: 'Avanzado', difficulty: 7, rating: 1800 }] : null }))
    renderBattlePage()

    fireEvent.click(screen.getByRole('tab', { name: 'Jugar contra bots' }))
    const category = await screen.findByRole('button', { name: /Principiante/i })
    expect(screen.queryByRole('button', { name: /Caballo Curioso/i })).toBeNull()
    fireEvent.click(category)
    const bot = await screen.findByRole('button', { name: /Caballo Curioso/i })
    fireEvent.click(bot)

    expect(get).toHaveBeenCalledWith('/bots')
    expect(bot).toHaveAttribute('aria-pressed', 'true')
    expect(bot).toHaveClass('legacy-bot-option')
    expect(bot.querySelector('img')).toHaveAttribute('src', '/media/bots/caballo-curioso.webp')
    expect(screen.getByText(/dificultad 2 · Elo 850/)).toBeTruthy()
    expect(screen.getByText('Práctica inicial')).toBeTruthy()
    expect(screen.queryByRole('button', { name: /Dragón/i })).toBeNull()
  })

  it('uses the category artwork when a configured bot has no individual image', async () => {
    get.mockImplementation((url: string) => Promise.resolve({ data: url === '/game-variants' ? variants : url === '/bots' ? [{ id: 'bot-1', name: 'Centinela', categoryId: 'cat-1', categoryName: 'Principiante', categoryImageUrl: '/uploads/bots/categories/2.png', difficulty: 1, rating: 0 }] : null }))
    renderBattlePage()

    fireEvent.click(screen.getByRole('tab', { name: 'Jugar contra bots' }))
    fireEvent.click(await screen.findByRole('button', { name: /Principiante/i }))

    const bot = await screen.findByRole('button', { name: /Centinela/i })
    expect(bot.querySelector('img')).toHaveAttribute('src', '/uploads/bots/categories/2.png')
  })

  it('searches and creates a direct challenge only after the opponent is selected', async () => {
    get.mockImplementation((url: string) => Promise.resolve({ data: url === '/game-variants' ? variants : url === '/game-challenges/players' ? [{ userId: 'player-1', displayName: 'Rival de prueba' }] : null }))
    post.mockResolvedValueOnce({ data: {} })
    renderBattlePage()

    fireEvent.change(screen.getByLabelText('Buscar amigo'), { target: { value: 'Rival' } })
    const opponent = await screen.findByRole('option', { name: /Rival de prueba/i })
    fireEvent.click(opponent)
    fireEvent.change(screen.getByLabelText('Variante'), { target: { value: 'chess960' } })
    fireEvent.click(screen.getByRole('button', { name: 'Aceptar' }))

    await waitFor(() => expect(post).toHaveBeenCalledWith('/game-challenges', { opponentUserId: 'player-1', timeControl: '10+0', variant: 'chess960' }))
    expect(feedback.success).toHaveBeenCalledWith('Desafío enviado', expect.stringContaining('30 minutos'))
  })

  it('sends the custom FEN with a Handicap challenge', async () => {
    get.mockImplementation((url: string) => Promise.resolve({ data: url === '/game-variants' ? variants : url === '/game-challenges/players' ? [{ userId: 'player-1', displayName: 'Rival de prueba' }] : null }))
    post.mockResolvedValueOnce({ data: {} })
    renderBattlePage()

    fireEvent.change(screen.getByLabelText('Buscar amigo'), { target: { value: 'Rival' } })
    fireEvent.click(await screen.findByRole('option', { name: /Rival de prueba/i }))
    fireEvent.change(screen.getByLabelText('Variante'), { target: { value: 'handicap' } })
    fireEvent.change(screen.getByLabelText('Posición inicial FEN'), { target: { value: 'rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1' } })
    fireEvent.click(screen.getByRole('button', { name: 'Aceptar' }))

    await waitFor(() => expect(post).toHaveBeenCalledWith('/game-challenges', { opponentUserId: 'player-1', timeControl: '10+0', variant: 'handicap', initialFen: 'rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1' }))
  })

  it('loads an exact analysis position and returns to the originating analysis', () => {
    const fen = '4k3/8/8/8/8/8/4P3/4K3 b - e3 7 18'
    const entry = `/jugar/batalla?origen=analisis&fen=${encodeURIComponent(fen)}&variante=handicap&varianteOrigen=standard&volverA=${encodeURIComponent('/estudios/analizar?ply=4')}`
    renderBattlePage(entry)

    expect(screen.getByText(/Posición de análisis cargada/)).toBeTruthy()
    expect(screen.getByLabelText('Variante')).toHaveValue('handicap')
    expect(screen.getByLabelText('Variante')).toBeDisabled()
    expect(screen.getByRole('tab', { name: 'Jugar con otro jugador' })).toBeDisabled()
    expect(screen.getByLabelText('Posición inicial FEN')).toHaveValue(fen)
    expect(screen.getByLabelText('Posición inicial FEN')).toHaveAttribute('readonly')
    fireEvent.click(screen.getByRole('button', { name: 'Volver' }))
    expect(screen.getByTestId('location')).toHaveTextContent('/estudios/analizar?ply=4')
  })

  it('creates the direct game challenge with the exact position received from analysis', async () => {
    const fen = '4k3/8/8/8/3pP3/8/8/4K3 b - e3 7 18'
    get.mockImplementation((url: string) => Promise.resolve({ data: url === '/game-variants' ? variants : url === '/game-challenges/players' ? [{ userId: 'player-2', displayName: 'Rival de análisis' }] : null }))
    post.mockResolvedValueOnce({ data: {} })
    renderBattlePage(`/jugar/batalla?origen=analisis&fen=${encodeURIComponent(fen)}&variante=handicap&varianteOrigen=standard&volverA=%2Festudios%2Fanalizar`)

    fireEvent.change(screen.getByLabelText('Buscar amigo'), { target: { value: 'Rival' } })
    fireEvent.click(await screen.findByRole('option', { name: /Rival de análisis/i }))
    fireEvent.click(screen.getByRole('button', { name: 'Aceptar' }))

    await waitFor(() => expect(post).toHaveBeenCalledWith('/game-challenges', { opponentUserId: 'player-2', timeControl: '10+0', variant: 'handicap', initialFen: fen }))
  })

  it('keeps an untouched Handicap board as the legacy standard position and exposes its editor', async () => {
    get.mockImplementation((url: string) => Promise.resolve({ data: url === '/game-variants' ? variants : url === '/game-challenges/players' ? [{ userId: 'player-1', displayName: 'Rival de prueba' }] : null }))
    post.mockResolvedValueOnce({ data: {} })
    renderBattlePage()

    fireEvent.change(screen.getByLabelText('Buscar amigo'), { target: { value: 'Rival' } })
    fireEvent.click(await screen.findByRole('option', { name: /Rival de prueba/i }))
    fireEvent.change(screen.getByLabelText('Variante'), { target: { value: 'handicap' } })
    fireEvent.click(screen.getByRole('button', { name: 'Configurar posición' }))
    expect(screen.getByRole('dialog', { name: 'Configurar Hándicap' })).toBeTruthy()
    expect(screen.getByLabelText('a8: Torre negra')).toBeTruthy()
    fireEvent.click(screen.getByRole('button', { name: 'Aplicar posición' }))
    fireEvent.click(screen.getByRole('button', { name: 'Aceptar' }))

    await waitFor(() => expect(post).toHaveBeenCalledWith('/game-challenges', { opponentUserId: 'player-1', timeControl: '10+0', variant: 'handicap' }))
  })

  it('filters the direct-opponent directory to connected available players without exposing account data', async () => {
    get.mockImplementation((url: string) => Promise.resolve({ data: url === '/game-variants' ? variants : url === '/game-challenges/players' ? [{ userId: 'player-online', displayName: 'Rival conectado', isOnline: true }] : null }))
    renderBattlePage()

    fireEvent.change(screen.getByLabelText('Buscar amigo'), { target: { value: 'Rival' } })
    await screen.findByRole('option', { name: /Rival conectado/i })
    expect(screen.getByText('Conectado')).toBeInTheDocument()

    fireEvent.click(screen.getByRole('checkbox', { name: 'Solo conectados' }))
    await waitFor(() => expect(get).toHaveBeenCalledWith('/game-challenges/players', { params: { search: 'Rival', onlineOnly: true } }))
  })

  it('shows the legacy public challenge lobby and opens a separate creation dialog', async () => {
    get.mockImplementation((url: string) => Promise.resolve({ data: url === '/game-variants' ? variants : url === '/session/rating' ? { rating: 1200, gamesPlayed: 8 } : [] }))
    renderBattlePage()

    fireEvent.click(screen.getByRole('tab', { name: 'Jugar con otro jugador' }))
    expect(await screen.findByRole('heading', { name: 'Mis desafíos' })).toBeTruthy()
    expect(screen.getByRole('heading', { name: 'Desafíos disponibles' })).toBeTruthy()
    expect(screen.queryByRole('button', { name: 'Aceptar' })).toBeNull()
    fireEvent.click(screen.getByRole('button', { name: 'Crear desafío' }))
    expect(screen.getByRole('dialog', { name: 'Crear desafío' })).toBeTruthy()
  })

  it('creates an open challenge with the exact modal fields', async () => {
    get.mockImplementation((url: string) => Promise.resolve({ data: url === '/game-variants' ? variants : url === '/session/rating' ? { rating: 1200, gamesPlayed: 8 } : [] }))
    post.mockResolvedValueOnce({ data: {} })
    renderBattlePage()

    fireEvent.click(screen.getByRole('tab', { name: 'Jugar con otro jugador' }))
    fireEvent.click(await screen.findByRole('button', { name: 'Crear desafío' }))
    fireEvent.change(screen.getByLabelText('Elo mínimo'), { target: { value: '-200' } })
    fireEvent.change(screen.getByLabelText('Elo máximo'), { target: { value: '300' } })
    fireEvent.click(screen.getByRole('button', { name: '3 + 2' }))
    fireEvent.click(screen.getByRole('button', { name: 'Aceptar' }))

    await waitFor(() => expect(post).toHaveBeenCalledWith('/game-challenges/open', { timeControl: '3+2', variant: 'standard', minimumRatingDelta: -200, maximumRatingDelta: 300 }))
  })

  it('lists an incoming invitation in the legacy player lobby and accepts it', async () => {
    const invitation = { id: 'challenge-1', challengerUserId: 'player-2', challengerName: 'Rival', opponentUserId: 'player-1', opponentName: 'Jugador', timeControl: '5+3', variant: 'chess960', status: 'Pending', expiresAtUtc: '2030-01-01T18:00:00Z' }
    get.mockImplementation((url: string) => Promise.resolve({ data: url === '/game-variants' ? variants : url === '/game-challenges/mine' ? [invitation] : null }))
    post.mockResolvedValueOnce({ data: { ...invitation, status: 'Accepted', gameId: 'game-1' } })
    renderBattlePage()

    fireEvent.click(screen.getByRole('tab', { name: 'Jugar con otro jugador' }))
    expect(await screen.findByText('De Rival')).toBeTruthy()
    fireEvent.click(screen.getByRole('button', { name: 'Aceptar' }))

    await waitFor(() => expect(post).toHaveBeenCalledWith('/game-challenges/challenge-1/accept'))
    expect(feedback.success).toHaveBeenCalledWith('Desafío aceptado', expect.stringContaining('partida fue creada'))
  })

  it('filters and cancels its own public challenge from the player lobby', async () => {
    const challenge = { id: 'challenge-2', challengerUserId: 'player-1', challengerName: 'Jugador', opponentUserId: null, opponentName: null, timeControl: '10+0', variant: 'standard', status: 'Pending', expiresAtUtc: '2030-01-01T18:00:00Z', isOpen: true }
    get.mockImplementation((url: string) => Promise.resolve({ data: url === '/game-variants' ? variants : url === '/game-challenges/mine' ? [challenge] : url === '/game-challenges/available' ? [] : null }))
    post.mockResolvedValueOnce({ data: { ...challenge, status: 'Cancelled' } })
    renderBattlePage()

    fireEvent.click(screen.getByRole('tab', { name: 'Jugar con otro jugador' }))
    expect(await screen.findByRole('button', { name: 'Cancelar desafío' })).toBeTruthy()
    fireEvent.change(screen.getByLabelText('Filtrar desafíos por variante'), { target: { value: 'chess960' } })
    expect(screen.queryByRole('button', { name: 'Cancelar desafío' })).toBeNull()
    fireEvent.change(screen.getByLabelText('Filtrar desafíos por variante'), { target: { value: 'standard' } })
    fireEvent.click(await screen.findByRole('button', { name: 'Cancelar desafío' }))

    await waitFor(() => expect(post).toHaveBeenCalledWith('/game-challenges/challenge-2/cancel'))
    expect(feedback.success).toHaveBeenCalledWith('Desafío cancelado', expect.any(String))
  })

  it('keeps an accepted public challenge visible so its creator can enter the game', async () => {
    const accepted = { id: 'challenge-accepted', challengerUserId: 'player-1', challengerName: 'Jugador', opponentUserId: 'player-2', opponentName: 'Rival', timeControl: '10+0', variant: 'standard', status: 'Accepted', gameId: 'game-ready', expiresAtUtc: '2030-01-01T18:00:00Z', isOpen: false }
    get.mockImplementation((url: string) => Promise.resolve({ data: url === '/game-variants' ? variants : url === '/game-challenges/mine' ? [accepted] : url === '/games/mine' ? [{ id: 'game-ready', status: 'Active' }] : url === '/game-challenges/available' ? [] : null }))
    renderBattlePage()

    fireEvent.click(screen.getByRole('tab', { name: 'Jugar con otro jugador' }))
    expect(await screen.findByText('Rival')).toBeTruthy()
    fireEvent.click(screen.getByRole('button', { name: 'Entrar' }))

    expect(screen.getByTestId('location')).toHaveTextContent('/jugar/partidas/game-ready')
  })

  it('removes an accepted challenge when its associated game has already finished', async () => {
    const finished = { id: 'challenge-finished', challengerUserId: 'player-1', challengerName: 'Jugador', opponentUserId: 'player-2', opponentName: 'Servicios Públicos', timeControl: '10+0', variant: 'standard', status: 'Accepted', gameId: 'game-finished', expiresAtUtc: '2030-01-01T18:00:00Z', isOpen: false }
    get.mockImplementation((url: string) => Promise.resolve({ data: url === '/game-variants' ? variants : url === '/game-challenges/mine' ? [finished] : url === '/games/mine' ? [{ id: 'game-finished', status: 'Finished' }] : [] }))
    renderBattlePage()

    fireEvent.click(screen.getByRole('tab', { name: 'Jugar con otro jugador' }))

    expect(await screen.findByText('No tienes desafíos activos.')).toBeTruthy()
    expect(screen.queryByText('Servicios Públicos')).toBeNull()
    expect(screen.queryByRole('button', { name: 'Entrar' })).toBeNull()
  })

  it('opens the created game immediately when the challenge owner receives the acceptance notification', async () => {
    get.mockImplementation((url: string) => Promise.resolve({ data: url === '/game-variants' ? variants : [] }))
    renderBattlePage()
    fireEvent.click(screen.getByRole('tab', { name: 'Jugar con otro jugador' }))

    window.dispatchEvent(new CustomEvent('chess:notification-created', { detail: { type: 'game.challenge_accepted', targetPath: '/jugar/partidas/game-live' } }))

    await waitFor(() => expect(screen.getByTestId('location')).toHaveTextContent('/jugar/partidas/game-live'))
  })

  it('filters available challenges by modality and one rhythm like legacy', async () => {
    const available = [
      { id: 'challenge-rapid', challengerUserId: 'rapid-rival', challengerName: 'Rival Rápida', opponentUserId: null, timeControl: '10+0', variant: 'standard', status: 'Pending', expiresAtUtc: '2030-01-01T18:00:00Z', isOpen: true },
      { id: 'challenge-blitz', challengerUserId: 'blitz-rival', challengerName: 'Rival Blitz', opponentUserId: null, timeControl: '3+2', variant: 'standard', status: 'Pending', expiresAtUtc: '2030-01-01T18:00:00Z', isOpen: true },
    ]
    get.mockImplementation((url: string) => Promise.resolve({ data: url === '/game-variants' ? variants : url === '/game-challenges/available' ? available : [] }))
    renderBattlePage()

    fireEvent.click(screen.getByRole('tab', { name: 'Jugar con otro jugador' }))
    expect(await screen.findByText('Rival Rápida')).toBeTruthy()
    expect(screen.getByText('Rival Blitz')).toBeTruthy()

    fireEvent.change(screen.getByLabelText('Filtrar desafíos por modalidad'), { target: { value: 'Blitz' } })
    expect(screen.queryByText('Rival Rápida')).toBeNull()
    expect(screen.getByText('Rival Blitz')).toBeTruthy()
    fireEvent.change(screen.getByLabelText('Filtrar desafíos por ritmo'), { target: { value: '3+2' } })
    expect(screen.getByText('Rival Blitz')).toBeTruthy()
  })
})
