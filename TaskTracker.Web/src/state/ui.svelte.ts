import { readStored, writeStored } from '../lib/stored'

/** Whether the Map's Legend is open, and the group whose Legend entry is hovered: every view dims cards not in it. */
export const ui = $state({
  keyOpen: readStored('legend', ['open', 'folded'], 'open') === 'open',
  highlightGroupId: null as number | null,
})

/** Opens or folds the Legend, and remembers it in this browser. */
export function setKeyOpen(open: boolean): void {
  ui.keyOpen = open
  writeStored('legend', open ? 'open' : 'folded')
}
