import { api, ChangedElsewhereError } from '../api/client'
import { getTask, patchTask, setTaskAssignee, setTaskBlockedBy, setTaskGroups, setTaskMilestone } from '../api/tasks'
import type { Task } from '../api/types'
import { reasonOf } from '../api/unwrap'
import { formOf, patchOf, rebase, validateEdit, type TaskForm } from '../lib/task-edit'
import { bump } from './data.svelte'
import { retidy, updateTasks } from './map.svelte'
import { closePopover, openPopover, popover } from './popover.svelte'
import { handleApiError } from './session.svelte'
import { statusNotice } from './status-changes.svelte'

/* The task that is open, what is typed about it, and saving that. */

export const editor = $state({
  task: null as Task | null,
  form: null as TaskForm | null,
  loading: false,
  saving: false,
  problems: [] as string[],
  /** The task was changed by someone else: what is shown is theirs, with the typed fields on top. */
  changedElsewhere: false,
})

/** Unsaved typing of tasks that were closed, with the copy it was typed over. */
const drafts = new Map<number, { base: Task; form: TaskForm }>()
/** Goes up with every opening, so that the answer for an earlier one is ignored. */
let opening = 0

function keepDraft(): void {
  const { task, form } = editor
  if (!task || !form) return
  if (Object.keys(patchOf(task, form)).length === 0) drafts.delete(task.id)
  else drafts.set(task.id, { base: $state.snapshot(task) as Task, form: $state.snapshot(form) as TaskForm })
}

function clear(): void {
  editor.task = null
  editor.form = null
  editor.problems = []
  editor.changedElsewhere = false
}

/**
 * Opens a task to look at. With `known`, the copy a card already holds, it shows at once and is
 * refreshed when the server's copy comes.
 */
export function openTask(id: number, opener: HTMLElement | null, client = api, known?: Task): Promise<void> {
  return load('view', id, opener, client, known)
}

/** Opens a task to change it. What was typed meanwhile is kept when the server's copy comes. */
export function editTask(id: number, opener: HTMLElement | null, client = api, known?: Task): Promise<void> {
  return load('edit', id, opener, client, known)
}

/** Turns the view of a task into its edit window. */
export function startEditing(): void {
  if (popover.open === 'view' && editor.task) openPopover('edit', popover.opener)
}

/** Reads the open task again, as something was saved. What was typed stays on top. */
export async function refreshTask(client = api): Promise<void> {
  const shown = editor.task
  if (!shown || editor.saving) return
  const mine = opening
  try {
    const task = await getTask(shown.id, client)
    if (mine !== opening || !editor.task || !editor.form) return
    editor.form = rebase($state.snapshot(editor.task) as Task, $state.snapshot(editor.form) as TaskForm, task)
    editor.task = task
  } catch (e) {
    // What is shown stays: it may be gone, or the server away.
    if (!handleApiError(e)) console.warn('Could not refresh the task.', e)
  }
}

async function load(kind: 'view' | 'edit', id: number, opener: HTMLElement | null, client: typeof api, known?: Task): Promise<void> {
  keepDraft()
  clear()
  const mine = ++opening
  openPopover(kind, opener)
  const show = (task: Task) => {
    const draft = drafts.get(id)
    editor.task = task
    editor.form = draft ? rebase(draft.base, draft.form, task) : formOf(task)
  }
  if (known) show($state.snapshot(known) as Task)
  editor.loading = !known
  try {
    const task = await getTask(id, client)
    if (mine !== opening) return
    if (editor.task && editor.form) {
      editor.form = rebase($state.snapshot(editor.task) as Task, $state.snapshot(editor.form) as TaskForm, task)
      editor.task = task
    } else show(task)
  } catch (e) {
    if (mine !== opening || handleApiError(e)) return
    // The card's copy is still there to work with; a save checks its version.
    if (known) return console.warn('Could not refresh the task.', e)
    console.error('Could not open the task.', e)
    editor.problems = ['Could not open the task.']
  } finally {
    if (mine === opening) editor.loading = false
  }
}

