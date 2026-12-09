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
      { combo: [['Click'], ['Enter']], what: 'Look at the task' },
      { combo: [['E']], what: 'Edit it, from its card or while looking at it' },
      { combo: [['Right-click'], ['Shift', 'F10']], what: 'Its menu: status, priority, due date, planned day, groups, delete; on a selected card, for all selected' },
      { combo: [['Space']], what: 'Select or unselect it' },
      { combo: [['Ctrl', 'Click'], ['Shift', 'Click']], what: 'Select more than one' },
      { combo: [['Drag']], what: 'On the Board: move it, with the other selected cards, to another column or onto Done' },
      { combo: [['Drag']], what: 'On the Dashboard: plan it, with the other selected cards, for another day' },
      { combo: [['Ctrl', 'Click'], ['Space']], what: 'On the Board: selected cards get a bar to move, group or delete them at once' },
      { combo: [['Drag'], ['Alt', '↑'], ['Alt', '↓']], what: 'On the Board, sorted Manual: reorder a task among its siblings' },
    ],
  },
  {
    title: 'Map',
    keys: [
      { combo: [['Drag']], what: 'From empty space: move around' },
      { combo: [['Click'], ['Enter']], what: 'Zoomed far out: zoom in on a group' },
      { combo: [['Shift', 'Drag']], what: 'Draw a box to select the tasks in it' },
      { combo: [['Double-click']], what: 'Select every task in a group' },
      { combo: [['Drag']], what: 'From a card: drop it on a group (or its Legend entry) to add it, with the other selected cards' },
      { combo: [['Alt']], what: 'While dropping where groups overlap: only the innermost one' },
      { combo: [['Wheel'], ['+'], ['−']], what: 'Zoom in or out' },
      { combo: [['←'], ['↑'], ['→'], ['↓']], what: 'Move around' },
      { combo: [['0']], what: 'Show everything' },
      { combo: [['F']], what: 'Show the selected tasks' },
      { combo: [['Ctrl', 'Z']], what: 'Undo the last change' },
      { combo: [['Esc']], what: 'Cancel a drag or a selection box' },
    ],
  },
  {
    title: 'Touch',
    keys: [
      { combo: [['Tap']], what: 'Open the task; while cards are selected on the Board or Map, select or unselect it' },
      { combo: [['Hold']], what: 'On the Board or Map: select or unselect a card' },
      { combo: [['Hold', 'Drag']], what: 'On the Board: move it to another column or onto Done, or reorder it when sorted Manual' },
      { combo: [['Hold', 'Drag']], what: 'On the Dashboard: plan it, with the other selected cards, for another day' },
      { combo: [['Hold', 'Drag']], what: 'On the Map: drop it on a group or its Legend entry to add it' },
      { combo: [['Swipe']], what: 'Scroll, or move around the Map' },
      { combo: [['Pinch']], what: 'Zoom the Map in or out' },
    ],
  },
  {
    title: 'Adding a task',
    keys: [
      { combo: [['Enter']], what: 'Add it and close' },
      { combo: [['Shift', 'Enter']], what: 'Add it and start another' },
      { combo: [['Ctrl', 'Enter']], what: 'Add it and open it' },
    ],
  },
  {
    title: 'Task window',
    keys: [
      { combo: [['Enter']], what: 'In the subtask box: add the subtask' },
      { combo: [['Ctrl', 'Enter']], what: 'In the note box: add the note' },
    ],
  },
  {
    title: 'Search',
    keys: [
      { combo: [['↑'], ['↓']], what: 'On the Map: go through the results' },
      { combo: [['Enter']], what: 'On the Map: show the first result' },
      { combo: [['Esc']], what: 'Close the results' },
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
