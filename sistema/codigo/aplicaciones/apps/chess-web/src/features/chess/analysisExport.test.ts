import { describe, expect, it, vi } from 'vitest'
import { buildAnalysisExportPgn, copyAnalysisText } from './analysisExport'
import { createAnalysisMoveTree, parseAnalysisMoveTree } from './analysisMoveTree'

const initial = 'rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1'

describe('analysisExport', () => {
  it('exports canonical headers, comments, NAG and the complete variation tree', () => {
    const source = '[Event "Partida origen"]\n[White "Ana"]\n[Black "Luis"]\n[Annotator "QA"]\n[Result "*"]\n\n1. e4 $1 {centro} e5 (1... c5 2. Nf3) 2. Nf3 *'
    const tree = parseAnalysisMoveTree(source, initial)
    const exported = buildAnalysisExportPgn({ tree, sourcePgn: source, positionFen: initial, variant: 'standard', now: new Date(2026, 10, 27) })

    expect(exported).toContain('[Event "Partida origen"]')
    expect(exported).toContain('[White "Ana"]')
    expect(exported).toContain('[Black "Luis"]')
    expect(exported).toContain('[Annotator "QA"]')
    expect(exported).toContain('1. e4 $1 {centro} e5 (1... c5 2. Nf3) 2. Nf3 *')
    expect(exported).not.toContain('[SetUp "1"]')
  })

  it('exports a free position as a coherent SetUp/FEN PGN with its variant', () => {
    const fen = '4k3/8/8/8/8/8/4P3/4K3 b - - 7 18'
    const exported = buildAnalysisExportPgn({ tree: createAnalysisMoveTree(fen), sourcePgn: '', positionFen: fen, variant: 'handicap', title: 'Posición preparada', now: new Date(2026, 10, 27) })

    expect(exported).toContain('[Event "Posición preparada"]')
    expect(exported).toContain('[Date "2026.11.27"]')
    expect(exported).toContain('[SetUp "1"]')
    expect(exported).toContain(`[FEN "${fen}"]`)
    expect(exported).toContain('[Variant "Handicap"]')
    expect(exported.trim().endsWith('*')).toBe(true)
  })

  it('derives a terminal result from the exported main line', () => {
    const tree = parseAnalysisMoveTree('1. f3 e5 2. g4 Qh4# *', initial)
    const exported = buildAnalysisExportPgn({ tree, sourcePgn: '[Result "*"]', positionFen: initial, variant: 'standard' })
    expect(exported).toContain('[Result "0-1"]')
    expect(exported.trim().endsWith('0-1')).toBe(true)
  })

  it('uses a hidden textarea when the Clipboard API is unavailable and restores focus', async () => {
    const trigger = document.createElement('button')
    document.body.appendChild(trigger)
    trigger.focus()
    const execCommand = vi.fn(() => true)
    Object.defineProperty(document, 'execCommand', { configurable: true, value: execCommand })

    await expect(copyAnalysisText('fen-value', document, undefined)).resolves.toBe('fallback')
    expect(execCommand).toHaveBeenCalledWith('copy')
    expect(document.body.querySelector('textarea')).toBeNull()
    expect(document.activeElement).toBe(trigger)
    trigger.remove()
  })

  it('falls back locally when the Clipboard API rejects the permission request', async () => {
    const clipboard = { writeText: vi.fn().mockRejectedValue(new Error('denied')) } as unknown as Clipboard
    const execCommand = vi.fn(() => true)
    Object.defineProperty(document, 'execCommand', { configurable: true, value: execCommand })

    await expect(copyAnalysisText('fen-value', document, clipboard)).resolves.toBe('fallback')
    expect(clipboard.writeText).toHaveBeenCalledWith('fen-value')
    expect(execCommand).toHaveBeenCalledWith('copy')
  })
})
