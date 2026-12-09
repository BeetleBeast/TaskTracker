import { describe, expect, it } from 'vitest'
import type { Task } from '../api/types'
import { arrangeWeek, canDropOnNoDate, dayOf, dueLine, placementOf, planPatch, plannedDay, weekDays } from './week'

// Tuesday 8 December 2026, 09:20, in local time like the wall-clock strings the API sends.
const now = new Date(2026, 11, 8, 9, 20)
const TODAY = '2026-12-08'

let nextId = 1
const task = (more: Partial<Task> = {}) =>
  ({
    id: nextId++,
    title: 't',
    status: 'ToDo',
    dueDate: null,
    scheduledDate: null,
    followUpDate: null,
    priority: null,
    waitingOn: null,
    ...more,
  }) as Task

describe('plannedDay and dayOf', () => {
  it('is the scheduled day, or for a Waiting task with one the follow-up day', () => {
    expect(plannedDay(task({ scheduledDate: '2026-12-09T00:00:00' }))).toBe('2026-12-09')
    expect(plannedDay(task({ status: 'Waiting', followUpDate: '2026-12-11T09:00:00', scheduledDate: '2026-12-09T00:00:00' }))).toBe('2026-12-11')
    expect(plannedDay(task({ status: 'Waiting', scheduledDate: '2026-12-09T00:00:00' }))).toBe('2026-12-09')
    // A follow-up date only counts while the task waits.
    expect(plannedDay(task({ followUpDate: '2026-12-11T09:00:00' }))).toBeNull()
  })

  it('falls back to the due day', () => {
    expect(dayOf(task({ dueDate: '2026-12-11T17:00:00' }))).toBe('2026-12-11')
    expect(dayOf(task({ dueDate: '2026-12-11T17:00:00', scheduledDate: '2026-12-09T00:00:00' }))).toBe('2026-12-09')
    expect(dayOf(task())).toBeNull()
  })
})

describe('weekDays', () => {
  it('is seven days from today, and seven more for each week on', () => {
    expect(weekDays(now, 0)).toEqual(['2026-12-08', '2026-12-09', '2026-12-10', '2026-12-11', '2026-12-12', '2026-12-13', '2026-12-14'])
    expect(weekDays(now, 1)[0]).toBe('2026-12-15')
    expect(weekDays(now, -1)[0]).toBe('2026-12-01')
  })

  it('counts calendar days over the clock change and a month end', () => {
    expect(weekDays(new Date(2027, 2, 25, 12), 0)).toEqual(['2027-03-25', '2027-03-26', '2027-03-27', '2027-03-28', '2027-03-29', '2027-03-30', '2027-03-31'])
    expect(weekDays(new Date(2026, 11, 29, 12), 0).slice(-3)).toEqual(['2027-01-02', '2027-01-03', '2027-01-04'])
  })
})

describe('placementOf', () => {
  it('has no place for a task with no day', () => {
    expect(placementOf(task(), now)).toEqual({ kind: 'none' })
  })

  it('puts a task with both dates past in the overdue strip', () => {
    expect(placementOf(task({ dueDate: '2026-12-05T23:59:00', scheduledDate: '2026-12-06T00:00:00' }), now)).toEqual({ kind: 'overdue' })
  })

  it('keeps an overdue task planned ahead on its planned day', () => {
    expect(placementOf(task({ dueDate: '2026-12-07T23:59:00', scheduledDate: '2026-12-09T00:00:00' }), now)).toEqual({ kind: 'day', day: '2026-12-09', carried: null })
  })

  it('keeps a task that became overdue earlier today on today', () => {
    expect(placementOf(task({ dueDate: '2026-12-08T09:00:00' }), now)).toEqual({ kind: 'day', day: TODAY, carried: null })
  })

  it('carries a planned day that passed to today, when the task is not overdue', () => {
    expect(placementOf(task({ scheduledDate: '2026-12-07T00:00:00', dueDate: '2026-12-11T23:59:00' }), now)).toEqual({ kind: 'day', day: TODAY, carried: 'planned Mon 7' })
  })

  it('carries a chase up that passed to today', () => {
    expect(placementOf(task({ status: 'Waiting', followUpDate: '2026-12-07T09:00:00' }), now)).toEqual({ kind: 'day', day: TODAY, carried: 'chase up since Mon 7' })
  })

  it('puts a Waiting task with its follow-up and due date both past in the strip', () => {
    expect(placementOf(task({ status: 'Waiting', followUpDate: '2026-12-06T09:00:00', dueDate: '2026-12-05T23:59:00' }), now)).toEqual({ kind: 'overdue' })
  })

  it('places a Waiting task on its follow-up day, ahead of its scheduled day', () => {
    expect(placementOf(task({ status: 'Waiting', followUpDate: '2026-12-11T09:00:00', scheduledDate: '2026-12-09T00:00:00' }), now)).toMatchObject({ kind: 'day', day: '2026-12-11' })
  })
})

