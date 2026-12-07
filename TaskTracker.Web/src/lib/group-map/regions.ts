import { cellsIn, contains, intersect, subtractAll, type Rect } from './geometry'

// Where a card may go. The rule: a card is never drawn inside the rectangle of a group it is not in.

/** The id of the "no group" rectangle the layout provides. */
export const NO_GROUP = -1

/** The room one card takes: the card and the gap after it, in world units. */
export const MIN_SLOT = { w: 168, h: 52 }

/** Kept free of an outer group's cards above every group nested in it: that is where its name goes. */
export const HEADER_BAND = MIN_SLOT.h

/** Whether a card fits in `r`. */
export const holdsSlot = (r: Rect): boolean => cellsIn(r, MIN_SLOT) > 0

/**
 * Whether a task has a group on the map, itself or through a parent. `drawn` holds the ids with a
 * rectangle. Without one (no groups, or only archived top-level ones) it goes in the no-group area.
 */
export function hasDrawnGroup(groupIds: number[], parentOf: Parents, drawn: { has(id: number): boolean }): boolean {
  return [...withAncestors(groupIds, parentOf)].some((id) => drawn.has(id))
}

/**
 * Where a task's card goes: inside `pieces`, as part of group `main`. `echoes` are the task's other
 * groups when no one place is inside all of them. No pieces means there is no room for a card.
 */
export type Placement = { main: number; pieces: Rect[]; echoes: number[] }

type Parents = ReadonlyMap<number, number | null>

/** The groups plus every group they are nested inside. */
export function withAncestors(groupIds: number[], parentOf: Parents): Set<number> {
  const all = new Set<number>()
  for (const start of groupIds) {
    // Stopping at an id already added also ends cycles.
    for (let id: number | null | undefined = start; id != null && !all.has(id); id = parentOf.get(id)) all.add(id)
  }
  return all
}

/**
 * The area inside every rectangle of the task's groups and their ancestors, and outside all others;
 * a group nested inside the area also keeps the HEADER_BAND above it. Where that has no room for a
 * card, the free area of its deepest group that has. A group without a rectangle counts as its nearest
 * ancestor with one; a task left with none is placed as one without groups.
 */
export function placementFor(taskGroupIds: number[], rects: ReadonlyMap<number, Rect>, parentOf: Parents): Placement {
  // withAncestors lists a group before its parents.
  const drawnAs = (id: number) => [...withAncestors([id], parentOf)].find((each) => rects.has(each))
  const direct = [...new Set(taskGroupIds.map(drawnAs).filter((id) => id !== undefined))]
  const members = direct.length > 0 ? withAncestors(direct, parentOf) : new Set([NO_GROUP])

  const [first, ...rest] = [...members].flatMap((id) => rects.get(id) ?? [])
  if (!first) return { main: NO_GROUP, pieces: [], echoes: [] }

  const outsiders = [...rects]
    .filter(([id]) => !members.has(id))
    // `nested`: inside one of the task's groups, though not one of them itself.
    .map(([id, rect]) => ({ rect, nested: [...withAncestors([id], parentOf)].some((each) => members.has(each)) }))
  // Taking more away never breaks the rule, so growing a hole is safe.
  const free = (area: Rect) => {
    const holes = outsiders.map(({ rect, nested }) =>
      nested && contains(area, rect) ? { ...rect, y: rect.y - HEADER_BAND, h: rect.h + HEADER_BAND } : rect,
    )
    return subtractAll(area, holes, MIN_SLOT)
  }

  // Deepest first, then lowest id.
  const depth = (id: number) => withAncestors([id], parentOf).size
  const candidates = direct.length > 0 ? [...direct].sort((a, b) => depth(b) - depth(a) || a - b) : [NO_GROUP]
  const deepest = candidates[0]

  const shared = rest.reduce<Rect | null>((common, rect) => common && intersect(common, rect), first)
  const region = shared ? free(shared) : []
  if (region.some(holdsSlot)) return { main: deepest, pieces: region, echoes: [] }

  let main = deepest
  let pieces: Rect[] = []
  for (const id of candidates) {
    const own = free(rects.get(id)!)
    if (!own.some(holdsSlot)) continue
    main = id
    pieces = own
    break
  }

  const above = withAncestors([main], parentOf)
  return { main, pieces, echoes: direct.filter((id) => !above.has(id)).sort((a, b) => a - b) }
}
