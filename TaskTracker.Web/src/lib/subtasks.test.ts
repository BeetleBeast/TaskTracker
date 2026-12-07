import { describe, expect, it } from 'vitest'
import type { Task } from '../api/types'
import { progressLabel, tally } from './subtasks'

const of = (...statuses: string[]) => statuses.map((status) => ({ status }) as Task)

describe('tally', () => {
  it('counts the done ones among those not dropped', () => {
    expect(tally(of('Done', 'ToDo', 'Cancelled', 'InProgress'))).toEqual({ done: 1, total: 3 })
  })
})

describe('progressLabel', () => {
  it('says how many are done, and nothing without subtasks', () => {
    expect(progressLabel(2, 5)).toBe('2 of 5')
    expect(progressLabel(0, 0)).toBe('')
  })
})
