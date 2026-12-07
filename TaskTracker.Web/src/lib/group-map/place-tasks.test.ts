import { describe, expect, it } from 'vitest'
import { contains, overlaps, type Rect } from './geometry'
import { layoutGroups, type LayoutGroup, type OverlapHint } from './groups-layout'
import { CARD, cardBox, placeTasks, type Overflow, type Placed, type PlaceTask } from './place-tasks'
import { NO_GROUP, withAncestors } from './regions'

const rect = (x: number, y: number, w: number, h: number): Rect => ({ x, y, w, h })
const SLOT_W = CARD.w + CARD.gap
const SLOT_H = CARD.h + CARD.gap

/** Task `id`, created `minute` minutes after a fixed start (ascending ids give ascending times by default). */
const task = (id: number, groupIds: number[], minute = id): PlaceTask => ({
  id,
  groupIds,
  createdAt: new Date(Date.UTC(2026, 0, 1, 0, minute)).toISOString(),
})

const box = (p: Placed): Rect => cardBox(p)
/** The corner of the card's slot, which is a gap above and left of the card: slots are what these tests count in. */
const slotCorner = (p: Placed): Placed => ({ ...p, x: p.x - CARD.gap, y: p.y - CARD.gap })
const byId = (placed: Placed[]) => new Map(placed.map((p) => [p.id, p]))
const noParents = new Map<number, number | null>()

describe('the margin around cards', () => {
  it('keeps the first card one gap in from its group, as cards are from each other', () => {
    const rects = layoutGroups([{ id: 1, parentId: null, weight: 4 }], [])
    const group = rects.get(1)!
    const [first, second] = placeTasks([task(1, [1]), task(2, [1])], rects, noParents).placed

    expect([first.x - group.x, first.y - group.y]).toEqual([CARD.gap, CARD.gap])
    expect(second.x - (first.x + CARD.w)).toBe(CARD.gap)
  })

  it('keeps every card of a full group that far inside all four edges', () => {
    const rects = layoutGroups([{ id: 1, parentId: null, weight: 12 }], [])
    const group = rects.get(1)!
    const tasks = Array.from({ length: 200 }, (_, i) => task(i + 1, [1]))
    const { placed } = placeTasks(tasks, rects, noParents)
    for (const card of placed) {
      expect(card.x - group.x).toBeGreaterThanOrEqual(CARD.gap)
      expect(card.y - group.y).toBeGreaterThanOrEqual(CARD.gap)
      expect(group.x + group.w - (card.x + CARD.w)).toBeGreaterThanOrEqual(CARD.gap)
      expect(group.y + group.h - (card.y + CARD.h)).toBeGreaterThanOrEqual(CARD.gap)
    }
  })
})

/** A fixed-seed generator (mulberry32), so random tests repeat exactly. */
function random(seed: number) {
  let s = seed >>> 0
  return () => {
    s = (s + 0x6d2b79f5) >>> 0
    let t = s
    t = Math.imul(t ^ (t >>> 15), t | 1)
    t ^= t + Math.imul(t ^ (t >>> 7), t | 61)
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296
  }
}

/**
 * Random groups (one nested pair at least), hints between them and tasks in 0 to 3 of them, in
 * ascending `createdAt` order, as they arrive from the API.
 */
function randomWorld(seed: number, groupCount: number, taskCount: number) {
  const next = random(seed)
  const pick = (n: number) => Math.floor(next() * n)
  const groups: LayoutGroup[] = [{ id: 1, parentId: null, weight: 1 + pick(40) }]
  groups.push({ id: 2, parentId: 1, weight: 1 + pick(40) })
  for (let id = 3; id <= groupCount; id++) {
    const parentId = next() < 0.25 ? groups[pick(groups.length)].id : null
    groups.push({ id, parentId, weight: pick(5) === 0 ? 0 : 1 + pick(60) })
  }
  const parentOf = new Map(groups.map((g) => [g.id, g.parentId]))
  const hints: OverlapHint[] = []
  for (let i = 0; i < groupCount * 2; i++) {
    const a = groups[pick(groups.length)]
    const siblings = groups.filter((g) => g.parentId === a.parentId && g.id !== a.id)
    if (siblings.length > 0) hints.push({ a: a.id, b: siblings[pick(siblings.length)].id, weight: 1 + pick(20) })
  }
  const rects = layoutGroups(groups, hints)

  const tasks: PlaceTask[] = []
  for (let id = 1; id <= taskCount; id++) {
    const count = next() < 0.2 ? 0 : 1 + pick(3)
    // Siblings that share a hint are the usual pairs; any pair is allowed.
    const first = groups[pick(groups.length)].id
    const ids = count > 0 ? [first] : []
    for (let k = 1; k < count; k++) {
      const hinted = hints.filter((h) => h.a === first || h.b === first)
      const h = hinted[pick(hinted.length)]
      ids.push(h && next() < 0.7 ? (h.a === first ? h.b : h.a) : groups[pick(groups.length)].id)
    }
    tasks.push(task(id, ids))
  }
  return { groups, rects, parentOf, tasks }
}

