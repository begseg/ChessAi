import { expect, test, type Page } from '@playwright/test'

const password = 'E2E123!!'

async function register(page: Page, displayName: string, email: string) {
  await page.goto('/registro', { waitUntil: 'networkidle' })
  await page.getByLabel('Nombre visible').fill(displayName)
  await page.getByLabel(/Nombre de usuario/).fill(email.split('@')[0].replace(/[^a-z0-9._-]/gi, '').slice(0, 32))
  await page.getByLabel('Correo electrónico').fill(email)
  await page.getByLabel('Contraseña', { exact: true }).fill(password)
  await page.getByRole('checkbox', { name: /aceptas los términos/i }).check()
  const registrationPromise = page.waitForResponse(response => response.request().method() === 'POST' && new URL(response.url()).pathname.endsWith('/auth/register'))
  await page.getByRole('button', { name: /registrarse/i }).click()
  const registration = await registrationPromise
  expect(registration.ok(), await registration.text()).toBeTruthy()
  const account = await registration.json() as { accessToken: string; user: { userId: string } }
  await expect(page).toHaveURL(/\/inicio$/)
  await expect(page.getByRole('heading', { name: 'Lleva tu ajedrez al siguiente nivel' })).toBeVisible()
  return { userId: account.user.userId, accessToken: account.accessToken }
}

async function dismissBlockingFeedback(page: Page) {
  const backdrop = page.locator('.feedback-backdrop')
  try { await backdrop.waitFor({ state: 'visible', timeout: 2_000 }) }
  catch { return }
  for (let attempt = 0; attempt < 5; attempt += 1) {
    if (!await backdrop.isVisible()) return
    const action = backdrop.getByRole('button', { name: /Aceptar|Entendido/ }).last()
    if (!await action.isVisible()) {
      // Success feedback is intentionally timed and has no action button.
      await backdrop.waitFor({ state: 'hidden', timeout: 5_000 })
      continue
    }
    await action.click()
    await page.waitForTimeout(150)
  }
  await expect(backdrop).toBeHidden({ timeout: 10_000 })
}

async function touchDrag(page: Page, from: string, to: string) {
  const source = page.locator(`[data-square="${from}"]`)
  const target = page.locator(`[data-square="${to}"]`)
  const sourceBox = await source.boundingBox()
  const targetBox = await target.boundingBox()
  expect(sourceBox).toBeTruthy()
  expect(targetBox).toBeTruthy()
  await source.evaluate(element => { element.setPointerCapture = () => undefined })
  const origin = { clientX: sourceBox!.x + sourceBox!.width / 2, clientY: sourceBox!.y + sourceBox!.height / 2 }
  const destination = { clientX: targetBox!.x + targetBox!.width / 2, clientY: targetBox!.y + targetBox!.height / 2 }
  await source.dispatchEvent('pointerdown', { pointerId: 41, pointerType: 'touch', isPrimary: true, buttons: 1, ...origin })
  await target.dispatchEvent('pointermove', { pointerId: 41, pointerType: 'touch', isPrimary: true, buttons: 1, ...destination })
  await target.dispatchEvent('pointerup', { pointerId: 41, pointerType: 'touch', isPrimary: true, buttons: 0, ...destination })
  // A real browser emits a compatibility click after touch. Consume the
  // board's suppression flag so the next intentional click remains usable.
  await target.click()
}

async function htmlDrag(page: Page, from: string, to: string) {
  const source = page.locator(`[data-square="${from}"]`)
  const target = page.locator(`[data-square="${to}"]`)
  const sourceBox = await source.boundingBox()
  const targetBox = await target.boundingBox()
  expect(sourceBox).toBeTruthy()
  expect(targetBox).toBeTruthy()
  await page.mouse.move(sourceBox!.x + sourceBox!.width / 2, sourceBox!.y + sourceBox!.height / 2)
  await page.mouse.down()
  await page.mouse.move(targetBox!.x + targetBox!.width / 2, targetBox!.y + targetBox!.height / 2, { steps: 8 })
  await page.mouse.up()
}

async function clockSeconds(page: Page, color: 'white' | 'black') {
  const label = (await page.getByTestId(`player-clock-${color}`).textContent())?.trim() ?? ''
  const match = /^(\d+):(\d{2})$/.exec(label)
  expect(match, `Reloj ${color} inválido: ${label}`).toBeTruthy()
  return Number(match![1]) * 60 + Number(match![2])
}

