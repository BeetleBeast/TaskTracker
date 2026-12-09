import { describe, expect, it } from 'vitest'
import type { Group, Milestone, Task } from '../api/types'
import { taskFacts } from './task-facts'

const bare = {
  id: 1, title: 't', status: 'ToDo', dueDate: null, scheduledDate: null, priority: null, tags: [], groupIds: [],
  milestoneId: null, waitingOn: null, followUpDate: null, recurrence: null, reminders: [], progress: null,
  progressTarget: null, progressUnit: null, assignee: null, blockedBy: [], location: null, latitude: null, longitude: null,
} as unknown as Task

const context = {
  groups: [
    { id: 1, name: 'work', parentId: null },
    { id: 2, name: 'coding', parentId: 1 },
  ] as Group[],
  milestones: [{ id: 5, name: 'V1', groupId: 1 }] as Milestone[],
  blockers: new Map([[9, 'Draft it']]),
}

const facts = (more: Partial<Task>) => Object.fromEntries(taskFacts({ ...bare, ...more }, context).map((f) => [f.label, f.value]))

describe('taskFacts', () => {
  it('says only the status of a task with nothing else', () => {
    expect(taskFacts(bare, context)).toEqual([{ label: 'Status', value: 'To do' }])
  })

  it('says each field that has a value', () => {
    const said = facts({
      status: 'Waiting', waitingOn: 'Sam', followUpDate: '2026-12-10T09:00:00', dueDate: '2026-12-12T23:59:00',
      scheduledDate: '2026-12-11T00:00:00', recurrence: 'FREQ=WEEKLY', reminders: [{ minutesBefore: 1440, of: 'Due' }],
      priority: 9, groupIds: [2], milestoneId: 5, tags: ['a', 'b'], assignee: 'Ann', progress: 2, progressTarget: 5,
      progressUnit: 'pages', location: 'Town hall', blockedBy: [9, 10],
    })
    expect(Object.keys(said)).toEqual([
      'Status', 'Waiting on', 'Chase up', 'Due', 'Scheduled', 'Repeat', 'Reminders', 'Priority', 'Groups', 'Milestone',
      'Tags', 'Assignee', 'Progress', 'Place', 'Blocked by',
    ])
    expect(said['Due']).toContain('12')
    expect(said['Repeat']).toBe('Weekly on Saturday')
    expect(said['Priority']).toBe('High 9')
    expect(said['Groups']).toBe('work / coding')
    expect(said['Milestone']).toBe('V1 (work)')
    expect(said['Tags']).toBe('a, b')
    expect(said['Progress']).toBe('2 of 5 pages')
    // A blocker whose title is not known yet is still named.
    expect(said['Blocked by']).toBe('Draft it, Task 10')
  })

  it('links a place to the map, also one that is only coordinates', () => {
    const [, place] = taskFacts({ ...bare, latitude: 51.5, longitude: 4.5 }, context)
    expect(place.label).toBe('Place')
    expect(place.value).toContain('51.5')
    expect(place.href).toContain('http')
  })
})

describe('taskFacts, the due time', () => {
  it('ends the due day with its time, only when it has one', () => {
    expect(facts({ dueDate: '2026-12-11T17:00:00' })['Due']).toMatch(/ 17:00$/)
    expect(facts({ dueDate: '2026-12-11T23:59:00' })['Due']).not.toMatch(/\d:\d\d/)
  })
})
