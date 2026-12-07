import { describe, expect, it } from 'vitest'
import type { Task } from '../api/types'
import { draggedTasks, dropTarget } from './board-drag'

const task = (id: number, status = 'ToDo') => ({ id, status }) as Task
const loaded = [task(1), task(2, 'Backlog'), task(3)]
const ids = (tasks: Task[]) => tasks.map((t) => t.id)

describe('draggedTasks', () => {
  it('takes the whole selection when the card dragged is in it', () => {
    expect(ids(draggedTasks(1, new Set([1, 2, 9]), loaded))).toEqual([1, 2])
  })

  it('takes only the card when it is not selected', () => {
    expect(ids(draggedTasks(3, new Set([1, 2]), loaded))).toEqual([3])
  })

  it('takes a task once even if two columns hold it for a moment', () => {
    expect(ids(draggedTasks(1, new Set([1]), [task(1), task(1)]))).toEqual([1])
  })
})

describe('dropTarget', () => {
  it('counts what may move there and what may not', () => {
    expect(dropTarget([task(1), task(2, 'Backlog')], 'InReview')).toEqual({ allowed: 1, refused: 1 })
    expect(dropTarget([task(1)], 'ToDo')).toEqual({ allowed: 0, refused: 1 })
    expect(dropTarget([task(1), task(2, 'Backlog')], 'Done')).toEqual({ allowed: 2, refused: 0 })
  })
})
