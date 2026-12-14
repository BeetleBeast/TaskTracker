import { OPEN_STATUSES, type Group, type Status, type Task } from '../api/types'
import { selectedTasks } from './board-selection'
import { groupTree, isInGroup } from './groups'
import { canDelete, offeredGroups } from './sharing'
import { PRIORITY_BANDS, priorityLabel } from './priority'
import { buttonsFor, canMove, canSkip, type MoveButton } from './status-moves'
import { plannedDay } from './week'

// What the menu of a task card offers, for one task or for several selected ones.

export type MenuAction =
  | { kind: 'view' | 'edit' | 'skip' | 'delete' }
  /** `tasks` are those to move; any that cannot are counted and said. */
  | { kind: 'move'; to: Status; tasks: Task[] }
  | { kind: 'priority'; value: number | null }
  /** `day` is `YYYY-MM-DD`. */
  | { kind: 'due'; day: string | null }
  /** `day` is `YYYY-MM-DD`; null takes the planned day away. */
  | { kind: 'plan'; day: string | null }
  | { kind: 'group'; id: number; add: boolean }
  | { kind: 'duplicate'; withSubtasks: boolean }

export type MenuItem = {
  label: string
  action?: MenuAction
  /** A submenu. */
  items?: MenuItem[]
  checked?: boolean | 'mixed'
  disabled?: boolean
  hint?: string
  danger?: boolean
  /** How deep a group is nested. */
  depth?: number
}

/** The tasks a menu opened on `clicked` acts on: all selected ones with a card here, if it is selected. */
export function menuTargets(clicked: Task, selected: ReadonlySet<number>, visible: readonly Task[]): Task[] {
  return selected.has(clicked.id) ? selectedTasks([[clicked], visible], selected) : [clicked]
}

/** `YYYY-MM-DD`, so many days after `now`. */
export function dueDay(now: Date, days: number): string {
  const date = new Date(now.getFullYear(), now.getMonth(), now.getDate() + days)
  const two = (n: number) => String(n).padStart(2, '0')
  return `${date.getFullYear()}-${two(date.getMonth() + 1)}-${two(date.getDate())}`
}

const DUE_CHOICES: { label: string; days: number }[] = [
  { label: 'Today', days: 0 },
  { label: 'Tomorrow', days: 1 },
  { label: 'Next week', days: 7 },
]

/** The moves that get their own line; the rest go under "Other status". */
const MAIN: readonly MoveButton['label'][] = ['Start', 'Complete', 'Reopen']
const ORDER: readonly MoveButton['label'][] = ['Start', 'Complete', 'Reopen', 'Waiting', 'Review', 'Cancel']

function moveItem(label: MoveButton['label'], to: Status, tasks: readonly Task[]): MenuItem {
  // To do is also where an open task may go, so Reopen takes only the finished ones. A wait is asked
  // about by name, so only those that can wait go into it.
  const those =
    label === 'Reopen'
      ? tasks.filter((t) => !OPEN_STATUSES.includes(t.status))
      : to === 'Waiting'
        ? tasks.filter((t) => canMove(t.status, to))
        : [...tasks]
  return { label: label === 'Waiting' ? 'Waiting…' : label, action: { kind: 'move', to, tasks: those } }
}

function statusItems(tasks: readonly Task[]): MenuItem[] {
  const offered = new Map<MoveButton['label'], Status>()
  for (const task of tasks) for (const button of buttonsFor(task.status)) offered.set(button.label, button.to)
  const found = ORDER.filter((label) => offered.has(label))
  const items = found.filter((l) => MAIN.includes(l)).map((l) => moveItem(l, offered.get(l)!, tasks))
  const others = found.filter((l) => !MAIN.includes(l)).map((l) => moveItem(l, offered.get(l)!, tasks))
  if (tasks.length === 1 && canSkip(tasks[0])) others.push({ label: 'Skip this time', action: { kind: 'skip' } })
  if (others.length > 0) items.push({ label: 'Other status', items: others })
  return items
}

function priorityItems(open: readonly Task[]): MenuItem[] {
  const item = (label: string, value: number | null): MenuItem => ({
    label,
    action: { kind: 'priority', value },
    checked: open.every((t) => (t.priority ?? null) === value),
  })
  return [...PRIORITY_BANDS.flatMap((band) => band.values.map((n) => item(priorityLabel(n), n))), item('None', null)]
}

function dueItems(open: readonly Task[], now: Date): MenuItem[] {
  const item = (label: string, day: string | null): MenuItem => ({
    label,
    action: { kind: 'due', day },
    checked: open.every((t) => (t.dueDate?.slice(0, 10) ?? null) === day),
  })
  return [...DUE_CHOICES.map((c) => item(c.label, dueDay(now, c.days))), item('No due date', null)]
}

function planItems(open: readonly Task[], now: Date): MenuItem[] {
  const item = (label: string, day: string | null): MenuItem => ({
    label,
    action: { kind: 'plan', day },
    checked: open.every((t) => plannedDay(t) === day),
  })
  return [...DUE_CHOICES.map((c) => item(c.label, dueDay(now, c.days))), item('No planned date', null)]
}

function groupItems(tasks: readonly Task[], groups: readonly Group[], all: readonly Group[]): MenuItem[] {
  return groupTree(groups).map((row) => {
    const within = tasks.filter((t) => isInGroup(t.groupIds, row.id, all)).length
    const direct = tasks.some((t) => t.groupIds.includes(row.id))
    const checked = within === tasks.length ? true : within > 0 ? ('mixed' as const) : false
    const item: MenuItem = { label: row.name, depth: row.depth, checked }
    // There is nothing to take out of a group that is only held through one inside it.
    if (checked === true && !direct) return { ...item, disabled: true, hint: 'via a subgroup' }
    return { ...item, action: { kind: 'group', id: row.id, add: checked !== true } }
  })
}

/**
 * The menu's sections for these tasks. `groups` are the ones to offer; `allGroups` includes archived
 * ones, which still count for being in their parent.
 */
export function taskMenu(
  tasks: readonly Task[],
  groups: readonly Group[],
  allGroups: readonly Group[],
  now: Date,
): MenuItem[][] {
  const one = tasks.length === 1 ? tasks[0] : null
  const open = tasks.filter((t) => OPEN_STATUSES.includes(t.status))

  const fields: MenuItem[] = []
  if (open.length > 0) {
    fields.push(
      { label: 'Priority', items: priorityItems(open) },
      { label: 'Due', items: dueItems(open, now) },
      { label: 'Plan for', items: planItems(open, now) },
    )
  }
  // What every one of them may be put in.
  const each = tasks.map((task) => new Set(offeredGroups(task, allGroups).map((g) => g.id)))
  const offered = groups.filter((g) => each.every((ids) => ids.has(g.id)))
  if (offered.length > 0) fields.push({ label: 'Groups', items: groupItems(tasks, offered, allGroups) })

  const last: MenuItem[] = tasks.every(canDelete) ? [{ label: 'Delete…', action: { kind: 'delete' }, danger: true }] : []
  if (one) {
    const copy = (label: string, withSubtasks: boolean): MenuItem => ({ label, action: { kind: 'duplicate', withSubtasks } })
    last.unshift(
      one.subtaskCount > 0
        ? { label: 'Duplicate', items: [copy('With subtasks', true), copy('Without subtasks', false)] }
        : copy('Duplicate', true),
    )
  }

  const first: MenuItem[] = one ? [{ label: 'View', action: { kind: 'view' } }, { label: 'Edit', action: { kind: 'edit' } }] : []
  return [first, statusItems(tasks), fields, last].filter((section) => section.length > 0)
}
