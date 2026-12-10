import { describe, expect, it } from 'vitest'
import { backAction } from './back'

describe('backAction', () => {
  it('closes an open sheet first', () => {
    expect(backAction({ closedSheet: true, tab: 'all', canGoBack: true })).toBe('done')
  })

  it('then goes back in the page, as the full web app may have moved on', () => {
    expect(backAction({ closedSheet: false, tab: 'all', canGoBack: true })).toBe('history')
  })

  it('then returns to the Week from another tab', () => {
    expect(backAction({ closedSheet: false, tab: 'progress', canGoBack: false })).toBe('week')
  })

  it('on the Week with nothing open, leaves the app', () => {
    expect(backAction({ closedSheet: false, tab: 'week', canGoBack: false })).toBe('leave')
  })
})
