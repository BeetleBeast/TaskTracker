import { describe, expect, it } from 'vitest'
import { area, contains, overlaps, type Rect } from './geometry'
import { drawnParents } from './groups-layout'
import { MIN_SLOT, NO_GROUP, holdsSlot, placementFor, withAncestors, type Placement } from './regions'

const rect = (x: number, y: number, w: number, h: number): Rect => ({ x, y, w, h })

// A and B overlap; D is apart from both. P holds the child C.
const A = 1
const B = 2
const D = 3
const P = 4
const C = 5
// Groups without a rectangle, as archived groups are.
const HIDDEN = 8
const HIDDEN_CHILD = 9 // of P

const rects = new Map<number, Rect>([
  [NO_GROUP, rect(-600, 0, 400, 200)],
  [A, rect(0, 0, 400, 200)],
  [B, rect(200, 0, 400, 200)],
  [D, rect(1000, 0, 400, 200)],
  [P, rect(0, 400, 600, 400)],
  [C, rect(40, 520, 240, 160)],
])

const parentOf = new Map<number, number | null>([
  [A, null],
  [B, null],
  [D, null],
  [P, null],
  [C, P],
  [HIDDEN, null],
  [HIDDEN_CHILD, P],
])

const place = (...groupIds: number[]) => placementFor(groupIds, rects, parentOf)
const withRects = (...changes: [number, Rect][]) => new Map([...rects, ...changes])
const totalArea = (pieces: Rect[]) => pieces.reduce((sum, p) => sum + area(p), 0)

function expectInside(placement: Placement, id: number, from = rects) {
  expect(placement.pieces.some(holdsSlot)).toBe(true)
  for (const piece of placement.pieces) expect(contains(from.get(id)!, piece)).toBe(true)
}

function expectOutside(placement: Placement, id: number, from = rects) {
  for (const piece of placement.pieces) expect(overlaps(piece, from.get(id)!)).toBe(false)
}

function expectDisjoint(pieces: Rect[]) {
  pieces.forEach((p, i) => {
    for (const other of pieces.slice(i + 1)) expect(overlaps(p, other)).toBe(false)
  })
}

describe('withAncestors', () => {
  const chain = new Map<number, number | null>([
    [1, null],
    [2, 1],
    [3, 2],
    [4, null],
  ])

  it('adds all ancestors', () => {
    expect(withAncestors([3, 4], chain)).toEqual(new Set([1, 2, 3, 4]))
  })

  it('keeps an id whose parent is not known, and is empty for no ids', () => {
    expect(withAncestors([9], chain)).toEqual(new Set([9]))
    expect(withAncestors([], chain)).toEqual(new Set())
  })

  it('ends on a cycle', () => {
    expect(withAncestors([1], new Map([[1, 2], [2, 1]]))).toEqual(new Set([1, 2]))
  })
})

describe('holdsSlot', () => {
  it('needs room for a card and its gap', () => {
    expect(MIN_SLOT).toEqual({ w: 168, h: 52 })
    expect(holdsSlot(rect(0, 0, 168, 52))).toBe(true)
    expect(holdsSlot(rect(0, 0, 167, 500))).toBe(false)
    expect(holdsSlot(rect(0, 0, 500, 51))).toBe(false)
  })
})

