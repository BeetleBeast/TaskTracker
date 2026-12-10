import { describe, expect, it } from 'vitest'
import {
  CARD_ZOOM,
  FIT_PADDING,
  coastStep,
  flightAt,
  focusRect,
  gesture,
  keyViewport,
  minScaleFor,
  fitPadding,
  minimapBounds,
  minimapPoint,
  overviewTarget,
  releaseVelocity,
  wheelFactor,
  zoomView,
} from './camera'
import { contains } from './geometry'
import {
  MAX_SCALE,
  MIN_SCALE,
  fitRects,
  screenToWorld,
  showsAll,
  visibleWorldRect,
  worldToScreen,
  zoomAt,
} from './viewport'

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

  it('does not pinch out past the limit', () => {
    const before = [{ x: 200, y: 300 }, { x: 600, y: 300 }]
    const after = [{ x: 390, y: 300 }, { x: 410, y: 300 }]
    const rects = new Map([[1, { x: 0, y: 0, w: 1640, h: 300 }]])
    expect(gesture(view, size, before, after, rects).scale).toBe(minScaleFor(rects, size))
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
    // With no layout there is no limit to run into.
    const out = keyViewport(view, size, '-', new Map())!
    expect(out).toMatchObject({ cx: view.cx, cy: view.cy })
    expect(out.scale).toBeLessThan(view.scale)
  })

  it('fits everything with 0 and leaves other keys alone', () => {
    expect(press('0')).toEqual(fitRects([...rects.values()], size, fitPadding(size)))
    expect(press('a')).toBeNull()
    expect(press('Tab')).toBeNull()
    expect(keyViewport(view, size, '0', new Map())).toBeNull()
  })

  it('stays within the zoom limits', () => {
    expect(keyViewport({ ...view, scale: MAX_SCALE }, size, '+', rects)!.scale).toBe(MAX_SCALE)
    expect(keyViewport({ ...view, scale: MIN_SCALE }, size, '-', new Map())!.scale).toBe(MIN_SCALE)
  })

  it('stops zooming out with minus where all the rectangles fit', () => {
    const wide = new Map([[1, { x: 0, y: 0, w: 4000, h: 300 }]])
    const fit = fitRects([...wide.values()], size, fitPadding(size)).scale
    expect(keyViewport({ ...view, scale: fit * 1.1 }, size, '-', wide)!.scale).toBe(fit)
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

describe('minScaleFor', () => {
  it('is the scale at which every rectangle fits with the margin', () => {
    const rects = new Map([
      [1, { x: 0, y: 0, w: 1000, h: 500 }],
      [2, { x: 3000, y: 0, w: 1000, h: 500 }],
    ])
    expect(minScaleFor(rects, size)).toBe(fitRects([...rects.values()], size, fitPadding(size)).scale)
  })

  it('never keeps a small map closer than full size', () => {
    expect(minScaleFor(new Map([[1, { x: 0, y: 0, w: 100, h: 80 }]]), size)).toBe(1)
  })

  it('is the absolute limit before there is a layout or a window, or for a huge map', () => {
    const huge = new Map([[1, { x: 0, y: 0, w: 1e7, h: 1e7 }]])
    expect(minScaleFor(new Map(), size)).toBe(MIN_SCALE)
    expect(minScaleFor(huge, { w: 0, h: 0 })).toBe(MIN_SCALE)
    expect(minScaleFor(huge, size)).toBe(MIN_SCALE)
  })
})

describe('overviewTarget', () => {
  it('fits the group when its cards then show their titles', () => {
    const rect = { x: 1000, y: 500, w: 800, h: 600 }
    expect(overviewTarget(rect, { x: 1010, y: 510 }, size)).toEqual(focusRect(rect, size))
  })

  it('goes to the clicked place at that zoom when the group is too large to fit', () => {
    const rect = { x: 0, y: 0, w: 8000, h: 6000 }
    expect(overviewTarget(rect, { x: 700, y: 900 }, size)).toEqual({ cx: 700, cy: 900, scale: CARD_ZOOM })
  })
})

describe('releaseVelocity', () => {
  const at = (t: number, x: number, y = 0) => ({ t, x, y })

  it('is how fast the pointer moved over the last tenth of a second, in pixels per millisecond', () => {
    const samples = [at(0, 0), at(900, 100), at(950, 150, 25), at(1000, 200, 50)]
    expect(releaseVelocity(samples, 1000)).toEqual({ x: 1, y: 0.5 })
  })

  it('is nothing when the pointer rested before it was let go', () => {
    expect(releaseVelocity([at(0, 0), at(20, 100)], 200)).toEqual({ x: 0, y: 0 })
  })

  it('is nothing for a slow drag, or one with too little to go by', () => {
    expect(releaseVelocity([at(0, 0), at(50, 3)], 50)).toEqual({ x: 0, y: 0 })
    expect(releaseVelocity([at(0, 0)], 0)).toEqual({ x: 0, y: 0 })
    expect(releaseVelocity([at(0, 0), at(1, 40)], 1)).toEqual({ x: 0, y: 0 })
    expect(releaseVelocity([], 0)).toEqual({ x: 0, y: 0 })
  })

  it('is capped, so that a jerk does not throw the map away', () => {
    const v = releaseVelocity([at(0, 0), at(20, 600, 800)], 20)
    expect(Math.hypot(v.x, v.y)).toBeCloseTo(4)
    expect(v.y / v.x).toBeCloseTo(4 / 3)
  })
})

describe('coastStep', () => {
  it('moves on and slows down', () => {
    const first = coastStep({ x: 1, y: 0 }, 16)
    expect(first.dx).toBeGreaterThan(10)
    expect(first.dx).toBeLessThan(16)
    expect(first.dy).toBe(0)
    expect(first.velocity!.x).toBeLessThan(1)
    expect(coastStep(first.velocity!, 16).dx).toBeLessThan(first.dx)
  })

  it('covers the same ground whatever the frame rate', () => {
    const one = coastStep({ x: 2, y: 0 }, 32)
    const half = coastStep({ x: 2, y: 0 }, 16)
    expect(one.dx).toBeCloseTo(half.dx + coastStep(half.velocity!, 16).dx)
  })

  it('ends when it has nearly stopped', () => {
    expect(coastStep({ x: 0.021, y: 0 }, 16).velocity).toBeNull()
  })
})

describe('zoomView', () => {
  const rects = new Map([
    [1, { x: 0, y: 0, w: 2000, h: 1000 }],
    [2, { x: 3000, y: 1500, w: 1000, h: 500 }],
  ])
  const corner = { x: 780, y: 580 }
  const start = { cx: 3900, cy: 1900, scale: 1 }

  it('ends on all the rectangles, centred, wherever the cursor is', () => {
    let v = start
    for (let i = 0; i < 20; i++) v = zoomView(v, size, corner, 0.8, rects)
    expect(v.scale).toBe(minScaleFor(rects, size))
    expect(v.cx).toBeCloseTo(2000)
    expect(v.cy).toBeCloseTo(1000)
    expect(showsAll(v, size, rects)).toBe(true)
  })

  it('stays close to the cursor while there is far to go', () => {
    const anchored = zoomAt(start, size, corner, 0.95)
    const v = zoomView(start, size, corner, 0.95, rects)
    expect(Math.abs(v.cx - anchored.cx)).toBeLessThan(Math.abs(2000 - anchored.cx) / 20)
  })

  it('zooms in about the cursor, and leaves a view past the limit where it is', () => {
    expect(zoomView(start, size, corner, 1.2, rects)).toEqual(zoomAt(start, size, corner, 1.2))
    const out = { cx: 5, cy: 5, scale: 0.05 }
    expect(zoomView(out, size, corner, 0.5, rects)).toEqual(out)
  })
})

describe('fitPadding', () => {
  it('keeps the full margin on a big window', () => {
    expect(fitPadding({ w: 1400, h: 900 })).toBe(FIT_PADDING)
  })

  it('keeps the full margin on a laptop-sized map, where the top names need the room', () => {
    expect(fitPadding({ w: 1000, h: 700 })).toBe(FIT_PADDING)
    expect(fitPadding({ w: 800, h: 600 })).toBe(FIT_PADDING)
  })

  it('shrinks the margin on a phone, so the map opens closer', () => {
    expect(fitPadding({ w: 390, h: 650 })).toBe(23)
  })
})