/** Closes the popover, keeping what was typed for the next time this task is opened. */
export function closeTask(): void {
  keepDraft()
  opening++
  clear()
  editor.loading = false
  closePopover()
}

/** Closes the popover and throws away what was typed. */
export function discardTask(): void {
  if (editor.task) drafts.delete(editor.task.id)
  opening++
  clear()
  editor.loading = false
  closePopover()
}

/** What a Done task still takes: how it is filed, who did it and what it waited on. */
export const DONE_EDITABLE: readonly string[] = ['groupIds', 'milestoneId', 'assignee', 'blockedBy']

/** A Done task is locked but for how it is filed. */
async function saveDone(task: Task, form: TaskForm, client: typeof api): Promise<Task> {
  const patch = patchOf(task, form)
  let saved = task
  if ('groupIds' in patch) saved = await setTaskGroups(saved, form.groupIds, client)
  if ('milestoneId' in patch) saved = await setTaskMilestone(saved, form.milestoneId, client)
  if ('assignee' in patch) saved = await setTaskAssignee(saved, patch.assignee ?? null, client)
  if ('blockedBy' in patch) saved = await setTaskBlockedBy(saved, patch.blockedBy ?? [], client)
  return saved
}

/**
 * The task as it now stands once saved, or null when nothing could be saved. `keepStatus` is for a
 * move button, which says itself where the task goes: the status dropdown is not saved first.
 */
export async function saveTask(client = api, { keepStatus = false } = {}): Promise<Task | null> {
  if (editor.saving || !editor.task || !editor.form) return null
  const task = $state.snapshot(editor.task) as Task
  const form = $state.snapshot(editor.form) as TaskForm
  if (keepStatus) form.status = task.status
  editor.problems = validateEdit(form)
  if (editor.problems.length > 0) return null
  const patch = patchOf(task, form)
  const done = () => {
    drafts.delete(task.id)
    // The user may have closed this one, or opened another, while the request ran.
    if (editor.task?.id !== task.id) return
    clear()
    if (popover.open === 'edit') closePopover()
  }
  if (Object.keys(patch).length === 0) {
    done()
    return task
  }

  editor.saving = true
  editor.changedElsewhere = false
  try {
    const locked = task.status === 'Done'
    const saved = locked ? await saveDone(task, form, client) : await patchTask(task, patch, client)
    // Typing that a Done task would not take, made before it was done, is kept and said.
    const unsaved = locked && Object.keys(patch).some((key) => !DONE_EDITABLE.includes(key))
    if (!unsaved) done()
    else if (editor.task?.id === task.id) {
      editor.task = saved
      editor.problems = ['Only groups, milestone, assignee and blockers were saved: reopen the task to save the rest.']
      // A move button goes on to reopen it; the typing is kept as a draft.
      if (keepStatus) closeTask()
    }
    updateTasks([saved])
    bump()
    // Not waited for: the task is saved.
    if ('groupIds' in patch) void retidy(client)
    return saved
  } catch (e) {
    if (handleApiError(e)) return null
    console.error('Could not save the task.', e)
    if (editor.task?.id !== task.id) {
      // Closed while saving: the popover cannot say it, so the notice does.
      statusNotice.undoable = false
      statusNotice.message = `“${task.title}” was not saved. What you typed is kept: open it again.`
    } else if (e instanceof ChangedElsewhereError) await takeNewer(task, form, e.detail, client)
    else editor.problems = [['Could not save the task.', reasonOf(e)].filter(Boolean).join(' ')]
    return null
  } finally {
    editor.saving = false
  }
}

/** After a 409 or 412: shows the newer task under what was typed, or the rule that refused the change. */
async function takeNewer(task: Task, form: TaskForm, detail: string | undefined, client: typeof api): Promise<void> {
  try {
    const latest = await getTask(task.id, client)
    if (editor.task?.id !== task.id) return
    if (latest.version === task.version) editor.problems = [detail ?? 'Could not save the task.']
    else {
      editor.form = rebase(task, form, latest)
      editor.task = latest
      editor.changedElsewhere = true
    }
  } catch (e) {
    if (!handleApiError(e)) editor.problems = [detail ?? 'Could not save the task.']
  }
}
