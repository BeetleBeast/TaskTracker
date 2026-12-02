import { beforeEach, describe, expect, it } from 'vitest'
import { clearSelection, select, selected, selectMany, selectOnClick, toggle } from './selection.svelte'

beforeEach(() => clearSelection())

describe('selection', () => {
  it('select replaces', () => {
    select(1)
    select(2)
    expect([...selected]).toEqual([2])
  })

  it('toggle adds then removes', () => {
    toggle(3)
    expect(selected.has(3)).toBe(true)
    toggle(3)
    expect(selected.has(3)).toBe(false)
  })

  it('selectMany adds without dropping existing', () => {
    select(1)
    selectMany([2, 3])
    expect([...selected].sort()).toEqual([1, 2, 3])
  })

  it('clearSelection empties', () => {
    selectMany([1, 2])
    clearSelection()
    expect(selected.size).toBe(0)
  })
})

describe('selectOnClick', () => {
  const plain = { ctrlKey: false, metaKey: false, shiftKey: false }

  it('replaces the selection on a plain click', () => {
    selectMany([1, 2])
    selectOnClick(3, plain)
    expect([...selected]).toEqual([3])
  })

  it.each(['ctrlKey', 'metaKey', 'shiftKey'] as const)('adds and then removes with %s', (key) => {
    select(1)
    selectOnClick(2, { ...plain, [key]: true })
    expect([...selected]).toEqual([1, 2])
    selectOnClick(2, { ...plain, [key]: true })
    expect([...selected]).toEqual([1])
  })
})
