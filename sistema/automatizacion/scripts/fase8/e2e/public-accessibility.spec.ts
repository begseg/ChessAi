import { expect, test } from '../../../apps/chess-web/node_modules/@playwright/test'

test.describe('Fase 08 — accesibilidad pública sin escritura', () => {
  test('landing expone un destino principal y el enlace de salto transfiere foco', async ({ page }) => {
    await page.goto('/', { waitUntil: 'networkidle' })

    await expect(page.locator('h1')).toHaveCount(1)
    const skipLink = page.getByRole('link', { name: 'Saltar al contenido principal' })
    await page.keyboard.press('Tab')
    await expect(skipLink).toBeFocused()

    await page.keyboard.press('Enter')
    await expect(page.locator('#main-content')).toBeFocused()
  })

  test('registro público conserva título semántico sin enviar el formulario', async ({ page }) => {
    await page.goto('/registro', { waitUntil: 'networkidle' })

    await expect(page.getByRole('heading', { level: 1, name: 'Crea tu cuenta' })).toBeVisible()
    await expect(page.locator('main#main-content')).toBeVisible()
  })
})
