import { describe, expect, it, vi } from 'vitest'
import type { TaskQuery } from '../api/tasks'
import type { Task } from '../api/types'
import { arrange, loadManual, neighbourMove, reorderTarget, type Row } from './manual-order'

const task = (id: number, rank: number, parentId: number | null = null, more: Partial<Task> = {}) =>
  ({ id, title: `t${id}`, rank, parentId, status: 'ToDo', ...more }) as Task

const lookupIn = (...tasks: Task[]) => (id: number) => tasks.find((t) => t.id === id)

/** `12` a card, `(12)` a heading, one `-` for each level down. */
const picture = (rows: Row[]) => rows.map((r) => '-'.repeat(r.depth) + (r.heading ? `(${r.task.id})` : r.task.id)).join(' ')

describe('arrange', () => {
  it('lists top-level tasks by rank, ties by id', () => {
    const tasks = [task(3, 20), task(2, 10), task(1, 20)]
    expect(picture(arrange(tasks, lookupIn(...tasks)))).toBe('2 1 3')
  })

  it('puts subtasks under their parent, in their own order, whatever their numbers', () => {
    const tasks = [task(1, 3000), task(2, 4000), task(11, 2048, 1), task(12, 1024, 1), task(21, 1, 2)]
    expect(picture(arrange(tasks, lookupIn(...tasks)))).toBe('1 -12 -11 2 -21')
  })

  it('gives subtasks whose parent is not in the column a heading, at the parent’s place', () => {
    const parent = task(1, 2000, null, { status: 'InProgress' })
    const column = [task(2, 1000), task(11, 1, 1), task(3, 3000)]
    expect(picture(arrange(column, lookupIn(parent, ...column)))).toBe('2 (1) -11 3')
  })

  it('goes all the way up for a subtask of a subtask', () => {
    const above = [task(1, 1), task(11, 1, 1)]
    const column = [task(111, 1, 11)]
    expect(picture(arrange(column, lookupIn(...above, ...column)))).toBe('(1) -(11) --111')
  })

  it('treats a task whose parent is unknown as top-level', () => {
    const column = [task(11, 1, 99)]
    expect(picture(arrange(column, lookupIn(...column)))).toBe('11')
  })

  it('takes the rank from the column’s copy of a task, which is the newest', () => {
    const column = [task(1, 10), task(2, 20)]
    const old = [task(1, 30)]
    expect(picture(arrange(column, lookupIn(...old, ...column.slice(1))))).toBe('1 2')
  })
})

describe('reorderTarget', () => {
  // 1, its subtasks 11 (with 111) and 12; then 2 with 21; then 3.
  const tasks = [task(1, 1), task(11, 1, 1), task(111, 1, 11), task(12, 2, 1), task(2, 2), task(21, 1, 2), task(3, 3)]
  const lookup = lookupIn(...tasks)
  const at = (dragged: number, over: number, upper: boolean) => reorderTarget(lookup(dragged)!, over, upper, lookup)

  it('goes before a sibling over its upper half, after it over the lower', () => {
    expect(at(3, 1, true)).toEqual({ anchor: 1, request: { before: 1 } })
    expect(at(1, 3, false)).toEqual({ anchor: 3, request: { after: 3 } })
  })

  it('goes after a sibling’s whole block when over one of its subtasks', () => {
    expect(at(3, 111, true)).toEqual({ anchor: 1, request: { after: 1 } })
  })

  it('orders subtasks among their own siblings', () => {
    expect(at(12, 11, true)).toEqual({ anchor: 11, request: { before: 11 } })
    expect(at(12, 111, true)).toEqual({ anchor: 11, request: { after: 11 } })
  })

  it('refuses a place outside the task’s own siblings', () => {
    expect(at(12, 21, true)).toBeNull()
    expect(at(12, 3, true)).toBeNull()
    expect(at(12, 1, true)).toBeNull()
  })

  it('has nowhere to go over itself or its own subtasks', () => {
    expect(at(1, 1, true)).toBeNull()
    expect(at(1, 111, false)).toBeNull()
  })
})

