import { svelte } from '@sveltejs/vite-plugin-svelte'
import { fileURLToPath } from 'node:url'
import { defineConfig } from 'vitest/config'

// https://vite.dev/config/
export default defineConfig({
  plugins: [svelte()],
  resolve: process.env.VITEST ? { conditions: ['browser'] } : undefined,
  server: {
    port: 5173,
    proxy: { '/api': 'http://localhost:5167' },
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
