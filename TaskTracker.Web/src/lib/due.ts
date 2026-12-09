import { OPEN_STATUSES, type Task } from '../api/types'

/** Due before now and still open, as the API's own overdue filter defines it. */
export function isOverdue(task: Pick<Task, 'dueDate' | 'status'>, now: Date): boolean {
  // A date-time string without a zone is read as local time, which is what the wall-clock value means.
  return task.dueDate !== null && OPEN_STATUSES.includes(task.status) && new Date(task.dueDate) < now
}

/**
 * The clock time of a due date as `HH:mm`, or `''` when it has none. A due date written by the app without a
 * time ends the day (23:59); 00:00 is read the same way, as everywhere else in the app.
 */
export function dueTime(value: string | null | undefined): string {
  const time = value?.slice(11, 16) ?? ''
  return time === '00:00' || time === '23:59' ? '' : time
}

/** The due date to save for a day and an optional `HH:mm`: no time ends the day. */
export const dueValue = (date: string, time: string): string => `${date}T${time || '23:59'}:00`
