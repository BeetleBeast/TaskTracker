import { union, type Rect } from './geometry'
import { MIN_SCALE, fitRects, pan, zoomAt, type Size, type Viewport } from './viewport'

type Rects = ReadonlyMap<number, Rect>

// How the map's camera answers pointers, the wheel, keys and the minimap.

type Point = { x: number; y: number }

/** Screen pixels left free around what the camera fits: room for the names above the top groups, clear of the buttons. */
export const FIT_PADDING = 72

/** Below this width the map is on a phone, and its margin shrinks. */
const PHONE_WIDTH = 600

/** The margin around the whole map when it fits the window: FIT_PADDING, but 6% of the width on a phone, where 72px a
 * side would take a third of the screen and open the map far out. */
export function fitPadding(size: Size): number {
  return size.w < PHONE_WIDTH ? Math.round(size.w * 0.06) : FIT_PADDING
}
/** How long a flight to a rectangle takes. */
export const FLIGHT_MS = 220
/** How long the overview and the card sizes take to fade into each other. */
export const FADE_MS = 120
/** The zoom at which cards show their titles: where a click in the overview lands at the least. */
export const CARD_ZOOM = 0.4

const KEY_PAN = 80
const KEY_ZOOM = 1.25

// The glide after a pan. Speeds are in screen pixels per millisecond.
/** Only the pointer's last moments say how fast it was going. */
const SPEED_WINDOW_MS = 100
/** A pointer that moved no more for this long was resting when it was let go. */
const RESTED_MS = 60
const GLIDE_FROM = 0.15
const GLIDE_UNTIL = 0.02
const GLIDE_MOST = 4
/** How quickly the glide slows: it covers its starting speed times this. */
const GLIDE_FADE_MS = 250

const middle = (a: Point, b: Point): Point => ({ x: (a.x + b.x) / 2, y: (a.y + b.y) / 2 })
const distance = (a: Point, b: Point) => Math.hypot(a.x - b.x, a.y - b.y)

/**
 * The view after the pointers that are down moved from `before` to `after` (screen points, in the same
 * order). One pointer drags the content; two also zoom it, so that what was between them stays there.
 * Pointers past the second are ignored. `rects` is the layout, which limits a pinch outwards.
 */
export function gesture(v: Viewport, size: Size, before: Point[], after: Point[], rects: Rects = new Map()): Viewport {
  if (before.length === 0 || after.length === 0) return v
  if (before.length === 1 || after.length === 1) return pan(v, after[0].x - before[0].x, after[0].y - before[0].y)

  const from = middle(before[0], before[1])
  const to = middle(after[0], after[1])
  const apart = distance(before[0], before[1])
  const factor = apart > 0 ? distance(after[0], after[1]) / apart : 1
  return pan(zoomView(v, size, from, factor, rects), to.x - from.x, to.y - from.y)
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

/**
 * How far out the map zooms: until all the rectangles fit, with the margin. A small map never keeps
 * the view closer than full size.
 */
export function minScaleFor(rects: Rects, size: Size): number {
  if (rects.size === 0 || !(size.w > 0 && size.h > 0)) return MIN_SCALE
  return Math.min(1, fitRects([...rects.values()], size, fitPadding(size)).scale)
}

/**
 * Zooms the map by `factor` about `screenPoint`. Zooming out ends where all the rectangles fit, and on
 * them: each step goes part of the way from the pointer's view to the centred one.
 */
export function zoomView(v: Viewport, size: Size, screenPoint: Point, factor: number, rects: Rects): Viewport {
  const min = minScaleFor(rects, size)
  const next = zoomAt(v, size, screenPoint, factor, min)
  if (next.scale >= v.scale || rects.size === 0) return next
  // How much of the zooming left to do this step does, counted in equal factors.
  const part = Math.log(v.scale / next.scale) / Math.log(v.scale / min)
  const all = union([...rects.values()])
  const towards = (from: number, to: number) => from + (to - from) * part
  return { cx: towards(next.cx, all.x + all.w / 2), cy: towards(next.cy, all.y + all.h / 2), scale: next.scale }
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
      return zoomView(v, size, centre, 1 / KEY_ZOOM, rects)
    case '0':
      return rects.size > 0 ? fitRects([...rects.values()], size, fitPadding(size)) : null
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

/**
 * Where a click on a box of the overview goes: all of `rect`, or, when it is too large to show card
 * titles that way, the world point `point` at the zoom that does.
 */
export function overviewTarget(rect: Rect, point: Point, size: Size): Viewport {
  const fit = focusRect(rect, size)
  return fit.scale >= CARD_ZOOM ? fit : { cx: point.x, cy: point.y, scale: CARD_ZOOM }
}

/** Where a pointer that is panning was, and when. */
export type PanSample = Point & { t: number }

const STILL = { x: 0, y: 0 }

/** How fast the content was moving when the pointer was let go at `now`; nothing for no glide. */
export function releaseVelocity(samples: readonly PanSample[], now: number): Point {
  const recent = samples.filter((s) => now - s.t <= SPEED_WINDOW_MS)
  if (recent.length < 2) return STILL
  const first = recent[0]
  const last = recent[recent.length - 1]
  const ms = last.t - first.t
  // Two events a millisecond or so apart say nothing about a speed.
  if (now - last.t > RESTED_MS || ms < 8) return STILL
  const x = (last.x - first.x) / ms
  const y = (last.y - first.y) / ms
  const speed = Math.hypot(x, y)
  if (speed < GLIDE_FROM) return STILL
  const cut = Math.min(1, GLIDE_MOST / speed)
  return { x: x * cut, y: y * cut }
}

/** One frame of a glide: how far to move the content, and its speed then; null once it has stopped. */
export function coastStep(velocity: Point, elapsedMs: number): { dx: number; dy: number; velocity: Point | null } {
  const kept = Math.exp(-elapsedMs / GLIDE_FADE_MS)
  const next = { x: velocity.x * kept, y: velocity.y * kept }
  return {
    dx: velocity.x * GLIDE_FADE_MS * (1 - kept),
    dy: velocity.y * GLIDE_FADE_MS * (1 - kept),
    velocity: Math.hypot(next.x, next.y) < GLIDE_UNTIL ? null : next,
  }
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
