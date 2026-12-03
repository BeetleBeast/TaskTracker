import { describe, expect, it } from 'vitest'
import { groupWeights } from './weights'

const group = (id: number, parentId: number | null = null, taskCount = 500) => ({ id, parentId, taskCount })
const seen = (...lists: number[][]) => lists.map((groupIds) => ({ groupIds }))
const noParents = new Map<number, number | null>()

describe('groupWeights', () => {
  it('is the open count of a group without subgroups, not its task count', () => {
    expect(groupWeights([group(1)], new Map([[1, 10]]), [], noParents)).toEqual(new Map([[1, 10]]))
  })

  it('takes the subgroups off a parent, whose count includes them', () => {
    const tree = new Map([
      [1, null],
      [2, 1],
      [3, 1],
      [4, 2],
    ])
    const counts = new Map([
      [1, 100],
      [2, 50],
      [3, 20],
      [4, 30],
    ])
    const weights = groupWeights([group(1), group(2, 1), group(3, 1), group(4, 2)], counts, [], tree)
    expect([...weights]).toEqual([
      [1, 30],
      [2, 20],
      [3, 20],
      [4, 30],
    ])
  })

  it('is never below 0, as when subgroups share tasks', () => {
    const counts = new Map([
      [1, 12],
      [2, 10],
      [3, 10],
    ])
    expect(groupWeights([group(1), group(2, 1), group(3, 1)], counts, [], noParents).get(1)).toBe(0)
  })

  it('falls back to what the sample saw directly in the group, at most its task count', () => {
    // 9 is an archived subgroup of 1, and 2 a drawn one.
    const tree = new Map([
      [1, null],
      [2, 1],
      [9, 1],
    ])
    const sample = seen([1], [9], [1, 2], [2])
    const groups = [group(1), group(2, 1, 1)]
    const weights = groupWeights(groups, new Map(), sample, tree)
    // [1, 2] is drawn in 2, so it is none of 1's own.
    expect(weights.get(1)).toBe(2)
    expect(weights.get(2)).toBe(1)
  })

  it('takes the sample for a subgroup whose count failed', () => {
    const tree = new Map([
      [1, null],
      [2, 1],
    ])
    const sample = seen([2], [2])
    expect(groupWeights([group(1), group(2, 1)], new Map([[1, 10]]), sample, tree).get(1)).toBe(8)
  })
})

describe('groups with cards that show content', () => {
  const groups = [{ id: 1, parentId: null, taskCount: 40 }]

  it('are sized for tall cards in the share the sample has them', () => {
    const sample = [
      { groupIds: [1], description: 'Long' },
      { groupIds: [1], tags: ['a'] },
      { groupIds: [1] },
      { groupIds: [1] },
    ]
    expect(groupWeights(groups, new Map([[1, 40]]), sample, new Map()).get(1)).toBe(60)
  })

  it('are left alone with an empty sample', () => {
    expect(groupWeights(groups, new Map([[1, 40]]), [], new Map()).get(1)).toBe(40)
  })
})
