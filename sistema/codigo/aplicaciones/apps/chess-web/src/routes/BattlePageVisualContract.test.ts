import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import { describe, expect, it } from 'vitest'

const battleStyles = readFileSync(resolve(process.cwd(), 'src/routes/BattlePage.css'), 'utf8')

describe('BattlePage create-game visual contract', () => {
  it('keeps the legacy short-viewport dialog dimensions independent from the root rem scale', () => {
    expect(battleStyles).toContain('@media (max-width: 1366px), (max-height: 864px)')
    expect(battleStyles).toContain('width: min(980px, calc(100svw - 16px))')
    expect(battleStyles).toContain('height: min(720px, calc(100dvh - var(--cf-header-height) - 16px))')
  })

  it('keeps two columns on landscape tablets and stacks only at the mobile boundary', () => {
    expect(battleStyles).toContain('@media (max-width: 1024px)')
    expect(battleStyles).toContain('grid-template-columns: minmax(0, 1.55fr) minmax(280px, .9fr)')
    expect(battleStyles).toContain('grid-template-columns: minmax(0, 1.45fr) minmax(270px, .9fr)')
    expect(battleStyles).toMatch(/@media \(max-width: 768px\)[\s\S]*?\.legacy-create-game-grid \{ grid-template-columns: 1fr; \}/)
    expect(battleStyles).toContain('.legacy-battle-tabs button { min-height: 36px;')
    expect(battleStyles).toContain('font-size: 12px;')
  })

  it('compacts vertical spacing on short screens without hiding the fixed footer', () => {
    expect(battleStyles).toContain('@media (max-height: 864px) and (min-width: 769px)')
    expect(battleStyles).toMatch(/\.legacy-quick-match-header \{ min-height: 56px; margin-bottom: 7px;/)
    expect(battleStyles).toMatch(/\.legacy-battle-group \{ gap: 5px; margin-top: 7px; padding: 7px; \}/)
    expect(battleStyles).toMatch(/\.legacy-time-controls button \{ min-height: 30px; \}/)
    expect(battleStyles).toMatch(/\.legacy-create-game footer \{ min-height: 48px; padding: 6px 12px;/)
  })

  it('lets the bot list consume available height before introducing its own scroll', () => {
    expect(battleStyles).toContain('max-height: clamp(248px, calc(100dvh - var(--cf-header-height) - 370px), 400px)')
    expect(battleStyles).toMatch(/@media \(max-width: 768px\)[\s\S]*?\.legacy-bot-list \{ max-height: min\(320px, 45dvh\); \}/)
    expect(battleStyles).toMatch(/@media \(max-width: 480px\)[\s\S]*?\.legacy-bot-list \{ max-height: min\(280px, 42dvh\); \}/)
  })
})
