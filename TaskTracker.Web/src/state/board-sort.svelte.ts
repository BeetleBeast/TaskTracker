import type { BoardSort } from '../lib/board'
import { readStored, writeStored } from '../lib/stored'

/** The Board's order, kept in this browser. */
export const boardSort = $state({ by: readStored<BoardSort>('boardSort', ['due', 'priority', 'manual'], 'due') })

export function setBoardSort(by: BoardSort): void {
  boardSort.by = by
  writeStored('boardSort', by)
}
