import { overlaps, type Rect } from './geometry'
import { placementFor, type Placement } from './regions'

/*
 * Puts task cards into slots on the map.
 *
 * Tasks with the same placement (main group, echoes and pieces) share a region. A region's slots are
 * whole cells of CARD.w + CARD.gap by CARD.h + CARD.gap, filled row by row, piece by piece (pieces in
 * order of y then x). Placements of different group sets can share area (a task that falls back to
 * group A may use room that tasks in A and B also use), so slots are taken map-wide: no two cards
 * overlap.
 *
 * A card is one slot high, or two (a tall card, for a task with content to show): a slot and the one
 * right below it in the same piece. Where there are no two such slots it takes one like any other.
 *
 * Tasks load page by page, group by group, so a later call may bring tasks older than those already
 * on the map. So, given the cards of the previous call, a card whose task is still given and still in
 * the same region keeps its slot. Every other task then takes the first free slot of its region,
 * oldest first (createdAt, then id). A task that finds none, or whose region has no room for a card,
 * is counted in the Overflow of its main group, which takes no space on the map.
 */

/**
 * A full card in world units, and the gap around it: a slot holds the gap, then the card, so that
 * cards are a gap apart from each other and from the left and top edges of where they are.
 */
export const CARD = { w: 160, h: 44, gap: 8 }

export type PlaceTask = { id: number; groupIds: number[]; createdAt: string }

/**
 * A card's top left corner, the group it is placed in and the other groups it shows a mark for.
 * `region` identifies where it may go; a later call keeps the card only while that stays the same.
 */
export type Placed = {
  id: number
  x: number
  y: number
  main: number
  echoes: number[]
  region: string
  /** How many slots high it is drawn, and how many its task asked for. */
  rows: 1 | 2
  wants: 1 | 2
}

/** `count` tasks of group `main` that have no slot on the map. */
export type Overflow = { main: number; count: number }

const SLOT = { w: CARD.w + CARD.gap, h: CARD.h + CARD.gap }
/** The box a placed card covers. */
export const cardBox = (p: Pick<Placed, 'x' | 'y' | 'rows'>): Rect => ({
  x: p.x,
  y: p.y,
  w: CARD.w,
  h: p.rows * SLOT.h - CARD.gap,
})

// As in geometry: a cell this close to fitting fits.
const EPS = 1e-6

/** Slot boxes already taken, bucketed by slot-sized cells. */
class Taken {
  private buckets = new Map<string, Rect[]>()

  private keys(r: Rect): string[] {
    const keys: string[] = []
    const [x0, x1] = [Math.floor(r.x / SLOT.w), Math.floor((r.x + r.w - EPS) / SLOT.w)]
    const [y0, y1] = [Math.floor(r.y / SLOT.h), Math.floor((r.y + r.h - EPS) / SLOT.h)]
    for (let bx = x0; bx <= x1; bx++) for (let by = y0; by <= y1; by++) keys.push(`${bx}:${by}`)
    return keys
  }

  add(r: Rect) {
    for (const key of this.keys(r)) {
      const list = this.buckets.get(key)
      if (list) list.push(r)
      else this.buckets.set(key, [r])
    }
  }

  has(r: Rect): boolean {
    return this.keys(r).some((key) => this.buckets.get(key)?.some((other) => overlaps(other, r)) ?? false)
  }
}

/** The slots of `pieces` in fill order, and for each the one right below it in its piece, if any. */
function slotsOf(pieces: Rect[]): { slots: Rect[]; below: (Rect | undefined)[] } {
  const slots: Rect[] = []
  const below: (Rect | undefined)[] = []
  for (const piece of [...pieces].sort((a, b) => a.y - b.y || a.x - b.x)) {
    const cols = Math.floor((piece.w + EPS) / SLOT.w)
    const rows = Math.floor((piece.h + EPS) / SLOT.h)
    const first = slots.length
    for (let row = 0; row < rows; row++)
      for (let col = 0; col < cols; col++) slots.push({ x: piece.x + col * SLOT.w, y: piece.y + row * SLOT.h, ...SLOT })
    for (let i = first; i < slots.length; i++) below.push(slots[i + cols])
  }
  return { slots, below }
}

type Region = {
  key: string
  placement: Placement
  slots: Rect[]
  below: (Rect | undefined)[]
  /** Where each slot is in `slots`, by its corner. */
  index: Map<string, number>
  /** Where the search for a one-slot and for a two-slot card goes on from. */
  next: { 1: number; 2: number }
}

