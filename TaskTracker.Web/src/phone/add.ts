import type { NewTask } from '../api/types'
import { priorityBand } from '../lib/priority'

export type AddPriority = 'none' | 'normal' | 'high'
export type AddForm = { title: string; day: string | null; groupIds: number[]; priority: AddPriority }

/** The numbers behind the sheet's priority chips: the middle of Medium, and the start of High (see lib/priority). */
const PRIORITY: Record<AddPriority, number | null> = { none: null, normal: 5, high: 8 }

/** The task the Add sheet sends, or null for a blank title. The day is when to do it: scheduledDate, never dueDate. */
export function newTaskFrom(form: AddForm): NewTask | null {
  const title = form.title.trim()
  if (!title) return null
  return {
    title,
    scheduledDate: form.day ? `${form.day}T00:00:00` : null,
    groupIds: [...form.groupIds],
    priority: PRIORITY[form.priority],
  }
}

/** The sheet's fields for a task already in the outbox, to fix it and send it again. */
export function formFrom(task: NewTask): AddForm {
  const priority = task.priority == null ? 'none' : priorityBand(task.priority) === 'high' ? 'high' : 'normal'
  return { title: task.title, day: task.scheduledDate?.slice(0, 10) ?? null, groupIds: [...(task.groupIds ?? [])], priority }
}
