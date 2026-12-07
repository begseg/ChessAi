import { expect, test, type Page } from '@playwright/test'

const viewports = [
  { width: 1920, height: 1080 },
  { width: 1600, height: 900 },
  { width: 1366, height: 768 },
  { width: 1024, height: 768 },
  { width: 768, height: 1024 },
  { width: 430, height: 932 },
  { width: 390, height: 844 },
  { width: 360, height: 800 },
] as const

async function expectNoDocumentOverflow(page: Page) {
  const overflow = await page.evaluate(() => ({
    client: document.documentElement.clientWidth,
    scroll: document.documentElement.scrollWidth,
  }))
  expect(overflow.scroll, `desborde horizontal ${overflow.scroll - overflow.client}px`).toBeLessThanOrEqual(overflow.client + 1)
}

async function expectHeaderContract(page: Page, width: number) {
  const header = page.locator('.cf-unified-header')
  await expect(header).toBeVisible()
  const brand = header.locator('.cf-brand')
  const nav = header.locator('.xt-menu-center')
  const actions = header.locator('.xt-header-right-side')
  await expect(brand).toBeVisible()
  await expect(actions).toBeVisible()

  if (width <= 1100) {
    await expect(header.getByRole('button', { name: 'Abrir menú' })).toBeVisible()
    await expect(nav).toBeHidden()
    return
  }

  await expect(nav).toBeVisible()
  const boxes = await Promise.all([brand.boundingBox(), nav.boundingBox(), actions.boundingBox()])
  expect(boxes.every(Boolean)).toBeTruthy()
  const [brandBox, navBox, actionsBox] = boxes
  expect(brandBox!.x + brandBox!.width).toBeLessThanOrEqual(navBox!.x + 1)
  expect(navBox!.x + navBox!.width).toBeLessThanOrEqual(actionsBox!.x + 1)
}

async function createAuthenticatedSession(page: Page, width: number) {
  const suffix = `${Date.now()}-${width}`
  const response = await page.request.post('/api/v1/auth/register', {
    data: {
      displayName: 'Administrador TOR UI',
      userName: `torui${Date.now()}${width}`,
      email: `tor-ui-${suffix}@local.test`,
      password: 'E2e123!!',
      termsAccepted: true,
    },
  })
  expect(response.ok()).toBeTruthy()
}

