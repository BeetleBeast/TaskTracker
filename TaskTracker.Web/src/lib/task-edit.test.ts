import { describe, expect, it } from 'vitest'
import type { Task } from '../api/types'
import { formOf, patchOf, rebase, validateEdit } from './task-edit'

const task = (more: Partial<Task> = {}) =>
  ({
    id: 1,
    title: 'Call',
    description: 'About the quote',
    status: 'ToDo',
    dueDate: '2026-12-04T09:30:00',
    priority: 3,
    tags: ['a', 'b'],
    groupIds: [1, 2],
    milestoneId: 4,
    waitingOn: null,
    followUpDate: null,
    version: 'V1',
    ...more,
  }) as Task

const edit = (change: Partial<ReturnType<typeof formOf>>, base = task()) => patchOf(base, { ...formOf(base), ...change })

describe('patchOf', () => {
  it('is empty for an untouched form', () => {
    expect(patchOf(task(), formOf(task()))).toEqual({})
    const waiting = task({ status: 'Waiting', waitingOn: 'Sam', followUpDate: '2026-12-05T14:00:00' })
    expect(patchOf(waiting, formOf(waiting))).toEqual({})
  })

  it('ignores the order of tags and groups', () => {
    expect(edit({ tags: 'b, a', groupIds: [2, 1] })).toEqual({})
  })

  it('sends only what changed, with the title trimmed', () => {
    expect(edit({ title: '  Call Sam ' })).toEqual({ title: 'Call Sam' })
    expect(edit({ priority: '5', tags: 'a, c' })).toEqual({ priority: 5, tags: ['a', 'c'] })
  })

  it('leaves an untouched due date alone, and ends a new one at the end of its day', () => {
    expect(edit({ title: 'x' })).toEqual({ title: 'x' })
    expect(edit({ dueDate: '2026-12-08' })).toEqual({ dueDate: '2026-12-08T23:59:00' })
  })

  it('clears with null', () => {
    expect(edit({ dueDate: '', priority: '', description: ' ', milestoneId: null })).toEqual({
      dueDate: null,
      priority: null,
      description: null,
      milestoneId: null,
    })
  })

  it('sends the wait with a move to Waiting', () => {
    expect(edit({ status: 'Waiting', waitingOn: 'Sam', followUpDate: '2026-12-05' })).toEqual({
      status: 'Waiting',
      waitingOn: 'Sam',
      followUpDate: '2026-12-05T09:00:00',
    })
  })

  it('sends no wait fields when leaving Waiting, as the API refuses them', () => {
    const waiting = task({ status: 'Waiting', waitingOn: 'Sam', followUpDate: '2026-12-05T14:00:00' })
    expect(edit({ status: 'ToDo' }, waiting)).toEqual({ status: 'ToDo' })
  })
})

describe('validateEdit', () => {
  it('has the same limits as adding', () => {
    expect(validateEdit(formOf(task()))).toEqual([])
    expect(validateEdit({ ...formOf(task()), title: ' ' })).toHaveLength(1)
    expect(validateEdit({ ...formOf(task()), priority: '11' })).toHaveLength(1)
  })
})

describe('rebase', () => {
  it('keeps what the user typed and takes the rest from the newer task', () => {
    const typed = { ...formOf(task()), title: 'My title' }
    const latest = task({ priority: 9, description: 'Changed elsewhere', groupIds: [3], version: 'V2' })

    const form = rebase(task(), typed, latest)

    expect(form).toMatchObject({ title: 'My title', priority: '9', description: 'Changed elsewhere', groupIds: [3] })
    expect(patchOf(latest, form)).toEqual({ title: 'My title' })
  })
})