/** Every promise of placeTasks that holds for any input. */
function expectSound(
  tasks: PlaceTask[],
  rects: ReadonlyMap<number, Rect>,
  parentOf: ReadonlyMap<number, number | null>,
  result: { placed: Placed[]; overflow: Overflow[] },
  label = '',
) {
  const { placed, overflow } = result
  // Problems are gathered and checked once: one expect per card and rectangle is slow.
  const problems: string[] = []
  const check = (ok: boolean, what: string) => {
    if (!ok) problems.push(what)
  }

  // Every task is either placed once or counted once; one Overflow per main group, sorted by main.
  check(new Set(placed.map((p) => p.id)).size === placed.length, 'a task placed twice')
  check(placed.length + overflow.reduce((sum, o) => sum + o.count, 0) === tasks.length, 'tasks not counted once')
  for (const [i, o] of overflow.entries()) {
    check(o.count > 0, `empty overflow of ${o.main}`)
    if (i > 0) check(overflow[i - 1].main < o.main, 'overflow not sorted by main, or a main twice')
  }

  const groupsOf = new Map(tasks.map((t) => [t.id, t.groupIds]))
  for (const p of placed) {
    const card = box(p)
    const known = groupsOf.get(p.id)!.filter((id) => rects.has(id))
    const members = known.length > 0 ? withAncestors(known, parentOf) : new Set([NO_GROUP])
    // The rule: never inside the rectangle of a group the task is not in.
    for (const [id, r] of rects) if (!members.has(id)) check(!overlaps(card, r), `task ${p.id} in group ${id}`)
    check(contains(rects.get(p.main)!, card), `task ${p.id} outside its main group`)
    if (p.echoes.length === 0)
      for (const id of members) check(contains(rects.get(id)!, card), `task ${p.id} outside group ${id} with no echo`)
  }
  // No two cards overlap anywhere on the map, whatever their regions.
  const sorted = [...placed].sort((a, b) => a.x - b.x)
  for (let i = 0; i < sorted.length; i++)
    for (let j = i + 1; j < sorted.length && sorted[j].x < sorted[i].x + CARD.w; j++)
      check(!overlaps(box(sorted[i]), box(sorted[j])), `tasks ${sorted[i].id} and ${sorted[j].id} overlap`)
  expect(problems, label).toEqual([])
}

/**
 * Runs `steps` (each the full task list at that moment), feeding each call the cards of the one
 * before, and checks every call: sound, a kept card (same task, same groups) neither moves nor
 * disappears, and the same call again with its own cards gives the same result.
 */
function expectStable(
  steps: PlaceTask[][],
  rects: ReadonlyMap<number, Rect>,
  parentOf: ReadonlyMap<number, number | null>,
  label: string,
) {
  let previous: Placed[] = []
  let groupsBefore = new Map<number, string>()
  for (const [n, tasks] of steps.entries()) {
    const result = placeTasks(tasks, rects, parentOf, previous)
    expectSound(tasks, rects, parentOf, result, `${label} step ${n}`)
    const now = byId(result.placed)
    const groupsNow = new Map(tasks.map((t) => [t.id, t.groupIds.join(',')]))
    const moved: string[] = []
    for (const p of previous) {
      if (groupsNow.get(p.id) !== groupsBefore.get(p.id)) continue
      const q = now.get(p.id)
      if (!q || q.x !== p.x || q.y !== p.y) moved.push(`task ${p.id}`)
    }
    expect(moved, `${label} step ${n}`).toEqual([])
    expect(placeTasks(tasks, rects, parentOf, result.placed), `${label} step ${n} again`).toEqual(result)
    previous = result.placed
    groupsBefore = groupsNow
  }
}

