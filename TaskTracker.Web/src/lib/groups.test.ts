import { describe, expect, it } from 'vitest'
import { groupOptions, groupsOf, isInGroup, milestoneOptions } from './groups'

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
