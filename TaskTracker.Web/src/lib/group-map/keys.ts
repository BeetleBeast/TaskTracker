import { union, type Rect } from './geometry'
import { CARD, type Placed } from './place-tasks'

// The map's keyboard shortcuts.

export type Shortcut = 'addToGroup' | 'fitSelection' | 'camera'

const ZOOM_KEYS = ['0', '+', '=', '-', '_']
const ARROW_KEYS = ['ArrowLeft', 'ArrowRight', 'ArrowUp', 'ArrowDown']

/**
 * The shortcut a key press is, if any. None while typing in a field, with a popover or menu open, or
 * with Ctrl, Meta or Alt held (those belong to the browser). The arrows work only where `onMap`: on
 * the map or with nothing focused, as elsewhere they scroll.
 */
export function mapShortcut(
  event: Pick<KeyboardEvent, 'key' | 'ctrlKey' | 'metaKey' | 'altKey' | 'repeat'>,
  where: { typing: boolean; overlay: boolean; onMap: boolean },
): Shortcut | null {
  if (where.typing || where.overlay || event.ctrlKey || event.metaKey || event.altKey) return null
  const letter = event.key.toLowerCase()
  if (letter === 'g' || letter === 'f') {
    if (event.repeat) return null
    return letter === 'g' ? 'addToGroup' : 'fitSelection'
  }
  if (ZOOM_KEYS.includes(event.key)) return 'camera'
  return ARROW_KEYS.includes(event.key) && where.onMap ? 'camera' : null
}

/** The box around the selected tasks' cards, or null when none of them has one. */
export function selectionBounds(placed: readonly Placed[], selected: ReadonlySet<number>): Rect | null {
  const boxes = placed.filter((p) => selected.has(p.id)).map((p) => ({ x: p.x, y: p.y, w: CARD.w, h: CARD.h }))
  return boxes.length > 0 ? union(boxes) : null
}
