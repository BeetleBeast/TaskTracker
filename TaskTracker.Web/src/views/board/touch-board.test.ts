import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { HOLD_MS } from '../../lib/touch-drag'
import { touchBoard } from './touch-board'

type Finger = { clientX: number; clientY: number }
const finger: Finger = { clientX: 10, clientY: 10 }

function card() {
  const element = new EventTarget() as EventTarget & Record<string, unknown>
  element.closest = (selector: string) => (selector.startsWith('li') ? element : null)
  element.setAttribute = element.removeAttribute = () => {}
  return element
}

/** A touch event as the browser hands it out: `on` is the card it began on. */
function touch(type: string, on: EventTarget, touches: Finger[], targetTouches: Finger[]) {
  const event = new Event(type, { cancelable: true })
  Object.assign(event, { touches, targetTouches, changedTouches: [finger] })
  Object.defineProperty(event, 'target', { value: on })
  return event
}

/** Whether a menu asked for on the board is held back. */
function menuHeldBack(board: EventTarget): boolean {
  const menu = new Event('contextmenu', { cancelable: true })
  board.dispatchEvent(menu)
  return menu.defaultPrevented
}

describe('touching the Board', () => {
  it('holds the browser menu back only while a finger is on a card', () => {
    const board = new EventTarget()
    touchBoard(() => 1, () => {})(board as HTMLElement)
    const one = card()

    board.dispatchEvent(touch('touchstart', one, [finger], [finger]))
    expect(menuHeldBack(board)).toBe(true)

    one.dispatchEvent(touch('touchend', one, [], []))
    expect(menuHeldBack(board)).toBe(false)
  })

  it('lets go after two cards were touched and the first finger left first', () => {
    const board = new EventTarget()
    touchBoard(() => 1, () => {})(board as HTMLElement)
    const one = card()
    const two = card()

    board.dispatchEvent(touch('touchstart', one, [finger], [finger]))
    board.dispatchEvent(touch('touchstart', two, [finger, finger], [finger]))
    one.dispatchEvent(touch('touchend', one, [finger], []))
    two.dispatchEvent(touch('touchend', two, [], []))

    expect(menuHeldBack(board)).toBe(false)
  })
})

describe('scrolling the page while a card is dragged', () => {
  let scrolled: number[]
  let frames: (() => void)[]
  let found: unknown

  beforeEach(() => {
    vi.useFakeTimers()
    scrolled = []
    frames = []
    found = null
    vi.stubGlobal('window', { innerHeight: 800, scrollBy: (_x: number, y: number) => scrolled.push(y) })
    vi.stubGlobal('document', { elementFromPoint: () => found, body: { append: () => {} } })
    vi.stubGlobal('requestAnimationFrame', (run: () => void) => frames.push(run))
    vi.stubGlobal('cancelAnimationFrame', () => {})
    vi.stubGlobal('MouseEvent', class extends Event {})
  })
  afterEach(() => {
    vi.useRealTimers()
    vi.unstubAllGlobals()
  })

  /** A board and a card dragged to `y`, then one frame of the drag. */
  function dragTo(y: number, options?: { scrollPage?: boolean }) {
    frames.length = 0
    const board = Object.assign(new EventTarget(), {
      setAttribute: () => {},
      removeAttribute: () => {},
      scrollLeft: 0,
      getBoundingClientRect: () => ({ left: 0, right: 300, top: 0, bottom: 800 }),
    })
    touchBoard(() => 1, () => {}, options)(board as unknown as HTMLElement)
    const element = Object.assign(card(), {
      dataset: { taskId: '1' },
      getBoundingClientRect: () => ({ left: 0, top: 0, width: 100, height: 40 }),
      cloneNode: () => ({ removeAttribute: () => {}, setAttribute: () => {}, style: {}, append: () => {} }),
    })
    const at = (clientY: number): Finger => ({ clientX: 10, clientY })
    board.dispatchEvent(touch('touchstart', element, [at(700)], [at(700)]))
    vi.advanceTimersByTime(HOLD_MS)
    element.dispatchEvent(touch('touchmove', element, [at(y)], [at(y)]))
    frames.shift()?.()
  }

  it('does not scroll it unless asked', () => {
    dragTo(790)
    expect(scrolled).toEqual([])
  })

  it('scrolls it down when the finger is near the bottom of the window, and up near the top', () => {
    dragTo(790, { scrollPage: true })
    expect(scrolled[0]).toBeGreaterThan(0)
    scrolled.length = 0
    dragTo(5, { scrollPage: true })
    expect(scrolled[0]).toBeLessThan(0)
  })

  it('leaves it alone in the middle of the window', () => {
    dragTo(400, { scrollPage: true })
    expect(scrolled).toEqual([])
  })

  it('leaves the page to the list under the finger', () => {
    found = { dispatchEvent: () => false, closest: () => ({ scrollTop: 0, getBoundingClientRect: () => ({ top: 0, bottom: 800 }) }) }
    dragTo(790, { scrollPage: true })
    expect(scrolled).toEqual([])
  })
})
