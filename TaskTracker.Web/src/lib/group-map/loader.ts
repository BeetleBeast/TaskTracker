import type { TaskQuery } from '../../api/tasks'
import { OPEN_STATUSES } from '../../api/types'
import { combineQueries } from '../filter'
import { NO_GROUP } from './regions'
import type { Lod } from './viewport'

/** Tasks asked for in one request. */
export const GROUP_PAGE = 100
/** How many of the newest tasks the overlap hints are taken from. */
export const SAMPLE_SIZE = 300
/** Tasks far out of view are dropped only when more than this many are loaded. */
export const EVICT_ABOVE = 1500
/**
 * Most pages to load for NO_GROUP. The API cannot ask for tasks without a group, so its pages hold
 * every task, and the ungrouped ones may be few and far between.
 */
export const NO_GROUP_MAX_PAGES = 10
/** Most pages to load for one group; the map only counts the tasks after them. */
export const MAX_GROUP_PAGES = 10

/** How far one group's tasks are loaded. `loaded` counts what the API sent, so it is the next offset. */
export type Cursor = { loaded: number; total: number | null; loading: boolean }

/** One page of the open top-level tasks. */
function mapView(order: 'Asc' | 'Desc', offset: number): TaskQuery {
  return { status: [...OPEN_STATUSES], topLevel: true, sort: 'CreatedAt', order, limit: GROUP_PAGE, offset }
}

/**
 * The next page of a group's tasks under the shared filter's query, or null when the filter excludes
 * them all. For NO_GROUP the query names no group: the caller keeps only the tasks whose `groupIds`
 * is empty.
 */
export function groupPageQuery(groupId: number, base: TaskQuery, offset: number): TaskQuery | null {
  const view = mapView('Asc', offset)
  if (groupId !== NO_GROUP) return combineQueries({ ...view, groupId: [groupId] }, base)
  // A task without a group is never in the groups a filter names.
  return base.groupId?.length ? null : combineQueries(view, base)
}

/** A page of the newest tasks, for the overlap hints; null when the filter excludes them all. */
export function sampleQuery(base: TaskQuery, offset: number): TaskQuery | null {
  return combineQueries(mapView('Desc', offset), base)
}

const isComplete = (c: Cursor) => c.total !== null && c.loaded >= c.total

/**
 * The groups to start loading a page for now: visible ones, in the order given, that are neither
 * loading nor complete. Loads already running, in view or not, count towards `maxConcurrent`. Nothing
 * is loaded for the overview, which draws no cards.
 */
export function nextLoads(
  visible: number[],
  cursors: ReadonlyMap<number, Cursor>,
  lod: Lod,
  maxConcurrent: number,
): number[] {
  if (lod === 'overview') return []
  const running = [...cursors.values()].filter((c) => c.loading).length
  const waiting = [...new Set(visible)].filter((id) => {
    const c = cursors.get(id)
    return !c || (!c.loading && !isComplete(c))
  })
  return waiting.slice(0, Math.max(0, maxConcurrent - running))
}

/** The cursor after a page arrived. An empty page ends the group, whatever total it names. */
export function applyPage(c: Cursor, page: { items: unknown[]; total: number }): Cursor {
  const loaded = c.loaded + page.items.length
  return { loaded, total: page.items.length === 0 ? loaded : page.total, loading: false }
}
