// The app's keyboard shortcuts, for the `?` window and the tips shown over buttons that have one.

import { t } from '../i18n'

/** Alternatives, each the keys pressed together: [['Ctrl', 'K']] or [['+'], ['−']]. */
export type Combo = string[][]

export type ShortcutGroup = { title: string; keys: { combo: Combo; what: string }[] }

const { keys: key, sections, what } = t.shortcuts

export const SHORTCUTS: ShortcutGroup[] = [
  {
    title: sections.anywhere,
    keys: [
      { combo: [['Ctrl', 'K']], what: what.searchTasks },
      { combo: [['N']], what: what.newTask },
      { combo: [['G']], what: what.newGroup },
      { combo: [['M']], what: what.newMilestone },
      { combo: [['?']], what: what.show },
      { combo: [['Esc']], what: what.closeOrClear },
    ],
  },
  {
    title: sections.cards,
    keys: [
      { combo: [[key.click], ['Enter']], what: what.look },
      { combo: [['E']], what: what.edit },
      { combo: [[key.rightClick], ['Shift', 'F10']], what: what.menu },
      { combo: [[key.space]], what: what.select },
      { combo: [['Ctrl', key.click], ['Shift', key.click]], what: what.selectMore },
      { combo: [[key.drag]], what: what.boardMove },
      { combo: [[key.drag]], what: what.holdDashboard },
      { combo: [['Ctrl', key.click], [key.space]], what: what.boardBar },
      { combo: [[key.drag], ['Alt', '↑'], ['Alt', '↓']], what: what.boardReorder },
    ],
  },
  {
    title: sections.map,
    keys: [
      { combo: [[key.drag]], what: what.mapPan },
      { combo: [[key.click], ['Enter']], what: what.mapZoomGroup },
      { combo: [['Shift', key.drag]], what: what.mapBox },
      { combo: [[key.doubleClick]], what: what.mapSelectGroup },
      { combo: [[key.drag]], what: what.mapDrop },
      { combo: [['Alt']], what: what.mapInnermost },
      { combo: [[key.wheel], ['+'], ['−']], what: what.zoom },
      { combo: [['←'], ['↑'], ['→'], ['↓']], what: what.moveAround },
      { combo: [['0']], what: what.showAll },
      { combo: [['F']], what: what.showSelected },
      { combo: [['Ctrl', 'Z']], what: what.undo },
      { combo: [['Esc']], what: what.cancelDrag },
    ],
  },
  {
    title: sections.touch,
    keys: [
      { combo: [[key.tap]], what: what.tap },
      { combo: [[key.hold]], what: what.holdSelect },
      { combo: [[key.hold, key.drag]], what: what.holdBoard },
      { combo: [[key.hold, key.drag]], what: what.holdDashboard },
      { combo: [[key.hold, key.drag]], what: what.holdMap },
      { combo: [[key.swipe]], what: what.swipe },
      { combo: [[key.pinch]], what: what.pinch },
    ],
  },
  {
    title: sections.adding,
    keys: [
      { combo: [['Enter']], what: what.addClose },
      { combo: [['Shift', 'Enter']], what: what.addAnother },
      { combo: [['Ctrl', 'Enter']], what: what.addOpen },
    ],
  },
  {
    title: sections.window,
    keys: [
      { combo: [['Enter']], what: what.addSubtask },
      { combo: [['Ctrl', 'Enter']], what: what.addNote },
    ],
  },
  {
    title: sections.search,
    keys: [
      { combo: [['↑'], ['↓']], what: what.resultsMove },
      { combo: [['Enter']], what: what.resultsFirst },
      { combo: [['Esc']], what: what.resultsClose },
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
  ' ': key.space,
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
