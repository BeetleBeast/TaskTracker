// Android's Back closes the open sheet: while a sheet is open there is one extra history entry, which Back takes
// away. All sheets share that one entry. Closing a sheet in the app goes back a tick later, so a sheet that opens
// as another closes (the outbox list handing over to the Add sheet) keeps the entry instead of being closed by the
// late popstate.

type HistoryWindow = {
  history: { pushState(data: unknown, unused: string): void; back(): void }
  addEventListener(type: 'popstate', listener: () => void): void
}

export function createSheetHistory(win: HistoryWindow) {
  /** How to close each open sheet, the newest last. */
  const open: (() => void)[] = []
  let pushed = false
  let leaving: ReturnType<typeof setTimeout> | undefined

  win.addEventListener('popstate', () => {
    // Our own back() after a close in the app: nothing is open any more.
    if (!pushed) return
    pushed = false
    open.at(-1)?.()
  })

  return {
    /**
     * Closes the newest open sheet; false when none is open. For Android's Back button (native.ts): the WebView's
     * own Back skips history entries added without a tap, such as a sheet opened from the "Add task" shortcut.
     */
    closeTop(): boolean {
      const close = open.at(-1)
      close?.()
      return close !== undefined
    },

    /** Call when a sheet opens; returns what to call when it closes. */
    enter(close: () => void): () => void {
      clearTimeout(leaving)
      open.push(close)
      if (!pushed) {
        win.history.pushState({ sheet: true }, '')
        pushed = true
      }
      let left = false
      return () => {
        if (left) return
        left = true
        open.splice(open.indexOf(close), 1)
        clearTimeout(leaving)
        leaving = setTimeout(() => {
          if (open.length > 0) {
            // Back closed one of two: the other needs an entry of its own again.
            if (!pushed) win.history.pushState({ sheet: true }, '')
            pushed = true
          } else if (pushed) {
            pushed = false
            win.history.back()
          }
        }, 0)
      }
    },
  }
}

let shared: ReturnType<typeof createSheetHistory> | undefined

/** The app's one sheet history, made on first use (there is no window while rendering on the server). */
export function sheetHistory(): ReturnType<typeof createSheetHistory> {
  shared ??= createSheetHistory(window)
  return shared
}
