import { expect, test } from '../../../apps/chess-web/node_modules/@playwright/test'

test.describe('Fase 08 — runtime público sin escritura', () => {
  test('landing y registro no emiten errores de consola o de página para visitante', async ({ page }) => {
    test.fixme('F8-RUN-001/F8-RUN-002: CSP bloquea un estilo inline de ui-icons y el refresh anónimo 401 llega a consola; requiere corrección Fase 5.')
    const runtimeErrors: string[] = []
    page.on('pageerror', error => runtimeErrors.push(`pageerror:${error.message}`))
    page.on('console', message => {
      if (message.type() === 'error') runtimeErrors.push(`console:${message.location().url}:${message.text()}`)
    })

    await page.goto('/', { waitUntil: 'networkidle' })
    await expect(page.locator('#main-content')).toBeVisible()
    await page.goto('/registro', { waitUntil: 'networkidle' })
    await expect(page.getByRole('heading', { level: 1, name: 'Crea tu cuenta' })).toBeVisible()

    expect(runtimeErrors).toEqual([])
  })
})
