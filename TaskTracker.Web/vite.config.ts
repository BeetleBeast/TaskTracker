import { svelte } from '@sveltejs/vite-plugin-svelte'
import { fileURLToPath } from 'node:url'
import { defineConfig } from 'vitest/config'

// https://vite.dev/config/
export default defineConfig({
  plugins: [svelte()],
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
