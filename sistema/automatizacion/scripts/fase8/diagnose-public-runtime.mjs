import playwright from '../../apps/chess-web/node_modules/playwright/index.js'

const { chromium } = playwright
const baseUrl = process.env.FASE8_E2E_BASE_URL
const channel = process.env.CHESS_E2E_BROWSER_CHANNEL ?? 'chrome'
if (!/^http:\/\/(localhost|127\.0\.0\.1|\[::1\])(?::\d+)?$/.test(baseUrl ?? '')) {
  throw new Error('FASE8_E2E_BASE_URL must be a loopback HTTP URL.')
}

const browser = await chromium.launch({ channel, headless: true })
try {
  const page = await browser.newPage({ viewport: { width: 1440, height: 900 } })
  const errors = []
  page.on('pageerror', error => errors.push({ kind: 'pageerror', message: error.message }))
  page.on('console', message => {
    if (message.type() === 'error') {
      errors.push({ kind: 'console', location: message.location().url || null, message: message.text() })
    }
  })

  const observations = []
  for (const path of ['/', '/registro']) {
    const response = await page.goto(`${baseUrl}${path}`, { waitUntil: 'networkidle' })
    observations.push({ path, statusCode: response?.status() ?? 0 })
  }

  process.stdout.write(`${JSON.stringify({ observations, errors })}\n`)
}
finally {
  await browser.close()
}
