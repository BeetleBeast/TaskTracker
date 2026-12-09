import { describe, expect, it, vi } from 'vitest'
import { OPEN_STATUSES } from '../api/types'
import type { TaskQuery } from '../api/tasks'
import type { Task } from '../api/types'
import { combineQueries } from './filter'
import { loadUndated, localDate, milestoneDays, milestonePercent, openMilestones, weekQueries, weekRange, withLastDay } from './dashboard'

describe('localDate', () => {
  // In UTC, an implementation built on toISOString would pass the tests below.
  it('is tested away from UTC', () => {
    expect(new Date(2026, 11, 5).getTimezoneOffset()).toBe(-13 * 60)
  })

  it('uses the local date late in the evening', () => {
    expect(localDate(new Date(2026, 11, 4, 23, 30))).toBe('2026-12-04')
  })

  it('uses the local date just after midnight', () => {
    expect(localDate(new Date(2026, 11, 5, 0, 30))).toBe('2026-12-05')
  })

  it('zero-pads month and day', () => {
    expect(localDate(new Date(2026, 0, 3, 12, 0))).toBe('2026-01-03')
  })
})

describe('weekRange', () => {
  it('runs from today through today + 6 days, across a year boundary', () => {
    expect(weekRange(new Date(2026, 11, 28))).toEqual({ from: '2026-12-28', to: '2027-01-03' })
  })

  it('ignores the time of day', () => {
    expect(weekRange(new Date(2026, 11, 4, 23, 30))).toEqual({ from: '2026-12-04', to: '2026-12-10' })
  })
})

describe('milestonePercent', () => {
  it('is 0 when there are no tasks', () => {
    expect(milestonePercent(0, 0)).toBe(0)
  })

  it('rounds done over total', () => {
    expect(milestonePercent(1, 2)).toBe(33)
    expect(milestonePercent(2, 1)).toBe(67)
  })

  it('is 100 when nothing is open', () => {
    expect(milestonePercent(3, 0)).toBe(100)
  })

  it('is 0 when nothing is done', () => {
    expect(milestonePercent(0, 4)).toBe(0)
  })
})

describe('openMilestones', () => {
  const milestones = [
    { id: 1, status: 'Active' as const },
    { id: 2, status: 'Reached' as const },
    { id: 3, status: 'Planned' as const },
  ]

  it('leaves out reached milestones', () => {
    expect(openMilestones(milestones, null).map((m) => m.id)).toEqual([1, 3])
  })

  it('keeps only the filtered milestone', () => {
    expect(openMilestones(milestones, 3).map((m) => m.id)).toEqual([3])
  })

  it('is empty when the filtered milestone is reached', () => {
    expect(openMilestones(milestones, 2)).toEqual([])
  })
})

describe('withLastDay', () => {
  const today = new Date(2026, 11, 6, 8)

  it('reads for today', async () => {
    const load = vi.fn(async (day: Date) => localDate(day))
    expect(await withLastDay(today, '2026-12-05', load)).toEqual({ value: '2026-12-06', day: '2026-12-06' })
    expect(load).toHaveBeenCalledOnce()
  })

  // Offline, only what was read before is there, and its queries name that day.
  it('reads for the last day that worked when today cannot be read', async () => {
    const load = vi.fn(async (day: Date) => {
      if (localDate(day) !== '2026-12-05') throw new TypeError('Failed to fetch')
      return 'kept'
    })
    expect(await withLastDay(today, '2026-12-05', load)).toEqual({ value: 'kept', day: '2026-12-05' })
  })

  it('gives today’s failure when there is no other day, or that fails too', async () => {
    const fail = vi.fn(async (day: Date): Promise<string> => {
      throw new TypeError(localDate(day))
    })
    await expect(withLastDay(today, null, fail)).rejects.toThrow('2026-12-06')
    await expect(withLastDay(today, '2026-12-05', fail)).rejects.toThrow('2026-12-06')
  })

  it('does not hide a failure that is not the connection', async () => {
    const load = vi.fn(async (): Promise<string> => {
      throw new Error('Not signed in')
    })
    await expect(withLastDay(today, '2026-12-05', load)).rejects.toThrow('Not signed in')
    expect(load).toHaveBeenCalledOnce()
  })
})

