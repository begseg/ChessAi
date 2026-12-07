import { expect, test, type Page } from '@playwright/test'

const publicRoutes = ['/', '/login', '/registro', '/jugar', '/torneos', '/entrenar', '/aprender', '/academias']
const viewports = [
  { width: 360, height: 740, name: 'celular compacto' },
  { width: 390, height: 844, name: 'celular' },
  { width: 768, height: 1024, name: 'tableta' },
  { width: 1024, height: 768, name: 'escritorio reducido' },
] as const

async function expectContainedViewport(page: Page, route: string) {
  await page.goto(route, { waitUntil: 'domcontentloaded' })
  await expect(page.locator('main').first()).toBeVisible()
  const geometry = await page.evaluate(() => ({
    viewport: window.innerWidth,
    root: document.documentElement.scrollWidth,
    body: document.body.scrollWidth,
  }))
  expect(geometry.root, `${route} desborda el documento`).toBeLessThanOrEqual(geometry.viewport + 1)
  expect(geometry.body, `${route} desborda el body`).toBeLessThanOrEqual(geometry.viewport + 1)
}

for (const viewport of viewports) {
  test(`contiene las rutas públicas en ${viewport.name}`, async ({ page }) => {
    await page.setViewportSize(viewport)
    for (const route of publicRoutes) await expectContainedViewport(page, route)
  })
}

test('contiene el shell autenticado y el backoffice en celular y tableta', async ({ page }) => {
  await page.route('**/api/v1/**', async route => {
    const path = new URL(route.request().url()).pathname
    if (path.endsWith('/auth/refresh')) {
      await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify({
        accessToken: 'responsive-contract',
        accessTokenExpiresAtUtc: '2099-01-01T00:00:00Z',
        user: {
          userId: '00000000-0000-0000-0000-000000000990',
          email: 'responsive@local.test',
          displayName: 'Responsive QA',
          userName: 'responsive-qa',
          roles: ['Administrator', 'Player'],
          avatarUrl: null,
        },
      }) })
      return
    }
    if (path.endsWith('/session/preferences')) {
      await route.fulfill({ status: 200, contentType: 'application/json', body: '{}' })
      return
    }
    if (path.endsWith('/appearance')) {
      await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify({ boardThemes: [], pieceCollections: [], pieceVariants: [], boardBorders: [] }) })
      return
    }
    await route.fulfill({ status: 404, contentType: 'application/json', body: '{}' })
  })

  for (const viewport of viewports.slice(0, 3)) {
    await page.setViewportSize(viewport)
    for (const route of ['/inicio', '/mensajes', '/perfil', '/admin/resumen', '/admin/academias', '/admin/aula-virtual']) {
      await expectContainedViewport(page, route)
    }
  }
})
