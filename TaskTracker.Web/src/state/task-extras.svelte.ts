import { t } from '../i18n'
import { api } from '../api/client'
import {
  addNote,
  copyTask,
  deleteTask,
  getTask,
  listCompletions,
  listNotes,
  setTaskLinks,
  type Completion,
  type Link,
  type Note,
  type NoteKind,
} from '../api/tasks'
import type { Task } from '../api/types'
import { reasonOf } from '../api/unwrap'
import { rebase, type TaskForm } from '../lib/task-edit'
import { bump } from './data.svelte'
import { updateTasks } from './map.svelte'
import { popover } from './popover.svelte'
import { handleApiError } from './session.svelte'
import { statusNotice } from './status-changes.svelte'
import { subtasks } from './subtasks.svelte'
import { discardTask, editor, editTask } from './task-popover.svelte'

/*
 * What the open task holds besides its fields: notes and its history, read when it opens, and the
 * changes that save at once (a note, the links), plus deleting and duplicating it.
 */

export const extras = $state({
  /** The task these belong to. */
  of: null as number | null,
  notes: [] as Note[],
  completions: [] as Completion[],
  loadFailed: false,
  busy: false,
  /** Why the last note or links change was refused. */
  problem: '',
})

let loading = 0

export async function loadExtras(taskId: number, client = api): Promise<void> {
  if (extras.of !== taskId) {
    extras.of = taskId
    extras.notes = []
    extras.completions = []
    extras.problem = ''
  }
  const mine = ++loading
  try {
    const [notes, completions] = await Promise.all([listNotes(taskId, client), listCompletions(taskId, client)])
    if (mine !== loading) return
    extras.notes = notes.items
    extras.completions = completions.items
    extras.loadFailed = false
  } catch (e) {
    if (mine !== loading || handleApiError(e)) return
    console.error('Could not load the notes and history.', e)
    extras.loadFailed = true
  }
}

/** What could not be done, then why. */
const refused = (failed: string, e: unknown) => [failed, reasonOf(e)].filter(Boolean).join(' ')

/** True once the note is added. Notes cannot be changed afterwards, so nothing is undone. */
export async function addTaskNote(taskId: number, body: string, kind: NoteKind | null, client = api): Promise<boolean> {
  const text = body.trim()
  if (!text || extras.busy) return false
  extras.busy = true
  extras.problem = ''
  try {
    const note = await addNote(taskId, text, kind, client)
    if (extras.of === taskId) extras.notes = [...extras.notes, note]
    return true
  } catch (e) {
    if (!handleApiError(e)) {
      console.error('Could not add the note.', e)
      extras.problem = refused(t.form.noteFailed, e)
    }
    return false
  } finally {
    extras.busy = false
  }
}

/** The open task as the server now has it, with what is typed kept on top. */
function took(before: Task, saved: Task): void {
  if (editor.task?.id !== before.id) return
  if (editor.form) editor.form = rebase(before, $state.snapshot(editor.form) as TaskForm, saved)
  editor.task = saved
  updateTasks([saved])
  bump()
}

/** Saves the open task's links at once; they work on a Done task too. */
export async function saveLinks(links: Link[], client = api): Promise<boolean> {
  const task = editor.task ? ($state.snapshot(editor.task) as Task) : null
  if (!task || extras.busy) return false
  extras.busy = true
  extras.problem = ''
  try {
    took(task, await setTaskLinks(task, links, client))
    return true
  } catch (e) {
    if (!handleApiError(e)) {
      console.error('Could not save the links.', e)
      extras.problem = refused(t.form.linksFailed, e)
    }
    return false
  } finally {
    extras.busy = false
  }
}

export async function deleteOpenTask(client = api): Promise<void> {
  const task = editor.task ? ($state.snapshot(editor.task) as Task) : null
  if (!task || editor.saving) return
  editor.saving = true
  editor.problems = []
  try {
    await deleteTask(task, client)
    if (editor.task?.id === task.id) discardTask()
    statusNotice.undoable = false
    statusNotice.message = t.form.deleted(task.title)
    bump()
  } catch (e) {
    if (handleApiError(e)) return
    console.error('Could not delete the task.', e)
    if (editor.task?.id === task.id) editor.problems = [refused(t.form.deleteFailed, e)]
  } finally {
    editor.saving = false
  }
}

/** A copy beside the original. A done parent takes no open subtask, so that copy becomes a task of its own. */
async function copyBeside(task: Task, withSubtasks: boolean, client: typeof api): Promise<Task> {
  const loaded = subtasks.of === task.id ? subtasks.parent : null
  const parent = task.parentId === null ? null : (loaded ?? (await getTask(task.parentId, client)))
  return copyTask(
    task.id,
    {
      ...(!withSubtasks && { includeSubtasks: false }),
      ...(task.parentId !== null && parent?.status !== 'Done' && { parentId: task.parentId }),
    },
    client,
  )
}

const duplicated = (task: Task, withSubtasks: boolean) =>
  withSubtasks ? t.form.duplicated(task.title) : t.form.duplicatedAlone(task.title)

/** Copies a task from its card's menu. Nothing is opened; the notice says it. */
export async function duplicateTask(task: Task, withSubtasks: boolean, client = api): Promise<void> {
  if (statusNotice.busy) return
  statusNotice.busy = true
  statusNotice.undoable = false
  statusNotice.message = ''
  try {
    await copyBeside(task, withSubtasks, client)
    statusNotice.message = duplicated(task, withSubtasks)
    bump()
  } catch (e) {
    if (handleApiError(e)) return
    console.error('Could not duplicate the task.', e)
    statusNotice.message = refused(t.form.duplicateNamedFailed(task.title), e)
  } finally {
    statusNotice.busy = false
  }
}

/** Copies the open task, as saved, with or without its subtasks, and opens the copy. */
export async function duplicateOpenTask(withSubtasks: boolean, client = api): Promise<void> {
  const task = editor.task ? ($state.snapshot(editor.task) as Task) : null
  if (!task || editor.saving) return
  editor.saving = true
  editor.problems = []
  try {
    const copy = await copyBeside(task, withSubtasks, client)
    editor.saving = false
    statusNotice.undoable = false
    statusNotice.message = duplicated(task, withSubtasks)
    bump()
    if (editor.task?.id === task.id) await editTask(copy.id, popover.opener, client)
  } catch (e) {
    if (handleApiError(e)) return
    console.error('Could not duplicate the task.', e)
    if (editor.task?.id === task.id) editor.problems = [refused(t.form.duplicateFailed, e)]
  } finally {
    editor.saving = false
  }
}
