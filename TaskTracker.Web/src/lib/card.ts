/**
 * Whether a click is the second or a later one of a double click. A button whose first click takes it
 * away must ignore those, as they land on whatever has moved into its place.
 */
export const isRepeatClick = (event: Pick<MouseEvent, 'detail'>): boolean => event.detail > 1

/**
 * What a key does on a focused task card. Enter opens it, or selects it where there is nothing to open;
 * Space selects it; E edits it. 'repeat' is a held key: still the card's, so that the page does not
 * scroll, but it does nothing more. Null for a key the card leaves alone.
 */
export function cardKeyAction(
  key: string,
  repeat: boolean,
  can: { open: boolean; select: boolean; edit?: boolean },
): 'open' | 'select' | 'edit' | 'repeat' | null {
  const open = key === 'Enter' && can.open
  const select = !open && (key === 'Enter' || key === ' ') && can.select
  const edit = (key === 'e' || key === 'E') && can.edit === true
  if (!open && !select && !edit) return null
  return repeat ? 'repeat' : open ? 'open' : select ? 'select' : 'edit'
}

/**
 * What a click on a task card does: it opens the task, or with Ctrl, Cmd or Shift selects it. Where
 * there is nothing to open, every click selects. `touchSelecting`: a finger tapped while cards are
 * selected, where a tap adds or removes one, as there is no Ctrl to hold.
 */
export function cardClickAction(
  event: Pick<MouseEvent, 'ctrlKey' | 'metaKey' | 'shiftKey'>,
  can: { open: boolean; select: boolean },
  touchSelecting = false,
): 'open' | 'select' | 'toggle' | null {
  const modified = event.ctrlKey || event.metaKey || event.shiftKey
  if (touchSelecting && can.select) return 'toggle'
  if (can.open && !modified) return 'open'
  return can.select ? 'select' : null
}
