import { contains, overlaps, union, type Rect } from './geometry'

/** The world point at the centre of the screen, and screen pixels per world unit. */
export type Viewport = { cx: number; cy: number; scale: number }
/** A window's size in screen pixels. */
export type Size = { w: number; h: number }
type Point = { x: number; y: number }

export const MIN_SCALE = 0.02
export const MAX_SCALE = 2

/** How much is drawn: each group as a box with its counts, or cards of one of three sizes. */
export type Lod = 'overview' | 'chip' | 'compact' | 'full'

/** Below this zoom the cards give way to the overview. */
export const OVERVIEW_SCALE = 0.3

export function lodFor(scale: number): Lod {
  if (scale < OVERVIEW_SCALE) return 'overview'
  if (scale < 0.4) return 'chip'
  if (scale < 0.8) return 'compact'
  return 'full'
}

const clampScale = (scale: number, min = MIN_SCALE) => Math.min(MAX_SCALE, Math.max(min, scale))

/** Screen points are measured from the window's top left corner. */
export function worldToScreen(v: Viewport, size: Size, p: Point): Point {
  return { x: (p.x - v.cx) * v.scale + size.w / 2, y: (p.y - v.cy) * v.scale + size.h / 2 }
}

export function screenToWorld(v: Viewport, size: Size, p: Point): Point {
  return { x: (p.x - size.w / 2) / v.scale + v.cx, y: (p.y - size.h / 2) / v.scale + v.cy }
}

/** Moves the content by a drag of this many screen pixels, so it follows the pointer. */
export function pan(v: Viewport, dxScreen: number, dyScreen: number): Viewport {
  return { cx: v.cx - dxScreen / v.scale, cy: v.cy - dyScreen / v.scale, scale: v.scale }
}

/**
 * Multiplies the scale by `factor`, within the limits, keeping the world point at `screenPoint` there.
 * `min` is how far out this may zoom; a view already past it stays where it is rather than jump in.
 */
export function zoomAt(v: Viewport, size: Size, screenPoint: Point, factor: number, min = MIN_SCALE): Viewport {
  const scale = clampScale(v.scale * factor, Math.min(min, v.scale))
  const under = screenToWorld(v, size, screenPoint)
  return {
    cx: under.x - (screenPoint.x - size.w / 2) / scale,
    cy: under.y - (screenPoint.y - size.h / 2) / scale,
    scale,
  }
}

/**
 * Centres all the rectangles, as large as fits with `padding` screen pixels on every side. The scale
 * stays within the limits, so rectangles too large for MIN_SCALE reach past the window.
 */
export function fitRects(rects: Rect[], size: Size, padding: number): Viewport {
  if (rects.length === 0 || !(size.w > 0 && size.h > 0)) return { cx: 0, cy: 0, scale: 1 }

  let left = Infinity
  let top = Infinity
  let right = -Infinity
  let bottom = -Infinity
  for (const r of rects) {
    left = Math.min(left, r.x)
    top = Math.min(top, r.y)
    right = Math.max(right, r.x + r.w)
    bottom = Math.max(bottom, r.y + r.h)
  }

  // At least a pixel to fit into, so empty bounds give Infinity (clamped below) and never 0 / 0.
  const room = (length: number) => Math.max(1, length - 2 * padding)
  const scale = clampScale(Math.min(room(size.w) / (right - left), room(size.h) / (bottom - top)))
  return { cx: (left + right) / 2, cy: (top + bottom) / 2, scale }
}

/** The part of the world the window shows. */
export function visibleWorldRect(v: Viewport, size: Size): Rect {
  const { x, y } = screenToWorld(v, size, { x: 0, y: 0 })
  return { x, y, w: size.w / v.scale, h: size.h / v.scale }
}

/** The ids of the rectangles that reach into the window, NO_GROUP included. */
export function visibleGroupIds(v: Viewport, size: Size, rects: ReadonlyMap<number, Rect>): number[] {
  const visible = visibleWorldRect(v, size)
  return [...rects].filter(([, rect]) => overlaps(visible, rect)).map(([id]) => id)
}

/** Whether every rectangle is wholly on the screen. */
export function showsAll(v: Viewport, size: Size, rects: ReadonlyMap<number, Rect>): boolean {
  if (rects.size === 0 || !(size.w > 0 && size.h > 0)) return false
  return contains(visibleWorldRect(v, size), union([...rects.values()]))
}
