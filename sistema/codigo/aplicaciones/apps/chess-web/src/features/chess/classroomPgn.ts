import { Chess } from 'chess.js'

export type ClassroomPgn = {
  pgn: string
  exportPgn: string
  initialFen: string
  finalFen: string
  mainlineMoves: string[]
  mainlineFens: string[]
  variationCount: number
  tree: ClassroomPgnNode
  selectedPath: string
}

export type ClassroomPgnNode = { path: string; san: string; fen: string; plyIndex: number; children: ClassroomPgnNode[] }
export type ClassroomPgnNavigationDirection = 'first' | 'previous' | 'next' | 'last'

const headerPattern = /^\s*\[([A-Za-z]+)\s+"((?:[^"\\]|\\.)*)"\]\s*$/gm
const resultTokens = new Set(['1-0', '0-1', '1/2-1/2', '*'])

export function parseClassroomPgn(value: string): ClassroomPgn {
  const pgn = (value ?? '').trim().replace(/\r\n?/g, '\n')
  if (!pgn || pgn.length > 65_535) throw new Error('El PGN está vacío o excede el tamaño permitido.')

  const headers = new Map<string, string>()
  for (const match of pgn.matchAll(headerPattern)) headers.set(match[1].toUpperCase(), unescapeHeader(match[2]))
  const initial = new Chess(headers.get('FEN'))
  let moveText = pgn.replace(headerPattern, ' ')
  moveText = moveText.replace(/\{[^{}]*\}|;[^\r\n]*/g, ' ')
  if (/[{}\[\]]/.test(moveText)) throw new Error('El PGN contiene comentarios o cabeceras incompletos.')
  moveText = moveText.replace(/([()])/g, ' $1 ').replace(/(?<!\d)\d+\.(?:\.\.)?/g, ' ')
  const tokens = moveText.split(/\s+/).filter(Boolean)
  const cursor = { index: 0 }
  const tree: ClassroomPgnNode = { path: 'root', san: 'Inicio', fen: initial.fen(), plyIndex: 0, children: [] }
  const parsed = parseLine(tokens, cursor, initial.fen(), true, tree)
  if (cursor.index !== tokens.length || parsed.moves.length === 0) throw new Error('El PGN no contiene movimientos válidos.')
  return {
    pgn,
    exportPgn: buildExportPgn(initial.fen(), parsed.movetext),
    initialFen: initial.fen(),
    finalFen: parsed.finalFen,
    mainlineMoves: parsed.moves,
    mainlineFens: parsed.fens,
    variationCount: parsed.variations,
    tree,
    selectedPath: parsed.lastNode?.path ?? 'root',
  }
}

function parseLine(tokens: string[], cursor: { index: number }, startFen: string, root: boolean, startNode: ClassroomPgnNode) {
  const board = new Chess(startFen)
  const moves: string[] = []
  const fens = [startFen]
  const movetext: string[] = []
  let beforeLastMoveFen: string | null = null
  let beforeLastNode: ClassroomPgnNode | null = null
  let currentNode = startNode
  let variations = 0
  let terminated = false
  let closed = root

  while (cursor.index < tokens.length) {
    const token = tokens[cursor.index++]
    if (token === ')') {
      if (root) throw new Error('El PGN contiene un cierre de variante inesperado.')
      closed = true
      break
    }
    if (token === '(') {
      if (terminated || !beforeLastMoveFen || !beforeLastNode) throw new Error('La variante PGN no tiene una posición de origen válida.')
      const branch = parseLine(tokens, cursor, beforeLastMoveFen, false, beforeLastNode)
      variations += 1 + branch.variations
      movetext.push(`(${branch.movetext})`)
      continue
    }
    if (/^\$\d+$/.test(token)) continue
    if (resultTokens.has(token)) { terminated = true; continue }
    if (terminated) throw new Error('El PGN contiene movimientos después del resultado.')

    const san = token.replace(/[!?]+$/, '')
    if (!san) throw new Error('El PGN contiene una jugada vacía.')
    beforeLastMoveFen = board.fen()
    beforeLastNode = currentNode
    const fullmove = Number.parseInt(beforeLastMoveFen.split(/\s+/)[5] ?? '1', 10) || 1
    const side = board.turn()
    const move = board.move(san)
    const canonicalSan = move.san
    movetext.push(side === 'w' ? `${fullmove}. ${canonicalSan}` : moves.length === 0 ? `${fullmove}... ${canonicalSan}` : canonicalSan)
    moves.push(canonicalSan)
    fens.push(board.fen())
    const node: ClassroomPgnNode = { path: childPath(currentNode, currentNode.children.length), san: canonicalSan, fen: board.fen(), plyIndex: currentNode.plyIndex + 1, children: [] }
    currentNode.children.push(node)
    currentNode = node
  }

  if (!closed) throw new Error('El PGN contiene una variante sin cierre.')
  return { finalFen: board.fen(), moves, fens, variations, movetext: movetext.join(' '), lastNode: currentNode === startNode ? null : currentNode }
}

const childPath = (parent: ClassroomPgnNode, index: number) => parent.path === 'root' ? String(index) : `${parent.path}/${index}`