/** The full task list after each page, when `tasks` load `size` at a time in the given order. */
const paged = (tasks: PlaceTask[], size: number) =>
  Array.from({ length: Math.ceil(tasks.length / size) }, (_, i) => tasks.slice(0, (i + 1) * size))

describe('tall cards', () => {
  const room = (columns: number, rows: number) => new Map([[1, rect(0, 0, columns * SLOT_W + 10, rows * SLOT_H + 10)]])
  const tall = (...ids: number[]) => (t: PlaceTask) => (ids.includes(t.id) ? 2 : 1) as 1 | 2
  const at = (p: Placed) => [slotCorner(p).x / SLOT_W, slotCorner(p).y / SLOT_H]

  it('take two slots, one above the other', () => {
    const tasks = [task(1, [1]), task(2, [1]), task(3, [1])]
    const result = placeTasks(tasks, room(2, 2), noParents, [], tall(1))
    const placed = byId(result.placed)

    expect(placed.get(1)).toMatchObject({ rows: 2, wants: 2 })
    expect(cardBox(placed.get(1)!).h).toBe(2 * CARD.h + CARD.gap)
    expect([at(placed.get(2)!), at(placed.get(3)!)]).toEqual([[1, 0], [1, 1]])
    expectSound(tasks, room(2, 2), noParents, result)
  })

  it('are drawn as normal cards where there is no room for two slots, not hidden', () => {
    const result = placeTasks([task(1, [1])], room(2, 1), noParents, [], tall(1))
    expect(result.placed[0]).toMatchObject({ rows: 1, wants: 2 })
    expect(result.overflow).toEqual([])
  })

  it('leave the slots they pass over to normal cards', () => {
    const tasks = [task(1, [1]), task(2, [1]), task(3, [1])]
    const placed = byId(placeTasks(tasks, room(2, 2), noParents, [], tall(2)).placed)
    expect([at(placed.get(2)!), at(placed.get(3)!)]).toEqual([[1, 0], [0, 1]])
  })

  it('stay put when older tasks arrive, and move only when their own size changes', () => {
    const rects = room(3, 4)
    const first = placeTasks([task(5, [1]), task(6, [1])], rects, noParents, [], tall(5))
    const more = [task(1, [1]), task(5, [1]), task(6, [1])]
    const second = placeTasks(more, rects, noParents, first.placed, tall(5))
    for (const p of first.placed) expect(byId(second.placed).get(p.id)).toEqual(p)

    const third = placeTasks(more, rects, noParents, second.placed, tall(5, 6))
    expect(byId(third.placed).get(6)).toMatchObject({ rows: 2, wants: 2 })
    expect(byId(third.placed).get(5)).toEqual(byId(second.placed).get(5))
    expectSound(more, rects, noParents, third)
  })

  it('never break the rules, whatever the layout', () => {
    for (let seed = 1; seed <= 60; seed++) {
      const { rects, parentOf, tasks } = randomWorld(seed * 977, 4 + (seed % 9), 30 + (seed % 60))
      const rows = (t: PlaceTask) => ((t.id * seed) % 3 === 0 ? 2 : 1) as 1 | 2
      const first = placeTasks(tasks.slice(0, 20), rects, parentOf, [], rows)
      const second = placeTasks(tasks, rects, parentOf, first.placed, rows)
      expectSound(tasks, rects, parentOf, second, `seed ${seed}`)
      for (const p of first.placed) expect(byId(second.placed).get(p.id), `seed ${seed}`).toEqual(p)
      expect(placeTasks(tasks, rects, parentOf, second.placed, rows), `seed ${seed}`).toEqual(second)
    }
  })
})

