import { expect, test, type Page, type TestInfo } from '@playwright/test'
import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'

test.setTimeout(240_000)

type VisualSurface = {
  id: string
  route: string
}

const routeSurfaces: VisualSurface[] = [
  { id: 'FSH-01', route: '/' },
  { id: 'FSH-02', route: '/' },
  { id: 'FSH-03', route: '/login' },
  { id: 'FSH-04', route: '/inicio' },
  { id: 'FSH-05', route: '/cons09-ruta-inexistente' },
  { id: 'FID-01', route: '/' },
  { id: 'FID-02', route: '/inicio' },
  { id: 'FID-03', route: '/login' },
  { id: 'FID-04', route: '/registro' },
  { id: 'FID-05', route: '/recuperar-cuenta' },
  { id: 'FID-06', route: '/login' },
  { id: 'FID-07', route: '/perfil' },
  { id: 'FGM-01', route: '/jugar' },
  { id: 'FGM-02', route: '/jugar/batalla' },
  { id: 'FGM-03', route: '/jugar/practica' },
  { id: 'FGM-04', route: '/jugar/partidas/cons09-game' },
  { id: 'FGM-05', route: '/jugar/practica' },
  { id: 'FGM-06', route: '/jugar/practica' },
  { id: 'FGM-07', route: '/jugar/practica' },
  { id: 'FGM-08', route: '/jugar/practica' },
  { id: 'FGM-09', route: '/jugar/batalla' },
  { id: 'FGM-10', route: '/torneos/cons09-tournament/partidas/cons09-game' },
  { id: 'FGM-11', route: '/estudios/analizar' },
  { id: 'FGM-12', route: '/herramientas/tablero' },
  { id: 'FLR-01', route: '/entrenar' },
  { id: 'FLR-02', route: '/entrenar' },
  { id: 'FLR-03', route: '/entrenar/ejercicios' },
  { id: 'FLR-04', route: '/entrenar/rush' },
  { id: 'FLR-05', route: '/aprender' },
  { id: 'FLR-06', route: '/aprender/lecciones/cons09-lesson' },
  { id: 'FLR-07', route: '/estudios' },
  { id: 'FLR-08', route: '/estudios/variantes' },
  { id: 'FLR-09', route: '/estudios/compartido/cons09-token' },
  { id: 'FTR-01', route: '/torneos' },
  { id: 'FTR-02', route: '/torneos/cons09-tournament' },
  { id: 'FTR-03', route: '/torneos' },
  { id: 'FTR-04', route: '/ranking' },
  { id: 'FSO-01', route: '/mensajes' },
  { id: 'FAC-01', route: '/academias' },
  { id: 'FAC-02', route: '/academias/cons09-academy' },
  { id: 'FAC-03', route: '/academias/grupos/cons09-offering' },
  { id: 'FAC-04', route: '/pagos' },
  { id: 'FAC-05', route: '/pagos/referencia/cons09-enrollment' },
  { id: 'FAC-06', route: '/suscripciones' },
  { id: 'FAC-07', route: '/docente' },
]

const modalSurfaces = Array.from({ length: 15 }, (_, index) => `FMD-${String(index + 1).padStart(2, '0')}`)

const viewports = [
  { name: 'desktop', width: 1440, height: 900 },
  { name: 'tablet', width: 768, height: 1024 },
  { name: 'mobile', width: 390, height: 844 },
] as const

async function mockAuthenticatedFrontoffice(page: Page) {
  await page.route('**/api/v1/**', async route => {
    const url = new URL(route.request().url())
    const path = url.pathname

    if (path.endsWith('/auth/refresh')) {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          accessToken: 'cons09-visual-contract',
          accessTokenExpiresAtUtc: '2099-01-01T00:00:00Z',
          user: {
            userId: '00000000-0000-0000-0000-000000000909',
            email: 'cons09@local.test',
            displayName: 'CONS-09 Visual',
            userName: 'cons09-visual',
            roles: ['Administrator', 'Player', 'Teacher', 'AcademyOwner'],
            avatarUrl: null,
          },
        }),
      })
      return
    }

    if (path.endsWith('/session/preferences')) {
      await route.fulfill({ status: 200, contentType: 'application/json', body: '{}' })
      return
    }

    if (path.endsWith('/appearance')) {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({ boardThemes: [], pieceCollections: [], pieceVariants: [], boardBorders: [] }),
      })
      return
    }

    await route.fulfill({ status: 404, contentType: 'application/problem+json', body: JSON.stringify({ title: 'Fixture CONS-09 sin datos' }) })
  })
}

async function captureSurface(page: Page, surface: VisualSurface, viewport: typeof viewports[number], testInfo: TestInfo) {
  await page.goto(surface.route, { waitUntil: 'domcontentloaded' })
  await expect(page.locator('main').first()).toBeVisible()

  const geometry = await page.evaluate(() => ({
    viewportWidth: window.innerWidth,
    viewportHeight: window.innerHeight,
    documentWidth: document.documentElement.scrollWidth,
    bodyWidth: document.body.scrollWidth,
    main: (() => {
      const element = document.querySelector('main')
      if (!element) return null
      const box = element.getBoundingClientRect()
      return { x: box.x, y: box.y, width: box.width, height: box.height }
    })(),
  }))

  expect(geometry.documentWidth, `${surface.id} desborda documentElement`).toBeLessThanOrEqual(geometry.viewportWidth + 1)
  expect(geometry.bodyWidth, `${surface.id} desborda body`).toBeLessThanOrEqual(geometry.viewportWidth + 1)
  expect(geometry.main, `${surface.id} no expone main`).not.toBeNull()

  await testInfo.attach(`${surface.id}-${viewport.name}.json`, {
    body: Buffer.from(JSON.stringify({ ...surface, viewport, geometry }, null, 2)),
    contentType: 'application/json',
  })
  await testInfo.attach(`${surface.id}-${viewport.name}.png`, {
    body: await page.screenshot({ fullPage: false }),
    contentType: 'image/png',
  })
}

test('el inventario CONS-09 contiene exactamente 45 rutas y 15 modales', async () => {
  const inventory = readFileSync(resolve(process.cwd(), '../../../../../INVENTARIO_PARIDAD_VISUAL_FRONT_LEGACY_CHESSAI.md'), 'utf8')
  const inventoryIds = [...inventory.matchAll(/^\| ((?:FSH|FID|FGM|FLR|FTR|FSO|FAC|FMD)-\d{2}) \|/gm)].map(match => match[1])
  const contractIds = [...routeSurfaces.map(surface => surface.id), ...modalSurfaces]

  expect(new Set(contractIds).size).toBe(60)
  expect(routeSurfaces).toHaveLength(45)
  expect(modalSurfaces).toHaveLength(15)
  expect([...inventoryIds].sort()).toEqual([...contractIds].sort())
})

for (const viewport of viewports) {
  test(`CONS-09 contiene las 45 superficies FrontOffice en ${viewport.name}`, async ({ page }, testInfo) => {
    await mockAuthenticatedFrontoffice(page)
    await page.setViewportSize(viewport)

    for (const surface of routeSurfaces) {
      await captureSurface(page, surface, viewport, testInfo)
    }
  })
}
