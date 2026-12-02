import type { NewGroup, NewMilestone, NewTask, Status } from '../api/types'

export type TaskDraft = {
  title: string
  status: Status
  /** '' or YYYY-MM-DD. */
  dueDate: string
  /** '' or '1' to '10'. */
  priority: string
  groupIds: number[]
  milestoneId: number | null
  description: string
  /** Comma separated. */
  tags: string
}

export type GroupDraft = { name: string; color: string; parentId: number | null }

export type MilestoneDraft = { name: string; targetDate: string; groupId: number | null }

const TITLE_MAX = 200
const NAME_MAX = 100

export function emptyTaskDraft(): TaskDraft {
  return { title: '', status: 'ToDo', dueDate: '', priority: '', groupIds: [], milestoneId: null, description: '', tags: '' }
}

export function emptyGroupDraft(): GroupDraft {
  return { name: '', color: '', parentId: null }
}

export function emptyMilestoneDraft(): MilestoneDraft {
  return { name: '', targetDate: '', groupId: null }
}

function validateName(raw: string, what: string): string[] {
  const name = raw.trim()
  if (name === '') return [`Give the ${what} a name.`]
  const problems: string[] = []
  if (name.length > NAME_MAX) problems.push(`The ${what} name can be at most ${NAME_MAX} characters.`)
  if (name.includes('/')) problems.push(`The ${what} name cannot contain a slash.`)
  return problems
}

export function validateTask(d: TaskDraft): string[] {
  const problems: string[] = []
  const title = d.title.trim()
  if (title === '') problems.push('Give the task a title.')
  else if (title.length > TITLE_MAX) problems.push(`The title can be at most ${TITLE_MAX} characters.`)
  const priority = d.priority.trim()
  if (priority !== '') {
    const n = Number(priority)
    if (!/^\d+$/.test(priority) || n < 1 || n > 10) problems.push('Priority must be a whole number from 1 to 10.')
  }
  return problems
}

export function validateGroup(d: GroupDraft): string[] {
  return validateName(d.name, 'group')
}

export function validateMilestone(d: MilestoneDraft): string[] {
  return validateName(d.name, 'milestone')
}

export function taskRequest(d: TaskDraft): NewTask {
  const request: NewTask = { title: d.title.trim(), status: d.status }
  if (d.dueDate !== '') request.dueDate = `${d.dueDate}T23:59:00`
  if (d.priority.trim() !== '') request.priority = Number(d.priority)
  if (d.groupIds.length > 0) request.groupIds = [...d.groupIds]
  if (d.milestoneId !== null) request.milestoneId = d.milestoneId
  const description = d.description.trim()
  if (description !== '') request.description = description
  const tags = d.tags
    .split(',')
    .map((t) => t.trim())
    .filter((t) => t !== '')
  if (tags.length > 0) request.tags = tags
  return request
}

export function groupRequest(d: GroupDraft): NewGroup {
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
