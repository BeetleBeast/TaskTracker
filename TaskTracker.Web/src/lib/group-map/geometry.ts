/** Rectangles in world units, x growing rightwards and y downwards. */
export type Rect = { x: number; y: number; w: number; h: number }

// Fractional edges that should meet can differ by rounding; anything this thin counts as touching.
const EPS = 1e-6

const hasArea = (r: Rect) => r.w > EPS && r.h > EPS

/** The shared part of two rectangles, or null when it has no area. */
export function intersect(a: Rect, b: Rect): Rect | null {
  const x = Math.max(a.x, b.x)
  const y = Math.max(a.y, b.y)
  const shared = { x, y, w: Math.min(a.x + a.w, b.x + b.w) - x, h: Math.min(a.y + a.h, b.y + b.h) - y }
  return hasArea(shared) ? shared : null
}

export function overlaps(a: Rect, b: Rect): boolean {
  return intersect(a, b) !== null
}

/** `a` minus `b`: full-width strips above and below `b`, then what is left and right of it. */
export function subtract(a: Rect, b: Rect): Rect[] {
  const hole = intersect(a, b)
  if (!hole) return [a]
  const right = hole.x + hole.w
  const bottom = hole.y + hole.h
  return [
    { x: a.x, y: a.y, w: a.w, h: hole.y - a.y },
    { x: a.x, y: hole.y, w: hole.x - a.x, h: hole.h },
    { x: right, y: hole.y, w: a.x + a.w - right, h: hole.h },
    { x: a.x, y: bottom, w: a.w, h: a.y + a.h - bottom },
  ].filter(hasArea)
}

/** How many whole cells of the given size fit in `r`, in rows and columns. */
export function cellsIn(r: Rect, cell: Pick<Rect, 'w' | 'h'>): number {
  return Math.floor((r.w + EPS) / cell.w) * Math.floor((r.h + EPS) / cell.h)
}

/**
 * The largest free rectangles, which may overlap each other, once `hole` is taken out of those in
 * `free`: every free block lies whole inside one of them.
 */
function carve(free: Rect[], hole: Rect): Rect[] {
  const kept: Rect[] = []
  const parts: Rect[] = []
  for (const r of free) {
    const taken = intersect(r, hole)
    if (!taken) {
      kept.push(r)
      continue
    }
    const right = taken.x + taken.w
    const bottom = taken.y + taken.h
    const around = [
      { x: r.x, y: r.y, w: r.w, h: taken.y - r.y },
      { x: r.x, y: r.y, w: taken.x - r.x, h: r.h },
      { x: right, y: r.y, w: r.x + r.w - right, h: r.h },
      { x: r.x, y: bottom, w: r.w, h: r.y + r.h - bottom },
    ]
    parts.push(...around.filter(hasArea))
  }
  // A part inside another rectangle adds nothing; of two equal parts the first stays.
  const largest = parts.filter(
    (part, i) =>
      !kept.some((r) => contains(r, part)) &&
      !parts.some((other, j) => j !== i && contains(other, part) && (j < i || !contains(part, other))),
  )
  return [...kept, ...largest]
}

/**
 * `a` minus every rectangle in `others`, as new, non-overlapping pieces. Each piece is the best free
 * block left: the one holding the most cells of size `cell`, then the largest. So when a cell fits
 * anywhere in the free space, it fits in the first piece.
 */
export function subtractAll(a: Rect, others: Rect[], cell?: Pick<Rect, 'w' | 'h'>): Rect[] {
  const cells = (r: Rect) => (cell ? cellsIn(r, cell) : 0)
  const better = (r: Rect, s: Rect) => (cells(r) - cells(s) || area(r) - area(s) || s.y - r.y || s.x - r.x) > 0

  let free = others.reduce(carve, [a].filter(hasArea))
  const pieces: Rect[] = []
  while (free.length > 0) {
    const best = free.reduce((found, r) => (better(r, found) ? r : found))
    pieces.push({ ...best })
    // Dropping `best` itself first ends the loop even when rounding leaves a sliver of it in `free`.
    free = carve(free.filter((r) => r !== best), best)
  }
  return pieces
}

export function contains(outer: Rect, inner: Rect): boolean {
  return (
    inner.x >= outer.x - EPS &&
    inner.y >= outer.y - EPS &&
    inner.x + inner.w <= outer.x + outer.w + EPS &&
    inner.y + inner.h <= outer.y + outer.h + EPS
  )
}

export function area(r: Rect): number {
  return r.w * r.h
}

/** `r` grown by `d` on every side. */
export function inflate(r: Rect, d: number): Rect {
  return { x: r.x - d, y: r.y - d, w: r.w + 2 * d, h: r.h + 2 * d }
}

/** The bounding box of the rectangles. */
export function union(rects: Rect[]): Rect {
  if (rects.length === 0) throw new Error('union needs at least one rectangle')
  return rects.reduce((box, r) => {
    const x = Math.min(box.x, r.x)
    const y = Math.min(box.y, r.y)
    return { x, y, w: Math.max(box.x + box.w, r.x + r.w) - x, h: Math.max(box.y + box.h, r.y + r.h) - y }
  })
}
