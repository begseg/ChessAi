import { defineConfig } from '../../apps/chess-web/node_modules/@playwright/test'

export default defineConfig({
  testDir: './e2e',
  timeout: 30_000,
  forbidOnly: true,
  retries: 0,
  workers: 1,
  outputDir: '../../tmp/fase8-playwright',
  reporter: [['list']],
  use: {
    baseURL: process.env.FASE8_E2E_BASE_URL ?? 'http://127.0.0.1:5080',
    browserName: 'chromium',
    channel: process.env.CHESS_E2E_BROWSER_CHANNEL ?? 'chrome',
    viewport: { width: 1440, height: 900 },
    trace: 'retain-on-failure'
  }
})
