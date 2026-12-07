import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import { describe, expect, it } from 'vitest'

const styles = readFileSync(resolve(process.cwd(), 'src/routes/LegacyPuzzlesPage.css'), 'utf8')

describe('contrato visual del tablero de Entrenar', () => {
  it('replica la arena responsive de las partidas y aprovecha el alto disponible', () => {
    expect(styles).toContain('--puzzle-panel-size: clamp(280px, 25vw, 360px)')
    expect(styles).toContain('--puzzle-layout-gap: clamp(18px, 2.25vw, 34px)')
    expect(styles).toContain('calc(100dvh - var(--cf-header-height) - 220px)')
    expect(styles).toContain('width: min(calc(100% - 24px), 1500px)')
    expect(styles).toContain('grid-template-columns: var(--puzzle-game-width) var(--puzzle-panel-size)')
    expect(styles).toContain('justify-content: center')
    expect(styles).toMatch(/\.legacy-puzzle-board \.practice-game\s*\{[\s\S]*?width:\s*100%[\s\S]*?grid-template-columns:\s*minmax\(0, 1fr\)/)
    expect(styles).toContain('height: var(--puzzle-game-height)')
    expect(styles).toContain('@media (max-width: 760px)')
    expect(styles).toContain('--puzzle-game-width: min(620px, calc(100vw - 24px))')
    expect(styles).toContain('@media (max-width: 480px)')
    expect(styles).toContain('--puzzle-game-width: min(440px, calc(100vw - 12px))')
  })
})
