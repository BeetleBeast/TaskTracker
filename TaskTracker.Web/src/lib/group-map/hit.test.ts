import { describe, expect, it } from 'vitest'
import type { Rect } from './geometry'
import { boxAt, cardsInRect, groupsAt } from './hit'
import { CARD, type Placed } from './place-tasks'
import { NO_GROUP } from './regions'

const card = (id: number, x: number, y: number): Placed => ({ id, x, y, main: 1, echoes: [], region: 'r', rows: 1 as const, wants: 1 as const })

describe('cardsInRect', () => {
  const placed = [card(1, 0, 0), card(2, 300, 0), card(3, 0, 200)]

  it('takes cards inside, and cards only partly inside', () => {
    expect(cardsInRect(placed, { x: -10, y: -10, w: 600, h: 100 })).toEqual([1, 2])
    expect(cardsInRect(placed, { x: CARD.w - 1, y: CARD.h - 1, w: 5, h: 5 })).toEqual([1])
  })

  it('leaves out a card the rectangle only touches', () => {
    expect(cardsInRect(placed, { x: CARD.w, y: 0, w: 300 - CARD.w, h: CARD.h })).toEqual([])
    expect(cardsInRect(placed, { x: 0, y: CARD.h, w: CARD.w, h: 200 - CARD.h })).toEqual([])
  })

  it('leaves out cards outside', () => {
    expect(cardsInRect(placed, { x: 1000, y: 1000, w: 50, h: 50 })).toEqual([])
  })
})

describe('groupsAt', () => {
  // 1 and 2 overlap; 3 is a child of 1; 4 is a child of 3.
  const rects = new Map<number, Rect>([
    [NO_GROUP, { x: -500, y: 0, w: 600, h: 400 }],
    [1, { x: 0, y: 0, w: 400, h: 400 }],
    [2, { x: 300, y: 0, w: 300, h: 300 }],
    [3, { x: 20, y: 200, w: 250, h: 150 }],
    [4, { x: 30, y: 250, w: 100, h: 80 }],
  ])
  const parentOf = new Map<number, number | null>([
    [1, null],
    [2, null],
    [3, 1],
    [4, 3],
  ])
  const at = (x: number, y: number, topmostOnly?: boolean) => groupsAt({ x, y }, rects, parentOf, topmostOnly)

  it('returns every group of an overlap, smallest first', () => {
    expect(at(350, 100)).toEqual([2, 1])
  })

  it('drops the ancestors of a group that is hit', () => {
    expect(at(200, 220)).toEqual([3])
    expect(at(50, 270)).toEqual([4])
  })

  it('keeps a group that overlaps without being an ancestor', () => {
    const wide = new Map(rects).set(2, { x: 20, y: 0, w: 580, h: 380 })
    expect(groupsAt({ x: 200, y: 220 }, wide, parentOf)).toEqual([3, 2])
  })

  it('returns only the smallest with topmostOnly', () => {
    expect(at(350, 100, true)).toEqual([2])
  })

  it('leaves out NO_GROUP', () => {
    expect(at(-100, 100)).toEqual([])
    expect(at(50, 100)).toEqual([1])
  })

  it('returns nothing outside every rectangle', () => {
    expect(at(2000, 2000)).toEqual([])
    expect(at(2000, 2000, true)).toEqual([])
  })

  it('ends on a parent cycle, and keeps both groups of it', () => {
    const cycle = new Map<number, number | null>([
      [1, 2],
      [2, 1],
    ])
    expect(groupsAt({ x: 350, y: 100 }, rects, cycle)).toEqual([2, 1])
  })
})

describe('boxAt', () => {
  const rects = new Map([
    [NO_GROUP, { x: -300, y: 0, w: 200, h: 200 }],
    [1, { x: 0, y: 0, w: 400, h: 400 }],
    [2, { x: 300, y: 0, w: 400, h: 400 }],
    [3, { x: 50, y: 200, w: 100, h: 100 }],
  ])
  const parents = new Map<number, number | null>([[3, 1]])
  const at = (x: number, y: number) => boxAt({ x, y }, rects, parents)

  it('is the innermost group there', () => {
    expect(at(200, 100)).toEqual(rects.get(1))
    expect(at(60, 210)).toEqual(rects.get(3))
  })

  it('is both groups of an overlap together', () => {
    expect(at(350, 100)).toEqual({ x: 0, y: 0, w: 700, h: 400 })
  })

  it('is the no group area, or nothing', () => {
    expect(at(-200, 100)).toEqual(rects.get(NO_GROUP))
    expect(at(-50, 900)).toBeNull()
  })
})
