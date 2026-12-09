import type { NewTask, Status, Task, TaskPatch } from '../api/types'
import { coordinatesText, LOCATION_MAX, parseCoordinates } from './location'
import { reminderDtos, reminderKey, reminderRows, validateReminders, type ReminderRow } from './reminders'
import { dueTime, dueValue } from './due'
import { anchorIn, draftOf, ruleOfDraft, validateRepeat, type RepeatDraft, type RepeatFrom } from './repeat'

// The task form: made from a task, and turned back into only the fields that changed. Adding a task
// uses it too: a new task is the changes made to a blank one.

export type TaskForm = {
  title: string
  description: string
  status: Status
  /** `''` or `YYYY-MM-DD`. */
  dueDate: string
  /** `''` (the end of the day) or `HH:mm`. */
  dueTime: string
  /** `''` or `YYYY-MM-DD`. */
  scheduledDate: string
  priority: string
  /** Comma separated. */
  tags: string
  groupIds: number[]
  milestoneId: number | null
  waitingOn: string
  /** `''` or `YYYY-MM-DD`. */
  followUpDate: string
  repeat: RepeatDraft
  /** Whether the next date counts from the schedule or from completing it. */
  repeatFrom: RepeatFrom
  reminders: ReminderRow[]
  progress: string
  progressTarget: string
  progressUnit: string
  assignee: string
  blockedBy: number[]
  /** The place's name or address. */
  location: string
  /** `''` or `lat, lng`. */
  coordinates: string
}

const TITLE_MAX = 200
const ASSIGNEE_MAX = 100
const UNIT_MAX = 20

const numberText = (value: number | null | undefined) => (value === null || value === undefined ? '' : String(value))

export const formOf = (task: Task): TaskForm => ({
  title: task.title,
  description: task.description ?? '',
  status: task.status,
  dueDate: task.dueDate?.slice(0, 10) ?? '',
  dueTime: dueTime(task.dueDate),
  scheduledDate: task.scheduledDate?.slice(0, 10) ?? '',
  priority: numberText(task.priority),
  tags: (task.tags ?? []).join(', '),
  groupIds: [...(task.groupIds ?? [])],
  milestoneId: task.milestoneId ?? null,
  waitingOn: task.waitingOn ?? '',
  followUpDate: task.followUpDate?.slice(0, 10) ?? '',
  repeat: draftOf(task.recurrence, task.dueDate ?? '', task.scheduledDate ?? ''),
  repeatFrom: task.repeatFrom ?? 'Schedule',
  reminders: reminderRows(task.reminders),
  progress: numberText(task.progress),
  progressTarget: numberText(task.progressTarget),
  progressUnit: task.progressUnit ?? '',
  assignee: task.assignee ?? '',
  blockedBy: [...(task.blockedBy ?? [])],
  location: task.location ?? '',
  coordinates: coordinatesText(task),
})

/** What a blank task looks like as a task, to add a new one as its changes. */
const BLANK = {
  title: '',
  description: null,
  status: 'ToDo',
  dueDate: null,
  scheduledDate: null,
  priority: null,
  tags: [],
  groupIds: [],
  milestoneId: null,
  waitingOn: null,
  followUpDate: null,
  recurrence: null,
  reminders: [],
  progress: null,
  progressTarget: null,
  progressUnit: null,
  assignee: null,
  blockedBy: [],
  location: null,
  latitude: null,
  longitude: null,
} as unknown as Task

export const emptyForm = (): TaskForm => formOf(BLANK)

const isNumber = (text: string) => /^\d+(\.\d+)?$/.test(text.trim())

export function validateEdit(form: TaskForm): string[] {
  const problems: string[] = []
  const title = form.title.trim()
  if (title === '') problems.push('Give the task a title.')
  else if (title.length > TITLE_MAX) problems.push(`The title can be at most ${TITLE_MAX} characters.`)
  const priority = form.priority.trim()
  if (priority !== '') {
    const n = Number(priority)
    if (!/^\d+$/.test(priority) || n < 1 || n > 10) problems.push('Priority must be a whole number from 1 to 10.')
  }
  problems.push(...validateRepeat(form.repeat, anchorIn(form.dueDate, form.scheduledDate, form.repeat.dates)))
  if (form.progress.trim() && !isNumber(form.progress)) problems.push('Progress must be a number of 0 or more.')
  if (form.progressTarget.trim() && (!isNumber(form.progressTarget) || Number(form.progressTarget) <= 0))
    problems.push('The target must be a number above 0.')
  const unit = form.progressUnit.trim()
  if (unit && !form.progress.trim() && !form.progressTarget.trim()) problems.push('A unit needs a progress or a target.')
  if (unit.length > UNIT_MAX) problems.push(`The unit can be at most ${UNIT_MAX} characters.`)
  if (form.assignee.trim().length > ASSIGNEE_MAX) problems.push(`The assignee can be at most ${ASSIGNEE_MAX} characters.`)
  problems.push(...validateReminders(form.reminders))
  if (form.location.trim().length > LOCATION_MAX) problems.push(`The place can be at most ${LOCATION_MAX} characters.`)
  if (parseCoordinates(form.coordinates) === 'invalid') problems.push('Coordinates must look like -36.848461, 174.763336.')
  return problems
}

