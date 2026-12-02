import { OPEN_STATUSES, type Task } from '../api/types'

/** Due before now and still open, as the API's own overdue filter defines it. */
export function isOverdue(task: Pick<Task, 'dueDate' | 'status'>, now: Date): boolean {
  // A date-time string without a zone is read as local time, which is what the wall-clock value means.
  return task.dueDate !== null && OPEN_STATUSES.includes(task.status) && new Date(task.dueDate) < now
}
