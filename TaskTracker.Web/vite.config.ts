import { svelte } from '@sveltejs/vite-plugin-svelte'
import { defineConfig } from 'vitest/config'

// https://vite.dev/config/
export default defineConfig({
  plugins: [svelte()],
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
    // Away from UTC, so that dates built from UTC fields instead of local ones fail the tests.
    env: { TZ: 'Pacific/Auckland' },
    // Tests read the theme colours from app.css; vitest blanks stylesheets otherwise.
    css: { include: [/app\.css/] },
  },
})
