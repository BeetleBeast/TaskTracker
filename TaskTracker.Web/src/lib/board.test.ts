import { afterEach, describe, expect, it, vi } from 'vitest'
import type { TaskQuery } from '../api/tasks'
import { OPEN_STATUSES, type Task } from '../api/types'
import {
  BOARD_STATUSES,
  PAGE_SIZE,
  appendPage,
  columnPager,
  columnQuery,
  emptyColumn,
  nextOffset,
  sortQuery,
  type ColumnState,
} from './board'
import { combineQueries } from './filter'

const task = (id: number): Task => ({ id }) as Task

describe('constants', () => {
  it('shows the open statuses with a page size of 50', () => {
    expect(BOARD_STATUSES).toEqual(OPEN_STATUSES)
    expect(PAGE_SIZE).toBe(50)
  })
})

describe('emptyColumn', () => {
  it('starts empty, not loading and not done', () => {
    expect(emptyColumn('ToDo')).toEqual({ status: 'ToDo', items: [], total: 0, loading: false, done: false })
  })
})

describe('appendPage', () => {
  it('appends items and sets the total', () => {
    const col = appendPage(emptyColumn('ToDo'), { items: [task(1), task(2)], total: 5 })
    expect(col.items.map((t) => t.id)).toEqual([1, 2])
    expect(col.total).toBe(5)
    expect(col.done).toBe(false)
  })

  it('never duplicates a task that appears on two pages', () => {
    const first = appendPage(emptyColumn('ToDo'), { items: [task(1), task(2)], total: 4 })
    const second = appendPage(first, { items: [task(2), task(3)], total: 4 })
    expect(second.items.map((t) => t.id)).toEqual([1, 2, 3])
  })

  it('is done when the items reach the total', () => {
    const col = appendPage(emptyColumn('ToDo'), { items: [task(1), task(2)], total: 2 })
    expect(col.done).toBe(true)
  })

  it('is done on an empty page even when total still exceeds the item count', () => {
    const first = appendPage(emptyColumn('ToDo'), { items: [task(1), task(2)], total: 10 })
    expect(first.done).toBe(false)
    const second = appendPage(first, { items: [], total: 5 })
    expect(second.total).toBe(5)
    expect(second.items).toHaveLength(2)
    expect(second.done).toBe(true)
  })

  it('is done when a page holds only tasks already in the column, so paging cannot loop', () => {
    const first = appendPage(emptyColumn('ToDo'), { items: [task(1), task(2)], total: 10 })
    const second = appendPage(first, { items: [task(1), task(2)], total: 9 })
    expect(second.items.map((t) => t.id)).toEqual([1, 2])
    expect(second.done).toBe(true)
  })

  it('does not mutate the column it is given', () => {
    const col = emptyColumn('ToDo')
    appendPage(col, { items: [task(1)], total: 1 })
    expect(col.items).toEqual([])
  })
})

describe('nextOffset', () => {
  it('equals the number of items held', () => {
    expect(nextOffset(emptyColumn('ToDo'))).toBe(0)
    const col = appendPage(emptyColumn('ToDo'), { items: [task(1), task(2), task(3)], total: 9 })
    expect(nextOffset(col)).toBe(3)
  })
})

describe('columnQuery', () => {
  it('keeps the base filter and adds status, limit and offset, so that subtasks count too', () => {
    expect(columnQuery('Waiting', { search: 'plants', groupId: [1] }, 100)).toEqual({
      search: 'plants',
      groupId: [1],
      status: ['Waiting'],
      limit: 50,
      offset: 100,
    })
  })

  it('overrides a status filter from the base with the column status', () => {
    expect(columnQuery('ToDo', { status: ['Waiting', 'ToDo'] }, 0).status).toEqual(['ToDo'])
  })
})

