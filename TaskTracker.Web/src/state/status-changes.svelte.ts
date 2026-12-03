import { api, UnauthorizedError } from '../api/client'
import { completeTask, patchTask, reopenTask } from '../api/tasks'
import type { Status, Task, TaskPatch } from '../api/types'
import { reasonOf } from '../api/unwrap'
import { STATUS_LABELS } from '../lib/status'
import { canMove } from '../lib/status-moves'
import { bump } from './data.svelte'
import { updateTasks } from './map.svelte'
import { openPopover } from './popover.svelte'
import { handleApiError } from './session.svelte'

/*
 * Moving tasks between statuses, one action at a time, and what to say about the last one. Only that
 * last one can be undone.
 */

export const statusNotice = $state({ message: '', undoable: false, busy: false })

/** The tasks the waiting popover asks about. */
export const waiting = $state<{ tasks: Task[] }>({ tasks: [] })

export type Wait = { waitingOn: string; followUpDate: string }

const CAP = 200
const AT_ONCE = 4

type Change = { before: Task; after: Task }
let last: Change[] = []
/** An action asked for while another was saving, which was not carried out. */
let ignored = false

export function askWait(tasks: Task[], opener: HTMLElement | null): void {
  waiting.tasks = tasks
  openPopover('waiting', opener)
}

const finished = (status: Status) => status === 'Done' || status === 'Cancelled'

/** The request that takes `task` to `to`. */
function send(task: Task, to: Status, more: TaskPatch, client: typeof api): Promise<Task> {
  if (to === 'Done') return completeTask(task, client)
  if (finished(task.status)) return reopenTask(task, client)
  return patchTask(task, { status: to, ...more }, client)
}

/** An undo that reopened a task and was then refused the rest; the message says so. */
class HalfUndone extends Error {}

type Outcome = { changes: Change[]; refused: number; reason: string; signedOut: unknown }

/** Runs `step` over the items, a few at a time. A refused one does not stop the rest; a 401 does. */
async function each<T extends { id: number }>(items: T[], step: (item: T) => Promise<Change>): Promise<Outcome> {
  const outcome: Outcome = { changes: [], refused: 0, reason: '', signedOut: null }
  let next = 0
  const worker = async () => {
    while (!outcome.signedOut && next < items.length) {
      const item = items[next++]
      try {
        outcome.changes.push(await step(item))
      } catch (e) {
        if (e instanceof UnauthorizedError) outcome.signedOut = e
        else {
          console.error('Could not change a task.', e)
          outcome.refused++
          outcome.reason ||= (e instanceof HalfUndone ? e.message : reasonOf(e)) || 'it could not be saved.'
        }
      }
    }
  }
  await Promise.all(Array.from({ length: Math.min(AT_ONCE, items.length) }, worker))
  return outcome
}

const nextDue = (task: Task) =>
  task.dueDate
    ? `next due ${new Date(task.dueDate).toLocaleDateString(undefined, { day: 'numeric', month: 'short' })}`
    : 'moved to its next time'

function summary(changes: Change[], to: Status): string {
  if (changes.length === 0) return ''
  const repeated = to === 'Done' ? changes.filter((c) => c.after.status !== 'Done') : []
  if (changes.length === 1) {
    const [{ before, after }] = changes
    if (repeated.length === 1) return `“${before.title}” repeats: ${nextDue(after)}.`
    if (to === 'Done') return `Completed “${before.title}”.`
    return `Moved “${before.title}” to ${STATUS_LABELS[to]}.`
  }
  const did = to === 'Done' ? `Completed ${changes.length} tasks.` : `Moved ${changes.length} tasks to ${STATUS_LABELS[to]}.`
  return repeated.length === 0 ? did : `${did} ${repeated.length} of them repeat and moved to their next date.`
}

/** Takes in what saved, and has every view load again. */
function saved(changes: Change[]): void {
  if (changes.length === 0) return
  updateTasks(changes.map((c) => c.after))
  bump()
}

export async function moveTasks(tasks: Task[], to: Status, wait?: Wait, client = api): Promise<void> {
  if (statusNotice.busy) {
    ignored = true
    return
  }
  ignored = false
  last = []
  const movable = tasks.filter((task) => canMove(task.status, to))
  const batch = movable.slice(0, CAP)
  const cannot = tasks.length - movable.length
  const left = movable.length - batch.length

  const more: TaskPatch = {}
  if (to === 'Waiting' && wait) {
    if (wait.waitingOn.trim()) more.waitingOn = wait.waitingOn.trim()
    if (wait.followUpDate) more.followUpDate = `${wait.followUpDate}T09:00:00`
  }

  statusNotice.busy = true
  statusNotice.undoable = false
  statusNotice.message = batch.length > 0 ? `Saving ${batch.length}…` : ''
  try {
    const outcome = await each(batch, async (before) => ({ before, after: await send(before, to, more, client) }))
    // A repeating task moved on to its next date cannot be taken back, nor a finished one finished again.
    last = outcome.changes.filter((c) => (to !== 'Done' || c.after.status === 'Done') && c.before.status !== 'Done')
    statusNotice.message = [
      summary(outcome.changes, to),
      cannot > 0 ? `${cannot} cannot move there.` : '',
      outcome.refused > 0 ? `${outcome.refused} ${outcome.refused === 1 ? 'was' : 'were'} not changed: ${outcome.reason}` : '',
      left > 0 ? `${left} were left for another go.` : '',
      ignored ? 'Another change was asked for while this one saved: do it again.' : '',
    ]
      .filter(Boolean)
      .join(' ')
    statusNotice.undoable = last.length > 0
    saved(outcome.changes)
    if (outcome.signedOut) handleApiError(outcome.signedOut)
  } finally {
    statusNotice.busy = false
  }
}

/** The task's earlier status, and for a wait what it was waiting on. */
const earlier = (task: Task): TaskPatch => ({
  status: task.status,
  ...(task.status === 'Waiting' && { waitingOn: task.waitingOn, followUpDate: task.followUpDate }),
})

async function takeBack({ before, after }: Change, client: typeof api): Promise<Task> {
  if (!finished(after.status)) {
    // Undoing a reopen of a dropped task drops it again.
    return patchTask(after, earlier(before), client)
  }
  const reopened = await reopenTask(after, client)
  if (before.status === 'ToDo') return reopened
  try {
    return await patchTask(reopened, earlier(before), client)
  } catch (e) {
    if (e instanceof UnauthorizedError) throw e
    updateTasks([reopened])
    const left = `It was reopened as To do, but not moved back to ${STATUS_LABELS[before.status]}.`
    throw new HalfUndone([left, reasonOf(e)].filter(Boolean).join(' '))
  }
}

export async function undoMove(client = api): Promise<void> {
  if (statusNotice.busy || last.length === 0) return
  const changes = last
  last = []
  statusNotice.busy = true
  statusNotice.undoable = false
  statusNotice.message = `Undoing ${changes.length}…`
  try {
    const outcome = await each(
      changes.map((change) => ({ id: change.after.id, change })),
      async ({ change }) => ({ before: change.after, after: await takeBack(change, client) }),
    )
    statusNotice.message =
      outcome.refused === 0 ? 'Undone.' : `${outcome.refused} could not be put back: ${outcome.reason}`
    updateTasks(outcome.changes.map((c) => c.after))
    // A refused one is not as the views show it either: it changed elsewhere, or was left half way.
    if (outcome.changes.length + outcome.refused > 0) bump()
    if (outcome.signedOut) handleApiError(outcome.signedOut)
  } finally {
    statusNotice.busy = false
  }
}
