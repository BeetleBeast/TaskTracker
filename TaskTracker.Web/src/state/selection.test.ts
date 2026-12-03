import { beforeEach, describe, expect, it } from 'vitest'
import { clearSelection, select, selected, selectMany, selectOnClick, toggle, clearOnEscape } from './selection.svelte'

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

describe('clearOnEscape', () => {
  const escape = (more: Partial<KeyboardEvent> = {}) => ({ key: 'Escape', defaultPrevented: false, ...more })
  const idle = { typing: false, popover: false }

  it('clears the selection', () => {
    selectMany([1, 2])
    clearOnEscape(escape(), idle)
    expect(selected.size).toBe(0)
  })

  it('leaves it when something else used the key, a popover is open or the user types', () => {
    selectMany([1])
    clearOnEscape(escape({ defaultPrevented: true }), idle)
    clearOnEscape(escape(), { ...idle, popover: true })
    clearOnEscape(escape(), { ...idle, typing: true })
    clearOnEscape(escape({ key: 'a' }), idle)
    expect([...selected]).toEqual([1])
  })
})
