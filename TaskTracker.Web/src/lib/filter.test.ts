import { describe, expect, it } from 'vitest'
import type { TaskQuery } from '../api/tasks'
import { OPEN_STATUSES } from '../api/types'
import {
  SEARCH_DEBOUNCE_MS,
  combineQueries,
  dueLabel,
  duePresets,
  emptyFilter,
  statusLabel,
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
      overdue: false,
      search: '  plants ',
      statuses: ['ToDo'],
      groupIds: [1, 2],
      milestoneId: 4,
      dueFrom: '2026-12-01',
      dueTo: null,
      minPriority: null,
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
  // Queries as a view asks them, on 4 December 2026.
  const queries: Record<'overdue' | 'dueThisWeek' | 'waiting' | 'overdueList' | 'chaseUp', TaskQuery> = {
    overdue: { overdue: true },
    dueThisWeek: { status: [...OPEN_STATUSES], dueFrom: '2026-12-04', dueTo: '2026-12-10' },
    waiting: { status: ['Waiting'] },
    overdueList: { overdue: true, sort: 'DueDate', order: 'Asc', limit: 5 },
    chaseUp: { status: ['Waiting'], followUpTo: '2026-12-04', sort: 'DueDate', limit: 5 },
  }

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

describe('the Due chip', () => {
  // Wednesday 3 December 2026.
  const today = new Date(2026, 11, 3, 15, 0)

  it('offers overdue, this week and the next 30 days', () => {
    expect(duePresets(today).map((p) => [p.label, p.set])).toEqual([
      ['Overdue', { overdue: true, dueFrom: null, dueTo: null }],
      ['Due this week', { overdue: false, dueFrom: '2026-12-03', dueTo: '2026-12-09' }],
      ['Next 30 days', { overdue: false, dueFrom: '2026-12-03', dueTo: '2027-01-01' }],
    ])
  })

  it('names what is set: a preset by its name, a range by its days', () => {
    expect(dueLabel(emptyFilter, today)).toBe('')
    expect(dueLabel({ ...emptyFilter, overdue: true }, today)).toBe('Overdue')
    expect(dueLabel({ ...emptyFilter, dueFrom: '2026-12-03', dueTo: '2026-12-09' }, today)).toBe('Due this week')
    expect(dueLabel({ ...emptyFilter, dueFrom: '2026-12-05' }, today)).toMatch(/^From /)
    expect(dueLabel({ ...emptyFilter, dueTo: '2026-12-05' }, today)).toMatch(/^Until /)
    expect(dueLabel({ ...emptyFilter, dueFrom: '2026-12-05', dueTo: '2026-12-20' }, today)).toContain('–')
  })

  it('sends overdue to the API, and counts it as a filter', () => {
    expect(toTaskQuery({ ...emptyFilter, overdue: true })).toEqual({ overdue: true })
    expect(isFilterActive({ ...emptyFilter, overdue: true })).toBe(true)
  })
})

describe('statusLabel', () => {
  it('lists up to two, then counts', () => {
    expect(statusLabel([])).toBe('')
    expect(statusLabel(['InProgress', 'Waiting'])).toBe('In progress, Waiting')
    expect(statusLabel(['ToDo', 'InProgress', 'Waiting'])).toBe('3 statuses')
  })
})

describe('the priority filter', () => {
  it('is off in an empty filter', () => {
    expect(emptyFilter.minPriority).toBeNull()
  })

  it('asks the API for that priority or higher', () => {
    const f = { ...emptyFilter, minPriority: 8 }
    expect(toTaskQuery(f)).toEqual({ minPriority: 8 })
    expect(isFilterActive(f)).toBe(true)
  })

  it('reaches every view through combineQueries', () => {
    expect(combineQueries({ status: ['ToDo'] }, { minPriority: 4 })).toMatchObject({ status: ['ToDo'], minPriority: 4 })
  })
})
