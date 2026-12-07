import { describe, expect, it } from 'vitest'
import { area, contains, intersect, overlaps, type Rect } from './geometry'
import { FREE_BAND, drawnParents, layoutGroups, parentTree, type LayoutGroup, type OverlapHint } from './groups-layout'
import { NO_GROUP, holdsSlot, placementFor, withAncestors } from './regions'

const group = (id: number, weight = 10, parentId: number | null = null): LayoutGroup => ({ id, parentId, weight })
const hint = (a: number, b: number, weight = 5): OverlapHint => ({ a, b, weight })

const parentsOf = (groups: LayoutGroup[]) => new Map(groups.map((g) => [g.id, g.parentId]))

const isAncestor = (anc: number, id: number, parentOf: Map<number, number | null>) =>
  anc !== id && withAncestors([id], parentOf).has(anc)

/**
 * Checks every property the layout promises for an input without cycles in `parentId` and whose
 * parents are all in the list.
 */
function expectSoundLayout(groups: LayoutGroup[], hints: OverlapHint[], rects: Map<number, Rect>) {
  const parentOf = parentsOf(groups)
  const ids = groups.map((g) => g.id)
  const hinted = new Set(hints.filter((h) => h.weight > 0).map((h) => `${Math.min(h.a, h.b)},${Math.max(h.a, h.b)}`))

  expect([...rects.keys()].sort((a, b) => a - b)).toEqual([NO_GROUP, ...ids].sort((a, b) => a - b))
  for (const r of rects.values()) {
    expect(r.w).toBeGreaterThan(0)
    expect(r.h).toBeGreaterThan(0)
  }

  // NO_GROUP lies left of every rectangle.
  const none = rects.get(NO_GROUP)!
  for (const id of ids) expect(none.x + none.w).toBeLessThan(rects.get(id)!.x)

  for (const g of groups) {
    const r = rects.get(g.id)!
    if (g.parentId !== null) {
      const p = rects.get(g.parentId)!
      expect(contains(p, r)).toBe(true)
      expect(r.y).toBeGreaterThanOrEqual(p.y + FREE_BAND)
    }
  }

  for (const a of ids) {
    for (const b of ids) {
      if (a >= b || isAncestor(a, b, parentOf) || isAncestor(b, a, parentOf)) continue
      const shared = intersect(rects.get(a)!, rects.get(b)!)
      if (!shared) continue
      // Only hinted siblings overlap, and then with room for a card.
      expect(parentOf.get(a)).toBe(parentOf.get(b))
      expect(hinted.has(`${a},${b}`)).toBe(true)
      expect(holdsSlot(shared)).toBe(true)
      const both = placementFor([a, b], rects, parentOf)
      expect(both.echoes).toEqual([])
      expect(both.pieces.some(holdsSlot)).toBe(true)
    }
  }

  // Every group keeps room for a card of its own.
  for (const id of ids) {
    const own = placementFor([id], rects, parentOf)
    expect(own.main).toBe(id)
    expect(own.pieces.some(holdsSlot)).toBe(true)
  }
}

// Five top-level groups with two hinted pairs; P holds two children; weights 5, 50 and 500.
const SAMPLE: LayoutGroup[] = [
  group(1, 5),
  group(2, 50),
  group(3, 500),
  group(4, 10),
  group(5, 10),
  group(10, 20),
  group(11, 8, 10),
  group(12, 8, 10),
]
const SAMPLE_HINTS = [hint(1, 2, 4), hint(4, 5, 9)]

/** A small fixed-seed random generator (mulberry32), so random tests repeat exactly. */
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

function randomInput(seed: number, count: number) {
  const next = random(seed)
  const pick = (n: number) => Math.floor(next() * n)
  const groups: LayoutGroup[] = []
  for (let i = 0; i < count; i++) {
    // Parents come earlier in the list, so there are no cycles.
    const parentId = i > 0 && next() < 0.4 ? groups[pick(i)].id : null
    groups.push(group(100 + i, pick(4) === 0 ? 0 : pick(600), parentId))
  }
  const hints: OverlapHint[] = []
  for (let i = 0; i < count * 2; i++) {
    const a = groups[pick(count)]
    // Mostly between siblings, so overlaps happen; sometimes between any two groups.
    const siblings = groups.filter((g) => g.parentId === a.parentId && g.id !== a.id)
    const b = siblings.length > 0 && next() < 0.8 ? siblings[pick(siblings.length)] : groups[pick(count)]
    hints.push(hint(a.id, b.id, pick(30)))
  }
  return { groups, hints }
}

