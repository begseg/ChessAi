import { useCallback, useEffect, useLayoutEffect, useMemo, useRef, useState, type KeyboardEvent as ReactKeyboardEvent } from 'react'
import { Link, useLocation, useNavigate, useSearchParams } from 'react-router-dom'
import type { Color, PieceSymbol, Square } from 'chess.js'
import { useFeedback } from '../components/FeedbackDialog'
import { SharedChessBoard } from '../features/chess/SharedChessBoard'
import { AnalysisPositionImportDialog } from '../features/chess/AnalysisPositionImportDialog'
import { analyzeChessPosition, cancelChessAnalysis, type AnalyzeChessPositionResponse } from '../features/chess/chessApi'
import { createChessPosition } from '../features/chess/chessNotation'
import { createReplaySnapshots, downloadChessText, type ReplaySnapshot } from '../features/chess/studyReplay'
import { analysisSourceLabel, clampAnalysisPly, safeAnalysisReturnPath } from '../features/chess/analysisNavigation'
import { clearAnalysisPosition, createAnalysisEditorPosition, getAnalysisPositionOptions, moveAnalysisPiece, placeAnalysisPiece, removeAnalysisPiece, updateAnalysisPositionOptions, validateAnalysisPosition, type AnalysisEditorPiece } from '../features/chess/analysisBoardEditor'
import { analysisVariantFromHeader, importAnalysisFen, importAnalysisPgn, parseAnalysisPgnHeaders, type AnalysisVariant } from '../features/chess/analysisImport'
import { AnalysisMoveTreeList } from '../features/chess/AnalysisMoveTreeList'
import { addAnalysisMove, analysisMoveMainline, analysisMoveSnapshots, canPromoteAnalysisVariation, createAnalysisMoveTree, deleteAnalysisVariation, findAnalysisMoveNode, flattenAnalysisMoveTree, isAnalysisMoveNode, lastAnalysisMoveInLine, parseAnalysisMoveTree, promoteAnalysisVariation, serializeAnalysisMoveTree, siblingAnalysisMove, type AnalysisMoveNode, type AnalysisMoveRoot, type AnalysisMoveTree, type AnalysisMoveTreeMutation } from '../features/chess/analysisMoveTree'
import { buildAnalysisExportPgn, copyAnalysisText } from '../features/chess/analysisExport'
import { buildAnalysisPlayUrl } from '../features/chess/analysisPlay'

const standardFen = 'rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1'

function scoreLabel(score: number) {
  if (Math.abs(score) >= 99_000) return `#${Math.ceil(Math.abs(score) / 100_000)}`
  return `${score > 0 ? '+' : ''}${(score / 100).toFixed(2)}`
}

function explanation(score: number) {
  if (score >= 100) return 'Ventaja para blancas según Stockfish.'
  if (score <= -100) return 'Ventaja para negras según Stockfish.'
  return 'Posición equilibrada según Stockfish.'
}

function compactNumber(value: number) {
  return new Intl.NumberFormat('es-PE', { notation: 'compact', maximumFractionDigits: 1 }).format(value)
}

function isTypingTarget(target: EventTarget | null) {
  return target instanceof HTMLElement && (target.isContentEditable || ['INPUT', 'TEXTAREA', 'SELECT'].includes(target.tagName))
}

function tryParseMoveTree(pgn: string, fen: string) {
  if (!pgn.trim()) return null
  try { return parseAnalysisMoveTree(pgn, fen) }
  catch { return null }
}

function dialogFocusableElements(root: HTMLElement | null) {
  if (!root) return []
  return [...root.querySelectorAll<HTMLElement>('button:not(:disabled), [href], input:not(:disabled), select:not(:disabled), textarea:not(:disabled), summary, [tabindex]:not([tabindex="-1"])')]
    .filter(element => !element.hidden && getComputedStyle(element).display !== 'none' && getComputedStyle(element).visibility !== 'hidden')
}

function trapDialogTab(event: ReactKeyboardEvent<HTMLElement>, root: HTMLElement | null) {
  if (event.key !== 'Tab') return
  const focusable = dialogFocusableElements(root)
  if (!focusable.length) { event.preventDefault(); root?.focus(); return }
  const first = focusable[0]
  const last = focusable[focusable.length - 1]
  if (event.shiftKey && (document.activeElement === first || !root?.contains(document.activeElement))) { event.preventDefault(); last.focus() }
  else if (!event.shiftKey && (document.activeElement === last || !root?.contains(document.activeElement))) { event.preventDefault(); first.focus() }
}

