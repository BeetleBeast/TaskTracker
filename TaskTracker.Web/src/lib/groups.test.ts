import { describe, expect, it } from 'vitest'
import { groupOptions, groupsOf, groupTree, isInGroup, milestoneOptions, pickState, searchGroups } from './groups'

const group = (id: number, parentId: number | null = null) => ({ id, parentId })

// 1 > 2 > 3, and 4 on its own.
const tree = [group(1), group(2, 1), group(3, 2), group(4)]

describe('isInGroup', () => {
  it('matches a direct group', () => {
    expect(isInGroup([4], 4, tree)).toBe(true)
  })

  it('counts a task in a subgroup as in every ancestor', () => {
    expect(isInGroup([3], 2, tree)).toBe(true)
    expect(isInGroup([3], 1, tree)).toBe(true)
  })

  it('does not count a task in a parent as in the subgroup', () => {
    expect(isInGroup([1], 2, tree)).toBe(false)
  })

  it('checks every one of the task groups', () => {
    expect(isInGroup([4, 3], 1, tree)).toBe(true)
    expect(isInGroup([4, 3], 9, tree)).toBe(false)
  })

  it('is false for a task in no group', () => {
    expect(isInGroup([], 1, tree)).toBe(false)
  })

  it('stops at a parent that is not loaded', () => {
    const partial = [group(3, 2)]
    expect(isInGroup([3], 2, partial)).toBe(true)
    expect(isInGroup([3], 1, partial)).toBe(false)
    expect(isInGroup([7], 7, partial)).toBe(true)
    expect(isInGroup([7], 1, partial)).toBe(false)
  })

  it('ends when parents form a cycle', () => {
    const cycle = [group(1, 2), group(2, 1)]
    expect(isInGroup([1], 2, cycle)).toBe(true)
    expect(isInGroup([1], 9, cycle)).toBe(false)
  })
})

describe('groupsOf', () => {
  it('gives the groups the task is directly in, in the order of the group list', () => {
    expect(groupsOf({ groupIds: [4, 2] }, tree)).toEqual([group(2, 1), group(4)])
  })

  it('leaves out ids that are not loaded', () => {
    expect(groupsOf({ groupIds: [9] }, tree)).toEqual([])
  })
})

describe('groupOptions', () => {
  const named = (id: number, name: string, parentId: number | null = null) => ({ id, name, parentId })

  it('labels a subgroup with its path and sorts by label', () => {
    const groups = [named(1, 'Work'), named(2, 'Docs', 1), named(3, 'Home'), named(4, 'Docs', 3)]
    expect(groupOptions(groups)).toEqual([
      { id: 3, label: 'Home' },
      { id: 4, label: 'Home / Docs' },
      { id: 1, label: 'Work' },
      { id: 2, label: 'Work / Docs' },
    ])
  })

  it('stops at a parent that is not loaded', () => {
    expect(groupOptions([named(2, 'Docs', 99)])).toEqual([{ id: 2, label: 'Docs' }])
  })

  it('ends when parents form a cycle', () => {
    expect(groupOptions([named(1, 'A', 2), named(2, 'B', 1)])).toEqual([
      { id: 2, label: 'A / B' },
      { id: 1, label: 'B / A' },
    ])
  })
})

describe('milestoneOptions', () => {
  it('adds the group, as names only have to be unique within one group', () => {
    const milestones = [
      { id: 5, name: 'v1.0', groupId: 1 },
      { id: 6, name: 'v1.0', groupId: null },
      { id: 7, name: 'Beta', groupId: 99 },
    ]
    expect(milestoneOptions(milestones, [{ id: 1, name: 'Home', parentId: null }])).toEqual([
      { id: 5, label: 'v1.0 (Home)' },
      { id: 6, label: 'v1.0' },
      { id: 7, label: 'Beta' },
    ])
  })
})

describe('groupTree', () => {
  const named = (id: number, name: string, parentId: number | null = null) => ({ id, name, parentId })

  it('puts children under their parent, by name, with what is inside each', () => {
    const rows = groupTree([named(1, 'Work'), named(2, 'Home'), named(3, 'Garden', 2), named(4, 'Attic', 2), named(5, 'Shed', 3)])
    expect(rows.map((r) => [r.name, r.depth])).toEqual([
      ['Home', 0],
      ['Attic', 1],
      ['Garden', 1],
      ['Shed', 2],
      ['Work', 0],
    ])
    expect(rows[0].inside.sort()).toEqual([3, 4, 5])
    expect(rows[2]).toMatchObject({ path: 'Home / Garden', inside: [5] })
    expect(rows[3].path).toBe('Home / Garden / Shed')
  })

  it('shows a group whose parent is not loaded at the top', () => {
    expect(groupTree([named(3, 'Lost', 99)])).toEqual([{ id: 3, name: 'Lost', path: 'Lost', depth: 0, inside: [] }])
  })

  it('shows every group of a parent loop once', () => {
    const rows = groupTree([named(1, 'A', 2), named(2, 'B', 1)])
    expect(rows.map((r) => r.id).sort()).toEqual([1, 2])
  })
})

describe('searchGroups', () => {
  const rows = groupTree([
    { id: 1, name: 'Home', parentId: null },
    { id: 2, name: 'Garden', parentId: 1 },
    { id: 3, name: 'Work', parentId: null },
  ])

  it('matches the path, ignoring case', () => {
    expect(searchGroups(rows, 'home').map((r) => r.id)).toEqual([1, 2])
    expect(searchGroups(rows, ' GARD ').map((r) => r.id)).toEqual([2])
  })

  it('keeps every row for an empty search', () => {
    expect(searchGroups(rows, '  ')).toHaveLength(3)
  })
})

describe('pickState', () => {
  const row = { id: 1, name: 'Home', path: 'Home', depth: 0, inside: [2, 3] }

  it('is on when chosen, some when only a group inside is, else off', () => {
    expect(pickState(row, [1, 2])).toBe('on')
    expect(pickState(row, [3])).toBe('some')
    expect(pickState(row, [9])).toBe('off')
  })
})
