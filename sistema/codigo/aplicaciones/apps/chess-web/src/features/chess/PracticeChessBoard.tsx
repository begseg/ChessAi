import { faBackwardStep, faChevronLeft, faChevronRight, faFlagCheckered, faForwardStep, faGear, faXmark } from '@fortawesome/free-solid-svg-icons'
import { FontAwesomeIcon } from '@fortawesome/react-fontawesome'
import { type Chess, type Color, type PieceSymbol, type Square } from 'chess.js'
import { useEffect, useMemo, useRef, useState } from 'react'
import { useAppSelector } from '../../app/hooks'
import { useFeedback } from '../../components/FeedbackDialog'
import { validateChessMove } from './chessApi'
import { SharedChessBoard } from './SharedChessBoard'
import { canFlipReplayBoard, replayKeyboardAction, replayPlyAfterKeyboardAction } from './replayKeyboard'
import { ChessPromotionPicker } from './ChessPromotionPicker'
import { createChessPosition } from './chessNotation'
import { GlobalBoardSettingsDialog } from './GlobalBoardSettingsDialog'
import { GameSideTabs } from './GameSideTabs'
import { StockfishEngine } from './stockfishEngine'
import { playChessBoardSound, prepareChessBoardSound } from './chessBoardSound'
import { parseAnalysisMoveTree } from './analysisMoveTree'
import { ReplayAnalysisWorkspace } from './ReplayAnalysisWorkspace'

function gameStatus(game: Chess) {
  if (game.isCheckmate()) return `Jaque mate. Ganan ${game.turn() === 'w' ? 'negras' : 'blancas'}.`
  if (game.isStalemate()) return 'Tablas por ahogado.'
  if (game.isThreefoldRepetition()) return 'Tablas por repetición.'
  if (game.isInsufficientMaterial()) return 'Tablas por material insuficiente.'
  if (game.isDraw()) return 'La partida termina en tablas.'
  return `${game.turn() === 'w' ? 'Blancas' : 'Negras'} juegan${game.inCheck() ? ' — jaque' : ''}.`
}

function positionsAgree(clientFen: string, serverFen: string) {
  const client = clientFen.split(' ')
  const server = serverFen.split(' ')
  // Gera preserves the double-push en-passant target while chess.js omits it
  // when no capture is currently possible. The remaining FEN fields must agree.
  return [0, 1, 2, 4, 5].every((index) => client[index] === server[index])
}

function chess960CastlingTargets(fen: string, game: Pick<Chess, 'get' | 'turn'>, from: Square): Square[] {
  const rights = fen.split(' ')[2] ?? '-'
  const side = game.turn()
  const rank = side === 'w' ? '1' : '8'
  const king = game.get(from)
  if (!king || king.type !== 'k' || king.color !== side || !from.endsWith(rank)) return []
  const targets: Square[] = []
  if (rights.includes(side === 'w' ? 'K' : 'k')) targets.push(`g${rank}` as Square)
  if (rights.includes(side === 'w' ? 'Q' : 'q')) targets.push(`c${rank}` as Square)
  return targets
}

function hasPracticeVariantEnded(game: Chess, variant: string) {
  if (variant === 'kingofthehill') return (['d4', 'e4', 'd5', 'e5'] as Square[]).some((square) => game.get(square)?.type === 'k')
  if (variant === 'threecheck') {
    const balance = game.history({ verbose: true }).reduce((count, move) => (move.san.includes('+') || move.san.includes('#')) ? count + (move.color === 'w' ? 1 : -1) : count, 0)
    return Math.abs(balance) >= 3
  }
  return false
}

function threeCheckCount(game: Chess) {
  return game.history({ verbose: true }).reduce((count, move) => {
    if (!(move.san.includes('+') || move.san.includes('#'))) return count
    return move.color === 'w' ? { ...count, white: count.white + 1 } : { ...count, black: count.black + 1 }
  }, { white: 0, black: 0 })
}

type PendingPromotion = { from: Square; to: Square; color: Color; isPremove?: boolean }
type PracticePremove = { from: Square; to: Square; promotion?: PieceSymbol }
type PracticeBot = { name: string; difficulty: number; rating: number; imageUrl?: string | null; minThinkTimeSeconds?: number; maxThinkTimeSeconds?: number; engineConfiguration?: string }
type LocalPracticeEnd = 'annulled' | 'resigned' | 'completed' | 'white-timeout' | 'black-timeout'
type PracticePlayerLabel = { name: string; detail: string; avatarUrl?: string | null }
export type PracticeAnalysisSnapshot = { initialFen: string; fen: string; pgn: string; whitePlayer: PracticePlayerLabel; blackPlayer: PracticePlayerLabel }
const practiceStorageKey = 'chessface.practice.standard.v1'

function botPracticeStorageKey(botId: string, timeControl: string) {
  return `chessface.practice.bot.${botId}.${timeControl}.v1`
}

