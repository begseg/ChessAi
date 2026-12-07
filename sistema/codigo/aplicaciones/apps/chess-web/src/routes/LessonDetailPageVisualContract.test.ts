import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import { describe, expect, it } from 'vitest'

const styles = readFileSync(resolve(process.cwd(), 'src/routes/LessonDetailPage.css'), 'utf8')

describe('contrato visual de la lección de Aprender', () => {
  it('centra el tablero y conserva el contorno global sin recortarlo', () => {
    expect(styles).toMatch(/\.lesson-detail-page\s*\{[\s\S]*?width:\s*100%/)
    expect(styles).toContain('grid-template-rows: auto minmax(0, 1fr)')
    expect(styles).toContain('width: min(calc(100% - 24px), 1500px)')
    expect(styles).toContain('--lesson-panel-size: clamp(280px, 25vw, 360px)')
    expect(styles).toContain('--lesson-layout-gap: clamp(18px, 2.25vw, 34px)')
    expect(styles).toContain('calc(100dvh - var(--cf-header-height) - 170px)')
    expect(styles).toContain('grid-template-columns: var(--lesson-board-size) var(--lesson-panel-size)')
    expect(styles).toContain('justify-content: center')
    expect(styles).toMatch(/\.lesson-detail-board-card \.shared-chess-board-frame\s*\{[\s\S]*?width:\s*100%[\s\S]*?height:\s*100%/)
    expect(styles).toContain('.lesson-detail-board-card .shared-chess-board-frame.has-board-border-image')
    expect(styles).toContain('.lesson-detail-board-card .practice-board.has-board-border-image::before')
    expect(styles).toContain('background: var(--board-border-image) center / cover no-repeat')
    expect(styles).toContain('padding: 8%')
    expect(styles).toContain('@media (max-width: 760px)')
    expect(styles).toContain('--lesson-board-size: min(560px, calc(100vw - 40px))')
    expect(styles).toContain('@media (max-width: 480px)')
    expect(styles).toContain('--lesson-board-size: min(calc(100vw - 20px), 440px)')
  })
})
