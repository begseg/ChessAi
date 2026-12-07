import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import { describe, expect, it } from 'vitest'
import { expectCssFragment } from '../test/cssContract'

const styles = readFileSync(resolve(process.cwd(), 'src/index.css'), 'utf8')

describe('Backoffice button visual contract', () => {
  it('uses a compact action scale without changing the public call-to-action system', () => {
    expect(styles).toContain('.admin-shell .button:not(.record-icon-action)')
    expect(styles).toMatch(/min-height:\s*clamp\(36px,\s*2\.2vw,\s*40px\)/)
    expectCssFragment(styles, 'font-size: clamp(12px, .74vw, 15px)')
    expect(styles).toContain('.admin-shell .button-small:not(.record-icon-action)')
  })

  it('preserves compact grid icons and readable mobile actions', () => {
    expect(styles).toContain('.admin-shell .record-actions .button')
    expect(styles).toMatch(/\.admin-shell \.record-actions \.button\s*\{[\s\S]*?font-size:\s*0;/)
    expect(styles).toMatch(/@media \(max-width:\s*48rem\)[\s\S]*?\.admin-shell \.button:not\(\.record-icon-action\)[\s\S]*?min-height:\s*40px;/)
  })
})
