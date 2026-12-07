import { describe, expect, it } from 'vitest'
import { matchGroups, notFoundText, offMapReason, resultHint } from './find'

const task = { title: 'Write it', status: 'ToDo' as const, parentId: null as number | null }

describe('offMapReason', () => {
  it('lets an open top-level task through', () => {
    expect(offMapReason(task)).toBeNull()
  })

  it('says why a finished task or a subtask has no card', () => {
    expect(offMapReason({ ...task, status: 'Done' })).toBe('“Write it” is done. The map shows only open tasks.')
    expect(offMapReason({ ...task, status: 'Cancelled' })).toBe(
      '“Write it” is cancelled. The map shows only open tasks.',
    )
    expect(offMapReason({ ...task, parentId: 4 })).toBe('“Write it” is a subtask. The map shows only top-level tasks.')
  })
})

describe('notFoundText', () => {
  const say = (state: 'hidden' | 'capped' | 'absent' | 'failed', filtered = false) =>
    notFoundText('Write it', state, 'home', filtered)

  it('says where a card without room is counted', () => {
    expect(say('hidden')).toBe('“Write it” has no room on the map: it is counted in the “+ more” of home.')
  })

  it('says what stopped the search', () => {
    expect(say('capped')).toBe('Could not find “Write it” on the map: home has more tasks than the map loads.')
    expect(say('failed')).toBe('Could not find “Write it” on the map: some tasks did not load.')
    expect(say('absent')).toBe('Could not find “Write it” on the map.')
    expect(say('absent', true)).toBe('Could not find “Write it” on the map. The filter may be hiding it.')
  })
})

describe('resultHint', () => {
  it('names the groups, and what keeps a task off the map', () => {
    expect(resultHint(task, ['home', 'coding'])).toBe('home, coding')
    expect(resultHint(task, [])).toBe('No group')
    expect(resultHint({ ...task, status: 'Done' }, ['home'])).toBe('Done, home')
    expect(resultHint({ ...task, parentId: 2 }, [])).toBe('Subtask, No group')
  })
})

describe('matchGroups', () => {
  const options = [
    { id: 1, label: 'coding' },
    { id: 2, label: 'coding / web' },
    { id: 3, label: 'home' },
    { id: 4, label: 'webshop' },
    { id: 5, label: 'old web stuff' },
  ]
  const ids = (text: string) => matchGroups(options, text).map((o) => o.id)

  it('gives every group for no text', () => {
    expect(ids('  ')).toEqual([1, 2, 3, 4, 5])
  })

  it('puts the exact name first, then names that start with the text, then the rest', () => {
    expect(ids('Web')).toEqual([2, 4, 5])
    expect(ids('coding')).toEqual([1, 2])
    expect(ids('coding / web')).toEqual([2])
    expect(ids('om')).toEqual([3])
  })

  it('is empty when nothing matches', () => {
    expect(ids('zzz')).toEqual([])
  })
})
