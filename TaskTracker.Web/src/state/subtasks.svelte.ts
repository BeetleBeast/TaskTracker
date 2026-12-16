import { t } from '../i18n'
import { api } from '../api/client'
import { createTask, getTask, listTasks } from '../api/tasks'
import type { Task } from '../api/types'
import { reasonOf } from '../api/unwrap'
import { bump, data } from './data.svelte'
import { handleApiError } from './session.svelte'
import { moveTasks, statusNotice } from './status-changes.svelte'

/* The subtasks of the open task: reading them, adding one and ticking one off. */

/** The most the API gives in one page. */
export const SUBTASK_LIMIT = 500

export const subtasks = $state({
  /** The task whose subtasks these are. */
  of: null as number | null,
  items: [] as Task[],
  total: 0,
  /** That task's own parent, when it is a subtask itself. */
  parent: null as Task | null,
  loadFailed: false,
  adding: false,
  addProblem: '',
})

/** Titles typed and not yet added, by parent. Kept so that closing the task does not lose them. */
export const newTitles = $state<Record<number, string>>({})

/** Goes up with every load, so that the answer to an earlier one is ignored. */
let loading = 0

export async function loadSubtasks(task: Pick<Task, 'id' | 'parentId'>, client = api): Promise<void> {
  // The same task read again keeps its list while the new one comes: nothing flickers.
  if (subtasks.of !== task.id) {
    subtasks.of = task.id
    subtasks.items = []
    subtasks.total = 0
    subtasks.parent = null
    subtasks.addProblem = ''
  }
  const mine = ++loading
  try {
    const [page, parent] = await Promise.all([
      listTasks({ parentId: task.id, sort: 'Rank', limit: SUBTASK_LIMIT }, client),
      task.parentId === null ? null : getTask(task.parentId, client),
    ])
    if (mine !== loading) return
    subtasks.items = page.items
    subtasks.total = page.total
    subtasks.parent = parent
    subtasks.loadFailed = false
  } catch (e) {
    if (mine !== loading || handleApiError(e)) return
    console.error('Could not load the subtasks.', e)
    subtasks.loadFailed = true
  }
}

export async function addSubtask(parentId: number, client = api): Promise<void> {
  const typed = newTitles[parentId] ?? ''
  const title = typed.trim()
  if (!title || subtasks.adding) return
  subtasks.adding = true
  subtasks.addProblem = ''
  try {
    await createTask({ title, parentId }, client)
    // Something typed while it was being added is the next one.
    if (newTitles[parentId] === typed) delete newTitles[parentId]
    bump()
  } catch (e) {
    if (handleApiError(e)) return
    console.error('Could not add the subtask.', e)
    if (subtasks.of === parentId) {
      subtasks.addProblem = [t.form.subtaskFailed, reasonOf(e)].filter(Boolean).join(' ')
    } else {
      // Another task is open by now: the notice says it, and the title waits in its own box.
      statusNotice.undoable = false
      statusNotice.message = [t.form.notAddedAsSubtask(title), reasonOf(e)].filter(Boolean).join(' ')
    }
  } finally {
    subtasks.adding = false
  }
}

/** Completes or reopens one, the way it is done anywhere else, so that it is said and can be undone. */
export async function setSubtaskDone(sub: Task, done: boolean, client = api): Promise<void> {
  const revision = data.revision
  await moveTasks([$state.snapshot(sub) as Task], done ? 'Done' : 'ToDo', undefined, client)
  // A refused one may have changed elsewhere: the list is read again all the same.
  if (data.revision === revision) bump()
}
