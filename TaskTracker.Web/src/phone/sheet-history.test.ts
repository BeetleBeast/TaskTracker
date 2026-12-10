import { describe, expect, it } from 'vitest'
import { createSheetHistory } from './sheet-history'

// A browser's history: pushState adds an entry at once; back() leaves it later and then fires popstate.
function fakeWindow() {
  const listeners = new Set<() => void>()
  const win = {
    depth: 0,
    history: {
      pushState: () => void win.depth++,
      back: () =>
        void setTimeout(() => {
          win.depth--
          listeners.forEach((l) => l())
        }, 0),
    },
    addEventListener: (_type: 'popstate', listener: () => void) => void listeners.add(listener),
  }
  return win
}

const settle = () => new Promise((r) => setTimeout(r, 20))

describe('sheet history', () => {
  it('Back closes the open sheet', async () => {
    const win = fakeWindow()
    const sheets = createSheetHistory(win)
    let closed = 0
    sheets.enter(() => closed++)
    win.history.back()
    await settle()
    expect(closed).toBe(1)
  })

  it('closing a sheet in the app takes its history entry away again', async () => {
    const win = fakeWindow()
    const sheets = createSheetHistory(win)
    const leave = sheets.enter(() => {})
    leave()
    await settle()
    expect(win.depth).toBe(0)
  })

  it('a sheet opened as another closes stays open', async () => {
    const win = fakeWindow()
    const sheets = createSheetHistory(win)
    let secondClosed = 0
    const leaveFirst = sheets.enter(() => {})
    leaveFirst()
    sheets.enter(() => secondClosed++)
    await settle()
    expect(secondClosed).toBe(0)
    expect(win.depth).toBe(1)
  })

  it('Back after that closes the second sheet', async () => {
    const win = fakeWindow()
    const sheets = createSheetHistory(win)
    let secondClosed = 0
    sheets.enter(() => {})()
    const leaveSecond = sheets.enter(() => {
      secondClosed++
      leaveSecond()
    })
    await settle()
    win.history.back()
    await settle()
    expect(secondClosed).toBe(1)
    expect(win.depth).toBe(0)
  })

  it('closeTop closes the newest open sheet and says so', async () => {
    const win = fakeWindow()
    const sheets = createSheetHistory(win)
    const closed: string[] = []
    const leaveA = sheets.enter(() => (closed.push('a'), leaveA()))
    const leaveB = sheets.enter(() => (closed.push('b'), leaveB()))
    expect(sheets.closeTop()).toBe(true)
    expect(closed).toEqual(['b'])
    expect(sheets.closeTop()).toBe(true)
    await settle()
    expect(closed).toEqual(['b', 'a'])
    expect(sheets.closeTop()).toBe(false)
    expect(win.depth).toBe(0)
  })
})
