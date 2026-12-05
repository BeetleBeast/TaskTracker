import { describe, expect, it } from 'vitest'
import { aboveLabelWidth, boxLabelArea, drawOrder, groupCss, labelArea, milestoneText, overlapAreas, readingOrder, visibleCards } from './draw'
import { NO_GROUP } from './regions'

const rect = (x: number, y: number, w: number, h: number) => ({ x, y, w, h })

// 1 and 2 overlap in a strip; 3 is nested in 1.
const rects = new Map([
  [NO_GROUP, rect(-300, 0, 200, 200)],
  [3, rect(16, 120, 200, 100)],
  [1, rect(0, 0, 500, 400)],
  [2, rect(400, 0, 400, 300)],
])
const parents = new Map<number, number | null>([
  [1, null],
  [2, null],
  [3, 1],
])

describe('drawOrder', () => {
  it('draws parents before their children, so that children lie on top', () => {
    expect(drawOrder(rects, parents)).toEqual([NO_GROUP, 1, 2, 3])
  })
})

describe('overlapAreas', () => {
  it('gives the shared strip of two groups, and nothing for a nested one', () => {
    expect(overlapAreas(rects, parents)).toEqual([{ key: '1:2', rect: rect(400, 0, 100, 300) }])
  })

  it('never counts the no-group area, and gives nothing for one group', () => {
    const one = new Map([
      [NO_GROUP, rect(0, 0, 100, 100)],
      [1, rect(50, 0, 100, 100)],
    ])
    expect(overlapAreas(one, new Map([[1, null]]))).toEqual([])
  })
})

describe('labelArea', () => {
  it('keeps clear of the strips shared with neighbours', () => {
    expect(labelArea(1, rects, parents)).toMatchObject({ x: 0, y: 0, w: 400 })
    expect(labelArea(2, rects, parents)).toMatchObject({ x: 500, y: 0, w: 300 })
  })

  it('is the whole top edge of a nested or lone group', () => {
    expect(labelArea(3, rects, parents)).toMatchObject({ x: 16, y: 120, w: 200 })
    expect(labelArea(NO_GROUP, rects, parents)).toMatchObject({ x: -300, w: 200 })
  })

  it('falls back to the rectangle when others cover its whole top', () => {
    const covered = new Map([
      [1, rect(0, 0, 100, 100)],
      [2, rect(0, 0, 100, 100)],
    ])
    expect(labelArea(1, covered, new Map())).toEqual(rect(0, 0, 100, 100))
  })
})

describe('aboveLabelWidth', () => {
  const areas = new Map([...rects.keys()].map((id) => [id, labelArea(id, rects, parents)]))

  it('lets a top-level label reach on to the next label on the same line', () => {
    expect(aboveLabelWidth(NO_GROUP, areas, parents)).toBe(300)
    // Past its own stretch (400 wide), over the strip it shares with group 2.
    expect(aboveLabelWidth(1, areas, parents)).toBe(500)
  })

  it('sets no limit on the last label of a line', () => {
    expect(aboveLabelWidth(2, areas, parents)).toBe(Infinity)
    const lower = new Map([...areas, [7, rect(900, 500, 100, 1)]])
    expect(aboveLabelWidth(2, lower, parents)).toBe(Infinity)
  })

  it('keeps a nested group to its own stretch', () => {
    expect(aboveLabelWidth(3, areas, parents)).toBe(200)
  })
})

describe('visibleCards', () => {
  const card = (id: number, x: number, y: number) => ({ id, x, y, main: 1, echoes: [], region: '', rows: 1 as const, wants: 1 as const })

  it('keeps the cards whose box reaches into the view', () => {
    const cards = [card(1, 0, 0), card(2, -159, -43), card(3, -160, 0), card(4, 500, 0), card(5, 0, 300)]
    expect(visibleCards(cards, rect(0, 0, 500, 300)).map((c) => c.id)).toEqual([1, 2])
  })
})

describe('milestoneText', () => {
  const today = new Date(2026, 11, 2, 23, 30)
  const text = (targetDate: string | null) => milestoneText({ name: 'Beta', targetDate }, today)

  it('counts calendar days, whatever the time of day', () => {
    expect(text('2026-12-07T00:00:00')).toBe('Beta: 5 days left')
    expect(text('2026-12-03T00:00:00')).toBe('Beta: 1 day left')
    expect(text('2026-12-02T08:00:00')).toBe('Beta: due today')
    expect(text('2026-12-01T23:59:00')).toBe('Beta: 1 day late')
    expect(text('2026-11-22T00:00:00')).toBe('Beta: 10 days late')
  })

  it('is only the name without a target date', () => {
    expect(text(null)).toBe('Beta')
  })
})

describe('readingOrder', () => {
  const card = (id: number, main: number, x: number, y: number) => ({ id, main, x, y, echoes: [], region: 'r', rows: 1 as const, wants: 1 as const })
  const rects = new Map([
    [1, { x: 500, y: 0, w: 400, h: 300 }],
    [2, { x: 0, y: 0, w: 400, h: 300 }],
    [3, { x: 0, y: 400, w: 400, h: 300 }],
  ])

  it('goes rectangle by rectangle, top then left, and row by row inside each', () => {
    const placed = [card(1, 3, 0, 400), card(2, 1, 668, 0), card(3, 2, 0, 52), card(4, 1, 500, 0), card(5, 2, 168, 0)]
    expect(readingOrder(placed, rects).map((p) => p.id)).toEqual([5, 3, 4, 2, 1])
  })

  it('keeps the cards of one rectangle together when two rectangles start at the same point', () => {
    const same = new Map([
      [1, { x: 0, y: 0, w: 400, h: 300 }],
      [2, { x: 0, y: 0, w: 200, h: 100 }],
    ])
    const placed = [card(1, 2, 0, 0), card(2, 1, 0, 52), card(3, 2, 0, 104)]
    expect(readingOrder(placed, same).map((p) => p.id)).toEqual([2, 1, 3])
  })
})

describe('groupCss', () => {
  it('gives a light and a dark colour for the fill and the outline', () => {
    const { fill, outline } = groupCss('#0072B2')
    expect(fill).toMatch(/^light-dark\(oklch\(0\.93 .+\), oklch\(0\.28 .+\)\)$/)
    expect(outline).toMatch(/^light-dark\(oklch\(0\.55 .+\), oklch\(0\.7 .+\)\)$/)
  })
})

describe('boxLabelArea', () => {
  const rects = new Map([
    [1, { x: 0, y: 0, w: 400, h: 600 }],
    [2, { x: 0, y: 100, w: 250, h: 150 }],
    [3, { x: 500, y: 0, w: 300, h: 200 }],
    [4, { x: 700, y: 0, w: 300, h: 200 }],
  ])
  const parents = new Map<number, number | null>([[2, 1]])
  const of = (id: number) => boxLabelArea(id, rects, parents)

  it('is the largest part of a group its subgroups leave free', () => {
    expect(of(1)).toEqual({ x: 0, y: 250, w: 400, h: 350 })
  })

  it('is the whole of a group nothing covers, its parent aside', () => {
    expect(of(2)).toEqual(rects.get(2))
  })

  it('keeps out of an overlap', () => {
    expect(of(3)).toEqual({ x: 500, y: 0, w: 200, h: 200 })
    expect(of(4)).toEqual({ x: 800, y: 0, w: 200, h: 200 })
  })

  it('falls back to the whole group when all of it is covered', () => {
    const covered = new Map([...rects, [5, { x: 0, y: 100, w: 250, h: 150 }]])
    expect(boxLabelArea(2, covered, parents)).toEqual(rects.get(2))
  })
})
