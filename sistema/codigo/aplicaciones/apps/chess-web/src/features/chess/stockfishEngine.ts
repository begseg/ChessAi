import { Chess, type Move } from 'chess.js'
import type { AnalyzeChessPositionOptions, AnalyzeChessPositionResponse } from './chessApi'

export type StockfishBotProfile = { level: number; depth: number; movetime: number; multipv: number }
export type ClassroomAnalysisLine = { evaluation: string; tone: 'positive' | 'negative' | 'neutral'; san: string; continuation: string }
export type ClassroomAnalysisResult = { evaluator: string; depth: number; lines: ClassroomAnalysisLine[] }
type UciLine = { depth: number; seldepth: number; multipv: number; score: number; mate: boolean; move: string; moves: string[]; nodes: number; nps: number; wdl: [number, number, number] | null }
type PendingSearch = { resolve: (result: UciLine[]) => void; reject: (reason: Error) => void; lines: UciLine[]; timeout: number; onProgress?: (lines: UciLine[]) => void; signal?: AbortSignal; abort?: () => void }

const stockfishScriptUrl = '/third-party/stockfish/stockfish-19-lite-single.js'
// The lite *single-threaded* distribution is itself the UCI Worker.  Its
// `,worker` hash is reserved for the internal pthread worker of multi-threaded
// builds; adding it here suppresses its UCI bootstrap entirely.
export const stockfishWorkerUrl = stockfishScriptUrl
// Legacy's medium/default bot: level 10, 600 ms, depth 10 and MultiPV 8.
const defaultProfile: StockfishBotProfile = { level: 10, depth: 10, movetime: 600, multipv: 8 }

function bounded(value: unknown, fallback: number, min: number, max: number) {
  const parsed = Number(value)
  return Number.isFinite(parsed) ? Math.max(min, Math.min(max, Math.trunc(parsed))) : fallback
}

export function resolveStockfishBotProfile(configuration: string | undefined, difficulty: number): StockfishBotProfile {
  const normalizedDifficulty = Math.max(0, Math.min(1, difficulty > 1 ? difficulty / 100 : difficulty))
  const fallback = normalizedDifficulty <= .25 ? { level: 2, depth: 6, movetime: 150, multipv: 10 } : normalizedDifficulty <= .7 ? defaultProfile : { level: 18, depth: 13, movetime: 1500, multipv: 6 }
  if (!configuration?.trim()) return fallback
  try {
    const parsed = configuration.trim().startsWith('{') ? JSON.parse(configuration) : JSON.parse(`{${configuration}}`.replace(/([A-Za-z_][A-Za-z0-9_]*)\s*:/g, '"$1":')) as Record<string, unknown>
    return { level: bounded(parsed.level, fallback.level, 0, 20), depth: bounded(parsed.depth, fallback.depth, 1, 20), movetime: bounded(parsed.movetime, fallback.movetime, 50, 30_000), multipv: bounded(parsed.multipv, fallback.multipv, 1, 10) }
  } catch { return fallback }
}

function parseUciLine(value: string): UciLine | null {
  const depth = /\bdepth\s+(\d+)/.exec(value)
  const seldepth = /\bseldepth\s+(\d+)/.exec(value)
  const multipv = /\bmultipv\s+(\d+)/.exec(value)
  const score = /\bscore\s+(cp|mate)\s+(-?\d+)/.exec(value)
  const nodes = /\bnodes\s+(\d+)/.exec(value)
  const nps = /\bnps\s+(\d+)/.exec(value)
  const wdl = /\bwdl\s+(\d+)\s+(\d+)\s+(\d+)/.exec(value)
  const pv = /\bpv\s+(.+)$/.exec(value)
  if (!depth || !score || !pv) return null
  const moves = pv[1].trim().split(/\s+/).filter(Boolean)
  return { depth: Number(depth[1]), seldepth: Number(seldepth?.[1] ?? depth[1]), multipv: multipv ? Number(multipv[1]) : 1, score: Number(score[2]), mate: score[1] === 'mate', move: moves[0], moves, nodes: Number(nodes?.[1] ?? 0), nps: Number(nps?.[1] ?? 0), wdl: wdl ? [Number(wdl[1]), Number(wdl[2]), Number(wdl[3])] : null }
}

function cloneAnalysis(result: AnalyzeChessPositionResponse): AnalyzeChessPositionResponse {
  return { ...result, wdl: result.wdl ? { ...result.wdl } : undefined, progress: result.progress ? { ...result.progress } : undefined, lines: result.lines.map(line => ({ ...line, wdl: line.wdl ? { ...line.wdl } : undefined })) }
}

