import { t } from '../i18n'
import type { Task } from '../api/types'

/** How many of the subtasks are done. A cancelled one is not counted, as the API counts them. */
export function tally(items: Pick<Task, 'status'>[]): { done: number; total: number } {
  const counted = items.filter((item) => item.status !== 'Cancelled')
  return { done: counted.filter((item) => item.status === 'Done').length, total: counted.length }
}

/** `''` for a task with no subtasks to count. */
export const progressLabel = (done: number, total: number): string => (total === 0 ? '' : t.tasks.of(done, total))