async function expectDesktopGameViewerGeometry(
  page: Page,
  viewport: { width: number; height: number },
  minimumBoardWidth: number,
  minimumPageWidth: number,
) {
  await page.setViewportSize(viewport)
  const board = await page.locator('.practice-board').boundingBox()
  const topPlayer = await page.locator('.practice-player').first().boundingBox()
  const bottomPlayer = await page.locator('.practice-player.bottom').boundingBox()
  const side = await page.locator('.legacy-gameviewer-side-column').boundingBox()
  const pageFrame = await page.locator('.legacy-gameviewer-page').boundingBox()
  const header = await page.locator('.legacy-gameviewer-header').boundingBox()
  expect(board).toBeTruthy()
  expect(topPlayer).toBeTruthy()
  expect(bottomPlayer).toBeTruthy()
  expect(side).toBeTruthy()
  expect(pageFrame).toBeTruthy()
  expect(header).toBeTruthy()
  expect(board!.width).toBeGreaterThanOrEqual(minimumBoardWidth)
  expect(pageFrame!.width).toBeGreaterThanOrEqual(minimumPageWidth)
  expect(side!.width).toBeGreaterThanOrEqual(260)
  expect(side!.x).toBeGreaterThan(board!.x + board!.width)
  expect(Math.abs(topPlayer!.width - bottomPlayer!.width)).toBeLessThanOrEqual(2)
  expect(Math.abs(topPlayer!.width - board!.width)).toBeLessThanOrEqual(32)
  expect(header!.x).toBeLessThanOrEqual(board!.x)
  expect(header!.x + header!.width).toBeGreaterThanOrEqual(side!.x + side!.width)
  const horizontalOverflow = await page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth)
  expect(horizontalOverflow).toBeLessThanOrEqual(1)
}

async function expectResponsiveGameViewerGeometry(
  page: Page,
  viewport: { width: number; height: number },
  minimumBoardWidth: number,
  mode: 'tablet' | 'mobile',
) {
  await page.setViewportSize(viewport)
  const board = await page.locator('.practice-board').boundingBox()
  const topPlayer = await page.locator('.practice-player').first().boundingBox()
  const bottomPlayer = await page.locator('.practice-player.bottom').boundingBox()
  const pageFrame = await page.locator('.legacy-gameviewer-page').boundingBox()
  expect(board).toBeTruthy()
  expect(topPlayer).toBeTruthy()
  expect(bottomPlayer).toBeTruthy()
  expect(pageFrame).toBeTruthy()
  expect(board!.width).toBeGreaterThanOrEqual(minimumBoardWidth)
  expect(board!.x).toBeGreaterThanOrEqual(0)
  expect(board!.x + board!.width).toBeLessThanOrEqual(viewport.width)
  expect(Math.abs(topPlayer!.width - bottomPlayer!.width)).toBeLessThanOrEqual(2)
  expect(Math.abs(topPlayer!.width - board!.width)).toBeLessThanOrEqual(32)
  const horizontalOverflow = await page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth)
  expect(horizontalOverflow).toBeLessThanOrEqual(1)

  const mobilePanels = page.locator('.legacy-gameviewer-mobile-panels')
  if (mode === 'tablet') {
    const side = await page.locator('.legacy-gameviewer-side-column').boundingBox()
    expect(side).toBeTruthy()
    expect(side!.width).toBeGreaterThanOrEqual(230)
    expect(side!.x).toBeGreaterThan(board!.x + board!.width)
    await expect(mobilePanels).toBeHidden()
  } else {
    expect(Math.abs((pageFrame!.x + pageFrame!.width / 2) - (board!.x + board!.width / 2))).toBeLessThanOrEqual(8)
    await expect(mobilePanels).toBeHidden()
    const sideColumn = page.locator('.legacy-gameviewer-side-column.game-side-tabs')
    const side = await sideColumn.boundingBox()
    expect(side).toBeTruthy()
    expect(side!.y).toBeGreaterThanOrEqual(board!.y + board!.height)
    expect(side!.width).toBeLessThanOrEqual(viewport.width)
    await expect(sideColumn.locator('.game-side-tablist')).toBeVisible()
    await expect(sideColumn.locator('.game-side-tabpanels > section:visible')).toHaveCount(1)
  }
}

