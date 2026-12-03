import { union, type Rect } from './geometry'
import { fitRects, pan, zoomAt, type Size, type Viewport } from './viewport'

// How the map's camera answers pointers, the wheel, keys and the minimap.

type Point = { x: number; y: number }

/** Screen pixels left free around what the camera fits: room for the names above the top groups, clear of the buttons. */
export const FIT_PADDING = 72
/** How long a flight to a rectangle takes. */
export const FLIGHT_MS = 220

const KEY_PAN = 80
const KEY_ZOOM = 1.25

const middle = (a: Point, b: Point): Point => ({ x: (a.x + b.x) / 2, y: (a.y + b.y) / 2 })
const distance = (a: Point, b: Point) => Math.hypot(a.x - b.x, a.y - b.y)

/**
 * The view after the pointers that are down moved from `before` to `after` (screen points, in the same
 * order). One pointer drags the content; two also zoom it, so that what was between them stays there.
 * Pointers past the second are ignored.
 */
export function gesture(v: Viewport, size: Size, before: Point[], after: Point[]): Viewport {
  if (before.length === 0 || after.length === 0) return v
  if (before.length === 1 || after.length === 1) return pan(v, after[0].x - before[0].x, after[0].y - before[0].y)

  const from = middle(before[0], before[1])
  const to = middle(after[0], after[1])
  const apart = distance(before[0], before[1])
  const factor = apart > 0 ? distance(after[0], after[1]) / apart : 1
  return pan(zoomAt(v, size, from, factor), to.x - from.x, to.y - from.y)
}

/**
 * What one wheel event multiplies the scale by. `mode` is the event's deltaMode (pixels, lines or
 * pages). `pinch` is a wheel event with Ctrl, which is how a trackpad pinch arrives: its steps are small.
 */
export function wheelFactor(deltaY: number, mode: number, pinch: boolean): number {
  const pixels = deltaY * (mode === 1 ? 16 : mode === 2 ? 400 : 1)
  // A Ctrl + mouse wheel notch would otherwise jump as far as a very large pinch.
  const limit = pinch ? 25 : 240
  const step = Math.min(limit, Math.max(-limit, pixels))
  return Math.exp(-step * (pinch ? 0.01 : 0.0015))
}

/** The view after a key on the map, or null for a key the map leaves alone. */
export function keyViewport(v: Viewport, size: Size, key: string, rects: ReadonlyMap<number, Rect>): Viewport | null {
  const centre = { x: size.w / 2, y: size.h / 2 }
  switch (key) {
    // pan() moves the content, so the camera goes the other way.
    case 'ArrowLeft':
      return pan(v, KEY_PAN, 0)
    case 'ArrowRight':
      return pan(v, -KEY_PAN, 0)
    case 'ArrowUp':
      return pan(v, 0, KEY_PAN)
    case 'ArrowDown':
      return pan(v, 0, -KEY_PAN)
    case '+':
    case '=':
      return zoomAt(v, size, centre, KEY_ZOOM)
    case '-':
    case '_':
      return zoomAt(v, size, centre, 1 / KEY_ZOOM)
    case '0':
      return rects.size > 0 ? fitRects([...rects.values()], size, FIT_PADDING) : null
    default:
      return null
  }
}

/** The view `t` of the way through a flight (0 to 1): fast at first, then slowing. */
export function flightAt(from: Viewport, to: Viewport, t: number): Viewport {
  if (t <= 0) return from
  if (t >= 1) return to
  const eased = 1 - (1 - t) ** 3
  const between = (a: number, b: number) => a + (b - a) * eased
  // Zoom is felt as a ratio, so the scale moves by equal factors.
  return { cx: between(from.cx, to.cx), cy: between(from.cy, to.cy), scale: from.scale * (to.scale / from.scale) ** eased }
}

/** Where the camera flies to for one rectangle: all of it, but no closer than full size. */
export function focusRect(rect: Rect, size: Size): Viewport {
  const v = fitRects([rect], size, FIT_PADDING)
  return { ...v, scale: Math.min(1, v.scale) }
}

/** The part of the world a minimap of size `box` shows: all the rectangles, in the box's shape. */
export function minimapBounds(rects: Rect[], box: Size): Rect {
  if (rects.length === 0) return { x: 0, y: 0, ...box }
  const all = union(rects)
  const aspect = box.w / box.h
  // A little room, so that outlines at the edge are not cut off.
  const w = Math.max(all.w, all.h * aspect) * 1.05
  const h = w / aspect
  return { x: all.x + (all.w - w) / 2, y: all.y + (all.h - h) / 2, w, h }
}

/** The world point under a point of the minimap, measured from its top left corner. */
export function minimapPoint(bounds: Rect, box: Size, p: Point): Point {
  return { x: bounds.x + (p.x / box.w) * bounds.w, y: bounds.y + (p.y / box.h) * bounds.h }
}
