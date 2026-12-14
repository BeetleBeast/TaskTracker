import { describe, expect, it } from 'vitest'
import type { Group, Status, Task } from '../api/types'
import { dueDay, menuTargets, taskMenu, type MenuItem } from './task-menu'

const task = (id: number, status: Status = 'ToDo', more: Partial<Task> = {}) =>
  ({ id, title: `t${id}`, status, priority: null, dueDate: null, groupIds: [], subtaskCount: 0, recurrence: null, ...more }) as Task

describe('a shared task', () => {
  const labels = (sections: MenuItem[][]) => sections.flat().map((item) => item.label)

  it('A_member_gets_no_delete_or_group_edit_controls', () => {
    const shared = { role: 'member', ownerName: 'anna' }
    const all = [
      { id: 1, name: 'Project', parentId: null, shared },
      { id: 2, name: 'Elsewhere', parentId: null, shared },
      { id: 3, name: 'Mine', parentId: null },
    ] as unknown as Parameters<typeof taskMenu>[1]
    const theirs = taskMenu([task(1, 'ToDo', { access: 'member', groupIds: [1], projectIds: [1] })], all, all, new Date(2026, 6, 1))
    expect(labels(theirs)).not.toContain('Delete…')
    expect(find(theirs, 'Groups')!.items!.map((i) => i.label).sort()).toEqual(['Mine', 'Project'])
    expect(labels(taskMenu([task(1, 'ToDo', { access: 'coOwner' })], [], [], new Date(2026, 6, 1)))).toContain('Delete…')
  })
})

const groups = [
  { id: 1, name: 'work', parentId: null },
  { id: 2, name: 'coding', parentId: 1 },
  { id: 3, name: 'home', parentId: null },
] as Group[]

const now = new Date(2026, 11, 8, 15)
const menu = (...tasks: Task[]) => taskMenu(tasks, groups, groups, now)
const labels = (sections: MenuItem[][]) => sections.map((s) => s.map((i) => i.label))
const find = (sections: MenuItem[][], label: string) => sections.flat().find((i) => i.label === label)
const inside = (sections: MenuItem[][], label: string) => find(sections, label)!.items!

describe('menuTargets', () => {
  const visible = [task(1), task(2), task(3)]

  it('is only the task clicked when it is not selected', () => {
    expect(menuTargets(visible[0], new Set([2, 3]), visible).map((t) => t.id)).toEqual([1])
  })

  it('is every selected task with a card here when a selected one is clicked', () => {
    // 9 is selected but has no card in this view.
    expect(menuTargets(visible[1], new Set([2, 3, 9]), visible).map((t) => t.id)).toEqual([2, 3])
  })
})

describe('taskMenu for one task', () => {
  it('has the full set', () => {
    expect(labels(menu(task(1)))).toEqual([
      ['View', 'Edit'],
      ['Start', 'Complete', 'Other status'],
      ['Priority', 'Due', 'Plan for', 'Groups'],
      ['Duplicate', 'Delete…'],
    ])
    expect(inside(menu(task(1)), 'Other status').map((i) => i.label)).toEqual(['Waiting…', 'Review', 'Cancel'])
  })

  it('lists only the moves it can make', () => {
    expect(find(menu(task(1, 'InProgress')), 'Start')).toBeUndefined()
    expect(inside(menu(task(1, 'Backlog')), 'Other status').map((i) => i.label)).toEqual(['Waiting…', 'Cancel'])
  })

  it('offers Reopen and no priority or due date once finished', () => {
    for (const status of ['Done', 'Cancelled'] as const) {
      expect(labels(menu(task(1, status)))).toEqual([['View', 'Edit'], ['Reopen'], ['Groups'], ['Duplicate', 'Delete…']])
    }
  })

  it('offers Skip this time on a repeating task', () => {
    const other = inside(menu(task(1, 'ToDo', { recurrence: 'FREQ=DAILY' })), 'Other status')
    expect(other.at(-1)).toMatchObject({ label: 'Skip this time', action: { kind: 'skip' } })
  })

  it('duplicates with or without subtasks where there are some', () => {
    expect(find(menu(task(1)), 'Duplicate')!.action).toEqual({ kind: 'duplicate', withSubtasks: true })
    expect(inside(menu(task(1, 'ToDo', { subtaskCount: 2 })), 'Duplicate').map((i) => i.action)).toEqual([
      { kind: 'duplicate', withSubtasks: true },
      { kind: 'duplicate', withSubtasks: false },
    ])
  })

  it('ticks the priority and due date the task has', () => {
    const sections = menu(task(1, 'ToDo', { priority: 9, dueDate: '2026-12-09T23:59:00' }))
    expect(inside(sections, 'Priority').filter((i) => i.checked).map((i) => i.label)).toEqual(['High 9'])
    expect(inside(sections, 'Due').filter((i) => i.checked).map((i) => i.label)).toEqual(['Tomorrow'])
    expect(inside(sections, 'Due').map((i) => i.label)).toEqual(['Today', 'Tomorrow', 'Next week', 'No due date'])
  })
})