function terminalAnalysis(fen: string): AnalyzeChessPositionResponse | null {
  const chess = new Chess(fen)
  let status: AnalyzeChessPositionResponse['status'] | undefined
  let statusMessage = ''
  let evaluationCentipawns = 0
  let mateIn: number | null = null
  let wdl = { white: 0, draw: 100, black: 0 }
  if (chess.isCheckmate()) {
    status = 'checkmate'; mateIn = 0
    const whiteWon = chess.turn() === 'b'
    evaluationCentipawns = whiteWon ? 100_000 : -100_000
    wdl = whiteWon ? { white: 100, draw: 0, black: 0 } : { white: 0, draw: 0, black: 100 }
    statusMessage = `Jaque mate. Ganan ${whiteWon ? 'blancas' : 'negras'}.`
  } else if (chess.isStalemate()) { status = 'stalemate'; statusMessage = 'Tablas por ahogado.' }
  else if (chess.isInsufficientMaterial()) { status = 'insufficient-material'; statusMessage = 'Tablas por material insuficiente.' }
  else if (chess.isThreefoldRepetition()) { status = 'threefold-repetition'; statusMessage = 'Tablas por triple repetición.' }
  else if (chess.isDraw()) { status = 'draw'; statusMessage = 'La posición es tablas.' }
  if (!status) return null
  return { evaluator: 'Reglas locales de ajedrez', depth: 0, evaluationCentipawns, mateIn, status, statusMessage, wdl, progress: { depth: 0, targetDepth: 0, nodes: 0, nps: 0 }, lines: [] }
}

function estimatedWdl(score: number) {
  const white = 1 / (1 + Math.exp(-score / 180))
  const draw = Math.max(.08, .52 * Math.exp(-Math.abs(score) / 260))
  const decisive = 1 - draw
  return { white: Math.round(white * decisive * 1000) / 10, draw: Math.round(draw * 1000) / 10, black: Math.round((1 - white) * decisive * 1000) / 10 }
}

function materialScore(chess: Chess) {
  const values = { p: 100, n: 320, b: 330, r: 500, q: 900, k: 0 }
  return chess.board().flat().reduce((sum, piece) => sum + (piece ? values[piece.type] * (piece.color === 'w' ? 1 : -1) : 0), 0)
}

function uciMoveToChessMove(fen: string, uci: string): Move | null {
  if (!/^[a-h][1-8][a-h][1-8][qrbn]?$/.test(uci)) return null
  const chess = new Chess(fen)
  try { return chess.move({ from: uci.slice(0, 2), to: uci.slice(2, 4), promotion: uci[4] as 'q' | 'r' | 'b' | 'n' | undefined }) } catch { return null }
}

export class StockfishEngine {
  private worker: Worker | null = null
  private ready: Promise<void> | null = null
  private pending: PendingSearch | null = null
  private analysisCache = new Map<string, AnalyzeChessPositionResponse>()
  private readonly analysisCacheLimit = 32

  private disposeWorker(worker = this.worker) {
    if (!worker) return
    try { worker.terminate() } catch { /* best-effort teardown */ }
    if (this.worker === worker) this.worker = null
  }

  /**
   * A Worker can fail after the UCI handshake (for example while its WASM is
   * loading a position).  Legacy tears that worker down before another move
   * is requested; retaining it would make the visible “Reintentar” action
   * reuse a dead transport.
   */
  private failWorker(worker: Worker, message: string) {
    if (this.worker !== worker) return
    const pending = this.pending
    this.pending = null
    if (pending) {
      window.clearTimeout(pending.timeout)
      if (pending.signal && pending.abort) pending.signal.removeEventListener('abort', pending.abort)
      pending.reject(new Error(message))
    }
    this.disposeWorker(worker)
    this.ready = null
  }

  private async ensureReady() {
    if (this.ready) return this.ready
    if (typeof Worker === 'undefined') throw new Error('Stockfish requiere Web Worker.')
    const worker = new Worker(stockfishWorkerUrl)
    this.worker = worker
    this.ready = new Promise<void>((resolve, reject) => {
      let settled = false
      const fail = (message: string) => {
        if (settled) {
          this.failWorker(worker, message)
          return
        }
        settled = true
        window.clearTimeout(timeout)
        this.disposeWorker(worker)
        this.ready = null
        reject(new Error(message))
      }
      const timeout = window.setTimeout(() => fail('Stockfish no completó UCI a tiempo.'), 15_000)
      worker.onmessage = ({ data }) => {
        const message = String(data)
        if (message === 'uciok') {
          worker.postMessage('setoption name UCI_LimitStrength value false')
          worker.postMessage('setoption name Threads value 1')
          worker.postMessage('setoption name Hash value 32')
          worker.postMessage('setoption name UCI_ShowWDL value true')
          worker.postMessage('isready')
        }
        if (message === 'readyok' && !settled) { settled = true; window.clearTimeout(timeout); resolve() }
        this.handleMessage(message)
      }
      worker.onerror = () => fail('No se pudo cargar Stockfish.')
      worker.onmessageerror = () => fail('Stockfish devolvió un mensaje inválido.')
      try { worker.postMessage('uci') } catch { fail('No se pudo iniciar Stockfish.') }
    })
    return this.ready
  }

