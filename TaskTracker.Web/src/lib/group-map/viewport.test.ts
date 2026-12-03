import { describe, expect, it } from 'vitest'
import type { Rect } from './geometry'
import {
  MAX_SCALE,
  MIN_SCALE,
  countableGroupIds,
  fitRects,
  lodFor,
  pan,
  screenToWorld,
  visibleGroupIds,
  visibleWorldRect,
  worldToScreen,
  zoomAt,
  type Size,
  type Viewport,
} from './viewport'

const size: Size = { w: 800, h: 600 }
const view: Viewport = { cx: 100, cy: -50, scale: 0.5 }

const expectPoint = (actual: { x: number; y: number }, x: number, y: number) => {
  expect(actual.x).toBeCloseTo(x, 6)
  expect(actual.y).toBeCloseTo(y, 6)
}

const expectFinite = (v: Viewport) => expect([v.cx, v.cy, v.scale].every(Number.isFinite)).toBe(true)

describe('worldToScreen and screenToWorld', () => {
  it('puts the viewport centre at the middle of the screen', () => {
    expectPoint(worldToScreen(view, size, { x: 100, y: -50 }), 400, 300)
    expectPoint(worldToScreen(view, size, { x: 300, y: 50 }), 500, 350)
  })

  it('screenToWorld inverts worldToScreen', () => {
    for (const p of [
      { x: 0, y: 0 },
      { x: -1234.5, y: 987.25 },
    ])
      expectPoint(screenToWorld(view, size, worldToScreen(view, size, p)), p.x, p.y)
  })
})

describe('pan', () => {
  it('moves the content with the drag', () => {
    const moved = pan(view, 40, -10)
    expectPoint(worldToScreen(moved, size, { x: 100, y: -50 }), 440, 290)
    expect(moved.scale).toBe(view.scale)
  })
})

describe('zoomAt', () => {
  it('zoomAt keeps the point under the cursor', () => {
    const cursor = { x: 650, y: 120 }
    const under = screenToWorld(view, size, cursor)
    for (const factor of [1.5, 0.25]) {
      const zoomed = zoomAt(view, size, cursor, factor)
      expect(zoomed.scale).toBeCloseTo(view.scale * factor, 6)
      expectPoint(worldToScreen(zoomed, size, under), cursor.x, cursor.y)
    }
  })

  it('zoomAt clamps at MIN_SCALE and MAX_SCALE', () => {
    const cursor = { x: 10, y: 590 }
    const under = screenToWorld(view, size, cursor)
    const near = zoomAt(view, size, cursor, 1e9)
    const far = zoomAt(view, size, cursor, 1e-9)
    expect(near.scale).toBe(MAX_SCALE)
    expect(far.scale).toBe(MIN_SCALE)
    expectPoint(worldToScreen(near, size, under), cursor.x, cursor.y)
    expectPoint(worldToScreen(far, size, under), cursor.x, cursor.y)
  })
})

describe('fitRects', () => {
  const rects: Rect[] = [
    { x: -500, y: 0, w: 200, h: 100 },
    { x: 900, y: 700, w: 300, h: 400 },
  ]

  it('fitRects with an empty list is finite', () => {
    expect(fitRects([], size, 20)).toEqual({ cx: 0, cy: 0, scale: 1 })
  })

  it('fitRects with a zero-size window is finite', () => {
    for (const empty of [
      { w: 0, h: 600 },
      { w: 800, h: 0 },
      { w: 0, h: 0 },
    ])
      expect(fitRects(rects, empty, 20)).toEqual({ cx: 0, cy: 0, scale: 1 })
  })

  it('stays finite when the padding leaves no room or the rectangles have no area', () => {
    expectFinite(fitRects(rects, { w: 30, h: 30 }, 20))
    expectFinite(fitRects([{ x: 5, y: 5, w: 0, h: 0 }], { w: 40, h: 40 }, 20))
  })

  it('fitRects shows every rectangle inside the window', () => {
    const padding = 20
    const fitted = fitRects(rects, size, padding)
    for (const r of rects)
      for (const corner of [
        { x: r.x, y: r.y },
        { x: r.x + r.w, y: r.y + r.h },
      ]) {
        const p = worldToScreen(fitted, size, corner)
        expect(p.x).toBeGreaterThanOrEqual(padding - 1e-6)
        expect(p.x).toBeLessThanOrEqual(size.w - padding + 1e-6)
        expect(p.y).toBeGreaterThanOrEqual(padding - 1e-6)
        expect(p.y).toBeLessThanOrEqual(size.h - padding + 1e-6)
      }
  })

  it('does not zoom past the limits', () => {
    expect(fitRects([{ x: 0, y: 0, w: 1, h: 1 }], size, 20).scale).toBe(MAX_SCALE)
    expect(fitRects([{ x: 0, y: 0, w: 1e7, h: 1e7 }], size, 20).scale).toBe(MIN_SCALE)
  })
})

describe('lodFor', () => {
  it('lodFor at 0.14, 0.15, 0.39, 0.4, 0.79, 0.8', () => {
    expect([0.14, 0.15, 0.39, 0.4, 0.79, 0.8].map(lodFor)).toEqual([
      'dot',
      'chip',
      'chip',
      'compact',
      'compact',
      'full',
    ])
  })
})

describe('visible area', () => {
  it('visibleWorldRect covers the window in world units', () => {
    expect(visibleWorldRect(view, size)).toEqual({ x: -700, y: -650, w: 1600, h: 1200 })
  })

  it('visibleGroupIds lists only intersecting rectangles', () => {
    const rects = new Map<number, Rect>([
      [-1, { x: -800, y: 0, w: 200, h: 100 }], // reaches in from the left
      [1, { x: 0, y: 0, w: 100, h: 100 }],
      [2, { x: 900, y: 0, w: 100, h: 100 }], // only touches the right edge
      [3, { x: 0, y: 2000, w: 100, h: 100 }],
      [4, { x: -2000, y: -2000, w: 4000, h: 4000 }], // contains the whole window
    ])
    expect(visibleGroupIds(view, size, rects)).toEqual([-1, 1, 4])
    expect(visibleGroupIds(view, { w: 0, h: 0 }, rects)).toEqual([])
  })
})

describe('countableGroupIds', () => {
  const rects = new Map<number, Rect>([
    [1, { x: 0, y: 0, w: 400, h: 300 }],
    [2, { x: 0, y: 0, w: 800, h: 100 }],
    [3, { x: 0, y: 0, w: 100, h: 500 }],
  ])

  it('keeps the groups at least 40 pixels wide or tall on screen', () => {
    expect(countableGroupIds([1, 2, 3], rects, 1)).toEqual([1, 2, 3])
    expect(countableGroupIds([1, 2, 3], rects, 0.08)).toEqual([2, 3])
    expect(countableGroupIds([1, 2, 3], rects, 0.05)).toEqual([2])
    expect(countableGroupIds([1, 2, 3], rects, 0.02)).toEqual([])
    expect(countableGroupIds([7], rects, 1)).toEqual([])
  })
})
