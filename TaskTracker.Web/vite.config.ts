import { svelte } from '@sveltejs/vite-plugin-svelte'
import { createHash } from 'node:crypto'
import { readdirSync, readFileSync, statSync } from 'node:fs'
import { join, resolve } from 'node:path'
import { fileURLToPath } from 'node:url'
import { build, type Plugin, type ResolvedConfig } from 'vite'
import { defineConfig } from 'vitest/config'

/**
 * Builds the service worker (src/sw/sw.ts) into sw.js beside the app, once the app's files are written:
 * the worker keeps them all, and its name for that set changes with their contents.
 */
function serviceWorker(): Plugin {
  let config: ResolvedConfig
  return {
    name: 'tasktracker-service-worker',
    apply: 'build',
    configResolved: (resolved) => void (config = resolved),
    async closeBundle() {
      const out = resolve(config.root, config.build.outDir)
      const files = readdirSync(out, { recursive: true, encoding: 'utf8' })
        .map((name) => name.replaceAll('\\', '/'))
        .filter((name) => name !== 'sw.js' && statSync(join(out, name)).isFile())
        .sort()
      const hash = createHash('sha256')
      for (const name of files) hash.update(name).update(readFileSync(join(out, name)))
      await build({
        configFile: false,
        root: config.root,
        logLevel: 'warn',
        publicDir: false,
        define: {
          __SHELL__: JSON.stringify(files.map((name) => `/${name}`)),
          __VERSION__: JSON.stringify(hash.digest('hex').slice(0, 12)),
        },
        build: {
          outDir: out,
          emptyOutDir: false,
          lib: { entry: 'src/sw/sw.ts', formats: ['iife'], name: 'sw', fileName: () => 'sw.js' },
        },
      })
    },
  }
}

// https://vite.dev/config/
export default defineConfig({
  plugins: [svelte(), serviceWorker()],
  resolve: process.env.VITEST ? { conditions: ['browser'] } : undefined,
  server: {
    // IPv4, not Node's default ::1: Firefox-based browsers try 127.0.0.1 first for "localhost", and on
    // Windows a refused connection takes about 2 s to give up, so every new connection (after any pause
    // of a few seconds) waited 2 s. Chrome falls back to IPv4 at once. http://localhost:5173 still works.
    host: '127.0.0.1',
    port: 5173,
    // /health is asked what is wrong when a request fails (lib/health.ts).
    proxy: { '/api': 'http://localhost:5167', '/health': 'http://localhost:5167' },
  },
  build: {
    outDir: '../TaskTracker.Api/wwwroot',
    emptyOutDir: true,
  },
  test: {
    passWithNoTests: true,
    // For the tests that run effects: `// @vitest-environment svelte-client`.
    alias: { 'vitest-environment-svelte-client': fileURLToPath(new URL('./vitest-environment-svelte-client.js', import.meta.url)) },
    // Away from UTC, so that dates built from UTC fields instead of local ones fail the tests.
    env: { TZ: 'Pacific/Auckland' },
    // Tests read the theme colours from app.css; vitest blanks stylesheets otherwise.
    css: { include: [/app\.css/] },
  },
})
