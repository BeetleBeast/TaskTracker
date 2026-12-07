import { describe, expect, it } from 'vitest'
import type { Rect } from './geometry'
import { coversExactly, loadLayout, saveLayout, structureKey } from './layout-cache'

function memory(): Storage {
  const items = new Map<string, string>()
  return {
    getItem: (key: string) => items.get(key) ?? null,
    setItem: (key: string, value: string) => void items.set(key, value),
  } as Storage
}

const broken = {
  getItem: () => {
    throw new Error('blocked')
  },
  setItem: () => {
    throw new Error('full')
  },
} as unknown as Storage

/** Answers every read with `text`. */
const holding = (text: string) => ({ getItem: () => text }) as unknown as Storage

const rects = new Map<number, Rect>([
  [-1, { x: -500, y: 0, w: 368, h: 136 }],
  [1, { x: 0, y: 0, w: 400.5, h: 300 }],
])

const group = (id: number, parentId: number | null = null, archived = false) => ({ id, parentId, archived })

describe('structureKey', () => {
  it('structureKey ignores order and archived groups and changes when a group is added', () => {
    const key = structureKey([group(1), group(2, 1)])
    expect(structureKey([group(2, 1), group(1)])).toBe(key)
    expect(structureKey([group(1), group(2, 1), group(3, null, true)])).toBe(key)
    expect(structureKey([group(1), group(2, 1), group(3)])).not.toBe(key)
  })

  it('changes when a group gets another parent', () => {
    expect(structureKey([group(1), group(2, 1)])).not.toBe(structureKey([group(1), group(2)]))
  })
})

describe('loadLayout', () => {
  it('loadLayout returns the saved layout for the same key', () => {
    const storage = memory()
    saveLayout('a', rects, storage)
    expect(loadLayout('a', storage)).toEqual(rects)
  })

  it('loadLayout returns null for a different key', () => {
    const storage = memory()
    saveLayout('a', rects, storage)
    expect(loadLayout('b', storage)).toBeNull()
  })

  it('is null when nothing was saved or there is no storage', () => {
    expect(loadLayout('a', memory())).toBeNull()
    // The node environment has no localStorage of its own.
    expect(loadLayout('a')).toBeNull()
  })

  it('loadLayout returns null when storage throws on getItem', () => {
    expect(loadLayout('a', broken)).toBeNull()
  })

  it('loadLayout returns null for garbage JSON', () => {
    expect(loadLayout('a', holding('{nope'))).toBeNull()
  })

  it.each([
    'null',
    '3',
    '{}',
    '{"key":"a","rects":{}}',
    '{"key":"a","rects":[1]}',
    '{"key":"a","rects":[[1,0,0,10]]}',
    '{"key":"a","rects":[[1,0,0,10,"9"]]}',
    '{"key":"a","rects":[[1,0,null,10,9]]}',
    '{"key":"a","rects":[[1,0,0,0,9]]}',
  ])('is null for %s', (text) => {
    expect(loadLayout('a', holding(text))).toBeNull()
  })
})

describe('saveLayout', () => {
  it('saveLayout does not throw when storage throws', () => {
    expect(() => saveLayout('a', rects, broken)).not.toThrow()
  })

  it('does not throw without a storage', () => {
    expect(() => saveLayout('a', rects)).not.toThrow()
  })
})

describe('coversExactly', () => {
  it('wants a rectangle for each id and no others', () => {
    expect(coversExactly(rects, [1, -1])).toBe(true)
    expect(coversExactly(rects, [1])).toBe(false)
    expect(coversExactly(rects, [1, -1, 2])).toBe(false)
    expect(coversExactly(rects, [1, 2])).toBe(false)
  })
})

describe('a layout saved before cards could be tall', () => {
  it('is not used', () => {
    const old = JSON.stringify({ key: 'k', rects: [[1, 0, 0, 200, 100]] })
    const storage = { getItem: (name: string) => (name === 'tasktracker.groupMap.layout.2' ? old : null) } as Storage
    expect(loadLayout('k', storage)).toBeNull()
  })
})
