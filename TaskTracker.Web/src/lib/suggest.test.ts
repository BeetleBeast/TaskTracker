import { describe, expect, it } from 'vitest'
import { matching, suggestKey } from './suggest'

describe('the suggestions under a field', () => {
  const names = ['carl', 'carol', 'oscar']

  it('moves through them with the arrows, round at both ends', () => {
    expect(suggestKey('ArrowDown', 0, names, 'car')).toEqual({ move: 1 })
    expect(suggestKey('ArrowDown', 2, names, 'car')).toEqual({ move: 0 })
    expect(suggestKey('ArrowUp', 0, names, 'car')).toEqual({ move: 2 })
  })

  it('takes the highlighted one with Enter', () => {
    expect(suggestKey('Enter', 1, names, 'car')).toEqual({ pick: 'carol' })
  })

  it('leaves Enter to the form once the name is written out', () => {
    expect(suggestKey('Enter', 1, names, ' Carol ')).toBeNull()
  })

  it('closes with Escape and ignores other keys', () => {
    expect(suggestKey('Escape', 0, names, 'car')).toEqual({ dismiss: true })
    expect(suggestKey('a', 0, names, 'car')).toBeNull()
  })

  it('does nothing with arrows or Enter when there is nothing to pick', () => {
    for (const key of ['ArrowDown', 'ArrowUp', 'Enter']) expect(suggestKey(key, 0, [], 'zz')).toBeNull()
  })

  it('keeps only the names that still hold what is typed', () => {
    expect(matching(names, ' CARO ')).toEqual(['carol'])
    expect(matching(names, 'c')).toEqual([])
  })
})
