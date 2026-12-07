import { describe, expect, it, vi } from 'vitest'
import { OPEN_STATUSES } from '../api/types'
import { dashboardQueries, localDate, milestonePercent, openMilestones, tileFilter, tileQuery, weekRange, withLastDay } from './dashboard'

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

describe('dashboardQueries', () => {
  it('returns the exact queries for the dashboard tiles and lists', () => {
    expect(dashboardQueries(new Date(2026, 11, 4, 23, 30))).toEqual({
      overdue: { overdue: true },
      dueThisWeek: { status: [...OPEN_STATUSES], dueFrom: '2026-12-04', dueTo: '2026-12-10' },
      waiting: { status: ['Waiting'] },
      inProgress: { status: ['InProgress'] },
      overdueList: { overdue: true, sort: 'DueDate', order: 'Asc', limit: 5 },
      chaseUp: { status: ['Waiting'], followUpTo: '2026-12-04', sort: 'DueDate', limit: 5 },
    })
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

describe('opening a tile', () => {
  const today = new Date(2026, 11, 3)

  it('lists up to 20 of the tasks it counts, soonest due first', () => {
    expect(tileQuery('overdue', today)).toEqual({ overdue: true, sort: 'DueDate', order: 'Asc', limit: 20 })
    expect(tileQuery('waiting', today)).toMatchObject({ status: ['Waiting'], limit: 20 })
    expect(tileQuery('dueThisWeek', today)).toMatchObject({ dueFrom: '2026-12-03', dueTo: '2026-12-09', limit: 20 })
  })

  it('shows the same tasks on the Board through the filter', () => {
    expect(tileFilter('overdue', today)).toEqual({ overdue: true, dueFrom: null, dueTo: null })
    expect(tileFilter('dueThisWeek', today)).toEqual({ overdue: false, dueFrom: '2026-12-03', dueTo: '2026-12-09', statuses: [...OPEN_STATUSES] })
    expect(tileFilter('inProgress', today)).toEqual({ statuses: ['InProgress'] })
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