test.describe('TOR-UI matriz visual y responsive', () => {
  for (const viewport of viewports) {
    test(`${viewport.width}x${viewport.height} conserva catálogo, navegación y acciones accesibles`, async ({ page }) => {
      await page.setViewportSize(viewport)
      await page.goto('/torneos', { waitUntil: 'networkidle' })

      await expect(page.getByRole('heading', { level: 1, name: 'Encuentra tu próximo reto' })).toBeVisible()
      await expect(page.getByRole('heading', { level: 2, name: 'Torneos disponibles' })).toBeVisible()
      await expect(page.getByPlaceholder('Buscar por código o nombre...')).toBeVisible()
      await expectHeaderContract(page, viewport.width)
      await expectNoDocumentOverflow(page)

      const pageBox = await page.locator('.xt-tournament-page').boundingBox()
      const panelBox = await page.locator('#buscador-y-tabla').boundingBox()
      expect(pageBox).not.toBeNull()
      expect(panelBox).not.toBeNull()
      expect(pageBox!.x).toBeGreaterThanOrEqual(0)
      expect(pageBox!.x + pageBox!.width).toBeLessThanOrEqual(viewport.width + 1)
      expect(panelBox!.x + panelBox!.width).toBeLessThanOrEqual(viewport.width + 1)

      const rows = page.locator('.xt-list-tournaments-items')
      if (await rows.count()) {
        await rows.first().click()
        await expect(page).toHaveURL(/\/torneos\/[0-9a-f-]+/i)
        await expect(page.locator('.xt-tournament-info-hero h1')).toBeVisible()
        await expect(page.locator('.xt-info-tournament')).toBeVisible()
        await expectNoDocumentOverflow(page)

        if (viewport.width <= 1180) {
          const columns = await page.locator('.xt-info-tournament').evaluate((element) => getComputedStyle(element).gridTemplateColumns)
          expect(columns.trim().split(/\s+/)).toHaveLength(1)
        }
      }
    })
  }

  for (const width of [821, 954, 1024]) {
    test(`${width}px mantiene separado el encabezado autenticado`, async ({ page }) => {
      await createAuthenticatedSession(page, width)
      await page.setViewportSize({ width, height: 768 })
      await page.goto('/torneos', { waitUntil: 'networkidle' })

      const header = page.locator('.cf-header-app')
      const brand = header.locator('.cf-brand')
      const nav = header.locator('.xt-menu-center')
      const actions = header.locator('.xt-header-right-side')
      await expect(brand).toBeVisible()
      await expect(nav).toBeVisible()
      await expect(actions).toBeVisible()

      const [brandBox, navBox, actionsBox] = await Promise.all([
        brand.boundingBox(),
        nav.boundingBox(),
        actions.boundingBox(),
      ])
      expect(brandBox).not.toBeNull()
      expect(navBox).not.toBeNull()
      expect(actionsBox).not.toBeNull()
      expect(brandBox!.x + brandBox!.width).toBeLessThanOrEqual(navBox!.x + 1)
      expect(navBox!.x + navBox!.width).toBeLessThanOrEqual(actionsBox!.x + 1)
      await expectNoDocumentOverflow(page)
    })
  }

  for (const viewport of [viewports[0], viewports[3], viewports[5], viewports[7]]) {
    test(`${viewport.width}x${viewport.height} conserva el visor de partida sin cortes`, async ({ page }) => {
      await page.setViewportSize(viewport)
      await page.route('**/api/v1/public/tournaments/*/games/*', async (route) => {
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify({
            id: '22222222-2222-2222-2222-222222222222',
            whiteName: 'Jugador de blancas',
            blackName: 'Jugador de negras',
            variant: 'standard',
            timeControl: '5 + 3',
            status: 'Finished',
            initialFen: 'start',
            currentFen: 'rnbqkbnr/pppp1ppp/8/4p3/4P3/8/PPPP1PPP/RNBQKBNR w KQkq - 0 2',
            pgn: '1. e4 e5',
            expectedPly: 2,
            revision: 2,
            result: '1/2-1/2',
            whiteTimeMs: 297000,
            blackTimeMs: 296000,
            spectatorDelaySeconds: 0,
            nextVisibleAtUtc: null,
            moves: [
              { ply: 1, san: 'e4', fenAfter: 'rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq - 0 1' },
              { ply: 2, san: 'e5', fenAfter: 'rnbqkbnr/pppp1ppp/8/4p3/4P3/8/PPPP1PPP/RNBQKBNR w KQkq - 0 2' },
            ],
          }),
        })
      })

      await page.goto('/torneos/11111111-1111-1111-1111-111111111111/partidas/22222222-2222-2222-2222-222222222222', { waitUntil: 'networkidle' })
      await expect(page.getByRole('heading', { level: 1, name: /Jugador de blancas vs Jugador de negras/ })).toBeVisible()
      await expect(page.getByRole('heading', { level: 2, name: 'Jugadas' })).toBeVisible()
      await expect(page.locator('.spectator-mode-badge')).toBeVisible()
      await expectNoDocumentOverflow(page)

      const content = page.locator('.legacy-gameviewer-content')
      const contentBox = await content.boundingBox()
      expect(contentBox).not.toBeNull()
      expect(contentBox!.x).toBeGreaterThanOrEqual(0)
      expect(contentBox!.x + contentBox!.width).toBeLessThanOrEqual(viewport.width + 1)
    })
  }
})
