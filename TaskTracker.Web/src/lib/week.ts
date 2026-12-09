import { OPEN_STATUSES, type Task, type TaskPatch } from '../api/types'
import { dueTime, isOverdue } from './due'

// Where a task sits in the Dashboard's week, and how late it is. All dates are local wall-clock values,
// written as `YYYY-MM-DD` for a day.

const WEEKDAYS = ['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat']
const MONTHS = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec']
const MINUTE = 60_000
const HOUR = 60 * MINUTE
const DAY = 24 * HOUR

const pad = (n: number) => String(n).padStart(2, '0')
export const dayText = (d: Date) => `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`
const partsOf = (day: string) => day.split('-').map(Number) as [number, number, number]

/** Calendar days from `from` to `to`, not 24-hour blocks, so a clock change or a month end does not shift the count. */
export function daysBetween(from: string, to: string): number {
  const [fy, fm, fd] = partsOf(from)
  const [ty, tm, td] = partsOf(to)
  return Math.round((Date.UTC(ty, tm - 1, td) - Date.UTC(fy, fm - 1, fd)) / DAY)
}

/** `Fri 11`, or `Fri 11 Dec` with the month. Fixed English names, as the rest of the card text. */
export function dayName(day: string, month: boolean): string {
  const [y, m, d] = partsOf(day)
  const weekday = WEEKDAYS[new Date(Date.UTC(y, m - 1, d)).getUTCDay()]
  return `${weekday} ${d}${month ? ` ${MONTHS[m - 1]}` : ''}`
}

const plural = (n: number, unit: string) => `${n} ${unit}${n === 1 ? '' : 's'} overdue`

/** The day the task is planned for: its follow-up day if it is Waiting and has one, else its scheduled day. */
export function plannedDay(task: Task): string | null {
  if (task.status === 'Waiting' && task.followUpDate) return task.followUpDate.slice(0, 10)
  return task.scheduledDate?.slice(0, 10) ?? null
}

/** The day the task is shown on: the planned day, else the due day. */
export function dayOf(task: Task): string | null {
  return plannedDay(task) ?? task.dueDate?.slice(0, 10) ?? null
}

export type Placement =
  /** `carried`: a planned day that has passed, as "planned Mon 7" or "chase up since Mon 7". */
  | { kind: 'day'; day: string; carried: string | null }
  | { kind: 'overdue' }
  | { kind: 'none' }

export function placementOf(task: Task, now: Date): Placement {
  const day = dayOf(task)
  if (day === null) return { kind: 'none' }
  const today = dayText(now)
  if (day >= today) return { kind: 'day', day, carried: null }
  if (isOverdue(task, now)) return { kind: 'overdue' }
  const planned = plannedDay(task)
  const waiting = task.status === 'Waiting' && task.followUpDate
  return { kind: 'day', day: today, carried: planned ? `${waiting ? 'chase up since' : 'planned'} ${dayName(planned, false)}` : null }
}

/** Seven days from today, and seven more for each week on. */
export function weekDays(today: Date, offset: number): string[] {
  return Array.from({ length: 7 }, (_, i) => dayText(new Date(today.getFullYear(), today.getMonth(), today.getDate() + 7 * offset + i)))
}

export type Week = { overdue: Task[]; days: { day: string; tasks: Task[] }[]; undated: Task[] }

// Highest first, none last.
const byPriority = (a: Task, b: Task) => Number(b.priority ?? 0) - Number(a.priority ?? 0)
const byDue = (a: Task, b: Task) => (a.dueDate ?? '9999').localeCompare(b.dueDate ?? '9999')

/** The open tasks laid out over the week. Each task is in one place only. */
export function arrangeWeek(tasks: readonly Task[], now: Date, offset: number): Week {
  const days = weekDays(now, offset)
  const week: Week = { overdue: [], days: days.map((day) => ({ day, tasks: [] })), undated: [] }
  const seen = new Set<number>()
  for (const task of tasks) {
    if (seen.has(task.id) || !OPEN_STATUSES.includes(task.status)) continue
    seen.add(task.id)
    const place = placementOf(task, now)
    if (place.kind === 'overdue') week.overdue.push(task)
    else if (place.kind === 'none') week.undated.push(task)
    else week.days[days.indexOf(place.day)]?.tasks.push(task)
  }
  const late = (task: Task) => (isOverdue(task, now) ? 0 : 1)
  for (const { tasks: list } of week.days) list.sort((a, b) => late(a) - late(b) || byDue(a, b) || byPriority(a, b) || a.id - b.id)
  week.overdue.sort((a, b) => byDue(a, b) || a.id - b.id)
  week.undated.sort((a, b) => byPriority(a, b) || a.id - b.id)
  return week
}

export type DueLine = { late: string | null; due: string | null }

/**
 * How late a task is where it is shown, and its due date. `shownOn` is the column's day, or null in the
 * overdue strip, which counts from now. A task planned after its due day is late from that day on.
 */
export function dueLine(task: Task, shownOn: string | null, now: Date): DueLine {
  if (!task.dueDate) return { late: null, due: null }
  const today = dayText(now)
  const dueDay = task.dueDate.slice(0, 10)
  const column = shownOn ?? today
  let late: string | null = null
  if (column <= today) {
    const elapsed = now.getTime() - new Date(task.dueDate).getTime()
    if (elapsed > 0) {
      if (elapsed < HOUR) late = `${Math.max(1, Math.floor(elapsed / MINUTE))} min overdue`
      else if (elapsed < DAY) late = plural(Math.floor(elapsed / HOUR), 'hour')
      else late = plural(daysBetween(dueDay, today), 'day')
    }
  } else if (column > dueDay) late = plural(daysBetween(dueDay, column), 'day')

  const time = dueTime(task.dueDate)
  if (!late && dueDay === column) return { late, due: time ? `due ${time}` : 'due this day' }
  const month = Math.abs(daysBetween(today, dueDay)) > 6
  return { late, due: `due ${dayName(dueDay, month)}${time ? ` ${time}` : ''}` }
}

/** The change that plans a task for `day`, or takes its planned day away for null. Null: nothing to change. */
export function planPatch(task: Task, day: string | null): TaskPatch | null {
  if (!OPEN_STATUSES.includes(task.status)) return null
  if (day === null) return task.scheduledDate ? { scheduledDate: null } : null
  if (dayOf(task) === day) return null
  // A Waiting task is planned by when to chase it up, keeping the time of day of that.
  if (task.status === 'Waiting' && task.followUpDate) return { followUpDate: `${day}${task.followUpDate.slice(10)}` }
  return { scheduledDate: `${day}T00:00:00` }
}

/** Whether a task may be dropped on "No date": one with a due date, or a follow-up date, is still shown by it. */
export function canDropOnNoDate(task: Task): boolean {
  return !task.dueDate && !(task.status === 'Waiting' && task.followUpDate)
}
