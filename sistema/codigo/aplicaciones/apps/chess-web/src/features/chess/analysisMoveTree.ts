import { Chess, type Color, type PieceSymbol, type Square } from 'chess.js'
import type { ReplaySnapshot } from './studyReplay'

export type AnalysisMoveNode = {
  id: string
  san: string
  fen: string
  ply: number
  moveNumber: number
  color: Color
  comment: string
  nags: string[]
  parent: AnalysisMoveNode | AnalysisMoveRoot
  children: AnalysisMoveNode[]
}

export type AnalysisMoveRoot = {
  id: 'root'
  fen: string
  ply: 0
  parent: null
  children: AnalysisMoveNode[]
}

export type AnalysisMoveTree = { root: AnalysisMoveRoot; nodes: AnalysisMoveNode[] }

export type AnalysisMoveTreeMutation = {
  tree: AnalysisMoveTree
  selectedId: string
  changed: boolean
}

export function isAnalysisMoveNode(node: AnalysisMoveNode | AnalysisMoveRoot): node is AnalysisMoveNode {
  return node.parent !== null
}

export class AnalysisMoveTreeError extends Error {
  constructor(message: string) { super(message); this.name = 'AnalysisMoveTreeError' }
}

export function createAnalysisMoveTree(initialFen: string): AnalysisMoveTree {
  try {
    const game = new Chess(initialFen)
    return { root: { id: 'root', fen: game.fen(), ply: 0, parent: null, children: [] }, nodes: [] }
  } catch { throw new AnalysisMoveTreeError('La posición inicial no es válida.') }
}

function pgnMovetext(source: string) {
  return source.replace(/^\s*\[[^\r\n]*\]\s*$/gm, ' ').trim()
}

function tokenize(source: string) {
  return pgnMovetext(source).match(/\{[^}]*\}|;[^\r\n]*|\(|\)|\$\d+|1-0|0-1|1\/2-1\/2|\*|\d+\.(?:\.\.)?|[^\s(){}]+/g) ?? []
}

function cleanSan(token: string) {
  return token.replace(/^\d+\.(?:\.\.)?/, '').replace(/[!?]+$/g, '').trim()
}

export function parseAnalysisMoveTree(source: string, initialFen: string): AnalysisMoveTree {
  const tree = createAnalysisMoveTree(initialFen)
  const { root, nodes } = tree
  const resumes: Array<AnalysisMoveNode | AnalysisMoveRoot> = []
  let current: AnalysisMoveNode | AnalysisMoveRoot = root
  let sequence = 0

  for (const token of tokenize(source)) {
    if (token === '(') {
      resumes.push(current)
      current = current.parent ?? root
      continue
    }
    if (token === ')') {
      const resume = resumes.pop()
      if (!resume) throw new AnalysisMoveTreeError('El PGN contiene una variante de cierre sin apertura.')
      current = resume
      continue
    }
    if (token.startsWith('{') || token.startsWith(';')) {
      if (isAnalysisMoveNode(current)) current.comment = token.replace(/^\{|\}$/g, '').replace(/^;/, '').trim()
      continue
    }
    if (token.startsWith('$')) {
      if (isAnalysisMoveNode(current)) current.nags.push(token)
      continue
    }
    if (/^(?:\d+\.(?:\.\.)?|1-0|0-1|1\/2-1\/2|\*)$/.test(token)) continue

    const san = cleanSan(token)
    if (!san) continue
    let game: Chess
    try { game = new Chess(current.fen) }
    catch { throw new AnalysisMoveTreeError('No se pudo restaurar una posición de la línea PGN.') }
    let move
    try { move = game.move(san) }
    catch { move = null }
    if (!move) throw new AnalysisMoveTreeError(`La jugada ${san} no es válida desde la posición indicada.`)
    const node: AnalysisMoveNode = {
      id: `move-${++sequence}`,
      san: move.san,
      fen: game.fen(),
      ply: current.ply + 1,
      moveNumber: Number(current.fen.split(/\s+/)[5] || Math.floor(current.ply / 2) + 1),
      color: move.color,
      comment: '',
      nags: [],
      parent: current,
      children: [],
    }
    current.children.push(node)
    nodes.push(node)
    current = node
  }
  if (resumes.length) throw new AnalysisMoveTreeError('El PGN contiene una variante sin cerrar.')
  return tree
}

function cloneAnalysisMoveTree(tree: AnalysisMoveTree): AnalysisMoveTree {
  const root: AnalysisMoveRoot = { id: 'root', fen: tree.root.fen, ply: 0, parent: null, children: [] }
  const nodes: AnalysisMoveNode[] = []
  const cloneChildren = (source: AnalysisMoveNode[], parent: AnalysisMoveRoot | AnalysisMoveNode) => {
    parent.children = source.map(item => {
      const node: AnalysisMoveNode = { ...item, nags: [...item.nags], parent, children: [] }
      nodes.push(node)
      cloneChildren(item.children, node)
      return node
    })
  }
  cloneChildren(tree.root.children, root)
  return { root, nodes }
}

function nextAnalysisMoveId(tree: AnalysisMoveTree) {
  const used = new Set(tree.nodes.map(node => node.id))
  let sequence = tree.nodes.length + 1
  while (used.has(`move-${sequence}`)) sequence++
  return `move-${sequence}`
}

