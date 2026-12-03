/**
 * A vitest environment that compiles Svelte as the browser gets it, so tests can run effects (the
 * default node environment compiles for the server, where they never run). It needs no DOM.
 */
export default {
  name: 'svelte-client',
  viteEnvironment: 'client',
  setup: () => ({ teardown() {} }),
}
