import { expect, test, type Page, type Route } from '@playwright/test'

const playerId = '00000000-0000-0000-0000-000000000951'
const opponentId = '00000000-0000-0000-0000-000000000952'
const gameId = 'anl-tst-finished-game'
const initialFen = 'rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1'
const afterE4 = 'rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq - 0 1'
const afterE5 = 'rnbqkbnr/pppp1ppp/8/4p3/4P3/8/PPPP1PPP/RNBQKBNR w KQkq - 0 2'
const afterNf3 = 'rnbqkbnr/pppp1ppp/8/4p3/4P3/5N2/PPPP1PPP/RNBQKB1R b KQkq - 1 2'
const afterNc6 = 'r1bqkbnr/pppp1ppp/2n5/4p3/4P3/5N2/PPPP1PPP/RNBQKB1R w KQkq - 2 3'
const officialPgn = '1. e4 e5 2. Nf3 Nc6 1-0'

const finishedGame = {
  id: gameId,
  whitePlayerId: playerId,
  blackPlayerId: opponentId,
  whitePlayer: { userId: playerId, displayName: 'QA Análisis' },
  blackPlayer: { userId: opponentId, displayName: 'Rival de prueba' },
  variant: 'standard',
  timeControl: '10+0',
  origin: 'challenge',
  isRated: true,
  status: 'Finished',
  initialFen,
  currentFen: afterNc6,
  pgn: officialPgn,
  expectedPly: 4,
  revision: 5,
  result: '1-0',
  terminationReason: 'Resignation',
  whiteTimeMs: 510_000,
  blackTimeMs: 488_000,
  isClockPaused: true,
  startedAtUtc: '2026-11-27T18:00:00Z',
  finishedAtUtc: '2026-11-27T18:08:00Z',
  whiteRatingChange: { previousRating: 1500, newRating: 1512, delta: 12 },
  blackRatingChange: { previousRating: 1500, newRating: 1488, delta: -12 },
  moves: [
    { ply: 1, playerId, san: 'e4', fenAfter: afterE4, createdAtUtc: '2026-11-27T18:01:00Z' },
    { ply: 2, playerId: opponentId, san: 'e5', fenAfter: afterE5, createdAtUtc: '2026-11-27T18:02:00Z' },
    { ply: 3, playerId, san: 'Nf3', fenAfter: afterNf3, createdAtUtc: '2026-11-27T18:03:00Z' },
    { ply: 4, playerId: opponentId, san: 'Nc6', fenAfter: afterNc6, createdAtUtc: '2026-11-27T18:04:00Z' },
  ],
}

type ApiAudit = {
  gameReads: number
  gameMutations: string[]
}

function json(route: Route, body: unknown, status = 200) {
  return route.fulfill({ status, contentType: 'application/json', body: JSON.stringify(body) })
}

