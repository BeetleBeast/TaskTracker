import type { Status, Task, TaskPatch } from '../api/types'
import { emptyTaskDraft, validateTask } from './forms'

// The task popover's form: made from a task, and turned back into only the fields that changed.

export type TaskForm = {
  title: string
  description: string
  status: Status
  /** `''` or `YYYY-MM-DD`. */
  dueDate: string
  priority: string
  /** Comma separated. */
  tags: string
  groupIds: number[]
  milestoneId: number | null
  waitingOn: string
  /** `''` or `YYYY-MM-DD`. */
  followUpDate: string
}

export const formOf = (task: Task): TaskForm => ({
  title: task.title,
  description: task.description ?? '',
  status: task.status,
  dueDate: task.dueDate?.slice(0, 10) ?? '',
  priority: task.priority === null ? '' : String(task.priority),
  tags: task.tags.join(', '),
  groupIds: [...task.groupIds],
  milestoneId: task.milestoneId,
  waitingOn: task.waitingOn ?? '',
  followUpDate: task.followUpDate?.slice(0, 10) ?? '',
})

export const validateEdit = (form: TaskForm): string[] =>
  validateTask({ ...emptyTaskDraft(), title: form.title, priority: form.priority })

const tagsOf = (text: string) =>
  text
    .split(',')
    .map((tag) => tag.trim())
    .filter(Boolean)

const same = <T>(a: readonly T[], b: readonly T[]) => {
  const [x, y] = [[...a].sort(), [...b].sort()]
  return x.length === y.length && x.every((value, i) => value === y[i])
}

/** Only what the form changes about the task: nothing untouched is sent, so nothing is overwritten. */
export function patchOf(task: Task, form: TaskForm): TaskPatch {
  const was = formOf(task)
  const patch: TaskPatch = {}
  if (form.title.trim() !== was.title) patch.title = form.title.trim()
  if (form.description.trim() !== was.description.trim()) patch.description = form.description.trim() || null
  if (form.status !== was.status) patch.status = form.status
  // Compared by day, so an untouched date keeps its time. A task due on a day is not overdue until it ends.
  if (form.dueDate !== was.dueDate) patch.dueDate = form.dueDate ? `${form.dueDate}T23:59:00` : null
  if (form.priority.trim() !== was.priority) patch.priority = form.priority.trim() ? Number(form.priority) : null
  if (!same(tagsOf(form.tags), task.tags)) patch.tags = tagsOf(form.tags)
  if (!same(form.groupIds, task.groupIds)) patch.groupIds = form.groupIds
  if (form.milestoneId !== task.milestoneId) patch.milestoneId = form.milestoneId
  // The API takes the wait fields only for a task that ends up Waiting.
  if (form.status === 'Waiting') {
    if (form.waitingOn.trim() !== was.waitingOn) patch.waitingOn = form.waitingOn.trim() || null
    if (form.followUpDate !== was.followUpDate)
      patch.followUpDate = form.followUpDate ? `${form.followUpDate}T09:00:00` : null
  }
  return patch
}

/**
 * Moves the user's edits of `base` onto `latest`, a newer copy of the task: fields they changed keep
 * what they typed, all others take the newer values.
 */
export function rebase(base: Task, form: TaskForm, latest: Task): TaskForm {
  const was = formOf(base)
  const result: Record<string, unknown> = formOf(latest)
  for (const key of Object.keys(form) as (keyof TaskForm)[]) {
    const [now, before] = [form[key], was[key]]
    const changed = Array.isArray(now) ? !same(now, before as number[]) : now !== before
    if (changed) result[key] = now
  }
  return result as TaskForm
}
