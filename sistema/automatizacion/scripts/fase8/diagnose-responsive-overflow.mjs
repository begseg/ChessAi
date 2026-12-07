import playwright from '../../apps/chess-web/node_modules/playwright/index.js'

const { chromium } = playwright

const baseUrl = process.env.FASE8_E2E_BASE_URL
const channel = process.env.CHESS_E2E_BROWSER_CHANNEL ?? 'chrome'
if (!/^http:\/\/(localhost|127\.0\.0\.1|\[::1\])(?::\d+)?$/.test(baseUrl ?? '')) {
  throw new Error('FASE8_E2E_BASE_URL must be a loopback HTTP URL.')
}

const browser = await chromium.launch({ channel, headless: true })
try {
  const page = await browser.newPage({ viewport: { width: 320, height: 800 } })
  const response = await page.goto(`${baseUrl}/`, { waitUntil: 'networkidle' })
  const diagnosis = await page.evaluate(() => {
    const viewportWidth = window.innerWidth
    const offenders = [...document.querySelectorAll('body *')]
      .map((element) => {
        const rect = element.getBoundingClientRect()
        return {
          tag: element.tagName.toLowerCase(),
          id: element.id || null,
          className: typeof element.className === 'string' ? element.className.slice(0, 200) : null,
          left: Math.round(rect.left),
          right: Math.round(rect.right),
          width: Math.round(rect.width)
        }
      })
      .filter((element) => element.left < -1 || element.right > viewportWidth + 1)
      .sort((left, right) => right.width - left.width)
      .slice(0, 20)
    return { viewportWidth, documentScrollWidth: document.documentElement.scrollWidth, offenders }
  })

  process.stdout.write(`${JSON.stringify({ statusCode: response?.status() ?? 0, ...diagnosis })}\n`)
}
finally {
  await browser.close()
}
