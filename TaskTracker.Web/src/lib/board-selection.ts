import type { Status, Task } from '../api/types'
import { ALL_STATUSES } from './status'
import { canMove } from './status-moves'

// What can be done with several selected Board cards at once.

/** The selected tasks that have a card in one of `lists`, each once. Nothing else is ever changed. */
export function selectedTasks(lists: Iterable<readonly Task[]>, selected: ReadonlySet<number>): Task[] {
  const found = new Map<number, Task>()
  for (const list of lists) {
    for (const task of list) if (selected.has(task.id) && !found.has(task.id)) found.set(task.id, task)
  }
  return [...found.values()]
}

/** The statuses at least one of the tasks may move to, each with those that may. */
export function moveChoices(tasks: readonly Task[]): { to: Status; tasks: Task[] }[] {
  return ALL_STATUSES.map((to) => ({ to, tasks: tasks.filter((task) => canMove(task.status, to)) })).filter(
    (choice) => choice.tasks.length > 0,
  )
}

/**
 * The tasks in the order to delete them: the API refuses a task while it has subtasks or another links
 * to it, so those among `tasks` go before it.
 */
export function deleteOrder(tasks: readonly Task[]): Task[] {
  const holders = new Map<number, Task[]>()
  for (const task of tasks) {
    for (const held of [task.parentId, task.linkedTaskId]) {
      if (held !== null) holders.set(held, [...(holders.get(held) ?? []), task])
    }
  }
  const seen = new Set<number>()
  const order: Task[] = []
  function visit(task: Task): void {
    // Seen already, or on the way there: links can go round.
    if (seen.has(task.id)) return
    seen.add(task.id)
    holders.get(task.id)?.forEach(visit)
    order.push(task)
  }
  tasks.forEach(visit)
  return order
}