describe('placementFor', () => {
  it('places a task in A and B in the A-and-B overlap', () => {
    expect(place(B, A)).toEqual({ main: A, pieces: [rect(200, 0, 200, 200)], echoes: [] })
  })

  it('places a task only in A in A minus B', () => {
    expect(place(A)).toEqual({ main: A, pieces: [rect(0, 0, 200, 200)], echoes: [] })
  })

  it('gives main plus an echo for groups that do not overlap', () => {
    const placement = place(D, A)
    expect(placement.main).toBe(A)
    expect(placement.echoes).toEqual([D])
    expectInside(placement, A)
    expectOutside(placement, D)
    expectOutside(placement, B)
  })

  it('sorts the echoes by id', () => {
    expect(place(C, D, A)).toMatchObject({ main: C, echoes: [A, D] })
  })

  it('places a task in a child inside the child, which counts as in the parent', () => {
    expect(place(C)).toEqual({ main: C, pieces: [rects.get(C)], echoes: [] })
    expect(place(C, P)).toEqual({ main: C, pieces: [rects.get(C)], echoes: [] })
  })

  it('places a task only in the parent outside every child', () => {
    const placement = place(P)
    expect(placement).toMatchObject({ main: P, echoes: [] })
    expectInside(placement, P)
    expectOutside(placement, C)
    expectDisjoint(placement.pieces)
    const child = rects.get(C)!
    // The child, and the band of one slot above it where its name goes.
    expect(totalArea(placement.pieces)).toBeCloseTo(area(rects.get(P)!) - area(child) - child.w * MIN_SLOT.h)
  })

  it('keeps the band above a nested group the task is not in clear', () => {
    const band = rect(40, 468, 240, 52)
    for (const piece of place(P).pieces) expect(overlaps(piece, band)).toBe(false)
    for (const piece of place(P, D).pieces) expect(overlaps(piece, band)).toBe(false)
  })

  it('keeps no band above a group that is not nested in the one being filled', () => {
    // B lies below A, and a sibling of C lies below C inside P: neither is inside the other.
    const below = withRects([B, rect(0, 120, 400, 200)])
    expect(placementFor([A], below, parentOf).pieces).toEqual([rect(0, 0, 400, 120)])
    const siblings = withRects([D, rect(40, 700, 240, 80)])
    const nested = new Map([...parentOf, [D, P]])
    expect(placementFor([C], siblings, nested).pieces).toEqual([rects.get(C)])
  })

  it('places a task with no groups in the NO_GROUP rectangle', () => {
    expect(place()).toEqual({ main: NO_GROUP, pieces: [rects.get(NO_GROUP)], echoes: [] })
  })

  it('never returns a rectangle of the layout itself', () => {
    for (const groupIds of [[], [C], [D], [A, D]]) {
      for (const piece of place(...groupIds).pieces) expect([...rects.values()]).not.toContain(piece)
    }
  })

  it('takes the deepest group as main, then the lowest id', () => {
    expect(place(A, C).main).toBe(C)
    expect(place(B, A).main).toBe(A)
  })

  it('falls back to the next group when the deepest has no free area', () => {
    // B covers the whole of the child C.
    const covered = withRects([B, rect(0, 500, 300, 200)])
    const placement = placementFor([C, D], covered, parentOf)
    expect(placement).toMatchObject({ main: D, echoes: [C] })
    expectInside(placement, D, covered)
    expectOutside(placement, B, covered)
  })

  it('goes to the main group when the overlap is covered by a group the task is not in', () => {
    const covered = withRects([D, rect(180, 0, 300, 200)])
    expect(placementFor([A, B], covered, parentOf)).toEqual({ main: A, pieces: [rect(0, 0, 180, 200)], echoes: [B] })
  })

  it('does not count an overlap too small for a card', () => {
    const sliver = new Map([
      [A, rect(0, 0, 400, 300)],
      [B, rect(399, 0, 400, 300)],
    ])
    expect(placementFor([A, B], sliver, parentOf)).toEqual({ main: A, pieces: [rect(0, 0, 400, 300)], echoes: [B] })
  })

  it('counts an overlap exactly one slot in size', () => {
    const exact = new Map([
      [A, rect(0, 0, 400, 300)],
      [B, rect(232, 248, 400, 300)],
    ])
    expect(placementFor([A, B], exact, parentOf)).toEqual({ main: A, pieces: [rect(232, 248, 168, 52)], echoes: [] })
  })

  it('passes over a group whose free area is too small for a card', () => {
    // B leaves a strip of A that is 100 wide.
    const covered = withRects([B, rect(100, 0, 400, 200)])
    expect(placementFor([A, D], covered, parentOf)).toMatchObject({ main: D, echoes: [A] })
  })

  it('returns no pieces when no group of the task has room for a card', () => {
    const covered = withRects([B, rect(100, 0, 400, 200)], [P, rect(1000, 0, 400, 160)])
    expect(placementFor([D, A], covered, parentOf)).toEqual({ main: A, pieces: [], echoes: [D] })
  })

  it('returns no pieces for a group smaller than a card', () => {
    const small = new Map([[A, rect(0, 0, 100, 100)]])
    expect(placementFor([A], small, parentOf)).toEqual({ main: A, pieces: [], echoes: [] })
    const smallNoGroup = new Map([[NO_GROUP, rect(0, 0, 100, 100)]])
    expect(placementFor([], smallNoGroup, parentOf)).toEqual({ main: NO_GROUP, pieces: [], echoes: [] })
  })

  it('keeps a free block whole beside one neighbour', () => {
    const layout = new Map([
      [A, rect(0, 0, 400, 80)],
      [B, rect(300, 40, 200, 100)],
    ])
    expect(placementFor([A], layout, parentOf).pieces).toContainEqual(rect(0, 0, 300, 80))
  })

  it('keeps a free block whole beside three small notches', () => {
    const layout = new Map([
      [A, rect(0, 0, 400, 200)],
      [B, rect(300, 40, 150, 10)],
      [D, rect(300, 90, 100, 10)],
      [P, rect(300, 140, 120, 10)],
    ])
    expect(placementFor([A], layout, parentOf).pieces).toContainEqual(rect(0, 0, 300, 200))
  })

  it('counts a repeated group id once', () => {
    expect(place(D, A, D)).toMatchObject({ main: A, echoes: [D] })
  })

  it('does not echo an ancestor of the main group', () => {
    expect(place(P, C, D)).toMatchObject({ main: C, echoes: [D] })
  })

  it('echoes a descendant of the main group', () => {
    // The child is smaller than a card, so it cannot be the main group.
    const small = withRects([C, rect(40, 520, 100, 40)])
    expect(placementFor([P, C], small, parentOf)).toMatchObject({ main: P, echoes: [C] })
  })

  it('ignores a group that has no rectangle, in the echoes too', () => {
    expect(place(A, HIDDEN)).toEqual(place(A))
    expect(place(A, D, HIDDEN)).toEqual(place(A, D))
  })

  it('treats a task whose groups have no rectangle as ungrouped', () => {
    expect(place(HIDDEN)).toEqual(place())
  })

  it('stands the nearest drawn ancestor in for a group that has no rectangle', () => {
    expect(place(HIDDEN_CHILD)).toEqual(place(P))
    expect(place(HIDDEN_CHILD, D)).toEqual(place(P, D))
    expect(place(HIDDEN_CHILD, D)).toMatchObject({ main: D, echoes: [P] })
    expect(place(HIDDEN_CHILD, C)).toEqual(place(C))
  })

  it('returns no pieces when there is no NO_GROUP rectangle for an ungrouped task', () => {
    expect(placementFor([], new Map(), parentOf)).toEqual({ main: NO_GROUP, pieces: [], echoes: [] })
  })

  it('never overlaps the rectangle of a group the task is not in', () => {
    const cases = [[], [A], [B], [D], [P], [C], [A, B], [A, D], [B, D], [A, C], [P, C], [A, P], [A, B, D], [HIDDEN]]
    for (const groupIds of cases) {
      const members = groupIds.some((id) => rects.has(id))
        ? withAncestors(groupIds, parentOf)
        : new Set([NO_GROUP])
      const { pieces } = placementFor(groupIds, rects, parentOf)
      expect(pieces.length).toBeGreaterThan(0)
      for (const [id, other] of rects) {
        if (members.has(id)) continue
        for (const piece of pieces) expect(overlaps(piece, other), `task in [${groupIds}], group ${id}`).toBe(false)
      }
    }
  })
})

