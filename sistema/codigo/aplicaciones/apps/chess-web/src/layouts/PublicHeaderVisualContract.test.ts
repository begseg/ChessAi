import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import { describe, expect, it } from 'vitest'
import { expectCssFragment } from '../test/cssContract'

const globalStyles = readFileSync(resolve(process.cwd(), 'src/index.css'), 'utf8')
const identityStyles = readFileSync(resolve(process.cwd(), 'src/routes/LegacyIdentityPages.css'), 'utf8')

describe('contrato visual del encabezado global', () => {
  it('dimensiona todos los modos con las mismas variables responsive', () => {
    expect(globalStyles).toContain('--cf-header-height: 64px')
    expect(globalStyles).toContain('--cf-global-header-brand-mark: 42px')
    expect(globalStyles).toContain('--cf-global-header-brand-text: 25px')
    expect(globalStyles).toContain('--cf-global-header-control-height: 36px')
    expect(globalStyles).toContain('--cf-global-header-nav-font: 16px')
    expect(globalStyles).toContain('.site-shell.cf-visual-system .cf-unified-header .cf-header-inner')
    expect(globalStyles).toContain('width: var(--cf-global-header-brand-mark) !important')
    expect(globalStyles).toContain('font-size: var(--cf-global-header-brand-text) !important')
    expect(globalStyles).toContain('height: var(--cf-global-header-control-height) !important')
    expect(globalStyles).toContain('font-size: var(--cf-global-header-nav-font) !important')
    expect(globalStyles).toContain('--cf-header-height: 56px')
    expect(globalStyles).toContain('--cf-global-header-nav-font: 15px')
    expect(globalStyles).toContain('--cf-header-height: 40px')
    expect(globalStyles).toContain('--cf-global-header-nav-font: 14px')
  })

  it('impide que identidad vuelva a introducir tamaños propios', () => {
    expect(identityStyles).toContain('height: var(--cf-header-height)')
    expect(identityStyles).toContain('width: var(--cf-global-header-brand-mark)')
    expect(identityStyles).toContain('font-size: var(--cf-global-header-brand-text)')
    expect(identityStyles).not.toContain('width: 22.5px')
    expect(identityStyles).not.toContain('height: 56px')
  })

  it('mantiene visible el encabezado global durante el desplazamiento', () => {
    expect(globalStyles).toContain('position: sticky !important;')
    expect(globalStyles).toContain('top: 0 !important;')
    expectCssFragment(
      globalStyles,
      '.site-shell.cf-visual-system.auth-route-shell .cf-unified-header.cf-header-auth',
    )
    expect(globalStyles).toContain('position: fixed !important;')
  })
})
