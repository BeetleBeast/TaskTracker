import { overlaps, type Rect } from './geometry'

/** The world point at the centre of the screen, and screen pixels per world unit. */
export type Viewport = { cx: number; cy: number; scale: number }
/** A window's size in screen pixels. */
export type Size = { w: number; h: number }
type Point = { x: number; y: number }

export const MIN_SCALE = 0.02
export const MAX_SCALE = 2

/** How much of a card is drawn. */
export type Lod = 'dot' | 'chip' | 'compact' | 'full'

export function lodFor(scale: number): Lod {
  if (scale < 0.15) return 'dot'
  if (scale < 0.4) return 'chip'
  if (scale < 0.8) return 'compact'
  return 'full'
}

const clampScale = (scale: number) => Math.min(MAX_SCALE, Math.max(MIN_SCALE, scale))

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

/** Multiplies the scale by `factor`, within the limits, keeping the world point at `screenPoint` there. */
export function zoomAt(v: Viewport, size: Size, screenPoint: Point, factor: number): Viewport {
  const scale = clampScale(v.scale * factor)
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

/** A group smaller than this on screen, both ways, is too small for its counts to be read. */
export const MIN_STATS_PX = 40

/** Those of `ids` whose rectangle is at least MIN_STATS_PX wide or tall on screen. */
export function countableGroupIds(ids: number[], rects: ReadonlyMap<number, Rect>, scale: number): number[] {
  return ids.filter((id) => {
    const rect = rects.get(id)
    return rect !== undefined && Math.max(rect.w, rect.h) * scale >= MIN_STATS_PX
  })
}