function parseTimeControl(value?: string) {
  const match = /^(1|3|5|10|15|30)\+(0|1|2|5|10)$/.exec(value ?? '')
  if (!match) return { label: '10 + 0', baseSeconds: 600, incrementSeconds: 0 }
  return {
    label: `${match[1]} + ${match[2]}`,
    baseSeconds: Number(match[1]) * 60,
    incrementSeconds: Number(match[2]),
  }
}

function formatClock(seconds: number) {
  const safe = Math.max(0, seconds)
  return `${String(Math.floor(safe / 60)).padStart(2, '0')}:${String(safe % 60).padStart(2, '0')}`
}

function PracticePlayerAvatar({ player, fallback }: { player: PracticePlayerLabel; fallback: string }) {
  const [failed, setFailed] = useState(false)
  return <span className="practice-avatar">{player.avatarUrl && !failed ? <img src={player.avatarUrl} alt="" onError={() => setFailed(true)} /> : fallback}</span>
}

function restorePracticePosition(storageKey: string, initialFen?: string, initialPgn?: string, analysisMode = false, startFresh = false) {
  const position = createChessPosition(initialFen)
  if (initialPgn?.trim()) {
    position.loadPgn(initialPgn)
    return position
  }
  if (initialFen || analysisMode || startFresh || typeof window === 'undefined') return position
  try {
    const stored = window.localStorage.getItem(storageKey)
    if (!stored) return position
    const parsed = JSON.parse(stored) as { pgn?: unknown }
    if (typeof parsed.pgn === 'string' && parsed.pgn.trim()) position.loadPgn(parsed.pgn)
    // A completed practice belongs to its explicit analysis/replay flow. It must
    // never be revived when the player asks for a new game against the same bot.
    if (position.isGameOver()) {
      window.localStorage.removeItem(storageKey)
      return createChessPosition(initialFen)
    }
  } catch {
    window.localStorage.removeItem(storageKey)
  }
  return position
}

function restorePracticeClocks(storageKey: string, baseSeconds: number, initialFen?: string, analysisMode = false, startFresh = false) {
  if (initialFen || analysisMode || startFresh || typeof window === 'undefined') return { whiteSeconds: baseSeconds, blackSeconds: baseSeconds }
  try {
    const stored = window.localStorage.getItem(storageKey)
    if (!stored) return { whiteSeconds: baseSeconds, blackSeconds: baseSeconds }
    const parsed = JSON.parse(stored) as { whiteSeconds?: unknown; blackSeconds?: unknown }
    return {
      whiteSeconds: typeof parsed.whiteSeconds === 'number' && parsed.whiteSeconds >= 0 ? Math.floor(parsed.whiteSeconds) : baseSeconds,
      blackSeconds: typeof parsed.blackSeconds === 'number' && parsed.blackSeconds >= 0 ? Math.floor(parsed.blackSeconds) : baseSeconds,
    }
  } catch {
    return { whiteSeconds: baseSeconds, blackSeconds: baseSeconds }
  }
}

