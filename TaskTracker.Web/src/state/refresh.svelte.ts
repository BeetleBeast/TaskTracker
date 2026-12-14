import { isTextEntry } from '../lib/group-map/drag'
import { popover } from './popover.svelte'
import { menu } from './task-menu.svelte'

// Nothing is pushed to the page, so what others change in a shared project shows when it is read again.

export const REFRESH_MS = 60_000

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
 * Calls `reload` every minute while the page is visible, and when it becomes visible again, unless `busy()` or
 * something is being pressed or dragged. Returns what stops it.
 */
export function startRefresh(
  { reload, busy }: { reload: () => unknown; busy: () => boolean },
  page: Page = document,
): () => void {
  let pressed = false
  let dragging = false
  const again = () => {
    if (page.visibilityState === 'visible' && !pressed && !dragging && !busy()) void reload()
  }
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
    clearInterval(timer)
    for (const [type, listener] of listeners) page.removeEventListener(type, listener, true)
  }
}
