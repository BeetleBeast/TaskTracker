import { describe, expect, it } from 'vitest'
import { keptOnScreen, leftFor } from './panel'

describe('keptOnScreen', () => {
  it('moves a panel up only as far as it sticks out at the bottom', () => {
    expect(keptOnScreen(403, 78, 560)).toBe(403)
    expect(keptOnScreen(403, 300, 560)).toBe(252)
  })

  it('stops at the top of the screen', () => {
    expect(keptOnScreen(403, 600, 560)).toBe(8)
  })
})

describe('leftFor', () => {
  const button = (left: number) => ({ left, right: left + 32 })

  it('starts at the left of its button where there is room', () => {
    expect(leftFor(button(100), 192, 1280)).toBe(100)
  })

  it('ends at the right of its button near the right edge, so neighbouring menus do not coincide', () => {
    expect(leftFor(button(1140), 192, 1280)).toBe(980)
    expect(leftFor(button(1212), 192, 1280)).toBe(1052)
  })

  it('stays on screen', () => {
    expect(leftFor(button(20), 320, 330)).toBe(8)
    expect(leftFor(button(300), 320, 360)).toBe(12)
    expect(leftFor({ left: 1250, right: 1290 }, 192, 1280)).toBe(1080)
  })
})