function assignPaths(node: ClassroomPgnNode, path = 'root', plyIndex = 0) {
  node.path = path; node.plyIndex = plyIndex
  node.children.forEach((child, index) => assignPaths(child, childPath(node, index), plyIndex + 1))
}

export function findClassroomPgnNode(root: ClassroomPgnNode, path: string): ClassroomPgnNode | null {
  if (path === 'root') return root
  let current = root
  for (const part of path.split('/')) {
    const index = Number.parseInt(part, 10)
    if (!Number.isInteger(index) || !current.children[index]) return null
    current = current.children[index]
  }
  return current
}

/** Mirrors LMSCourse.ClassroomMoveTree.navigate exactly: up reaches the root,
 * left reaches the parent, right takes the first child and down follows first
 * children until the end of the currently selected line. */
export function navigateClassroomPgnNode(
  root: ClassroomPgnNode,
  currentPath: string,
  direction: ClassroomPgnNavigationDirection,
) {
  let target = findClassroomPgnNode(root, currentPath) ?? root
  if (direction === 'first') return root
  if (direction === 'previous') return findParent(root, target.path) ?? target
  if (direction === 'next') return target.children[0] ?? target
  while (target.children.length > 0) target = target.children[0]
  return target
}

function treeMovetext(root: ClassroomPgnNode, start = root.children[0], forceFirstNumber = true): string {
  if (!start) return ''
  const tokens: string[] = []
  let current: ClassroomPgnNode | undefined = start
  let first = true
  while (current) {
    const parentFields = parentFen(root, current.path).split(/\s+/)
    const side = parentFields[1] ?? 'w'; const fullmove = Number.parseInt(parentFields[5] ?? '1', 10) || 1
    tokens.push(side === 'w' ? `${fullmove}. ${current.san}` : forceFirstNumber && first ? `${fullmove}... ${current.san}` : current.san)
    const parent = findParent(root, current.path)
    if (parent?.children[0] === current) parent.children.slice(1).forEach((branch) => tokens.push(`(${treeMovetext(root, branch, true)})`))
    current = current.children[0]
    first = false
  }
  return tokens.join(' ')
}

const findParent = (root: ClassroomPgnNode, path: string) => path === 'root' || !path.includes('/') ? root : findClassroomPgnNode(root, path.slice(0, path.lastIndexOf('/')))
const parentFen = (root: ClassroomPgnNode, path: string) => findParent(root, path)?.fen ?? root.fen

function pgnFromTree(root: ClassroomPgnNode) { return buildExportPgn(root.fen, treeMovetext(root)) }

export function appendClassroomPgnVariation(value: string, parentPath: string, san: string, fen: string) {
  const parsed = parseClassroomPgn(value); const parent = findClassroomPgnNode(parsed.tree, parentPath)
  if (!parent) throw new Error('La rama seleccionada ya no existe.')
  const existing = parent.children.find((node) => node.fen === fen || node.san === san)
  const node = existing ?? { path: '', san, fen, plyIndex: parent.plyIndex + 1, children: [] }
  if (!existing) parent.children.push(node)
  assignPaths(parsed.tree)
  return { pgn: pgnFromTree(parsed.tree), selectedPath: node.path }
}

export function promoteClassroomPgnVariation(value: string, path: string) {
  const parsed = parseClassroomPgn(value); const node = findClassroomPgnNode(parsed.tree, path)
  if (!node || path === 'root') throw new Error('La variante seleccionada no se puede promover.')
  let current = node
  while (current.path !== 'root') {
    const parent = findParent(parsed.tree, current.path); if (!parent) break
    const index = parent.children.indexOf(current); if (index > 0) { parent.children.splice(index, 1); parent.children.unshift(current) }
    current = parent
  }
  assignPaths(parsed.tree)
  return { pgn: pgnFromTree(parsed.tree), selectedPath: node.path }
}

export function deleteClassroomPgnVariation(value: string, path: string) {
  const parsed = parseClassroomPgn(value); const node = findClassroomPgnNode(parsed.tree, path); const parent = findParent(parsed.tree, path)
  if (!node || !parent || path === 'root') throw new Error('La rama seleccionada no se puede eliminar.')
  parent.children.splice(parent.children.indexOf(node), 1); assignPaths(parsed.tree)
  return { pgn: pgnFromTree(parsed.tree), selectedPath: parent.path }
}

function buildExportPgn(initialFen: string, movetext: string) {
  const headers = ['[Event "Classroom"]', '[Result "*"]']
  if (initialFen !== new Chess().fen()) {
    headers.push('[SetUp "1"]', `[FEN "${initialFen.replace(/"/g, '\\"')}"]`)
  }
  return `${headers.join('\n')}\n\n${movetext} *`
}

export function exportClassroomPgn(value: string) {
  return parseClassroomPgn(value).exportPgn
}

export function classroomPgnFilename(now = new Date()) {
  const pad = (value: number) => String(value).padStart(2, '0')
  return `classroom_pgn_${now.getFullYear()}${pad(now.getMonth() + 1)}${pad(now.getDate())}_${pad(now.getHours())}${pad(now.getMinutes())}${pad(now.getSeconds())}.pgn`
}

function unescapeHeader(value: string) {
  return value.replace(/\\"/g, '"').replace(/\\\\/g, '\\')
}
