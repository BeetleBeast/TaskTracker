import { describe, expect, it } from 'vitest'
import { addressOf, filterFromAddress } from './address'
import { emptyFilter, type Filter } from './filter'

const today = new Date(2026, 11, 4)
const filter = (parts: Partial<Filter>): Filter => ({ ...emptyFilter, statuses: [], groupIds: [], ...parts })
const read = (hash: string) => filterFromAddress(hash, today)

describe('addressOf', () => {
  it('is only the view while nothing is filtered', () => {
    expect(addressOf('board', filter({}), today)).toBe('#/board')
    expect(addressOf('groups', filter({ search: '   ' }), today)).toBe('#/groups')
  })

  it('holds every part of the filter, with lists kept readable', () => {
    const all = filter({
      search: ' plants, pots & soil ',
      statuses: ['ToDo', 'InProgress'],
      groupIds: [3, 5],
      milestoneId: 2,
      dueFrom: '2026-01-02',
      dueTo: '2026-01-09',
      minPriority: 8,
    })
    expect(addressOf('board', all, today)).toBe(
      '#/board?q=plants,+pots+%26+soil&status=ToDo,InProgress&group=3,5&milestone=2&from=2026-01-02&to=2026-01-09&priority=8',
    )
  })

  it.each([
    [{ overdue: true }, '#/board?due=overdue'],
    [{ dueFrom: '2026-12-04', dueTo: '2026-12-10' }, '#/board?due=week'],
    [{ dueFrom: '2026-12-04', dueTo: '2027-01-02' }, '#/board?due=30days'],
    // Not a preset: the dates themselves.
    [{ overdue: true, dueTo: '2026-12-10' }, '#/board?to=2026-12-10&overdue=1'],
  ])('names the Due presets, so a bookmark means the same next week (%o)', (parts, address) => {
    expect(addressOf('board', filter(parts), today)).toBe(address)
  })
})

describe('filterFromAddress', () => {
  it('is empty without a query', () => {
    expect(read('')).toEqual(filter({}))
    expect(read('#/board')).toEqual(filter({}))
  })

  it('reads back what addressOf wrote', () => {
    const all = filter({
      search: 'plants, pots & soil #2 + 100%?',
      statuses: ['ToDo', 'InProgress'],
      groupIds: [3, 5],
      milestoneId: 2,
      dueFrom: '2026-01-02',
      dueTo: '2026-01-09',
      overdue: true,
      minPriority: 4,
    })
    expect(read(addressOf('board', all, today))).toEqual(all)
  })

  it('works out a named preset for the day it is read', () => {
    const later = new Date(2027, 0, 1)
    expect(filterFromAddress('#/board?due=week', later)).toEqual(filter({ dueFrom: '2027-01-01', dueTo: '2027-01-07' }))
    expect(read('#/board?due=overdue')).toEqual(filter({ overdue: true }))
  })

  it('leaves out what it cannot read, rather than send the API something it refuses', () => {
    const bad =
      '#/board?status=Nope,ToDo,ToDo&group=0,-1,x,1.5,7,7,99999999999&milestone=abc&from=2026-02-30&to=soon&overdue=yes&priority=6&due=never&colour=red'
    expect(read(bad)).toEqual(filter({ statuses: ['ToDo'], groupIds: [7] }))
  })

  it('survives a query that is not properly encoded', () => {
    expect(read('#/board?q=100%').search).toBe('100%')
  })
})
