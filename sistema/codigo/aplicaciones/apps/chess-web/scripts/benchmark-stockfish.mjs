import { createRequire } from 'node:module'
import { performance } from 'node:perf_hooks'
import { resolve } from 'node:path'

const require = createRequire(import.meta.url)

const args = new Map()
for (let index = 2; index < process.argv.length; index += 2) {
  args.set(process.argv[index], process.argv[index + 1])
}

const packageRoot = args.get('--package-root')
const label = args.get('--label') ?? 'Stockfish'
const repetitions = Math.max(1, Number.parseInt(args.get('--repetitions') ?? '2', 10))
const summaryOnly = args.get('--summary-only') === 'true'
const hardDepth = Math.max(1, Number.parseInt(args.get('--hard-depth') ?? '13', 10))
const hardMoveTime = Math.max(50, Number.parseInt(args.get('--hard-movetime') ?? '1500', 10))

if (!packageRoot) {
  console.error('Uso: node scripts/benchmark-stockfish.mjs --package-root <ruta> --label <nombre> [--repetitions 2]')
  process.exit(2)
}

const profiles = [
  { name: 'Fácil', level: 2, depth: 6, movetime: 150, multipv: 10 },
  { name: 'Normal', level: 10, depth: 10, movetime: 600, multipv: 8 },
  { name: 'Difícil', level: 18, depth: hardDepth, movetime: hardMoveTime, multipv: 6 },
  { name: 'Análisis', level: 20, depth: 12, movetime: 900, multipv: 3 },
]

const positions = [
  { name: 'Inicial', fen: 'rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1' },
  { name: 'Medio juego', fen: 'r3k2r/p1ppqpb1/bn2pnp1/2pP4/1p2P3/2N2N2/PPQBBPPP/R3K2R w KQkq - 0 1' },
  { name: 'Táctica', fen: '2r2rk1/pp1bqppp/2n1p3/3pP3/3P1P2/2PB1N2/PP1Q2PP/R4RK1 w - - 0 16' },
  { name: 'Final', fen: '8/5pk1/4p1p1/3pP2p/3P1P1P/5KP1/8/8 w - - 0 40' },
]

function percentile(values, ratio) {
  const sorted = [...values].sort((left, right) => left - right)
  return sorted[Math.min(sorted.length - 1, Math.max(0, Math.ceil(sorted.length * ratio) - 1))]
}

function average(values) {
  return values.reduce((sum, value) => sum + value, 0) / Math.max(values.length, 1)
}

function parseInfo(message) {
  if (!message.startsWith('info ') || !message.includes(' pv ')) return null
  const depth = /\bdepth\s+(\d+)/.exec(message)
  const multipv = /\bmultipv\s+(\d+)/.exec(message)
  const nodes = /\bnodes\s+(\d+)/.exec(message)
  const nps = /\bnps\s+(\d+)/.exec(message)
  const pv = /\bpv\s+(\S+)/.exec(message)
  if (!depth || !pv) return null
  return {
    depth: Number(depth[1]),
    multipv: Number(multipv?.[1] ?? 1),
    nodes: Number(nodes?.[1] ?? 0),
    nps: Number(nps?.[1] ?? 0),
    move: pv[1],
  }
}

const initEngine = require(resolve(packageRoot, 'index.js'))
const packageJson = require(resolve(packageRoot, 'package.json'))
const listeners = new Set()
const identity = []
const diagnostics = []
let announceEngine
const engineAnnounced = new Promise((resolvePromise) => { announceEngine = resolvePromise })
const onMessage = (rawMessage) => {
  const message = String(rawMessage)
  announceEngine?.()
  announceEngine = null
  if (message.startsWith('id ')) identity.push(message)
  if (/no such option|critical error|unknown command/i.test(message)) diagnostics.push(message)
  for (const listener of listeners) listener(message)
}
const initializedAt = performance.now()
const engine = Number(packageJson.buildVersion) >= 19
  ? initEngine('lite-single', onMessage)
  : await initEngine('lite-single')
