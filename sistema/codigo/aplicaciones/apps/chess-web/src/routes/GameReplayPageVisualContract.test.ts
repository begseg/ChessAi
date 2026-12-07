import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import { describe, expect, it } from 'vitest'
import { expectCssFragment } from '../test/cssContract'

const globalStyles = readFileSync(resolve(process.cwd(), 'src/index.css'), 'utf8')

describe('GameReplayPage legacy side-panel visual contract', () => {
  it('keeps actions above navigation and gives the move list the remaining height', () => {
    expectCssFragment(globalStyles, '.legacy-gameviewer-primary-actions { min-height: 2.25rem; display: flex; align-items: center;')
    expectCssFragment(globalStyles, '.legacy-gameviewer-move-history .replay-moves { min-height: 4rem; max-height: none;')
    expectCssFragment(globalStyles, '.legacy-gameviewer-action-stack .position-details summary { min-height: 2rem;')
  })

  it('preserves desktop, tablet and mobile distributions with one tabbed side panel', () => {
    expect(globalStyles).toContain('@media (min-width: 1025px)')
    expect(globalStyles).toContain('@media (min-width: 768px) and (max-width: 1024px)')
    expect(globalStyles).toContain('@media (max-width: 767px)')
    expectCssFragment(globalStyles, '.legacy-gameviewer-side-column.game-side-tabs { display: flex; grid-template-rows: none; gap: 0; }')
    expectCssFragment(globalStyles, '.legacy-gameviewer-side-column.game-side-tabs .game-side-tabpanels > section:not([hidden]) { display: flex; }')
  })

  it('contains the illustrated split border inside the live board column', () => {
    expectCssFragment(globalStyles, '.legacy-gameviewer-board-section .classroom-board-stage-slot:has( .practice-board.has-player-appearance-split.has-board-border-image ) { width: 100%; aspect-ratio: 1; display: grid; place-items: center; overflow: hidden; }')
    expectCssFragment(globalStyles, '.legacy-gameviewer-board-section .classroom-board-stage-slot:has( .practice-board.has-player-appearance-split.has-board-border-image ) .shared-chess-board-frame { width: 84%; min-width: 0; margin-inline: auto; }')
  })

  it('sizes the live board from the available viewport without forcing page scroll', () => {
    expect(globalStyles).toContain('calc(100dvh - var(--cf-header-height) - 11.5rem)')
    expect(globalStyles).toContain('calc(100dvh - var(--cf-header-height) - 10.5rem)')
    expect(globalStyles).toContain('calc(100svw - 24rem)')
    expect(globalStyles).toContain('calc(100svw - 26rem)')
  })

  it('keeps the game chat composer at the bottom of the side panel', () => {
    expectCssFragment(globalStyles, '.legacy-gameviewer-side-column.game-side-tabs .game-chat-messages { min-height: 4rem; flex: 1 1 auto; }')
    expectCssFragment(globalStyles, '.legacy-gameviewer-side-column.game-side-tabs .game-chat-form { flex: 0 0 auto; margin-top: auto; }')
  })

  it('gives replay positions more space than the engine and keeps analysis navigation on one row', () => {
    expectCssFragment(globalStyles, '.game-analysis-workspace { min-height: 0; padding: 0.85rem 1rem; display: grid; grid-template-rows: auto minmax(11rem, 0.75fr) minmax(16rem, 1.25fr);')
    expectCssFragment(globalStyles, '.game-analysis-positions > .replay-controls { display: grid; grid-template-columns: repeat(5, minmax(0, 1fr));')
    expectCssFragment(globalStyles, '.game-analysis-move-tree .analysis-move-row { grid-template-columns: 2.3rem minmax(0, 1fr); }')
  })
})
