import { afterEach, describe, expect, it, vi } from 'vitest'

/** Answers a media query of `(max-width: Nrem), (max-height: Nrem)` for a screen that size. */
function screenOf(width: number, height: number) {
  vi.stubGlobal('matchMedia', (query: string) => ({
    matches: [...query.matchAll(/max-(width|height): (\d+)rem/g)].some(
      ([, side, rem]) => (side === 'width' ? width : height) <= Number(rem) * 16,
    ),
  }))
}

async function keyOpenOn(width: number, height: number) {
  screenOf(width, height)
  vi.resetModules()
  return (await import('./ui.svelte')).ui.keyOpen
}

describe('the Legend, before it was ever folded or opened', () => {
  afterEach(() => vi.unstubAllGlobals())

  it('starts open on a desktop screen', async () => {
    expect(await keyOpenOn(1280, 800)).toBe(true)
  })

  it('starts folded on a phone held upright, and held sideways', async () => {
    expect(await keyOpenOn(390, 844)).toBe(false)
    expect(await keyOpenOn(844, 390)).toBe(false)
  })
})
