import { describe, expect, it } from 'vitest'
import { hintsFromTasks } from './hints'

const tasks = (...groupIds: number[][]) => groupIds.map((ids) => ({ groupIds: ids }))

describe('hintsFromTasks', () => {
  it('hintsFromTasks counts pairs and sorts', () => {
    expect(hintsFromTasks(tasks([10, 9], [5, 2], [2, 3], [2, 5]))).toEqual([
      { a: 2, b: 3, weight: 1 },
      { a: 2, b: 5, weight: 2 },
      { a: 9, b: 10, weight: 1 },
    ])
  })

  it('a task in three groups gives three pairs', () => {
    expect(hintsFromTasks(tasks([3, 1, 2]))).toEqual([
      { a: 1, b: 2, weight: 1 },
      { a: 1, b: 3, weight: 1 },
      { a: 2, b: 3, weight: 1 },
    ])
  })

  it('a task in one group gives none', () => {
    expect(hintsFromTasks(tasks([1], []))).toEqual([])
  })

  it('counts a group named twice once, and leaves the task as it was', () => {
    const task = { groupIds: [2, 1, 2] }
    expect(hintsFromTasks([task])).toEqual([{ a: 1, b: 2, weight: 1 }])
    expect(task.groupIds).toEqual([2, 1, 2])
  })
})
