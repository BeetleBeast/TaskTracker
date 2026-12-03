import { describe, expect, it } from 'vitest'
import { FIT_PADDING, flightAt, focusRect, gesture, keyViewport, minimapBounds, minimapPoint, wheelFactor } from './camera'
import { contains } from './geometry'
import { MAX_SCALE, MIN_SCALE, fitRects, screenToWorld, visibleWorldRect, worldToScreen } from './viewport'

const size = { w: 800, h: 600 }
const view = { cx: 100, cy: 50, scale: 0.5 }

describe('gesture', () => {
  it('moves the content with one pointer', () => {
    const next = gesture(view, size, [{ x: 10, y: 10 }], [{ x: 40, y: 30 }])
    expect(worldToScreen(next, size, screenToWorld(view, size, { x: 10, y: 10 }))).toEqual({ x: 40, y: 30 })
    expect(next.scale).toBe(view.scale)
  })

  it('zooms and pans with two pointers, keeping the point between them there', () => {
    const before = [{ x: 300, y: 300 }, { x: 400, y: 300 }]
    const after = [{ x: 300, y: 320 }, { x: 500, y: 320 }]
    const next = gesture(view, size, before, after)
    expect(next.scale).toBeCloseTo(1)
    const middle = worldToScreen(next, size, screenToWorld(view, size, { x: 350, y: 300 }))
    expect(middle.x).toBeCloseTo(400)
    expect(middle.y).toBeCloseTo(320)
  })

  it('stays finite when the two pointers start on one spot', () => {
    const next = gesture(view, size, [{ x: 5, y: 5 }, { x: 5, y: 5 }], [{ x: 0, y: 0 }, { x: 10, y: 10 }])
    expect(next).toEqual(view)
  })

  it('ignores a third pointer and no pointers', () => {
    const two = [{ x: 0, y: 0 }, { x: 10, y: 0 }]
    expect(gesture(view, size, [...two, { x: 1, y: 1 }], [...two, { x: 90, y: 90 }])).toEqual(view)
    expect(gesture(view, size, [], [])).toBe(view)
  })
})

describe('wheelFactor', () => {
  it('zooms in when scrolling up and out when scrolling down', () => {
    expect(wheelFactor(-100, 0, false)).toBeGreaterThan(1)
    expect(wheelFactor(100, 0, false)).toBeLessThan(1)
    expect(wheelFactor(100, 0, false) * wheelFactor(-100, 0, false)).toBeCloseTo(1)
  })

  it('counts lines and pages as more than pixels', () => {
    expect(wheelFactor(3, 1, false)).toBeCloseTo(wheelFactor(48, 0, false))
    expect(wheelFactor(1, 2, false)).toBeLessThan(wheelFactor(1, 1, false))
  })

  it('limits one step, also for a mouse wheel with Ctrl', () => {
    expect(wheelFactor(100000, 0, false)).toBeGreaterThan(0.6)
    expect(wheelFactor(-100, 0, true)).toBeLessThan(1.35)
    expect(wheelFactor(-2, 0, true)).toBeGreaterThan(wheelFactor(-2, 0, false))
  })
})

describe('keyViewport', () => {
  const rects = new Map([[1, { x: 0, y: 0, w: 400, h: 300 }]])
  const press = (key: string) => keyViewport(view, size, key, rects)

  it('moves the camera the way the arrow points', () => {
    expect(press('ArrowLeft')!.cx).toBeLessThan(view.cx)
    expect(press('ArrowRight')!.cx).toBeGreaterThan(view.cx)
    expect(press('ArrowUp')!.cy).toBeLessThan(view.cy)
    expect(press('ArrowDown')!.cy).toBeGreaterThan(view.cy)
  })

  it('zooms about the middle with plus and minus', () => {
    for (const key of ['+', '=']) expect(press(key)!.scale).toBeGreaterThan(view.scale)
    expect(press('-')!).toMatchObject({ cx: view.cx, cy: view.cy })
    expect(press('-')!.scale).toBeLessThan(view.scale)
  })

  it('fits everything with 0 and leaves other keys alone', () => {
    expect(press('0')).toEqual(fitRects([...rects.values()], size, FIT_PADDING))
    expect(press('a')).toBeNull()
    expect(press('Tab')).toBeNull()
    expect(keyViewport(view, size, '0', new Map())).toBeNull()
  })

  it('stays within the zoom limits', () => {
    expect(keyViewport({ ...view, scale: MAX_SCALE }, size, '+', rects)!.scale).toBe(MAX_SCALE)
    expect(keyViewport({ ...view, scale: MIN_SCALE }, size, '-', rects)!.scale).toBe(MIN_SCALE)
  })
})

describe('flightAt', () => {
  const to = { cx: 900, cy: -50, scale: 2 }

  it('starts and ends exactly on the two views', () => {
    expect(flightAt(view, to, 0)).toEqual(view)
    expect(flightAt(view, to, 1)).toEqual(to)
    expect(flightAt(view, to, 7)).toEqual(to)
    expect(flightAt(view, to, -0.1)).toEqual(view)
  })

  it('eases out', () => {
    const half = flightAt(view, to, 0.5)
    expect(half.cx).toBeGreaterThan((view.cx + to.cx) / 2)
    expect(half.scale).toBeGreaterThan(view.scale)
    expect(half.scale).toBeLessThan(to.scale)
  })
})

describe('focusRect', () => {
  it('centres a rectangle and shows all of it', () => {
    const rect = { x: 1000, y: 500, w: 2000, h: 600 }
    const v = focusRect(rect, size)
    expect(v).toMatchObject({ cx: 2000, cy: 800 })
    expect(contains(visibleWorldRect(v, size), rect)).toBe(true)
  })

  it('does not zoom a small rectangle past full size', () => {
    expect(focusRect({ x: 0, y: 0, w: 100, h: 50 }, size).scale).toBe(1)
  })
})

describe('minimap', () => {
  const box = { w: 180, h: 120 }
  const rects = [
    { x: 0, y: 0, w: 100, h: 1000 },
    { x: 500, y: 200, w: 100, h: 100 },
  ]

  it('covers every rectangle in the shape of the box', () => {
    const bounds = minimapBounds(rects, box)
    for (const rect of rects) expect(contains(bounds, rect)).toBe(true)
    expect(bounds.w / bounds.h).toBeCloseTo(1.5)
  })

  it('turns a point in the box into a world point', () => {
    const bounds = { x: -100, y: 50, w: 360, h: 240 }
    expect(minimapPoint(bounds, box, { x: 0, y: 0 })).toEqual({ x: -100, y: 50 })
    expect(minimapPoint(bounds, box, { x: 90, y: 60 })).toEqual({ x: 80, y: 170 })
  })

  it('stays finite without rectangles', () => {
    expect(minimapBounds([], box)).toEqual({ x: 0, y: 0, w: 180, h: 120 })
  })
})
