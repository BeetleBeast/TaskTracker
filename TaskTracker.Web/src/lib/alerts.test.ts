import { loadIn } from '../i18n/load-in'
import { describe, expect, it } from 'vitest'
import type { Task } from '../api/types'
import { alertsFor, alertWindow, gather, wallClock } from './alerts'

// Tests run in Pacific/Auckland (vite.config.ts): UTC+13 in December.
const now = new Date(2026, 11, 5, 15, 30, 20)

const task = (more: Partial<Task> = {}) =>
  ({
    id: 1,
    title: 'Pay the bill',
    dueDate: '2026-12-05T16:00:00',
    scheduledDate: null,
    reminderTimes: ['2026-12-05T15:30:00'],
    ...more,
  }) as Task

describe('wallClock', () => {
  it('writes the local time as the API does, with no zone', () => {
    expect(wallClock(now)).toBe('2026-12-05T15:30:20')
    expect(wallClock(new Date(2026, 0, 2, 3, 4, 5))).toBe('2026-01-02T03:04:05')
  })
})

describe('alertWindow', () => {
  it('runs from the last check to now', () => {
    expect(alertWindow('2026-12-05T15:29:20', now)).toEqual({ from: '2026-12-05T15:29:20', to: '2026-12-05T15:30:20' })
  })

  it('looks back no more than a day after the app was closed longer', () => {
    expect(alertWindow('2026-11-01T09:00:00', now).from).toBe('2026-12-04T15:30:20')
  })

  it('is empty when nothing was checked before, or the clock went back', () => {
    for (const last of [null, 'nonsense', '2027-01-01T00:00:00']) {
      expect(alertWindow(last, now)).toEqual({ from: '2026-12-05T15:30:20', to: '2026-12-05T15:30:20' })
    }
  })
})

describe('alertsFor', () => {
  const window = { from: '2026-12-05T15:29:20', to: '2026-12-05T15:30:20' }

  it('gives one alert for each reminder that came due in the window', () => {
    expect(alertsFor([task()], window, now)).toEqual([
      { taskId: 1, time: '2026-12-05T15:30:00', tag: 'reminder-1-2026-12-05T15:30:00', title: 'Pay the bill', body: 'Due today 16:00' },
    ])
  })

  it('leaves out the other reminders of the task, and one already shown at the window’s start', () => {
    const reminded = task({ reminderTimes: ['2026-12-05T15:29:20', '2026-12-05T15:30:20', '2026-12-05T18:00:00'] })
    expect(alertsFor([reminded], window, now).map((a) => a.time)).toEqual(['2026-12-05T15:30:20'])
  })

  it('puts the earliest first', () => {
    const tasks = [task({ id: 2, reminderTimes: ['2026-12-05T15:30:10'] }), task({ id: 1, reminderTimes: ['2026-12-05T15:30:00'] })]
    expect(alertsFor(tasks, window, now).map((a) => a.taskId)).toEqual([1, 2])
  })

  it('says when the task is due or scheduled, leaving out a time at the start or end of a day', () => {
    const body = (more: Partial<Task>) => alertsFor([task(more)], window, now)[0].body
    expect(body({ dueDate: '2026-12-06T00:00:00' })).toBe('Due tomorrow')
    expect(body({ dueDate: '2026-12-05T23:59:00' })).toBe('Due today')
    expect(body({ dueDate: '2026-12-04T09:00:00' })).toBe('Due yesterday 09:00')
    expect(body({ dueDate: '2027-01-12T09:05:00' })).toBe('Due 12 Jan 2027 09:05')
    expect(body({ dueDate: null, scheduledDate: '2026-12-20T00:00:00' })).toBe('Scheduled 20 Dec')
    expect(body({ dueDate: '2026-12-08T00:00:00', scheduledDate: '2026-12-05T00:00:00' })).toBe('Scheduled today · Due 8 Dec')
  })
})

describe('gather', () => {
  const alert = (n: number) => ({ taskId: n, time: `t${n}`, tag: `reminder-${n}`, title: `Task ${n}`, body: 'Due today' })

  it('shows a few one by one', () => {
    expect(gather([alert(1), alert(2), alert(3)])).toHaveLength(3)
  })

  it('puts more than a few into one', () => {
    const [one, ...rest] = gather([1, 2, 3, 4, 5].map(alert))
    expect(rest).toEqual([])
    expect(one).toEqual({ taskId: null, tag: 'reminders-t5', title: '5 reminders', body: 'Task 1, Task 2, Task 3 and 2 more' })
  })
})

describe('alerts in other languages', () => {
  const window = { from: '2026-12-05T15:29:20', to: '2026-12-05T15:30:20' }

  const said = async (language: 'nl' | 'fr') => {
    const alerts = await loadIn(language, () => import('./alerts'))
    const { t } = await loadIn(language, () => import('../i18n'))
    const [one] = alerts.alertsFor([task({ dueDate: '2026-12-06T16:00:00' })], window, now)
    const many = alerts.gather(['A', 'B', 'C', 'D'].map((title) => ({ ...one, title })))
    return { body: one.body, title: many[0].title, list: many[0].body, none: t.tasks.count(0), single: t.tasks.count(1) }
  }

  it('reads as Dutch', async () => {
    expect(await said('nl')).toEqual({ body: 'Deadline morgen 16:00', title: '4 herinneringen', list: 'A, B, C en 1 andere', none: '0 taken', single: '1 taak' })
  })

  it('reads as French, where none is singular', async () => {
    expect(await said('fr')).toEqual({ body: 'Échéance demain 16:00', title: '4 rappels', list: 'A, B, C et 1 autre', none: '0 tâche', single: '1 tâche' })
  })
})