export function addAnalysisMove(tree: AnalysisMoveTree, parentId: string, from: Square, to: Square, promotion?: PieceSymbol): AnalysisMoveTreeMutation {
  const copy = cloneAnalysisMoveTree(tree)
  const parent = findAnalysisMoveNode(copy, parentId)
  let game: Chess
  try { game = new Chess(parent.fen) }
  catch { throw new AnalysisMoveTreeError('No se pudo restaurar la posición seleccionada.') }
  let move
  try { move = game.move({ from, to, promotion }) }
  catch { move = null }
  if (!move) throw new AnalysisMoveTreeError('La jugada no es legal desde la posición seleccionada.')
  const existing = parent.children.find(child => child.fen === game.fen())
  if (existing) return { tree: copy, selectedId: existing.id, changed: false }
  const node: AnalysisMoveNode = {
    id: nextAnalysisMoveId(copy),
    san: move.san,
    fen: game.fen(),
    ply: parent.ply + 1,
    moveNumber: Number(parent.fen.split(/\s+/)[5] || Math.floor(parent.ply / 2) + 1),
    color: move.color,
    comment: '',
    nags: [],
    parent,
    children: [],
  }
  parent.children.push(node)
  copy.nodes.push(node)
  return { tree: copy, selectedId: node.id, changed: true }
}

export function canPromoteAnalysisVariation(node: AnalysisMoveRoot | AnalysisMoveNode) {
  let current = node
  while (isAnalysisMoveNode(current)) {
    if (current.parent.children[0] !== current) return true
    current = current.parent
  }
  return false
}

export function promoteAnalysisVariation(tree: AnalysisMoveTree, nodeId: string): AnalysisMoveTreeMutation {
  const copy = cloneAnalysisMoveTree(tree)
  let current = findAnalysisMoveNode(copy, nodeId)
  if (!isAnalysisMoveNode(current)) throw new AnalysisMoveTreeError('La posición inicial no puede promoverse.')
  let changed = false
  while (isAnalysisMoveNode(current)) {
    const siblings = current.parent.children
    const index = siblings.indexOf(current)
    if (index > 0) { siblings.splice(index, 1); siblings.unshift(current); changed = true }
    current = current.parent
  }
  return { tree: copy, selectedId: nodeId, changed }
}

export function deleteAnalysisVariation(tree: AnalysisMoveTree, nodeId: string): AnalysisMoveTreeMutation {
  const copy = cloneAnalysisMoveTree(tree)
  const node = findAnalysisMoveNode(copy, nodeId)
  if (!isAnalysisMoveNode(node)) throw new AnalysisMoveTreeError('La posición inicial no puede eliminarse.')
  const parent = node.parent
  parent.children = parent.children.filter(child => child !== node)
  const removed = new Set<string>()
  const collect = (item: AnalysisMoveNode) => { removed.add(item.id); item.children.forEach(collect) }
  collect(node)
  copy.nodes = copy.nodes.filter(item => !removed.has(item.id))
  return { tree: copy, selectedId: parent.id, changed: true }
}

function analysisMoveToken(node: AnalysisMoveNode, forceNumber: boolean) {
  const number = node.color === 'w' ? `${node.moveNumber}.` : forceNumber ? `${node.moveNumber}...` : ''
  return [number, node.san, ...node.nags, node.comment ? `{${node.comment.replace(/[{}]/g, '').trim()}}` : ''].filter(Boolean).join(' ')
}

function analysisMoveLine(start: AnalysisMoveNode, forceFirstNumber = true): string {
  const tokens: string[] = []
  let current: AnalysisMoveNode | undefined = start
  let first = true
  while (current) {
    tokens.push(analysisMoveToken(current, forceFirstNumber && first))
    if (current.parent.children[0] === current) {
      current.parent.children.slice(1).forEach(variation => tokens.push(`(${analysisMoveLine(variation, true)})`))
    }
    current = current.children[0]
    first = false
  }
  return tokens.join(' ').trim()
}

export function serializeAnalysisMoveTree(tree: AnalysisMoveTree, source = '') {
  const headers = source.match(/^\s*\[[^\r\n]*\]\s*$/gm)?.map(line => line.trim()) ?? []
  const result = pgnMovetext(source).match(/(?:1-0|0-1|1\/2-1\/2|\*)\s*$/)?.[0] ?? '*'
  const movetext = tree.root.children[0] ? `${analysisMoveLine(tree.root.children[0])} ${result}` : result
  return `${headers.length ? `${headers.join('\n')}\n\n` : ''}${movetext}`.trim()
}

export function analysisMoveMainline(tree: AnalysisMoveTree) {
  const line: AnalysisMoveNode[] = []
  let current = tree.root.children[0]
  while (current) { line.push(current); current = current.children[0] }
  return line
}

export function analysisMoveSnapshots(tree: AnalysisMoveTree): ReplaySnapshot[] {
  return [
    { fen: tree.root.fen, ply: 0, label: 'Posición inicial' },
    ...analysisMoveMainline(tree).map(node => ({ fen: node.fen, ply: node.ply, label: `${node.moveNumber}${node.color === 'w' ? '.' : '…'} ${node.san}`, san: node.san })),
  ]
}

export function findAnalysisMoveNode(tree: AnalysisMoveTree, id: string | null) {
  if (!id || id === 'root') return tree.root
  return tree.nodes.find(node => node.id === id) ?? tree.root
}

export function flattenAnalysisMoveTree(tree: AnalysisMoveTree) {
  const result: Array<AnalysisMoveRoot | AnalysisMoveNode> = [tree.root]
  const visit = (node: AnalysisMoveNode) => { result.push(node); node.children.forEach(visit) }
  tree.root.children.forEach(visit)
  return result
}

export function lastAnalysisMoveInLine(start: AnalysisMoveRoot | AnalysisMoveNode) {
  let current = start
  while (current.children[0]) current = current.children[0]
  return current
}

export function siblingAnalysisMove(node: AnalysisMoveRoot | AnalysisMoveNode, offset: -1 | 1) {
  if (node.id === 'root' || !node.parent) return node
  const siblings = node.parent.children
  const next = siblings.indexOf(node) + offset
  return siblings[next] ?? node
}
