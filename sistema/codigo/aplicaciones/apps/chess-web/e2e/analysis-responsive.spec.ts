import { expect, test, type Page } from '@playwright/test'

async function mockAuthenticatedPlayer(page: Page) {
  await page.route('**/api/v1/**', async (route) => {
    const path = new URL(route.request().url()).pathname
    if (path.endsWith('/auth/refresh')) {
      await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify({
        accessToken: 'anl-rsp-browser-evidence',
        accessTokenExpiresAtUtc: '2099-01-01T00:00:00Z',
        user: {
          userId: '00000000-0000-0000-0000-000000000901',
          email: 'anl-rsp@local.test',
          displayName: 'Análisis responsive',
          userName: 'anl-rsp',
          roles: ['Player'],
          avatarUrl: null,
        },
      }) })
      return
    }
    if (path.endsWith('/session/preferences')) {
      await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify({ boardOrientation: 'White', reducedMotion: false, boardCoordinates: 'Outer', pieceSize: 1, showOpponentConfiguration: true }) })
      return
    }
    if (path.endsWith('/appearance')) {
      await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify({ boardThemes: [], pieceCollections: [], pieceVariants: [], boardBorders: [] }) })
      return
    }
    await route.fulfill({ status: 404, contentType: 'application/json', body: '{}' })
  })
}

test('mantiene el tablero principal y usa drawers móviles equivalentes a legacy', async ({ page }) => {
  await mockAuthenticatedPlayer(page)
  await page.setViewportSize({ width: 1440, height: 900 })
  await page.goto('/estudios/analizar?title=Prueba+responsive', { waitUntil: 'domcontentloaded' })
  await expect(page.getByRole('heading', { name: 'Prueba responsive' })).toBeVisible()

  const desktopBoard = await page.locator('.legacy-analysis-board-panel').boundingBox()
  const desktopSide = await page.locator('.legacy-analysis-side').boundingBox()
  const desktopFrame = await page.locator('.shared-chess-board-frame').boundingBox()
  const enginePanel = await page.locator('.legacy-analysis-side > .legacy-analysis-panel').first().boundingBox()
  const movesPanel = await page.locator('.analysis-moves-panel').boundingBox()
  expect(desktopBoard).toBeTruthy()
  expect(desktopSide).toBeTruthy()
  expect(desktopFrame).toBeTruthy()
  expect(enginePanel).toBeTruthy()
  expect(movesPanel).toBeTruthy()
  expect(desktopBoard!.width).toBeGreaterThan(600)
  expect(desktopSide!.width).toBeGreaterThanOrEqual(320)
  expect(desktopSide!.x).toBeGreaterThan(desktopBoard!.x + desktopBoard!.width)
  // Legacy deja una tolerancia corta para las coordenadas externas del tablero.
  expect(Math.abs(desktopSide!.height - desktopFrame!.width)).toBeLessThanOrEqual(24)
  expect(enginePanel!.y).toBe(desktopSide!.y)
  expect(movesPanel!.y).toBeGreaterThan(enginePanel!.y + enginePanel!.height)
  expect(movesPanel!.y + movesPanel!.height).toBeLessThanOrEqual(desktopSide!.y + desktopSide!.height + 1)
  expect(await page.evaluate(() => document.documentElement.scrollWidth - innerWidth)).toBeLessThanOrEqual(1)

  await page.setViewportSize({ width: 390, height: 844 })
  const mobileBar = page.getByRole('navigation', { name: 'Acciones del análisis' })
  await expect(mobileBar).toBeVisible()
  const mobileBoard = await page.locator('.legacy-analysis-board-panel').boundingBox()
  expect(mobileBoard).toBeTruthy()
  expect(mobileBoard!.width).toBeGreaterThanOrEqual(350)
  await expect(page.locator('.legacy-analysis-side')).toBeHidden()

  const analysisTrigger = mobileBar.getByRole('button', { name: /Análisis/ })
  await analysisTrigger.click()
  const analysisDrawer = page.getByRole('dialog', { name: 'Panel de análisis' })
  await expect(analysisDrawer).toBeVisible()
  await expect(analysisDrawer.getByRole('button', { name: 'Cerrar panel' })).toBeFocused()
  await expect.poll(() => analysisDrawer.evaluate((element) => getComputedStyle(element).transform)).toBe('matrix(1, 0, 0, 1, 0, 0)')
  expect(await page.evaluate(() => document.body.style.overflow)).toBe('hidden')
  const drawerBox = await analysisDrawer.boundingBox()
  const barBox = await mobileBar.boundingBox()
  expect(drawerBox).toBeTruthy()
  expect(barBox).toBeTruthy()
  expect(drawerBox!.y + drawerBox!.height).toBeLessThanOrEqual(barBox!.y + 1)
  await analysisDrawer.getByRole('button', { name: 'Cerrar panel' }).click()

  const movesTrigger = mobileBar.getByRole('button', { name: /Jugadas/ })
  await movesTrigger.click()
  await expect(page.getByRole('dialog', { name: 'Panel de jugadas' })).toBeVisible()
  await page.keyboard.press('Escape')
  await expect(page.getByRole('dialog', { name: 'Panel de jugadas' })).toBeHidden()
  await expect(movesTrigger).toBeFocused()
  expect(await page.evaluate(() => document.body.style.overflow)).toBe('')
})

test('conserva editor y acciones en un viewport de poca altura', async ({ page }) => {
  await mockAuthenticatedPlayer(page)
  await page.setViewportSize({ width: 390, height: 600 })
  await page.goto('/estudios/analizar', { waitUntil: 'domcontentloaded' })
  await page.getByRole('navigation', { name: 'Acciones del análisis' }).getByRole('button', { name: /Posición/ }).click()
  await expect(page.getByLabel('Configuración de posición')).toBeVisible()
  await expect(page.getByRole('button', { name: 'Aplicar posición' })).toBeVisible()
  expect(await page.evaluate(() => document.documentElement.scrollWidth - innerWidth)).toBeLessThanOrEqual(1)
})