export function PracticeChessBoard({ initialFen, initialPgn, analysisPlayers, opponent, opponentId, timeControl, variant = 'standard', onReturn, onPlay, onAnalyze, analysisMode = false, startFresh = false }: { initialFen?: string; initialPgn?: string; analysisPlayers?: { white: PracticePlayerLabel; black: PracticePlayerLabel }; opponent?: PracticeBot; opponentId?: string; timeControl?: string; variant?: string; onReturn?: () => void; onPlay?: () => void; onAnalyze?: (snapshot: PracticeAnalysisSnapshot) => void; analysisMode?: boolean; startFresh?: boolean }) {
  const feedback = useFeedback()
  const currentUser = useAppSelector((state) => state.auth.user)
  const preferredOrientation = useAppSelector((state) => state.auth.preferences.boardOrientation === 'Black' ? 'b' : 'w')
  const autoQueenPromotion = useAppSelector((state) => state.auth.preferences.autoQueenPromotion === true)
  const normalizedVariant = variant.toLowerCase()
  const isChess960 = normalizedVariant === 'chess960'
  const clock = parseTimeControl(timeControl)
  const storageKey = opponent ? (opponentId ? botPracticeStorageKey(opponentId, `${clock.baseSeconds / 60}+${clock.incrementSeconds}`) : '') : practiceStorageKey
  const [game, setGame] = useState(() => restorePracticePosition(storageKey, initialFen, initialPgn, analysisMode, startFresh))
  const checks = threeCheckCount(game)
  const [restoredClocks] = useState(() => restorePracticeClocks(storageKey, clock.baseSeconds, initialFen, analysisMode, startFresh))
  const [initialPosition, setInitialPosition] = useState(() => createChessPosition(initialFen).fen())
  const [revision, setRevision] = useState(0)
  const [selected, setSelected] = useState<Square | null>(null)
  const [orientation, setOrientation] = useState<Color>(preferredOrientation)
  const [viewPly, setViewPly] = useState<number | null>(null)
  const [settingsOpen, setSettingsOpen] = useState(false)
  const [annulConfirmOpen, setAnnulConfirmOpen] = useState(false)
  const [localOutcome, setLocalOutcome] = useState<LocalPracticeEnd | null>(null)
  const [outcomeDialogDismissed, setOutcomeDialogDismissed] = useState(false)
  const [activeSideTab, setActiveSideTab] = useState(analysisMode ? 'analysis' : 'moves')
  const [isSubmitting, setIsSubmitting] = useState(false)
  const [isBotThinking, setIsBotThinking] = useState(false)
  const [botRetryRequired, setBotRetryRequired] = useState(false)
  const [premove, setPremove] = useState<PracticePremove | null>(null)
  const [pendingPromotion, setPendingPromotion] = useState<PendingPromotion | null>(null)
  const [whiteSeconds, setWhiteSeconds] = useState(restoredClocks.whiteSeconds)
  const [blackSeconds, setBlackSeconds] = useState(restoredClocks.blackSeconds)
  const moveListRef = useRef<HTMLDivElement | null>(null)
  const selectedMoveRef = useRef<HTMLButtonElement | null>(null)
  const botStockfishRef = useRef<StockfishEngine | null>(null)
  const premoveRef = useRef<PracticePremove | null>(null)
  const whitePlayer = analysisPlayers?.white ?? { name: currentUser?.displayName ?? 'Blancas', detail: opponent ? 'Tú' : 'Práctica local', avatarUrl: currentUser?.avatarUrl }
  const blackPlayer = analysisPlayers?.black ?? { name: opponent?.name ?? 'Negras', detail: opponent ? `Bot · dificultad ${opponent.difficulty} · Elo ${opponent.rating || '—'} · ${clock.label}` : 'Práctica local', avatarUrl: opponent?.imageUrl }

  useEffect(() => setOrientation(preferredOrientation), [preferredOrientation])
  useEffect(() => () => {
    botStockfishRef.current?.dispose()
  }, [])
  useEffect(() => {
    if (!storageKey || initialFen || analysisMode || typeof window === 'undefined') return
    try {
      if (startFresh || localOutcome || game.isGameOver()) {
        window.localStorage.removeItem(storageKey)
        return
      }
      window.localStorage.setItem(storageKey, JSON.stringify({ pgn: game.pgn(), whiteSeconds, blackSeconds, savedAtUtc: new Date().toISOString() }))
    } catch {
      // Practice remains fully usable when browser storage is unavailable.
    }
  }, [analysisMode, blackSeconds, game, initialFen, localOutcome, revision, startFresh, storageKey, whiteSeconds])

  const history = game.history()
  const currentPly = viewPly ?? history.length
  const isReviewingHistory = currentPly !== history.length
  const displayedGame = isReviewingHistory
    ? (() => {
        const replay = createChessPosition(initialPosition)
        history.slice(0, currentPly).forEach((move) => replay.move(move))
        return replay
      })()
    : game
  const collectingPremove = Boolean(opponent && game.turn() === 'b' && !isSubmitting && !isReviewingHistory && !localOutcome)
  const legalTargets = selected && !isReviewingHistory && !collectingPremove
    ? new Set([...game.moves({ square: selected, verbose: true }).map((move) => move.to), ...(isChess960 ? chess960CastlingTargets(game.fen(), game, selected) : [])])
    : new Set<Square>()
  const displayedHistory = displayedGame.history({ verbose: true })
  const practiceAnalysisTree = useMemo(() => {
    const source = game.pgn().trim()
    if (!source) return null
    try { return parseAnalysisMoveTree(source, initialPosition) }
    catch { return null }
  }, [game, initialPosition, revision])
  const lastMove = displayedHistory.length ? (() => {
    const move = displayedHistory[displayedHistory.length - 1]
    return { from: move.from, to: move.to }
  })() : null

  useEffect(() => {
    if (currentPly === 0) {
      moveListRef.current?.scrollTo?.({ top: 0, behavior: 'smooth' })
      return
    }
    selectedMoveRef.current?.scrollIntoView?.({ block: 'nearest', behavior: 'smooth' })
  }, [currentPly, history.length])

  useEffect(() => {
    if (!opponent || analysisMode || localOutcome || game.isGameOver() || isReviewingHistory) return
    const interval = globalThis.setInterval(() => {
      if (game.turn() === 'w') {
        setWhiteSeconds((seconds) => {
          if (seconds <= 1) {
            setLocalOutcome('white-timeout')
            return 0
          }
          return seconds - 1
        })
      } else {
        setBlackSeconds((seconds) => {
          if (seconds <= 1) {
            setLocalOutcome('black-timeout')
            return 0
          }
          return seconds - 1
        })
      }
    }, 1000)
    return () => globalThis.clearInterval(interval)
  }, [analysisMode, game, isReviewingHistory, localOutcome, opponent, revision])

  const submitMove = async (from: Square, to: Square, promotion?: PieceSymbol) => {
    const current = game
    prepareChessBoardSound()
    setIsSubmitting(true)
    let shouldRunBot = false
    try {
      const isChess960Castle = isChess960 && chess960CastlingTargets(current.fen(), current, from).includes(to)
      const validation = await validateChessMove({ fen: current.fen(), from, to, promotion, variant: normalizedVariant })
      const applied = isChess960Castle ? null : current.move({ from, to, promotion })
      if (!isChess960Castle && !positionsAgree(current.fen(), validation.fenAfter)) {
        current.undo()
        throw new Error('The client and server positions differ.')
      }

      const acceptedGame = isChess960Castle ? createChessPosition(validation.fenAfter) : current
      if (isChess960Castle) setGame(acceptedGame)
      setSelected(null)
      setPendingPromotion(null)
      setViewPly(null)
      setBotRetryRequired(false)
      playChessBoardSound(applied?.captured ? 'capture' : 'move')
      if (opponent) setWhiteSeconds((seconds) => seconds + clock.incrementSeconds)
      setRevision((value) => value + 1)
      const variantEnded = hasPracticeVariantEnded(acceptedGame, normalizedVariant)
      shouldRunBot = Boolean(opponent && !validation.isGameOver && !variantEnded && !acceptedGame.isGameOver() && acceptedGame.turn() === 'b')
      if (validation.isGameOver || variantEnded || acceptedGame.isGameOver()) setLocalOutcome('completed')
    } catch {
      feedback.error('No se pudo validar la jugada', 'La posición no cambió. Inténtalo nuevamente.')
      return
    } finally {
      setIsSubmitting(false)
    }
    if (shouldRunBot && opponent) await runBotTurn(current, opponent)
  }

  const submitBotMove = async (current: Chess, bot: PracticeBot) => {
    const min = Math.max(0, bot.minThinkTimeSeconds ?? 0)
    const max = Math.max(min, bot.maxThinkTimeSeconds ?? min)
    const delayMs = Math.round((min + (Math.random() * (max - min))) * 1000)
    if (delayMs > 0) await new Promise<void>((resolve) => globalThis.setTimeout(resolve, delayMs))
    if (!botStockfishRef.current) botStockfishRef.current = new StockfishEngine()
    let selectedMove: { from: string; to: string; promotion?: string }
    try {
      selectedMove = await botStockfishRef.current.getBotMove(current.fen(), bot.engineConfiguration, bot.difficulty, normalizedVariant)
    } catch {
      setBotRetryRequired(true)
      feedback.error('Stockfish no está disponible', 'No se pudo obtener la jugada del bot. La posición se conserva: usa “Reintentar jugada del bot” para volver a intentarlo.')
      return false
    }
    const isChess960Castle = isChess960 && chess960CastlingTargets(current.fen(), current, selectedMove.from as Square).includes(selectedMove.to as Square)
    const validation = await validateChessMove({ fen: current.fen(), from: selectedMove.from, to: selectedMove.to, promotion: selectedMove.promotion, variant: normalizedVariant })
    const applied = isChess960Castle ? null : current.move({ from: selectedMove.from, to: selectedMove.to, promotion: selectedMove.promotion as PieceSymbol | undefined })
    if (!isChess960Castle && !positionsAgree(current.fen(), validation.fenAfter)) {
      current.undo()
      throw new Error('The bot and server positions differ.')
    }
    const acceptedGame = isChess960Castle ? createChessPosition(validation.fenAfter) : current
    if (isChess960Castle) setGame(acceptedGame)
    setViewPly(null)
    setBlackSeconds((seconds) => seconds + clock.incrementSeconds)
    setRevision((value) => value + 1)
    setBotRetryRequired(false)
    playChessBoardSound(applied?.captured ? 'capture' : 'move')
    if (validation.isGameOver || hasPracticeVariantEnded(acceptedGame, normalizedVariant)) setLocalOutcome('completed')
    return true
  }

  const clearPremove = () => {
    premoveRef.current = null
    setPremove(null)
    setSelected(null)
  }

  const queuePremove = (from: Square, to: Square, promotion?: PieceSymbol) => {
    if (!opponent || game.turn() !== 'b' || from === to || isSubmitting || localOutcome) return
    const movingPiece = game.get(from)
    if (!movingPiece || movingPiece.color !== 'w') return
    if (movingPiece.type === 'p' && (to.endsWith('1') || to.endsWith('8')) && !promotion && !autoQueenPromotion) {
      setSelected(from)
      setPendingPromotion({ from, to, color: movingPiece.color, isPremove: true })
      return
    }
    const queued = { from, to, promotion: promotion ?? (movingPiece.type === 'p' && (to.endsWith('1') || to.endsWith('8')) ? 'q' : undefined) }
    premoveRef.current = queued
    setPremove(queued)
    setSelected(null)
  }

  const executeQueuedPremove = async (current: Chess) => {
    const queued = premoveRef.current
    clearPremove()
    if (!queued || current.turn() !== 'w' || current.isGameOver()) return
    const movingPiece = current.get(queued.from)
    const legal = movingPiece?.color === 'w' && (
      current.moves({ square: queued.from, verbose: true }).some((move) => move.to === queued.to) ||
      (isChess960 && chess960CastlingTargets(current.fen(), current, queued.from).includes(queued.to))
    )
    if (!legal) return
    await submitMove(queued.from, queued.to, queued.promotion)
  }

  const runBotTurn = async (current: Chess, bot: PracticeBot) => {
    setIsBotThinking(true)
    try {
      const moved = await submitBotMove(current, bot)
      if (moved) await executeQueuedPremove(current)
    } finally {
      setIsBotThinking(false)
    }
  }

  const retryBotMove = async () => {
    if (!opponent || isSubmitting || isBotThinking || game.isGameOver() || game.turn() !== 'b') return
    await runBotTurn(game, opponent)
    if (game.isGameOver()) setLocalOutcome('completed')
  }

  const playableGame = () => {
    if (isSubmitting || pendingPromotion) return
    if (analysisMode) {
      feedback.info('Modo análisis', 'Esta posición es de solo lectura. Usa Analizar para revisar sus líneas.')
      return null
    }
    if (localOutcome) {
      feedback.info('La práctica ya terminó', 'Inicia una nueva práctica para volver a jugar.')
      return null
    }
    if (isReviewingHistory) {
      feedback.info('Estás revisando una jugada anterior', 'Usa Final para volver a la posición actual antes de continuar jugando.')
      return null
    }

    const current = game
    if (current.isGameOver()) {
      feedback.info('La partida ya terminó', `${gameStatus(current)} Anula la práctica para iniciar una nueva partida.`)
      return null
    }
    if (opponent && current.turn() !== 'w') {
      feedback.info('Es turno del bot', botRetryRequired ? 'El motor no respondió. Usa “Reintentar jugada del bot”.' : 'Espera la respuesta del bot antes de seleccionar una pieza negra.')
      return null
    }
    return current
  }

  const attemptMove = async (from: Square, to: Square) => {
    if (collectingPremove) {
      queuePremove(from, to)
      return
    }
    const current = playableGame()
    if (!current) return
    const movingPiece = current.get(from)
    if (!movingPiece || movingPiece.color !== current.turn()) {
      feedback.info('No es el turno de esa pieza', `Juegan ${current.turn() === 'w' ? 'blancas' : 'negras'}. Selecciona una pieza de ese color.`)
      return
    }
    const isLegal = current.moves({ square: from, verbose: true }).some((move) => move.to === to) || (isChess960 && chess960CastlingTargets(current.fen(), current, from).includes(to))
    if (!isLegal) {
      feedback.info('Movimiento no válido', 'Esa casilla no es un destino legal para la pieza seleccionada.')
      return
    }
    if (movingPiece.type === 'p' && (to.endsWith('1') || to.endsWith('8'))) {
      if (autoQueenPromotion) await submitMove(from, to, 'q')
      else setPendingPromotion({ from, to, color: movingPiece.color })
      return
    }
    await submitMove(from, to)
  }

  const cancelPromotion = () => {
    setPendingPromotion(null)
    setSelected(null)
  }


  const selectSquare = async (square: Square) => {
    if (collectingPremove) {
      const targetPiece = game.get(square)
      if (!selected) {
        if (targetPiece?.color === 'w') setSelected(square)
        return
      }
      if (selected === square) {
        setSelected(null)
        return
      }
      if (targetPiece?.color === 'w') {
        setSelected(square)
        return
      }
      queuePremove(selected, square)
      return
    }
    const current = playableGame()
    if (!current) return
    const targetPiece = current.get(square)

    if (!selected) {
      if (targetPiece?.color === current.turn()) setSelected(square)
      else if (targetPiece) feedback.info('No es el turno de esa pieza', `Juegan ${current.turn() === 'w' ? 'blancas' : 'negras'}. Selecciona una pieza de ese color.`)
      return
    }

    if (selected === square) {
      setSelected(null)
      return
    }

    if (targetPiece?.color === current.turn()) {
      setSelected(square)
      return
    }

    const from = selected
    await attemptMove(from, square)
  }

  const gameAction = history.length === 0 ? 'Anular' : 'Abandonar'
  const gameActionMessage = gameAction === 'Anular'
    ? '¿Seguro que deseas suspender la partida?'
    : '¿Seguro que quieres rendirte?'
  const finishLocalPractice = () => {
    if (storageKey && !initialFen && !analysisMode && typeof window !== 'undefined') {
      try { window.localStorage.removeItem(storageKey) } catch { /* Local storage is optional. */ }
    }
    clearPremove()
    setSelected(null)
    setPendingPromotion(null)
    setViewPly(null)
    setAnnulConfirmOpen(false)
    setOutcomeDialogDismissed(false)
    setLocalOutcome(gameAction === 'Anular' ? 'annulled' : 'resigned')
    setRevision((value) => value + 1)
  }

  const startNewPractice = () => {
    const fresh = createChessPosition(initialFen)
    if (storageKey && !initialFen && !analysisMode && typeof window !== 'undefined') window.localStorage.removeItem(storageKey)
    // A fresh bot game must not inherit an in-flight UCI search from the
    // previous game. The next bot turn creates a clean, independent worker.
    botStockfishRef.current?.dispose()
    botStockfishRef.current = null
    setGame(fresh)
    clearPremove()
    setInitialPosition(fresh.fen())
    setSelected(null)
    setPendingPromotion(null)
    setViewPly(null)
    setLocalOutcome(null)
    setOutcomeDialogDismissed(false)
    setActiveSideTab(analysisMode ? 'analysis' : 'moves')
    setAnnulConfirmOpen(false)
    setWhiteSeconds(clock.baseSeconds)
    setBlackSeconds(clock.baseSeconds)
    setRevision((value) => value + 1)
  }

  const changePly = (nextPly: number) => {
    setSelected(null)
    setPendingPromotion(null)
    setViewPly(nextPly >= history.length ? null : Math.max(0, nextPly))
  }

  useEffect(() => {
    const onKeyDown = (event: KeyboardEvent) => {
      const hasOpenDialog = Array.from(document.querySelectorAll<HTMLElement>('[role="dialog"], [role="alertdialog"], .xt-modal, .ui-dialog')).some((dialog) => !dialog.hidden && globalThis.getComputedStyle(dialog).display !== 'none')
      if (canFlipReplayBoard(event, normalizedVariant, hasOpenDialog)) {
        event.preventDefault()
        event.stopImmediatePropagation()
        setOrientation((current) => current === 'w' ? 'b' : 'w')
        return
      }
      const action = replayKeyboardAction(event)
      if (!action) return
      event.preventDefault()
      setSelected(null)
      setPendingPromotion(null)
      const nextPly = replayPlyAfterKeyboardAction(currentPly, history.length, action)
      setViewPly(nextPly >= history.length ? null : nextPly)
    }
    document.addEventListener('keydown', onKeyDown)
    return () => document.removeEventListener('keydown', onKeyDown)
  }, [currentPly, history.length, normalizedVariant])

  const closeOutcomeForReview = () => {
    setOutcomeDialogDismissed(true)
    setActiveSideTab('moves')
  }

  const openInlineAnalysis = () => {
    setOutcomeDialogDismissed(true)
    setActiveSideTab('analysis')
  }

  const statusMessage = analysisMode
    ? 'Modo análisis. La posición final es de solo lectura.'
    : localOutcome === 'annulled'
    ? 'Partida anulada. Inicia una nueva práctica para volver a jugar.'
    : localOutcome === 'resigned'
      ? 'Práctica abandonada. Inicia una nueva práctica para volver a jugar.'
    : localOutcome === 'white-timeout'
      ? 'Se agotó tu tiempo. Gana el bot.'
    : localOutcome === 'black-timeout'
      ? 'Se agotó el tiempo del bot. Ganas la práctica.'
    : localOutcome === 'completed'
      ? gameStatus(game)
    : isBotThinking
      ? premove ? 'El bot está pensando. Premove en cola.' : 'El bot está pensando. Puedes preparar un premove.'
    : isReviewingHistory
    ? `Revisando jugada ${currentPly}/${history.length}. Usa Final para continuar.`
    : game.isGameOver()
    ? gameStatus(game)
    : selected
      ? 'Selecciona una casilla de destino resaltada.'
      : `${gameStatus(game)} Selecciona una pieza del color que juega.`

  const outcomeTitle = localOutcome === 'annulled'
    ? 'Partida anulada'
    : localOutcome === 'resigned'
      ? 'Práctica abandonada'
      : localOutcome === 'white-timeout'
        ? 'Tiempo agotado'
        : localOutcome === 'black-timeout'
          ? 'Victoria por tiempo'
          : game.isCheckmate()
            ? `Jaque mate: ganan ${game.turn() === 'w' ? 'negras' : 'blancas'}`
            : 'Partida finalizada'
  const outcomeDetail = localOutcome === 'annulled'
    ? 'La partida fue suspendida antes de continuar. No se generó resultado competitivo ni se modificó Elo.'
    : localOutcome === 'resigned'
      ? 'La práctica terminó por abandono. No se generó resultado competitivo ni se modificó Elo.'
      : localOutcome === 'white-timeout'
        ? 'El bot gana porque tu reloj llegó a cero. Esta práctica local no modifica Elo.'
        : localOutcome === 'black-timeout'
          ? 'Ganas porque el reloj del bot llegó a cero. Esta práctica local no modifica Elo.'
          : `${gameStatus(game)} La partida contra bot se conserva sólo en este navegador y no modifica Elo.`

  return (
    <section className="practice-game" aria-label="Tablero de práctica" aria-busy={isSubmitting}>
      <div className="practice-board-stage">
        <div className="practice-player"><PracticePlayerAvatar player={blackPlayer} fallback="♚" /><div><strong>{blackPlayer.name}</strong><small>{blackPlayer.detail}</small></div>{opponent && <output aria-label="Reloj del bot">{formatClock(blackSeconds)}</output>}</div>
        <div className={`practice-board-shell practice-variant-${normalizedVariant}`}><SharedChessBoard mode={analysisMode ? "analysis" : "practice"} variant={normalizedVariant} game={displayedGame} orientation={orientation} title={analysisMode ? "Análisis de partida" : "Tablero de ajedrez"} selected={selected} legalTargets={legalTargets} lastMove={lastMove} premove={premove} playerColor="w" disabled={isSubmitting || isReviewingHistory || Boolean(localOutcome) || analysisMode || displayedGame.isGameOver()} onSquareSelect={(square) => { void selectSquare(square) }} onSquareDoubleClick={(square) => { if (premove?.from === square) clearPremove() }} onMoveIntent={analysisMode ? undefined : (from, to) => attemptMove(from, to)} />{normalizedVariant === 'kingofthehill' && <div className="practice-hill-objective" aria-label="Objetivo rey de la colina">♔ Objetivo: lleva tu rey a d4, e4, d5 o e5</div>}</div>
        {pendingPromotion && <ChessPromotionPicker color={pendingPromotion.color} disabled={isSubmitting} onCancel={cancelPromotion} onSelect={(piece) => { if (pendingPromotion.isPremove) { queuePremove(pendingPromotion.from, pendingPromotion.to, piece); setPendingPromotion(null); return } void submitMove(pendingPromotion.from, pendingPromotion.to, piece) }} />}
        <div className="practice-player bottom"><PracticePlayerAvatar player={whitePlayer} fallback="♔" /><div><strong>{whitePlayer.name}</strong><small>{whitePlayer.detail}</small></div>{opponent && <output aria-label="Tu reloj">{formatClock(whiteSeconds)}</output>}</div>
      </div>

      <GameSideTabs
        className="practice-sidepanel"
        ariaLabel="Panel de la partida de práctica"
        initialTab={analysisMode ? 'analysis' : 'moves'}
        activeTab={activeSideTab}
        onTabChange={setActiveSideTab}
        tabs={[
          {
            id: 'moves',
            label: 'Jugadas',
            content: <div className="practice-tab-content practice-moves-tab">
              <div className="practice-actions">
                {!localOutcome && !analysisMode && <button type="button" className="practice-annul" disabled={isSubmitting || isBotThinking} onClick={() => setAnnulConfirmOpen(true)}>{gameAction}</button>}
              </div>
              <nav className="practice-navigation" aria-label="Navegación de jugadas">
                <button type="button" aria-label="Ir al inicio" title="Inicio" disabled={isSubmitting || history.length === 0 || currentPly === 0} onClick={() => changePly(0)}><FontAwesomeIcon icon={faBackwardStep} /></button>
                <button type="button" aria-label="Ver jugada anterior" title="Volver" disabled={isSubmitting || history.length === 0 || currentPly === 0} onClick={() => changePly(currentPly - 1)}><FontAwesomeIcon icon={faChevronLeft} /></button>
                <button type="button" aria-label="Ver jugada siguiente" title="Avanzar" disabled={isSubmitting || history.length === 0 || currentPly === history.length} onClick={() => changePly(currentPly + 1)}><FontAwesomeIcon icon={faChevronRight} /></button>
                <button type="button" aria-label="Ir al final" title="Final" disabled={isSubmitting || history.length === 0 || currentPly === history.length} onClick={() => changePly(history.length)}><FontAwesomeIcon icon={faForwardStep} /></button>
              </nav>
              <div className="practice-status"><FontAwesomeIcon icon={faFlagCheckered} /><div><span>Estado</span><strong>{isSubmitting ? 'Validando jugada…' : botRetryRequired ? 'El bot espera un reintento.' : statusMessage}</strong>{botRetryRequired && <button type="button" className="practice-bot-retry" onClick={() => { void retryBotMove() }}>Reintentar jugada del bot</button>}</div></div>
              <div ref={moveListRef} className="move-list" aria-label="Historial de jugadas">
                {history.length === 0 ? <p>Selecciona una pieza para comenzar.</p> : history.map((move, index) => (
                  <button ref={currentPly === index + 1 ? selectedMoveRef : undefined} key={`${index}-${move}`} type="button" className={currentPly === index + 1 ? 'is-current' : ''} aria-current={currentPly === index + 1 ? 'step' : undefined} onClick={() => changePly(index + 1)}><small>{index % 2 === 0 ? `${Math.floor(index / 2) + 1}.` : '…'}</small>{move}</button>
                ))}
              </div>
            </div>,
          },
          {
            id: 'info',
            label: 'Información',
            content: <div className="practice-tab-content practice-info-tab">
              <button type="button" className="practice-settings-link" disabled={isSubmitting} onClick={() => setSettingsOpen(true)}><FontAwesomeIcon icon={faGear} /> Configurar tablero</button>
              <dl className="practice-game-details">
                <div><dt>Variante</dt><dd>{normalizedVariant}</dd></div>
                <div><dt>Ritmo</dt><dd>{clock.label}</dd></div>
                <div><dt>Blancas</dt><dd>Jugador: {whitePlayer.name}</dd></div>
                <div><dt>Negras</dt><dd>Jugador: {blackPlayer.name}</dd></div>
              </dl>
              {normalizedVariant === 'threecheck' && <section className="practice-threecheck" aria-label="Contador de tres jaques"><strong>3 Jaques</strong><span>Blancas: {checks.white}/3</span><span>Negras: {checks.black}/3</span></section>}
              {normalizedVariant === 'handicap' && initialFen && <section className="practice-handicap-note" aria-label="Posición de hándicap"><strong>Hándicap configurado</strong><span>La partida usa la posición inicial personalizada aprobada.</span></section>}
              <details className="position-details" open={analysisMode}>
                <summary>Datos de la posición</summary>
                <label>FEN<textarea readOnly value={displayedGame.fen()} /></label>
                <label>PGN<textarea readOnly value={displayedGame.pgn()} placeholder="Las jugadas aparecerán aquí." /></label>
              </details>
            </div>,
          },
          {
            id: 'analysis',
            label: 'Análisis',
            content: <section className="practice-tab-content practice-analysis game-analysis-tab" aria-live="polite">
              {activeSideTab === 'analysis' && <ReplayAnalysisWorkspace
                fen={displayedGame.fen()}
                moveCount={history.length}
                selectedPly={currentPly}
                tree={practiceAnalysisTree}
                summary={`Posición ${currentPly}/${history.length}. Navega por las jugadas para analizar otro momento de la práctica.`}
                onSelectPly={changePly}
                actions={localOutcome && onAnalyze ? <button type="button" className="button button-ghost" onClick={() => onAnalyze({ initialFen: initialPosition, fen: game.fen(), pgn: game.pgn(), whitePlayer, blackPlayer })}>Abrir análisis completo de la partida</button> : undefined}
              />}
            </section>,
          },
        ]}
      />
      {annulConfirmOpen && <div className="practice-board-dialog-backdrop" role="presentation"><section className="practice-board-dialog is-game-confirmation" role="alertdialog" aria-modal="true" aria-labelledby="annul-practice-title"><h3 id="annul-practice-title">{gameActionMessage}</h3><p>{gameAction === 'Anular' ? 'La práctica se marcará como anulada y conservará su posición para consulta.' : 'La práctica quedará abandonada y no se podrán realizar más movimientos.'}</p><div className="practice-dialog-actions"><button type="button" onClick={() => setAnnulConfirmOpen(false)}>Cancelar</button><button type="button" className="button button-green" onClick={finishLocalPractice}>{gameAction === 'Anular' ? 'Confirmar anulación' : 'Confirmar abandono'}</button></div></section></div>}
      {localOutcome && !outcomeDialogDismissed && <div className="practice-board-dialog-backdrop" role="presentation"><section className="practice-board-dialog is-game-result" role="alertdialog" aria-modal="true" aria-labelledby="practice-outcome-title"><button type="button" className="practice-result-close" aria-label="Cerrar resultado y revisar la práctica" title="Cerrar y revisar la práctica" onClick={closeOutcomeForReview}><FontAwesomeIcon icon={faXmark} /></button><h3 id="practice-outcome-title">{outcomeTitle}</h3><p>{outcomeDetail}</p><div className="practice-result-actions"><button type="button" className="button button-green" onClick={startNewPractice}>{opponent ? 'Nueva partida contra bot' : 'Nueva práctica'}</button><button type="button" className="button button-green" onClick={openInlineAnalysis}>Analizar</button><button type="button" className="button button-green" onClick={() => onPlay?.()}>Jugar</button><button type="button" onClick={() => onReturn?.()}>Volver</button></div></section></div>}
      <GlobalBoardSettingsDialog open={settingsOpen} onClose={() => setSettingsOpen(false)} />
    </section>
  )
}
