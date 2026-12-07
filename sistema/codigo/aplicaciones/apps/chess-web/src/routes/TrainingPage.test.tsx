import { configureStore } from '@reduxjs/toolkit'
import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { Provider } from 'react-redux'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { authReducer } from '../features/auth/authSlice'
import { TrainingPage } from './TrainingPage'

const { connection, feedback, get, post } = vi.hoisted(() => ({
  connection: {
    state: 'Disconnected',
    on: vi.fn(),
    off: vi.fn(),
    onreconnected: vi.fn(),
    invoke: vi.fn().mockResolvedValue(undefined),
    start: vi.fn().mockResolvedValue(undefined),
    stop: vi.fn().mockResolvedValue(undefined),
  },
  feedback: { success: vi.fn(), error: vi.fn(), info: vi.fn() },
  get: vi.fn(),
  post: vi.fn(),
}))

vi.mock('@microsoft/signalr', () => ({
  HubConnectionBuilder: class {
    withUrl() { return this }
    withAutomaticReconnect() { return this }
    configureLogging() { return this }
    build() { return connection }
  },
  LogLevel: { Warning: 2 },
}))
vi.mock('../components/FeedbackDialog', () => ({ useFeedback: () => feedback }))
vi.mock('../features/chess/ClassroomChessBoard', () => ({ ClassroomChessBoard: ({ title, showSidePanel, displayOrientation, playerColor, controllableColors, whitePlayerName, blackPlayerName }: { title: string; showSidePanel?: boolean; displayOrientation?: string; playerColor?: string; controllableColors?: string[]; whitePlayerName?: string; blackPlayerName?: string }) => <output data-testid="exercise-board" data-side-panel={String(showSidePanel)} data-orientation={displayOrientation} data-player-color={playerColor} data-controllable-colors={controllableColors?.join(',')} data-white-player={whitePlayerName} data-black-player={blackPlayerName}>{title}</output> }))
vi.mock('../infrastructure/http/apiClient', () => ({ apiClient: { get, post }, requestErrorDetail: vi.fn() }))

const battle = {
  id: 'battle-current', challengerUserId: 'player-1', opponentUserId: 'player-2', difficulty: 'Normal', origin: 'Friend', status: 'Pending',
  durationMinutes: 3, targetExercises: 5, maximumErrors: 3, endsAtUtc: null, winnerUserId: null,
  challengerCorrectAnswers: 0, opponentCorrectAnswers: 0, challengerErrors: 0, opponentErrors: 0, puzzles: [],
}

function renderTraining(initialEntry = '/') {
  const store = configureStore({
    reducer: { auth: authReducer },
    preloadedState: { auth: { user: { userId: 'player-1', email: 'player@local.test', displayName: 'Jugador', roles: ['Player'] }, accessToken: 'test-token', status: 'authenticated' as const, error: null, preferences: { boardOrientation: 'White' as const, reducedMotion: false } } },
  })
  return render(<Provider store={store}><MemoryRouter initialEntries={[initialEntry]}><Routes><Route path="/entrenar/battle-rush/:battleId" element={<TrainingPage />} /><Route path="*" element={<TrainingPage />} /></Routes></MemoryRouter></Provider>)
}

async function openTrainingMode(name: 'Ejercicios' | 'Rush' | 'Battle Rush') {
  if (name === 'Ejercicios') {
    const originalGet = get.getMockImplementation()
    get.mockImplementation((path: string) => {
      if (path.startsWith('/training/puzzles/difficulty-counts')) return Promise.resolve({ data: [{ difficulty: 'Easy', count: 1 }, { difficulty: 'Normal', count: 2 }, { difficulty: 'Hard', count: 1 }] })
      const legacyCatalogPath = path
        .replace('?difficulty=Normal', '')
        .replace('&difficulty=Normal', '')
      return originalGet ? originalGet(legacyCatalogPath) : Promise.resolve({ data: [] })
    })
  }
  fireEvent.click(screen.getByRole('button', { name: new RegExp(`^${name}\\b`) }))
  if (name === 'Ejercicios') {
    const start = await screen.findByRole('button', { name: /Comenzar ejercicios/i })
    await waitFor(() => expect(start).toBeEnabled())
    fireEvent.click(start)
    await screen.findByRole('heading', { name: 'Ejercicios disponibles' })
  }
  if (name === 'Rush') await screen.findByRole('heading', { name: /Configuración Rush/i })
  if (name === 'Battle Rush') {
    fireEvent.click(await screen.findByRole('button', { name: /Ver mis retos/i }))
    await screen.findByRole('heading', { name: /^Battle Rush$/i })
  }
}