const tagsOf = (text: string) =>
  text
    .split(',')
    .map((tag) => tag.trim())
    .filter(Boolean)

const same = <T>(a: readonly T[], b: readonly T[]) => {
  const [x, y] = [[...a].sort(), [...b].sort()]
  return x.length === y.length && x.every((value, i) => value === y[i])
}

const numberOrNull = (text: string) => (text.trim() ? Number(text) : null)

/** Only what the form changes about the task: nothing untouched is sent, so nothing is overwritten. */
export function patchOf(task: Task, form: TaskForm): TaskPatch {
  const was = formOf(task)
  const patch: TaskPatch = {}
  if (form.title.trim() !== was.title) patch.title = form.title.trim()
  if (form.description.trim() !== was.description.trim()) patch.description = form.description.trim() || null
  if (form.status !== was.status) patch.status = form.status
  // A day without a time ends at 23:59, so a task due on a day is not overdue until it ends. Untouched keeps its stored time.
  if (form.dueDate !== was.dueDate || form.dueTime !== was.dueTime)
    patch.dueDate = form.dueDate ? dueValue(form.dueDate, form.dueTime) : null
  if (form.scheduledDate !== was.scheduledDate)
    patch.scheduledDate = form.scheduledDate ? `${form.scheduledDate}T00:00:00` : null
  if (form.priority.trim() !== was.priority) patch.priority = numberOrNull(form.priority)
  if (!same(tagsOf(form.tags), task.tags ?? [])) patch.tags = tagsOf(form.tags)
  if (!same(form.groupIds, task.groupIds ?? [])) patch.groupIds = [...form.groupIds]
  if (form.milestoneId !== (task.milestoneId ?? null)) patch.milestoneId = form.milestoneId
  // The API takes the wait fields only for a task that ends up Waiting.
  if (form.status === 'Waiting') {
    if (form.waitingOn.trim() !== was.waitingOn) patch.waitingOn = form.waitingOn.trim() || null
    if (form.followUpDate !== was.followUpDate)
      patch.followUpDate = form.followUpDate ? `${form.followUpDate}T09:00:00` : null
  }
  // Compared as the form would write them, so an untouched rule stays as it is stored.
  const rule = ruleOfDraft(form.repeat)
  if (rule !== ruleOfDraft(was.repeat)) patch.recurrence = rule
  if (rule && form.repeatFrom !== was.repeatFrom) patch.repeatFrom = form.repeatFrom
  const reminders = reminderDtos(form.reminders)
  if (reminderKey(reminders) !== reminderKey(task.reminders ?? [])) patch.reminders = reminders
  if (form.progress.trim() !== was.progress) patch.progress = numberOrNull(form.progress)
  if (form.progressTarget.trim() !== was.progressTarget) patch.progressTarget = numberOrNull(form.progressTarget)
  if (form.progressUnit.trim() !== was.progressUnit) patch.progressUnit = form.progressUnit.trim() || null
  if (form.assignee.trim() !== was.assignee) patch.assignee = form.assignee.trim() || null
  if (!same(form.blockedBy, task.blockedBy ?? [])) patch.blockedBy = [...form.blockedBy]
  if (form.location.trim() !== was.location.trim()) patch.location = form.location.trim() || null
  const point = parseCoordinates(form.coordinates)
  // The two come together or not at all. Unreadable text still counts as a change; validateEdit stops it being sent.
  if (point === 'invalid' || coordinatesText(point ?? {}) !== was.coordinates) {
    const sent = point === 'invalid' ? null : point
    patch.latitude = sent?.latitude ?? null
    patch.longitude = sent?.longitude ?? null
  }
  return patch
}

/** A new task: its title and status, and whatever else was filled in. */
export function createRequestOf(form: TaskForm): NewTask {
  return { ...patchOf(BLANK, form), title: form.title.trim(), status: form.status } as NewTask
}

const differs = (a: unknown, b: unknown) =>
  Array.isArray(a) && a.every((v) => typeof v === 'number')
    ? !same(a as number[], b as number[])
    : JSON.stringify(a) !== JSON.stringify(b)

/**
 * Moves the user's edits of `base` onto `latest`, a newer copy of the task: fields they changed keep
 * what they typed, all others take the newer values.
 */
export function rebase(base: Task, form: TaskForm, latest: Task): TaskForm {
  const was = formOf(base)
  const result: Record<string, unknown> = formOf(latest)
  for (const key of Object.keys(form) as (keyof TaskForm)[]) {
    // A repeat counts as changed only if it would be saved differently: weekdays put back in another order do not.
    const changed = key === 'repeat' ? ruleOfDraft(form.repeat) !== ruleOfDraft(was.repeat) : differs(form[key], was[key])
    if (changed) result[key] = form[key]
  }
  return result as TaskForm
}
