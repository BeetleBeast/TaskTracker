import { addressOf, filterFromAddress } from '../lib/address'
import { parseView, type View } from '../lib/view'
import { filter, resetFilter } from './filter.svelte'

// The address holds the view and the filter. Opening or going back to an address shows what it says;
// changing the filter rewrites the address in place, so that only a change of view adds to the history.

export const view = $state<{ current: View }>({ current: 'dashboard' })

/** Shows the view and the filter of `hash`. */
export function followAddress(hash: string): void {
  view.current = parseView(hash)
  const next = filterFromAddress(hash)
  // Only a different filter: assigning the same one again would restart what follows it, such as a
  // search on the Map.
  if (addressOf(view.current, next) !== addressOf(view.current, filter)) Object.assign(filter, next)
}

type Page = { location: Pick<Location, 'hash'>; history: Pick<History, 'state' | 'replaceState'> }

/** Brings the address up to date with the filter. */
export function writeAddress(location: Page['location'] = globalThis.location, history: Page['history'] = globalThis.history): void {
  // The view comes from the address: right after goTo it is ahead of view.current.
  const next = addressOf(parseView(location.hash), filter)
  if (next === location.hash) return
  try {
    history.replaceState(history.state, '', next)
  } catch {
    // Safari refuses more than 100 of these in half a minute. The next change writes it.
  }
}

export function goTo(v: View): void {
  location.hash = addressOf(v, filter)
}

/** Reloads without the filter, which may hold what the last user searched for. */
export function reloadForNextUser(
  location: Pick<Location, 'hash' | 'reload'> = globalThis.location,
  history: Page['history'] = globalThis.history,
): void {
  resetFilter()
  writeAddress(location, history)
  location.reload()
}

if (typeof window !== 'undefined') {
  followAddress(location.hash)
  window.addEventListener('hashchange', () => followAddress(location.hash))
}