describe('layoutGroups', () => {
  it('gives only the NO_GROUP rectangle for no groups', () => {
    const rects = layoutGroups([], [])
    expect([...rects.keys()]).toEqual([NO_GROUP])
    expect(area(rects.get(NO_GROUP)!)).toBeGreaterThan(0)
  })

  it('lays out a single group right of NO_GROUP', () => {
    const groups = [group(7)]
    const rects = layoutGroups(groups, [])
    expectSoundLayout(groups, [], rects)
  })

  it('keeps every promise on the sample', () => {
    expectSoundLayout(SAMPLE, SAMPLE_HINTS, layoutGroups(SAMPLE, SAMPLE_HINTS))
  })

  it('overlaps hinted siblings and keeps the others apart', () => {
    const rects = layoutGroups(SAMPLE, SAMPLE_HINTS)
    const r = (id: number) => rects.get(id)!
    expect(overlaps(r(1), r(2))).toBe(true)
    expect(overlaps(r(4), r(5))).toBe(true)
    expect(overlaps(r(1), r(3))).toBe(false)
    expect(overlaps(r(11), r(12))).toBe(false)
  })

  it('puts children inside their parent, below its free band', () => {
    const rects = layoutGroups(SAMPLE, SAMPLE_HINTS)
    for (const child of [11, 12]) {
      expect(contains(rects.get(10)!, rects.get(child)!)).toBe(true)
      expect(rects.get(child)!.y).toBeGreaterThanOrEqual(rects.get(10)!.y + FREE_BAND)
    }
  })

  it('grows a rectangle with its weight, from a minimum size', () => {
    const rects = layoutGroups(SAMPLE, SAMPLE_HINTS)
    expect(area(rects.get(3)!)).toBeGreaterThan(area(rects.get(2)!))
    const alone = (weight: number) => area(layoutGroups([group(1, weight)], []).get(1)!)
    let before = alone(0)
    expect(before).toBeGreaterThan(0)
    expect(alone(-5)).toBe(before)
    expect(alone(Number.NaN)).toBe(before)
    for (let weight = 1; weight <= 700; weight++) {
      const now = alone(weight)
      expect(now).toBeGreaterThanOrEqual(before)
      before = now
    }
    expect(alone(500)).toBeGreaterThan(alone(50))
    expect(alone(50)).toBeGreaterThan(alone(5))
  })

  it('grows a parent with its own weight too', () => {
    const withWeight = (weight: number) =>
      area(layoutGroups([group(1, weight), group(2, 10, 1), group(3, 10, 1)], []).get(1)!)
    let before = withWeight(0)
    for (let weight = 1; weight <= 700; weight += 7) {
      const now = withWeight(weight)
      expect(now).toBeGreaterThanOrEqual(before)
      before = now
    }
    expect(withWeight(500)).toBeGreaterThan(withWeight(5))
  })

  it('is deterministic and ignores the order of its input', () => {
    const first = layoutGroups(SAMPLE, SAMPLE_HINTS)
    expect(layoutGroups(SAMPLE, SAMPLE_HINTS)).toEqual(first)
    expect(layoutGroups([...SAMPLE].reverse(), [...SAMPLE_HINTS].reverse())).toEqual(first)
    expect(layoutGroups(SAMPLE, SAMPLE_HINTS.map((h) => hint(h.b, h.a, h.weight)))).toEqual(first)
  })

  it('ignores hints naming unknown groups, itself, its own ancestor or no shared tasks', () => {
    const plain = layoutGroups(SAMPLE, SAMPLE_HINTS)
    const noisy = [...SAMPLE_HINTS, hint(1, 999, 50), hint(999, 998), hint(3, 3, 9), hint(11, 10, 50), hint(3, 4, 0), hint(3, 5, -2)]
    expect(layoutGroups(SAMPLE, noisy)).toEqual(plain)
  })

  it('uses the strongest of duplicate hints', () => {
    const once = layoutGroups(SAMPLE, [hint(1, 2, 4), hint(4, 5, 9)])
    const twice = layoutGroups(SAMPLE, [hint(1, 2, 1), hint(2, 1, 4), hint(4, 5, 9), hint(4, 5, 2)])
    expect(twice).toEqual(once)
  })

  it('chains hints strongest first: the strongest pair always overlaps', () => {
    const groups = [group(1), group(2), group(3), group(4)]
    // 2 is hinted with everyone; it can sit beside only two of them.
    const hints = [hint(1, 2, 3), hint(2, 3, 9), hint(2, 4, 6), hint(1, 3, 1)]
    const rects = layoutGroups(groups, hints)
    expectSoundLayout(groups, hints, rects)
    expect(overlaps(rects.get(2)!, rects.get(3)!)).toBe(true)
    expect(overlaps(rects.get(2)!, rects.get(4)!)).toBe(true)
    expect(overlaps(rects.get(1)!, rects.get(2)!)).toBe(false)
  })

  it('keeps cousins apart even when their parents overlap and they are hinted', () => {
    const groups = [group(1), group(2), group(11, 5, 1), group(21, 5, 2)]
    const hints = [hint(1, 2, 9), hint(11, 21, 9)]
    const rects = layoutGroups(groups, hints)
    expect(overlaps(rects.get(1)!, rects.get(2)!)).toBe(true)
    expect(overlaps(rects.get(11)!, rects.get(21)!)).toBe(false)
    expectSoundLayout(groups, hints, rects)
  })

  it('keeps nested hinted siblings sound at depth', () => {
    const groups = [group(1), group(2, 5, 1), group(3, 5, 1), group(4, 5, 2), group(5, 5, 2), group(6, 5, 4)]
    const hints = [hint(2, 3), hint(4, 5), hint(6, 5), hint(6, 3)]
    const rects = layoutGroups(groups, hints)
    expectSoundLayout(groups, hints, rects)
    expect(overlaps(rects.get(2)!, rects.get(3)!)).toBe(true)
    expect(overlaps(rects.get(4)!, rects.get(5)!)).toBe(true)
  })

  it('treats a parent that is not in the list as top level', () => {
    const lost = layoutGroups([group(1), group(2, 10, 77)], [])
    expect(lost).toEqual(layoutGroups([group(1), group(2)], []))
  })

  it('breaks cycles in parentId', () => {
    const groups = [group(1, 10, 3), group(2, 10, 1), group(3, 10, 2), group(4, 10, 4), group(5, 10, 2)]
    const rects = layoutGroups(groups, [hint(1, 2)])
    expect(rects.size).toBe(6)
    for (const r of rects.values()) expect(area(r)).toBeGreaterThan(0)
    expect(layoutGroups([...groups].reverse(), [hint(1, 2)])).toEqual(rects)
    // The lowest id of the cycle becomes top level; the rest stays nested.
    const fixed = [group(1), group(2, 10, 1), group(3, 10, 2), group(4), group(5, 10, 2)]
    expect(rects).toEqual(layoutGroups(fixed, [hint(1, 2)]))
  })

  it('uses a NO_GROUP entry only for the size of the NO_GROUP rectangle', () => {
    const small = layoutGroups([group(1)], [])
    const big = layoutGroups([group(1), group(NO_GROUP, 400), group(2, 10, NO_GROUP)], [])
    expect(area(big.get(NO_GROUP)!)).toBeGreaterThan(area(small.get(NO_GROUP)!))
    expectSoundLayout([group(1), group(2)], [], big)
  })

  it.each([1, 2, 3, 4, 5, 6, 7, 8])('keeps every promise on random input (seed %i)', (seed) => {
    const { groups, hints } = randomInput(seed, 12 + seed * 4)
    expectSoundLayout(groups, hints, layoutGroups(groups, hints))
  })

  it('random inputs include overlapping siblings at the top and nested', () => {
    let top = 0
    let nested = 0
    for (let seed = 1; seed <= 8; seed++) {
      const { groups, hints } = randomInput(seed, 12 + seed * 4)
      const rects = layoutGroups(groups, hints)
      for (const a of groups)
        for (const b of groups)
          if (a.id < b.id && a.parentId === b.parentId && overlaps(rects.get(a.id)!, rects.get(b.id)!))
            if (a.parentId === null) top++
            else nested++
    }
    expect(top).toBeGreaterThan(5)
    expect(nested).toBeGreaterThan(5)
  })

  describe('on densely hinted input', () => {
    /** Groups and hints counted from `tasks` random tasks, 30% of them in two or three groups. */
    function sampled(seed: number, count: number, tasks: number) {
      const next = random(seed)
      const weights = new Map<number, number>()
      const shared = new Map<string, number>()
      for (let t = 0; t < tasks; t++) {
        const size = next() < 0.3 ? 2 + Math.floor(next() * 2) : 1
        const ids = new Set<number>()
        while (ids.size < size) ids.add(1 + Math.floor(next() * count))
        const list = [...ids].sort((a, b) => a - b)
        for (const id of list) weights.set(id, (weights.get(id) ?? 0) + 1)
        for (const [i, a] of list.entries())
          for (const b of list.slice(i + 1)) shared.set(`${a},${b}`, (shared.get(`${a},${b}`) ?? 0) + 1)
      }
      const groups = Array.from({ length: count }, (_, i) => group(i + 1, weights.get(i + 1) ?? 0))
      const hints = [...shared].map(([key, weight]) => {
        const [a, b] = key.split(',').map(Number)
        return hint(a, b, weight)
      })
      return { groups, hints }
    }

    const world = (rects: Map<number, Rect>) => {
      const all = [...rects.values()]
      const left = Math.min(...all.map((r) => r.x))
      const top = Math.min(...all.map((r) => r.y))
      return {
        w: Math.max(...all.map((r) => r.x + r.w)) - left,
        h: Math.max(...all.map((r) => r.y + r.h)) - top,
      }
    }

    it.each([
      [20, 1000],
      [100, 1000],
      [100, 300],
    ])('fits %i groups from %i tasks within a width of 70,000', (count, tasks) => {
      const { groups, hints } = sampled(count, count, tasks)
      const rects = layoutGroups(groups, hints)
      expect(world(rects).w).toBeLessThanOrEqual(70_000)
      expectSoundLayout(groups, hints, rects)
    })

    it.each([20, 100])('fits %i groups of 1000 tasks each, all hinted together, within 70,000', (count) => {
      const groups = Array.from({ length: count }, (_, i) => group(i + 1, 1000))
      const hints = groups.flatMap((a) => groups.filter((b) => b.id > a.id).map((b) => hint(a.id, b.id, 1 + ((a.id * b.id) % 7))))
      const rects = layoutGroups(groups, hints)
      expect(world(rects).w).toBeLessThanOrEqual(70_000)
      expectSoundLayout(groups, hints, rects)
    })

    it.each([6, 10, 20])('keeps %i groups no worse than 4:1', (count) => {
      for (const tasks of [100, 300, 1000]) {
        const { groups, hints } = sampled(count + tasks, count, tasks)
        const rects = layoutGroups(groups, hints)
        const { w, h } = world(rects)
        expect(Math.max(w / h, h / w)).toBeLessThanOrEqual(4)
        expectSoundLayout(groups, hints, rects)
      }
    })

    it('still overlaps the strongest hint of each sibling set', () => {
      const { groups, hints } = sampled(7, 10, 300)
      const rects = layoutGroups(groups, hints)
      const strongest = [...hints].sort((x, y) => y.weight - x.weight || x.a - y.a || x.b - y.b)[0]
      expect(overlaps(rects.get(strongest.a)!, rects.get(strongest.b)!)).toBe(true)
    })
  })

  it('lays out 150 groups quickly', () => {
    const { groups, hints } = randomInput(42, 150)
    layoutGroups(groups, hints)
    const start = performance.now()
    const rects = layoutGroups(groups, hints)
    expect(performance.now() - start).toBeLessThan(100)
    expectSoundLayout(groups, hints, rects)
  })
})

