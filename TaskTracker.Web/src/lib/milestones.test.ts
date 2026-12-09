import { describe, expect, it } from 'vitest'
import type { Milestone, Task } from '../api/types'
import { finishHolds, forecastNote, paceOf, progressOf, timeline } from './milestones'

// Wednesday 9 December 2026, mid-morning.
const today = new Date(2026, 11, 9, 10, 0)

function milestone(over: Partial<Milestone> = {}): Milestone {
  return {
    id: 1,
    name: 'v1.0',
    kind: null,
    description: null,
    targetDate: null,
    status: 'Planned',
    reachedAt: null,
    groupId: null,
    progressOverride: null,
    finishTaskId: null,
    targetSetAt: null,
    done: 0,
    open: 0,
    cancelled: 0,
    openBesideFinish: 0,
    addedSinceTarget: 0,
    completedLast14Days: 0,
    forecastDate: null,
    version: 'v',
    ...over,
  } as Milestone
}

describe('progressOf', () => {
  it('counts done of done and open', () => {
    expect(progressOf(milestone({ done: 6, open: 3 }))).toEqual({ percent: 67, manual: false, done: 6, total: 9 })
  })

  it('is 0 without tasks', () => {
    expect(progressOf(milestone()).percent).toBe(0)
  })

  it('takes the value set by hand over the tasks', () => {
    expect(progressOf(milestone({ done: 2, open: 1, progressOverride: 40 }))).toEqual({ percent: 40, manual: true, done: 2, total: 3 })
  })

  it('is 100 once reached', () => {
    expect(progressOf(milestone({ status: 'Reached', done: 1, open: 1, progressOverride: 20 })).percent).toBe(100)
  })
})

describe('paceOf', () => {
  it('is where the straight line from setting the date to the date is today', () => {
    // Set on 1 Dec, due 21 Dec: 8 of 20 days gone.
    expect(paceOf(milestone({ targetSetAt: '2026-12-01T10:00:00', targetDate: '2026-12-21T10:00:00' }), today)).toBe(40)
  })

  it('stays between 0 and 100', () => {
    expect(paceOf(milestone({ targetSetAt: '2026-11-01T00:00:00', targetDate: '2026-12-01T00:00:00' }), today)).toBe(100)
    expect(paceOf(milestone({ targetSetAt: '2026-12-10T00:00:00', targetDate: '2026-12-20T00:00:00' }), today)).toBe(0)
  })

  it('is null without either date', () => {
    expect(paceOf(milestone({ targetDate: '2026-12-21T00:00:00' }), today)).toBeNull()
    expect(paceOf(milestone({ targetSetAt: '2026-12-01T00:00:00' }), today)).toBeNull()
  })
})

describe('forecastNote', () => {
  it('says on pace when the forecast is on or before the target', () => {
    expect(forecastNote(milestone({ targetDate: '2026-12-14T00:00:00', forecastDate: '2026-12-14T00:00:00' }), today)).toEqual({ text: 'On pace', late: false })
  })

  it('says how many days late the forecast is', () => {
    const note = forecastNote(milestone({ targetDate: '2026-12-14T00:00:00', forecastDate: '2026-12-19T00:00:00' }), today)
    expect(note?.late).toBe(true)
    expect(note?.text).toMatch(/^On pace for .+ · 5 days late$/)
  })

  it('gives the day alone without a target', () => {
    expect(forecastNote(milestone({ forecastDate: '2026-12-19T00:00:00' }), today)?.text).toMatch(/^At this pace: /)
  })

  it('says nothing without a forecast', () => {
    expect(forecastNote(milestone({ targetDate: '2026-12-14T00:00:00' }), today)).toBeNull()
  })

  it('compares progress set by hand with the pace', () => {
    const base = { targetSetAt: '2026-12-01T10:00:00', targetDate: '2026-12-21T10:00:00', forecastDate: '2027-01-30T00:00:00' }
    expect(forecastNote(milestone({ ...base, progressOverride: 50 }), today)).toEqual({ text: 'On pace', late: false })
    expect(forecastNote(milestone({ ...base, progressOverride: 30 }), today)).toEqual({ text: 'Behind', late: true })
  })

  it('says nothing for a reached milestone', () => {
    expect(forecastNote(milestone({ status: 'Reached', targetDate: '2026-12-14T00:00:00', forecastDate: '2026-12-19T00:00:00' }), today)).toBeNull()
  })
})

describe('timeline', () => {
  it('starts on Monday, ends at the last date and places the undated ones apart', () => {
    const line = timeline(
      [
        milestone({ id: 1, targetDate: '2026-12-14T00:00:00', done: 2, open: 1, forecastDate: '2026-12-19T00:00:00' }),
        milestone({ id: 2, targetDate: '2026-12-28T00:00:00' }),
        milestone({ id: 3 }),
      ],
      today,
    )
    expect(line.start).toBe('2026-12-07')
    expect(line.end).toBe('2026-12-28')
    expect(line.todayX).toBeCloseTo((2 / 21) * 0.86)
    const [first, second, undated] = line.items
    expect(first).toMatchObject({ id: 1, percent: 67, undated: false })
    expect(first.x).toBeCloseTo((7 / 21) * 0.86)
    expect(first.forecastX).toBeCloseTo((12 / 21) * 0.86)
    expect(second.x).toBeCloseTo(0.86)
    expect(second.forecastX).toBeNull()
    expect(undated).toMatchObject({ id: 3, undated: true, x: 0.94 })
  })

  it('is at least two weeks long and keeps a late milestone at the start', () => {
    const line = timeline([milestone({ targetDate: '2026-12-01T00:00:00' })], today)
    expect(line.end).toBe('2026-12-21')
    expect(line.items[0].x).toBe(0)
  })
})

describe('finishHolds', () => {
  const task = (id: number) => ({ id, status: 'ToDo' }) as Task

  it('finds the open milestones whose finish task is among the tasks', () => {
    const held = milestone({ id: 1, finishTaskId: 5, openBesideFinish: 2 })
    const free = milestone({ id: 2, finishTaskId: 6 })
    const reached = milestone({ id: 3, finishTaskId: 7, status: 'Reached' })
    expect(finishHolds([task(5), task(6), task(7), task(8)], [held, free, reached]).map((m) => m.id)).toEqual([1, 2])
  })
})
