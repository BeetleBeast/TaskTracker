import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { edgeScroll, HOLD_MS, TouchDrag, type TouchHost } from './touch-drag'

const card = { id: 'card' } as unknown as Element
const at = (x: number, y: number) => ({ x, y })

let calls: string[]
let drag: TouchDrag

beforeEach(() => {
  vi.useFakeTimers()
  calls = []
  const host: TouchHost = {
    lift: () => calls.push('lift'),
    start: () => calls.push('start'),
    move: (_, p) => calls.push(`move ${p.x},${p.y}`),
    drop: (_, p) => calls.push(`drop ${p.x},${p.y}`),
    hold: () => calls.push('hold'),
    end: () => calls.push('end'),
  }
  drag = new TouchDrag(host)
})
afterEach(() => vi.useRealTimers())

const held = () => {
  drag.down(card, 1, at(100, 100))
  vi.advanceTimersByTime(HOLD_MS)
}

describe('a finger on a card', () => {
  it('is a tap when let go at once, which opens the card as before', () => {
    drag.down(card, 1, at(100, 100))
    vi.advanceTimersByTime(HOLD_MS - 1)
    expect(drag.up(at(100, 100))).toBe(false)
    vi.advanceTimersByTime(HOLD_MS)
    expect(calls).toEqual([])
  })

  it('scrolls when it moves at once', () => {
    drag.down(card, 1, at(100, 100))
    expect(drag.move(at(100, 140))).toBe(false)
    vi.advanceTimersByTime(HOLD_MS)
    expect(drag.move(at(100, 200))).toBe(false)
    expect(drag.up(at(100, 200))).toBe(false)
    expect(calls).toEqual([])
  })

  it('picks the card up when it rests, though a finger is never quite still', () => {
    drag.down(card, 1, at(100, 100))
    drag.move(at(104, 103))
    vi.advanceTimersByTime(HOLD_MS)
    expect(calls).toEqual(['lift'])
    expect(drag.lifted).toBe(true)
  })

  it('selects when let go without moving, and that is no tap', () => {
    held()
    expect(drag.up(at(101, 100))).toBe(true)
    expect(calls).toEqual(['lift', 'hold', 'end'])
    expect(drag.lifted).toBe(false)
  })

  it('drags once it moves after picking up, without scrolling', () => {
    held()
    expect(drag.move(at(103, 100))).toBe(true)
    expect(calls).toEqual(['lift'])
    expect(drag.move(at(160, 100))).toBe(true)
    drag.move(at(200, 120))
    expect(drag.up(at(210, 130))).toBe(true)
    expect(calls).toEqual(['lift', 'start', 'move 160,100', 'move 200,120', 'drop 210,130', 'end'])
  })

  it('drops nothing when the touch is taken away', () => {
    held()
    drag.move(at(160, 100))
    drag.cancel()
    expect(calls).toEqual(['lift', 'start', 'move 160,100', 'end'])
    expect(drag.up(at(160, 100))).toBe(false)
  })

  it('gives up for a second finger', () => {
    drag.down(card, 1, at(100, 100))
    drag.down(card, 2, at(200, 100))
    vi.advanceTimersByTime(HOLD_MS)
    expect(calls).toEqual([])
    held()
    drag.down(card, 2, at(200, 100))
    expect(calls).toEqual(['lift', 'end'])
  })
})

describe('edgeScroll', () => {
  it('is nothing away from the ends', () => {
    expect(edgeScroll(200, 0, 400)).toBe(0)
  })

  it('goes back near the start and on near the end, faster the closer, past the end too', () => {
    expect(edgeScroll(24, 0, 400, 48, 16)).toBe(-8)
    expect(edgeScroll(0, 0, 400, 48, 16)).toBe(-16)
    expect(edgeScroll(-30, 0, 400, 48, 16)).toBe(-16)
    expect(edgeScroll(376, 0, 400, 48, 16)).toBe(8)
    expect(edgeScroll(420, 0, 400, 48, 16)).toBe(16)
  })

  it('keeps a still middle in something small', () => {
    expect(edgeScroll(30, 0, 60, 48, 16)).toBe(0)
  })
})
