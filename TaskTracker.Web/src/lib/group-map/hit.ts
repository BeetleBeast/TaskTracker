import { area, contains, overlaps, union, type Rect } from './geometry'
import { cardBox, type Placed } from './place-tasks'
import { NO_GROUP, withAncestors } from './regions'

// What is under a selection rectangle or the pointer, in world units.

/** The ids of the cards whose box shares area with `r` (`w` and `h` not negative), in the order given. */
export function cardsInRect(placed: Placed[], r: Rect): number[] {
  return placed.filter((p) => overlaps(cardBox(p), r)).map((p) => p.id)
}

/**
 * The groups whose rectangle contains `p`, edges included, smallest first. NO_GROUP is left out, and
 * so is a group when one nested in it is also hit. With `topmostOnly`, only the smallest.
 */
export function groupsAt(
  p: { x: number; y: number },
  rects: ReadonlyMap<number, Rect>,
  parentOf: ReadonlyMap<number, number | null>,
  topmostOnly = false,
): number[] {
  const hit = [...rects].filter(
    ([id, r]) => id !== NO_GROUP && p.x >= r.x && p.x <= r.x + r.w && p.y >= r.y && p.y <= r.y + r.h,
  )
  const above = new Map(hit.map(([id]) => [id, withAncestors([id], parentOf)]))
  // `other` is nested in `id` only one way round, so the groups of a parent cycle all stay.
  const holdsAnother = (id: number) =>
    [...above].some(([other, ancestors]) => other !== id && ancestors.has(id) && !above.get(id)!.has(other))
  const found = hit
    .filter(([id]) => !holdsAnother(id))
    .sort(([a, r], [b, s]) => area(r) - area(s) || a - b)
    .map(([id]) => id)
  return topmostOnly ? found.slice(0, 1) : found
}

/**
 * The box of the overview at `p`: the innermost group there, the groups of an overlap together, or the
 * no group area; null outside them all.
 */
export function boxAt(
  p: { x: number; y: number },
  rects: ReadonlyMap<number, Rect>,
  parentOf: ReadonlyMap<number, number | null>,
): Rect | null {
  const hit = groupsAt(p, rects, parentOf).map((id) => rects.get(id)!)
  if (hit.length > 0) return union(hit)
  const none = rects.get(NO_GROUP)
  return none && contains(none, { ...p, w: 0, h: 0 }) ? none : null
}
