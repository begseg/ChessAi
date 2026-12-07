import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import { describe, expect, it } from 'vitest'
import { expectCssFragment } from '../test/cssContract'

const styles = readFileSync(resolve(process.cwd(), 'src/index.css'), 'utf8')

describe('Practice game legacy responsive contract', () => {
  it('derives the board frame from both available viewport axes', () => {
    expect(styles).toContain('--practice-panel-size: clamp(280px, 25vw, 360px)')
    expectCssFragment(styles, 'calc(100vw - var(--practice-panel-size) - var(--practice-layout-gap) - 72px)')
    expect(styles).toContain('calc(100dvh - var(--cf-header-height) - 108px)')
    expect(styles).toContain('grid-template-columns: var(--practice-frame-size) var(--practice-panel-size)')
  })

  it('renders the selected legacy 12 by 12 decorative frame around the playable board', () => {
    expect(styles).toContain('.battle-practice-page .practice-board.has-board-border-image::before')
    expectCssFragment(styles, 'width: 150%; height: 75%; background-image: var(--board-border-image)')
    expectCssFragment(styles, '.practice-board-stage:has(.practice-board.has-board-border-image) .practice-board-shell')
    expectCssFragment(styles, 'width: calc(var(--practice-frame-size) * .666667)')
  })

  it('keeps the moves panel readable and scrolls only its variable content', () => {
    expect(styles).toMatch(/\.battle-practice-page \.practice-sidepanel \{[^}]*width: 100%;[^}]*overflow: hidden;/)
    expect(styles).toMatch(/\.battle-practice-page \.move-list \{[^}]*flex: 1 1 auto;[^}]*overflow-y: auto;/)
    expect(styles).toContain('font: 800 16px var(--cf-serif)')
    expect(styles).toContain('.game-side-tablist')
    expectCssFragment(styles, '.battle-practice-page .practice-sidepanel > .game-side-tabpanels { min-height: 0; flex: 1 1 auto; }')
    expectCssFragment(styles, 'grid-template-columns: minmax(0,1fr)')
  })

  it('stacks at the legacy narrow breakpoint and gives phones their own geometry', () => {
    expect(styles).toContain('@media (max-width: 760px)')
    expect(styles).toContain('--practice-frame-size: min(560px, calc(100vw - 40px))')
    expect(styles).toContain('@media (max-width: 480px)')
    expect(styles).toContain('--practice-frame-size: min(100vw - 20px, 440px)')
  })

  it('keeps confirmation and result dialogs proportionate at every viewport size', () => {
    expectCssFragment(styles, '.practice-board-dialog.is-game-confirmation { width: min(calc(100vw - 32px), 480px)')
    expectCssFragment(styles, '.practice-board-dialog.is-game-result { width: min(calc(100vw - 32px), 540px)')
    expectCssFragment(styles, 'grid-template-columns: minmax(120px, .8fr) minmax(180px, 1.2fr)')
    expect(styles).toMatch(/\.practice-board-dialog \.practice-result-actions \{[^}]*grid-template-columns: repeat\(2, minmax\(0, 1fr\)\)/)
    expect(styles).toMatch(/@media \(max-width:\s*360px\)[\s\S]*?\.practice-board-dialog \.practice-dialog-actions,[\s\S]*?\.practice-board-dialog \.practice-result-actions\s*\{[^}]*grid-template-columns:\s*minmax\(0,\s*1fr\);/)
    expect(styles).toContain('@media (max-height: 560px)')
  })
})
