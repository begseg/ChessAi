import { expect, test, type Page, type Route, type TestInfo } from '@playwright/test'

const playerId = '00000000-0000-0000-0000-000000000971'
const opponentId = '00000000-0000-0000-0000-000000000972'
const gameId = 'pvp-var-visual-contract'
const initialFen = 'rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1'
const activeVariants = ['standard', 'kingofthehill', 'threecheck', 'handicap', 'chess960', 'blind', 'ghost'] as const
const pieces = ['Pawn', 'Knight', 'Bishop', 'Rook', 'Queen', 'King'] as const
const viewports = [
  { name: 'desktop', width: 1600, height: 900, orientation: 'White' },
  { name: 'tablet', width: 1024, height: 768, orientation: 'Black' },
  { name: 'mobile', width: 390, height: 844, orientation: 'White' },
] as const

const catalog = {
  boardThemes: [
    { id: 'theme-grass', code: 'GRASS', name: 'Césped', backgroundImagePath: '/assets/chess/boards/Grass/Bg/GrassBoard.webp', lightSquareColor: '#e9edcc', darkSquareColor: '#779954', sortOrder: 1 },
    { id: 'theme-sand', code: 'SAND', name: 'Arena', backgroundImagePath: '/assets/chess/boards/Sand/Bg/SandBoard.jpg', lightSquareColor: '#f0d9b5', darkSquareColor: '#b58863', sortOrder: 2 },
  ],
  pieceCollections: [
    { id: 'collection-classic2', code: 'CLASSIC2', name: 'Piezas estándar 2', sortOrder: 1 },
    { id: 'collection-classic3', code: 'CLASSIC3', name: 'Piezas estándar 3', sortOrder: 2 },
  ],
  pieceVariants: [
    { id: 'variant-classic2', pieceCollectionId: 'collection-classic2', code: 'CLASSIC2', name: 'Clásicas 2', sortOrder: 1 },
    { id: 'variant-classic3', pieceCollectionId: 'collection-classic3', code: 'CLASSIC3', name: 'Clásicas 3', sortOrder: 1 },
  ],
  pieceAssets: ['classic2', 'classic3'].flatMap((family, familyIndex) =>
    ['White', 'Black'].flatMap((color) => pieces.map((piece) => ({
      id: `${family}-${color.toLowerCase()}-${piece.toLowerCase()}`,
      pieceVariantId: `variant-${family}`,
      color,
      piece,
      imagePath: `/assets/chess/pieces/${family}/${color.toLowerCase()}/${piece}/${piece}.png`,
      sortOrder: familyIndex + 1,
    }))),
  ),
  boardBorders: [
    { id: 'border-forest', code: 'FOREST', name: 'Bosque', imagePath: '/assets/chess/borders/Forest/bg/forest1.png', sortOrder: 1 },
    { id: 'border-desert', code: 'DESERT', name: 'Desierto', imagePath: '/assets/chess/borders/Desert/bg/desert1.png', sortOrder: 2 },
  ],
}

function json(route: Route, body: unknown, status = 200) {
  return route.fulfill({ status, contentType: 'application/json', body: JSON.stringify(body) })
}

async function mockVariantGame(page: Page, state: { variant: string; orientation: 'White' | 'Black' }) {
  await page.route('**/api/v1/**', async (route) => {
    const url = new URL(route.request().url())
    const path = url.pathname.replace(/^\/api\/v1/, '')
    if (path === '/auth/refresh') return json(route, {
      accessToken: 'pvp-var-browser-token',
      accessTokenExpiresAtUtc: '2099-01-01T00:00:00Z',
      user: { userId: playerId, email: 'pvp-var@local.test', displayName: 'Jugador visual', userName: 'pvp-var', roles: ['Player'], avatarUrl: null },
    })
    if (path === '/session/preferences') return json(route, {
      boardOrientation: state.orientation,
      reducedMotion: true,
      boardThemeId: 'theme-grass',
      boardBorderThemeId: 'border-forest',
      pieceCollectionId: 'collection-classic2',
      pieceVariantId: 'variant-classic2',
      pieceSize: 1,
      boardCoordinates: 'Outer',
      showOpponentConfiguration: true,
    })
    if (path === '/appearance') return json(route, catalog)
    if (path === `/games/${gameId}`) {
      const playerUsesBlack = state.orientation === 'Black'
      return json(route, {
      id: gameId,
      whitePlayerId: playerUsesBlack ? opponentId : playerId,
      blackPlayerId: playerUsesBlack ? playerId : opponentId,
      whitePlayer: playerUsesBlack ? { userId: opponentId, displayName: 'Rival visual' } : { userId: playerId, displayName: 'Jugador visual' },
      blackPlayer: playerUsesBlack ? { userId: playerId, displayName: 'Jugador visual' } : { userId: opponentId, displayName: 'Rival visual' },
      whiteBoardAppearance: playerUsesBlack
        ? { boardThemeId: 'theme-sand', boardBorderThemeId: 'border-desert', pieceCollectionId: 'collection-classic3', pieceVariantId: 'variant-classic3', pieceSize: .92 }
        : { boardThemeId: 'theme-grass', boardBorderThemeId: 'border-forest', pieceCollectionId: 'collection-classic2', pieceVariantId: 'variant-classic2', pieceSize: 1 },
      blackBoardAppearance: playerUsesBlack
        ? { boardThemeId: 'theme-grass', boardBorderThemeId: 'border-forest', pieceCollectionId: 'collection-classic2', pieceVariantId: 'variant-classic2', pieceSize: 1 }
        : { boardThemeId: 'theme-sand', boardBorderThemeId: 'border-desert', pieceCollectionId: 'collection-classic3', pieceVariantId: 'variant-classic3', pieceSize: .92 },
      variant: state.variant,
      timeControl: '5+3',
      origin: 'challenge',
      isRated: false,
      status: 'Active',
      initialFen,
      currentFen: initialFen,
      pgn: '',
      expectedPly: 0,
      revision: 1,
      result: '',
      whiteTimeMs: 300_000,
      blackTimeMs: 300_000,
      isClockPaused: true,
      moves: [],
    })
    }
    if (path === '/game-challenges/mine') return json(route, [])
    if (path.startsWith('/notifications')) return json(route, { items: [], unreadCount: 0 })
    return json(route, {}, 404)
  })
}

