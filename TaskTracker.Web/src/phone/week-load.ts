// The Week screen's data: the week from the server (the same requests as the desktop Dashboard), or the last copy of
// it when the server is out of reach, plus the tasks still waiting in the outbox, so what was just added shows.

import { UnauthorizedError } from '../api/client'
import type { TaskQuery } from '../api/tasks'
import type { Task } from '../api/types'
import { loadUndated, weekQueries } from '../lib/dashboard'
import { arrangeWeek, placementOf, type Week } from '../lib/week'
import type { OutboxEntry } from './outbox'
import type { Snapshots } from './snapshot'

type List = (q: TaskQuery) => Promise<{ items: Task[]; total: number }>

/**
 * The week `offset` weeks on. `readAt` is null when it came from the server, or when the copy shown was read. Only
 * this week is kept (and only this week can be shown offline, as on the desktop). Rejects when there is neither.
 */
export async function loadWeek(deps: {
  list: List
  count: (q: TaskQuery) => Promise<number>
  snapshots: Snapshots
  now: Date
  offset: number
}): Promise<{ week: Week; readAt: Date | null }> {
  try {
    const [pages, undated] = await Promise.all([
      Promise.all(weekQueries(deps.now, deps.offset).map((q) => deps.list(q))),
      loadUndated({}, deps.count, deps.list),
    ])
    const week = arrangeWeek([...pages.flatMap((page) => page.items), ...undated.tasks], deps.now, deps.offset)
    if (deps.offset === 0) await deps.snapshots.save('week', week, deps.now).catch(() => undefined)
    return { week, readAt: null }
  } catch (e) {
    // A sign-in that ended is not "out of reach": the sign-in screen, not a copy.
    if (e instanceof UnauthorizedError) throw e
    const kept = deps.offset === 0 ? await deps.snapshots.load<Week>('week') : null
    if (!kept) throw e
    return { week: kept.value, readAt: kept.readAt }
  }
}

/** The id an outbox entry is shown under on the Week: below 0, so it can never be a real task's. */
export const outboxId = (index: number) => -(index + 1)

/** The entry behind a task the Week shows, if it is one from the outbox. */
export const outboxEntryOf = (task: Task, entries: OutboxEntry[]) => (task.id < 0 ? (entries[-task.id - 1] ?? null) : null)

/** The week with the outbox's tasks placed on their days (or under "No date"); a new week, `week` is left alone. */
export function withOutbox(week: Week, entries: OutboxEntry[], now: Date): Week {
  const result: Week = {
    overdue: [...week.overdue],
    days: week.days.map((d) => ({ day: d.day, tasks: [...d.tasks] })),
    undated: [...week.undated],
  }
  entries.forEach((entry, index) => {
    const task = {
      ...entry.task,
      id: outboxId(index),
      status: entry.task.status ?? 'ToDo',
      groupIds: entry.task.groupIds ?? [],
    } as unknown as Task
    const place = placementOf(task, now)
    if (place.kind === 'none') result.undated.unshift(task)
    else if (place.kind === 'overdue') result.overdue.unshift(task)
    else result.days.find((d) => d.day === place.day)?.tasks.unshift(task)
  })
  return result
}

/**
 * For reads that can overlap: each call starts a request and returns a check that says whether it is still the
 * newest one, so a slow answer for an older week can't replace a newer one.
 */
export function latestOnly(): () => () => boolean {
  let newest = 0
  return () => {
    const mine = ++newest
    return () => mine === newest
  }
}