afterEach(() => {
  connection.state = 'Disconnected'
  connection.on.mockClear(); connection.off.mockClear(); connection.onreconnected.mockClear(); connection.invoke.mockClear(); connection.start.mockClear(); connection.stop.mockClear()
  feedback.success.mockClear(); feedback.error.mockClear(); feedback.info.mockClear(); get.mockReset(); post.mockReset()
})

describe('TrainingPage Battle Rush', () => {
  it('muestra primero el hub legacy y conserva los enlaces de herramientas', () => {
    get.mockResolvedValue({ data: [] })
    renderTraining()

    expect(screen.getByRole('heading', { name: 'Domina tu ajedrez' })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: /Análisis/i }).getAttribute('href')).toContain('/estudios/analizar?')
    expect(screen.getByRole('link', { name: /Análisis/i }).getAttribute('href')).toContain('source=training')
    expect(screen.getByRole('link', { name: /Estudio/i })).toHaveAttribute('href', '/estudios')
    expect(screen.queryByRole('button', { name: /Comenzar entrenamiento/i })).toBeNull()
    expect(screen.queryByRole('button', { name: /^Elegir tema$/i })).toBeNull()
    expect(screen.getByText('Sin récord aún')).toBeInTheDocument()
    expect(screen.getByText('Reta a otro jugador')).toBeInTheDocument()
    expect(document.querySelectorAll('.legacy-training-card em svg')).toHaveLength(0)
    expect(document.querySelector('.legacy-training-actions')).toBeNull()
  })

  it('replica la ruta legacy: consulta y confirma dificultad antes de abrir ejercicios', async () => {
    get.mockImplementation((path: string) => {
      if (path === '/training/puzzles/difficulty-counts') return Promise.resolve({ data: [{ difficulty: 'Easy', count: 4 }, { difficulty: 'Normal', count: 9 }, { difficulty: 'Hard', count: 2 }] })
      return Promise.resolve({ data: [] })
    })
    renderTraining()

    fireEvent.click(screen.getByRole('button', { name: /^Ejercicios\b/i }))
    expect(await screen.findByRole('heading', { name: 'Dificultad de ejercicios' })).toBeInTheDocument()
    expect(screen.getByRole('dialog')).toHaveClass('training-config-exercise')
    expect(screen.getByRole('button', { name: /Elegir tema/i })).toBeInTheDocument()
    expect(screen.getByText('4 ejercicios')).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: /Cerrar configuración/i }))
    fireEvent.click(screen.getByRole('button', { name: /^Ejercicios\b/i }))
    fireEvent.click(screen.getByRole('button', { name: /Elegir tema/i }))
    expect(await screen.findByRole('heading', { name: 'Elige dónde mejorar' })).toBeInTheDocument()
  })

  it('muestra TrainingTopics como pantalla propia, conserva temas vacíos y abre la configuración del tema elegido', async () => {
    get.mockImplementation((path: string) => {
      if (path === '/training/puzzles/difficulty-counts?topicId=topic-tactics') return Promise.resolve({ data: [{ difficulty: 'Easy', count: 1 }, { difficulty: 'Normal', count: 1 }, { difficulty: 'Hard', count: 0 }] })
      if (path === '/training/puzzles' || path === '/training/puzzles?topicId=topic-tactics' || path === '/training/rush' || path === '/training/rush/record' || path === '/session/friends' || path === '/training/battle-rush') return Promise.resolve({ data: [] })
      if (path === '/training/progress') return Promise.resolve({ data: { availablePuzzles: 2, solvedPuzzles: 1, attemptsUsed: 1, score: 1, topics: [{ topicId: 'topic-tactics', topicName: 'Táctica', availablePuzzles: 2, solvedPuzzles: 1 }] } })
      if (path === '/training/topics') return Promise.resolve({ data: [
        { id: 'topic-tactics', code: 'TAC', name: 'Táctica', description: 'Patrones de ataque', iconUrl: null, sortOrder: 1, exerciseCount: 2 },
        { id: 'topic-empty', code: 'VAC', name: 'Sin ejercicios', description: '', iconUrl: null, sortOrder: 2, exerciseCount: 0 },
      ] })
      throw new Error(`Unexpected GET: ${path}`)
    })
    renderTraining()

    fireEvent.click(screen.getByRole('button', { name: /^Ejercicios\b/i }))
    fireEvent.click(screen.getByRole('button', { name: /Elegir tema/i }))
    expect(await screen.findByRole('heading', { name: 'Elige dónde mejorar' })).toBeInTheDocument()
    await waitFor(() => expect(get).toHaveBeenCalledWith('/training/topics'))
    expect(screen.getByRole('button', { name: /Táctica.*Patrones de ataque.*1\/2 resueltos/i })).toBeInTheDocument()
    const emptyTopic = screen.getByRole('button', { name: /Sin ejercicios/i })
    expect(emptyTopic).toHaveAttribute('aria-disabled', 'true')
    fireEvent.click(emptyTopic)
    expect(screen.getByRole('heading', { name: 'Elige dónde mejorar' })).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: /Táctica.*Patrones de ataque/i }))
    expect(await screen.findByRole('heading', { name: 'Dificultad de ejercicios' })).toBeInTheDocument()
  })

  it('rejoins the latest loaded battles and then reloads them after SignalR reconnects', async () => {
    get.mockImplementation((path: string) => {
      if (path === '/training/puzzles/difficulty-counts') return Promise.resolve({ data: [{ difficulty: 'Easy', count: 1 }, { difficulty: 'Normal', count: 2 }, { difficulty: 'Hard', count: 1 }] })
      if (path === '/training/puzzles' || path === '/training/rush') return Promise.resolve({ data: [] })
      if (path === '/training/rush/record') return Promise.resolve({ data: null })
      if (path === '/session/friends') return Promise.resolve({ data: [] })
      if (path === '/training/battle-rush') return Promise.resolve({ data: [battle] })
      throw new Error(`Unexpected GET: ${path}`)
    })

    renderTraining()

    await waitFor(() => expect(connection.onreconnected).toHaveBeenCalledTimes(1))
    await waitFor(() => expect(get).toHaveBeenCalledWith('/training/battle-rush'))
    connection.state = 'Connected'
    const reconnect = connection.onreconnected.mock.calls[0][0] as () => Promise<void>
    await reconnect()

    await waitFor(() => expect(connection.invoke).toHaveBeenCalledWith('JoinBattle', battle.id))
    expect(get.mock.calls.filter(([path]) => path === '/training/battle-rush')).toHaveLength(2)
  })

  it('does not resubscribe a cancelled battle when recovering the durable list', async () => {
    const closedBattle = { ...battle, status: 'Cancelled' }
    get.mockImplementation((path: string) => {
      if (path === '/training/puzzles/difficulty-counts') return Promise.resolve({ data: [{ difficulty: 'Easy', count: 1 }, { difficulty: 'Normal', count: 2 }, { difficulty: 'Hard', count: 1 }] })
      if (path === '/training/puzzles' || path === '/training/rush') return Promise.resolve({ data: [] })
      if (path === '/training/rush/record') return Promise.resolve({ data: null })
      if (path === '/session/friends') return Promise.resolve({ data: [] })
      if (path === '/training/battle-rush') return Promise.resolve({ data: [closedBattle] })
      throw new Error(`Unexpected GET: ${path}`)
    })

    renderTraining()

    await waitFor(() => expect(connection.onreconnected).toHaveBeenCalledTimes(1))
    connection.state = 'Connected'
    const reconnect = connection.onreconnected.mock.calls[0][0] as () => Promise<void>
    await reconnect()

    expect(connection.invoke).not.toHaveBeenCalledWith('JoinBattle', closedBattle.id)
  })

  it('filters the active catalog by the legacy topic and mode without changing the loaded attempts', async () => {
    const allPuzzles = [
      { id: 'puzzle-normal', topicId: 'topic-tactics', topicName: 'Táctica', code: 'TAC-01', name: 'Ataque doble', description: 'Encuentra la combinación.', fen: null, initialMove: '', hint: '', sortOrder: 0, mode: 'Normal', attemptCount: 0, maximumAttempts: 3, isSolved: false },
      { id: 'puzzle-rush', topicId: 'topic-endgame', topicName: 'Finales', code: 'FIN-01', name: 'Peón pasado', description: 'Calcula el final.', fen: null, initialMove: '', hint: '', sortOrder: 1, mode: 'Rush', attemptCount: 1, maximumAttempts: 3, isSolved: false },
    ]
    get.mockImplementation((path: string) => {
      if (path === '/training/puzzles') return Promise.resolve({ data: allPuzzles })
      if (path === '/training/puzzles?topicId=topic-tactics') return Promise.resolve({ data: [allPuzzles[0]] })
      if (path === '/training/puzzles?topicId=topic-tactics&mode=Rush') return Promise.resolve({ data: [] })
      if (path === '/training/rush') return Promise.resolve({ data: [] })
      if (path === '/training/rush/record') return Promise.resolve({ data: null })
      if (path === '/session/friends') return Promise.resolve({ data: [] })
      if (path === '/training/battle-rush') return Promise.resolve({ data: [] })
      throw new Error(`Unexpected GET: ${path}`)
    })

    renderTraining()

    await openTrainingMode('Ejercicios')

    expect(await screen.findByRole('heading', { name: /Ataque doble/ })).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: /Peón pasado/ })).toBeInTheDocument()
    fireEvent.change(screen.getByLabelText('Filtrar ejercicios por tema'), { target: { value: 'topic-tactics' } })
    await waitFor(() => expect(get).toHaveBeenCalledWith('/training/puzzles?topicId=topic-tactics&difficulty=Normal'))
    expect(screen.getByRole('heading', { name: /Ataque doble/ })).toBeInTheDocument()
    expect(screen.queryByRole('heading', { name: /Peón pasado/ })).not.toBeInTheDocument()
    fireEvent.change(screen.getByLabelText('Filtrar ejercicios por modo'), { target: { value: 'Rush' } })
    await waitFor(() => expect(get).toHaveBeenCalledWith('/training/puzzles?topicId=topic-tactics&mode=Rush&difficulty=Normal'))
    expect(screen.getByText('No hay ejercicios activos para esos filtros.')).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Limpiar filtros' }))
    await waitFor(() => expect(get).toHaveBeenCalledWith('/training/puzzles'))
    expect(screen.getByRole('heading', { name: /Peón pasado/ })).toBeInTheDocument()
  })

  it('mounts only the puzzle selected by the player instead of a board for every catalogue row', async () => {
    const boardPuzzles = [
      { id: 'board-one', topicId: 'topic-tactics', topicName: 'Táctica', code: 'TAB-01', name: 'Primer tablero', description: '', fen: '4k3/8/8/8/8/8/8/4K3 w - - 0 1', initialMove: '', hint: '', sortOrder: 0, mode: 'Normal', difficulty: 'Normal', attemptCount: 0, maximumAttempts: 3, isSolved: false },
      { id: 'board-two', topicId: 'topic-tactics', topicName: 'Táctica', code: 'TAB-02', name: 'Segundo tablero', description: '', fen: '4k3/8/8/8/8/8/8/4K3 w - - 0 1', initialMove: '', hint: '', sortOrder: 1, mode: 'Normal', difficulty: 'Normal', attemptCount: 0, maximumAttempts: 3, isSolved: false },
    ]
    get.mockImplementation((path: string) => {
      if (path === '/training/puzzles') return Promise.resolve({ data: boardPuzzles })
      if (path === '/training/progress') return Promise.resolve({ data: { availablePuzzles: 2, solvedPuzzles: 0, attemptsUsed: 0, score: 0, topics: [] } })
      if (path === '/training/rush' || path === '/training/rush/record' || path === '/session/friends' || path === '/training/battle-rush') return Promise.resolve({ data: [] })
      throw new Error(`Unexpected GET: ${path}`)
    })
    renderTraining()
    await waitFor(() => expect(get).toHaveBeenCalledWith('/training/puzzles'))
    await openTrainingMode('Ejercicios')

    expect(await screen.findByText('Selecciona un ejercicio para abrir un único tablero de práctica.')).toBeInTheDocument()
    expect(screen.queryByTestId('exercise-board')).toBeNull()
    fireEvent.click(screen.getAllByRole('button', { name: 'Abrir ejercicio en tablero' })[0])
    expect(screen.getByTestId('exercise-board')).toHaveTextContent('Ejercicio Primer tablero')
    expect(screen.getAllByRole('button', { name: 'Abrir ejercicio en tablero' })).toHaveLength(1)
  })

  it('shows progress cards by topic and searches the already authorized catalog locally', async () => {
    const allPuzzles = [
      { id: 'puzzle-tactics', topicId: 'topic-tactics', topicName: 'Táctica', code: 'TAC-01', name: 'Ataque doble', description: 'Encuentra la combinación.', fen: null, initialMove: '', hint: '', sortOrder: 0, mode: 'Normal', attemptCount: 0, maximumAttempts: 3, isSolved: false },
      { id: 'puzzle-endgame', topicId: 'topic-endgame', topicName: 'Finales', code: 'FIN-01', name: 'Peón pasado', description: 'Calcula el final.', fen: null, initialMove: '', hint: '', sortOrder: 1, mode: 'Normal', attemptCount: 1, maximumAttempts: 3, isSolved: true },
    ]
    get.mockImplementation((path: string) => {
      if (path === '/training/puzzles') return Promise.resolve({ data: allPuzzles })
      if (path === '/training/puzzles?topicId=topic-tactics') return Promise.resolve({ data: [allPuzzles[0]] })
      if (path === '/training/progress') return Promise.resolve({ data: { availablePuzzles: 2, solvedPuzzles: 1, attemptsUsed: 1, score: 1, topics: [{ topicId: 'topic-tactics', topicName: 'Táctica', availablePuzzles: 1, solvedPuzzles: 0 }, { topicId: 'topic-endgame', topicName: 'Finales', availablePuzzles: 1, solvedPuzzles: 1 }] } })
      if (path === '/training/rush') return Promise.resolve({ data: [] })
      if (path === '/training/rush/record') return Promise.resolve({ data: null })
      if (path === '/session/friends' || path === '/training/battle-rush') return Promise.resolve({ data: [] })
      throw new Error(`Unexpected GET: ${path}`)
    })

    renderTraining()
    await openTrainingMode('Ejercicios')
    expect(await screen.findByRole('button', { name: /Táctica.*0\/1 resueltos/i })).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: /Táctica.*0\/1 resueltos/i }))
    await waitFor(() => expect(get).toHaveBeenCalledWith('/training/puzzles?topicId=topic-tactics&difficulty=Normal'))
    fireEvent.change(screen.getByLabelText('Buscar ejercicios'), { target: { value: 'inexistente' } })
    expect(screen.getByText('No hay ejercicios activos para esos filtros.')).toBeInTheDocument()
  })

  it('revela la pista bajo demanda y la solución sólo cuando la API autoriza la revisión', async () => {
    const exhaustedPuzzle = { id: 'puzzle-review', topicId: 'topic-tactics', topicName: 'Táctica', code: 'TAC-REV', name: 'Ataque para revisar', description: 'Agotaste los intentos.', fen: null, initialMove: '1. e4', hint: 'Mira la diagonal.', sortOrder: 0, mode: 'Normal', attemptCount: 2, maximumAttempts: 2, isSolved: false, reviewSolution: 'e2e4 e7e5' }
    get.mockImplementation((path: string) => {
      if (path === '/training/puzzles') return Promise.resolve({ data: [exhaustedPuzzle] })
      if (path === '/training/rush' || path === '/training/rush/record' || path === '/session/friends' || path === '/training/battle-rush') return Promise.resolve({ data: [] })
      throw new Error(`Unexpected GET: ${path}`)
    })

    renderTraining()
    await openTrainingMode('Ejercicios')

    expect(await screen.findByRole('button', { name: 'Ver pista' })).toBeInTheDocument()
    expect(screen.queryByText('Mira la diagonal.')).not.toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Ver pista' }))
    expect(screen.getByText('Mira la diagonal.')).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: 'Solución para revisar' })).toBeInTheDocument()
    expect(screen.getByText('e2e4 e7e5')).toBeInTheDocument()
  })

  it('uses one command identifier and blocks a duplicate exercise submission while pending', async () => {
    const puzzle = { id: 'puzzle-command', topicId: 'topic-tactics', topicName: 'Táctica', code: 'TAC-02', name: 'Ataque command', description: 'Evita duplicados.', fen: null, initialMove: '', hint: '', sortOrder: 0, mode: 'Normal', attemptCount: 0, maximumAttempts: 3, isSolved: false }
    get.mockImplementation((path: string) => {
      if (path === '/training/puzzles') return Promise.resolve({ data: [puzzle] })
      if (path === '/training/rush') return Promise.resolve({ data: [] })
      if (path === '/training/rush/record') return Promise.resolve({ data: null })
      if (path === '/session/friends' || path === '/training/battle-rush') return Promise.resolve({ data: [] })
      throw new Error(`Unexpected GET: ${path}`)
    })
    let complete!: (value: { data: unknown }) => void
    post.mockReturnValue(new Promise((resolve) => { complete = resolve }) as never)

    renderTraining()
    await openTrainingMode('Ejercicios')
    fireEvent.change(await screen.findByLabelText('Respuesta para Ataque command'), { target: { value: 'e2e4' } })
    fireEvent.click(screen.getByRole('button', { name: 'Validar secuencia' }))
    expect(screen.getByRole('button', { name: 'Validando…' })).toBeDisabled()
    fireEvent.click(screen.getByRole('button', { name: 'Validando…' }))
    expect(post).toHaveBeenCalledTimes(1)
    expect(post.mock.calls[0]).toEqual(['/training/puzzles/puzzle-command/attempts', expect.objectContaining({ answer: 'e2e4', commandId: expect.any(String) })])

    complete({ data: { isCorrect: false, attemptNumber: 1 } })
    await waitFor(() => expect(feedback.info).toHaveBeenCalled())
  })

  it('sends the selected difficulty when starting Rush or challenging in Battle Rush', async () => {
    get.mockImplementation((path: string) => {
      if (path === '/training/puzzles/difficulty-counts') return Promise.resolve({ data: [{ difficulty: 'Easy', count: 1 }, { difficulty: 'Normal', count: 2 }, { difficulty: 'Hard', count: 1 }] })
      if (path === '/training/puzzles' || path === '/training/rush') return Promise.resolve({ data: [] })
      if (path === '/training/rush/record') return Promise.resolve({ data: null })
      if (path === '/session/friends') return Promise.resolve({ data: [{ userId: 'player-2', displayName: 'Rival', avatarUrl: null, rating: 1200 }] })
      if (path === '/training/battle-rush') return Promise.resolve({ data: [] })
      throw new Error(`Unexpected GET: ${path}`)
    })
    post.mockImplementation((path: string) => {
      if (path === '/training/rush') return Promise.resolve({ data: { id: 'rush-hard', difficulty: 'Hard', mode: 'Time', status: 'Running', durationMinutes: 3, targetExercises: 5, maximumErrors: 3, correctAnswers: 0, errors: 0, endsAtUtc: new Date().toISOString(), puzzles: [] } })
      if (path === '/training/battle-rush') return Promise.resolve({ data: battle })
      throw new Error(`Unexpected POST: ${path}`)
    })

    renderTraining()

    await openTrainingMode('Rush')
    fireEvent.click(await screen.findByRole('button', { name: /Difícil/i }))
    fireEvent.click(screen.getByRole('button', { name: /Comenzar ahora/i }))
    await waitFor(() => expect(post).toHaveBeenCalledWith('/training/rush', expect.objectContaining({ difficulty: 'Hard', mode: 'Time', durationMinutes: 3, commandId: expect.any(String) })))

    fireEvent.click(screen.getByRole('button', { name: /Volver a modos de práctica/i }))
    await openTrainingMode('Battle Rush')
    fireEvent.click(screen.getByRole('button', { name: /Configurar Battle Rush/i }))
    fireEvent.click(screen.getByRole('listitem', { name: /Rival.*ELO: 1200/i }))
    await waitFor(() => expect(screen.getByRole('button', { name: /^Fácil/i })).toBeEnabled())
    fireEvent.click(screen.getByRole('button', { name: /Fácil/i }))
    fireEvent.click(screen.getByRole('button', { name: '¡Enviar reto!' }))
    await waitFor(() => expect(post).toHaveBeenCalledWith('/training/battle-rush', expect.objectContaining({ opponentUserId: 'player-2', difficulty: 'Easy', origin: 'Friend', commandId: expect.any(String) })))
  })

  it('muestra una sola oleada de Battle Rush y no adelanta el siguiente puzzle', async () => {
    const runningBattle = {
      ...battle,
      status: 'Running',
      endsAtUtc: new Date(Date.now() + 120_000).toISOString(),
      puzzles: [
        { id: 'battle-puzzle-1', topicName: 'Táctica', code: 'B-01', name: 'Primera oleada', description: '', fen: null, initialMove: '', hint: '', sortOrder: 0 },
        { id: 'battle-puzzle-2', topicName: 'Finales', code: 'B-02', name: 'Segunda oleada', description: '', fen: null, initialMove: '', hint: '', sortOrder: 1 },
      ],
    }
    get.mockImplementation((path: string) => {
      if (path === '/training/puzzles' || path === '/training/rush') return Promise.resolve({ data: [] })
      if (path === '/training/rush/record') return Promise.resolve({ data: null })
      if (path === '/session/friends') return Promise.resolve({ data: [] })
      if (path === '/training/battle-rush') return Promise.resolve({ data: [runningBattle] })
      throw new Error(`Unexpected GET: ${path}`)
    })

    renderTraining()
    await waitFor(() => expect(get).toHaveBeenCalledWith('/training/battle-rush'))
    await openTrainingMode('Battle Rush')

    expect(await screen.findByText(/Primera oleada/i)).toBeInTheDocument()
    expect(screen.queryByText(/Segunda oleada/i)).not.toBeInTheDocument()
  })

  it('abre directamente el Battle Rush aceptado desde el enlace de invitación', async () => {
    const acceptedBattle = {
      ...battle,
      status: 'Running',
      startedAtUtc: new Date(Date.now() - 5_000).toISOString(),
      endsAtUtc: new Date(Date.now() + 120_000).toISOString(),
    }
    get.mockImplementation((path: string) => {
      if (path === '/training/puzzles' || path === '/training/rush') return Promise.resolve({ data: [] })
      if (path === '/training/rush/record') return Promise.resolve({ data: null })
      if (path === '/session/friends') return Promise.resolve({ data: [] })
      if (path === '/training/battle-rush') return Promise.resolve({ data: [acceptedBattle] })
      throw new Error(`Unexpected GET: ${path}`)
    })

    renderTraining('/entrenar/battle-rush/battle-current')

    expect(await screen.findByRole('heading', { name: /^Battle Rush$/i })).toBeInTheDocument()
    expect(document.querySelector('.legacy-training-shell')).toHaveClass('is-battle-workspace')
    expect(screen.getByText('Running')).toBeInTheDocument()
    expect(screen.queryByRole('heading', { name: 'Modos de Práctica' })).not.toBeInTheDocument()
    expect(document.querySelector('.legacy-training-page')).toHaveClass('is-battle-route')
  })

  it('usa una composición tablero-panel sin panel interno en Battle Rush', async () => {
    const runningBattle = {
      ...battle,
      status: 'Running',
      startedAtUtc: new Date(Date.now() - 5_000).toISOString(),
      endsAtUtc: new Date(Date.now() + 120_000).toISOString(),
      puzzles: [{ id: 'battle-board', topicName: 'Táctica', code: 'B-01', name: 'Tablero Battle', description: '', fen: '8/8/8/8/8/8/4K3/7k b - - 0 1', initialMove: '', hint: 'Encuentra la jugada', sortOrder: 0 }],
    }
    get.mockImplementation((path: string) => {
      if (path === '/training/puzzles' || path === '/training/rush') return Promise.resolve({ data: [] })
      if (path === '/training/rush/record') return Promise.resolve({ data: null })
      if (path === '/session/friends') return Promise.resolve({ data: [] })
      if (path === '/training/battle-rush') return Promise.resolve({ data: [runningBattle] })
      throw new Error(`Unexpected GET: ${path}`)
    })

    renderTraining()
    await openTrainingMode('Battle Rush')

    const board = await screen.findByText('Battle Rush Tablero Battle')
    expect(board).toHaveAttribute('data-side-panel', 'false')
    expect(board).toHaveAttribute('data-orientation', 'b')
    expect(board).toHaveAttribute('data-player-color', 'b')
    expect(board).toHaveAttribute('data-controllable-colors', 'b')
    expect(board).toHaveAttribute('data-black-player', 'Jugador')
    expect(board).toHaveAttribute('data-white-player', 'Blancas')
    expect(board.closest('.challenge-board-layout')).not.toBeNull()
    expect(document.querySelector('.legacy-training-shell')).toHaveClass('is-battle-workspace')
  })

  it('usa la misma composición responsive para el tablero de Rush', async () => {
    const runningRush = {
      id: 'rush-board', difficulty: 'Normal', mode: 'Time', status: 'Running', durationMinutes: 3,
      targetExercises: 10, maximumErrors: 3, correctAnswers: 0, errors: 0,
      endsAtUtc: new Date(Date.now() + 120_000).toISOString(),
      puzzles: [{ id: 'rush-puzzle', topicName: 'Finales', code: 'R-01', name: 'Tablero Rush', description: '', fen: '8/8/8/8/8/8/4K3/7k b - - 0 1', initialMove: '', hint: 'Calcula', sortOrder: 0 }],
    }
    get.mockImplementation((path: string) => {
      if (path === '/training/puzzles') return Promise.resolve({ data: [] })
      if (path === '/training/rush') return Promise.resolve({ data: [runningRush] })
      if (path === '/training/rush/record') return Promise.resolve({ data: null })
      if (path === '/session/friends' || path === '/training/battle-rush') return Promise.resolve({ data: [] })
      throw new Error(`Unexpected GET: ${path}`)
    })

    renderTraining('/entrenar/rush?difficulty=Normal&mode=Time&duration=3')

    const board = await screen.findByText('Rush Tablero Rush')
    expect(board).toHaveAttribute('data-side-panel', 'false')
    expect(board).toHaveAttribute('data-orientation', 'b')
    expect(board).toHaveAttribute('data-player-color', 'b')
    expect(board).toHaveAttribute('data-controllable-colors', 'b')
    expect(board).toHaveAttribute('data-black-player', 'Jugador')
    expect(board).toHaveAttribute('data-white-player', 'Blancas')
    expect(board.closest('.challenge-board-layout')).not.toBeNull()
    expect(screen.getByRole('heading', { name: 'Tablero Rush' })).toBeInTheDocument()
  })
})
