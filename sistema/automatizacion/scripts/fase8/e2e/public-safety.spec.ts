import { expect, test } from '../../../apps/chess-web/node_modules/@playwright/test'

test.describe('Fase 08 — frontera pública sin escritura', () => {
  test('landing, registro y marca permanecen navegables para visitante', async ({ page }) => {
    const response = await page.goto('/', { waitUntil: 'networkidle' })

    expect(response?.status()).toBe(200)
    await expect(page.getByRole('heading', { level: 1, name: /juega, aprende y compite en ajedrez online/i })).toBeVisible()
    await expect(page.getByRole('link', { name: /jugar ahora/i })).toHaveAttribute('href', '/jugar')

    await page.getByRole('link', { name: /regístrate gratis/i }).click()
    await expect(page).toHaveURL(/\/registro$/)
    await expect(page.getByRole('heading', { name: 'Crea tu cuenta' })).toBeVisible()
  })

  test('deep link administrativo no expone backoffice a visitante', async ({ page }) => {
    await page.goto('/admin', { waitUntil: 'networkidle' })
    await expect(page).toHaveURL(/\/login/)
  })

  test('landing conserva contenido principal sin desbordamiento horizontal en breakpoints objetivo', async ({ page }) => {
    for (const viewport of [{ width: 320, height: 800 }, { width: 768, height: 1024 }, { width: 1440, height: 900 }]) {
      await page.setViewportSize(viewport)
      await page.goto('/', { waitUntil: 'networkidle' })

      await expect(page.locator('#main-content')).toBeVisible()
      expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBeTruthy()
    }
  })
})
