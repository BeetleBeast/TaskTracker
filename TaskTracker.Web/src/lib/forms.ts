import { t } from '../i18n'
import type { NewGroup, NewMilestone, NewTask } from '../api/types'
import { createRequestOf, emptyForm, validateEdit, type TaskForm } from './task-edit'
import type { NewPerson } from './new-people'

/** Adding a task uses the same form as editing one. */
export type TaskDraft = TaskForm

export type GroupDraft = {
  name: string
  color: string
  parentId: number | null
  /** What is typed in the People box, and the role chosen for them. */
  username: string
  coOwner: boolean
  /** Who to add once the group is there. */
  members: NewPerson[]
}

export type MilestoneDraft = { name: string; targetDate: string; groupId: number | null }

const TITLE_MAX = 200
const NAME_MAX = 100

export function emptyTaskDraft(): TaskDraft {
  return emptyForm()
}

export function emptyGroupDraft(): GroupDraft {
  return { name: '', color: '', parentId: null, username: '', coOwner: false, members: [] }
}

export function emptyMilestoneDraft(): MilestoneDraft {
  return { name: '', targetDate: '', groupId: null }
}

function validateName(raw: string, what: 'group' | 'milestone'): string[] {
  const name = raw.trim()
  if (name === '') return [t.shell.names.missing(what)]
  const problems: string[] = []
  if (name.length > NAME_MAX) problems.push(t.shell.names.tooLong(what, NAME_MAX))
  if (name.includes('/')) problems.push(t.shell.names.slash(what))
  return problems
}

export function validateTask(d: TaskDraft): string[] {
  return validateEdit(d)
}

export function validateGroup(d: Pick<GroupDraft, 'name'>): string[] {
  return validateName(d.name, 'group')
}

export function validateMilestone(d: MilestoneDraft): string[] {
  return validateName(d.name, 'milestone')
}

export function taskRequest(d: TaskDraft): NewTask {
  return createRequestOf(d)
}

export function groupRequest(d: Pick<GroupDraft, 'name' | 'color' | 'parentId'>): NewGroup {
  const request: NewGroup = { name: d.name.trim() }
  if (d.color.trim() !== '') request.color = d.color.trim()
  if (d.parentId !== null) request.parentId = d.parentId
  return request
}

export function milestoneRequest(d: MilestoneDraft): NewMilestone {
  const request: NewMilestone = { name: d.name.trim() }
  if (d.targetDate !== '') request.targetDate = `${d.targetDate}T00:00:00`
  if (d.groupId !== null) request.groupId = d.groupId
  return request
}
