import { OPEN_STATUSES, type Task } from '../api/types'

/** The Progress screen's rows: open tasks with a target, the ones with a due date first (soonest first), then the rest by title. */
export function progressRows(tasks: Task[]): Task[] {
  const byTitle = (a: Task, b: Task) => a.title.localeCompare(b.title)
  return tasks
    .filter((t) => OPEN_STATUSES.includes(t.status) && t.progressTarget != null)
    .sort((a, b) => {
      if (a.dueDate && b.dueDate) return a.dueDate.localeCompare(b.dueDate) || byTitle(a, b)
      if (a.dueDate) return -1
      if (b.dueDate) return 1
      return byTitle(a, b)
    })
}

/** One press of − or +; progress never goes below 0. */
export function step(value: number, by: number): number {
  return Math.max(0, value + by)
}

/** How much a held − or + moves per repeat: 1 for the first second, then 5, then 10 after three seconds. */
export function holdStep(heldMs: number): number {
  return heldMs < 1000 ? 1 : heldMs < 3000 ? 5 : 10
}