test('dos jugadores crean, aceptan idempotentemente y juegan una partida PvP viva', async ({ browser }) => {
  test.setTimeout(300_000)
  const suffix = `${Date.now()}-${Math.random().toString(36).slice(2, 8)}`
  const challengerName = `Reto A ${suffix}`
  const opponentName = `Reto B ${suffix}`
  const challengerContext = await browser.newContext()
  const opponentContext = await browser.newContext()
  const challengerPage = await challengerContext.newPage()
  const opponentPage = await opponentContext.newPage()

  try {
    const challengerAccount = await register(challengerPage, challengerName, `challenge-a-${suffix}@local.test`)
    const opponentAccount = await register(opponentPage, opponentName, `challenge-b-${suffix}@local.test`)

    await challengerPage.goto('/jugar/batalla', { waitUntil: 'domcontentloaded' })
    await challengerPage.getByLabel('Buscar amigo').fill(opponentName)
    const opponentResult = challengerPage.getByRole('option', { name: new RegExp(opponentName) })
    await expect(opponentResult).toBeVisible()
    await opponentResult.click()
    await dismissBlockingFeedback(challengerPage)
    const challengeResponsePromise = challengerPage.waitForResponse(response => response.request().method() === 'POST' && new URL(response.url()).pathname.endsWith('/game-challenges'))
    await challengerPage.getByRole('dialog').getByRole('button', { name: 'Aceptar', exact: true }).click()
    const challengeResponse = await challengeResponsePromise
    expect(challengeResponse.ok()).toBeTruthy()
    await expect(challengerPage).toHaveURL(/\/jugar$/)

    await opponentPage.goto('/jugar/batalla', { waitUntil: 'domcontentloaded' })
    await dismissBlockingFeedback(opponentPage)
    await opponentPage.getByRole('tab', { name: 'Jugar con otro jugador' }).click()
    await dismissBlockingFeedback(opponentPage)
    await expect(opponentPage.getByText(`De ${challengerName}`)).toBeVisible({ timeout: 30_000 })
    await dismissBlockingFeedback(opponentPage)
    const acceptanceResponsePromise = opponentPage.waitForResponse(response => response.request().method() === 'POST' && /\/game-challenges\/[^/]+\/accept$/.test(new URL(response.url()).pathname))
    await opponentPage.getByRole('button', { name: 'Aceptar', exact: true }).click()
    const acceptanceResponse = await acceptanceResponsePromise
    expect(acceptanceResponse.ok()).toBeTruthy()
    const acceptedChallenge = await acceptanceResponse.json() as { gameId: string }
    expect(acceptedChallenge.gameId).toBeTruthy()

    const authorization = acceptanceResponse.request().headers()['authorization']
    expect(authorization).toBeTruthy()
    const retriedAcceptance = await opponentPage.request.post(acceptanceResponse.url(), { headers: { authorization } })
    expect(retriedAcceptance.ok()).toBeTruthy()
    expect((await retriedAcceptance.json() as { gameId: string }).gameId).toBe(acceptedChallenge.gameId)

    await expect(opponentPage).toHaveURL(/\/jugar\/partidas\//)
    await challengerPage.goto(`/jugar/partidas/${acceptedChallenge.gameId}`, { waitUntil: 'domcontentloaded' })
    await expect(challengerPage).toHaveURL(new RegExp(`/jugar/partidas/${acceptedChallenge.gameId}$`))
    await expect(opponentPage.getByRole('heading', { name: 'Partida en vivo' })).toBeVisible({ timeout: 20_000 })
    await expect(challengerPage.getByRole('heading', { name: 'Partida en vivo' })).toBeVisible({ timeout: 20_000 })
    await expect(opponentPage.getByTestId('live-game-readiness')).toContainText('Partida en vivo lista', { timeout: 20_000 })
    await expect(challengerPage.getByTestId('live-game-readiness')).toContainText('Partida en vivo lista', { timeout: 20_000 })

    const challengerWhitePawn = challengerPage.getByRole('gridcell', { name: 'Peón blanco en e2' })
    const challengerIsWhite = await challengerWhitePawn.isEnabled()
    const whitePage = challengerIsWhite ? challengerPage : opponentPage
    const blackPage = challengerIsWhite ? opponentPage : challengerPage
    const whiteAccount = challengerIsWhite ? challengerAccount : opponentAccount

    await expect(whitePage.getByTestId('game-player-identity')).toContainText('Juegas con blancas')
    await expect(blackPage.getByTestId('game-player-identity')).toContainText('Juegas con negras')
    await expect(whitePage.locator('.practice-player.bottom')).toHaveAttribute('data-player-color', 'white')
    await expect(blackPage.locator('.practice-player.bottom')).toHaveAttribute('data-player-color', 'black')
    await expect(whitePage.getByRole('gridcell').first()).toHaveAccessibleName('Torre negro en a8')
    await expect(blackPage.getByRole('gridcell').first()).toHaveAccessibleName('Torre blanco en h1')
    await expect(whitePage.locator('.practice-player.is-active')).toHaveAttribute('data-player-color', 'white')
    await expect(blackPage.locator('.practice-player.is-active')).toHaveAttribute('data-player-color', 'white')
    await dismissBlockingFeedback(whitePage)
    await dismissBlockingFeedback(blackPage)

    // ChessBattle legacy calculates the desktop board from both viewport axes
    // and keeps the move/chat rail beside it. Guard that geometry explicitly
    // so future CSS changes cannot silently return to the narrow stacked view.
    await expectDesktopGameViewerGeometry(whitePage, { width: 1920, height: 1080 }, 680, 1450)
    await expectDesktopGameViewerGeometry(whitePage, { width: 1600, height: 900 }, 540, 1450)
    await expectDesktopGameViewerGeometry(whitePage, { width: 1366, height: 768 }, 420, 1300)
    await expectResponsiveGameViewerGeometry(whitePage, { width: 1024, height: 768 }, 450, 'tablet')
    await expectResponsiveGameViewerGeometry(whitePage, { width: 768, height: 1024 }, 420, 'tablet')
    await expectResponsiveGameViewerGeometry(whitePage, { width: 430, height: 932 }, 380, 'mobile')
    await expectResponsiveGameViewerGeometry(whitePage, { width: 390, height: 844 }, 340, 'mobile')
    await expectResponsiveGameViewerGeometry(whitePage, { width: 360, height: 800 }, 310, 'mobile')
    await whitePage.setViewportSize({ width: 1440, height: 900 })

    await blackPage.getByRole('gridcell', { name: 'Peón negro en e7' }).click()
    await blackPage.getByRole('gridcell', { name: 'Casilla e5' }).click()
    await expect(blackPage.getByText(/Premovimiento preparado: e7 → e5/)).toBeVisible()

    const blackPremoveResponsePromise = blackPage.waitForResponse(response => response.request().method() === 'POST' && /\/games\/[^/]+\/moves$/.test(new URL(response.url()).pathname))
    const whiteMoveResponsePromise = whitePage.waitForResponse(response => response.request().method() === 'POST' && /\/games\/[^/]+\/moves$/.test(new URL(response.url()).pathname))
    await whitePage.getByRole('gridcell', { name: 'Peón blanco en e2' }).click()
    await expect(whitePage.locator('[data-square="e4"]')).toHaveClass(/move-target/)
    await whitePage.getByRole('gridcell', { name: 'Casilla e4' }).click()
    const whiteMoveResponse = await whiteMoveResponsePromise
    expect(whiteMoveResponse.ok(), await whiteMoveResponse.text()).toBeTruthy()
    const blackPremoveResponse = await blackPremoveResponsePromise
    expect(blackPremoveResponse.ok(), await blackPremoveResponse.text()).toBeTruthy()
    await expect(whitePage.getByRole('button', { name: '1. e4' })).toBeVisible()
    await expect(blackPage.getByRole('button', { name: '1. e4' })).toBeVisible()
    await expect(whitePage.getByRole('button', { name: '1... e5' })).toBeVisible()
    await expect(blackPage.getByRole('button', { name: '1... e5' })).toBeVisible()
    await expect(whitePage.getByTestId('live-game-readiness')).toContainText('Puedes mover')

    const whiteDragResponsePromise = whitePage.waitForResponse(response => response.request().method() === 'POST' && /\/games\/[^/]+\/moves$/.test(new URL(response.url()).pathname))
    await htmlDrag(whitePage, 'g1', 'f3')
    expect((await whiteDragResponsePromise).ok()).toBeTruthy()
    await expect(blackPage.getByRole('button', { name: '2. Nf3' })).toBeVisible()

    const blackTouchResponsePromise = blackPage.waitForResponse(response => response.request().method() === 'POST' && /\/games\/[^/]+\/moves$/.test(new URL(response.url()).pathname))
    await touchDrag(blackPage, 'b8', 'c6')
    expect((await blackTouchResponsePromise).ok()).toBeTruthy()
    await expect(whitePage.getByRole('button', { name: '2... Nc6' })).toBeVisible()
    await dismissBlockingFeedback(whitePage)
    await dismissBlockingFeedback(blackPage)

    const whiteCaptureResponsePromise = whitePage.waitForResponse(response => response.request().method() === 'POST' && /\/games\/[^/]+\/moves$/.test(new URL(response.url()).pathname))
    await whitePage.getByRole('gridcell', { name: 'Caballo blanco en f3' }).click()
    await expect(whitePage.locator('[data-square="e5"]')).toHaveClass(/capture-target/)
    await whitePage.getByRole('gridcell', { name: 'Peón negro en e5' }).click()
    expect((await whiteCaptureResponsePromise).ok()).toBeTruthy()
    await expect(blackPage.getByRole('button', { name: '3. Nxe5' })).toBeVisible()
    await dismissBlockingFeedback(whitePage)
    await dismissBlockingFeedback(blackPage)

    const blackCaptureResponsePromise = blackPage.waitForResponse(response => response.request().method() === 'POST' && /\/games\/[^/]+\/moves$/.test(new URL(response.url()).pathname))
    await blackPage.getByRole('gridcell', { name: 'Caballo negro en c6' }).click()
    await expect(blackPage.locator('[data-square="e5"]')).toHaveClass(/capture-target/)
    await blackPage.getByRole('gridcell', { name: 'Caballo blanco en e5' }).click()
    expect((await blackCaptureResponsePromise).ok()).toBeTruthy()
    await expect(whitePage.getByRole('button', { name: '3... Nxe5' })).toBeVisible()

    const raceCommands = [crypto.randomUUID(), crypto.randomUUID()]
    const raceResponses = await Promise.all([
      whitePage.request.post(`/api/v1/games/${acceptedChallenge.gameId}/moves`, {
        headers: { authorization: `Bearer ${whiteAccount.accessToken}` },
        data: { commandId: raceCommands[0], expectedPly: 6, from: 'd2', to: 'd4' },
      }),
      whitePage.request.post(`/api/v1/games/${acceptedChallenge.gameId}/moves`, {
        headers: { authorization: `Bearer ${whiteAccount.accessToken}` },
        data: { commandId: raceCommands[1], expectedPly: 6, from: 'f2', to: 'f4' },
      }),
    ])
    expect(raceResponses.map(response => response.status()).sort((left, right) => left - right)).toEqual([200, 409])
    const acceptedRaceResponse = raceResponses.find(response => response.ok())!
    const rejectedRaceResponse = raceResponses.find(response => response.status() === 409)!
    expect(await rejectedRaceResponse.text()).toMatch(/game\.(concurrent_update|ply_conflict)/)
    const acceptedRace = await acceptedRaceResponse.json() as {
      expectedPly: number
      currentFen: string
      pgn: string
      moves: { ply: number; from: string; to: string; san: string; fenAfter: string }[]
    }
    expect(acceptedRace.expectedPly).toBe(7)
    expect(acceptedRace.moves).toHaveLength(7)
    const acceptedRaceIndex = raceResponses.indexOf(acceptedRaceResponse)
    expect(acceptedRace.moves.at(-1)).toMatchObject(acceptedRaceIndex === 0
      ? { ply: 7, from: 'd2', to: 'd4' }
      : { ply: 7, from: 'f2', to: 'f4' })
    expect(acceptedRace.currentFen).toBe(acceptedRace.moves.at(-1)?.fenAfter)
    expect(acceptedRace.pgn).toContain(acceptedRace.moves.at(-1)!.san)

    const persistedResponse = await whitePage.request.get(`/api/v1/games/${acceptedChallenge.gameId}`, {
      headers: { authorization: `Bearer ${whiteAccount.accessToken}` },
    })
    expect(persistedResponse.ok(), await persistedResponse.text()).toBeTruthy()
    const persisted = await persistedResponse.json() as typeof acceptedRace
    expect(persisted.expectedPly).toBe(7)
    expect(persisted.moves).toHaveLength(7)
    expect(persisted.currentFen).toBe(acceptedRace.currentFen)
    const raceMoveName = `4. ${acceptedRace.moves.at(-1)!.san}`
    await expect(whitePage.getByRole('button', { name: raceMoveName })).toBeVisible()
    await expect(blackPage.getByRole('button', { name: raceMoveName })).toBeVisible()
    await expect(whitePage.getByTestId('game-move-integrity')).toContainText('Posición sincronizada · ply 7 · 7 jugadas')
    await expect(blackPage.getByTestId('live-game-readiness')).toContainText('Puedes mover')

    await blackPage.route('**/api/v1/games/*/moves', route => route.fulfill({
      status: 409,
      contentType: 'application/problem+json',
      body: JSON.stringify({ code: 'game.ply_conflict', title: 'Conflict', status: 409 }),
    }), { times: 1 })
    await blackPage.getByRole('gridcell', { name: 'Caballo negro en g8' }).click()
    await blackPage.getByRole('gridcell', { name: 'Casilla f6' }).click()
    const recoveredFeedback = blackPage.locator('.feedback-backdrop')
    await expect(recoveredFeedback.getByText('La partida avanzó', { exact: true })).toBeVisible()
    await expect(recoveredFeedback).toContainText('La posición cambió antes de confirmar tu jugada')
    await expect(blackPage.getByTestId('game-move-integrity')).toContainText('Posición sincronizada · ply 7 · 7 jugadas')
    await recoveredFeedback.getByRole('button', { name: 'Aceptar' }).click()

    await whitePage.getByRole('button', { name: 'Mostrar emojis' }).click()
    await whitePage.getByRole('button', { name: 'Agregar emoji ♟️' }).click()
    const whiteChatInput = whitePage.getByLabel('Mensaje')
    await whiteChatInput.fill('Hola rival ♟️')
    await whiteChatInput.press('Enter')
    await expect(whitePage.locator('.game-chat-messages')).toContainText('Hola rival ♟️')
    await expect(blackPage.locator('.game-chat-messages')).toContainText('Hola rival ♟️')
    await expect(blackPage.locator('.game-chat-messages')).toContainText(challengerIsWhite ? challengerName : opponentName)
    const blackChatInput = blackPage.getByLabel('Mensaje')
    await blackChatInput.fill('Listo')
    await blackChatInput.press('Enter')
    await expect(whitePage.locator('.game-chat-messages')).toContainText('Listo')
    await expect(whitePage.locator('.game-chat-messages time')).toHaveCount(0)
    await expect.poll(() => whitePage.evaluate(gameId => localStorage.getItem(`chessface:game-chat:${gameId}`), acceptedChallenge.gameId)).toContain('Hola rival')
    await expect.poll(() => blackPage.evaluate(gameId => localStorage.getItem(`chessface:game-chat:${gameId}`), acceptedChallenge.gameId)).toContain('Listo')

    await whitePage.setViewportSize({ width: 390, height: 844 })
    const mobileChat = whitePage.getByRole('button', { name: '💬 Chat' })
    await mobileChat.click()
    await expect(whitePage.getByRole('region', { name: 'Chat de partida' })).toHaveClass(/is-mobile-active/)
    const chatDrawer = await whitePage.getByRole('region', { name: 'Chat de partida' }).boundingBox()
    expect(chatDrawer).toBeTruthy()
    expect(chatDrawer!.x).toBeGreaterThanOrEqual(0)
    expect(chatDrawer!.x + chatDrawer!.width).toBeLessThanOrEqual(390)
    expect(chatDrawer!.y).toBeGreaterThanOrEqual(0)
    expect(chatDrawer!.y + chatDrawer!.height).toBeLessThanOrEqual(844)
    await mobileChat.click()
    await expect(whitePage.locator('section[aria-label="Chat de partida"]')).not.toHaveClass(/is-mobile-active/)
    await whitePage.getByRole('button', { name: '♟ Jugadas' }).click()
    await expect(whitePage.locator('.legacy-gameviewer-moves-section')).toHaveClass(/is-mobile-active/)
    const movesDrawer = await whitePage.locator('.legacy-gameviewer-moves-section').boundingBox()
    expect(movesDrawer).toBeTruthy()
    expect(movesDrawer!.x).toBeGreaterThanOrEqual(0)
    expect(movesDrawer!.x + movesDrawer!.width).toBeLessThanOrEqual(390)
    expect(movesDrawer!.y + movesDrawer!.height).toBeLessThanOrEqual(844)
    await whitePage.setViewportSize({ width: 1440, height: 900 })

    await whitePage.getByRole('button', { name: '1. e4' }).click()
    await expect(whitePage.locator('.replay-review-notice')).toContainText('Revisando jugada 1 de 7')
    await whitePage.getByRole('button', { name: 'Volver a posición en vivo' }).click()
    await expect(whitePage.getByRole('button', { name: 'Volver a posición en vivo' })).not.toBeVisible()

    await whitePage.getByRole('button', { name: 'Configurar tablero' }).click()
    await expect(whitePage.getByRole('dialog', { name: 'Tablero' })).toBeVisible()
    await whitePage.getByRole('button', { name: 'Cerrar configuración del tablero' }).click()

    await blackPage.getByRole('button', { name: 'Abandonar' }).click()
    const resignationResponse = blackPage.waitForResponse(response => response.request().method() === 'POST' && /\/games\/[^/]+\/resign$/.test(new URL(response.url()).pathname))
    await blackPage.getByRole('button', { name: 'Abandonar partida' }).click()
    expect((await resignationResponse).ok()).toBeTruthy()
    await dismissBlockingFeedback(blackPage)
    const whiteResult = whitePage.getByRole('dialog', { name: /Ganan|Tablas/ })
    const blackResult = blackPage.getByRole('dialog', { name: /Ganan|Tablas/ })
    await expect(whiteResult).toBeVisible()
    await expect(blackResult).toBeVisible()
    await expect(whiteResult.getByRole('link', { name: 'Analizar' })).toHaveAttribute('href', /\/estudios\/analizar\?fen=.*&pgn=/)
    await expect.poll(() => whitePage.evaluate(gameId => localStorage.getItem(`chessface:game-chat:${gameId}`), acceptedChallenge.gameId)).toBeNull()
    await expect.poll(() => blackPage.evaluate(gameId => localStorage.getItem(`chessface:game-chat:${gameId}`), acceptedChallenge.gameId)).toBeNull()

    await blackResult.getByRole('button', { name: 'Revancha' }).click()
    await dismissBlockingFeedback(blackPage)
    await expect(blackResult).toContainText('Solicitud de revancha enviada')
    const acceptRematch = whiteResult.getByRole('button', { name: 'Aceptar revancha' })
    await expect(acceptRematch).toBeVisible({ timeout: 30_000 })
    await dismissBlockingFeedback(whitePage)
    const rematchAcceptance = whitePage.waitForResponse(response => response.request().method() === 'POST' && /\/game-challenges\/[^/]+\/accept$/.test(new URL(response.url()).pathname))
    await acceptRematch.click()
    const acceptedRematchResponse = await rematchAcceptance
    expect(acceptedRematchResponse.ok()).toBeTruthy()
    await expect(whitePage).toHaveURL(/\/jugar\/partidas\/[^/]+$/)
    const acceptedRematchGameId = new URL(whitePage.url()).pathname.split('/').at(-1)!
    await expect(blackPage).toHaveURL(`/jugar/partidas/${acceptedRematchGameId}`)
    await expect(whitePage.getByTestId('live-game-readiness')).toContainText(/Puedes mover|Turno de/)
    await expect(blackPage.getByTestId('live-game-readiness')).toContainText(/Puedes mover|Turno de/)
  }
  finally {
    await Promise.allSettled([challengerContext.close(), opponentContext.close()])
  }
})

test('recupera eventos perdidos y continúa la partida después de reconectar', async ({ browser }) => {
  test.setTimeout(120_000)
  const suffix = `${Date.now()}-${Math.random().toString(36).slice(2, 8)}`
  const whiteContext = await browser.newContext()
  const blackContext = await browser.newContext()
  const whitePage = await whiteContext.newPage()
  const blackPage = await blackContext.newPage()
  try {
    const whiteAccount = await register(whitePage, `RTM A ${suffix}`, `rtm-a-${suffix}@local.test`)
    const blackAccount = await register(blackPage, `RTM B ${suffix}`, `rtm-b-${suffix}@local.test`)
    const creation = await whitePage.request.post('/api/v1/games', {
      headers: { authorization: `Bearer ${whiteAccount.accessToken}` },
      data: { opponentId: blackAccount.userId, timeControl: '10+0', variant: 'standard' },
    })
    expect(creation.ok(), await creation.text()).toBeTruthy()
    const created = await creation.json() as { id: string }
    await Promise.all([
      whitePage.goto(`/jugar/partidas/${created.id}`, { waitUntil: 'domcontentloaded' }),
      blackPage.goto(`/jugar/partidas/${created.id}`, { waitUntil: 'domcontentloaded' }),
    ])
    await expect(whitePage.getByTestId('live-game-readiness')).toContainText('Puedes mover')
    await expect(blackPage.getByTestId('live-game-readiness')).toContainText('Turno de')

    await expect(whitePage.getByTestId('player-clock-white')).toHaveClass(/is-active/)
    await expect(blackPage.getByTestId('player-clock-white')).toHaveClass(/is-active/)
    await expect(whitePage.getByTestId('player-clock-black')).not.toHaveClass(/is-active/)
    const initialWhite = await clockSeconds(whitePage, 'white')
    const initialBlack = await clockSeconds(whitePage, 'black')
    await whitePage.waitForTimeout(1_250)
    const tickingWhite = await clockSeconds(whitePage, 'white')
    expect(tickingWhite).toBeLessThan(initialWhite)
    expect(await clockSeconds(whitePage, 'black')).toBe(initialBlack)
    expect(Math.abs((await clockSeconds(blackPage, 'white')) - tickingWhite)).toBeLessThanOrEqual(1)
    expect(await clockSeconds(blackPage, 'black')).toBe(initialBlack)

    const opening = await whitePage.request.post(`/api/v1/games/${created.id}/moves`, {
      headers: { authorization: `Bearer ${whiteAccount.accessToken}` },
      data: { commandId: crypto.randomUUID(), expectedPly: 0, from: 'e2', to: 'e4' },
    })
    expect(opening.ok(), await opening.text()).toBeTruthy()
    await expect(blackPage.getByRole('button', { name: '1. e4' })).toBeVisible()
    await expect(blackPage.getByTestId('live-game-readiness')).toContainText('Puedes mover')
    await expect(whitePage.getByTestId('player-clock-black')).toHaveClass(/is-active/)
    await expect(blackPage.getByTestId('player-clock-black')).toHaveClass(/is-active/)
    await expect(whitePage.getByTestId('player-clock-white')).not.toHaveClass(/is-active/)
    const switchedWhite = await clockSeconds(whitePage, 'white')
    const switchedBlack = await clockSeconds(whitePage, 'black')
    await blackPage.waitForTimeout(1_250)
    expect(await clockSeconds(whitePage, 'white')).toBe(switchedWhite)
    const tickingBlack = await clockSeconds(whitePage, 'black')
    expect(tickingBlack).toBeLessThan(switchedBlack)
    expect(Math.abs((await clockSeconds(blackPage, 'black')) - tickingBlack)).toBeLessThanOrEqual(1)

    await whiteContext.setOffline(true)
    await whitePage.waitForTimeout(1_000)
    const reply = await blackPage.request.post(`/api/v1/games/${created.id}/moves`, {
      headers: { authorization: `Bearer ${blackAccount.accessToken}` },
      data: { commandId: crypto.randomUUID(), expectedPly: 1, from: 'e7', to: 'e5' },
    })
    expect(reply.ok(), await reply.text()).toBeTruthy()
    const offlineSnapshot = await reply.json() as { expectedPly: number; whiteTimeMs: number; blackTimeMs: number }
    expect(offlineSnapshot.expectedPly).toBe(2)
    expect(offlineSnapshot.whiteTimeMs).toBeGreaterThanOrEqual(0)
    expect(offlineSnapshot.blackTimeMs).toBeGreaterThanOrEqual(0)
    await expect(blackPage.getByRole('button', { name: '1... e5' })).toBeVisible()
    await expect(whitePage.getByRole('button', { name: '1... e5' })).not.toBeVisible()

    await whiteContext.setOffline(false)
    await expect(whitePage.getByRole('button', { name: '1... e5' })).toBeVisible({ timeout: 30_000 })
    await expect(whitePage.getByTestId('live-game-readiness')).toContainText('Puedes mover')
    await expect(whitePage.getByTestId('game-move-integrity')).toContainText('Posición sincronizada · ply 2 · 2 jugadas')
    await dismissBlockingFeedback(whitePage)

    const resumedMove = whitePage.waitForResponse(response => response.request().method() === 'POST' && /\/games\/[^/]+\/moves$/.test(new URL(response.url()).pathname))
    await whitePage.getByRole('gridcell', { name: 'Caballo blanco en g1' }).click()
    await whitePage.getByRole('gridcell', { name: 'Casilla f3' }).click()
    expect((await resumedMove).ok()).toBeTruthy()
    await expect(blackPage.getByRole('button', { name: '2. Nf3' })).toBeVisible()
    await expect(blackPage.getByTestId('game-move-integrity')).toContainText('Posición sincronizada · ply 3 · 3 jugadas')
  }
  finally {
    await Promise.allSettled([whiteContext.close(), blackContext.close()])
  }
})

test('promociona una pieza elegida en una partida PvP autoritativa', async ({ browser }) => {
  test.setTimeout(90_000)
  const suffix = `${Date.now()}-${Math.random().toString(36).slice(2, 8)}`
  const whiteContext = await browser.newContext()
  const blackContext = await browser.newContext()
  const whitePage = await whiteContext.newPage()
  const blackPage = await blackContext.newPage()
  try {
    const whiteAccount = await register(whitePage, `Promoción A ${suffix}`, `promotion-a-${suffix}@local.test`)
    const blackAccount = await register(blackPage, `Promoción B ${suffix}`, `promotion-b-${suffix}@local.test`)
    const creation = await whitePage.request.post('/api/v1/games', {
      headers: { authorization: `Bearer ${whiteAccount.accessToken}` },
      data: {
        opponentId: blackAccount.userId,
        timeControl: '10+0',
        variant: 'handicap',
        initialFen: '4k3/P7/8/8/8/8/8/4K3 w - - 0 1',
      },
    })
    expect(creation.ok(), await creation.text()).toBeTruthy()
    const created = await creation.json() as { id: string }
    await Promise.all([
      whitePage.goto(`/jugar/partidas/${created.id}`, { waitUntil: 'domcontentloaded' }),
      blackPage.goto(`/jugar/partidas/${created.id}`, { waitUntil: 'domcontentloaded' }),
    ])
    await expect(whitePage.getByTestId('live-game-readiness')).toContainText('Puedes mover')
    const promotionResponsePromise = whitePage.waitForResponse(response => response.request().method() === 'POST' && /\/games\/[^/]+\/moves$/.test(new URL(response.url()).pathname))
    await whitePage.getByRole('gridcell', { name: 'Peón blanco en a7' }).click()
    await whitePage.getByRole('gridcell', { name: 'Casilla a8' }).click()
    await expect(whitePage.getByRole('dialog', { name: 'Seleccionar pieza' })).toBeVisible()
    await whitePage.getByRole('button', { name: 'Promocionar a Caballo' }).click()
    const promotionResponse = await promotionResponsePromise
    expect(promotionResponse.ok(), await promotionResponse.text()).toBeTruthy()
    await expect(whitePage.getByRole('gridcell', { name: 'Caballo blanco en a8' })).toBeVisible()
    await expect(blackPage.getByRole('gridcell', { name: 'Caballo blanco en a8' })).toBeVisible()
    await expect(blackPage.getByRole('button', { name: /1\. a8=N/ })).toBeVisible()
  }
  finally {
    await Promise.allSettled([whiteContext.close(), blackContext.close()])
  }
})
