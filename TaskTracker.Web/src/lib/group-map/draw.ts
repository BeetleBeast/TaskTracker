import { groupTokens } from '../colors'
import { intersect, overlaps, subtractAll, type Rect } from './geometry'
import { cardBox, type Placed } from './place-tasks'
import { NO_GROUP, withAncestors } from './regions'

// What the map draws, worked out from the layout and the placement.

type Parents = ReadonlyMap<number, number | null>

/** The rectangle ids, parents before their children. */
export function drawOrder(rects: ReadonlyMap<number, Rect>, parentOf: Parents): number[] {
  const depth = (id: number) => withAncestors([id], parentOf).size
  return [...rects.keys()].sort((a, b) => depth(a) - depth(b) || a - b)
}

/** The areas two groups share, for hatching. A group inside its parent is nesting, not an overlap. */
export function overlapAreas(rects: ReadonlyMap<number, Rect>, parentOf: Parents): { key: string; rect: Rect }[] {
  const groups = [...rects].filter(([id]) => id !== NO_GROUP).sort(([a], [b]) => a - b)
  const areas: { key: string; rect: Rect }[] = []
  for (const [i, [a, first]] of groups.entries()) {
    for (const [b, second] of groups.slice(i + 1)) {
      const shared = intersect(first, second)
      if (!shared || withAncestors([a], parentOf).has(b) || withAncestors([b], parentOf).has(a)) continue
      areas.push({ key: `${a}:${b}`, rect: shared })
    }
  }
  return areas
}

/**
 * Where a group's name and badges go: the widest stretch of its top edge that no other group but its
 * ancestors covers, as a rectangle of height 1. The whole rectangle when there is none.
 */
export function labelArea(id: number, rects: ReadonlyMap<number, Rect>, parentOf: Parents): Rect {
  const rect = rects.get(id)!
  const edge = { ...rect, h: 1 }
  const own = withAncestors([id], parentOf)
  const others = [...rects].filter(([each, other]) => !own.has(each) && overlaps(other, edge)).map(([, other]) => other)
  const free = subtractAll(edge, others).sort((a, b) => b.w - a.w || a.x - b.x)
  return free[0] ?? rect
}

/**
 * Where a group's label goes in the overview: the largest part of it that no other group but its
 * ancestors covers, so that neither a subgroup nor an overlap is written over.
 */
export function boxLabelArea(id: number, rects: ReadonlyMap<number, Rect>, parentOf: Parents): Rect {
  const rect = rects.get(id)!
  const own = withAncestors([id], parentOf)
  const others = [...rects].filter(([each]) => !own.has(each)).map(([, other]) => other)
  return subtractAll(rect, others)[0] ?? rect
}

/**
 * How wide, in world units, a label on top of a group's edge may be, given every group's labelArea. A
 * nested group keeps to its own area, as its parent's cards are beside it. A top-level label may reach
 * on to the next label on the same line, and has no limit (Infinity) when there is none.
 */
export function aboveLabelWidth(id: number, areas: ReadonlyMap<number, Rect>, parentOf: Parents): number {
  const own = areas.get(id)!
  if ((parentOf.get(id) ?? null) !== null) return own.w
  const later = [...areas.values()].filter((a) => Math.abs(a.y - own.y) < 1e-6 && a.x > own.x)
  // Math.min of nothing is Infinity.
  return Math.min(...later.map((a) => a.x)) - own.x
}

/** The cards that reach into `view`. */
export function visibleCards(placed: readonly Placed[], view: Rect): Placed[] {
  return placed.filter((p) => overlaps(cardBox(p), view))
}

/**
 * The cards rectangle by rectangle (the rectangles from the top, then from the left) and row by row
 * inside each: the order Tab goes through them.
 */
export function readingOrder(placed: readonly Placed[], rects: ReadonlyMap<number, Rect>): Placed[] {
  const corner = (id: number) => rects.get(id) ?? { x: 0, y: 0 }
  return [...placed].sort((a, b) => {
    const [first, second] = [corner(a.main), corner(b.main)]
    return first.y - second.y || first.x - second.x || a.main - b.main || a.y - b.y || a.x - b.x
  })
}

/** A milestone's name and the calendar days to its target date, which is a wall-clock time. */
export function milestoneText(milestone: { name: string; targetDate: string | null }, today: Date): string {
  if (milestone.targetDate === null) return milestone.name
  const target = new Date(milestone.targetDate)
  // As UTC dates, so that a change to or from summer time does not shorten a day.
  const day = (d: Date) => Date.UTC(d.getFullYear(), d.getMonth(), d.getDate()) / 86_400_000
  const left = day(target) - day(today)
  if (left === 0) return `${milestone.name}: due today`
  const count = Math.abs(left)
  return `${milestone.name}: ${count} ${count === 1 ? 'day' : 'days'} ${left > 0 ? 'left' : 'late'}`
}

/** A group's fill and outline colours, following the light or dark theme by themselves. */
export function groupCss(hex: string): { fill: string; outline: string } {
  const light = groupTokens(hex, 'light')
  const dark = groupTokens(hex, 'dark')
  return {
    fill: `light-dark(${light.fill}, ${dark.fill})`,
    outline: `light-dark(${light.outline}, ${dark.outline})`,
  }
}
