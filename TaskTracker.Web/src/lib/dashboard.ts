import type { TaskQuery } from '../api/tasks'
import { OPEN_STATUSES, type Milestone, type Task } from '../api/types'
import { combineQueries } from './filter'
import { daysBetween, plannedDay, weekDays } from './week'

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

/**
 * The requests that find every open task that can sit in the week from today, `offset` weeks on: planned,
 * due or chased up in it, and the overdue ones. This week also asks for what was planned or due for a day
 * that has passed, which sits on Today.
 */
export function weekQueries(today: Date, offset: number): TaskQuery[] {
  const days = weekDays(today, offset)
  const [from, to] = [days[0], days[6]]
  const open: TaskQuery = { status: [...OPEN_STATUSES], sort: 'DueDate', limit: 500 }
  const waiting: TaskQuery = { status: ['Waiting'], sort: 'DueDate', limit: 500 }
  const queries: TaskQuery[] = [
    { ...open, scheduledFrom: from, scheduledTo: to },
    { ...open, dueFrom: from, dueTo: to },
    { ...waiting, followUpFrom: from, followUpTo: to },
    { ...open, overdue: true },
  ]
  if (offset === 0) {
    const yesterday = weekDays(today, -1)[6]
    queries.push({ ...open, scheduledTo: yesterday }, { ...waiting, followUpTo: yesterday })
  }
  return queries
}

/**
 * The open tasks with no day to be shown on. The API cannot filter for "no date", but it lists the dated
 * ones first, so: count the dated ones, and read on from there. `narrow` is the search and filter.
 * `hidden` is how many the request could not return.
 */
export async function loadUndated(
  narrow: TaskQuery,
  count: (q: TaskQuery) => Promise<number>,
  list: (q: TaskQuery) => Promise<{ items: Task[]; total: number }>,
): Promise<{ tasks: Task[]; hidden: number }> {
  const open: TaskQuery = { status: [...OPEN_STATUSES], sort: 'DueDate' }
  const datedQuery = combineQueries({ ...open, dueFrom: '0001-01-01' }, narrow)
  if (!datedQuery) return { tasks: [], hidden: 0 }
  const dated = await count(datedQuery)
  const query = combineQueries({ ...open, offset: dated, limit: 500 }, narrow)
  if (!query) return { tasks: [], hidden: 0 }
  const { items, total } = await list(query)
  return { tasks: items.filter((task) => plannedDay(task) === null), hidden: Math.max(0, total - dated - items.length) }
}

/** How long to a milestone's target day: "3 days left", "due today" or "2 days late". */
export function milestoneDays(targetDate: string | null, today: Date): string | null {
  if (!targetDate) return null
  const days = daysBetween(localDate(today), targetDate.slice(0, 10))
  if (days === 0) return 'due today'
  const n = Math.abs(days)
  return `${n} ${n === 1 ? 'day' : 'days'} ${days > 0 ? 'left' : 'late'}`
}

/** How many tasks the No date card shows before "Show all". */
export const UNDATED_FEW = 8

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
