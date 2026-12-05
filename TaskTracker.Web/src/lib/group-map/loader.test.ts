import { describe, expect, it } from 'vitest'
import { OPEN_STATUSES } from '../../api/types'
import { emptyFilter, toTaskQuery } from '../filter'
import {
  EVICT_ABOVE,
  GROUP_PAGE,
  NO_GROUP_MAX_PAGES,
  SAMPLE_SIZE,
  applyPage,
  groupPageQuery,
  nextLoads,
  sampleQuery,
  type Cursor,
} from './loader'
import { NO_GROUP } from './regions'

const paged = { status: [...OPEN_STATUSES], topLevel: true, sort: 'CreatedAt', order: 'Asc', limit: 100, offset: 200 }

const narrow = { search: 'plants', milestoneId: 4, dueFrom: '2026-12-01' }
const base = toTaskQuery({ ...emptyFilter, search: 'plants', milestoneId: 4, dueFrom: '2026-12-01' })

describe('constants', () => {
  it('holds the planned sizes', () => {
    expect([GROUP_PAGE, SAMPLE_SIZE, EVICT_ABOVE, NO_GROUP_MAX_PAGES]).toEqual([100, 300, 1500, 10])
  })
})

describe('groupPageQuery', () => {
  it('asks for the open top-level tasks of the group, oldest first', () => {
    expect(groupPageQuery(7, {}, 200)).toEqual({ ...paged, groupId: [7] })
  })

  it('groupPageQuery keeps the base filter and adds the paging fields', () => {
    expect(groupPageQuery(7, base, 200)).toEqual({ ...paged, ...narrow, groupId: [7] })
  })

  it('narrows to the filtered statuses, and asks nothing when none is open', () => {
    expect(groupPageQuery(7, { status: ['Done', 'Waiting'] }, 0)?.status).toEqual(['Waiting'])
    expect(groupPageQuery(7, { status: ['Done'] }, 0)).toBeNull()
  })

  it("asks for the group and the filter's groups together", () => {
    expect(groupPageQuery(7, { groupId: [3, 7] }, 0)?.groupId).toEqual([7, 3])
  })

  it('sends no groupId for NO_GROUP', () => {
    expect(groupPageQuery(NO_GROUP, {}, 200)).toStrictEqual(paged)
    expect(groupPageQuery(NO_GROUP, base, 200)).toStrictEqual({ ...paged, ...narrow })
  })

  it('asks nothing for NO_GROUP when the filter names groups or no open status', () => {
    expect(groupPageQuery(NO_GROUP, { groupId: [3] }, 0)).toBeNull()
    expect(groupPageQuery(NO_GROUP, { status: ['Cancelled'] }, 0)).toBeNull()
  })
})

describe('sampleQuery', () => {
  it('asks for the newest open top-level tasks under the filter', () => {
    expect(sampleQuery({ ...base, groupId: [3] }, 200)).toEqual({ ...paged, ...narrow, order: 'Desc', groupId: [3] })
  })

  it('asks nothing when the filter excludes every open status', () => {
    expect(sampleQuery({ status: ['Done'] }, 0)).toBeNull()
  })
})

const idle: Cursor = { loaded: 0, total: null, loading: false }
const busy: Cursor = { ...idle, loading: true }
const complete: Cursor = { loaded: 5, total: 5, loading: false }
const partial: Cursor = { loaded: 100, total: 250, loading: false }
const empty: Cursor = { loaded: 0, total: 0, loading: false }

describe('nextLoads', () => {
  const cursors = new Map([
    [1, busy],
    [2, complete],
    [3, partial],
    [4, idle],
    [6, empty],
  ])
  // Group 5 has no cursor yet.
  const visible = [1, 2, 3, 4, 5, 6, NO_GROUP]

  it('nextLoads skips the overview, loading and complete groups and respects maxConcurrent', () => {
    expect(nextLoads(visible, cursors, 'overview', 10)).toEqual([])
    expect(nextLoads(visible, cursors, 'chip', 10)).toEqual([3, 4, 5, NO_GROUP])
    // Group 1 is already loading, so it takes one of the three places.
    expect(nextLoads(visible, cursors, 'compact', 3)).toEqual([3, 4])
    expect(nextLoads(visible, cursors, 'full', 1)).toEqual([])
  })

  it('counts loads of groups out of view against maxConcurrent', () => {
    const elsewhere = new Map([
      [8, busy],
      [9, busy],
    ])
    expect(nextLoads([1, 2], elsewhere, 'full', 3)).toEqual([1])
    expect(nextLoads([1, 2], elsewhere, 'full', 1)).toEqual([])
  })

  it('lists a group once', () => {
    expect(nextLoads([4, 4, 5], new Map(), 'full', 4)).toEqual([4, 5])
  })
})

describe('applyPage', () => {
  it('adds the page, takes the new total and ends the load', () => {
    const before = { loaded: 100, total: 250, loading: true }
    expect(applyPage(before, { items: [1, 2, 3], total: 251 })).toEqual({ loaded: 103, total: 251, loading: false })
    expect(before).toEqual({ loaded: 100, total: 250, loading: true })
  })

  it('applyPage with an empty page completes the cursor even when total is larger', () => {
    const done = applyPage({ loaded: 100, total: 250, loading: true }, { items: [], total: 250 })
    expect(done).toEqual({ loaded: 100, total: 100, loading: false })
    expect(nextLoads([1], new Map([[1, done]]), 'full', 4)).toEqual([])
  })
})