describe('placementFor among random neighbours', () => {
  // A fixed-seed generator, so that a failure can be repeated.
  function randomFrom(seed: number) {
    return () => {
      seed = (seed * 48271) % 2147483647
      return seed / 2147483647
    }
  }

  /**
   * Whether a slot fits somewhere in `group` clear of every hole. If one does, one also fits pushed as
   * far left and up as it goes, so only those positions need trying.
   */
  function hasFreeSlot(group: Rect, holes: Rect[]) {
    const xs = [group.x, ...holes.map((h) => h.x + h.w)]
    const ys = [group.y, ...holes.map((h) => h.y + h.h)]
    return xs.some((x) =>
      ys.some((y) => {
        const slot = { x, y, ...MIN_SLOT }
        return contains(group, slot) && !holes.some((hole) => overlaps(hole, slot))
      }),
    )
  }

  /** The area of `group` outside every hole, summed over the grid that all the edges draw. */
  function freeArea(group: Rect, holes: Rect[]) {
    const edges = (low: number, high: number, all: number[]) =>
      [...new Set([low, high, ...all.filter((v) => v > low && v < high)])].sort((a, b) => a - b)
    const xs = edges(group.x, group.x + group.w, holes.flatMap((h) => [h.x, h.x + h.w]))
    const ys = edges(group.y, group.y + group.h, holes.flatMap((h) => [h.y, h.y + h.h]))
    let sum = 0
    for (let i = 1; i < xs.length; i++) {
      for (let j = 1; j < ys.length; j++) {
        const x = (xs[i - 1] + xs[i]) / 2
        const y = (ys[j - 1] + ys[j]) / 2
        const covered = holes.some((h) => x > h.x && x < h.x + h.w && y > h.y && y < h.y + h.h)
        if (!covered) sum += (xs[i] - xs[i - 1]) * (ys[j] - ys[j - 1])
      }
    }
    return sum
  }

  it('finds room for a card whenever there is any, without overlaps', () => {
    const random = randomFrom(20261130)
    const between = (low: number, high: number) => Math.round((low + random() * (high - low)) * 10) / 10
    const outcomes = { room: 0, full: 0 }

    for (let run = 0; run < 1000; run++) {
      const group = rect(between(-50, 50), between(-50, 50), between(170, 700), between(55, 400))
      const holes = Array.from({ length: 1 + Math.floor(random() * 7) }, () =>
        rect(
          between(group.x - 80, group.x + group.w),
          between(group.y - 40, group.y + group.h),
          between(10, 250),
          between(10, 150),
        ),
      )
      const layout = new Map([[0, group], ...holes.map((hole, i): [number, Rect] => [i + 1, hole])])
      const { pieces } = placementFor([0], layout, new Map())
      const label = `run ${run}`

      if (!hasFreeSlot(group, holes)) {
        outcomes.full++
        expect(pieces, label).toEqual([])
        continue
      }
      outcomes.room++
      expect(pieces.some(holdsSlot), label).toBe(true)
      expect(totalArea(pieces), label).toBeCloseTo(freeArea(group, holes), 2)
      pieces.forEach((piece, i) => {
        expect(contains(group, piece), label).toBe(true)
        for (const hole of holes) expect(overlaps(piece, hole), label).toBe(false)
        for (const other of pieces.slice(i + 1)) expect(overlaps(piece, other), label).toBe(false)
      })
    }

    expect(outcomes.room).toBeGreaterThan(100)
    expect(outcomes.full).toBeGreaterThan(100)
  })
})

describe('a task in an archived subgroup', () => {
  // P (4) > 8 (archived) > 9 (archived)
  const tree = drawnParents([
    { id: P, parentId: null },
    { id: HIDDEN, parentId: P, archived: true },
    { id: HIDDEN_CHILD, parentId: HIDDEN, archived: true },
  ])

  it('is placed in its nearest drawn ancestor, and counts as in it', () => {
    for (const id of [HIDDEN, HIDDEN_CHILD]) {
      const placement = placementFor([id], rects, tree)
      expect(placement.main).toBe(P)
      expectInside(placement, P)
      expect(withAncestors([id], tree).has(P)).toBe(true)
    }
  })
})
