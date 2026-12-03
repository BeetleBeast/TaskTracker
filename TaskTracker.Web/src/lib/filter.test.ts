import { describe, expect, it } from 'vitest'
import { OPEN_STATUSES } from '../api/types'
import { dashboardQueries } from './dashboard'
import {
  SEARCH_DEBOUNCE_MS,
  combineQueries,
  emptyFilter,
  isFilterActive,
  searchDebounce,
  toTaskQuery,
  type Filter,
} from './filter'

describe('toTaskQuery', () => {
  it('maps the empty filter to an empty query', () => {
    expect(toTaskQuery(emptyFilter)).toEqual({})
  })

  it('maps a populated filter, trimming the search', () => {
    const filter: Filter = {
      search: '  plants ',
      statuses: ['ToDo'],
      groupIds: [1, 2],
      milestoneId: 4,
      dueFrom: '2026-12-01',
      dueTo: null,
    }
    expect(toTaskQuery(filter)).toEqual({
      search: 'plants',
      status: ['ToDo'],
      groupId: [1, 2],
      milestoneId: 4,
      dueFrom: '2026-12-01',
    })
  })

  it('omits a whitespace-only search and empty arrays', () => {
    expect(toTaskQuery({ ...emptyFilter, search: '   ', statuses: [], groupIds: [] })).toEqual({})
  })

  it('keeps milestone 0 and a dueTo date', () => {
    expect(toTaskQuery({ ...emptyFilter, milestoneId: 0, dueTo: '2026-12-31' })).toEqual({
      milestoneId: 0,
      dueTo: '2026-12-31',
    })
  })
})

describe('isFilterActive', () => {
  it('is false for the empty filter', () => {
    expect(isFilterActive(emptyFilter)).toBe(false)
  })

  it('is false for a whitespace-only search', () => {
    expect(isFilterActive({ ...emptyFilter, search: '   ' })).toBe(false)
  })

  it('is true when any field is set', () => {
    expect(isFilterActive({ ...emptyFilter, search: 'a' })).toBe(true)
    expect(isFilterActive({ ...emptyFilter, statuses: ['Waiting'] })).toBe(true)
    expect(isFilterActive({ ...emptyFilter, groupIds: [3] })).toBe(true)
    expect(isFilterActive({ ...emptyFilter, milestoneId: 4 })).toBe(true)
    expect(isFilterActive({ ...emptyFilter, dueFrom: '2026-12-01' })).toBe(true)
    expect(isFilterActive({ ...emptyFilter, dueTo: '2026-12-31' })).toBe(true)
  })
})

describe('combineQueries', () => {
  const queries = dashboardQueries(new Date(2026, 11, 4))

  it('leaves the view query as it is under an empty filter', () => {
    expect(combineQueries(queries.chaseUp, {})).toEqual(queries.chaseUp)
  })

  it('adds search, groups and milestone to the view query', () => {
    expect(combineQueries(queries.overdue, { search: 'plants', groupId: [1, 2], milestoneId: 4 })).toEqual({
      overdue: true,
      search: 'plants',
      groupId: [1, 2],
      milestoneId: 4,
    })
  })

  it('keeps only the statuses both ask for', () => {
    expect(combineQueries(queries.dueThisWeek, { status: ['Done', 'Waiting'] })?.status).toEqual(['Waiting'])
  })

  it('matches nothing when the status filter excludes the view statuses', () => {
    expect(combineQueries(queries.waiting, { status: ['ToDo'] })).toBeNull()
    expect(combineQueries(queries.chaseUp, { status: ['ToDo'] })).toBeNull()
  })

  it('takes the filter statuses when the view names none', () => {
    expect(combineQueries({ milestoneId: 4 }, { status: ['Done'] })?.status).toEqual(['Done'])
  })

  it('treats an overdue query as open statuses only', () => {
    expect(combineQueries(queries.overdue, { status: ['Done', 'Cancelled'] })).toBeNull()
    expect(combineQueries(queries.overdueList, { status: ['Done', 'ToDo'] })).toEqual({
      ...queries.overdueList,
      status: ['ToDo'],
    })
  })

  it('intersects the due ranges, whichever side is narrower', () => {
    expect(combineQueries(queries.dueThisWeek, { dueFrom: '2026-12-06', dueTo: '2026-12-31' })).toMatchObject({
      dueFrom: '2026-12-06',
      dueTo: '2026-12-10',
    })
    expect(combineQueries(queries.dueThisWeek, { dueFrom: '2026-11-01', dueTo: '2026-12-05' })).toMatchObject({
      dueFrom: '2026-12-04',
      dueTo: '2026-12-05',
    })
  })

  it('keeps a due range that only the filter sets', () => {
    expect(combineQueries(queries.waiting, { dueTo: '2026-12-31' })).toEqual({
      status: ['Waiting'],
      dueTo: '2026-12-31',
    })
  })

  it('keeps a single shared day', () => {
    expect(combineQueries(queries.dueThisWeek, { dueFrom: '2026-12-10' })).toMatchObject({
      dueFrom: '2026-12-10',
      dueTo: '2026-12-10',
    })
  })

  it('matches nothing when the due ranges do not meet', () => {
    expect(combineQueries(queries.dueThisWeek, { dueFrom: '2026-12-11' })).toBeNull()
    expect(combineQueries(queries.dueThisWeek, { dueTo: '2026-12-03' })).toBeNull()
  })

  it('matches nothing when the two ask for different milestones', () => {
    expect(combineQueries({ milestoneId: 4 }, { milestoneId: 5 })).toBeNull()
    expect(combineQueries({ milestoneId: 4 }, { milestoneId: 4 })).toEqual({ milestoneId: 4 })
  })

  it('keeps the groups of both, without duplicates', () => {
    const view = { groupId: [3, 1] }
    const filter = { groupId: [1, 2] }
    expect(combineQueries(view, filter)?.groupId).toEqual([3, 1, 2])
    expect(view).toEqual({ groupId: [3, 1] })
    expect(filter).toEqual({ groupId: [1, 2] })
  })

  it('keeps the groups that only the view names', () => {
    expect(combineQueries({ groupId: [3] }, { search: 'plants' })?.groupId).toEqual([3])
  })

  it('does not change its arguments', () => {
    const view = { status: ['Waiting' as const, 'ToDo' as const] }
    const filter = { status: ['ToDo' as const] }
    combineQueries(view, filter)
    expect(view).toEqual({ status: ['Waiting', 'ToDo'] })
    expect(filter).toEqual({ status: ['ToDo'] })
  })
})

describe('searchDebounce', () => {
  it('loads at once while the search is the one already loaded', () => {
    expect(searchDebounce('  plants ').delay({ search: 'plants', groupId: [1] })).toBe(0)
    expect(searchDebounce('').delay({})).toBe(0)
  })

  it('waits for a pause when the search changes', () => {
    expect(searchDebounce('').delay({ search: 'p' })).toBe(SEARCH_DEBOUNCE_MS)
    expect(searchDebounce('p').delay({})).toBe(SEARCH_DEBOUNCE_MS)
  })

  it('compares with the search last loaded, not the one last asked about', () => {
    const debounce = searchDebounce('')
    debounce.delay({ search: 'p' })
    expect(debounce.delay({ search: 'p' })).toBe(SEARCH_DEBOUNCE_MS)
    debounce.loaded({ search: 'p' })
    expect(debounce.delay({ search: 'p' })).toBe(0)
    debounce.loaded({})
    expect(debounce.delay({ search: 'p' })).toBe(SEARCH_DEBOUNCE_MS)
  })
})