engine.listener = onMessage
if (Number(packageJson.buildVersion) >= 19) {
  await engineAnnounced
  // Stockfish.js 19 exposes processCommand before the WASM runtime has fully
  // returned to the event loop. Allow that first turn to complete, matching
  // the browser Worker boundary used by ChessAI.
  await new Promise((resolvePromise) => setTimeout(resolvePromise, 500))
}
const dispatchCommand = typeof engine.sendCommand === 'function'
  ? engine.sendCommand.bind(engine)
  : engine.processCommand.bind(engine)
const sendCommand = (command) => setImmediate(() => dispatchCommand(command))

function commandUntil(command, predicate, timeoutMs = 20_000) {
  return new Promise((resolvePromise, rejectPromise) => {
    const timeout = setTimeout(() => {
      listeners.delete(listener)
      rejectPromise(new Error(`Tiempo agotado esperando respuesta a: ${command}`))
    }, timeoutMs)
    const listener = (message) => {
      if (!predicate(message)) return
      clearTimeout(timeout)
      listeners.delete(listener)
      resolvePromise(message)
    }
    listeners.add(listener)
    sendCommand(command)
  })
}

await commandUntil('uci', (message) => message === 'uciok')
sendCommand('setoption name UCI_LimitStrength value false')
sendCommand('setoption name Threads value 1')
sendCommand('setoption name Hash value 32')
await commandUntil('isready', (message) => message === 'readyok')
const initializationMs = performance.now() - initializedAt

async function search(position, profile) {
  const info = []
  const listener = (message) => {
    const parsed = parseInfo(message)
    if (parsed) info.push(parsed)
  }
  listeners.add(listener)
  sendCommand('ucinewgame')
  sendCommand(`setoption name Skill Level value ${profile.level}`)
  sendCommand(`setoption name MultiPV value ${profile.multipv}`)
  sendCommand(`position fen ${position.fen}`)
  const startedAt = performance.now()
  const bestmove = await commandUntil(
    `go depth ${profile.depth} movetime ${profile.movetime}`,
    (message) => message.startsWith('bestmove '),
    Math.max(20_000, profile.movetime + 10_000),
  )
  const elapsedMs = performance.now() - startedAt
  listeners.delete(listener)
  const deepest = Math.max(0, ...info.map((entry) => entry.depth))
  const finalLines = info.filter((entry) => entry.depth === deepest)
  return {
    position: position.name,
    elapsedMs: Math.round(elapsedMs * 100) / 100,
    depth: deepest,
    nodes: Math.max(0, ...finalLines.map((entry) => entry.nodes)),
    nps: Math.max(0, ...finalLines.map((entry) => entry.nps)),
    bestmove: bestmove.split(/\s+/)[1] ?? '',
  }
}

await search(positions[0], { level: 20, depth: 6, movetime: 100, multipv: 1 })

const samples = []
for (const profile of profiles) {
  for (let repetition = 1; repetition <= repetitions; repetition += 1) {
    for (const position of positions) {
      samples.push({ profile: profile.name, repetition, ...(await search(position, profile)) })
    }
  }
}

const summary = Object.fromEntries(profiles.map((profile) => {
  const entries = samples.filter((sample) => sample.profile === profile.name)
  const elapsed = entries.map((entry) => entry.elapsedMs)
  const nps = entries.map((entry) => entry.nps).filter(Boolean)
  return [profile.name, {
    samples: entries.length,
    meanMs: Math.round(average(elapsed) * 100) / 100,
    p50Ms: Math.round(percentile(elapsed, 0.5) * 100) / 100,
    p95Ms: Math.round(percentile(elapsed, 0.95) * 100) / 100,
    meanDepth: Math.round(average(entries.map((entry) => entry.depth)) * 100) / 100,
    medianNps: nps.length ? Math.round(percentile(nps, 0.5)) : 0,
    meanNodes: Math.round(average(entries.map((entry) => entry.nodes))),
  }]
}))

const result = {
  label,
  packageVersion: packageJson.version,
  buildVersion: packageJson.buildVersion,
  identity,
  diagnostics,
  configuration: { threads: 1, hashMb: 32, distribution: 'lite-single', repetitions, profiles, positions: positions.map(({ name }) => name) },
  initializationMs: Math.round(initializationMs * 100) / 100,
  memoryMb: Math.round(process.memoryUsage().rss / 1024 / 1024 * 100) / 100,
  summary,
  ...(!summaryOnly && { samples }),
}

console.log(JSON.stringify(result, null, 2))
process.exit(0)
