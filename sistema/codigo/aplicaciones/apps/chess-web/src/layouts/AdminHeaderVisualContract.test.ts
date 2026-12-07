import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import { describe, expect, it } from 'vitest'
import { expectCssFragment } from '../test/cssContract'

const styles = readFileSync(resolve(process.cwd(), 'src/index.css'), 'utf8')

describe('Backoffice header visual contract', () => {
  it('keeps the complete brand in a header spanning the sidebar and content', () => {
    expectCssFragment(styles, 'grid-template-rows: var(--admin-header-height) minmax(0,1fr)')
    expect(styles).toMatch(/\.admin-header\s*\{[\s\S]*?grid-column:\s*1 \/ -1;/)
    expect(styles).toContain('.admin-brand .cf-brand-text')
    expect(styles).not.toContain('.admin-brand .cf-brand-wordmark')
  })

  it('places the sidebar below the header and collapses it into the mobile menu', () => {
    expect(styles).toMatch(/\.admin-sidebar\s*\{[\s\S]*?top:\s*var\(--admin-header-height\);[\s\S]*?height:\s*calc\(100vh - var\(--admin-header-height\)\)/)
    expect(styles).toMatch(/@media \(max-width:\s*960px\)[\s\S]*?\.admin-sidebar\s*\{[\s\S]*?position:\s*fixed;/)
    expect(styles).toContain('@media (max-width: 420px)')
  })
})
