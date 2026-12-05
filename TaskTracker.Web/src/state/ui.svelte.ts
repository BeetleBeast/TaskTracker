import { readStored, writeStored } from '../lib/stored'

/** Whether the Map's Legend is open, and the group whose Legend entry is hovered: every view dims cards not in it. */
// Open, the Legend would cover much of a phone's Map, so there it starts folded.
// A phone held sideways is wide but short, hence the height.
const small = globalThis.matchMedia?.('(max-width: 40rem), (max-height: 30rem)').matches === true

export const ui = $state({
  keyOpen: readStored('legend', ['open', 'folded'], small ? 'folded' : 'open') === 'open',
  highlightGroupId: null as number | null,
})

/** Opens or folds the Legend, and remembers it in this browser. */
export function setKeyOpen(open: boolean): void {
  ui.keyOpen = open
  writeStored('legend', open ? 'open' : 'folded')
}
