import type { TaskQuery } from '../api/tasks'
import { OPEN_STATUSES, type Status, type Task } from '../api/types'
import { combineQueries } from './filter'

export const BOARD_STATUSES = OPEN_STATUSES
export const PAGE_SIZE = 50

export type Column = { status: Status; items: Task[]; total: number; loading: boolean; done: boolean }

export function emptyColumn(status: Status): Column {
  return { status, items: [], total: 0, loading: false, done: false }
}

/**
 * Adds a fetched page to a column. Ids already present are skipped (the list can shift between
 * pages). A page with nothing new (empty, or all duplicates) ends paging even if `total` still
 * exceeds the items held; otherwise the offset would never advance and the caller would loop.
 */
export function appendPage(col: Column, page: { items: Task[]; total: number }): Column {
  const seen = new Set(col.items.map((t) => t.id))
  const fresh = page.items.filter((t) => !seen.has(t.id))
  const items = [...col.items, ...fresh]
  return {
    ...col,
    items,
    total: page.total,
    done: fresh.length === 0 || items.length >= page.total,
  }
}

export function nextOffset(col: Column): number {
  return col.items.length
}

export function columnQuery(status: Status, base: TaskQuery, offset: number): TaskQuery {
  return { ...base, status: [status], limit: PAGE_SIZE, offset }
}

export type ColumnState = { column: Column; failed: boolean }

/**
 * Pages one column for one filter, handing every change to `show`, starting with an empty column.
 * With `kept`, what the column showed before, nothing is shown until the first answer, which asks for
 * as many tasks again: the cards stay, and with them the focus and the scroll position.
 * It never has two requests in flight, which `appendPage` relies on. A new filter or new data needs
 * a new pager: `stop` the old one, so that its late answers are dropped.
 */
export function columnPager(
  status: Status,
  filter: TaskQuery,
  fetchPage: (query: TaskQuery) => Promise<{ items: Task[]; total: number }>,
  show: (state: ColumnState) => void,
  /** Returns true when it dealt with the error (a 401), and nothing more should be asked for. */
  handleError: (e: unknown) => boolean,
  kept?: Column,
): { next: () => Promise<void>; stop: () => void } {
  // Null when the status filter leaves this column out: it stays empty and asks for nothing.
  const base = combineQueries({ status: [status] }, filter)
  let column: Column = { ...emptyColumn(status), done: base === null }
  let stopped = false
  // How many tasks the first request asks for again; 500 is the most the API gives at once.
  let again = base ? Math.min(500, kept?.items.length ?? 0) : 0
  if (again === 0) show({ column, failed: false })

  /** Loads the next page, or retries the one that failed. */
  async function next(): Promise<void> {
    if (!base || stopped || column.loading || column.done) return
    column = { ...column, loading: true }
    if (again === 0) show({ column, failed: false })
    let failed = false
    try {
      const query = columnQuery(status, base, nextOffset(column))
      const page = await fetchPage(again > 0 ? { ...query, limit: Math.max(PAGE_SIZE, again) } : query)
      if (stopped) return
      column = { ...appendPage(column, page), loading: false }
      again = 0
    } catch (e) {
      if (stopped) return
      if (handleError(e)) {
        stopped = true
        return
      }
      console.error(`Could not load the ${status} column.`, e)
      column = { ...column, loading: false }
      again = 0
      failed = true
    }
    show({ column, failed })
  }

  return {
    next,
    stop: () => {
      stopped = true
    },
  }
}

/** How the Board orders each column: by due date (the API's default), most important first, or by hand. */
export type BoardSort = 'due' | 'priority' | 'manual'

export function sortQuery(by: BoardSort): Pick<TaskQuery, 'sort' | 'order'> {
  if (by === 'manual') return { sort: 'Rank' }
  return by === 'priority' ? { sort: 'Priority', order: 'Desc' } : {}
}
