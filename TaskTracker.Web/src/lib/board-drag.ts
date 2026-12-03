import type { Status, Task } from '../api/types'
import { canMove } from './status-moves'

/** What a drag from card `id` carries: the selection if the card is in it, else just that card. */
export function draggedTasks(id: number, selected: ReadonlySet<number>, loaded: readonly Task[]): Task[] {
  const wanted = (task: Task) => (selected.has(id) ? selected.has(task.id) : task.id === id)
  return [...new Map(loaded.filter(wanted).map((task) => [task.id, task])).values()]
}

/** How many of the dragged tasks may be dropped on a status. */
export function dropTarget(tasks: readonly Task[], to: Status): { allowed: number; refused: number } {
  const allowed = tasks.filter((task) => canMove(task.status, to)).length
  return { allowed, refused: tasks.length - allowed }
}
