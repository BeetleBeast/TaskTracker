import { describe, expect, it } from 'vitest'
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
