// Dragging Board cards with a finger. The columns and the Done area already take the browser's drag
// events, which a mouse produces; this produces the same ones from touches, so they need no second way.

import { edgeScroll, TouchDrag } from '../../lib/touch-drag'

type Point = { x: number; y: number }

/**
 * `count`: how many cards a drag of this one carries. `onhold`: a card held and let go without moving.
 * `scrollPage`: for a page that scrolls as a whole, as the Dashboard: a finger near the top or bottom of the
 * window scrolls it, where it is over no list that scrolls itself.
 */
export function touchBoard(count: (taskId: number) => number, onhold: (taskId: number) => void, { scrollPage = false } = {}) {
  return (board: HTMLElement) => {
    let touching = false
    let started = false
    let point: Point = { x: 0, y: 0 }
    /** Where in the card the finger is, so that the copy under it does not jump. */
    let grip: Point = { x: 0, y: 0 }
    let under: Element | null = null
    let accepted = false
    let copy: HTMLElement | null = null
    let frame = 0

    /** Whether the target took it, which for dragover means that a drop is welcome. */
    function send(target: EventTarget, type: string, more: MouseEventInit = {}): boolean {
      const event = new MouseEvent(type, { bubbles: true, cancelable: true, clientX: point.x, clientY: point.y, ...more })
      target.dispatchEvent(event)
      return event.defaultPrevented
    }

    function over(): void {
      const next = document.elementFromPoint(point.x, point.y)
      if (under && under !== next) send(under, 'dragleave', { relatedTarget: next })
      under = next
      accepted = under !== null && send(under, 'dragover')
      if (copy) copy.style.translate = `${point.x - grip.x}px ${point.y - grip.y}px`
    }

    /** Scrolls the columns, and the one under the finger, while it is near their ends. */
    function step(): void {
      const columns = board.getBoundingClientRect()
      const dx = edgeScroll(point.x, columns.left, columns.right)
      if (dx) board.scrollLeft += dx
      const list = under?.closest('.scroll')
      const box = list?.getBoundingClientRect()
      const dy = box ? edgeScroll(point.y, box.top, box.bottom) : 0
      if (dy) list!.scrollTop += dy
      // The page, where no list has the finger.
      const dp = scrollPage && !list ? edgeScroll(point.y, 0, window.innerHeight) : 0
      if (dp) window.scrollBy(0, dp)
      if (dx || dy || dp) over()
      frame = requestAnimationFrame(step)
    }

    function copyOf(source: HTMLElement, cards: number): HTMLElement {
      const box = source.getBoundingClientRect()
      const made = source.cloneNode(true) as HTMLElement
      made.removeAttribute('data-lifted')
      made.setAttribute('aria-hidden', 'true')
      made.inert = true
      Object.assign(made.style, {
        position: 'fixed',
        left: '0',
        top: '0',
        width: `${box.width}px`,
        margin: '0',
        zIndex: '50',
        listStyle: 'none',
        opacity: '0.92',
        pointerEvents: 'none',
        boxShadow: '0 0.5rem 1.5rem rgb(0 0 0 / 0.35)',
      })
      if (cards > 1) {
        const badge = document.createElement('span')
        badge.textContent = String(cards)
        badge.style.cssText =
          'position:absolute;top:-0.6rem;right:-0.6rem;min-width:1.25rem;line-height:1.25rem;text-align:center;border-radius:0.75rem;font-weight:700;color:var(--bg);background:var(--accent)'
        made.append(badge)
      }
      document.body.append(made)
      return made
    }

    const drag = new TouchDrag({
      lift(source) {
        source.setAttribute('data-lifted', '')
        navigator.vibrate?.(10)
      },
      start(source) {
        const element = source as HTMLElement
        const box = element.getBoundingClientRect()
        grip = { x: Math.max(0, Math.min(box.width, point.x - box.left)), y: Math.max(0, Math.min(box.height, point.y - box.top)) }
        copy = copyOf(element, count(Number(element.dataset.taskId)))
        started = true
        board.setAttribute('data-dragging', '')
        send(source, 'dragstart')
        frame = requestAnimationFrame(step)
      },
      move: () => over(),
      drop() {
        over()
        if (!under) return
        if (accepted) send(under, 'drop')
        else send(under, 'dragleave', { relatedTarget: null })
        under = null
      },
      hold: (source) => onhold(Number((source as HTMLElement).dataset.taskId)),
      end(source) {
        source.removeAttribute('data-lifted')
        if (!started) return
        started = false
        cancelAnimationFrame(frame)
        copy?.remove()
        copy = null
        board.removeAttribute('data-dragging')
        if (under) send(under, 'dragleave', { relatedTarget: null })
        under = null
        send(source, 'dragend')
      },
    })

    const touched = (touch: Touch): Point => ({ x: touch.clientX, y: touch.clientY })

    function ontouchstart(event: TouchEvent): void {
      const target = event.target as Element
      const source = target.closest<HTMLElement>('li[data-task-id]')
      // A second finger on the same card calls this again; its listeners are already there.
      if (!source || target.closest('button')) return drag.cancel()
      point = touched(event.touches[0])
      drag.down(source, event.touches.length, point)
      if (touching) return
      touching = true
      // On the touched element itself: it is still told of the touch if the column redraws it away.
      const move = (moving: Event) => {
        point = touched((moving as TouchEvent).touches[0])
        if (drag.move(point) && moving.cancelable) moving.preventDefault()
      }
      const done = (ended: Event) => {
        if (ended.type === 'touchcancel') drag.cancel()
        else {
          point = touched((ended as TouchEvent).changedTouches[0])
          if (drag.up(point) && ended.cancelable) ended.preventDefault()
        }
        // This element's own fingers: one on another card ends there, where nothing listens.
        if ((ended as TouchEvent).targetTouches.length > 0) return
        touching = false
        target.removeEventListener('touchmove', move)
        target.removeEventListener('touchend', done)
        target.removeEventListener('touchcancel', done)
      }
      target.addEventListener('touchmove', move, { passive: false })
      target.addEventListener('touchend', done)
      target.addEventListener('touchcancel', done)
    }

    // The browser's own long press would offer a menu, or start a drag of its own.
    const ownPress = (event: Event) => {
      if (!touching || (event.type === 'dragstart' && !event.isTrusted)) return
      event.preventDefault()
      event.stopPropagation()
    }
    // Present from the start, so that the browser waits to hear whether it may scroll.
    const waited = () => {}

    board.addEventListener('touchstart', ontouchstart, { passive: true })
    board.addEventListener('touchmove', waited, { passive: false })
    board.addEventListener('contextmenu', ownPress, true)
    board.addEventListener('dragstart', ownPress, true)
    return () => {
      drag.cancel()
      board.removeEventListener('touchstart', ontouchstart)
      board.removeEventListener('touchmove', waited)
      board.removeEventListener('contextmenu', ownPress, true)
      board.removeEventListener('dragstart', ownPress, true)
    }
  }
}
