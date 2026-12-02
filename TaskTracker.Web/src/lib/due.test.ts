import { describe, expect, it } from 'vitest'
import type { Status } from '../api/types'
import { isOverdue } from './due'

// Local time, like the wall-clock strings the API sends.
const now = new Date(2026, 11, 4, 12, 0, 0)
const task = (dueDate: string | null, status: Status = 'ToDo') => ({ dueDate, status })

describe('isOverdue', () => {
  it('is true for an open task whose due time has passed, even earlier today', () => {
    expect(isOverdue(task('2026-12-03T23:59:00'), now)).toBe(true)
    expect(isOverdue(task('2026-12-04T11:59:00'), now)).toBe(true)
  })

  it('is false when the due time is now or later', () => {
    expect(isOverdue(task('2026-12-04T12:00:00'), now)).toBe(false)
    expect(isOverdue(task('2026-12-04T23:59:00'), now)).toBe(false)
  })

  it('is false without a due date', () => {
    expect(isOverdue(task(null), now)).toBe(false)
  })

  it('is true for every open status and false for Done and Cancelled', () => {
    const past = '2026-12-01T09:00:00'
    for (const status of ['Backlog', 'ToDo', 'InProgress', 'Waiting', 'InReview'] as const) {
      expect(isOverdue(task(past, status), now), status).toBe(true)
    }
    expect(isOverdue(task(past, 'Done'), now)).toBe(false)
    expect(isOverdue(task(past, 'Cancelled'), now)).toBe(false)
  })
})