describe('taskMenu for several tasks', () => {
  it('leaves out what is for one task only', () => {
    expect(labels(menu(task(1), task(2, 'InProgress')))).toEqual([
      ['Start', 'Complete', 'Other status'],
      ['Priority', 'Due', 'Plan for', 'Groups'],
      ['Delete…'],
    ])
  })

  it('reopens only the finished ones of a mix', () => {
    const open = task(1)
    const done = task(2, 'Done')
    const reopen = find(menu(open, done), 'Reopen')!.action
    expect(reopen).toEqual({ kind: 'move', to: 'ToDo', tasks: [done] })
    // The other moves take all of them, so that those which cannot move are counted.
    expect(find(menu(open, done), 'Complete')!.action).toEqual({ kind: 'move', to: 'Done', tasks: [open, done] })
  })

  it('asks what is waited on only for those that can wait', () => {
    const open = task(1)
    const done = task(2, 'Done')
    expect(inside(menu(open, done), 'Other status')[0].action).toEqual({ kind: 'move', to: 'Waiting', tasks: [open] })
  })
})

describe('taskMenu groups', () => {
  const rows = (...tasks: Task[]) => inside(menu(...tasks), 'Groups')

  it('lists them as a tree', () => {
    expect(rows(task(1)).map((r) => [r.label, r.depth])).toEqual([['home', 0], ['work', 0], ['coding', 1]])
  })

  it('adds to all unless every task is in it', () => {
    const some = rows(task(1, 'ToDo', { groupIds: [3] }), task(2))
    expect(some[0]).toMatchObject({ label: 'home', checked: 'mixed', action: { kind: 'group', id: 3, add: true } })
    expect(some[1]).toMatchObject({ label: 'work', checked: false, action: { kind: 'group', id: 1, add: true } })
    const all = rows(task(1, 'ToDo', { groupIds: [3] }))
    expect(all[0]).toMatchObject({ checked: true, action: { kind: 'group', id: 3, add: false } })
  })

  it('cannot untick a group held only through a subgroup', () => {
    const work = rows(task(1, 'ToDo', { groupIds: [2] }))[1]
    expect(work).toMatchObject({ label: 'work', checked: true, disabled: true, hint: 'via a subgroup' })
    expect(work.action).toBeUndefined()
  })

  it('is left out when there are no groups', () => {
    expect(find(taskMenu([task(1)], [], [], now), 'Groups')).toBeUndefined()
  })
})

describe('dueDay', () => {
  it('counts days across the end of a month and of a year', () => {
    expect(dueDay(new Date(2026, 10, 30, 23), 1)).toBe('2026-12-01')
    expect(dueDay(new Date(2026, 11, 28), 7)).toBe('2027-01-04')
  })
})

describe('Plan for', () => {
  const plan = (...tasks: Task[]) => inside(menu(...tasks), 'Plan for')

  it('offers Today, Tomorrow, Next week and no planned day, as plan actions', () => {
    expect(plan(task(1)).map((i) => [i.label, i.action])).toEqual([
      ['Today', { kind: 'plan', day: '2026-12-08' }],
      ['Tomorrow', { kind: 'plan', day: '2026-12-09' }],
      ['Next week', { kind: 'plan', day: '2026-12-15' }],
      ['No planned date', { kind: 'plan', day: null }],
    ])
  })

  it('ticks the planned day the tasks share, and none when it is the due day only', () => {
    expect(plan(task(1, 'ToDo', { scheduledDate: '2026-12-09T00:00:00' })).filter((i) => i.checked).map((i) => i.label)).toEqual(['Tomorrow'])
    expect(plan(task(1, 'ToDo', { scheduledDate: '2026-12-09T00:00:00' }), task(2)).filter((i) => i.checked)).toEqual([])
    expect(plan(task(1)).filter((i) => i.checked).map((i) => i.label)).toEqual(['No planned date'])
  })

  it('is not there for a finished task', () => {
    expect(find(menu(task(1, 'Done')), 'Plan for')).toBeUndefined()
  })
})
