import { describe, expect, it } from 'vitest'
import type { Task } from '../api/types'
import { holdStep, progressRows, step } from './progress'

const task = (id: number, extra: Partial<Task> = {}) =>
  ({ id, title: `T${id}`, status: 'ToDo', progress: 0, progressTarget: 10, ...extra }) as Task

describe('progressRows', () => {
  it('progressRows leaves out done tasks and tasks without a target', () => {
    const rows = progressRows([
      task(1),
      task(2, { status: 'Done' }),
      task(3, { status: 'Cancelled' }),
      task(4, { progressTarget: null }),
      task(5, { status: 'InProgress' }),
    ])
    expect(rows.map((t) => t.id)).toEqual([1, 5])
  })

  it('progressRows sorts dated first, then by title', () => {
    const rows = progressRows([
      task(1, { title: 'Bravo' }),
      task(2, { title: 'Zulu', dueDate: '2026-12-20T00:00:00' }),
      task(3, { title: 'Alpha' }),
      task(4, { title: 'Yankee', dueDate: '2026-12-11T00:00:00' }),
    ])
    expect(rows.map((t) => t.id)).toEqual([4, 2, 3, 1])
  })
})

describe('step', () => {
  it('step stops at 0', () => {
    expect(step(3, 1)).toBe(4)
    expect(step(3, -5)).toBe(0)
    expect(step(0, -1)).toBe(0)
  })
})

describe('holdStep', () => {
  it('holdStep speeds up', () => {
    expect(holdStep(0)).toBe(1)
    expect(holdStep(999)).toBe(1)
    expect(holdStep(1000)).toBe(5)
    expect(holdStep(2999)).toBe(5)
    expect(holdStep(3000)).toBe(10)
  })
})
