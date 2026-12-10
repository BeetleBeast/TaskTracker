import type { Tab } from './app-state.svelte'

export type BackAction = 'done' | 'history' | 'week' | 'leave'

/** What Android's Back does, after it has tried to close a sheet: as in other apps, it leaves from the start screen. */
export function backAction(state: { closedSheet: boolean; tab: Tab; canGoBack: boolean }): BackAction {
  if (state.closedSheet) return 'done'
  if (state.canGoBack) return 'history'
  return state.tab === 'week' ? 'leave' : 'week'
}