async function mockAuthenticatedAnalysisJourney(page: Page, audit: ApiAudit) {
  await page.route('**/api/v1/**', async route => {
    const request = route.request()
    const url = new URL(request.url())
    const path = url.pathname.replace(/^\/api\/v1/, '')
    const method = request.method()

    if (path === '/auth/refresh') return json(route, {
      accessToken: 'anl-tst-browser-token',
      accessTokenExpiresAtUtc: '2099-01-01T00:00:00Z',
      user: { userId: playerId, email: 'anl-tst@local.test', displayName: 'QA Análisis', userName: 'anl-tst', roles: ['Player'], avatarUrl: null },
    })
    if (path === '/session/preferences') return json(route, { boardOrientation: 'White', reducedMotion: false, boardCoordinates: 'Outer', pieceSize: 1, showOpponentConfiguration: true })
    if (path === '/appearance') return json(route, { boardThemes: [], pieceCollections: [], pieceVariants: [], boardBorders: [] })
    if (path === '/session/dashboard') return json(route, {
      displayName: 'QA Análisis', avatarUrl: null, memberSinceUtc: '2026-01-01T00:00:00Z', followers: 0, friendCount: 0,
      completedGames: 1, completedLessons: 0, standardRating: { rating: 1512, gamesPlayed: 1, updatedAtUtc: '2026-11-27T18:08:00Z' },
      rhythmActivity: [], ratingPools: [],
      recentGames: [{ gameId, opponentName: 'Rival de prueba', result: 'Victoria', score: '1-0', moveCount: 4, finishedAtUtc: '2026-11-27T18:08:00Z', ratingAfter: 1512 }],
    })
    if (path === `/games/${gameId}`) {
      if (method !== 'GET') audit.gameMutations.push(`${method} ${path}`)
      audit.gameReads += method === 'GET' ? 1 : 0
      return json(route, finishedGame)
    }
    if (path === '/game-challenges/mine') return json(route, [])
    if (path.startsWith('/notifications')) return json(route, { items: [], unreadCount: 0 })

    if (/^\/games\//.test(path) && method !== 'GET') audit.gameMutations.push(`${method} ${path}`)
    return json(route, {}, 404)
  })
}

async function openPositionData(page: Page) {
  const details = page.locator('details.position-details')
  if (!(await details.evaluate(node => node.hasAttribute('open')))) {
    await details.getByText('Datos de la posición').click()
  }
}

test('perfil → partida finalizada → análisis local → variante → exportación → jugar', async ({ page }) => {
  test.setTimeout(90_000)
  const audit: ApiAudit = { gameReads: 0, gameMutations: [] }
  await mockAuthenticatedAnalysisJourney(page, audit)

  await page.goto('/perfil/partidas', { waitUntil: 'domcontentloaded' })
  await expect(page.getByRole('heading', { name: 'Partidas completadas' })).toBeVisible()
  const officialRow = page.getByRole('row', { name: /Rival de prueba/ })
  await expect(officialRow).toContainText('1-0')
  await officialRow.getByRole('link', { name: 'Ver' }).click()

  const resultDialog = page.getByRole('dialog', { name: 'Ganan blancas · QA Análisis' })
  await expect(resultDialog).toBeVisible()
  await expect(resultDialog.getByText('Elo ganado +12')).toBeVisible()
  await resultDialog.getByRole('link', { name: 'Analizar' }).click()

  await expect(page).toHaveURL(/\/estudios\/analizar\?/)
  // Legacy conserva la fuente en el encabezado semántico, pero la oculta
  // visualmente en escritorio para priorizar el título de la partida.
  await expect(page.getByText('Partida guardada')).toBeAttached()
  await expect(page.getByRole('heading', { name: 'QA Análisis vs. Rival de prueba' })).toBeVisible()
  await expect(page.getByText('Posición 5/5')).toBeVisible()
  await expect(page.getByRole('treeitem', { name: '2… Nc6' })).toHaveAttribute('aria-current', 'step')
  await openPositionData(page)
  await expect(page.getByRole('textbox', { name: 'PGN registrado' })).toHaveValue(officialPgn)

  await page.getByRole('treeitem', { name: '1. e4' }).click()
  await page.locator('[data-square="c7"]').click()
  await page.locator('[data-square="c5"]').click()
  const detachDialog = page.getByRole('dialog', { name: 'Crear análisis independiente' })
  await detachDialog.getByRole('button', { name: 'Continuar' }).click()
  let c5 = page.getByRole('treeitem', { name: '1… c5, variante' })
  await expect(c5).toBeVisible()

  await c5.dispatchEvent('contextmenu')
  await page.getByRole('menu', { name: 'Acciones de c5' }).getByRole('menuitem', { name: 'Eliminar rama' }).click()
  const deleteDialog = page.getByRole('dialog', { name: '¿Eliminar esta rama?' })
  await deleteDialog.getByRole('button', { name: 'Eliminar rama' }).click()
  await expect(c5).toHaveCount(0)

  await page.getByRole('treeitem', { name: '1. e4' }).click()
  await page.locator('[data-square="c7"]').click()
  await page.locator('[data-square="c5"]').click()
  c5 = page.getByRole('treeitem', { name: '1… c5, variante' })
  await c5.dispatchEvent('contextmenu')
  await page.getByRole('menu', { name: 'Acciones de c5' }).getByRole('menuitem', { name: 'Promover a principal' }).click()
  await expect(page.getByRole('treeitem', { name: '1… c5' })).toHaveAttribute('aria-current', 'step')

  const downloadPromise = page.waitForEvent('download')
  await page.getByRole('button', { name: 'Exportar PGN' }).click()
  const download = await downloadPromise
  expect(download.suggestedFilename()).toBe('analisis.pgn')
  const stream = await download.createReadStream()
  expect(stream).not.toBeNull()
  const chunks: Buffer[] = []
  for await (const chunk of stream!) chunks.push(Buffer.from(chunk))
  const exportedPgn = Buffer.concat(chunks).toString('utf8')
  expect(exportedPgn).toContain('1. e4 c5')
  expect(exportedPgn).toContain('(1... e5 2. Nf3 Nc6)')

  await page.getByRole('button', { name: 'Jugar una partida' }).click()
  await expect(page).toHaveURL(/\/jugar\/batalla\?/)
  const playUrl = new URL(page.url())
  expect(playUrl.searchParams.get('origen')).toBe('analisis')
  expect(playUrl.searchParams.get('fen')).toBe('rnbqkbnr/pp1ppppp/8/2p5/4P3/8/PPPP1PPP/RNBQKBNR w KQkq - 0 2')
  expect(playUrl.searchParams.get('volverA')).toContain('/estudios/analizar?')

  expect(audit.gameReads).toBeGreaterThanOrEqual(1)
  expect(audit.gameMutations).toEqual([])
  expect(finishedGame.pgn).toBe(officialPgn)
})

test('corpus FEN/PGN conserva raíz, turno, variantes y rechaza entradas inválidas', async ({ page }) => {
  const audit: ApiAudit = { gameReads: 0, gameMutations: [] }
  await mockAuthenticatedAnalysisJourney(page, audit)
  await page.goto('/estudios/analizar?source=position&title=Corpus+ANL-TST', { waitUntil: 'domcontentloaded' })

  const customFen = '4k3/8/8/8/8/8/4P3/4K3 w - - 7 18'
  await page.getByRole('button', { name: 'Importar posición' }).click()
  let importer = page.getByRole('dialog', { name: 'Importar posición' })
  await importer.getByRole('textbox', { name: 'Posición FEN' }).fill(customFen)
  await importer.getByRole('button', { name: 'Importar FEN' }).click()
  await expect(importer).toBeHidden()
  await openPositionData(page)
  await expect(page.getByRole('textbox', { name: 'FEN actual' })).toHaveValue(customFen)

  const corpusPgn = '[Event "Corpus ANL-TST"]\n[SetUp "1"]\n[FEN "4k3/8/8/8/8/8/4P3/4K3 w - - 0 1"]\n\n1. e4 (1. e3) Kf7 *'
  await page.getByRole('button', { name: 'Importar posición' }).click()
  importer = page.getByRole('dialog', { name: 'Importar posición' })
  await importer.getByRole('tab', { name: 'PGN' }).click()
  await importer.getByRole('textbox', { name: 'O pegar PGN' }).fill(corpusPgn)
  await importer.getByRole('button', { name: 'Importar PGN' }).click()
  await expect(importer).toBeHidden()
  await expect(page.getByRole('treeitem', { name: '1. e4' })).toBeVisible()
  await expect(page.getByRole('treeitem', { name: '1. e3, variante' })).toBeVisible()
  await expect(page.getByRole('textbox', { name: 'PGN registrado' })).toHaveValue(corpusPgn)

  await page.getByRole('button', { name: 'Importar posición' }).click()
  importer = page.getByRole('dialog', { name: 'Importar posición' })
  await importer.getByRole('textbox', { name: 'Posición FEN' }).fill('FEN inválido')
  await importer.getByRole('button', { name: 'Importar FEN' }).click()
  await expect(importer.getByRole('alert')).toContainText('FEN')
  await expect(importer).toBeVisible()
  expect(audit.gameMutations).toEqual([])
})
