import { describe, expect, it } from 'vitest'
import {
  area,
  cellsIn,
  contains,
  inflate,
  intersect,
  overlaps,
  subtract,
  subtractAll,
  union,
  type Rect,
} from './geometry'

const rect = (x: number, y: number, w: number, h: number): Rect => ({ x, y, w, h })

function expectDisjoint(pieces: Rect[]) {
  pieces.forEach((p, i) => {
    for (const other of pieces.slice(i + 1)) expect(overlaps(p, other)).toBe(false)
  })
}

const totalArea = (pieces: Rect[]) => pieces.reduce((sum, p) => sum + area(p), 0)

describe('intersect', () => {
  it('of touching edges is null', () => {
    expect(intersect(rect(0, 0, 10, 10), rect(10, 0, 10, 10))).toBeNull()
    expect(intersect(rect(0, 0, 10, 10), rect(0, 10, 10, 10))).toBeNull()
    expect(intersect(rect(0, 0, 10, 10), rect(10, 10, 10, 10))).toBeNull()
  })

  it('of disjoint rectangles is null', () => {
    expect(intersect(rect(0, 0, 10, 10), rect(20, 30, 5, 5))).toBeNull()
  })

  it('returns the shared rectangle', () => {
    expect(intersect(rect(0, 0, 10, 10), rect(6, 4, 10, 10))).toEqual(rect(6, 4, 4, 6))
    expect(intersect(rect(6, 4, 10, 10), rect(0, 0, 10, 10))).toEqual(rect(6, 4, 4, 6))
  })

  it('treats edges that differ only by rounding as touching', () => {
    // 0.1 + 0.2 is just over 0.3.
    expect(intersect(rect(0.1, 0, 0.2, 10), rect(0.3, 0, 10, 10))).toBeNull()
  })
})

describe('overlaps', () => {
  it('is true only for a shared area', () => {
    expect(overlaps(rect(0, 0, 10, 10), rect(9, 9, 10, 10))).toBe(true)
    expect(overlaps(rect(0, 0, 10, 10), rect(10, 0, 10, 10))).toBe(false)
    expect(overlaps(rect(0, 0, 10, 10), rect(20, 0, 10, 10))).toBe(false)
  })
})

describe('subtract', () => {
  const a = rect(0, 0, 10, 10)

  it('returns [a] when disjoint or touching', () => {
    expect(subtract(a, rect(20, 20, 5, 5))).toEqual([a])
    expect(subtract(a, rect(10, 0, 5, 10))).toEqual([a])
  })

  it('returns [] when covered', () => {
    expect(subtract(a, a)).toEqual([])
    expect(subtract(a, rect(-1, -1, 20, 20))).toEqual([])
  })

  it('returns four pieces when b is strictly inside a', () => {
    const b = rect(2, 3, 4, 5)
    const pieces = subtract(a, b)
    expect(pieces).toHaveLength(4)
    expect(totalArea(pieces)).toBeCloseTo(area(a) - area(b))
    expectDisjoint(pieces)
    for (const p of pieces) {
      expect(contains(a, p)).toBe(true)
      expect(overlaps(p, b)).toBe(false)
    }
  })

  it('returns only the pieces that have area when b covers one side', () => {
    expect(subtract(a, rect(5, -1, 10, 12))).toEqual([rect(0, 0, 5, 10)])
  })

  it('leaves no sliver from rounding', () => {
    expect(subtract(rect(0, 0, 0.3, 1), rect(0, 0, 0.1 + 0.2, 1))).toEqual([])
    expect(subtract(rect(0, 0, 0.1 + 0.2, 1), rect(0, 0, 0.3, 1))).toEqual([])
  })
})

