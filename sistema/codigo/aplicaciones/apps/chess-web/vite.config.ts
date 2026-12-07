import react from '@vitejs/plugin-react'
import { defineConfig } from 'vitest/config'
import { readdir, rm } from 'node:fs/promises'
import { join, resolve } from 'node:path'

const generatedAssetsRoot = resolve(import.meta.dirname, '../../../backend/server/Chess.Api/wwwroot/assets')

// Vite writes hashed bundles at the root of `assets`. User-managed images, boards,
// borders and fonts live in subdirectories, so clean only root files before a build.
// This prevents historic hashed bundles from inflating every server publish.
const cleanGeneratedBundles = {
  name: 'clean-generated-webroot-bundles',
  apply: 'build' as const,
  async buildStart() {
    const entries = await readdir(generatedAssetsRoot, { withFileTypes: true }).catch(() => [])
    await Promise.all(entries.filter((entry) => entry.isFile()).map((entry) => rm(join(generatedAssetsRoot, entry.name))))
  },
}

// https://vite.dev/config/
export default defineConfig({
  plugins: [cleanGeneratedBundles, react()],
  build: {
    // `apps` and `server` are compatibility junctions after the repository
    // reorganization. Resolve from the physical front-end tree so Vite writes
    // to the API's actual web root, rather than a parallel unused directory.
    outDir: '../../../backend/server/Chess.Api/wwwroot',
    // wwwroot also hosts user-managed files for modules that have not yet
    // moved to the durable media provider. Never let a front-end build erase
    // uploaded assets.
    emptyOutDir: false,
    rolldownOptions: {
      output: {
        codeSplitting: {
          groups: [
            {
              name: 'react-platform',
              test: /node_modules[\\/](react|react-dom|react-router|react-router-dom|react-redux|@reduxjs)/,
            },
            {
              name: 'ui-icons',
              test: /node_modules[\\/]@fortawesome/,
            },
            {
              name: 'http-client',
              test: /node_modules[\\/]axios/,
            },
          ],
        },
      },
    },
  },
  server: {
    host: 'localhost',
    port: 5173,
    proxy: {
      '/api': 'http://localhost:5080',
      '/health': 'http://localhost:5080',
      '/hubs': {
        target: 'http://localhost:5080',
        ws: true,
      },
    },
  },
  test: {
    include: ['src/**/*.test.{ts,tsx}'],
    environment: 'jsdom',
    setupFiles: './src/test/setup.ts',
    // Reuse an isolated jsdom context per worker. It preserves file isolation while making the
    // complete React regression practical for the local release gate.
    pool: 'vmThreads',
  },
})
