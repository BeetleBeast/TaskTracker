import { describe, expect, it } from 'vitest'
import type { Task } from '../api/types'
import { plainDraft } from './repeat'
import { createRequestOf, emptyForm, formOf, patchOf, rebase, validateEdit } from './task-edit'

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

const daily = plainDraft(emptyForm().repeat, 'days')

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

  it('leaves an untouched due date alone, moves a timed one keeping its time, and ends a new one at the end of its day', () => {
    expect(edit({ title: 'x' })).toEqual({ title: 'x' })
    expect(edit({ dueDate: '2026-12-08' })).toEqual({ dueDate: '2026-12-08T09:30:00' })
    expect(edit({ dueDate: '2026-12-08' }, task({ dueDate: '2026-12-04T23:59:00' }))).toEqual({ dueDate: '2026-12-08T23:59:00' })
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

describe('the fields beyond the basics', () => {
  const full = task({
    scheduledDate: '2026-12-01T00:00:00',
    recurrence: 'FREQ=WEEKLY;BYDAY=MO',
    reminders: [{ minutesBefore: 60, of: 'Due' }],
    progress: 120,
    progressTarget: 400,
    progressUnit: 'EUR',
    assignee: 'Sam',
    blockedBy: [7, 8],
  })

  it('sends nothing for them untouched, also when the task does not have them', () => {
    expect(patchOf(full, formOf(full))).toEqual({})
    expect(edit({ reminders: [] })).toEqual({})
  })

  it('sends each as the API takes it', () => {
    expect(edit({ scheduledDate: '2026-12-02', repeat: daily })).toEqual({
      scheduledDate: '2026-12-02T00:00:00',
      recurrence: 'FREQ=DAILY',
    })
    expect(edit({ reminders: [{ amount: '1', unit: 'days', of: 'Due' }] })).toEqual({
      reminders: [{ minutesBefore: 1440, of: 'Due' }],
    })
    expect(edit({ progress: '3', progressTarget: '10', progressUnit: ' pages ', assignee: ' Kim ', blockedBy: [9] })).toEqual({
      progress: 3,
      progressTarget: 10,
      progressUnit: 'pages',
      assignee: 'Kim',
      blockedBy: [9],
    })
  })

  it('clears them with null or an empty list', () => {
    expect(patchOf(full, { ...formOf(full), repeat: { ...formOf(full).repeat, mode: 'never' }, reminders: [], progress: '', progressTarget: '', progressUnit: '', assignee: '', blockedBy: [], scheduledDate: '' })).toEqual({
      recurrence: null,
      reminders: [],
      progress: null,
      progressTarget: null,
      progressUnit: null,
      assignee: null,
      blockedBy: [],
      scheduledDate: null,
    })
  })

  it('ignores the order of reminders and blockers', () => {
    const two = task({ reminders: [{ minutesBefore: 60, of: 'Due' }, { minutesBefore: 0, of: 'Scheduled' }], blockedBy: [1, 2] })
    const form = formOf(two)
    expect(patchOf(two, { ...form, reminders: [...form.reminders].reverse(), blockedBy: [2, 1] })).toEqual({})
  })
})

describe('validateEdit, the fields beyond the basics', () => {
  const ok = { ...formOf(task()) }
  it('wants a date for a repeat and a rule for a custom repeat', () => {
    expect(validateEdit({ ...ok, dueDate: '', repeat: daily })).toEqual(['A repeating task needs a due or scheduled date.'])
    expect(validateEdit({ ...ok, repeat: { ...daily, mode: 'text', text: ' ' } })).toEqual(['Type a repeat rule, such as FREQ=WEEKLY;BYDAY=MO.'])
  })

  it('accepts a scheduled date after the due date: planned late', () => {
    expect(validateEdit({ ...ok, scheduledDate: '2026-12-09' })).toEqual([])
  })

  it('checks progress, its unit and the reminders', () => {
    expect(validateEdit({ ...ok, progress: '-1' })).toEqual(['Progress must be a number of 0 or more.'])
    expect(validateEdit({ ...ok, progressTarget: '0' })).toEqual(['The target must be a number above 0.'])
    expect(validateEdit({ ...ok, progressUnit: 'pages' })).toEqual(['A unit needs a progress or a target.'])
    expect(validateEdit({ ...ok, reminders: [{ amount: 'x', unit: 'days', of: 'Due' }] })).toEqual(['A reminder needs a whole number of 0 or more.'])
  })
})

describe('createRequestOf', () => {
  it('sends the title and status, and only what was filled in', () => {
    expect(createRequestOf({ ...emptyForm(), title: ' Call ' })).toEqual({ title: 'Call', status: 'ToDo' })
    expect(createRequestOf({ ...emptyForm(), title: 'Call', repeat: daily, dueDate: '2026-12-04', blockedBy: [3] })).toEqual({
      title: 'Call',
      status: 'ToDo',
      dueDate: '2026-12-04T23:59:00',
      recurrence: 'FREQ=DAILY',
      blockedBy: [3],
    })
  })
})

describe('the place', () => {
  const placed = () => task({ location: 'Home', latitude: -36.8, longitude: 174.7 })

  it('is in the form, and untouched sends nothing', () => {
    expect(formOf(placed())).toMatchObject({ location: 'Home', coordinates: '-36.8, 174.7' })
    expect(patchOf(placed(), formOf(placed()))).toEqual({})
    expect(edit({ coordinates: '-36.800000,174.7' }, placed())).toEqual({})
  })

  it('sends the text trimmed, and both coordinates together', () => {
    expect(edit({ location: ' Work ', coordinates: '1, 2' })).toEqual({ location: 'Work', latitude: 1, longitude: 2 })
  })

  it('clears with null', () => {
    expect(edit({ location: ' ', coordinates: '' }, placed())).toEqual({ location: null, latitude: null, longitude: null })
  })

  it('counts unreadable coordinates as a change, and says what is wrong', () => {
    const form = { ...formOf(task()), coordinates: 'here' }
    expect(Object.keys(patchOf(task(), form))).not.toHaveLength(0)
    expect(validateEdit(form)).toEqual(['Coordinates must look like -36.848461, 174.763336.'])
  })

  it('refuses a place over 200 characters', () => {
    expect(validateEdit({ ...formOf(task()), location: 'x'.repeat(201) })).toEqual(['The place can be at most 200 characters.'])
    expect(validateEdit({ ...formOf(task()), location: ` ${'x'.repeat(200)} ` })).toEqual([])
  })

  it('goes with a new task', () => {
    expect(createRequestOf({ ...emptyForm(), title: 'x', location: 'Home', coordinates: '1, 2' })).toMatchObject({
      location: 'Home',
      latitude: 1,
      longitude: 2,
    })
    expect(createRequestOf({ ...emptyForm(), title: 'x' })).not.toHaveProperty('latitude')
  })
})

describe('the repeat', () => {
  const stored = task({ dueDate: '2026-12-14T09:00:00', recurrence: 'rrule:byday=th,mo;freq=weekly', repeatFrom: 'Completion' })

  it('is not sent untouched, however it was written', () => {
    expect(patchOf(stored, formOf(stored))).toEqual({})
  })

  it('sends "counts from" only when it changes and the task repeats', () => {
    expect(patchOf(stored, { ...formOf(stored), repeatFrom: 'Schedule' })).toEqual({ repeatFrom: 'Schedule' })
    const once = task()
    expect(patchOf(once, { ...formOf(once), repeatFrom: 'Completion' })).toEqual({})
  })

  it('takes the counted-down rule when only the title was edited', () => {
    const base = task({ dueDate: '2026-12-14T23:59:00', recurrence: 'FREQ=DAILY;COUNT=3' })
    const latest = task({ dueDate: '2026-12-15T23:59:00', recurrence: 'FREQ=DAILY;COUNT=2' })
    const form = rebase(base, { ...formOf(base), title: 'New' }, latest)
    expect(patchOf(latest, form)).toEqual({ title: 'New' })
  })
})

describe('rebase and the repeat', () => {
  it('counts a repeat put back as it was as untouched', () => {
    const base = task({ dueDate: '2026-12-14T23:59:00', recurrence: 'FREQ=WEEKLY;BYDAY=MO,TH;COUNT=3' })
    const latest = task({ dueDate: '2026-12-17T23:59:00', recurrence: 'FREQ=WEEKLY;BYDAY=MO,TH;COUNT=2' })
    const form = formOf(base)
    // Monday off and on again.
    const toggled = { ...form, repeat: { ...form.repeat, weekdays: ['TH' as const, 'MO' as const] } }
    expect(patchOf(latest, rebase(base, toggled, latest))).toEqual({})
  })
})

describe('the due time', () => {
  const timed = () => task({ dueDate: '2026-12-11T17:00:00' })

  it('is in the form, and empty for a task without one', () => {
    expect(formOf(timed()).dueTime).toBe('17:00')
    expect(formOf(task({ dueDate: '2026-12-11T23:59:00' })).dueTime).toBe('')
    expect(emptyForm().dueTime).toBe('')
  })

  it('sends the new time when only the time changed', () => {
    expect(edit({ dueTime: '18:30' }, timed())).toEqual({ dueDate: '2026-12-11T18:30:00' })
  })

  it('sends the end of the day when the time is cleared', () => {
    expect(edit({ dueTime: '' }, timed())).toEqual({ dueDate: '2026-12-11T23:59:00' })
  })

  it('sends nothing for an untouched task with a time', () => {
    expect(patchOf(timed(), formOf(timed()))).toEqual({})
  })

  it('keeps the time typed when the day changes, and sends null when the day is cleared', () => {
    expect(edit({ dueDate: '2026-12-12' }, timed())).toEqual({ dueDate: '2026-12-12T17:00:00' })
    expect(edit({ dueDate: '' }, timed())).toEqual({ dueDate: null })
  })

  it('creates a task due at a time', () => {
    expect(createRequestOf({ ...emptyForm(), title: 'Call', dueDate: '2026-12-11', dueTime: '17:00' }).dueDate).toBe('2026-12-11T17:00:00')
  })
})
