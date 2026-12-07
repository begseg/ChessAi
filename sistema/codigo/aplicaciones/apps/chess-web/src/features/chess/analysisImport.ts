import { Chess } from 'chess.js'
import { createReplaySnapshots, type ReplaySnapshot } from './studyReplay'
import { validateAnalysisPosition } from './analysisBoardEditor'
import { analysisMoveSnapshots, parseAnalysisMoveTree, type AnalysisMoveTree } from './analysisMoveTree'

export type AnalysisVariant = 'standard' | 'chess960' | 'crazyhouse' | 'threecheck' | 'handicap'
export type AnalysisPgnImport = {
  source: string
  initialFen: string
  snapshots: ReplaySnapshot[]
  headers: Record<string, string>
  variant: AnalysisVariant
  hasComments: boolean
  hasVariations: boolean
  moveTree: AnalysisMoveTree
}

export class AnalysisImportError extends Error {
  constructor(message: string, cause?: unknown) {
    super(message)
    this.name = 'AnalysisImportError'
    this.cause = cause
  }
}

export function parseAnalysisPgnHeaders(source: string) {
  const headers: Record<string, string> = {}
  source.replace(/^\s*\[([^\s\]]+)\s+"((?:\\.|[^"\\])*)"\s*\]\s*$/gm, (_, name: string, value: string) => {
    headers[name] = value.replace(/\\(["\\])/g, '$1')
    return ''
  })
  return headers
}

export function analysisVariantFromHeader(value?: string): AnalysisVariant {
  const variant = value?.trim().toLowerCase() ?? ''
  if (variant.includes('crazy')) return 'crazyhouse'
  if (variant.includes('960') || variant.includes('fischer')) return 'chess960'
  if (variant.includes('three') || variant.includes('3-check') || variant.includes('3 check')) return 'threecheck'
  if (variant.includes('handicap') || variant.includes('custom')) return 'handicap'
  return 'standard'
}

/** Removes recursive annotation variations while keeping the main line. */
export function stripAnalysisPgnVariations(source: string) {
  let depth = 0
  let output = ''
  let inBraceComment = false
  let inLineComment = false
  for (let index = 0; index < source.length; index++) {
    const char = source[index]
    if (inLineComment) {
      if (char === '\n' || char === '\r') { inLineComment = false; if (depth === 0) output += char }
      continue
    }
    if (inBraceComment) {
      if (char === '}') inBraceComment = false
      continue
    }
    if (char === ';') { inLineComment = true; continue }
    if (char === '{') { inBraceComment = true; continue }
    if (char === '(') { depth++; continue }
    if (char === ')' && depth > 0) { depth--; continue }
    if (depth === 0) output += char
  }
  if (depth !== 0 || inBraceComment) throw new AnalysisImportError('El PGN contiene comentarios o variantes sin cerrar.')
  return output.replace(/\$\d+/g, ' ').replace(/[ \t]+/g, ' ').replace(/\s*\n\s*/g, '\n').trim()
}

export function importAnalysisFen(source: string) {
  const fen = source.trim()
  if (!fen) throw new AnalysisImportError('Ingresa una posición FEN.')
  const validation = validateAnalysisPosition(fen)
  if (!validation.valid) throw new AnalysisImportError(validation.errors.join(' '))
  try { return new Chess(fen).fen() }
  catch (error) { throw new AnalysisImportError('El FEN no se pudo interpretar.', error) }
}

export function importAnalysisPgn(source: string, standardFen: string): AnalysisPgnImport {
  const original = source.trim()
  if (!original) throw new AnalysisImportError('Ingresa o selecciona un PGN.')
  const headers = parseAnalysisPgnHeaders(original)
  const variant = analysisVariantFromHeader(headers.Variant)
  const initialFen = headers.FEN?.trim() || standardFen
  const validation = validateAnalysisPosition(initialFen)
  if (!validation.valid) throw new AnalysisImportError(`La posición inicial del PGN no es válida. ${validation.errors.join(' ')}`)
  const mainLine = stripAnalysisPgnVariations(original)
  const moveText = mainLine.replace(/^\s*\[[^\r\n]*\]\s*$/gm, ' ').trim()
  const hasMoves = Boolean(moveText.replace(/\b(?:1-0|0-1|1\/2-1\/2)\b|\*/g, ' ').replace(/\d+\.(?:\.\.)?/g, ' ').trim())
  if (variant === 'crazyhouse' && hasMoves) throw new AnalysisImportError('Los PGN Crazyhouse con ingresos de reserva deben abrirse mediante FEN; no se importará parcialmente.')

  let moveTree: AnalysisMoveTree
  try { moveTree = parseAnalysisMoveTree(original, initialFen) }
  catch (error) { throw new AnalysisImportError('No se pudieron reproducir las jugadas y variantes del PGN desde su posición inicial.', error) }
  const snapshots: ReplaySnapshot[] = hasMoves ? analysisMoveSnapshots(moveTree) : createReplaySnapshots(initialFen, '')
  if (hasMoves && snapshots.length <= 1) throw new AnalysisImportError('No se pudieron reproducir las jugadas del PGN desde su posición inicial.')
  return {
    source: original,
    initialFen,
    snapshots,
    headers,
    variant,
    hasComments: /\{|;/.test(original),
    hasVariations: /[()]/.test(original),
    moveTree,
  }
}