const oldestFirst = (a: PlaceTask, b: PlaceTask) =>
  a.createdAt < b.createdAt ? -1 : a.createdAt > b.createdAt ? 1 : a.id - b.id

/**
 * Where every task's card goes. A card is never inside the rectangle of a group the task is not in,
 * no two cards overlap, and a task with no free slot is counted in the Overflow of its main group
 * (one per group, sorted by group id).
 *
 * `previous` is the `placed` of an earlier call with the same `rects` and `parentOf`; its cards stay
 * where they are while their task is given with the same groups. Discard it when the rectangles
 * change.
 */
export function placeTasks(
  tasks: PlaceTask[],
  rects: ReadonlyMap<number, Rect>,
  parentOf: ReadonlyMap<number, number | null>,
  previous: readonly Placed[] = [],
  rowsOf: (task: PlaceTask) => 1 | 2 = () => 1,
): { placed: Placed[]; overflow: Overflow[] } {
  // placementFor is costly with many groups, so it runs once per distinct set of group ids.
  const regionsBySet = new Map<string, Region>()
  const regionsByKey = new Map<string, Region>()
  const regionOf = (task: PlaceTask): Region => {
    const set = [...new Set(task.groupIds)].sort((a, b) => a - b).join(',')
    let region = regionsBySet.get(set)
    if (region) return region
    const placement = placementFor(task.groupIds, rects, parentOf)
    const { main, echoes, pieces } = placement
    const key = `${main}|${echoes.join(',')}|${pieces.map((r) => `${r.x},${r.y},${r.w},${r.h}`).join(';')}`
    region = regionsByKey.get(key)
    if (!region) {
      const { slots, below } = slotsOf(pieces)
      const index = new Map(slots.map((s, i) => [`${s.x},${s.y}`, i]))
      region = { key, placement, slots, below, index, next: { 1: 0, 2: 0 } }
      regionsByKey.set(key, region)
    }
    regionsBySet.set(set, region)
    return region
  }

  const taken = new Taken()
  const placed: Placed[] = []
  /** Whether the card fits at slot `i`: that slot is free, and for a tall card the one below too. */
  const fits = (region: Region, i: number, rows: 1 | 2): boolean => {
    if (taken.has(region.slots[i])) return false
    const under = region.below[i]
    return rows === 1 || (under !== undefined && !taken.has(under))
  }
  const put = (task: PlaceTask, region: Region, i: number, rows: 1 | 2, wants: 1 | 2) => {
    const slot = region.slots[i]
    taken.add({ ...slot, h: rows * SLOT.h })
    const { main, echoes } = region.placement
    const [x, y] = [slot.x + CARD.gap, slot.y + CARD.gap]
    placed.push({ id: task.id, x, y, main, echoes: [...echoes], region: region.key, rows, wants })
  }

  // First the cards already on the map, where they still apply.
  const byId = new Map(tasks.map((t) => [t.id, t]))
  const kept = new Set<number>()
  for (const p of previous) {
    const task = byId.get(p.id)
    if (!task || kept.has(p.id)) continue
    const region = regionOf(task)
    const i = region.index.get(`${p.x - CARD.gap},${p.y - CARD.gap}`)
    if (region.key !== p.region || p.wants !== rowsOf(task) || i === undefined || !fits(region, i, p.rows)) continue
    kept.add(p.id)
    put(task, region, i, p.rows, p.wants)
  }

  // Then everything else, oldest first, each in the first free slot of its region. A place passed
  // over stays unfit, as slots are only ever taken, so each search goes on from where it stopped.
  const find = (region: Region, rows: 1 | 2): number | undefined => {
    while (region.next[rows] < region.slots.length && !fits(region, region.next[rows], rows)) region.next[rows]++
    return region.next[rows] < region.slots.length ? region.next[rows] : undefined
  }
  const hidden = new Map<number, number>()
  for (const task of tasks.filter((t) => !kept.has(t.id)).sort(oldestFirst)) {
    const region = regionOf(task)
    const wants = rowsOf(task)
    const tall = wants === 2 ? find(region, 2) : undefined
    const i = tall ?? find(region, 1)
    if (i !== undefined) put(task, region, i, tall === undefined ? 1 : 2, wants)
    else {
      const { main } = region.placement
      hidden.set(main, (hidden.get(main) ?? 0) + 1)
    }
  }

  placed.sort((a, b) => oldestFirst(byId.get(a.id)!, byId.get(b.id)!))
  const overflow = [...hidden].map(([main, count]) => ({ main, count })).sort((a, b) => a.main - b.main)
  return { placed, overflow }
}
