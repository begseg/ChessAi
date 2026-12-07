import { expect, test, type Page, type Route, type TestInfo } from '@playwright/test'
import { Chess } from 'chess.js'

const variants = ['standard', 'kingofthehill', 'chess960', 'threecheck', 'handicap', 'blind', 'ghost'] as const
const profiles = [
  { name: 'easy', difficulty: .2, rating: 900, configuration: '{"level":2,"depth":6,"movetime":150,"multipv":10}' },
  { name: 'normal', difficulty: .6, rating: 1500, configuration: '{"level":10,"depth":10,"movetime":600,"multipv":8}' },
  { name: 'hard', difficulty: 1, rating: 2100, configuration: '{"level":18,"depth":13,"movetime":1500,"multipv":6}' },
] as const

function json(route: Route, body: unknown, status = 200) {
  return route.fulfill({ status, contentType: 'application/json', body: JSON.stringify(body) })
}

function profileForBot(botId: string) {
  return profiles.find(profile => botId.includes(`-${profile.name}-`)) ?? profiles[1]
}

async function mockBotPractice(page: Page) {
  await page.route('**/api/v1/**', async (route) => {
    const request = route.request()
    const url = new URL(request.url())
    const path = url.pathname.replace(/^\/api\/v1/, '')

    if (path === '/auth/refresh') return json(route, {
      accessToken: 'cons08-browser-token',
      accessTokenExpiresAtUtc: '2099-01-01T00:00:00Z',
      user: { userId: 'cons08-player', email: 'cons08@local.test', displayName: 'Jugador CONS-08', userName: 'cons08', roles: ['Player'], avatarUrl: null },
    })
    if (path === '/session/preferences') return json(route, { boardOrientation: 'White', reducedMotion: true, pieceSize: 1, boardCoordinates: 'Outer', showOpponentConfiguration: true })
    if (path === '/appearance') return json(route, { boardThemes: [], pieceCollections: [], pieceVariants: [], pieceAssets: [], boardBorders: [] })
    if (path.startsWith('/notifications') || path === '/game-challenges/mine') return json(route, [])
    if (path === '/training/battle-rush') return json(route, null)
    if (path.startsWith('/bots/')) {
      const botId = decodeURIComponent(path.slice('/bots/'.length))
      const profile = profileForBot(botId)
      return json(route, {
        id: botId,
        name: `Bot ${profile.name}`,
        categoryId: 'category-cons08',
        categoryName: 'CONS-08',
        difficulty: profile.difficulty,
        rating: profile.rating,
        minThinkTimeSeconds: 0,
        maxThinkTimeSeconds: 0,
        engineConfiguration: profile.configuration,
      })
    }
    if (path === '/chess/validate-move' && request.method() === 'POST') {
      const input = request.postDataJSON() as { fen: string; from: string; to: string; promotion?: string }
      try {
        const game = new Chess(input.fen)
        const move = game.move({ from: input.from, to: input.to, promotion: input.promotion as 'q' | 'r' | 'b' | 'n' | undefined })
        if (!move) return json(route, { code: 'chess.move_invalid', message: 'Movimiento inválido.' }, 400)
        return json(route, { san: move.san, fenAfter: game.fen(), pgnAfter: game.pgn(), isGameOver: game.isGameOver(), result: null, terminationReason: null })
      } catch {
        return json(route, { code: 'chess.move_invalid', message: 'Movimiento inválido.' }, 400)
      }
    }
    return json(route, {})
  })
}

async function playOneTurn(page: Page, variant: typeof variants[number], profile: typeof profiles[number], testInfo: TestInfo) {
  const botId = `bot-${profile.name}-${variant}`
  const query = new URLSearchParams({ bot: botId, ritmo: '10+0', variante: variant })
  if (variant === 'chess960') query.set('960', '518')
  await page.goto(`/jugar/practica?${query}`, { waitUntil: 'domcontentloaded' })

  await expect(page.getByText(`Bot ${profile.name}`, { exact: true })).toBeVisible()
  const board = page.locator('[data-chess-board-mode="practice"]')
  await expect(board).toBeVisible()
  await expect(board).toHaveAttribute('data-chess-variant', variant)
  await expect(page.getByRole('status', { name: 'Reloj del bot' })).toHaveText('10:00')
  await expect(page.getByRole('status', { name: 'Tu reloj' })).toHaveText('10:00')

  const startedAt = Date.now()
  await board.locator('[data-square="e2"]').click()
  await board.locator('[data-square="e4"]').click()
  const moves = page.locator('.move-list button')
  await expect(moves).toHaveCount(2, { timeout: 20_000 })
  const elapsedMs = Date.now() - startedAt

  await expect(page.locator('.practice-bot-retry')).toHaveCount(0)
  await expect(page.locator('.move-list button').nth(0)).toContainText('e4')
  const botMove = (await page.locator('.move-list button').nth(1).innerText()).replace('…', '').trim()
  expect(botMove.length).toBeGreaterThan(0)

  const geometry = await page.evaluate(() => ({
    viewport: { width: window.innerWidth, height: window.innerHeight },
    document: { width: document.documentElement.scrollWidth, height: document.documentElement.scrollHeight },
    fen: (document.querySelector<HTMLTextAreaElement>('.position-details textarea')?.value ?? ''),
  }))
  expect(geometry.document.width).toBeLessThanOrEqual(geometry.viewport.width + 1)
  expect(geometry.fen.split(' ')[1]).toBe('w')

  const evidence = { variant, profile: profile.name, elapsedMs, playerMove: 'e4', botMove, ...geometry }
  await testInfo.attach(`CONS-08-${profile.name}-${variant}`, { body: Buffer.from(JSON.stringify(evidence, null, 2)), contentType: 'application/json' })
}

test('CONS-08 ejecuta Stockfish 19 real con todos los perfiles y variantes de bot activas', async ({ page }, testInfo) => {
  test.setTimeout(360_000)
  await mockBotPractice(page)
  await page.setViewportSize({ width: 1440, height: 900 })

  for (const profile of profiles) {
    for (const variant of variants) {
      await playOneTurn(page, variant, profile, testInfo)
    }
  }

  // Persistencia/reingreso: la última práctica debe recuperar las dos medias jugadas.
  await page.reload({ waitUntil: 'domcontentloaded' })
  await expect(page.locator('.move-list button')).toHaveCount(2)

  // Cierre y análisis dentro de la misma pantalla con el Worker productivo.
  await page.getByRole('button', { name: /^(Anular|Abandonar)$/ }).click()
  await page.getByRole('button', { name: /^Confirmar (anulación|abandono)$/ }).click()
  await expect(page.getByRole('alertdialog')).toBeVisible()
  await page.getByRole('button', { name: 'Analizar', exact: true }).click()
  await expect(page.getByRole('tab', { name: 'Análisis', exact: true })).toHaveAttribute('aria-selected', 'true')
  await expect(page.getByText(/Stockfish 19 Lite/).first()).toBeVisible({ timeout: 20_000 })
})