describe('parentTree', () => {
  it('cuts cycles at their lowest id and drops lost parents', () => {
    const tree = parentTree([group(1, 1, 2), group(2, 1, 1), group(3, 1, 99), group(4, 1, 4), group(5, 1, 2)])
    expect([...tree].sort(([a], [b]) => a - b)).toEqual([
      [1, null],
      [2, 1],
      [3, null],
      [4, null],
      [5, 2],
    ])
  })
})

describe('drawnParents', () => {
  const entry = (id: number, parentId: number | null = null, archived = false) => ({ id, parentId, archived })

  it('gives every group, archived or not, its nearest ancestor that is not archived', () => {
    // 1 > 2 (archived) > 3 (archived) > 4, and 5 (archived) > 6
    const tree = drawnParents([entry(1), entry(2, 1, true), entry(3, 2, true), entry(4, 3), entry(5, null, true), entry(6, 5)])
    expect([...tree]).toEqual([
      [1, null],
      [2, 1],
      [3, 1],
      [4, 1],
      [5, null],
      [6, null],
    ])
  })

  it('ends with cycles and lost parents cut', () => {
    const tree = drawnParents([entry(1, 2, true), entry(2, 1, true), entry(3, 2), entry(4, 99)])
    expect(tree.get(3)).toBeNull()
    expect(tree.get(4)).toBeNull()
  })
})
