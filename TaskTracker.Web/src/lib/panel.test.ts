import { describe, expect, it } from 'vitest'
import { keptOnScreen } from './panel'

describe('keptOnScreen', () => {
  it('moves a panel up only as far as it sticks out at the bottom', () => {
    expect(keptOnScreen(403, 78, 560)).toBe(403)
    expect(keptOnScreen(403, 300, 560)).toBe(252)
  })

  it('stops at the top of the screen', () => {
    expect(keptOnScreen(403, 600, 560)).toBe(8)
  })
})
