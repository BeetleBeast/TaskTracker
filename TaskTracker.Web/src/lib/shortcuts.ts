// The app's keyboard shortcuts, for the `?` window and the tips shown over buttons that have one.

/** Alternatives, each the keys pressed together: [['Ctrl', 'K']] or [['+'], ['−']]. */
export type Combo = string[][]

export type ShortcutGroup = { title: string; keys: { combo: Combo; what: string }[] }

export const SHORTCUTS: ShortcutGroup[] = [
  {
    title: 'Anywhere',
    keys: [
      { combo: [['Ctrl', 'K']], what: 'Search tasks' },
      { combo: [['N']], what: 'New task' },
      { combo: [['G']], what: 'New group (on the Map: add the selected tasks to a group)' },
      { combo: [['M']], what: 'New milestone' },
      { combo: [['?']], what: 'Show these shortcuts' },
      { combo: [['Esc']], what: 'Close a window, or clear the selection' },
    ],
  },
  {
    title: 'Task cards',
    keys: [
      { combo: [['Enter']], what: 'Open the task' },
      { combo: [['Space']], what: 'Select or unselect it' },
      { combo: [['Ctrl', 'Click'], ['Shift', 'Click']], what: 'Select more than one' },
    ],
  },
  {
    title: 'Map',
    keys: [
      { combo: [['←'], ['↑'], ['→'], ['↓']], what: 'Move around' },
      { combo: [['+'], ['−']], what: 'Zoom in or out' },
      { combo: [['0']], what: 'Show everything' },
      { combo: [['F']], what: 'Show the selected tasks' },
      { combo: [['Ctrl', 'Z']], what: 'Undo the last change' },
      { combo: [['Esc']], what: 'Cancel a drag' },
    ],
  },
]

const KEY_NAMES: Record<string, string> = {
  Control: 'Ctrl',
  Meta: 'Cmd',
  Escape: 'Esc',
  ArrowLeft: '←',
  ArrowRight: '→',
  ArrowUp: '↑',
  ArrowDown: '↓',
  ' ': 'Space',
}

/**
 * The keys an aria-keyshortcuts value stands for, as shown to people. Its alternatives are separated by
 * spaces, the keys of one by "+" ("Control+K", "Shift+?"); a lone "+" is the plus key.
 */
export function comboOf(ariaKeyShortcuts: string): Combo {
  return ariaKeyShortcuts
    .trim()
    .split(/\s+/)
    .filter(Boolean)
    .map((alt) => (alt === '+' ? ['+'] : alt.split('+').map((key) => KEY_NAMES[key] ?? (key.length === 1 ? key.toUpperCase() : key))))
}

/**
 * What a hover tip calls an element: its aria-label, else its title, else its text. A leading "+" (as in
 * "+ New task") is left out: the tip names the action.
 */
export function tipName(el: { ariaLabel: string | null; title: string | null; text: string }): string {
  const name = [el.ariaLabel, el.title, el.text].map((s) => (s ?? '').trim()).find((s) => s !== '') ?? ''
  return name.replace(/^\+\s*/, '')
}
