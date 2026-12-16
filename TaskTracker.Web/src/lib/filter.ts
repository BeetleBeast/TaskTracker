import { t } from '../i18n'
import { OPEN_STATUSES, type Status } from '../api/types'
import type { TaskQuery } from '../api/tasks'
import { localDate } from './dashboard'
import { dayLabel } from './day-picks'
import { STATUS_LABELS } from './status'

export type Filter = {
  search: string
  statuses: Status[]
  groupIds: number[]
  milestoneId: number | null
  dueFrom: string | null
  dueTo: string | null
  /** Only open tasks whose due time has passed. */
  overdue: boolean
  /** Only tasks with this priority or higher; tasks without one are left out. */
  minPriority: number | null
}

/** How long views wait for a pause in typing before they reload for a new search. */
export const SEARCH_DEBOUNCE_MS = 300

/**
 * Times a view's loads: only a changed search waits for a pause in typing, anything else loads at once.
 * `delay` says how long to wait before loading `query`; call `loaded` when that load starts.
 */
export function searchDebounce(initialSearch: string): {
  delay: (query: TaskQuery) => number
  loaded: (query: TaskQuery) => void
} {
  let searched = initialSearch.trim()
  return {
    delay: (query) => ((query.search ?? '') === searched ? 0 : SEARCH_DEBOUNCE_MS),
    loaded: (query) => {
      searched = query.search ?? ''
    },
  }
}

export const emptyFilter: Filter = {
  search: '',
  statuses: [],
  groupIds: [],
  milestoneId: null,
  dueFrom: null,
  dueTo: null,
  overdue: false,
  minPriority: null,
}

/** Turns the filter into API query parameters, leaving out anything that is not set. */
export function toTaskQuery(f: Filter): TaskQuery {
  const query: TaskQuery = {}
  const search = f.search.trim()
  if (search) query.search = search
  if (f.statuses.length > 0) query.status = f.statuses
  if (f.groupIds.length > 0) query.groupId = f.groupIds
  if (f.milestoneId !== null) query.milestoneId = f.milestoneId
  if (f.dueFrom) query.dueFrom = f.dueFrom
  if (f.dueTo) query.dueTo = f.dueTo
  if (f.overdue) query.overdue = true
  if (f.minPriority !== null) query.minPriority = f.minPriority
  return query
}

export function isFilterActive(f: Filter): boolean {
  return Object.keys(toTaskQuery(f)).length > 0
}

/**
 * Narrows a view's query by the shared filter's query. The two can set the same fields, so spreading
 * one over the other would drop the filter: statuses and due ranges are intersected, the group ids of
 * both are sent (the API matches tasks in all of them), and the rest combine with AND, as in the API.
 * Returns null when nothing can match, so no request is needed.
 */
export function combineQueries(view: TaskQuery, filter: TaskQuery): TaskQuery | null {
  // A task has one milestone, so asking for two different ones matches nothing.
  if (view.milestoneId !== undefined && filter.milestoneId !== undefined && view.milestoneId !== filter.milestoneId) {
    return null
  }
  const query: TaskQuery = { ...filter, ...view }

  if (view.groupId && filter.groupId) query.groupId = [...new Set([...view.groupId, ...filter.groupId])]

  if (filter.status) {
    // An overdue query names no statuses, but only open tasks can match it.
    const allowed = view.status ?? (view.overdue ? OPEN_STATUSES : undefined)
    const status = allowed ? filter.status.filter((s) => allowed.includes(s)) : filter.status
    if (status.length === 0) return null
    query.status = [...status]
  }

  // `YYYY-MM-DD` sorts as text: the later start and the earlier end win.
  const from = [view.dueFrom, filter.dueFrom].filter((d) => d !== undefined).sort().at(-1)
  const to = [view.dueTo, filter.dueTo].filter((d) => d !== undefined).sort()[0]
  if (from && to && from > to) return null
  if (from) query.dueFrom = from
  if (to) query.dueTo = to

  return query
}

/** What a Due preset sets in the filter. */
export type DueSet = Pick<Filter, 'overdue' | 'dueFrom' | 'dueTo'>

const plusDays = (d: Date, days: number) => new Date(d.getFullYear(), d.getMonth(), d.getDate() + days)

export function duePresets(today: Date): { label: string; set: DueSet }[] {
  const from = localDate(today)
  return [
    { label: t.shell.filter.overdue, set: { overdue: true, dueFrom: null, dueTo: null } },
    { label: t.shell.filter.dueThisWeek, set: { overdue: false, dueFrom: from, dueTo: localDate(plusDays(today, 6)) } },
    { label: t.shell.filter.next30, set: { overdue: false, dueFrom: from, dueTo: localDate(plusDays(today, 29)) } },
  ]
}

/** The Due chip's value: a preset's name, or the range; `''` when nothing is set. */
export function dueLabel(f: Filter, today = new Date()): string {
  const preset = duePresets(today).find(
    ({ set }) => set.overdue === f.overdue && set.dueFrom === f.dueFrom && set.dueTo === f.dueTo,
  )
  if (preset) return preset.label
  const from = f.dueFrom ? dayLabel(f.dueFrom, today) : ''
  const to = f.dueTo ? dayLabel(f.dueTo, today) : ''
  if (from && to) return `${from} – ${to}`
  if (from) return t.shell.filter.fromDay(from)
  if (to) return t.shell.filter.untilDay(to)
  return f.overdue ? t.shell.filter.overdue : ''
}

/** The Status chip's value. */
export function statusLabel(statuses: readonly Status[]): string {
  if (statuses.length > 2) return t.shell.filter.statusCount(statuses.length)
  return statuses.map((s) => STATUS_LABELS[s]).join(', ')
}
