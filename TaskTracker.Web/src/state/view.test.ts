import { beforeEach, describe, expect, it, vi } from 'vitest'
import { filter, resetFilter } from './filter.svelte'
import { followAddress, goTo, reloadForNextUser, view, writeAddress } from './view.svelte'

/** A location and history that record what is done to the address. */
function page(hash: string) {
  const location = { hash, reload: vi.fn() }
  const history = {
    state: null,
    replaceState: vi.fn((_state: unknown, _title: string, url?: string | URL | null) => void (location.hash = String(url))),
  }
  return { location, history }
}

beforeEach(() => {
  resetFilter()
  view.current = 'dashboard'
})

describe('followAddress', () => {
  it('shows the view and the filter the address holds', () => {
    followAddress('#/board?status=ToDo&group=4')
    expect(view.current).toBe('board')
    expect(filter.statuses).toEqual(['ToDo'])
    expect(filter.groupIds).toEqual([4])
  })

  it('takes the filter away for an address without one', () => {
    filter.search = 'plants'
    followAddress('#/groups')
    expect(view.current).toBe('groups')
    expect(filter.search).toBe('')
  })

  it('leaves the filter alone when the address already says the same', () => {
    filter.search = 'plants '
    filter.groupIds = [4]
    const groups = filter.groupIds
    followAddress('#/board?q=plants&group=4')
    // Untouched, so a space just typed stays and nothing that follows the filter starts again.
    expect(filter.search).toBe('plants ')
    expect(filter.groupIds).toBe(groups)
  })
})

describe('writeAddress', () => {
  it('puts the filter into the address, without a new history entry', () => {
    const { location, history } = page('#/board')
    filter.statuses = ['Waiting']
    writeAddress(location, history)
    expect(location.hash).toBe('#/board?status=Waiting')
    expect(history.replaceState).toHaveBeenCalledOnce()
  })

  it('does nothing while the address already says it', () => {
    const { location, history } = page('#/groups')
    writeAddress(location, history)
    expect(history.replaceState).not.toHaveBeenCalled()
  })

  it('keeps the view the address names, which can be ahead of the one shown', () => {
    const { location, history } = page('#/board')
    view.current = 'dashboard'
    filter.minPriority = 8
    writeAddress(location, history)
    expect(location.hash).toBe('#/board?priority=8')
  })

  it('lives with a browser that refuses to change the address', () => {
    const { location, history } = page('#/board')
    history.replaceState.mockImplementation(() => {
      throw new Error('SecurityError')
    })
    filter.minPriority = 8
    expect(() => writeAddress(location, history)).not.toThrow()
  })
})

describe('goTo', () => {
  it('takes the filter to the other view', () => {
    const location = { hash: '#/dashboard' }
    vi.stubGlobal('location', location)
    filter.groupIds = [2, 3]
    goTo('board')
    expect(location.hash).toBe('#/board?group=2,3')
    vi.unstubAllGlobals()
  })
})

describe('reloadForNextUser', () => {
  it('takes the last user’s filter out of the address before reloading', () => {
    const { location, history } = page('#/board?q=secret')
    filter.search = 'secret'
    reloadForNextUser(location, history)
    expect(location.hash).toBe('#/board')
    expect(filter.search).toBe('')
    expect(location.reload).toHaveBeenCalledOnce()
    expect(history.replaceState.mock.invocationCallOrder[0]).toBeLessThan(location.reload.mock.invocationCallOrder[0])
  })
})
