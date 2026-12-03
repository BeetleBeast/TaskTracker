import { SvelteSet } from 'svelte/reactivity'

export const selected = new SvelteSet<number>()

/** Replaces the selection with just this id. */
export function select(id: number): void {
  selected.clear()
  selected.add(id)
}

export function toggle(id: number): void {
  if (selected.has(id)) selected.delete(id)
  else selected.add(id)
}

/** A click on a card: with Ctrl, Cmd or Shift it adds or removes that card, otherwise it replaces the selection. */
export function selectOnClick(id: number, event: Pick<MouseEvent, 'ctrlKey' | 'metaKey' | 'shiftKey'>): void {
  if (event.ctrlKey || event.metaKey || event.shiftKey) toggle(id)
  else select(id)
}

export function selectMany(ids: number[]): void {
  for (const id of ids) selected.add(id)
}

/**
 * Escape clears the selection, unless something else has used the key (`handled`), a popover is open,
 * or the user is typing.
 */
export function clearOnEscape(
  event: Pick<KeyboardEvent, 'key' | 'defaultPrevented'>,
  where: { typing: boolean; popover: boolean },
): void {
  if (event.key !== 'Escape' || event.defaultPrevented || where.typing || where.popover) return
  selected.clear()
}

export function clearSelection(): void {
  selected.clear()
}
