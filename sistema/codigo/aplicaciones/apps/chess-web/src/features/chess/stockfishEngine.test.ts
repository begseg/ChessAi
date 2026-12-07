import { afterEach, describe, expect, it, vi } from 'vitest'
import { StockfishEngine, resolveStockfishBotProfile, stockfishWorkerUrl } from './stockfishEngine'

class UciWorker {
  static instances: UciWorker[] = []
  static answerSearch = true
  static searchMessages: string[] = []
  commands: string[] = []
  onmessage: ((event: MessageEvent<string>) => void) | null = null
  onerror: ((event: Event) => void) | null = null
  onmessageerror: ((event: MessageEvent) => void) | null = null
  terminated = false

  constructor() { UciWorker.instances.push(this) }

  postMessage(command: string) {
    this.commands.push(command)
    if (command === 'uci') queueMicrotask(() => this.onmessage?.({ data: 'uciok' } as MessageEvent<string>))
    if (command === 'isready') queueMicrotask(() => this.onmessage?.({ data: 'readyok' } as MessageEvent<string>))
    if (command.startsWith('go ') && UciWorker.answerSearch) queueMicrotask(() => {
      UciWorker.searchMessages.forEach(message => this.onmessage?.({ data: message } as MessageEvent<string>))
      this.onmessage?.({ data: 'bestmove e2e4' } as MessageEvent<string>)
    })
  }

  terminate() { this.terminated = true }
}

const originalWorker = globalThis.Worker

afterEach(() => {
  globalThis.Worker = originalWorker
  UciWorker.instances = []
  UciWorker.answerSearch = true
  UciWorker.searchMessages = []
})

