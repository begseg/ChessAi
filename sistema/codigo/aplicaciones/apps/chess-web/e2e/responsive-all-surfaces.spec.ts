import { expect, test, type Page, type TestInfo } from '@playwright/test'

test.setTimeout(300_000)

const frontofficeRoutes = [
  '/', '/inicio', '/login', '/recuperar-cuenta', '/restablecer-contrasena', '/registro',
  '/jugar', '/jugar/batalla', '/torneos', '/torneos/responsive-tournament',
  '/torneos/responsive-tournament/partidas/responsive-game', '/ranking', '/jugar/practica',
  '/jugar/partidas/responsive-game', '/entrenar', '/entrenar/ejercicios', '/entrenar/rush',
  '/entrenar/battle-rush/responsive-battle', '/estudios', '/estudios/compartido/responsive-token',
  '/estudios/variantes', '/estudios/analizar', '/aprender', '/aprender/lecciones/responsive-lesson',
  '/herramientas/tablero', '/academias', '/academias/aula/responsive-enrollment',
  '/academias/grupos/responsive-offering', '/acceso-denegado', '/academias/responsive-academy',
  '/pagos/referencia/responsive-enrollment', '/pagos', '/suscripciones', '/mensajes', '/perfil',
  '/perfil/partidas', '/docente', '/docente/aula/responsive-session', '/responsive-ruta-inexistente',
] as const

const backofficeRoutes = [
  '/admin/mi-gestion', '/admin/mis-cursos', '/admin/resumen', '/admin/usuarios', '/admin/roles',
  '/admin/paises', '/admin/mensajes/anuncios', '/admin/mensajes/transmisiones', '/admin/contactos',
  '/admin/correo-smtp', '/admin/operacion-tecnica', '/admin/configuracion-tecnica/aplicacion',
  '/admin/configuracion-tecnica/entidades', '/admin/configuracion-tecnica/mercadopago',
  '/admin/migracion-local', '/admin/academias', '/admin/academias/responsive-academy',
  '/admin/academias/responsive-academy/cursos', '/admin/consultas/cobranzas',
  '/admin/consultas/cobranzas/sandbox', '/admin/inscripciones', '/admin/aula-virtual',
  '/admin/aula-virtual/configurar', '/admin/tableros', '/admin/colecciones', '/admin/piezas',
  '/admin/bordes', '/admin/juego/posiciones', '/admin/juego/modalidades', '/admin/juego/variantes',
  '/admin/bots', '/admin/bots/categorias', '/admin/entrenamiento', '/admin/entrenamiento/temas',
  '/admin/entrenamiento/ejercicios', '/admin/battle-rush', '/admin/aprendizaje',
  '/admin/aprendizaje/categorias', '/admin/aprendizaje/lecciones', '/admin/estudios',
  '/admin/torneos', '/admin/desafios', '/admin/partidas', '/admin/torneos/catalogo',
  '/admin/torneos/operacion', '/admin/auditoria',
] as const

const viewports = [
  { name: 'desktop', width: 1440, height: 900 },
  { name: 'tablet', width: 768, height: 1024 },
  { name: 'mobile', width: 390, height: 844 },
] as const

async function mockAuthenticatedApplication(page: Page) {
  await page.route('**/api/v1/**', async route => {
    const path = new URL(route.request().url()).pathname
    if (path.endsWith('/auth/refresh')) {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          accessToken: 'responsive-all-surfaces',
          accessTokenExpiresAtUtc: '2099-01-01T00:00:00Z',
          user: {
            userId: '00000000-0000-0000-0000-000000000910',
            email: 'responsive@local.test',
            displayName: 'Responsive QA',
            userName: 'responsive-qa',
            roles: ['Administrator', 'Architect', 'OperationsAssistant', 'Player', 'Teacher', 'AcademyOwner'],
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
    await route.fulfill({
      status: 404,
      contentType: 'application/problem+json',
      body: JSON.stringify({ title: 'Fixture responsive sin datos' }),
    })
  })
}

async function validateRoute(page: Page, route: string, viewport: typeof viewports[number], testInfo: TestInfo) {
  await page.goto(route, { waitUntil: 'domcontentloaded' })
  const main = page.locator('main').first()
  await expect(main, `${route} no presenta contenido principal`).toBeVisible()

  const audit = await page.evaluate(() => {
    const viewportWidth = window.innerWidth
    const viewportHeight = window.innerHeight
    const isRendered = (element: Element) => {
      const style = window.getComputedStyle(element)
      const box = element.getBoundingClientRect()
      return style.display !== 'none' && style.visibility !== 'hidden' && box.width > 0 && box.height > 0
    }
    const partiallyVisibleOverflow = [...document.querySelectorAll('input, select, textarea, button, [role="dialog"]')]
      .filter(isRendered)
      .map(element => {
        const box = element.getBoundingClientRect()
        return { tag: element.tagName, className: (element as HTMLElement).className, left: box.left, right: box.right, width: box.width }
      })
      .filter(box => box.right > 0 && box.left < viewportWidth && (box.left < -1 || box.right > viewportWidth + 1 || box.width > viewportWidth + 1))
    const fieldRows = [...document.querySelectorAll('.backoffice-form-section-fields')].flatMap(grid => {
      const children = [...grid.children].filter(isRendered).map(element => {
        const box = element.getBoundingClientRect()
        return { top: box.top, left: box.left, right: box.right }
      })
      const rows: typeof children[] = []
      for (const child of children) {
        const row = rows.find(items => Math.abs(items[0].top - child.top) <= 3)
        if (row) row.push(child)
        else rows.push([child])
      }
      return rows.filter(items => items.length > 1).map(items => Math.max(...items.map(item => item.top)) - Math.min(...items.map(item => item.top)))
    })
    return {
      viewportWidth,
      viewportHeight,
      documentWidth: document.documentElement.scrollWidth,
      bodyWidth: document.body.scrollWidth,
      partiallyVisibleOverflow,
      maxFieldRowTopDifference: fieldRows.length ? Math.max(...fieldRows) : 0,
    }
  })

  expect(audit.documentWidth, `${route} desborda documentElement`).toBeLessThanOrEqual(audit.viewportWidth + 1)
  expect(audit.bodyWidth, `${route} desborda body`).toBeLessThanOrEqual(audit.viewportWidth + 1)
  expect(audit.partiallyVisibleOverflow, `${route} tiene controles o diálogos fuera del viewport`).toEqual([])
  expect(audit.maxFieldRowTopDifference, `${route} desalinea campos de una misma fila`).toBeLessThanOrEqual(3)

  await testInfo.attach(`${viewport.name}-${route.replaceAll('/', '_') || '_inicio'}.json`, {
    body: Buffer.from(JSON.stringify({ route, viewport, audit }, null, 2)),
    contentType: 'application/json',
  })
}

for (const viewport of viewports) {
  test(`todas las pantallas Frontoffice y Backoffice responden en ${viewport.name}`, async ({ page }, testInfo) => {
    await mockAuthenticatedApplication(page)
    await page.setViewportSize(viewport)
    for (const route of [...frontofficeRoutes, ...backofficeRoutes]) await validateRoute(page, route, viewport, testInfo)
  })
}

