export type View = 'dashboard' | 'board' | 'groups'

export const VIEWS: readonly View[] = ['dashboard', 'board', 'groups']

/** Reads the view from a location hash such as `#/board`. Unknown or empty hashes give the dashboard. */
export function parseView(hash: string): View {
  const name = hash.match(/^#\/([^/?]*)/)?.[1]
  return VIEWS.find((view) => view === name) ?? 'dashboard'
}

export function viewHash(view: View): string {
  return `#/${view}`
}
