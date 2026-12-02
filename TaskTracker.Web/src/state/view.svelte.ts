import { parseView, viewHash, type View } from '../lib/view'

export const view = $state<{ current: View }>({ current: parseView(globalThis.location?.hash ?? '') })

export function goTo(v: View): void {
  location.hash = viewHash(v)
}

if (typeof window !== 'undefined') {
  window.addEventListener('hashchange', () => {
    view.current = parseView(location.hash)
  })
}
