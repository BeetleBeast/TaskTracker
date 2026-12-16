import { describe, expect, it } from 'vitest'
import {
  emptyGroupDraft,
  emptyMilestoneDraft,
  emptyTaskDraft,
  groupRequest,
  milestoneRequest,
  taskRequest,
  validateGroup,
  validateMilestone,
  validateTask,
  type TaskDraft,
} from './forms'

const task = (patch: Partial<TaskDraft> = {}): TaskDraft => ({ ...emptyTaskDraft(), title: 'Water plants', ...patch })

describe('empty drafts', () => {
  it('starts a task as ToDo with everything else empty', () => {
    expect(emptyTaskDraft()).toMatchObject({
      title: '',
      status: 'ToDo',
      dueDate: '',
      priority: '',
      groupIds: [],
      milestoneId: null,
      description: '',
      tags: '',
      repeat: expect.objectContaining({ mode: 'never' }),
      reminders: [],
      blockedBy: [],
    })
  })

  it('starts a group and a milestone empty', () => {
    expect(emptyGroupDraft()).toEqual({ name: '', color: '', parentId: null, username: '', coOwner: false, members: [] })
    expect(emptyMilestoneDraft()).toEqual({ name: '', targetDate: '', groupId: null })
  })

  it('returns a fresh draft each time', () => {
    expect(emptyTaskDraft().groupIds).not.toBe(emptyTaskDraft().groupIds)
  })
})

describe('validateTask', () => {
  it('accepts a title alone', () => {
    expect(validateTask(task())).toEqual([])
  })

  it('rejects an empty title and a title of only spaces', () => {
    expect(validateTask(task({ title: '' }))).toHaveLength(1)
    expect(validateTask(task({ title: '   ' }))).toHaveLength(1)
  })

  it('accepts a 200 character title and rejects 201', () => {
    expect(validateTask(task({ title: 'a'.repeat(200) }))).toEqual([])
    expect(validateTask(task({ title: 'a'.repeat(201) }))).toHaveLength(1)
  })

  it('measures the title after trimming', () => {
    expect(validateTask(task({ title: `  ${'a'.repeat(200)}  ` }))).toEqual([])
  })

  it('rejects a priority outside 1 to 10 or not a number', () => {
    expect(validateTask(task({ priority: '0' }))).toHaveLength(1)
    expect(validateTask(task({ priority: '11' }))).toHaveLength(1)
    expect(validateTask(task({ priority: 'abc' }))).toHaveLength(1)
    expect(validateTask(task({ priority: '2.5' }))).toHaveLength(1)
  })

  it('accepts an empty priority and 1 to 10', () => {
    expect(validateTask(task({ priority: '' }))).toEqual([])
    expect(validateTask(task({ priority: '1' }))).toEqual([])
    expect(validateTask(task({ priority: '10' }))).toEqual([])
  })

  it('reports every problem as a plain sentence', () => {
    const messages = validateTask(task({ title: ' ', priority: '11' }))
    expect(messages).toHaveLength(2)
    for (const m of messages) expect(m).toMatch(/^[A-Z].*\.$/)
  })
})

describe('taskRequest', () => {
  it('sends only the trimmed title and status for an empty draft', () => {
    expect(taskRequest(task({ title: '  Water plants  ' }))).toEqual({ title: 'Water plants', status: 'ToDo' })
  })

  it('ends the due date at 23:59 so a task due today is not overdue yet', () => {
    expect(taskRequest(task({ dueDate: '2026-12-04' })).dueDate).toBe('2026-12-04T23:59:00')
  })

  it('sends the priority as a number', () => {
    expect(taskRequest(task({ priority: '7' })).priority).toBe(7)
  })

  it('parses comma separated tags, dropping blanks', () => {
    expect(taskRequest(task({ tags: 'home, urgent ,' })).tags).toEqual(['home', 'urgent'])
  })

  it('omits empty optional fields entirely', () => {
    const request = taskRequest(task({ dueDate: '', priority: '', tags: ' , ', description: '   ', groupIds: [], milestoneId: null }))
    expect(Object.keys(request).sort()).toEqual(['status', 'title'])
  })

  it('sends groups, milestone, description and status when set', () => {
    expect(
      taskRequest(task({ status: 'Backlog', groupIds: [1, 3], milestoneId: 4, description: ' Front room ' })),
    ).toEqual({ title: 'Water plants', status: 'Backlog', groupIds: [1, 3], milestoneId: 4, description: 'Front room' })
  })

  it('does not share the draft group array with the request', () => {
    const draft = task({ groupIds: [1] })
    expect(taskRequest(draft).groupIds).not.toBe(draft.groupIds)
  })
})

describe('validateGroup', () => {
  it('accepts a name', () => {
    expect(validateGroup({ ...emptyGroupDraft(), name: 'Home' })).toEqual([])
  })

  it('rejects a blank name', () => {
    expect(validateGroup(emptyGroupDraft())).toHaveLength(1)
    expect(validateGroup({ ...emptyGroupDraft(), name: '  ' })).toHaveLength(1)
  })

  it('accepts 100 characters and rejects 101', () => {
    expect(validateGroup({ ...emptyGroupDraft(), name: 'a'.repeat(100) })).toEqual([])
    expect(validateGroup({ ...emptyGroupDraft(), name: 'a'.repeat(101) })).toHaveLength(1)
  })

  it('rejects a slash, which an import reads as a group path separator', () => {
    expect(validateGroup({ ...emptyGroupDraft(), name: 'coding/TaskTracker' })).toHaveLength(1)
  })
})

describe('groupRequest', () => {
  it('omits an empty color and a missing parent', () => {
    expect(groupRequest({ name: ' Home ', color: '', parentId: null })).toEqual({ name: 'Home' })
  })

  it('sends a color and a parent when set', () => {
    expect(groupRequest({ name: 'Home', color: '#3366cc', parentId: 2 })).toEqual({
      name: 'Home',
      color: '#3366cc',
      parentId: 2,
    })
  })
})

describe('validateMilestone', () => {
  it('accepts a name', () => {
    expect(validateMilestone({ ...emptyMilestoneDraft(), name: 'v1.0' })).toEqual([])
  })

  it('rejects a blank name', () => {
    expect(validateMilestone(emptyMilestoneDraft())).toHaveLength(1)
    expect(validateMilestone({ ...emptyMilestoneDraft(), name: '   ' })).toHaveLength(1)
  })

  it('rejects a name over 100 characters or with a slash', () => {
    expect(validateMilestone({ ...emptyMilestoneDraft(), name: 'a'.repeat(101) })).toHaveLength(1)
    expect(validateMilestone({ ...emptyMilestoneDraft(), name: 'a/b' })).toHaveLength(1)
  })
})

describe('milestoneRequest', () => {
  it('omits an empty target date and a missing group', () => {
    expect(milestoneRequest({ name: ' v1.0 ', targetDate: '', groupId: null })).toEqual({ name: 'v1.0' })
  })

  it('sends the target date as the start of that day, plus the group', () => {
    expect(milestoneRequest({ name: 'v1.0', targetDate: '2026-12-01', groupId: 5 })).toEqual({
      name: 'v1.0',
      targetDate: '2026-12-01T00:00:00',
      groupId: 5,
    })
  })
})
