import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import { describe, expect, it } from 'vitest'

const main = readFileSync(resolve(process.cwd(), 'src/main.tsx'), 'utf8')
const responsive = readFileSync(resolve(process.cwd(), 'src/responsive.css'), 'utf8')

describe('contrato responsive transversal', () => {
  it('carga la capa responsive después de los estilos globales', () => {
    expect(main.indexOf("import './responsive.css'")).toBeGreaterThan(main.indexOf("import './index.css'"))
  })

  it('cubre escritorio reducido, tableta, celular y poca altura', () => {
    expect(responsive).toContain('@media (max-width: 64rem)')
    expect(responsive).toContain('@media (max-width: 47.9375rem)')
    expect(responsive).toContain('@media (max-width: 26.25rem)')
    expect(responsive).toContain('@media (orientation: landscape) and (max-height: 36rem)')
  })

  it('contiene tablas, formularios, pestañas y modales dentro del viewport', () => {
    expect(responsive).toContain('.record-grid-scroll')
    expect(responsive).toContain('.backoffice-form-section-fields')
    expect(responsive).toContain("[role='tablist']")
    expect(responsive).toContain("max-width: calc(100vw - 1.5rem)")
    expect(responsive).toContain('overflow-x: auto')
    expect(responsive).toContain('.backoffice-form-section-fields > *')
    expect(responsive).toContain('align-self: start')
    expect(responsive).toContain('.admin-content')
    expect(responsive).toContain('overflow-x: clip')
  })
})
