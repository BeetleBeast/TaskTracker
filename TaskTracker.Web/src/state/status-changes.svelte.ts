import { api, UnauthorizedError } from '../api/client'
import { completeTask, deleteTask, patchTask, placeTask, reopenTask, skipTask } from '../api/tasks'
import type { Status, Task, TaskPatch } from '../api/types'
import { reasonOf } from '../api/unwrap'
import { dueTime, dueValue } from '../lib/due'
import { deleteOrder } from '../lib/board-selection'
import type { Place } from '../lib/manual-order'
import { priorityLabel } from '../lib/priority'
import { STATUS_LABELS } from '../lib/status'
import { canMove } from '../lib/status-moves'
import { canDropOnNoDate, dayName, dayText, daysBetween, planPatch } from '../lib/week'
import { finishHolds } from '../lib/milestones'
import { bump, data } from './data.svelte'
import { askAfterRefusal, gateCompletions, isNotReady } from './finish-gate.svelte'
import { updateTasks } from './map.svelte'
import { openPopover } from './popover.svelte'
import { selected } from './selection.svelte'
import { handleApiError } from './session.svelte'

/*
 * Moving tasks between statuses, changing their priority or due date, reordering and deleting them, one
 * action at a time, and what to say about the last one. Only the last move or change can be undone.
 */

export const statusNotice = $state({ message: '', undoable: false, busy: false })

/** The tasks the waiting popover asks about. */
export const waiting = $state<{ tasks: Task[] }>({ tasks: [] })

export type Wait = { waitingOn: string; followUpDate: string }

const CAP = 200
const AT_ONCE = 4

/** `revert` is what undoes a change of a field; without it the change was a move between statuses. */
type Change = { before: Task; after: Task; revert?: TaskPatch }
let last: Change[] = []
/** An action asked for while another was saving, which was not carried out. */
let ignored = false

export function askWait(tasks: Task[], opener: HTMLElement | null): void {
  waiting.tasks = tasks
  openPopover('waiting', opener)
}

const finished = (status: Status) => status === 'Done' || status === 'Cancelled'

/** The request that takes `task` to `to`. `moveTo`: where a finish task's milestone sends its open tasks. */
function send(task: Task, to: Status, more: TaskPatch, client: typeof api, moveTo?: number): Promise<Task> {
  if (to === 'Done') return completeTask(task, client, moveTo)
  if (finished(task.status)) return reopenTask(task, client)
  return patchTask(task, { status: to, ...more }, client)
}

/** An undo that reopened a task and was then refused the rest; the message says so. */
class HalfUndone extends Error {}

type Outcome<R> = { changes: R[]; refused: number; reason: string; signedOut: unknown }