describe('neighbourMove', () => {
  const tasks = [task(1, 1), task(11, 1, 1), task(2, 2), task(3, 3)]
  const rows = arrange(tasks, lookupIn(...tasks))

  it('swaps with the sibling above or below, passing its subtasks', () => {
    expect(neighbourMove(rows, 2, -1)).toEqual({ before: 1 })
    expect(neighbourMove(rows, 1, 1)).toEqual({ after: 2 })
  })

  it('does nothing at an end, or without siblings', () => {
    expect(neighbourMove(rows, 1, -1)).toBeNull()
    expect(neighbourMove(rows, 3, 1)).toBeNull()
    expect(neighbourMove(rows, 11, -1)).toBeNull()
  })
})

describe('loadManual', () => {
  const page = (items: Task[], total = items.length) => Promise.resolve({ items, total })
  const none = () => Promise.reject(new Error('should not be asked'))

  it('reads every page of the matching tasks', async () => {
    const list = vi.fn((q: TaskQuery) => page(q.offset === 0 ? [task(1, 1)] : [task(2, 2)], 2))
    const loaded = await loadManual({ sort: 'Rank' }, list, none)
    expect(loaded.tasks.map((t) => t.id)).toEqual([1, 2])
    expect(list.mock.calls.map(([q]) => [q.offset, q.limit, q.sort])).toEqual([[0, 500, 'Rank'], [1, 500, 'Rank']])
    expect(list.mock.calls[0][0].status).toEqual(['Backlog', 'ToDo', 'InProgress', 'Waiting', 'InReview'])
    expect(loaded.truncated).toBe(false)
  })

  it('fetches parents the matches do not include, and theirs', async () => {
    const parents: Record<number, Task> = { 11: task(11, 1, 1), 1: task(1, 1) }
    const get = vi.fn(async (id: number) => parents[id])
    const loaded = await loadManual({ sort: 'Rank' }, () => page([task(111, 1, 11)]), get)
    expect([...loaded.known.keys()].sort((a, b) => a - b)).toEqual([1, 11, 111])
    expect(get.mock.calls.map(([id]) => id)).toEqual([11, 1])
  })

  it('reads the open tasks once rather than many parents one by one', async () => {
    const parents = [1, 2, 3, 4, 5].map((id) => task(id, id))
    const children = parents.map((p) => task(p.id + 10, 1, p.id))
    const list = vi.fn((q: TaskQuery) => page(q.search ? children : [...parents, ...children]))
    const loaded = await loadManual({ sort: 'Rank', search: 'x' }, list, none)
    expect(list).toHaveBeenCalledTimes(2)
    expect(loaded.tasks).toHaveLength(5)
    expect(loaded.known.size).toBe(10)
  })

  it('leaves out a parent that cannot be found, and passes other errors on', async () => {
    const missing = Object.assign(new Error('gone'), { status: 404 })
    const loaded = await loadManual({}, () => page([task(11, 1, 1)]), () => Promise.reject(missing))
    expect(loaded.known.has(1)).toBe(false)
    await expect(loadManual({}, () => page([task(11, 1, 1)]), () => Promise.reject(new Error('down')))).rejects.toThrow('down')
  })

  it('asks for nothing when the status filter leaves no column in', async () => {
    const loaded = await loadManual({ status: ['Done'] }, none, none)
    expect(loaded.tasks).toEqual([])
  })

  it('stops at the cap and says there is more', async () => {
    const list = (q: TaskQuery) => page(Array.from({ length: 500 }, (_, i) => task(q.offset! + i + 1, i)), 9000)
    const loaded = await loadManual({}, list, none)
    expect(loaded.tasks).toHaveLength(2000)
    expect(loaded.truncated).toBe(true)
  })
})
