import type { Group, Milestone, Task } from '../api/types'
import { dueTime } from './due'
import { groupOptions, milestoneOptions } from './groups'
import { coordinatesText, mapLink } from './location'
import { priorityLabel } from './priority'
import { reminderLabel } from './reminders'
import { describeRepeat } from './repeat'
import { privateTasks } from './sharing'
import { STATUS_LABELS } from './status'

// A task's details as the view lists them: only what has a value, under the edit window's names.

export type Fact = { label: string; value: string; href?: string }

export type FactContext = {
  /** Archived ones included, so that a task still in one has it named. */
  groups: readonly Pick<Group, 'id' | 'name' | 'parentId'>[]
  milestones: readonly Pick<Milestone, 'id' | 'name' | 'groupId'>[]
  /** Titles of the blocking tasks, as far as they are known. */
  blockers: ReadonlyMap<number, string>
}

/** The date of `YYYY-MM-DD…`, ignoring its time, as the edit window does. */
function day(value: string | null | undefined): string {
  if (!value) return ''
  const [year, month, date] = value.slice(0, 10).split('-').map(Number)
  return new Date(year, month - 1, date).toLocaleDateString(undefined, { weekday: 'short', day: 'numeric', month: 'short', year: 'numeric' })
}

export function taskFacts(task: Task, context: FactContext): Fact[] {
  const facts: Fact[] = []
  const add = (label: string, value: string | null | undefined, href?: string | null) => {
    if (value) facts.push({ label, value, ...(href && { href }) })
  }

  add('Status', STATUS_LABELS[task.status])
  if (task.status === 'Waiting') {
    add('Waiting on', task.waitingOn)
    add('Chase up', day(task.followUpDate))
  }
  add('Due', [day(task.dueDate), dueTime(task.dueDate)].filter(Boolean).join(' '))
  add('Scheduled', day(task.scheduledDate))
  add('Repeat', describeRepeat(task.recurrence, task.dueDate ?? task.scheduledDate, task.repeatFrom))
  add('Reminders', (task.reminders ?? []).map(reminderLabel).join(', '))
  if (task.priority != null) add('Priority', priorityLabel(Number(task.priority)))
  add(
    'Groups',
    groupOptions(context.groups)
      .filter((g) => task.groupIds?.includes(g.id))
      .map((g) => g.label)
      .join(', '),
  )
  const milestone = milestoneOptions(context.milestones, context.groups).find((m) => m.id === task.milestoneId)?.label
  add('Milestone', task.hiddenMilestone ? 'A private milestone' : milestone)
  add('Tags', (task.tags ?? []).join(', '))
  add('Assignee', task.assignee)
  const unit = task.progressUnit ?? ''
  if (task.progressTarget != null) add('Progress', `${task.progress ?? 0} of ${task.progressTarget} ${unit}`.trim())
  else if (task.progress != null) add('Progress', `${task.progress} ${unit}`.trim())
  const coordinates = coordinatesText(task)
  add('Place', task.location || coordinates, mapLink(task.location ?? '', coordinates))
  const blockers = (task.blockedBy ?? []).map((id) => context.blockers.get(id) ?? `Task ${id}`)
  if (task.hiddenBlockers) blockers.push(privateTasks(Number(task.hiddenBlockers)))
  add('Blocked by', blockers.join(', '))
  if (task.hiddenLink) add('Linked to', privateTasks(1))
  return facts
}