  private handleMessage(message: string) {
    if (!this.pending) return
    const line = parseUciLine(message)
    if (line) {
      this.pending.lines.push(line)
      this.pending.onProgress?.([...this.pending.lines])
    }
    if (!message.startsWith('bestmove')) return
    const pending = this.pending
    this.pending = null
    window.clearTimeout(pending.timeout)
    // Stockfish is allowed to finish a very short search without publishing
    // an `info ... pv` line. Legacy still consumes that legal raw bestmove;
    // preserve it instead of reporting the engine as unavailable.
    if (pending.lines.length === 0) {
      const rawMove = message.trim().split(/\s+/)[1]
      if (rawMove && rawMove !== '(none)' && rawMove !== '0000') {
        pending.lines.push({ depth: 0, seldepth: 0, multipv: 1, score: 0, mate: false, move: rawMove, moves: [rawMove], nodes: 0, nps: 0, wdl: null })
      }
    }
    if (pending.signal && pending.abort) pending.signal.removeEventListener('abort', pending.abort)
    pending.resolve(pending.lines)
  }

  async search(fen: string, profile: StockfishBotProfile, chess960 = false, depthOnly = false, timeoutMs?: number, onProgress?: (lines: UciLine[]) => void, signal?: AbortSignal) {
    if (signal?.aborted) throw new DOMException('Análisis cancelado.', 'AbortError')
    try { new Chess(fen) } catch { throw new Error('Stockfish recibió una posición FEN inválida.') }
    await this.ensureReady()
    if (!this.worker) throw new Error('Stockfish no está disponible.')
    if (this.pending) {
      this.cancel('La búsqueda anterior fue reemplazada.', true)
      await this.ensureReady()
    }
    if (!this.worker) throw new Error('Stockfish no está disponible.')
    const worker = this.worker
    return new Promise<UciLine[]>((resolve, reject) => {
      const timeout = window.setTimeout(() => {
        if (this.pending?.timeout !== timeout) return
        try { worker.postMessage('stop') } catch { /* worker is already unavailable */ }
        this.failWorker(worker, 'Stockfish superó el tiempo permitido.')
      }, timeoutMs ?? Math.max(profile.movetime + 5_000, 10_000))
      const pending: PendingSearch = { resolve, reject, lines: [], timeout, onProgress, signal }
      if (signal) {
        pending.abort = () => this.cancel('Análisis cancelado.', true, true)
        signal.addEventListener('abort', pending.abort, { once: true })
      }
      this.pending = pending
      worker.postMessage(`setoption name Skill Level value ${profile.level}`)
      worker.postMessage(`setoption name MultiPV value ${profile.multipv}`)
      worker.postMessage(`setoption name UCI_Chess960 value ${chess960 ? 'true' : 'false'}`)
      worker.postMessage(`position fen ${fen}`)
      worker.postMessage(depthOnly ? `go depth ${profile.depth}` : `go depth ${profile.depth} movetime ${profile.movetime}`)
    })
  }

  cancel(reason = 'Stockfish detenido.', restartWorker = false, abort = false) {
    const pending = this.pending
    this.pending = null
    if (pending) {
      window.clearTimeout(pending.timeout)
      if (pending.signal && pending.abort) pending.signal.removeEventListener('abort', pending.abort)
      pending.reject(abort ? new DOMException(reason, 'AbortError') : new Error(reason))
    }
    if (restartWorker) { this.disposeWorker(); this.ready = null }
    else { try { this.worker?.postMessage('stop') } catch { /* best effort */ } }
  }