describe('placeTasks', () => {
  // Room for 3 columns and 2 rows of slots.
  const A = rect(0, 0, 3 * SLOT_W + 10, 2 * SLOT_H + 10)
  const onlyA = new Map([[1, A]])

  it('places nothing for no tasks', () => {
    expect(placeTasks([], onlyA, noParents)).toEqual({ placed: [], overflow: [] })
  })

  it('cards are ordered by createdAt then id', () => {
    const tasks = [task(5, [1], 3), task(2, [1], 1), task(9, [1], 0), task(4, [1], 3), task(1, [1], 2)]
    const { placed } = placeTasks(tasks, onlyA, noParents)
    // Slots are filled row by row from the top left.
    const at = byId(placed)
    const slots = [9, 2, 1, 4, 5].map((id) => at.get(id)!)
    expect(slots.map(slotCorner).map((p) => [p.x, p.y])).toEqual([
      [0, 0],
      [SLOT_W, 0],
      [2 * SLOT_W, 0],
      [0, SLOT_H],
      [SLOT_W, SLOT_H],
    ])
    expect(slots.every((p) => p.main === 1 && p.echoes.length === 0)).toBe(true)
  })

  it('fills pieces in order of y then x, counting only whole cells', () => {
    // Group 1 with group 2 cut out of its middle row: pieces above, left, right and below.
    const rects = new Map([
      [1, rect(0, 0, 3 * SLOT_W, 3 * SLOT_H)],
      [2, rect(SLOT_W, SLOT_H, SLOT_W, SLOT_H)],
    ])
    const tasks = Array.from({ length: 8 }, (_, i) => task(i + 1, [1]))
    const { placed, overflow } = placeTasks(tasks, rects, noParents)
    expect(overflow).toEqual([])
    expect(placed.map(slotCorner).map((p) => [p.x, p.y])).toEqual([
      [0, 0],
      [SLOT_W, 0],
      [2 * SLOT_W, 0],
      [0, SLOT_H],
      [2 * SLOT_W, SLOT_H],
      [0, 2 * SLOT_H],
      [SLOT_W, 2 * SLOT_H],
      [2 * SLOT_W, 2 * SLOT_H],
    ])
  })

  it('positions are stable when tasks are appended', () => {
    const tasks = Array.from({ length: 15 }, (_, i) => task(i + 1, [1]))
    const big = new Map([[1, rect(0, 0, 4 * SLOT_W, 4 * SLOT_H)]])
    const first = placeTasks(tasks.slice(0, 10), big, noParents)
    const all = placeTasks(tasks, big, noParents)
    expect(all.placed.slice(0, 10)).toEqual(first.placed)
  })

  it('no two cards overlap where the pieces of different regions overlap', () => {
    // A and B overlap in a strip too narrow for a card, so tasks in both fall back to all of A with
    // an echo of B, which covers the room of the A-only tasks.
    const rects = new Map([
      [1, rect(0, 0, 3 * SLOT_W, 2 * SLOT_H)],
      [2, rect(3 * SLOT_W - 100, 0, 3 * SLOT_W, 2 * SLOT_H)],
    ])
    const tasks = Array.from({ length: 6 }, (_, i) => task(i + 1, i % 2 === 0 ? [1] : [1, 2]))
    const result = placeTasks(tasks, rects, noParents)
    expect(result.placed).toHaveLength(6)
    expect(result.placed.filter((p) => p.echoes.length > 0)).toHaveLength(3)
    expect(result.overflow).toEqual([])
    expectSound(tasks, rects, noParents, result)
  })

  it('counts the tasks of a full region in an Overflow of its main group', () => {
    const tasks = Array.from({ length: 10 }, (_, i) => task(i + 1, [1]))
    const { placed, overflow } = placeTasks(tasks, onlyA, noParents)
    expect(placed.map((p) => p.id)).toEqual([1, 2, 3, 4, 5, 6])
    expect(overflow).toEqual([{ main: 1, count: 4 }])
  })

  it('a region exactly full has no overflow', () => {
    const tasks = Array.from({ length: 6 }, (_, i) => task(i + 1, [1]))
    expect(placeTasks(tasks, onlyA, noParents).overflow).toEqual([])
  })

  it('counts a task with no room for a card in its main group', () => {
    const rects = new Map([
      [1, rect(0, 0, 100, 30)],
      [2, rect(500, 0, 3 * SLOT_W, SLOT_H)],
    ])
    const { placed, overflow } = placeTasks([task(1, [1]), task(2, [1]), task(3, [2])], rects, noParents)
    expect(placed.map((p) => p.id)).toEqual([3])
    expect(overflow).toEqual([{ main: 1, count: 2 }])
  })

  it('adds up the hidden tasks of all regions of a main group, one Overflow per group', () => {
    // A is one row of three slots, B covers its last slot, C is far away. Tasks in A, B and C fall
    // back to all of A and fill it; later tasks in A and B, or in A only, find no free slot.
    const rects = new Map([
      [1, rect(0, 0, 3 * SLOT_W, SLOT_H)],
      [2, rect(2 * SLOT_W, 0, 3 * SLOT_W, SLOT_H)],
      [3, rect(2000, 0, 2 * SLOT_W, SLOT_H)],
    ])
    const tasks = [task(1, [1, 2, 3]), task(2, [1, 2, 3]), task(3, [1, 2, 3]), task(4, [1, 2]), task(5, [1]), task(6, [3])]
    const result = placeTasks(tasks, rects, noParents)
    expectSound(tasks, rects, noParents, result)
    expect(result.placed.map(slotCorner).map((p) => [p.id, p.x, p.echoes])).toEqual([
      [1, 0, [2, 3]],
      [2, SLOT_W, [2, 3]],
      [3, 2 * SLOT_W, [2, 3]],
      [6, 2000, []],
    ])
    expect(result.overflow).toEqual([{ main: 1, count: 2 }])
  })

  it('a card in two non-overlapping groups carries an echo for the second', () => {
    const rects = new Map([
      [1, rect(0, 0, 2 * SLOT_W, SLOT_H)],
      [2, rect(1000, 0, 2 * SLOT_W, SLOT_H)],
    ])
    const { placed } = placeTasks([task(1, [2, 1])], rects, noParents)
    expect(placed.map(slotCorner)).toMatchObject([{ id: 1, x: 0, y: 0, main: 1, echoes: [2] }])
  })

  it('places tasks without groups, or only with unknown groups, in the NO_GROUP rectangle', () => {
    const rects = new Map([
      [NO_GROUP, rect(-500, 0, 2 * SLOT_W, SLOT_H)],
      [1, rect(0, 0, 2 * SLOT_W, SLOT_H)],
    ])
    const { placed } = placeTasks([task(1, []), task(2, [77])], rects, noParents)
    expect(placed.map(slotCorner).map((p) => [p.id, p.x, p.main])).toEqual([
      [1, -500, NO_GROUP],
      [2, -500 + SLOT_W, NO_GROUP],
    ])
  })

  it('tolerates cycles in parentOf', () => {
    const rects = new Map([
      [1, rect(0, 0, 4 * SLOT_W, 4 * SLOT_H)],
      [2, rect(SLOT_W, SLOT_H, 2 * SLOT_W, 2 * SLOT_H)],
    ])
    const parentOf = new Map<number, number | null>([
      [1, 2],
      [2, 1],
    ])
    const tasks = [task(1, [1]), task(2, [2]), task(3, [1, 2])]
    const result = placeTasks(tasks, rects, parentOf)
    expect(result.placed.length + result.overflow.reduce((s, o) => s + o.count, 0)).toBe(3)
  })

  describe('with the previous cards', () => {
    const big = new Map([[1, rect(0, 0, 4 * SLOT_W, 4 * SLOT_H)]])

    it('keeps every card when an older task arrives later', () => {
      const newer = [task(5, [1]), task(6, [1]), task(7, [1])]
      const first = placeTasks(newer, big, noParents)
      const tasks = [...newer, task(1, [1]), task(2, [1])]
      const second = placeTasks(tasks, big, noParents, first.placed)
      expectSound(tasks, big, noParents, second)
      const at = byId(second.placed)
      for (const p of first.placed) expect(at.get(p.id)).toEqual(p)
      // The older tasks take the next free slots.
      expect([at.get(1)!, at.get(2)!].map((c) => slotCorner(c).x)).toEqual([3 * SLOT_W, 0])
    })

    it('fills the slot of a removed task with a hidden one in the same call', () => {
      const tasks = Array.from({ length: 7 }, (_, i) => task(i + 1, [1]))
      const first = placeTasks(tasks, onlyA, noParents)
      expect(first.placed.map((p) => p.id)).toEqual([1, 2, 3, 4, 5, 6])
      expect(first.overflow).toEqual([{ main: 1, count: 1 }])

      const fewer = tasks.filter((t) => t.id !== 2)
      const second = placeTasks(fewer, onlyA, noParents, first.placed)
      expectSound(fewer, onlyA, noParents, second)
      expect(second.overflow).toEqual([])
      const at = byId(second.placed)
      for (const p of first.placed) if (p.id !== 2) expect(at.get(p.id)).toEqual(p)
      expect([slotCorner(at.get(7)!).x, slotCorner(at.get(7)!).y]).toEqual([SLOT_W, 0])
    })

    it('places a task whose group set changed afresh', () => {
      const rects = new Map([
        [1, rect(0, 0, 2 * SLOT_W, SLOT_H)],
        [2, rect(1000, 0, 2 * SLOT_W, SLOT_H)],
      ])
      const first = placeTasks([task(1, [1])], rects, noParents)
      const moved = [task(1, [2])]
      const second = placeTasks(moved, rects, noParents, first.placed)
      expectSound(moved, rects, noParents, second)
      expect(second.placed.map(slotCorner)).toMatchObject([{ id: 1, x: 1000, y: 0, main: 2 }])
    })

    it('keeps the cards of a full region across calls and counts the rest', () => {
      const tasks = Array.from({ length: 10 }, (_, i) => task(i + 1, [1]))
      const first = placeTasks(tasks, onlyA, noParents)
      const more = [...tasks, task(11, [1]), task(12, [1])]
      const second = placeTasks(more, onlyA, noParents, first.placed)
      expectSound(more, onlyA, noParents, second)
      expect(second.placed).toEqual(first.placed)
      expect(second.overflow).toEqual([{ main: 1, count: 6 }])
    })

    it('gives the same result for the same input and its own cards', () => {
      // A row of three slots; group 2 covers the middle and right, group 3 starts at the right edge.
      const rects = new Map([
        [1, rect(0, 0, 504, 52)],
        [2, rect(168, 0, 336, 52)],
        [3, rect(504, 0, 336, 52)],
      ])
      const tasks = [task(1, [3]), task(2, [3]), task(3, [3, 2])]
      const first = placeTasks(tasks, rects, noParents)
      expectSound(tasks, rects, noParents, first)
      expect(placeTasks(tasks, rects, noParents, first.placed)).toEqual(first)
    })

    it('never moves or drops a card while pages load group by group', () => {
      for (let seed = 1; seed <= 30; seed++) {
        const next = random(seed)
        const n = 3 + Math.floor(next() * 8)
        const pick = () => 1 + Math.floor(next() * n)
        const tasks = Array.from({ length: 150 }, (_, i) => task(i + 1, next() < 0.25 ? [pick(), pick()] : [pick()]))
        const groups = Array.from({ length: n }, (_, i) => ({
          id: i + 1,
          parentId: i === 1 ? 1 : null,
          weight: tasks.filter((t) => t.groupIds.includes(i + 1)).length,
        }))
        const parentOf = new Map(groups.map((g) => [g.id, g.parentId]))
        // Only neighbouring ids are hinted, so other pairs fall back with an echo.
        const rects = layoutGroups(groups, groups.map((g) => ({ a: g.id, b: 1 + (g.id % n), weight: 5 })))
        // Round robin: page p of every group in turn, 10 tasks a page, oldest first.
        const steps: PlaceTask[][] = []
        const loaded = new Map<number, PlaceTask>()
        for (let page = 0; page < 20; page++)
          for (const g of groups) {
            const items = tasks.filter((t) => t.groupIds.includes(g.id)).slice(page * 10, page * 10 + 10)
            if (items.length === 0) continue
            for (const t of items) loaded.set(t.id, t)
            steps.push([...loaded.values()])
          }
        expectStable(steps, rects, parentOf, `seed ${seed}`)
      }
    })

    it('never moves or drops a kept card through loads in any order, removals and group changes', () => {
      for (let seed = 1; seed <= 20; seed++) {
        const { groups, rects, parentOf, tasks } = randomWorld(seed * 31, 10, 150)
        const next = random(seed)
        const shuffled = [...tasks].sort(() => next() - 0.5)
        const steps = paged(shuffled, 10)
        // Then some tasks go away and some move to other groups, a few at a time.
        let current = steps.at(-1)!
        for (let i = 0; i < 5; i++) {
          current = current
            .filter(() => next() > 0.05)
            .map((t) => (next() < 0.05 ? { ...t, groupIds: [groups[Math.floor(next() * groups.length)].id] } : t))
          steps.push(current)
        }
        expectStable(steps, rects, parentOf, `seed ${seed}`)
      }
    })
  })

  it('a card box never overlaps the rectangle of a group the task is not in', () => {
    let placedCount = 0
    let echoed = 0
    let overflowed = 0
    for (let seed = 1; seed <= 200; seed++) {
      const { rects, parentOf, tasks } = randomWorld(seed * 7919, 4 + (seed % 9), 30 + (seed % 50))
      const result = placeTasks(tasks, rects, parentOf)
      expectSound(tasks, rects, parentOf, result, `seed ${seed}`)
      expect(placeTasks(tasks, rects, parentOf, result.placed), `seed ${seed} again`).toEqual(result)
      placedCount += result.placed.length
      echoed += result.placed.filter((p) => p.echoes.length > 0).length
      overflowed += result.overflow.length
    }
    // The random worlds exercise every path.
    expect(placedCount).toBeGreaterThan(5000)
    expect(echoed).toBeGreaterThan(50)
    expect(overflowed).toBeGreaterThan(10)
  })

  it('keeps the band above a child clear of its parent cards', () => {
    let checked = 0
    const problems: string[] = []
    for (let seed = 1; seed <= 100; seed++) {
      const { rects, parentOf, tasks } = randomWorld(seed * 7919, 4 + (seed % 9), 30 + (seed % 50))
      const groupsOf = new Map(tasks.map((t) => [t.id, t.groupIds]))
      for (const p of placeTasks(tasks, rects, parentOf).placed) {
        const members = withAncestors(groupsOf.get(p.id)!, parentOf)
        for (const [child, r] of rects) {
          if (members.has(child) || parentOf.get(child) !== p.main) continue
          checked++
          const band = rect(r.x, r.y - SLOT_H, r.w, SLOT_H)
          if (overlaps(box(p), band)) problems.push(`seed ${seed}: task ${p.id} above group ${child}`)
        }
      }
    }
    expect(problems).toEqual([])
    expect(checked).toBeGreaterThan(500)
  })

  it('still has room for as many cards of its own as a parent is sized for', () => {
    const short: string[] = []
    for (let weight = 1; weight <= 300; weight++) {
      for (const children of [1, 3]) {
        const groups: LayoutGroup[] = [{ id: 1, parentId: null, weight }]
        for (let i = 0; i < children; i++) groups.push({ id: 2 + i, parentId: 1, weight: 2 })
        const rects = layoutGroups(groups, [])
        const tasks = Array.from({ length: weight }, (_, i) => task(i + 1, [1]))
        const { overflow } = placeTasks(tasks, rects, new Map(groups.map((g) => [g.id, g.parentId])))
        if (overflow.length > 0) short.push(`weight ${weight}, ${children} children: ${overflow[0].count} hidden`)
      }
    }
    expect(short).toEqual([])
  })

  it('places 2000 tasks over 50 groups quickly', () => {
    const { rects, parentOf, tasks } = randomWorld(4242, 50, 2000)
    placeTasks(tasks, rects, parentOf)
    const start = performance.now()
    const result = placeTasks(tasks, rects, parentOf)
    const took = performance.now() - start
    const again = performance.now()
    placeTasks(tasks, rects, parentOf, result.placed)
    const tookAgain = performance.now() - again
    expect(result.placed.length).toBeGreaterThan(1000)
    expect(took).toBeLessThan(200)
    expect(tookAgain).toBeLessThan(200)
  })
})
