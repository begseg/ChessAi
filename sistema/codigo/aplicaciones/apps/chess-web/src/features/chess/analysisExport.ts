import { Chess } from 'chess.js'
import type { AnalysisVariant } from './analysisImport'
import { analysisMoveMainline, serializeAnalysisMoveTree, type AnalysisMoveTree } from './analysisMoveTree'

export const standardAnalysisFen = 'rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1'

type AnalysisExportOptions = {
  tree: AnalysisMoveTree | null
  sourcePgn: string
  positionFen: string
  variant: AnalysisVariant
  title?: string
  preserveSourceResult?: boolean
  now?: Date
}

function parseHeaderEntries(source: string) {
  const entries: Array<[string, string]> = []
  source.replace(/^\s*\[([^\s\]]+)\s+"((?:\\.|[^"\\])*)"\s*\]\s*$/gm, (_, name: string, value: string) => {
    entries.push([name, value.replace(/\\(["\\])/g, '$1')])
    return ''
  })
  return entries
}

function escapeHeader(value: string) {
  return value.replace(/\\/g, '\\\\').replace(/"/g, '\\"').replace(/[\r\n]+/g, ' ').trim()
}

function pgnDate(date: Date) {
  const part = (value: number) => String(value).padStart(2, '0')
  return `${date.getFullYear()}.${part(date.getMonth() + 1)}.${part(date.getDate())}`
}

function variantHeader(variant: AnalysisVariant) {
  if (variant === 'chess960') return 'Chess960'
  if (variant === 'crazyhouse') return 'Crazyhouse'
  if (variant === 'threecheck') return 'Three-check'
  if (variant === 'handicap') return 'Handicap'
  return null
}

function resultFromTree(tree: AnalysisMoveTree | null, sourceResult: string | undefined, preserveSourceResult: boolean) {
  if (!tree?.root.children.length) return '*'
  const last = analysisMoveMainline(tree).at(-1)
  if (last) {
    try {
      const game = new Chess(last.fen)
      if (game.isCheckmate()) return game.turn() === 'w' ? '0-1' : '1-0'
      if (game.isDraw()) return '1/2-1/2'
    } catch { /* the validated tree still exports with an open result */ }
  }
  return preserveSourceResult && /^(?:1-0|0-1|1\/2-1\/2|\*)$/.test(sourceResult ?? '') ? sourceResult! : '*'
}

/** Builds the complete, local PGN represented by the analysis workspace. */
export function buildAnalysisExportPgn({ tree, sourcePgn, positionFen, variant, title = 'Análisis ChessFace', preserveSourceResult = true, now = new Date() }: AnalysisExportOptions) {
  const sourceHeaders = parseHeaderEntries(sourcePgn)
  const sourceByName = new Map(sourceHeaders.map(([name, value]) => [name.toLowerCase(), value]))
  const rootFen = tree?.root.fen || positionFen
  // No-move exports are explicit diagrams. SetUp/FEN prevents consumers from
  // treating even a standard-looking diagram as a replay from an unknown game.
  const positionOnly = !tree?.root.children.length
  const result = resultFromTree(tree, sourceByName.get('result'), preserveSourceResult)
  const required: Array<[string, string]> = [
    ['Event', sourceByName.get('event') || title],
    ['Site', sourceByName.get('site') || 'ChessFace'],
    ['Date', sourceByName.get('date') || pgnDate(now)],
    ['Round', sourceByName.get('round') || '-'],
    ['White', sourceByName.get('white') || 'Blancas'],
    ['Black', sourceByName.get('black') || 'Negras'],
    ['Result', result],
  ]
  if (positionOnly || rootFen !== standardAnalysisFen) required.push(['SetUp', '1'], ['FEN', rootFen])
  const explicitVariant = variantHeader(variant)
  if (explicitVariant) required.push(['Variant', explicitVariant])

  const reserved = new Set(['event', 'site', 'date', 'round', 'white', 'black', 'result', 'setup', 'fen', 'variant'])
  const extras = sourceHeaders.filter(([name]) => !reserved.has(name.toLowerCase()))
  const headerText = [...required, ...extras].map(([name, value]) => `[${name} "${escapeHeader(value)}"]`).join('\n')
  let movetext = result
  if (tree?.root.children[0]) {
    movetext = serializeAnalysisMoveTree(tree).replace(/(?:1-0|0-1|1\/2-1\/2|\*)\s*$/, result)
  }
  return `${headerText}\n\n${movetext.trim()}\n`
}

/** Clipboard API with the same hidden-textarea fallback used by legacy. */
export async function copyAnalysisText(value: string, documentRef = document, clipboard = typeof navigator === 'undefined' ? undefined : navigator.clipboard) {
  if (!value.trim()) throw new Error('No hay contenido para copiar.')
  if (clipboard?.writeText) {
    try { await clipboard.writeText(value); return 'clipboard' as const }
    catch { /* permission denied: continue with the local selection fallback */ }
  }
  const previousFocus = documentRef.activeElement instanceof HTMLElement ? documentRef.activeElement : null
  const field = documentRef.createElement('textarea')
  field.value = value
  field.setAttribute('readonly', '')
  field.style.cssText = 'position:fixed;left:-9999px;top:0;opacity:0;'
  documentRef.body.appendChild(field)
  try {
    field.focus()
    field.select()
    const execute = (documentRef as Document & { execCommand?: (command: string) => boolean }).execCommand
    if (!execute?.call(documentRef, 'copy')) throw new Error('Copia no disponible.')
    return 'fallback' as const
  } finally {
    field.remove()
    previousFocus?.focus()
  }
}
