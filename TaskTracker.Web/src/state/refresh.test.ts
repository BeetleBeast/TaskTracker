import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { REFRESH_MS, startRefresh } from './refresh.svelte'

/** A page that only knows whether it is visible and who listens. */
function fakePage() {
  const listeners = new Map<string, Set<() => void>>()
  return {
    visibilityState: 'visible' as DocumentVisibilityState,
    addEventListener(type: string, listener: () => void) {
      if (!listeners.has(type)) listeners.set(type, new Set())
      listeners.get(type)!.add(listener)
    },
    removeEventListener: (type: string, listener: () => void) => void listeners.get(type)?.delete(listener),
    fire: (type: string) => listeners.get(type)?.forEach((listener) => listener()),
  }
}

beforeEach(() => void vi.useFakeTimers())
afterEach(() => void vi.useRealTimers())

describe('startRefresh', () => {
  it('Reloads_each_minute_and_on_return_but_never_while_busy', () => {
    const page = fakePage()
    const reload = vi.fn()
    let busy = false
    const stop = startRefresh({ reload, busy: () => busy }, page)

    vi.advanceTimersByTime(REFRESH_MS * 2)
    expect(reload).toHaveBeenCalledTimes(2)

    busy = true
    vi.advanceTimersByTime(REFRESH_MS)
    page.fire('visibilitychange')
    expect(reload).toHaveBeenCalledTimes(2)

    busy = false
    page.visibilityState = 'hidden'
    vi.advanceTimersByTime(REFRESH_MS)
    page.fire('visibilitychange')
    expect(reload).toHaveBeenCalledTimes(2)

    page.visibilityState = 'visible'
    page.fire('visibilitychange')
    expect(reload).toHaveBeenCalledTimes(3)

    stop()
    vi.advanceTimersByTime(REFRESH_MS)
    page.fire('visibilitychange')
    expect(reload).toHaveBeenCalledTimes(3)
  })

  it('waits while a pointer is down or a card is being dragged', () => {
    const page = fakePage()
    const reload = vi.fn()
    const stop = startRefresh({ reload, busy: () => false }, page)

    page.fire('pointerdown')
    vi.advanceTimersByTime(REFRESH_MS)
    expect(reload).not.toHaveBeenCalled()
    page.fire('pointerup')

    // A native drag: the browser ends the pointer as the drag begins.
    page.fire('pointerdown')
    page.fire('dragstart')
    page.fire('pointercancel')
    vi.advanceTimersByTime(REFRESH_MS)
    expect(reload).not.toHaveBeenCalled()
    page.fire('dragend')

    vi.advanceTimersByTime(REFRESH_MS)
    expect(reload).toHaveBeenCalledTimes(1)
    stop()
  })
})