describe('subtractAll', () => {
  const a = rect(0, 0, 30, 10)

  it('removes several rectangles', () => {
    const others = [rect(0, 0, 10, 10), rect(20, 0, 10, 10), rect(12, 2, 4, 4)]
    const pieces = subtractAll(a, others)
    expect(totalArea(pieces)).toBeCloseTo(100 - 16)
    expectDisjoint(pieces)
    for (const p of pieces) for (const other of others) expect(overlaps(p, other)).toBe(false)
  })

  it('counts area covered twice only once', () => {
    const pieces = subtractAll(a, [rect(0, 0, 20, 10), rect(10, 0, 10, 10)])
    expect(pieces).toEqual([rect(20, 0, 10, 10)])
  })

  it('returns [a] with nothing to remove, as a copy', () => {
    const pieces = subtractAll(a, [])
    expect(pieces).toEqual([a])
    expect(pieces[0]).not.toBe(a)
    expect(subtractAll(a, [rect(100, 0, 5, 5)])[0]).not.toBe(a)
  })

  it('returns nothing for a rectangle with no area', () => {
    expect(subtractAll(rect(0, 0, 0, 10), [])).toEqual([])
  })

  it('keeps the largest free block whole', () => {
    const pieces = subtractAll(rect(0, 0, 400, 80), [rect(300, 40, 200, 100)])
    expect(pieces).toEqual([rect(0, 0, 300, 80), rect(300, 0, 100, 40)])
  })

  it('keeps whole the block that holds the most cells, before any larger one', () => {
    // The top strip is larger than the block on the left, but too low for a cell.
    const hole = rect(100, 40, 900, 60)
    expect(subtractAll(rect(0, 0, 1000, 100), [hole], { w: 100, h: 50 })[0]).toEqual(rect(0, 0, 100, 100))
    expect(subtractAll(rect(0, 0, 1000, 100), [hole])[0]).toEqual(rect(0, 0, 1000, 40))
  })

  it('does not depend on the order of the rectangles removed', () => {
    const others = [rect(5, 0, 5, 3), rect(12, 4, 4, 6), rect(22, 2, 3, 3)]
    expect(subtractAll(a, [...others].reverse())).toEqual(subtractAll(a, others))
  })
})

describe('cellsIn', () => {
  const cell = { w: 10, h: 5 }

  it('counts the whole cells that fit', () => {
    expect(cellsIn(rect(3, 3, 25, 14), cell)).toBe(4)
    expect(cellsIn(rect(0, 0, 10, 5), cell)).toBe(1)
    expect(cellsIn(rect(0, 0, 9.9, 50), cell)).toBe(0)
    expect(cellsIn(rect(0, 0, 50, 4.9), cell)).toBe(0)
  })

  it('allows for rounding', () => {
    // 0.7 - 0.4 is just under 0.3.
    expect(cellsIn(rect(0, 0, 0.7 - 0.4, 1), { w: 0.3, h: 1 })).toBe(1)
  })
})

describe('contains', () => {
  const outer = rect(0, 0, 10, 10)

  it('is true for an inner rectangle, including one on the edges', () => {
    expect(contains(outer, rect(2, 2, 3, 3))).toBe(true)
    expect(contains(outer, outer)).toBe(true)
  })

  it('is false for a rectangle that sticks out on any side', () => {
    expect(contains(outer, rect(-1, 2, 3, 3))).toBe(false)
    expect(contains(outer, rect(2, -1, 3, 3))).toBe(false)
    expect(contains(outer, rect(8, 2, 3, 3))).toBe(false)
    expect(contains(outer, rect(2, 8, 3, 3))).toBe(false)
  })

  it('allows for rounding', () => {
    expect(contains(rect(0, 0, 0.3, 1), rect(0.1, 0, 0.2, 1))).toBe(true)
  })
})

describe('area', () => {
  it('is width times height', () => {
    expect(area(rect(5, 5, 4, 2.5))).toBe(10)
  })
})

describe('inflate', () => {
  it('grows every side by d', () => {
    expect(inflate(rect(10, 10, 4, 6), 2)).toEqual(rect(8, 8, 8, 10))
  })

  it('shrinks with a negative d', () => {
    expect(inflate(rect(10, 10, 4, 6), -1)).toEqual(rect(11, 11, 2, 4))
  })
})

describe('union', () => {
  it('is the bounding box of two rectangles', () => {
    expect(union([rect(0, 5, 10, 10), rect(20, -5, 5, 5)])).toEqual(rect(0, -5, 25, 20))
  })

  it('of one rectangle is that rectangle', () => {
    expect(union([rect(1, 2, 3, 4)])).toEqual(rect(1, 2, 3, 4))
  })

  it('throws on an empty list', () => {
    expect(() => union([])).toThrow()
  })
})
