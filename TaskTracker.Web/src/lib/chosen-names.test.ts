import { describe, expect, it } from 'vitest'
import { chosenGroupNames, chosenMilestoneName } from './groups'

const groups = [
  { id: 1, name: 'Home', parentId: null },
  { id: 2, name: 'Garden', parentId: 1 },
]
const archived = [{ id: 3, name: 'Old', parentId: 1 }]

describe('chosenGroupNames', () => {
  it('names the chosen groups', () => {
    expect(chosenGroupNames([2, 1], groups, archived)).toEqual(['Home', 'Home / Garden'])
  })

  it('names one that is archived or gone, as a bookmark can hold either', () => {
    expect(chosenGroupNames([3, 9, 1], groups, archived)).toEqual(['Home', 'Home / Old (archived)', 'Unknown group'])
  })

  it('says nothing before any group has loaded', () => {
    expect(chosenGroupNames([1], [], [])).toEqual([])
  })
})

describe('chosenMilestoneName', () => {
  const milestones = [{ id: 4, name: 'v1', groupId: 1 }]

  it('names the chosen milestone with its group, archived groups included', () => {
    expect(chosenMilestoneName(4, milestones, [...groups, ...archived])).toBe('v1 (Home)')
  })

  it('says when the chosen one is gone', () => {
    expect(chosenMilestoneName(9, milestones, groups)).toBe('Unknown milestone')
  })

  it('is empty without a choice or before any milestone has loaded', () => {
    expect(chosenMilestoneName(null, milestones, groups)).toBe('')
    expect(chosenMilestoneName(9, [], groups)).toBe('')
  })
})
