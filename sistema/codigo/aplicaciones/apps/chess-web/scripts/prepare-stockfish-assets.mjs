import { copyFile, mkdir, readdir, rm } from 'node:fs/promises'
import { dirname, resolve } from 'node:path'
import { fileURLToPath } from 'node:url'

const root = resolve(dirname(fileURLToPath(import.meta.url)), '..')
const source = resolve(root, 'node_modules/stockfish')
const target = resolve(root, 'public/third-party/stockfish')
const publishedTarget = resolve(root, '../../../backend/server/Chess.Api/wwwroot/third-party/stockfish')
const currentAssets = new Set(['stockfish-19-lite-single.js', 'stockfish-19-lite-single.wasm'])

async function removeObsoleteAssets(directory) {
  const entries = await readdir(directory).catch(() => [])
  const obsoleteAssets = entries
    .filter(name => /^stockfish-\d+-lite-single\.(js|wasm)$/.test(name) && !currentAssets.has(name))
  await Promise.all(obsoleteAssets.map(name => rm(resolve(directory, name), { force: true })))
}

await mkdir(target, { recursive: true })
await Promise.all([removeObsoleteAssets(target), removeObsoleteAssets(publishedTarget)])
await Promise.all([
  copyFile(resolve(source, 'bin/stockfish-19-lite-single.js'), resolve(target, 'stockfish-19-lite-single.js')),
  copyFile(resolve(source, 'bin/stockfish-19-lite-single.wasm'), resolve(target, 'stockfish-19-lite-single.wasm')),
  copyFile(resolve(source, 'Copying.txt'), resolve(target, 'COPYING.txt')),
])