/** Runs `step` over the items, `atOnce` at a time. A refused one does not stop the rest; a 401 does. */
async function each<T extends { id: number }, R = Change>(
  items: T[],
  step: (item: T) => Promise<R>,
  atOnce = AT_ONCE,
): Promise<Outcome<R>> {
  const outcome: Outcome<R> = { changes: [], refused: 0, reason: '', signedOut: null }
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
  await Promise.all(Array.from({ length: Math.min(atOnce, items.length) }, worker))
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
  // A finished task has no card left to unselect it by.
  for (const { after } of changes) if (finished(after.status)) selected.delete(after.id)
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
  statusNotice.message = ''
  try {
    // A finish task whose milestone has other open tasks is asked about first, and is sent after the others.
    let gate: { send: Task[]; moveTo: Map<number, number> } = { send: batch, moveTo: new Map() }
    if (to === 'Done') {
      try {
        gate = await gateCompletions(batch, client)
      } catch (e) {
        if (handleApiError(e)) return
        console.error('Could not check the milestones of the tasks.', e)
      }
    }
    const keptOpen = batch.filter((t) => !gate.send.includes(t))
    const finishing = new Set(finishHolds(gate.send, data.milestones).map((m) => m.finishTaskId))
    const others = gate.send.filter((t) => !finishing.has(t.id))
    const finishers = gate.send.filter((t) => finishing.has(t.id))
    statusNotice.message = gate.send.length > 0 ? `Saving ${gate.send.length}…` : ''

    const step = async (before: Task): Promise<Change> => {
      try {
        return { before, after: await send(before, to, more, client, gate.moveTo.get(before.id)) }
      } catch (e) {
        // The milestones read here were out of date: ask now, as the server sees it.
        if (to !== 'Done' || !isNotReady(e)) throw e
        const choice = await askAfterRefusal(before, client)
        if (!choice) throw new HalfUndone(`“${before.title}” was kept open: its milestone still has open tasks.`)
        return { before, after: await completeTask(before, client, choice.moveTo) }
      }
    }
    const outcome = await each(others, step)
    if (!outcome.signedOut && finishers.length > 0) {
      const rest = await each(finishers, step)
      outcome.changes.push(...rest.changes)
      outcome.refused += rest.refused
      outcome.reason ||= rest.reason
      outcome.signedOut = rest.signedOut
    }
    // A repeating task moved on to its next date cannot be taken back, nor a finished one finished again.
    last = outcome.changes.filter((c) => (to !== 'Done' || c.after.status === 'Done') && c.before.status !== 'Done')
    const reached = outcome.changes.flatMap(({ after }) =>
      after.status === 'Done' ? data.milestones.filter((m) => m.finishTaskId === after.id && m.status !== 'Reached') : [],
    )
    statusNotice.message = [
      summary(outcome.changes, to),
      reached.length === 1 ? `Milestone “${reached[0].name}” is reached.` : reached.length > 1 ? `${reached.length} milestones are reached.` : '',
      keptOpen.length === 1
        ? `“${keptOpen[0].title}” was kept open: its milestone still has open tasks.`
        : keptOpen.length > 1
          ? `${keptOpen.length} finish tasks were kept open: their milestones still have open tasks.`
          : '',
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

/** Skips the current occurrence of a repeating task. The API cannot take that back, so no undo. */
export async function skipOccurrence(task: Task, client = api): Promise<void> {
  if (statusNotice.busy) return
  last = []
  statusNotice.busy = true
  statusNotice.undoable = false
  statusNotice.message = ''
  try {
    const after = await skipTask(task, client)
    statusNotice.message =
      after.status === 'Done'
        ? `Skipped “${task.title}”. That was its last time, so it is now Done.`
        : `Skipped “${task.title}”: ${nextDue(after)}.`
    saved([{ before: task, after }])
  } catch (e) {
    if (handleApiError(e)) return
    console.error('Could not skip the task.', e)
    statusNotice.message = [`Could not skip “${task.title}”.`, reasonOf(e)].filter(Boolean).join(' ')
    // It may be refused because it changed elsewhere.
    bump()
  } finally {
    statusNotice.busy = false
  }
}

/** Deletes the tasks, subtasks and linking tasks first. What the server refuses stays. No undo. */
export async function deleteTasks(tasks: Task[], client = api): Promise<void> {
  if (statusNotice.busy || tasks.length === 0) return
  last = []
  const batch = deleteOrder(tasks).slice(0, CAP)
  const left = tasks.length - batch.length

  statusNotice.busy = true
  statusNotice.undoable = false
  statusNotice.message = `Deleting ${batch.length}…`
  try {
    // Each different one is named: tasks are kept for more than one reason.
    const reasons = new Set<string>()
    // One at a time: the order matters.
    const outcome = await each(
      batch,
      async (task) => {
        try {
          await deleteTask(task, client)
        } catch (e) {
          reasons.add(reasonOf(e))
          throw e
        }
        return task
      },
      1,
    )
    const gone = outcome.changes
    for (const task of gone) selected.delete(task.id)
    statusNotice.message = [
      gone.length === 1 ? `Deleted “${gone[0].title}”.` : gone.length > 1 ? `Deleted ${gone.length} tasks.` : '',
      outcome.refused > 0
        ? `${outcome.refused} ${outcome.refused === 1 ? 'was' : 'were'} kept: ${[...reasons].filter(Boolean).join(' ') || outcome.reason}`
        : '',
      left > 0 ? `${left} were left for another go.` : '',
    ]
      .filter(Boolean)
      .join(' ')
    // A refused one may have changed elsewhere.
    if (gone.length + outcome.refused > 0) bump()
    if (outcome.signedOut) handleApiError(outcome.signedOut)
  } finally {
    statusNotice.busy = false
  }
}

const shortDay = (value: string) => {
  const [year, month, date] = value.slice(0, 10).split('-').map(Number)
  return new Date(year, month - 1, date).toLocaleDateString(undefined, { day: 'numeric', month: 'short' })
}

type Field = 'priority' | 'dueDate'

function fieldSummary(changes: Change[], field: Field, value: number | string | null): string {
  if (changes.length === 0) return ''
  const one = changes.length === 1 ? `“${changes[0].before.title}”` : null
  const those = one ?? `${changes.length} tasks`
  if (field === 'priority') {
    return value === null ? `Cleared the priority of ${those}.` : `Set ${those} to ${priorityLabel(Number(value))}.`
  }
  if (value === null) return `Removed the due date of ${those}.`
  return `${those} ${one ? 'is' : 'are'} now due ${shortDay(String(value))}.`
}

/** A due date is given as a day: each task keeps its own time on it, or ends the day without one. */
const valueFor = (task: Task, field: Field, value: number | string | null) =>
  field === 'dueDate' && value !== null ? dueValue(String(value).slice(0, 10), dueTime(task.dueDate)) : value

type Edit = { id: number; task: Task; patch: TaskPatch }

/**
 * Saves each patch (at most CAP of them) and says what happened: `summary` of those saved, then `notes` on what
 * was left alone, then what was refused. What saved can be undone: each task gets its earlier values back.
 */
async function saveEdits(edits: Edit[], summary: (changes: Change[]) => string, notes: string[], client: typeof api): Promise<void> {
  const batch = edits.slice(0, CAP)
  last = []
  statusNotice.busy = true
  statusNotice.undoable = false
  statusNotice.message = `Saving ${batch.length}…`
  try {
    const outcome = await each(batch, async ({ task: before, patch }) => ({
      before,
      after: await patchTask(before, patch, client),
      revert: Object.fromEntries(Object.keys(patch).map((key) => [key, before[key as keyof Task] ?? null])) as TaskPatch,
    }))
    last = outcome.changes
    statusNotice.message = [
      summary(outcome.changes),
      ...notes,
      outcome.refused > 0 ? `${outcome.refused} ${outcome.refused === 1 ? 'was' : 'were'} not changed: ${outcome.reason}` : '',
      edits.length > batch.length ? `${edits.length - batch.length} were left for another go.` : '',
    ]
      .filter(Boolean)
      .join(' ')
    statusNotice.undoable = last.length > 0
    saved(outcome.changes)
    // A refused one may have changed elsewhere.
    if (outcome.changes.length === 0 && outcome.refused > 0) bump()
    if (outcome.signedOut) handleApiError(outcome.signedOut)
  } finally {
    statusNotice.busy = false
  }
}

const finishedNote = (n: number) => (n > 0 ? `${n} finished ${n === 1 ? 'task was left as it is' : 'tasks were left as they are'}.` : '')

/** Gives the open tasks that differ this priority or due date. A finished one is left as it is. */
export async function editTasks(tasks: Task[], field: Field, value: number | string | null, client = api): Promise<void> {
  if (statusNotice.busy) return
  const open = tasks.filter((task) => !finished(task.status))
  // A due date is a day here: the time it has is not a reason to change it.
  const same = (task: Task) =>
    field === 'dueDate'
      ? (task.dueDate?.slice(0, 10) ?? null) === (value === null ? null : String(value).slice(0, 10))
      : (task.priority ?? null) === value
  const edits = open.filter((task) => !same(task)).map((task) => ({ id: task.id, task, patch: { [field]: valueFor(task, field, value) } as TaskPatch }))
  if (edits.length === 0) return
  await saveEdits(edits, (changes) => fieldSummary(changes, field, value), [finishedNote(tasks.length - open.length)], client)
}

function planSummary(changes: Change[], day: string | null): string {
  if (changes.length === 0) return ''
  const those = changes.length === 1 ? `“${changes[0].before.title}”` : `${changes.length} tasks`
  if (day === null) return `Removed the planned day of ${those}.`
  return `Planned ${those} for ${dayName(day, daysBetween(dayText(new Date()), day) > 6)}.`
}

function keptNote(kept: Task[]): string {
  const one = kept.length === 1
  const what = kept.every((task) => task.dueDate) ? 'a due date' : 'a due or follow-up date'
  return kept.length === 0 ? '' : `${kept.length} ${one ? 'has' : 'have'} ${what} and ${one ? 'stays' : 'stay'} on it.`
}

/**
 * Plans the open tasks for a day, or takes their planned day away for null. A drop on "No date" leaves the
 * tasks with a due or follow-up date where they are, and says so; the menu's "No planned date" does not.
 * The due date is never changed.
 */
export async function planTasks(tasks: Task[], day: string | null, how: 'drop' | 'menu', client = api): Promise<void> {
  if (statusNotice.busy) return
  const open = tasks.filter((task) => !finished(task.status))
  const kept = how === 'drop' && day === null ? open.filter((task) => !canDropOnNoDate(task)) : []
  const edits = open.flatMap((task) => {
    const patch = kept.includes(task) ? null : planPatch(task, day)
    return patch ? [{ id: task.id, task, patch }] : []
  })
  const notes = [finishedNote(tasks.length - open.length), keptNote(kept)]
  if (edits.length === 0) {
    if (kept.length === 0) return
    last = []
    statusNotice.undoable = false
    statusNotice.message = keptNote(kept)
    return
  }
  await saveEdits(edits, (changes) => planSummary(changes, day), notes, client)
}

/** Puts the task elsewhere in the manual order. */
export async function reorderTask(task: Task, place: Place, client = api): Promise<void> {
  if (statusNotice.busy) return
  // The move before it can't be taken back any more: the task has a new version.
  last = []
  statusNotice.busy = true
  statusNotice.undoable = false
  statusNotice.message = ''
  try {
    await placeTask(task.id, place, client)
    statusNotice.message = `Reordered “${task.title}”.`
  } catch (e) {
    if (handleApiError(e)) return
    console.error('Could not reorder the task.', e)
    statusNotice.message = [`Could not reorder “${task.title}”.`, reasonOf(e)].filter(Boolean).join(' ')
  } finally {
    statusNotice.busy = false
  }
  bump()
}

/** The task's earlier status, and for a wait what it was waiting on. */
const earlier = (task: Task): TaskPatch => ({
  status: task.status,
  ...(task.status === 'Waiting' && { waitingOn: task.waitingOn, followUpDate: task.followUpDate }),
})

async function takeBack({ before, after, revert }: Change, client: typeof api): Promise<Task> {
  if (revert) return patchTask(after, revert, client)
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