describe('resolveStockfishBotProfile', () => {
  it('uses the single-threaded Stockfish distribution as the UCI worker', () => {
    expect(stockfishWorkerUrl).toBe('/third-party/stockfish/stockfish-19-lite-single.js')
  })

  it('accepts the legacy comma-separated UCI profile syntax', () => {
    expect(resolveStockfishBotProfile('level:18, movetime:1500, depth:14, multipv:6', .9)).toEqual({
      level: 18,
      movetime: 1500,
      depth: 14,
      multipv: 6,
    })
  })

  it('uses the legacy medium fallback when the catalog configuration is absent or malformed', () => {
    expect(resolveStockfishBotProfile(undefined, .5)).toEqual({ level: 10, movetime: 600, depth: 10, multipv: 8 })
    expect(resolveStockfishBotProfile('{not-json', .5)).toEqual({ level: 10, movetime: 600, depth: 10, multipv: 8 })
  })

  it('recalibrates the hard fallback for Stockfish 19 without overriding explicit catalog profiles', () => {
    expect(resolveStockfishBotProfile(undefined, .9)).toEqual({ level: 18, movetime: 1500, depth: 13, multipv: 6 })
    expect(resolveStockfishBotProfile('level:18, movetime:1500, depth:14, multipv:6', .9)).toEqual({ level: 18, movetime: 1500, depth: 14, multipv: 6 })
  })

  it('bounds external catalog values before emitting UCI options', () => {
    expect(resolveStockfishBotProfile('{"level":99,"movetime":1,"depth":99,"multipv":99}', .5)).toEqual({
      level: 20,
      movetime: 50,
      depth: 20,
      multipv: 10,
    })
  })

  it('uses a legal raw bestmove when Stockfish completes without an info/PV line', async () => {
    globalThis.Worker = UciWorker as unknown as typeof Worker
    const engine = new StockfishEngine()

    await expect(engine.getBotMove('rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1', undefined, .5)).resolves.toEqual({ from: 'e2', to: 'e4', promotion: undefined })
    engine.dispose()
  })

  it('disposes a failed ready worker so the next bot retry boots a new UCI worker', async () => {
    globalThis.Worker = UciWorker as unknown as typeof Worker
    UciWorker.answerSearch = false
    const engine = new StockfishEngine()
    const firstAttempt = engine.getBotMove('rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1', undefined, .5)

    await Promise.resolve()
    await Promise.resolve()
    UciWorker.instances[0].onerror?.(new Event('error'))
    await expect(firstAttempt).rejects.toThrow(/Stockfish (no está disponible|No se pudo cargar)/)
    expect(UciWorker.instances[0].terminated).toBe(true)

    UciWorker.answerSearch = true
    await expect(engine.getBotMove('rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1', undefined, .5)).resolves.toMatchObject({ from: 'e2', to: 'e4' })
    expect(UciWorker.instances).toHaveLength(2)
    engine.dispose()
  })

  it('uses the exact legacy classroom profile and returns three complete SAN lines at depth 16', async () => {
    globalThis.Worker = UciWorker as unknown as typeof Worker
    UciWorker.searchMessages = [
      'info depth 16 multipv 1 score cp 10 pv e7e6',
      'info depth 16 multipv 1 score cp 34 pv e7e5 g1f3',
      'info depth 16 multipv 2 score cp -50 pv c7c5 g1f3',
      'info depth 16 multipv 3 score mate 3 pv e7e6',
    ]
    const engine = new StockfishEngine()

    await expect(engine.analyzeClassroom('rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq - 0 1')).resolves.toEqual({
      evaluator: 'Stockfish 19 Lite',
      depth: 16,
      lines: [
        { evaluation: '-0.34', tone: 'negative', san: 'e5', continuation: 'Nf3' },
        { evaluation: '+0.50', tone: 'positive', san: 'c5', continuation: 'Nf3' },
        { evaluation: '-M3', tone: 'negative', san: 'e6', continuation: '' },
      ],
    })
    expect(UciWorker.instances[0].commands).toContain('setoption name MultiPV value 3')
    expect(UciWorker.instances[0].commands).toContain('go depth 16')
    expect(UciWorker.instances[0].commands.some(command => /go depth 16 movetime/.test(command))).toBe(false)
    engine.dispose()
  })

  it('publishes progressive MultiPV, WDL and white-perspective scores', async () => {
    globalThis.Worker = UciWorker as unknown as typeof Worker
    UciWorker.searchMessages = [
      'info depth 8 seldepth 11 multipv 1 score cp 34 nodes 1200 nps 48000 wdl 600 300 100 pv e7e5 g1f3',
      'info depth 8 seldepth 10 multipv 2 score cp 12 nodes 900 nps 42000 wdl 450 400 150 pv c7c5 g1f3',
    ]
    const engine = new StockfishEngine()
    const progressive: number[] = []

    const result = await engine.analyze('rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq - 0 1', 2, 'standard', {
      onProgress: value => progressive.push(value.depth),
    })

    expect(progressive).toEqual([8, 8])
    expect(result).toMatchObject({ depth: 8, evaluationCentipawns: -34, wdl: { white: 10, draw: 30, black: 60 }, progress: { depth: 8, targetDepth: 12, nodes: 1200, nps: 48000 } })
    expect(result.lines[0]).toMatchObject({ san: 'e5', from: 'e7', to: 'e5', evaluationCentipawns: -34, principalVariation: 'e5 Nf3' })
    expect(UciWorker.instances[0].commands).toContain('setoption name UCI_ShowWDL value true')
    expect(UciWorker.instances[0].commands).not.toContain('setoption name UCI_AnalyseMode value true')
    engine.dispose()
  })

  it('rejects an invalid FEN before starting the stricter Stockfish 19 worker', async () => {
    globalThis.Worker = UciWorker as unknown as typeof Worker
    const engine = new StockfishEngine()

    await expect(engine.search('not-a-fen', { level: 20, depth: 12, movetime: 900, multipv: 3 })).rejects.toThrow(/FEN inválida/)
    expect(UciWorker.instances).toHaveLength(0)
    engine.dispose()
  })

  it('resolves terminal positions locally without starting a worker', async () => {
    globalThis.Worker = UciWorker as unknown as typeof Worker
    const engine = new StockfishEngine()

    await expect(engine.analyze('7k/6Q1/6K1/8/8/8/8/8 b - - 0 1')).resolves.toMatchObject({ status: 'checkmate', evaluationCentipawns: 100000, mateIn: 0, wdl: { white: 100, draw: 0, black: 0 } })
    await expect(engine.analyze('7k/5Q2/6K1/8/8/8/8/8 b - - 0 1')).resolves.toMatchObject({ status: 'stalemate', evaluationCentipawns: 0 })
    await expect(engine.analyze('8/8/8/8/8/8/3k4/4K3 w - - 0 1')).resolves.toMatchObject({ status: 'insufficient-material', evaluationCentipawns: 0 })
    expect(UciWorker.instances).toHaveLength(0)
    engine.dispose()
  })

  it('reuses one worker and returns a bounded cached analysis for the same position', async () => {
    globalThis.Worker = UciWorker as unknown as typeof Worker
    UciWorker.searchMessages = ['info depth 12 multipv 1 score cp 22 nodes 400 nps 8000 wdl 400 450 150 pv e2e4']
    const engine = new StockfishEngine()
    const fen = 'rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1'

    const first = await engine.analyze(fen, 1)
    const second = await engine.analyze(fen, 1)

    expect(first.cacheHit).toBeUndefined()
    expect(second.cacheHit).toBe(true)
    expect(UciWorker.instances).toHaveLength(1)
    expect(UciWorker.instances[0].commands.filter(command => command.startsWith('go '))).toHaveLength(1)
    engine.dispose()
  })

  it('cancels an in-flight analysis and starts the next search on a fresh worker', async () => {
    globalThis.Worker = UciWorker as unknown as typeof Worker
    UciWorker.answerSearch = false
    const engine = new StockfishEngine()
    const controller = new AbortController()
    const pending = engine.analyze('rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1', 1, 'standard', { signal: controller.signal })
    await vi.waitFor(() => expect(UciWorker.instances[0]?.commands.some(command => command.startsWith('go '))).toBe(true))

    controller.abort()
    await expect(pending).rejects.toMatchObject({ name: 'AbortError' })
    expect(UciWorker.instances[0].terminated).toBe(true)

    UciWorker.answerSearch = true
    UciWorker.searchMessages = ['info depth 12 multipv 1 score cp 20 pv e2e4']
    await expect(engine.analyze('rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1', 1)).resolves.toMatchObject({ evaluationCentipawns: 20 })
    expect(UciWorker.instances).toHaveLength(2)
    engine.dispose()
  })

  it('falls back to a deterministic local evaluation when Stockfish fails', async () => {
    globalThis.Worker = UciWorker as unknown as typeof Worker
    UciWorker.answerSearch = false
    const engine = new StockfishEngine()
    const pending = engine.analyze('rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1', 3)
    await Promise.resolve(); await Promise.resolve(); await Promise.resolve()
    UciWorker.instances[0].onerror?.(new Event('error'))

    const result = await pending
    expect(result).toMatchObject({ evaluator: 'Evaluador local de respaldo', fallback: true, status: 'analysis', depth: 1 })
    expect(result.lines).toHaveLength(3)
    expect(result.statusMessage).toMatch(/evaluación material local/)
    engine.dispose()
  })
})