  async getBotMove(fen: string, configuration: string | undefined, difficulty: number, variant = 'standard') {
    const profile = resolveStockfishBotProfile(configuration, difficulty)
    const chess960 = variant.toLowerCase() === 'chess960'
    const lines = await this.search(fen, profile, chess960)
    const deepest = Math.max(0, ...lines.map(line => line.depth))
    const options = lines.filter(line => line.depth === deepest).sort((a, b) => a.multipv - b.multipv)
    const index = Math.min(options.length - 1, Math.max(0, Math.round((1 - Math.max(0, Math.min(1, difficulty > 1 ? difficulty / 100 : difficulty))) * (options.length - 1))))
    const move = options[index] ?? options[0]
    if (chess960 && move && /^[a-h][1-8][a-h][1-8][qrbn]?$/.test(move.move)) {
      return { from: move.move.slice(0, 2), to: move.move.slice(2, 4), promotion: move.move[4] as 'q' | 'r' | 'b' | 'n' | undefined }
    }
    const validated = move && uciMoveToChessMove(fen, move.move)
    if (!validated) throw new Error('Stockfish no devolvió una jugada legal.')
    return { from: validated.from, to: validated.to, promotion: validated.promotion }
  }

  private analysisResponse(fen: string, rawLines: UciLine[], profile: StockfishBotProfile, evaluator = 'Stockfish 19 Lite'): AnalyzeChessPositionResponse {
    const deepest = Math.max(0, ...rawLines.map(line => line.depth))
    const buckets = new Map<number, UciLine>()
    rawLines.filter(line => line.depth === deepest).forEach(line => buckets.set(line.multipv, line))
    const selected = [...buckets.values()].sort((a, b) => a.multipv - b.multipv).slice(0, profile.multipv)
    const whiteFactor = fen.split(/\s+/)[1] === 'b' ? -1 : 1
    const toWdl = (line: UciLine) => {
      if (!line.wdl) return estimatedWdl(line.score * whiteFactor)
      const [wins, draws, losses] = line.wdl
      return whiteFactor === 1
        ? { white: wins / 10, draw: draws / 10, black: losses / 10 }
        : { white: losses / 10, draw: draws / 10, black: wins / 10 }
    }
    const best = selected[0]
    const evaluationCentipawns = best ? (best.mate ? best.score * 100_000 : best.score) * whiteFactor : 0
    const maxNodes = Math.max(0, ...selected.map(line => line.nodes))
    const maxNps = Math.max(0, ...selected.map(line => line.nps))
    return {
      evaluator,
      depth: deepest,
      evaluationCentipawns,
      mateIn: best?.mate ? best.score * whiteFactor : null,
      status: 'analysis',
      wdl: best ? toWdl(best) : estimatedWdl(0),
      progress: { depth: deepest, targetDepth: profile.depth, nodes: maxNodes, nps: maxNps },
      lines: selected.flatMap(line => {
        const move = uciMoveToChessMove(fen, line.move)
        if (!move) return []
        const afterFirst = new Chess(fen)
        afterFirst.move({ from: move.from, to: move.to, promotion: move.promotion })
        const next = new Chess(fen)
        const principalVariation: string[] = []
        for (const uci of line.moves) {
          const applied = uciMoveToChessMove(next.fen(), uci)
          if (!applied) break
          principalVariation.push(applied.san)
          next.move({ from: applied.from, to: applied.to, promotion: applied.promotion })
        }
        return [{ san: move.san, fenAfter: afterFirst.fen(), evaluationCentipawns: (line.mate ? line.score * 100_000 : line.score) * whiteFactor, principalVariation: principalVariation.join(' '), depth: line.depth, mateIn: line.mate ? line.score * whiteFactor : null, wdl: toWdl(line), from: move.from, to: move.to, promotion: move.promotion }]
      }),
    }
  }

  private fallbackAnalysis(fen: string, maximumLines: number, terminal: AnalyzeChessPositionResponse | null): AnalyzeChessPositionResponse {
    if (terminal) return { ...terminal, evaluator: 'Reglas locales de respaldo', fallback: true }
    const chess = new Chess(fen)
    const whiteTurn = chess.turn() === 'w'
    const candidates = chess.moves({ verbose: true }).map(move => {
      const next = new Chess(fen)
      next.move({ from: move.from, to: move.to, promotion: move.promotion })
      const score = next.isCheckmate() ? (whiteTurn ? 100_000 : -100_000) : materialScore(next)
      return { move, next, score }
    }).sort((left, right) => whiteTurn ? right.score - left.score : left.score - right.score).slice(0, bounded(maximumLines, 3, 1, 5))
    const score = candidates[0]?.score ?? materialScore(chess)
    return {
      evaluator: 'Evaluador local de respaldo', depth: 1, evaluationCentipawns: score, status: 'analysis', fallback: true,
      statusMessage: 'Stockfish no estuvo disponible; se muestra una evaluación material local.', wdl: estimatedWdl(score),
      progress: { depth: 1, targetDepth: 1, nodes: candidates.length, nps: 0 },
      lines: candidates.map(({ move, next, score: lineScore }) => ({ san: move.san, fenAfter: next.fen(), evaluationCentipawns: lineScore, principalVariation: move.san, depth: 1, mateIn: next.isCheckmate() ? 1 : null, wdl: estimatedWdl(lineScore), from: move.from, to: move.to, promotion: move.promotion })),
    }
  }