describe('arrangeWeek', () => {
  it('has seven days, the overdue strip and the undated tasks', () => {
    const late = task({ dueDate: '2026-12-05T23:59:00' })
    const tomorrow = task({ scheduledDate: '2026-12-09T00:00:00' })
    const loose = task()
    const week = arrangeWeek([late, tomorrow, loose], now, 0)
    expect(week.days.map((d) => d.day)).toEqual(weekDays(now, 0))
    expect(week.overdue).toEqual([late])
    expect(week.days[1].tasks).toEqual([tomorrow])
    expect(week.undated).toEqual([loose])
  })

  it('shows a carried task on today, and one planned beyond the week nowhere', () => {
    const carried = task({ scheduledDate: '2026-12-07T00:00:00', dueDate: '2026-12-11T23:59:00' })
    const far = task({ scheduledDate: '2026-12-30T00:00:00', dueDate: '2026-12-11T23:59:00' })
    const week = arrangeWeek([carried, far], now, 0)
    expect(week.days[0].tasks).toEqual([carried])
    expect(week.days.flatMap((d) => d.tasks)).not.toContain(far)
  })

  it('moves on by whole weeks, keeping the overdue strip', () => {
    const late = task({ dueDate: '2026-12-05T23:59:00' })
    const next = task({ scheduledDate: '2026-12-16T00:00:00' })
    const week = arrangeWeek([late, next], now, 1)
    expect(week.days[0].day).toBe('2026-12-15')
    expect(week.overdue).toEqual([late])
    expect(week.days[1].tasks).toEqual([next])
  })

  it('leaves out finished tasks, and shows a task passed twice once', () => {
    const open = task({ scheduledDate: '2026-12-09T00:00:00' })
    const done = task({ status: 'Done', scheduledDate: '2026-12-09T00:00:00' })
    const week = arrangeWeek([open, done, open], now, 0)
    expect(week.days[1].tasks).toEqual([open])
  })

  it('shows a Waiting task whose follow-up and due date are past once', () => {
    const waiting = task({ status: 'Waiting', followUpDate: '2026-12-06T09:00:00', dueDate: '2026-12-05T23:59:00' })
    const week = arrangeWeek([waiting, waiting], now, 0)
    expect([...week.overdue, ...week.days.flatMap((d) => d.tasks), ...week.undated]).toEqual([waiting])
  })

  it('orders a day: overdue first, then by due time with none last, then priority high to low, then id', () => {
    const day = '2026-12-08T00:00:00'
    const lateToday = task({ scheduledDate: day, dueDate: '2026-12-08T09:00:00', priority: 1 })
    const early = task({ scheduledDate: day, dueDate: '2026-12-08T17:00:00' })
    const later = task({ scheduledDate: day, dueDate: '2026-12-10T23:59:00' })
    const highA = task({ scheduledDate: day, priority: 9 })
    const highB = task({ scheduledDate: day, priority: 9 })
    const low = task({ scheduledDate: day, priority: 2 })
    const none = task({ scheduledDate: day })
    const week = arrangeWeek([none, low, highB, later, early, highA, lateToday], now, 0)
    expect(week.days[0].tasks).toEqual([lateToday, early, later, highA, highB, low, none])
  })

  it('orders the strip by due date and the undated by priority, none last, then id', () => {
    const a = task({ dueDate: '2026-12-06T23:59:00' })
    const b = task({ dueDate: '2026-12-04T23:59:00' })
    const p1 = task({ priority: 2 })
    const p2 = task({ priority: 8 })
    const p3 = task()
    const week = arrangeWeek([a, b, p3, p1, p2], now, 0)
    expect(week.overdue).toEqual([b, a])
    expect(week.undated).toEqual([p2, p1, p3])
  })
})

