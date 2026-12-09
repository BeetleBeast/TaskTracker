import { api } from '../api/client'
import { listTasks } from '../api/tasks'
import { OPEN_STATUSES, type Milestone, type Task } from '../api/types'
import { ApiError } from '../api/unwrap'
import { finishHolds } from '../lib/milestones'
import { data, refreshMilestones } from './data.svelte'
import { openPopover, popover } from './popover.svelte'

/*
 * A milestone's finish task is its last task: completing it while the milestone has other open tasks is not allowed.
 * Before such a completion is sent, the popup lists those tasks and asks: move them to another milestone and finish,
 * or keep the finish task open.
 */

/** Move the open tasks to this milestone and finish; null keeps the finish task open. */
export type FinishChoice = { moveTo: number } | null

type Asking = { milestone: Milestone; finish: Task; open: Task[]; answer: (choice: FinishChoice) => void }

export const finishGate = $state<{ asking: Asking | null }>({ asking: null })

/** Opens the popup about `finish` and resolves with the answer. Closing it any other way keeps the task open. */
export function askFinish(milestone: Milestone, finish: Task, open: Task[]): Promise<FinishChoice> {
  finishGate.asking?.answer(null)
  return new Promise((resolve) => {
    finishGate.asking = {
      milestone,
      finish,
      open,
      answer: (choice) => {
        if (finishGate.asking?.finish.id === finish.id) finishGate.asking = null
        resolve(choice)
      },
    }
    const focused = typeof document === 'undefined' ? null : (document.activeElement as HTMLElement | null)
    openPopover('finishGate', popover.opener ?? focused)
  })
}

export type Ask = typeof askFinish

/** The open tasks of the milestone other than the finish task, as the server has them now. */
async function openOf(milestone: Milestone, finishId: number, client: typeof api): Promise<Task[]> {
  const { items } = await listTasks({ milestoneId: milestone.id, status: [...OPEN_STATUSES], limit: 200 }, client)
  return items.filter((t) => t.id !== finishId)
}

/**
 * Decides, before `tasks` are completed, what happens to the finish tasks among them. Those whose milestone has open
 * tasks outside `tasks` are asked about: kept open (left out of `send`) or finished after moving those tasks
 * (`moveTo`, by finish task id). Finish tasks go last in `send`, after the other tasks of their milestone.
 */
export async function gateCompletions(
  tasks: Task[],
  client = api,
  ask: Ask = askFinish,
): Promise<{ send: Task[]; moveTo: Map<number, number> }> {
  const moveTo = new Map<number, number>()
  const kept = new Set<number>()
  const finishers = new Set<number>()
  const inBatch = new Set(tasks.map((t) => t.id))

  for (const milestone of finishHolds(tasks, data.milestones)) {
    const finish = tasks.find((t) => t.id === milestone.finishTaskId)!
    finishers.add(finish.id)
    const open = (await openOf(milestone, finish.id, client)).filter((t) => !inBatch.has(t.id))
    if (open.length === 0) continue
    const choice = await ask(milestone, finish, open)
    if (choice) moveTo.set(finish.id, choice.moveTo)
    else kept.add(finish.id)
  }

  const send = tasks.filter((t) => !kept.has(t.id))
  return { send: [...send.filter((t) => !finishers.has(t.id)), ...send.filter((t) => finishers.has(t.id))], moveTo }
}

/** Whether the server refused a completion because the task's milestone still has open tasks. */
export const isNotReady = (e: unknown) => e instanceof ApiError && e.status === 409 && e.message === 'Milestone has open tasks'

/**
 * After the server refused a completion as not ready (the milestones read here were out of date), reads them again
 * and asks about that task. The choice, or null when it stays open or the hold is gone.
 */
export async function askAfterRefusal(task: Task, client = api, ask: Ask = askFinish): Promise<FinishChoice> {
  await refreshMilestones(client)
  const { moveTo } = await gateCompletions([task], client, ask)
  return moveTo.has(task.id) ? { moveTo: moveTo.get(task.id)! } : null
}
