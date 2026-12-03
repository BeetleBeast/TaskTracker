import { area, overlaps, type Rect } from './geometry'
import { CARD, type Placed } from './place-tasks'
import { NO_GROUP, withAncestors } from './regions'

// What is under a selection rectangle or the pointer, in world units.

/** The ids of the cards whose box shares area with `r` (`w` and `h` not negative), in the order given. */
export function cardsInRect(placed: Placed[], r: Rect): number[] {
  return placed.filter((p) => overlaps({ x: p.x, y: p.y, w: CARD.w, h: CARD.h }, r)).map((p) => p.id)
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