async function validateGeometry(page: Page, variant: string, viewport: typeof viewports[number], testInfo: TestInfo) {
  const board = page.locator('[data-chess-board-mode="game"]')
  await expect(board).toBeVisible()
  await expect(board).toHaveAttribute('data-chess-variant', variant)
  await expect(board).toHaveAttribute('data-board-theme', 'GRASS')
  await expect(board).toHaveAttribute('data-piece-collection', 'CLASSIC2')
  await expect(board).toHaveAttribute('data-piece-variant', 'CLASSIC2')
  await expect(board).toHaveAttribute('data-board-border', 'FOREST')
  await expect(board).toHaveClass(/has-board-border-image/)
  await expect(page.locator('.shared-chess-board-frame')).toHaveAttribute('data-opponent-appearance', 'true')
  await expect(board.locator('.chess-piece-image')).toHaveCount(32)

  if (variant === 'blind') await expect(board).toHaveClass(/chess-variant-blind/)
  if (variant === 'ghost') await expect(board).toHaveClass(/chess-variant-ghost/)
  if (!['blind', 'ghost'].includes(variant)) {
    await expect(board).not.toHaveClass(/chess-variant-(blind|ghost)/)
  }

  const expectedFirstSquare = viewport.orientation === 'Black' ? 'h1' : 'a8'
  await expect(board.locator('[data-square]').first()).toHaveAttribute('data-square', expectedFirstSquare)

  const geometry = await page.evaluate(() => {
    const boardElement = document.querySelector<HTMLElement>('[data-chess-board-mode="game"]')!
    const frame = document.querySelector<HTMLElement>('.shared-chess-board-frame')!
    const boardRect = boardElement.getBoundingClientRect()
    const frameRect = frame.getBoundingClientRect()
    return {
      viewport: { width: window.innerWidth, height: window.innerHeight },
      document: { width: document.documentElement.scrollWidth, height: document.documentElement.scrollHeight },
      board: { left: boardRect.left, top: boardRect.top, width: boardRect.width, height: boardRect.height },
      frame: { left: frameRect.left, top: frameRect.top, width: frameRect.width, height: frameRect.height },
      pieceSizes: [...document.querySelectorAll<HTMLElement>('.chess-piece-image')].map((piece) => {
        const rect = piece.getBoundingClientRect()
        return { width: rect.width, height: rect.height }
      }),
    }
  })

  expect(geometry.document.width).toBeLessThanOrEqual(geometry.viewport.width + 1)
  expect(Math.abs(geometry.board.width - geometry.board.height)).toBeLessThanOrEqual(1)
  expect(geometry.board.width).toBeGreaterThan(viewport.name === 'mobile' ? 250 : 300)
  expect(geometry.frame.left).toBeGreaterThanOrEqual(-1)
  expect(geometry.frame.left + geometry.frame.width).toBeLessThanOrEqual(geometry.viewport.width + 1)
  for (const size of geometry.pieceSizes) {
    expect(Math.abs(size.width - size.height)).toBeLessThanOrEqual(1)
    expect(size.width).toBeGreaterThan(0)
  }

  await testInfo.attach(`CONS-04-${variant}-${viewport.name}-geometry`, {
    body: Buffer.from(JSON.stringify(geometry, null, 2)),
    contentType: 'application/json',
  })
  await page.screenshot({ path: testInfo.outputPath(`CONS-04-${variant}-${viewport.name}.png`), fullPage: true })
}

test('CONS-04 valida variantes, apariencia, orientación y responsive PvP', async ({ page }, testInfo) => {
  test.setTimeout(120_000)
  const state: { variant: string; orientation: 'White' | 'Black' } = { variant: 'standard', orientation: 'White' }
  await mockVariantGame(page, state)

  for (const variant of activeVariants) {
    state.variant = variant
    for (const viewport of viewports) {
      state.orientation = viewport.orientation
      await page.setViewportSize(viewport)
      await page.goto(`/jugar/partidas/${gameId}?cons04=${variant}-${viewport.name}`, { waitUntil: 'domcontentloaded' })
      await validateGeometry(page, variant, viewport, testInfo)
    }
  }
})