export function PositionAnalysisPage() {
  const feedback = useFeedback()
  const routeNavigate = useNavigate()
  const location = useLocation()
  const [searchParams] = useSearchParams()
  const initialFen = searchParams.get('fen') || standardFen
  const initialPgn = searchParams.get('pgn') || ''
  const analysisSource = searchParams.get('source')
  const sourceLabel = analysisSourceLabel(searchParams.get('source'))
  const returnTo = safeAnalysisReturnPath(searchParams.get('returnTo'))
  const analysisTitle = searchParams.get('title')?.trim().slice(0, 120) || 'Análisis de partida'
  const initialMoveTree = useMemo(() => tryParseMoveTree(initialPgn, initialFen), [initialFen, initialPgn])
  const initialTimeline = useMemo(() => initialMoveTree ? analysisMoveSnapshots(initialMoveTree) : createReplaySnapshots(initialFen, initialPgn) || [{ fen: initialFen, ply: 0, label: 'Posición inicial' }], [initialFen, initialMoveTree, initialPgn])
  const initialSnapshotIndex = clampAnalysisPly(searchParams.get('ply'), initialTimeline.length)
  const initialMoveNodeId = initialSnapshotIndex === 0 ? 'root' : analysisMoveMainline(initialMoveTree ?? { root: { id: 'root', fen: initialFen, ply: 0, parent: null, children: [] }, nodes: [] })[initialSnapshotIndex - 1]?.id ?? 'root'
  const [fen, setFen] = useState(initialFen)
  const [pgn, setPgn] = useState(initialPgn)
  const [lines, setLines] = useState(3)
  const [result, setResult] = useState<AnalyzeChessPositionResponse | null>(null)
  const [engineState, setEngineState] = useState<'thinking' | 'ready' | 'error'>('thinking')
  const [engineError, setEngineError] = useState<string | null>(null)
  const [snapshots, setSnapshots] = useState<ReplaySnapshot[]>(initialTimeline)
  const [snapshotIndex, setSnapshotIndex] = useState(initialSnapshotIndex)
  const [moveTree, setMoveTree] = useState<AnalysisMoveTree | null>(initialMoveTree)
  const [selectedMoveId, setSelectedMoveId] = useState(initialMoveNodeId)
  const [moveFocusToken, setMoveFocusToken] = useState(0)
  const [orientation, setOrientation] = useState<Color>(searchParams.get('orientation') === 'b' ? 'b' : 'w')
  const [editing, setEditing] = useState(false)
  const [editorFen, setEditorFen] = useState(initialFen)
  const [editorPiece, setEditorPiece] = useState<AnalysisEditorPiece | null>(null)
  const [editorSquare, setEditorSquare] = useState<Square | null>(null)
  const [editorEraseMode, setEditorEraseMode] = useState(false)
  const [detachedFromOrigin, setDetachedFromOrigin] = useState(false)
  const [importOpen, setImportOpen] = useState(false)
  const [analysisSquare, setAnalysisSquare] = useState<Square | null>(null)
  const [branchPrompt, setBranchPrompt] = useState<string | null>(null)
  const [pendingPromotion, setPendingPromotion] = useState<{ from: Square; to: Square; pieces: PieceSymbol[] } | null>(null)
  const [candidatePreview, setCandidatePreview] = useState<ReplaySnapshot | null>(null)
  const [exportStatus, setExportStatus] = useState('')
  const [mobilePanel, setMobilePanel] = useState<'analysis' | 'moves' | null>(null)
  const [analysisVariant, setAnalysisVariant] = useState<AnalysisVariant>(() => analysisVariantFromHeader(parseAnalysisPgnHeaders(initialPgn).Variant))
  const requestId = useRef(0)
  const analysisAbort = useRef<AbortController | null>(null)
  const mobileDrawer = useRef<HTMLElement | null>(null)
  const mobileCloseButton = useRef<HTMLButtonElement | null>(null)
  const mobilePreviousFocus = useRef<HTMLElement | null>(null)
  const promotionDialog = useRef<HTMLElement | null>(null)
  const promotionFirstChoice = useRef<HTMLButtonElement | null>(null)
  const promotionPreviousFocus = useRef<HTMLElement | null>(null)
  const closeMobilePanel = useCallback(() => {
    const previousFocus = mobilePreviousFocus.current
    setMobilePanel(null)
    previousFocus?.focus()
    window.setTimeout(() => previousFocus?.focus(), 0)
  }, [])
  const selectedMoveNode = moveTree ? findAnalysisMoveNode(moveTree, selectedMoveId) : null
  const treePositions = useMemo(() => moveTree ? flattenAnalysisMoveTree(moveTree) : [], [moveTree])
  const treePositionIndex = selectedMoveNode ? Math.max(0, treePositions.indexOf(selectedMoveNode)) : 0
  const selectedSnapshot = candidatePreview ?? (selectedMoveNode ? !isAnalysisMoveNode(selectedMoveNode)
    ? { fen: selectedMoveNode.fen, ply: 0, label: 'Posición inicial' }
    : { fen: selectedMoveNode.fen, ply: selectedMoveNode.ply, label: `${selectedMoveNode.moveNumber}${selectedMoveNode.color === 'w' ? '.' : '…'} ${selectedMoveNode.san}`, san: selectedMoveNode.san }
    : snapshots[snapshotIndex] ?? { fen, ply: 0, label: 'Posición inicial' })
  const position = useMemo(() => { try { return createChessPosition(selectedSnapshot.fen) } catch { return null } }, [selectedSnapshot.fen])
  const editorPosition = useMemo(() => {
    if (!editing) return null
    try { return createAnalysisEditorPosition(editorFen) } catch { return null }
  }, [editing, editorFen])
  const displayedPosition = editing ? editorPosition : position
  const editorOptions = useMemo(() => {
    try { return getAnalysisPositionOptions(editorFen) }
    catch { return { turn: 'w' as Color, castling: '' } }
  }, [editorFen])
  const editorValidation = useMemo(() => validateAnalysisPosition(editorFen), [editorFen])
  const analysisTargets = useMemo(() => {
    if (editing || !position || !analysisSquare) return new Set<Square>()
    try { return new Set(position.moves({ square: analysisSquare, verbose: true }).map(move => move.to as Square)) }
    catch { return new Set<Square>() }
  }, [analysisSquare, editing, position])

  useEffect(() => { setAnalysisSquare(null); setPendingPromotion(null) }, [editing, selectedMoveId, snapshotIndex])

  const openSnapshot = useCallback((snapshot: ReplaySnapshot, append = true) => {
    setFen(snapshot.fen)
    setResult(null)
    setEngineError(null)
    if (append) { setCandidatePreview(snapshot); return }
    if (!append) return
  }, [snapshotIndex])

  const goToSnapshot = useCallback((requestedIndex: number) => {
    setCandidatePreview(null)
    const next = Math.max(0, Math.min(snapshots.length - 1, requestedIndex))
    setSnapshotIndex(next)
    openSnapshot(snapshots[next], false)
  }, [openSnapshot, snapshots])

  const goToMoveNode = useCallback((node: AnalysisMoveNode | AnalysisMoveRoot, focus = false) => {
    setCandidatePreview(null)
    setSelectedMoveId(node.id)
    setFen(node.fen)
    setResult(null)
    setEngineError(null)
    if (focus) setMoveFocusToken(value => value + 1)
  }, [])

  const navigateMoveTree = useCallback((direction: 'first' | 'prev' | 'next' | 'last' | 'up' | 'down', focus = false) => {
    if (!moveTree) return
    const current = findAnalysisMoveNode(moveTree, selectedMoveId)
    let target: AnalysisMoveNode | AnalysisMoveRoot = current
    if (direction === 'first') target = moveTree.root
    if (direction === 'prev' && current.parent) target = current.parent
    if (direction === 'next' && current.children[0]) target = current.children[0]
    if (direction === 'last') target = lastAnalysisMoveInLine(current)
    if (direction === 'up') target = siblingAnalysisMove(current, -1)
    if (direction === 'down') target = siblingAnalysisMove(current, 1)
    goToMoveNode(target, focus)
  }, [goToMoveNode, moveTree, selectedMoveId])

  const runAnalysis = useCallback(async (sourceFen: string) => {
    const currentRequest = ++requestId.current
    analysisAbort.current?.abort()
    const controller = new AbortController()
    analysisAbort.current = controller
    setEngineState('thinking')
    setEngineError(null)
    setResult(null)
    try {
      const analysis = await analyzeChessPosition(sourceFen, lines, { variant: analysisVariant, signal: controller.signal, onProgress: progress => { if (currentRequest === requestId.current) setResult(progress) } })
      if (currentRequest !== requestId.current) return
      setResult(analysis)
      setEngineState('ready')
    } catch (error) {
      if (currentRequest !== requestId.current) return
      if (error instanceof DOMException && error.name === 'AbortError') return
      setResult(null)
      setEngineState('error')
      setEngineError('Stockfish no está disponible. Reintenta cuando el motor haya terminado de cargar.')
    }
  }, [analysisVariant, lines])

  useEffect(() => {
    if (editing) return
    if (!position) { setEngineState('error'); setEngineError('El FEN no es válido.'); return }
    const timer = window.setTimeout(() => { void runAnalysis(position.fen()) }, 350)
    return () => { window.clearTimeout(timer); requestId.current++; analysisAbort.current?.abort() }
  }, [editing, position, runAnalysis])

  useEffect(() => () => { analysisAbort.current?.abort(); cancelChessAnalysis('La vista de análisis se cerró.') }, [])

  const mobilePanelOpen = mobilePanel !== null
  useLayoutEffect(() => {
    if (!mobilePanelOpen) return
    const previousFocus = mobilePreviousFocus.current ?? (document.activeElement instanceof HTMLElement ? document.activeElement : null)
    mobilePreviousFocus.current = previousFocus
    const previousOverflow = document.body.style.overflow
    document.body.style.overflow = 'hidden'
    mobileCloseButton.current?.focus()
    const focusTimer = window.setTimeout(() => mobileCloseButton.current?.focus(), 0)
    const closeOnEscape = (event: KeyboardEvent) => { if (event.key === 'Escape') { event.preventDefault(); closeMobilePanel() } }
    window.addEventListener('keydown', closeOnEscape)
    return () => {
      window.clearTimeout(focusTimer)
      document.body.style.overflow = previousOverflow
      window.removeEventListener('keydown', closeOnEscape)
      previousFocus?.focus()
      if (mobilePreviousFocus.current === previousFocus) mobilePreviousFocus.current = null
    }
  }, [closeMobilePanel, mobilePanelOpen])

  const promotionOpen = pendingPromotion !== null
  useEffect(() => {
    if (!promotionOpen) return
    promotionPreviousFocus.current = document.activeElement instanceof HTMLElement ? document.activeElement : null
    const previousOverflow = document.body.style.overflow
    document.body.style.overflow = 'hidden'
    const focusTimer = window.setTimeout(() => promotionFirstChoice.current?.focus(), 0)
    const closeOnEscape = (event: KeyboardEvent) => { if (event.key === 'Escape') { event.preventDefault(); setPendingPromotion(null) } }
    window.addEventListener('keydown', closeOnEscape)
    return () => {
      window.clearTimeout(focusTimer)
      document.body.style.overflow = previousOverflow
      window.removeEventListener('keydown', closeOnEscape)
      promotionPreviousFocus.current?.focus()
      promotionPreviousFocus.current = null
    }
  }, [promotionOpen])

  const deleteEditorPiece = useCallback((square = editorSquare) => {
    if (!square) return
    try { setEditorFen(current => removeAnalysisPiece(current, square)); setEditorSquare(null) }
    catch { feedback.error('No se pudo borrar la pieza', 'La posición editable no pudo actualizarse.') }
  }, [editorSquare, feedback])

  useEffect(() => {
    const onKeyDown = (event: KeyboardEvent) => {
      if (isTypingTarget(event.target) || event.ctrlKey || event.metaKey || event.altKey) return
      if (editing) {
        if (event.key === 'Escape') { event.preventDefault(); setEditing(false); setEditorSquare(null); setEditorPiece(null); setEditorEraseMode(false) }
        if ((event.key === 'Delete' || event.key === 'Backspace') && editorSquare) { event.preventDefault(); deleteEditorPiece() }
        return
      }
      const commands: Record<string, () => void> = {
        ArrowLeft: () => moveTree ? navigateMoveTree('prev', true) : goToSnapshot(snapshotIndex - 1),
        ArrowRight: () => moveTree ? navigateMoveTree('next', true) : goToSnapshot(snapshotIndex + 1),
        ArrowUp: () => moveTree ? navigateMoveTree('up', true) : undefined,
        ArrowDown: () => moveTree ? navigateMoveTree('down', true) : undefined,
        Home: () => moveTree ? navigateMoveTree('first', true) : goToSnapshot(0),
        End: () => moveTree ? navigateMoveTree('last', true) : goToSnapshot(snapshots.length - 1),
        f: () => setOrientation(value => value === 'w' ? 'b' : 'w'), F: () => setOrientation(value => value === 'w' ? 'b' : 'w'),
      }
      const command = commands[event.key]
      if (!command) return
      event.preventDefault(); command()
    }
    window.addEventListener('keydown', onKeyDown)
    return () => window.removeEventListener('keydown', onKeyDown)
  }, [deleteEditorPiece, editing, editorSquare, goToSnapshot, moveTree, navigateMoveTree, snapshotIndex, snapshots.length])

  const reset = () => {
    setFen(initialFen); setPgn(initialPgn)
    const timeline = initialMoveTree ? analysisMoveSnapshots(initialMoveTree) : createReplaySnapshots(initialFen, initialPgn)
    setSnapshots(timeline.length ? timeline : [{ fen: initialFen, ply: 0, label: 'Posición inicial' }])
    setSnapshotIndex(initialSnapshotIndex); setResult(null); setEngineError(null); setOrientation(searchParams.get('orientation') === 'b' ? 'b' : 'w')
    setMoveTree(initialMoveTree); setSelectedMoveId(initialMoveNodeId); setMoveFocusToken(0); setCandidatePreview(null)
    setEditing(false); setEditorSquare(null); setEditorPiece(null); setEditorEraseMode(false); setDetachedFromOrigin(false); setImportOpen(false); setExportStatus('')
    setAnalysisVariant(analysisVariantFromHeader(parseAnalysisPgnHeaders(initialPgn).Variant))
  }

  const playFromPosition = () => {
    const validation = validateAnalysisPosition(selectedSnapshot.fen)
    if (!validation.valid) {
      feedback.validation('Posición no válida', 'Corrige la posición antes de iniciar una partida.')
      return
    }
    routeNavigate(buildAnalysisPlayUrl(selectedSnapshot.fen, analysisVariant, `${location.pathname}${location.search}`))
  }

  const beginEditing = () => { setEditorFen(selectedSnapshot.fen); setEditorSquare(null); setEditorPiece(null); setEditorEraseMode(false); setEditing(true) }
  const cancelEditing = () => { setEditing(false); setEditorSquare(null); setEditorPiece(null); setEditorEraseMode(false) }
  const confirmDetach = async () => {
    const mustDetach = !detachedFromOrigin && ['replay', 'practice', 'tournament'].includes(analysisSource ?? '')
    if (!mustDetach) return true
    return feedback.confirm('Crear análisis independiente', 'La partida guardada no se modificará. Se abrirá un análisis independiente con la nueva posición.', { confirmLabel: 'Continuar', cancelLabel: 'Cancelar' })
  }
  const applyTreeMutation = useCallback((mutation: AnalysisMoveTreeMutation, sourcePgn = pgn) => {
    const selected = findAnalysisMoveNode(mutation.tree, mutation.selectedId)
    const timeline = analysisMoveSnapshots(mutation.tree)
    setMoveTree(mutation.tree); setSelectedMoveId(mutation.selectedId); setFen(selected.fen)
    setPgn(serializeAnalysisMoveTree(mutation.tree, sourcePgn)); setSnapshots(timeline); setSnapshotIndex(Math.max(0, timeline.length - 1))
    setResult(null); setEngineError(null); setDetachedFromOrigin(true); setAnalysisSquare(null); setBranchPrompt(null)
  }, [pgn])
  const commitAnalysisMove = useCallback(async (from: Square, to: Square, promotion?: PieceSymbol) => {
    if (!position || editing || candidatePreview) return
    if (!await confirmDetach()) return
    try {
      const baseTree = moveTree ?? createAnalysisMoveTree(position.fen())
      const parentId = moveTree ? selectedMoveId : 'root'
      const mutation = addAnalysisMove(baseTree, parentId, from, to, promotion)
      applyTreeMutation(mutation)
      setBranchPrompt(mutation.changed ? 'Variante registrada en el árbol local del análisis.' : 'La variante ya existía; se abrió su posición.')
    } catch (error) {
      feedback.validation('Jugada no válida', error instanceof Error ? error.message : 'No se pudo añadir la jugada al análisis.')
      setAnalysisSquare(null)
    }
  }, [applyTreeMutation, candidatePreview, confirmDetach, editing, feedback, moveTree, position, selectedMoveId])
  const requestAnalysisMove = useCallback((from: Square, to: Square) => {
    if (!position) return
    const candidates = position.moves({ square: from, verbose: true }).filter(move => move.to === to)
    if (!candidates.length) { setAnalysisSquare(null); return }
    const promotions = [...new Set(candidates.map(move => move.promotion).filter((piece): piece is PieceSymbol => Boolean(piece)))]
    if (promotions.length > 1) { setPendingPromotion({ from, to, pieces: promotions }); return }
    void commitAnalysisMove(from, to, promotions[0])
  }, [commitAnalysisMove, position])
  const selectAnalysisSquare = (square: Square) => {
    if (!position || editing) return
    if (analysisSquare && analysisTargets.has(square)) { requestAnalysisMove(analysisSquare, square); return }
    const piece = position.get(square)
    setAnalysisSquare(piece?.color === position.turn() ? square : null)
  }
  const prepareVariation = useCallback((node: AnalysisMoveNode | AnalysisMoveRoot) => {
    const target = isAnalysisMoveNode(node) ? node.parent : node
    const targetLabel = isAnalysisMoveNode(target) ? `${target.moveNumber}${target.color === 'w' ? '.' : '…'} ${target.san}` : 'la posición inicial'
    goToMoveNode(target, true); setBranchPrompt(`Haz una jugada desde ${targetLabel} para crear la variante.`)
  }, [goToMoveNode])
  const promoteVariation = useCallback((node: AnalysisMoveNode) => {
    if (!moveTree || !canPromoteAnalysisVariation(node)) return
    const mutation = promoteAnalysisVariation(moveTree, node.id)
    applyTreeMutation(mutation)
    setBranchPrompt('Variante promovida a línea principal; el PGN local fue actualizado.')
  }, [applyTreeMutation, moveTree])
  const removeVariation = useCallback(async (node: AnalysisMoveNode) => {
    if (!moveTree) return
    if (!await feedback.confirm('¿Eliminar esta rama?', `Se eliminarán ${node.moveNumber}${node.color === 'w' ? '.' : '…'} ${node.san} y todas sus continuaciones del análisis local.`, { confirmLabel: 'Eliminar rama', cancelLabel: 'Conservar' })) return
    const mutation = deleteAnalysisVariation(moveTree, node.id)
    applyTreeMutation(mutation)
    setMoveFocusToken(value => value + 1)
    setBranchPrompt('Rama eliminada. La selección volvió a la última posición válida.')
  }, [applyTreeMutation, feedback, moveTree])
  const applyEditing = async () => {
    if (!editorValidation.valid) { feedback.validation('No se pudo aplicar la posición', editorValidation.errors.join(' ')); return }
    if (!await confirmDetach()) return
    try {
      const appliedFen = createChessPosition(editorFen).fen()
      setFen(appliedFen); setPgn(''); setSnapshots([{ fen: appliedFen, ply: 0, label: 'Posición configurada' }]); setSnapshotIndex(0); setMoveTree(null); setSelectedMoveId('root')
      setResult(null); setEngineError(null); setDetachedFromOrigin(true); cancelEditing()
      feedback.success('Posición aplicada', 'El análisis continúa sobre una copia local; la partida original no fue modificada.', 2200)
    } catch { feedback.validation('No se pudo aplicar la posición', 'La posición no cumple las reglas necesarias para iniciar el análisis.') }
  }

  const editSquare = (square: Square) => {
    try {
      if (editorEraseMode) { setEditorFen(current => removeAnalysisPiece(current, square)); setEditorSquare(null); return }
      if (editorPiece) { setEditorFen(current => placeAnalysisPiece(current, square, editorPiece)); setEditorSquare(square); return }
      if (editorSquare) {
        if (editorSquare === square) { setEditorSquare(null); return }
        setEditorFen(current => moveAnalysisPiece(current, editorSquare, square)); setEditorSquare(null); return
      }
      if (editorPosition?.get(square)) setEditorSquare(square)
    } catch { feedback.error('No se pudo editar la casilla', 'La pieza no pudo colocarse en esa posición.') }
  }
  const moveEditorPiece = (from: Square, to: Square) => {
    try { setEditorFen(current => moveAnalysisPiece(current, from, to)); setEditorSquare(null) }
    catch { feedback.error('No se pudo mover la pieza', 'La posición editable no pudo actualizarse.') }
  }
  const selectEditorPiece = (piece: { color: Color; type: PieceSymbol }) => {
    setEditorPiece(current => current?.color === piece.color && current.type === piece.type ? null : piece); setEditorSquare(null); setEditorEraseMode(false)
  }
  const clearEditorBoard = async () => {
    if (!await feedback.confirm('¿Vaciar el tablero?', 'Se retirarán todas las piezas del borrador actual. Podrás usar Inicial o Cancelar para recuperarlas.', { confirmLabel: 'Vaciar', cancelLabel: 'Conservar' })) return
    setEditorFen(current => clearAnalysisPosition(current)); setEditorPiece(null); setEditorSquare(null); setEditorEraseMode(false)
  }
  const restoreInitialEditor = () => { setEditorFen(standardFen); setEditorPiece(null); setEditorSquare(null); setEditorEraseMode(false) }
  const updateEditorOptions = (next: { turn?: Color; castling?: string }) => {
    setEditorFen(current => updateAnalysisPositionOptions(current, { turn: next.turn ?? editorOptions.turn, castling: next.castling ?? editorOptions.castling }))
  }

  const applyImportedFen = async (source: string) => {
    const importedFen = importAnalysisFen(source)
    if (!await confirmDetach()) return false
    setFen(importedFen); setPgn(''); setSnapshots([{ fen: importedFen, ply: 0, label: 'Posición importada' }]); setSnapshotIndex(0); setMoveTree(null); setSelectedMoveId('root')
    setResult(null); setEngineError(null); setAnalysisVariant('standard'); setDetachedFromOrigin(true); setEditing(false)
    feedback.success('FEN importado', 'La posición se abrió en un análisis independiente.', 1800)
    return true
  }
  const applyImportedPgn = async (source: string) => {
    const imported = importAnalysisPgn(source, standardFen)
    if (!await confirmDetach()) return false
    const last = imported.snapshots[imported.snapshots.length - 1]
    const lastMainline = analysisMoveMainline(imported.moveTree).at(-1)
    setFen(imported.initialFen); setPgn(imported.source); setSnapshots(imported.snapshots); setSnapshotIndex(imported.snapshots.length - 1); setMoveTree(imported.moveTree); setSelectedMoveId(lastMainline?.id ?? 'root')
    setResult(null); setEngineError(null); setAnalysisVariant(imported.variant); setDetachedFromOrigin(true); setEditing(false)
    if (last) setFen(last.fen)
    feedback.success('PGN importado', `${imported.snapshots.length - 1} jugada(s) cargada(s). Comentarios y variantes quedaron preservados en el PGN original.`, 2200)
    return true
  }

  const visibleFen = editing ? editorFen : selectedSnapshot.fen
  const navigationIndex = moveTree ? treePositionIndex : snapshotIndex
  const navigationTotal = moveTree ? treePositions.length : snapshots.length
  const canNavigateBack = moveTree ? Boolean(selectedMoveNode?.parent) : snapshotIndex > 0
  const canNavigateForward = moveTree ? Boolean(selectedMoveNode?.children[0]) : snapshotIndex < snapshots.length - 1
  const navigate = (direction: 'first' | 'prev' | 'next' | 'last') => {
    if (moveTree) navigateMoveTree(direction)
    else if (direction === 'first') goToSnapshot(0)
    else if (direction === 'prev') goToSnapshot(snapshotIndex - 1)
    else if (direction === 'next') goToSnapshot(snapshotIndex + 1)
    else goToSnapshot(snapshots.length - 1)
  }
  const exportFen = () => {
    try {
      downloadChessText('analisis.fen', visibleFen, 'text/plain;charset=utf-8')
      setExportStatus('FEN exportado correctamente.')
      feedback.success('FEN exportado', 'La posición visible se descargó en formato FEN.', 1500)
    } catch { setExportStatus('No se pudo exportar el FEN.'); feedback.error('No se pudo exportar el FEN', 'El navegador no permitió crear la descarga.') }
  }
  const exportPgn = () => {
    try {
      const content = buildAnalysisExportPgn({ tree: moveTree, sourcePgn: pgn, positionFen: visibleFen, variant: analysisVariant, title: analysisTitle, preserveSourceResult: !detachedFromOrigin })
      downloadChessText('analisis.pgn', content, 'application/x-chess-pgn;charset=utf-8')
      setExportStatus('PGN completo exportado correctamente.')
      feedback.success('PGN exportado', 'Se incluyeron cabeceras, posición inicial y todas las variantes del análisis.', 1800)
    } catch { setExportStatus('No se pudo exportar el PGN.'); feedback.error('No se pudo exportar el PGN', 'Revisa que la posición y sus variantes sean válidas.') }
  }
  const copyFen = async () => {
    try {
      await copyAnalysisText(visibleFen)
      setExportStatus('FEN copiado al portapapeles.')
      feedback.success('FEN copiado', 'La posición actual está lista para pegarse.', 1500)
    } catch { setExportStatus('No se pudo copiar el FEN.'); feedback.error('No se pudo copiar el FEN', 'Usa Exportar FEN para guardar la posición.') }
  }

  return <div className="legacy-analysis-shell"><main className="page-container legacy-analysis-page">
    <header className="legacy-analysis-header"><Link className="button button-ghost button-small" to={returnTo}>← Volver</Link><div><span className="eyebrow">{sourceLabel}</span><h1>{analysisTitle}</h1><p>Stockfish 19 Lite · MultiPV local · no modifica ninguna partida.</p></div></header>
    <div className="legacy-analysis-layout">
      <section className={`legacy-analysis-board-panel${editing ? ' is-editing' : ''}`}>
        <div className="legacy-analysis-eval" role={editing ? 'status' : 'meter'} aria-label={editing ? 'Edición de posición' : 'Evaluación de la posición'} aria-valuemin={editing ? undefined : -1000} aria-valuemax={editing ? undefined : 1000} aria-valuenow={editing || !result ? undefined : Math.max(-1000, Math.min(1000, result.evaluationCentipawns))} aria-valuetext={editing ? undefined : result ? scoreLabel(result.evaluationCentipawns) : 'Evaluación pendiente'}><span style={{ height: `${editing ? 50 : result ? Math.max(8, Math.min(92, 50 + result.evaluationCentipawns / 30)) : 50}%` }} /><strong>{editing ? 'EDITAR' : result ? scoreLabel(result.evaluationCentipawns) : '…'}</strong></div>
        {displayedPosition ? <SharedChessBoard mode="analysis" variant={analysisVariant} game={displayedPosition} orientation={orientation} title={editing ? 'Editor de posición de análisis' : 'Tablero de análisis'} selected={editing ? editorSquare : analysisSquare} legalTargets={editing ? undefined : analysisTargets} disabled={Boolean(candidatePreview)} editorPalette={editing ? { selectedPiece: editorPiece, onPieceSelect: selectEditorPiece } : undefined} onSquareSelect={editing ? editSquare : selectAnalysisSquare} onSquareDoubleClick={editing ? deleteEditorPiece : undefined} onMoveIntent={editing ? moveEditorPiece : requestAnalysisMove} /> : <div className="analysis-board-error" role="alert">El FEN no es válido.</div>}
        {candidatePreview && <div className="analysis-candidate-preview" role="status"><div><strong>Vista previa del motor</strong><span>{candidatePreview.label}</span></div><button className="button button-ghost button-small" type="button" onClick={() => { setCandidatePreview(null); setResult(null) }}>Volver al nodo</button></div>}
        {editing ? <section className="analysis-position-editor" aria-label="Configuración de posición">
          <div className="analysis-editor-toolbar"><div><strong id="analysis-position-editor-title">Configurar posición</strong><small>Selecciona una pieza y una casilla. También puedes mover por dos clics o arrastre.</small></div><button className={`button button-ghost button-small${editorEraseMode ? ' is-active' : ''}`} aria-pressed={editorEraseMode} type="button" onClick={() => { setEditorEraseMode(value => !value); setEditorPiece(null); setEditorSquare(null) }}>Borrar pieza</button><button className="button button-ghost button-small" type="button" onClick={() => void clearEditorBoard()}>Vaciar</button><button className="button button-ghost button-small" type="button" onClick={restoreInitialEditor}>Inicial</button></div>
          <div className="analysis-position-options"><label>Inician<select aria-label="Turno de la posición" value={editorOptions.turn} onChange={event => updateEditorOptions({ turn: event.target.value as Color })}><option value="w">Blancas</option><option value="b">Negras</option></select></label><fieldset><legend>Enroques permitidos</legend>{[{ value: 'K', label: 'Blanco corto' }, { value: 'Q', label: 'Blanco largo' }, { value: 'k', label: 'Negro corto' }, { value: 'q', label: 'Negro largo' }].map(option => <label key={option.value}><input type="checkbox" checked={editorOptions.castling.includes(option.value)} onChange={event => { const rights = event.target.checked ? `${editorOptions.castling}${option.value}` : editorOptions.castling.replace(option.value, ''); updateEditorOptions({ castling: rights }) }} />{option.label}</label>)}</fieldset></div>
          <div className={`analysis-position-validation${editorValidation.valid ? ' is-valid' : ' is-error'}`} role="status" aria-live="polite">{editorValidation.errors.map(message => <p key={message}>{message}</p>)}{editorValidation.warnings.map(message => <p className="is-warning" key={message}>{message}</p>)}{editorValidation.valid && !editorValidation.warnings.length && <p>Posición válida para analizar.</p>}</div>
          <div className="analysis-position-footer"><button className="button button-ghost button-small" type="button" onClick={cancelEditing}>Volver</button><button className="button button-green button-small" type="button" disabled={!editorValidation.valid} onClick={() => void applyEditing()}>Aplicar posición</button></div>
        </section> : <><div className="legacy-analysis-controls"><div className="analysis-controls-primary"><button className="button button-green" type="button" aria-label="Jugar una partida" onClick={playFromPosition}><span aria-hidden="true">▶</span> Jugar</button><button className="button button-ghost" type="button" onClick={() => setImportOpen(true)}><span aria-hidden="true">↥</span> Importar posición</button><button className="button button-ghost" type="button" onClick={exportPgn}><span aria-hidden="true">⇩</span> Exportar PGN</button><button className="button button-ghost" type="button" onClick={() => void copyFen()}><span aria-hidden="true">▣</span> Copiar FEN</button></div><div className="analysis-controls-secondary"><button className="button button-ghost" type="button" aria-label="Editar posición" onClick={beginEditing}><span className="analysis-control-switch" aria-hidden="true" /> Configurar posición</button><button className="button button-ghost" type="button" onClick={() => setOrientation(value => value === 'w' ? 'b' : 'w')}><span aria-hidden="true">⟳</span> Girar tablero</button><details className="analysis-more-controls"><summary>Más opciones</summary><div><button className="button button-ghost" type="button" onClick={exportFen}>Exportar FEN</button><button className="button button-ghost" type="button" onClick={reset}>Restablecer</button></div></details></div></div>{exportStatus && <p className="analysis-export-status" role="status" aria-live="polite">{exportStatus}</p>}{branchPrompt && <div className="analysis-branch-prompt" role="status"><span>{branchPrompt}</span><button type="button" aria-label="Cancelar creación de variante" onClick={() => setBranchPrompt(null)}>×</button></div>}</>}
        <p className="analysis-keyboard-help">Atajos: ←/→ anterior y siguiente · ↑/↓ variantes · Inicio/Fin extremos · F gira el tablero{editing ? ' · Esc cancela · Supr elimina' : ''}.</p>
        {!editing && <p className="analysis-import-summary"><strong>Formato:</strong> {analysisVariant === 'standard' ? 'Estándar' : analysisVariant} · {pgn ? 'PGN cargado' : 'Posición FEN'}</p>}
      </section>
      {mobilePanel && <div className="analysis-mobile-backdrop" role="presentation" aria-hidden="true" onMouseDown={closeMobilePanel} />}
      <aside ref={mobileDrawer} tabIndex={mobilePanel ? -1 : undefined} onKeyDown={event => { if (mobilePanel) trapDialogTab(event, mobileDrawer.current) }} className={`legacy-analysis-side${mobilePanel ? ' is-mobile-open' : ''}`} role={mobilePanel ? 'dialog' : undefined} aria-modal={mobilePanel ? 'true' : undefined} aria-labelledby={mobilePanel ? 'analysis-mobile-drawer-title' : undefined}>
        <div className="analysis-mobile-drawer-header"><strong id="analysis-mobile-drawer-title">{mobilePanel === 'moves' ? 'Panel de jugadas' : 'Panel de análisis'}</strong><button ref={mobileCloseButton} type="button" aria-label="Cerrar panel" onClick={closeMobilePanel}>×</button></div>
        <section className={`legacy-analysis-panel${mobilePanel === 'moves' ? ' is-mobile-panel-hidden' : ''}`}>
          <header><h2>Análisis</h2><span aria-live="polite" className={`analysis-engine-state ${engineState}`}>{editing ? 'Edición local' : engineState === 'thinking' ? `Analizando${result?.depth ? ` · p${result.depth}` : '…'}` : engineState === 'ready' ? (result?.fallback ? 'Respaldo local' : result?.cacheHit ? 'Resultado en caché' : 'Stockfish activo') : 'Motor no disponible'}</span></header>
          <label className="analysis-multipv">Líneas candidatas<select aria-label="Líneas candidatas" value={lines} onChange={event => setLines(Number(event.target.value))}>{[1, 2, 3, 4, 5].map(value => <option key={value} value={value}>{value}</option>)}</select></label>
          {position && !editing && <button className="button button-ghost button-small analysis-run" type="button" onClick={() => void runAnalysis(position.fen())}>Analizar posición</button>}
          {!editing && engineState === 'thinking' && !result && <p className="analysis-thinking">Cargando el motor local…</p>}
          {!editing && engineError && <div className="analysis-engine-error"><p>{engineError}</p>{position && <button className="button button-ghost button-small" type="button" onClick={() => void runAnalysis(position.fen())}>Reintentar</button>}</div>}
          {!editing && result && <>
            <div className="analysis-engine-summary"><p className="analysis-score"><strong>{result.mateIn != null ? `${result.mateIn >= 0 ? '+' : '-'}M${Math.abs(result.mateIn)}` : scoreLabel(result.evaluationCentipawns)}</strong><span>{result.evaluator} · profundidad {result.depth}{result.progress?.nodes ? ` · ${compactNumber(result.progress.nodes)} nodos` : ''}{result.progress?.nps ? ` · ${compactNumber(result.progress.nps)} nps` : ''}</span></p>{result.statusMessage ? <p className="analysis-terminal-message">{result.statusMessage}</p> : <p>{explanation(result.evaluationCentipawns)}</p>}</div>
            {result.wdl && <div className="analysis-wdl" aria-label={`Probabilidad: blancas ${result.wdl.white}%, tablas ${result.wdl.draw}%, negras ${result.wdl.black}%`}><div className="is-white" style={{ width: `${result.wdl.white}%` }} /><div className="is-draw" style={{ width: `${result.wdl.draw}%` }} /><div className="is-black" style={{ width: `${result.wdl.black}%` }} /><small><span>Blancas {result.wdl.white}%</span><span>Tablas {result.wdl.draw}%</span><span>Negras {result.wdl.black}%</span></small></div>}
            {result.fallback && <p className="analysis-fallback-note">Diagnóstico: el worker de Stockfish no respondió; la posición sigue disponible con evaluación material local.</p>}
            <ol className="analysis-engine-lines">{result.lines.map((line, index) => <li key={`${index}-${line.san}-${line.fenAfter}`}><div className="analysis-engine-line-main"><span>{line.mateIn != null ? `${line.mateIn >= 0 ? '+' : '-'}M${Math.abs(line.mateIn)}` : scoreLabel(line.evaluationCentipawns)}</span><strong>{line.san}</strong><small>{line.principalVariation || line.san}{line.depth ? ` · p${line.depth}` : ''}</small></div><div className="analysis-engine-line-actions"><button className="button button-ghost button-small" type="button" aria-label="Ver posición" onClick={() => openSnapshot({ fen: line.fenAfter, ply: snapshots.length, label: `Candidata ${index + 1}: ${line.san}`, san: line.san })}>Ver</button>{line.from && line.to && !candidatePreview && <button className="button button-green button-small" type="button" aria-label="Añadir variante" onClick={() => void commitAnalysisMove(line.from as Square, line.to as Square, line.promotion as PieceSymbol | undefined)}>Añadir</button>}</div></li>)}</ol>
          </>}
        </section>
        <section className={`legacy-analysis-panel analysis-moves-panel${mobilePanel === 'analysis' ? ' is-mobile-panel-hidden' : ''}`}>
          <header><h2>Jugadas</h2><span>Posición {navigationIndex + 1}/{navigationTotal}</span></header>
           <nav className="replay-controls" aria-label="Navegación de jugadas">
             <button type="button" className="button button-ghost" aria-label="Inicio" aria-keyshortcuts="Home" disabled={editing || !canNavigateBack} onClick={() => navigate('first')}>⏮</button>
             <button type="button" className="button button-ghost" aria-label="Anterior" aria-keyshortcuts="ArrowLeft" disabled={editing || !canNavigateBack} onClick={() => navigate('prev')}>◀</button>
             <button type="button" className="button button-ghost" aria-label="Siguiente" aria-keyshortcuts="ArrowRight" disabled={editing || !canNavigateForward} onClick={() => navigate('next')}>▶</button>
             <button type="button" className="button button-ghost" aria-label="Final" aria-keyshortcuts="End" disabled={editing || !canNavigateForward} onClick={() => navigate('last')}>⏭</button>
           </nav>
           <div className="analysis-variation-toolbar" role="toolbar" aria-label="Gestión de variantes"><button className="button button-ghost button-small" type="button" disabled={editing || !selectedMoveNode} onClick={() => selectedMoveNode && prepareVariation(selectedMoveNode)}>Agregar variante</button><button className="button button-ghost button-small" type="button" disabled={editing || !selectedMoveNode || !canPromoteAnalysisVariation(selectedMoveNode)} onClick={() => selectedMoveNode && isAnalysisMoveNode(selectedMoveNode) && promoteVariation(selectedMoveNode)}>Promover</button><button className="button button-ghost button-small is-danger" type="button" disabled={editing || !selectedMoveNode || !isAnalysisMoveNode(selectedMoveNode)} onClick={() => selectedMoveNode && isAnalysisMoveNode(selectedMoveNode) && void removeVariation(selectedMoveNode)}>Eliminar</button></div>
          {moveTree ? <AnalysisMoveTreeList tree={moveTree} selectedId={selectedMoveId} disabled={editing} focusToken={moveFocusToken} onSelect={goToMoveNode} onAddVariation={prepareVariation} onPromote={promoteVariation} onDelete={node => void removeVariation(node)} /> : snapshots.length > 1 ? <ol className="study-move-list" aria-label="Jugadas cargadas">{snapshots.slice(1).map((snapshot, index) => <li key={`${snapshot.ply}-${snapshot.fen}`}><button type="button" disabled={editing} className={snapshotIndex === index + 1 ? 'is-current' : ''} aria-current={snapshotIndex === index + 1 ? 'step' : undefined} onClick={() => goToSnapshot(index + 1)}>{snapshot.label}</button></li>)}</ol> : <p className="analysis-empty-moves">Mueve una pieza en el tablero para iniciar el árbol del análisis.</p>}
          {moveTree && (moveTree.root.children.length > 1 || moveTree.nodes.some(node => node.children.length > 1)) && <p className="analysis-variation-help">↑/↓ cambia entre variantes del mismo punto.</p>}
          <details className="position-details"><summary>Datos de la posición</summary><label>FEN actual<textarea readOnly value={visibleFen} /></label><label>PGN registrado<textarea readOnly value={pgn || 'Sin PGN cargado'} /></label></details>
        </section>
      </aside>
    </div>
    {!editing && <nav className="analysis-mobile-actions" aria-label="Acciones del análisis">
      <button type="button" className={mobilePanel === 'analysis' ? 'is-active' : ''} aria-pressed={mobilePanel === 'analysis'} onClick={event => { if (mobilePanel === 'analysis') { closeMobilePanel(); return } mobilePreviousFocus.current = event.currentTarget; setMobilePanel('analysis') }}><span aria-hidden="true">♟</span><strong>Análisis</strong></button>
      <button type="button" className={mobilePanel === 'moves' ? 'is-active' : ''} aria-pressed={mobilePanel === 'moves'} onClick={event => { if (mobilePanel === 'moves') { closeMobilePanel(); return } mobilePreviousFocus.current = event.currentTarget; setMobilePanel('moves') }}><span aria-hidden="true">☷</span><strong>Jugadas</strong></button>
      <button type="button" onClick={playFromPosition}><span aria-hidden="true">▶</span><strong>Jugar</strong></button>
      <button type="button" onClick={exportPgn}><span aria-hidden="true">⇩</span><strong>PGN</strong></button>
      <button type="button" onClick={() => void copyFen()}><span aria-hidden="true">⧉</span><strong>FEN</strong></button>
      <button type="button" onClick={() => { setMobilePanel(null); beginEditing() }}><span aria-hidden="true">✎</span><strong>Posición</strong></button>
    </nav>}
    <AnalysisPositionImportDialog open={importOpen} onClose={() => setImportOpen(false)} onImportFen={applyImportedFen} onImportPgn={applyImportedPgn} />
    {pendingPromotion && <div className="analysis-promotion-backdrop" role="presentation"><section ref={promotionDialog} tabIndex={-1} onKeyDown={event => trapDialogTab(event, promotionDialog.current)} className="analysis-promotion-dialog" role="dialog" aria-modal="true" aria-labelledby="analysis-promotion-title" aria-describedby="analysis-promotion-description"><h2 id="analysis-promotion-title">Elige la promoción</h2><p id="analysis-promotion-description">La pieza seleccionada se añadirá a esta variante.</p><div>{pendingPromotion.pieces.map((piece, index) => <button ref={index === 0 ? promotionFirstChoice : undefined} key={piece} type="button" aria-label={`Promover a ${{ q: 'dama', r: 'torre', b: 'alfil', n: 'caballo', p: 'peón', k: 'rey' }[piece]}`} onClick={() => { const pending = pendingPromotion; setPendingPromotion(null); void commitAnalysisMove(pending.from, pending.to, piece) }}>{{ q: '♛', r: '♜', b: '♝', n: '♞', p: '♟', k: '♚' }[piece]}</button>)}</div><button className="button button-ghost" type="button" onClick={() => setPendingPromotion(null)}>Cancelar</button></section></div>}
  </main></div>
}
