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

export function clearSelection(): void {
  selected.clear()
}