describe('weekQueries', () => {
  const base = { status: [...OPEN_STATUSES], sort: 'DueDate', limit: 500 }
  const waiting = { status: ['Waiting'], sort: 'DueDate', limit: 500 }
  const today = new Date(2026, 11, 8, 9, 20)

  it('reads this week with what came before it: six queries', () => {
    expect(weekQueries(today, 0)).toEqual([
      { ...base, scheduledFrom: '2026-12-08', scheduledTo: '2026-12-14' },
      { ...base, dueFrom: '2026-12-08', dueTo: '2026-12-14' },
      { ...waiting, followUpFrom: '2026-12-08', followUpTo: '2026-12-14' },
      { ...base, overdue: true },
      { ...base, scheduledTo: '2026-12-07' },
      { ...waiting, followUpTo: '2026-12-07' },
    ])
  })

  it('reads a later week without the days before it: four queries', () => {
    expect(weekQueries(today, 1)).toEqual([
      { ...base, scheduledFrom: '2026-12-15', scheduledTo: '2026-12-21' },
      { ...base, dueFrom: '2026-12-15', dueTo: '2026-12-21' },
      { ...waiting, followUpFrom: '2026-12-15', followUpTo: '2026-12-21' },
      { ...base, overdue: true },
    ])
  })

  it('keeps a search and a group of the filter, and its own sort, in every query', () => {
    for (const query of weekQueries(today, 0)) {
      const combined = combineQueries(query, { search: 'x', groupId: [2], sort: 'Rank' })
      expect(combined).toMatchObject({ search: 'x', groupId: [2], sort: 'DueDate' })
    }
  })
})

describe('loadUndated', () => {
  const task = (id: number, more: Partial<Task> = {}) => ({ id, status: 'ToDo', dueDate: null, scheduledDate: null, ...more }) as Task
  const run = (narrow: TaskQuery, dated: number, page: { items: Task[]; total: number }) => {
    const counted: TaskQuery[] = []
    const listed: TaskQuery[] = []
    const result = loadUndated(
      narrow,
      async (q) => (counted.push(q), dated),
      async (q) => (listed.push(q), page),
    )
    return { result, counted, listed }
  }

  it('reads past the dated tasks, and leaves out the ones planned on a day', async () => {
    const { result, counted, listed } = run({}, 3, { items: [task(7), task(8, { scheduledDate: '2026-12-09T00:00:00' })], total: 5 })
    expect(await result).toEqual({ tasks: [task(7)], hidden: 0 })
    expect(counted).toEqual([{ status: [...OPEN_STATUSES], sort: 'DueDate', dueFrom: '0001-01-01' }])
    expect(listed).toMatchObject([{ status: [...OPEN_STATUSES], sort: 'DueDate', offset: 3 }])
  })

  it('says how many the request could not return', async () => {
    const { result } = run({}, 3, { items: [task(7), task(8)], total: 10 })
    expect((await result).hidden).toBe(5)
  })

  it('has no undated task when the filter needs a due date, and keeps a search', async () => {
    const { result, listed } = run({ dueFrom: '2026-12-01', search: 'x' }, 4, { items: [], total: 4 })
    expect(await result).toEqual({ tasks: [], hidden: 0 })
    expect(listed[0]).toMatchObject({ dueFrom: '2026-12-01', search: 'x', offset: 4 })
  })

  it('asks for nothing when the filter cannot match', async () => {
    const { result, counted, listed } = run({ status: ['Done'] }, 0, { items: [], total: 0 })
    expect(await result).toEqual({ tasks: [], hidden: 0 })
    expect(counted).toHaveLength(0)
    expect(listed).toHaveLength(0)
  })
})

describe('milestoneDays', () => {
  const today = new Date(2026, 11, 8, 9, 20)
  it('counts the days left, or late, of the target day', () => {
    expect(milestoneDays('2026-12-11', today)).toBe('3 days left')
    expect(milestoneDays('2026-12-09T00:00:00', today)).toBe('1 day left')
    expect(milestoneDays('2026-12-08', today)).toBe('due today')
    expect(milestoneDays('2026-12-06', today)).toBe('2 days late')
    expect(milestoneDays('2026-12-07', today)).toBe('1 day late')
  })

  it('is nothing without a target', () => {
    expect(milestoneDays(null, today)).toBeNull()
  })
})
