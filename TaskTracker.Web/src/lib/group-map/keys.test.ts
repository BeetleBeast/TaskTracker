import { describe, expect, it } from 'vitest'
import { mapShortcut, selectionBounds } from './keys'

const press = (key: string, more: Partial<Parameters<typeof mapShortcut>[0]> = {}) => ({
  key,
  ctrlKey: false,
  metaKey: false,
  altKey: false,
  repeat: false,
  ...more,
})
const free = { typing: false, overlay: false, onMap: true }

describe('mapShortcut', () => {
  it('knows G, F and the camera keys, with or without Shift', () => {
    expect(mapShortcut(press('g'), free)).toBe('addToGroup')
    expect(mapShortcut(press('G'), free)).toBe('addToGroup')
    expect(mapShortcut(press('f'), free)).toBe('fitSelection')
    for (const key of ['0', '+', '=', '-', '_', 'ArrowLeft', 'ArrowDown']) {
      expect(mapShortcut(press(key), free)).toBe('camera')
    }
    expect(mapShortcut(press('x'), free)).toBeNull()
    expect(mapShortcut(press('Enter'), free)).toBeNull()
  })

  it('does nothing while typing or with a popover or menu open', () => {
    for (const key of ['g', 'f', '0', '+', '-', 'ArrowUp']) {
      expect(mapShortcut(press(key), { ...free, typing: true })).toBeNull()
      expect(mapShortcut(press(key), { ...free, overlay: true })).toBeNull()
    }
  })

  it('does nothing with Ctrl, Meta or Alt held', () => {
    for (const held of ['ctrlKey', 'metaKey', 'altKey'] as const) {
      for (const key of ['g', 'f', '0', '+']) expect(mapShortcut(press(key, { [held]: true }), free)).toBeNull()
    }
  })

  it('does not repeat G or F for a held key, but does move on', () => {
    expect(mapShortcut(press('g', { repeat: true }), free)).toBeNull()
    expect(mapShortcut(press('f', { repeat: true }), free)).toBeNull()
    expect(mapShortcut(press('ArrowLeft', { repeat: true }), free)).toBe('camera')
  })

  it('leaves the arrows to whatever else has focus', () => {
    expect(mapShortcut(press('ArrowDown'), { ...free, onMap: false })).toBeNull()
    expect(mapShortcut(press('g'), { ...free, onMap: false })).toBe('addToGroup')
    expect(mapShortcut(press('0'), { ...free, onMap: false })).toBe('camera')
  })
})

describe('selectionBounds', () => {
  const placed = [
    { id: 1, x: 0, y: 0, main: 1, echoes: [], region: 'a', rows: 1 as const, wants: 1 as const },
    { id: 2, x: 500, y: 300, main: 1, echoes: [], region: 'a', rows: 1 as const, wants: 1 as const },
  ]

  it('is the box around the selected cards', () => {
    expect(selectionBounds(placed, new Set([1, 2, 9]))).toEqual({ x: 0, y: 0, w: 660, h: 344 })
    expect(selectionBounds(placed, new Set([2]))).toEqual({ x: 500, y: 300, w: 160, h: 44 })
  })

  it('is null when none of the selection has a card', () => {
    expect(selectionBounds(placed, new Set([9]))).toBeNull()
    expect(selectionBounds(placed, new Set())).toBeNull()
  })
})
