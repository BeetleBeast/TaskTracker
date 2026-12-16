// Which reminders have come due since the last look, and how each alert reads. All times are wall-clock
// text with no zone, as the API stores and compares them.

import { t } from '../i18n'
import { formatDate } from '../i18n/format'
import type { Task } from '../api/types'
import { localDate } from './dashboard'

/** How far back a look goes after the app was closed or asleep. */
export const CATCH_UP_MS = 24 * 60 * 60 * 1000
/** More alerts than this at once are put into one. */
export const MOST_AT_ONCE = 3

export type Alert = { taskId: number | null; tag: string; title: string; body: string }
export type TaskAlert = Alert & { taskId: number; time: string }

const pad = (n: number) => String(n).padStart(2, '0')

export const wallClock = (d: Date): string =>
  `${localDate(d)}T${pad(d.getHours())}:${pad(d.getMinutes())}:${pad(d.getSeconds())}`

/** What to ask for: from the last look, at most a day ago, to now. Empty after a first start. */
export function alertWindow(last: string | null, now: Date): { from: string; to: string } {
  const to = wallClock(now)
  if (!last || !/^\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d$/.test(last) || last > to) return { from: to, to }
  const earliest = wallClock(new Date(now.getTime() - CATCH_UP_MS))
  return { from: last < earliest ? earliest : last, to }
}

/** "today 16:00", "tomorrow", "12 Jan 2027 09:05". A time at either end of a day means the whole day. */
function when(value: string, now: Date): string {
  const [day, time = ''] = value.split('T')
  const near = [-1, 0, 1].find((n) => day === localDate(new Date(now.getFullYear(), now.getMonth(), now.getDate() + n)))
  const [year, month, date] = day.split('-').map(Number)
  const named =
    near === undefined
      ? formatDate(new Date(year, month - 1, date), {
          day: 'numeric',
          month: 'short',
          year: year === now.getFullYear() ? undefined : 'numeric',
        })
      : t.tasks.alerts.relative[near + 1]
  const clock = time.slice(0, 5)
  return clock === '' || clock === '00:00' || clock === '23:59' ? named : `${named} ${clock}`
}

function bodyOf(task: Task, now: Date): string {
  return [
    task.scheduledDate && t.tasks.alerts.scheduled(when(task.scheduledDate, now)),
    task.dueDate && t.tasks.alerts.due(when(task.dueDate, now)),
  ]
    .filter(Boolean)
    .join(' · ')
}

/** One alert for each reminder of `tasks` after `from` and up to `to`, the earliest first. */
export function alertsFor(tasks: readonly Task[], window: { from: string; to: string }, now: Date): TaskAlert[] {
  return tasks
    .flatMap((task) =>
      task.reminderTimes
        .map((time) => time.slice(0, 19))
        // The start is left out: the look before this one already had it.
        .filter((time) => time > window.from && time <= window.to)
        .map((time) => ({ taskId: task.id, time, tag: `reminder-${task.id}-${time}`, title: task.title, body: bodyOf(task, now) })),
    )
    .sort((a, b) => a.time.localeCompare(b.time))
}

/** What to show: each alert, or one for all of them when there are many. */
export function gather(alerts: readonly TaskAlert[]): Alert[] {
  if (alerts.length <= MOST_AT_ONCE) return [...alerts]
  const named = alerts.slice(0, MOST_AT_ONCE).map((a) => a.title)
  return [
    {
      taskId: null,
      tag: `reminders-${alerts.at(-1)!.time}`,
      title: t.tasks.alerts.title(alerts.length),
      body: t.tasks.alerts.andMore(named, alerts.length - MOST_AT_ONCE),
    },
  ]
}