  async analyze(fen: string, maximumLines = 3, variant = 'standard', options: AnalyzeChessPositionOptions = {}): Promise<AnalyzeChessPositionResponse> {
    const terminal = terminalAnalysis(fen)
    const profile = { ...defaultProfile, level: 20, depth: 12, movetime: 900, multipv: bounded(maximumLines, 3, 1, 5) }
    const cacheKey = `${variant.toLowerCase()}|${profile.multipv}|${fen}`
    if (!options.force) {
      const cached = this.analysisCache.get(cacheKey)
      if (cached) {
        this.analysisCache.delete(cacheKey); this.analysisCache.set(cacheKey, cached)
        const result = { ...cloneAnalysis(cached), cacheHit: true }
        options.onProgress?.(result)
        return result
      }
    }
    if (terminal) {
      this.analysisCache.set(cacheKey, terminal)
      options.onProgress?.(cloneAnalysis(terminal))
      return cloneAnalysis(terminal)
    }
    try {
      const raw = await this.search(fen, profile, variant.toLowerCase() === 'chess960', false, undefined, lines => {
        const progress = this.analysisResponse(fen, lines, profile)
        options.onProgress?.(progress)
      }, options.signal)
      const result = this.analysisResponse(fen, raw, profile)
      this.analysisCache.set(cacheKey, cloneAnalysis(result))
      while (this.analysisCache.size > this.analysisCacheLimit) this.analysisCache.delete(this.analysisCache.keys().next().value!)
      return result
    } catch (error) {
      if (error instanceof DOMException && error.name === 'AbortError') throw error
      const fallback = this.fallbackAnalysis(fen, maximumLines, terminal)
      options.onProgress?.(fallback)
      return fallback
    }
  }

  async analyzeClassroom(fen: string): Promise<ClassroomAnalysisResult> {
    const profile: StockfishBotProfile = { level: 20, depth: 16, movetime: 500, multipv: 3 }
    const lines = await this.search(fen, profile, false, true, 65_000)
    const completeDepth = [...new Set(lines.map(line => line.depth))]
      .filter(depth => depth >= profile.depth)
      .sort((left, right) => right - left)
      .find(depth => {
        const bucket = lines.filter(line => line.depth === depth)
        return [1, 2, 3].every(index => bucket.some(line => line.multipv === index))
      })
    if (completeDepth === undefined) throw new Error('Stockfish no devolvió un resultado final completo para esta posición.')

    const isBlackTurn = fen.split(/\s+/)[1] === 'b'
    // Stockfish can publish the same MultiPV slot several times at one depth.
    // Legacy overwrites that slot and renders the latest complete PV, rather
    // than allowing an older slot to displace one of the three alternatives.
    const selected = [1, 2, 3].map(index => [...lines].reverse().find(line => line.depth === completeDepth && line.multipv === index)!)
    return {
      evaluator: 'Stockfish 19 Lite',
      depth: completeDepth,
      lines: selected.map(line => {
        const whiteValue = isBlackTurn ? -line.score : line.score
        const evaluation = line.mate
          ? `${whiteValue >= 0 ? '+' : '-'}M${Math.abs(whiteValue)}`
          : `${whiteValue >= 0 ? '+' : ''}${(whiteValue / 100).toFixed(2)}`
        const chess = new Chess(fen)
        const sanMoves: string[] = []
        for (const uci of line.moves.slice(0, 6)) {
          const move = uciMoveToChessMove(chess.fen(), uci)
          if (!move) break
          sanMoves.push(move.san)
          chess.move({ from: move.from, to: move.to, promotion: move.promotion })
        }
        return {
          evaluation,
          tone: line.mate
            ? whiteValue > 0 ? 'positive' : whiteValue < 0 ? 'negative' : 'neutral'
            : whiteValue > 20 ? 'positive' : whiteValue < -20 ? 'negative' : 'neutral',
          san: sanMoves[0] ?? line.move,
          continuation: sanMoves.slice(1).join(' '),
        }
      }),
    }
  }

  dispose() {
    this.cancel('Stockfish detenido.', true)
    this.analysisCache.clear()
  }
}
