import { describe, expect, it } from 'vitest'
import type { Status, Task } from '../api/types'
import { deleteOrder, moveChoices, selectedTasks } from './board-selection'

const task = (id: number, status: Status = 'ToDo', more: Partial<Task> = {}) =>
  ({ id, title: `t${id}`, status, parentId: null, linkedTaskId: null, ...more }) as Task

const ids = (tasks: Task[]) => tasks.map((t) => t.id)

describe('selectedTasks', () => {
  it('takes the selected cards of every column, and nothing that has no card', () => {
    const columns = [[task(1), task(2)], [task(3)]]
    expect(ids(selectedTasks(columns, new Set([3, 1, 9])))).toEqual([1, 3])
  })

  it('takes a task once, though two columns hold it while one reloads', () => {
    expect(ids(selectedTasks([[task(1)], [task(1, 'InProgress')]], new Set([1])))).toEqual([1])
  })
})

describe('moveChoices', () => {
  it('offers the statuses some of the tasks can move to, with those that can', () => {
    const choices = moveChoices([task(1, 'Backlog'), task(2, 'ToDo')])
    expect(choices.map((c) => [c.to, ids(c.tasks)])).toEqual([
      ['Backlog', [2]],
      ['ToDo', [1]],
      ['InProgress', [1, 2]],
      ['Waiting', [1, 2]],
      ['InReview', [2]],
      ['Done', [1, 2]],
      ['Cancelled', [1, 2]],
    ])
  })

  it('leaves out a status none of them can move to', () => {
    expect(moveChoices([task(1, 'ToDo')]).map((c) => c.to)).not.toContain('ToDo')
  })
})

describe('deleteOrder', () => {
  it('puts subtasks before their parent, however deep', () => {
    const tasks = [task(1), task(2, 'ToDo', { parentId: 1 }), task(3, 'ToDo', { parentId: 2 })]
    expect(ids(deleteOrder(tasks))).toEqual([3, 2, 1])
  })

  it('puts a task that links to another before it', () => {
    const tasks = [task(1), task(2, 'ToDo', { linkedTaskId: 1 }), task(3)]
    expect(ids(deleteOrder(tasks))).toEqual([2, 1, 3])
  })

  it('still lists every task once when links go round', () => {
    const tasks = [task(1, 'ToDo', { linkedTaskId: 2 }), task(2, 'ToDo', { linkedTaskId: 1 })]
    expect(ids(deleteOrder(tasks)).sort()).toEqual([1, 2])
  })
})
