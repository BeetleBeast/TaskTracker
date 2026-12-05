import type { TaskQuery } from '../api/tasks'
import { OPEN_STATUSES, type Milestone } from '../api/types'
import type { Filter } from './filter'

const pad = (n: number) => String(n).padStart(2, '0')

/** `YYYY-MM-DD` from the local date fields, so it matches the user's calendar day. */
export function localDate(d: Date): string {
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`
}

/** Today through today + 6 days, inclusive, in local time. */
export function weekRange(today: Date): { from: string; to: string } {
  const end = new Date(today.getFullYear(), today.getMonth(), today.getDate() + 6)
  return { from: localDate(today), to: localDate(end) }
}

export function dashboardQueries(today: Date): {
  overdue: TaskQuery
  dueThisWeek: TaskQuery
  waiting: TaskQuery
  inProgress: TaskQuery
  overdueList: TaskQuery
  chaseUp: TaskQuery
} {
  const { from, to } = weekRange(today)
  return {
    overdue: { overdue: true },
    dueThisWeek: { status: [...OPEN_STATUSES], dueFrom: from, dueTo: to },
    waiting: { status: ['Waiting'] },
    inProgress: { status: ['InProgress'] },
    overdueList: { overdue: true, sort: 'DueDate', order: 'Asc', limit: 5 },
    chaseUp: { status: ['Waiting'], followUpTo: localDate(today), sort: 'DueDate', limit: 5 },
  }
}

export function milestonePercent(done: number, open: number): number {
  const total = done + open
  return total === 0 ? 0 : Math.round((done / total) * 100)
}

/** The milestones still to be reached, narrowed to the filtered one when there is one. */
export function openMilestones<T extends Pick<Milestone, 'id' | 'status'>>(
  milestones: readonly T[],
  milestoneId: number | null,
): T[] {
  return milestones.filter((m) => m.status !== 'Reached' && (milestoneId === null || m.id === milestoneId))
}

export type TileKey = 'overdue' | 'dueThisWeek' | 'waiting' | 'inProgress'

/** The tasks a tile counts, as the list it opens: up to 20, soonest due first. */
export function tileQuery(key: TileKey, today: Date): TaskQuery {
  return { ...dashboardQueries(today)[key], sort: 'DueDate', order: 'Asc', limit: 20 }
}

/** The filter that shows a tile's tasks on the Board. */
export function tileFilter(key: TileKey, today: Date): Partial<Filter> {
  const { from, to } = weekRange(today)
  if (key === 'overdue') return { overdue: true, dueFrom: null, dueTo: null }
  if (key === 'dueThisWeek') return { overdue: false, dueFrom: from, dueTo: to, statuses: [...OPEN_STATUSES] }
  return { statuses: [key === 'waiting' ? 'Waiting' : 'InProgress'] }
}

/**
 * Reads the Dashboard for today, and when the server cannot be reached, for the last day it was read:
 * several of its queries name the day, so offline only that day's are there.
 */
export async function withLastDay<T>(
  today: Date,
  lastDay: string | null,
  load: (day: Date) => Promise<T>,
): Promise<{ value: T; day: string }> {
  try {
    return { value: await load(today), day: localDate(today) }
  } catch (e) {
    // fetch gives a TypeError when there is no answer at all.
    const [year, month, date] = (lastDay ?? '').split('-').map(Number)
    if (!(e instanceof TypeError) || !date || lastDay === localDate(today)) throw e
    try {
      return { value: await load(new Date(year, month - 1, date)), day: lastDay! }
    } catch {
      throw e
    }
  }
}
