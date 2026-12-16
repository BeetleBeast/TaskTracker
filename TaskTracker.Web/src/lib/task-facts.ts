import { t } from '../i18n'
import { formatDate } from '../i18n/format'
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
  return formatDate(new Date(year, month - 1, date), { weekday: 'short', day: 'numeric', month: 'short', year: 'numeric' })
}

export function taskFacts(task: Task, context: FactContext): Fact[] {
  const names = t.tasks.facts
  const facts: Fact[] = []
  const add = (label: string, value: string | null | undefined, href?: string | null) => {
    if (value) facts.push({ label, value, ...(href && { href }) })
  }

  add(names.status, STATUS_LABELS[task.status])
  if (task.status === 'Waiting') {
    add(names.waitingOn, task.waitingOn)
    add(names.chaseUp, day(task.followUpDate))
  }
  add(names.due, [day(task.dueDate), dueTime(task.dueDate)].filter(Boolean).join(' '))
  add(names.scheduled, day(task.scheduledDate))
  add(names.repeat, describeRepeat(task.recurrence, task.dueDate ?? task.scheduledDate, task.repeatFrom))
  add(names.reminders, (task.reminders ?? []).map(reminderLabel).join(', '))
  if (task.priority != null) add(names.priority, priorityLabel(Number(task.priority)))
  add(
    names.groups,
    groupOptions(context.groups)
      .filter((g) => task.groupIds?.includes(g.id))
      .map((g) => g.label)
      .join(', '),
  )
  const milestone = milestoneOptions(context.milestones, context.groups).find((m) => m.id === task.milestoneId)?.label
  add(names.milestone, task.hiddenMilestone ? names.privateMilestone : milestone)
  add(names.tags, (task.tags ?? []).join(', '))
  add(names.assignee, task.assignee)
  const unit = task.progressUnit ?? ''
  if (task.progressTarget != null) add(names.progress, `${t.tasks.of(task.progress ?? 0, task.progressTarget)} ${unit}`.trim())
  else if (task.progress != null) add(names.progress, `${t.tasks.facts.number(task.progress)} ${unit}`.trim())
  const coordinates = coordinatesText(task)
  add(names.place, task.location || coordinates, mapLink(task.location ?? '', coordinates))
  const blockers = (task.blockedBy ?? []).map((id) => context.blockers.get(id) ?? t.tasks.number(id))
  if (task.hiddenBlockers) blockers.push(privateTasks(Number(task.hiddenBlockers)))
  add(names.blockedBy, blockers.join(', '))
  if (task.hiddenLink) add(names.linkedTo, privateTasks(1))
  return facts
}
