import { readStored, writeStored } from '../lib/stored'

export const THEMES = ['system', 'light', 'dark'] as const
export type Theme = (typeof THEMES)[number]

export const THEME_LABELS: Record<Theme, string> = { system: 'Same as the system', light: 'Light', dark: 'Dark' }

/** The chosen theme. app.css reads it from the page's data-theme; none means the system's. */
export const theme = $state({ choice: readStored<Theme>('theme', THEMES, 'system') })

function apply(choice: Theme): void {
  const root = globalThis.document?.documentElement
  if (!root) return
  if (choice === 'system') delete root.dataset.theme
  else root.dataset.theme = choice
}

// Before the app is drawn, so a chosen theme does not flash the system's first.
apply(theme.choice)

export function chooseTheme(choice: Theme): void {
  theme.choice = choice
  apply(choice)
  writeStored('theme', choice)
}
