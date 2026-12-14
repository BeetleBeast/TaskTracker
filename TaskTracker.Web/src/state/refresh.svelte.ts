import { isTextEntry } from '../lib/group-map/drag'
import { popover } from './popover.svelte'
import { menu } from './task-menu.svelte'

// What others change in a shared project shows when the page reads again: as soon as the server says something
// changed (state/live.ts), and every minute in case that was not heard.

export const REFRESH_MS = 60_000
/** How often a change that had to wait is looked at again. */
export const RETRY_MS = 500

type Page = {
  visibilityState: DocumentVisibilityState
  addEventListener: (type: string, listener: () => void, capture?: boolean) => void
  removeEventListener: (type: string, listener: () => void, capture?: boolean) => void
}

/** A checkbox or a button keeps the focus after its click; only typing must not be interrupted. */
function typing(target: Element | null): boolean {
  if (!isTextEntry(target)) return false
  return !['checkbox', 'radio', 'button', 'submit', 'range', 'color', 'file'].includes((target as HTMLInputElement).type)
}

/** Whether the person is in the middle of something a reload could get in the way of. */
export const uiBusy = (): boolean => popover.open !== null || menu.open !== null || typing(document.activeElement)

/**
 * Calls `reload` every minute while the page is visible, when it becomes visible again, and when `changes` says
 * something did, unless `busy()` or something is being pressed or dragged; a change then waits until that ends.
 * Returns what stops it.
 */
export function startRefresh(
  { reload, busy, changes }: {
    reload: () => unknown
    busy: () => boolean
    changes?: (changed: () => void) => () => void
  },
  page: Page = document,
): () => void {
  let pressed = false
  let dragging = false
  /** A change not read yet. */
  let waiting = false
  let reading = false
  let soon: ReturnType<typeof setTimeout> | undefined
  const again = () => {
    if (page.visibilityState !== 'visible' || pressed || dragging || reading || busy()) return
    waiting = false
    const read = reload()
    if (!(read instanceof Promise)) return
    reading = true
    void read.finally(() => (reading = false))
  }
  // Until it is read; a hidden page reads when it comes back.
  const catchUp = () => {
    clearTimeout(soon)
    again()
    if (waiting && page.visibilityState === 'visible') soon = setTimeout(catchUp, RETRY_MS)
  }
  const stopChanges = changes?.(() => {
    waiting = true
    catchUp()
  })
  const listeners: [string, () => void][] = [
    ['pointerdown', () => (pressed = true)],
    ['pointerup', () => (pressed = false)],
    ['pointercancel', () => (pressed = false)],
    ['dragstart', () => (dragging = true)],
    ['dragend', () => (dragging = false)],
    ['drop', () => (dragging = false)],
    [
      'visibilitychange',
      () => {
        // What ended while the page was away was never heard of.
        pressed = dragging = false
        again()
      },
    ],
  ]
  for (const [type, listener] of listeners) page.addEventListener(type, listener, true)
  const timer = setInterval(again, REFRESH_MS)
  return () => {
    stopChanges?.()
    clearTimeout(soon)
    clearInterval(timer)
    for (const [type, listener] of listeners) page.removeEventListener(type, listener, true)
  }
}
