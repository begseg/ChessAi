import { expect, test } from '@playwright/test'

test('carga Stockfish 19 Lite como Worker real y devuelve una jugada UCI', async ({ page }) => {
  await page.goto('/inicio', { waitUntil: 'domcontentloaded' })

  const result = await page.evaluate(() => new Promise<{
    identity: string
    bestmove: string
    diagnostics: string[]
  }>((resolve, reject) => {
    const worker = new Worker('/third-party/stockfish/stockfish-19-lite-single.js')
    const diagnostics: string[] = []
    let identity = ''
    const timeout = window.setTimeout(() => {
      worker.terminate()
      reject(new Error('Stockfish 19 no respondió dentro de 15 segundos.'))
    }, 15_000)

    worker.onerror = () => {
      window.clearTimeout(timeout)
      worker.terminate()
      reject(new Error('No se pudo cargar el Worker Stockfish 19.'))
    }
    worker.onmessage = ({ data }) => {
      const message = String(data)
      if (message.startsWith('id name ')) identity = message
      if (/no such option|critical error|unknown command/i.test(message)) diagnostics.push(message)
      if (message === 'uciok') {
        worker.postMessage('setoption name UCI_LimitStrength value false')
        worker.postMessage('setoption name Threads value 1')
        worker.postMessage('setoption name Hash value 32')
        worker.postMessage('setoption name MultiPV value 3')
        worker.postMessage('setoption name UCI_ShowWDL value true')
        worker.postMessage('isready')
      } else if (message === 'readyok') {
        worker.postMessage('position startpos')
        worker.postMessage('go depth 6 movetime 500')
      } else if (message.startsWith('bestmove ')) {
        window.clearTimeout(timeout)
        worker.terminate()
        resolve({ identity, bestmove: message.split(/\s+/)[1] ?? '', diagnostics })
      }
    }
    worker.postMessage('uci')
  }))

  expect(result.identity).toContain('Stockfish 19 Lite WASM')
  expect(result.bestmove).toMatch(/^[a-h][1-8][a-h][1-8][qrbn]?$/)
  expect(result.diagnostics).toEqual([])
})