describe('dueLine', () => {
  const line = (more: Partial<Task>, shownOn: string | null, at = now) => dueLine(task(more), shownOn, at)

  it('counts minutes while a task is late by under an hour', () => {
    expect(line({ dueDate: '2026-12-08T09:00:00' }, TODAY)).toEqual({ late: '20 min overdue', due: 'due Tue 8 09:00' })
  })

  it('is at least a minute, and counts hours under a day', () => {
    expect(line({ dueDate: '2026-12-08T09:19:30' }, TODAY).late).toBe('1 min overdue')
    expect(line({ dueDate: '2026-12-07T23:59:00' }, TODAY, new Date(2026, 11, 8, 3, 0)).late).toBe('3 hours overdue')
    expect(line({ dueDate: '2026-12-08T08:00:00' }, TODAY).late).toBe('1 hour overdue')
  })

  it('counts calendar days from a day on, over a month end and the clock change of 28 March 2027', () => {
    expect(line({ dueDate: '2026-12-07T23:59:00' }, TODAY, new Date(2026, 11, 9, 10, 0)).late).toBe('2 days overdue')
    expect(line({ dueDate: '2027-03-27T23:59:00' }, '2027-03-29', new Date(2027, 2, 29, 12, 0)).late).toBe('2 days overdue')
    expect(line({ dueDate: '2026-12-31T23:59:00' }, '2027-01-02').late).toBe('2 days overdue')
  })

  it('is late in a later column when that day is after the due day', () => {
    expect(line({ dueDate: '2026-12-11T23:59:00' }, '2026-12-12')).toEqual({ late: '1 day overdue', due: 'due Fri 11' })
  })

  it('is not late on its own day, and says so', () => {
    expect(line({ dueDate: '2026-12-11T23:59:00' }, '2026-12-11')).toEqual({ late: null, due: 'due this day' })
    expect(line({ dueDate: '2026-12-11T17:00:00' }, '2026-12-11')).toEqual({ late: null, due: 'due 17:00' })
  })

  it('names the due day when it is another one, with the time if it has one', () => {
    expect(line({ dueDate: '2026-12-11T17:00:00' }, '2026-12-09')).toEqual({ late: null, due: 'due Fri 11 17:00' })
  })

  it('adds the month for a day more than six days from today', () => {
    expect(line({ dueDate: '2026-12-28T23:59:00' }, '2026-12-14').due).toBe('due Mon 28 Dec')
  })

  it('is empty without a due date', () => {
    expect(line({}, TODAY)).toEqual({ late: null, due: null })
  })

  it('reads a strip card as shown today', () => {
    expect(line({ dueDate: '2026-12-05T23:59:00' }, null)).toEqual({ late: '3 days overdue', due: 'due Sat 5' })
  })
})

describe('planPatch', () => {
  it('plans a task for a day by its scheduled date, never touching the due date', () => {
    const patch = planPatch(task({ dueDate: '2026-12-11T17:00:00', scheduledDate: '2026-12-09T00:00:00' }), '2026-12-12')
    expect(patch).toEqual({ scheduledDate: '2026-12-12T00:00:00' })
    expect(patch).not.toHaveProperty('dueDate')
    expect(planPatch(task({ dueDate: '2026-12-11T17:00:00' }), '2026-12-10')).toEqual({ scheduledDate: '2026-12-10T00:00:00' })
  })

  it('plans a Waiting task with a follow-up by that date, keeping its time of day', () => {
    const waiting = task({ status: 'Waiting', followUpDate: '2026-12-09T14:00:00', scheduledDate: '2026-12-09T00:00:00', dueDate: '2026-12-11T23:59:00' })
    expect(planPatch(waiting, '2026-12-12')).toEqual({ followUpDate: '2026-12-12T14:00:00' })
  })

  it('plans a Waiting task without a follow-up by its scheduled date', () => {
    expect(planPatch(task({ status: 'Waiting' }), '2026-12-12')).toEqual({ scheduledDate: '2026-12-12T00:00:00' })
  })

  it('does nothing for the day the task already sits on, or for a finished task', () => {
    expect(planPatch(task({ scheduledDate: '2026-12-12T00:00:00' }), '2026-12-12')).toBeNull()
    expect(planPatch(task({ dueDate: '2026-12-12T23:59:00' }), '2026-12-12')).toBeNull()
    expect(planPatch(task({ status: 'Done' }), '2026-12-12')).toBeNull()
  })

  it('plans a task carried from a past day for today', () => {
    expect(planPatch(task({ scheduledDate: '2026-12-07T00:00:00', dueDate: '2026-12-11T23:59:00' }), TODAY)).toEqual({ scheduledDate: '2026-12-08T00:00:00' })
  })

  it('takes the planned day away by clearing the scheduled date, or does nothing without one', () => {
    expect(planPatch(task({ scheduledDate: '2026-12-09T00:00:00' }), null)).toEqual({ scheduledDate: null })
    expect(planPatch(task({ dueDate: '2026-12-11T23:59:00' }), null)).toBeNull()
  })
})

describe('canDropOnNoDate', () => {
  it('is true only for a task with no due date and no follow-up to keep', () => {
    expect(canDropOnNoDate(task({ scheduledDate: '2026-12-09T00:00:00' }))).toBe(true)
    expect(canDropOnNoDate(task({ dueDate: '2026-12-11T23:59:00' }))).toBe(false)
    expect(canDropOnNoDate(task({ status: 'Waiting', followUpDate: '2026-12-09T09:00:00' }))).toBe(false)
    expect(canDropOnNoDate(task({ status: 'Waiting' }))).toBe(true)
  })
})