describe('columnPager', () => {
  afterEach(() => vi.restoreAllMocks())

  type Page = { items: Task[]; total: number }

  /** A pager over a fake API whose requests are answered by hand. */
  function setup(filter: TaskQuery = {}, handled = false) {
    const requests: { query: TaskQuery; resolve: (page: Page) => void; reject: (e: unknown) => void }[] = []
    const shown: ColumnState[] = []
    const handleError = vi.fn(() => handled)
    const pager = columnPager(
      'ToDo',
      filter,
      (query) => new Promise<Page>((resolve, reject) => requests.push({ query, resolve, reject })),
      (state) => shown.push(state),
      handleError,
    )
    const last = () => shown.at(-1)!
    return { pager, requests, shown, last, handleError }
  }
  const page = (ids: number[], total: number): Page => ({ items: ids.map(task), total })

  it('shows an empty column before asking for anything', () => {
    const { requests, last } = setup()
    expect(last()).toEqual({ column: emptyColumn('ToDo'), failed: false })
    expect(requests).toHaveLength(0)
  })

  it('asks for the first page with the filter kept, then shows it', async () => {
    const filter: TaskQuery = { search: 'plants', groupId: [1], milestoneId: 2, dueFrom: '2026-12-01', dueTo: '2026-12-31' }
    const { pager, requests, last } = setup(filter)
    const loading = pager.next()
    expect(last().column.loading).toBe(true)
    expect(requests[0].query).toEqual({ ...filter, status: ['ToDo'], limit: 50, offset: 0 })
    requests[0].resolve(page([1, 2], 3))
    await loading
    expect(last().column).toMatchObject({ total: 3, loading: false, done: false })
    expect(last().column.items.map((t) => t.id)).toEqual([1, 2])
  })

  it('asks for its own status when the status filter includes it', () => {
    const { pager, requests } = setup({ status: ['Waiting', 'ToDo'] })
    pager.next()
    expect(requests[0].query.status).toEqual(['ToDo'])
  })

  it('is empty and done without a request when the status filter excludes it', async () => {
    const { pager, requests, last } = setup({ status: ['Waiting', 'Done'] })
    expect(last().column).toEqual({ ...emptyColumn('ToDo'), done: true })
    await pager.next()
    expect(requests).toHaveLength(0)
  })

  it('never has two requests in flight', () => {
    const { pager, requests } = setup()
    pager.next()
    pager.next()
    expect(requests).toHaveLength(1)
  })

  it('pages from the number of tasks held until the column is done', async () => {
    const { pager, requests, last } = setup()
    let loading = pager.next()
    requests[0].resolve(page([1, 2], 3))
    await loading
    loading = pager.next()
    expect(requests[1].query.offset).toBe(2)
    requests[1].resolve(page([3], 3))
    await loading
    expect(last().column.done).toBe(true)
    await pager.next()
    expect(requests).toHaveLength(2)
  })

  it('discards an answer that arrives after stop', async () => {
    const { pager, requests, shown } = setup()
    const loading = pager.next()
    pager.stop()
    const before = shown.length
    requests[0].resolve(page([], 0))
    await loading
    expect(shown).toHaveLength(before)
    await pager.next()
    expect(requests).toHaveLength(1)
  })

  it('ignores an error that arrives after stop, even a 401', async () => {
    const { pager, requests, shown, handleError } = setup()
    const loading = pager.next()
    pager.stop()
    const before = shown.length
    requests[0].reject(new Error('late'))
    await loading
    expect(shown).toHaveLength(before)
    expect(handleError).not.toHaveBeenCalled()
  })

  it('keeps its tasks when a page fails, and a retry asks for the same page', async () => {
    const logged = vi.spyOn(console, 'error').mockImplementation(() => {})
    const { pager, requests, last } = setup()
    let loading = pager.next()
    requests[0].resolve(page([1], 2))
    await loading
    loading = pager.next()
    const error = new Error('boom')
    requests[1].reject(error)
    await loading
    expect(logged).toHaveBeenCalledWith('Could not load the ToDo column.', error)
    expect(last().failed).toBe(true)
    expect(last().column).toMatchObject({ loading: false, done: false })
    expect(last().column.items.map((t) => t.id)).toEqual([1])

    loading = pager.next()
    expect(last().failed).toBe(false)
    expect(requests[2].query.offset).toBe(1)
    requests[2].resolve(page([2], 2))
    await loading
    expect(last().column.items.map((t) => t.id)).toEqual([1, 2])
  })

  it('leaves a handled error (a 401) to its handler and asks for nothing more', async () => {
    const logged = vi.spyOn(console, 'error').mockImplementation(() => {})
    const { pager, requests, last, handleError } = setup({}, true)
    const error = new Error('401')
    const loading = pager.next()
    requests[0].reject(error)
    await loading
    expect(handleError).toHaveBeenCalledWith(error)
    expect(logged).not.toHaveBeenCalled()
    expect(last().failed).toBe(false)
    await pager.next()
    expect(requests).toHaveLength(1)
  })
})

describe('columnPager reloading', () => {
  const kept = { ...emptyColumn('ToDo'), items: Array.from({ length: 60 }, (_, i) => task(i + 1)), total: 80 }

  it('keeps what is shown until the answer is there, and asks for as many tasks as before', async () => {
    const queries: TaskQuery[] = []
    const shown: ColumnState[] = []
    const fetchPage = async (query: TaskQuery) => {
      queries.push(query)
      return { items: [task(2), task(3)], total: 2 }
    }
    const pager = columnPager('ToDo', {}, fetchPage, (s) => shown.push(s), () => false, kept)
    expect(shown).toEqual([])

    await pager.next()

    expect(queries[0]).toMatchObject({ offset: 0, limit: 60 })
    expect(shown).toHaveLength(1)
    expect(shown[0].column.items.map((t) => t.id)).toEqual([2, 3])
    expect(shown[0].column.done).toBe(true)
  })
})

describe('sortQuery', () => {
  it('puts the most important first, for the Priority sort', () => {
    expect(sortQuery('priority')).toEqual({ sort: 'Priority', order: 'Desc' })
  })

  it('asks for the manual order, for the Manual sort', () => {
    expect(sortQuery('manual')).toEqual({ sort: 'Rank' })
  })

  it('leaves the API default, by due date, otherwise', () => {
    expect(sortQuery('due')).toEqual({})
  })

  it('keeps the sort for the next page of a column', () => {
    expect(columnQuery('ToDo', { ...sortQuery('priority') }, 50)).toMatchObject({ sort: 'Priority', order: 'Desc', offset: 50 })
  })

  it('survives being combined with the filter', () => {
    expect(combineQueries({ status: ['ToDo'] }, { minPriority: 8, ...sortQuery('priority') })).toMatchObject({
      minPriority: 8,
      sort: 'Priority',
      order: 'Desc',
    })
  })
})
