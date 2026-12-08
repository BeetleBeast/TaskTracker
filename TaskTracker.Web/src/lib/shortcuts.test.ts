import { describe, expect, it } from 'vitest'
import { SHORTCUTS, comboOf, tipName } from './shortcuts'

describe('comboOf', () => {
  it('names the keys the way people read them', () => {
    expect(comboOf('Control+K')).toEqual([['Ctrl', 'K']])
    expect(comboOf('n')).toEqual([['N']])
    expect(comboOf('Escape')).toEqual([['Esc']])
  })

  it('splits alternatives on spaces', () => {
    expect(comboOf('Control+Z Meta+Z')).toEqual([
      ['Ctrl', 'Z'],
      ['Cmd', 'Z'],
    ])
  })

  it('keeps a lone plus as the plus key', () => {
    expect(comboOf('+')).toEqual([['+']])
  })

  it('gives nothing for an empty value', () => {
    expect(comboOf('  ')).toEqual([])
  })
})

describe('tipName', () => {
  it('prefers the aria-label, then the title, then the text', () => {
    expect(tipName({ ariaLabel: 'Undo the move', title: 'x', text: 'Undo' })).toBe('Undo the move')
    expect(tipName({ ariaLabel: null, title: 'Keyboard shortcuts', text: '' })).toBe('Keyboard shortcuts')
    expect(tipName({ ariaLabel: null, title: null, text: '  New task ' })).toBe('New task')
  })

  it('drops the plus that marks an add button', () => {
    expect(tipName({ ariaLabel: null, title: null, text: '+ New task' })).toBe('New task')
  })

  it('gives nothing when the element has no name', () => {
    expect(tipName({ ariaLabel: '', title: '', text: ' ' })).toBe('')
  })
})

describe('SHORTCUTS', () => {
  const section = (title: string) => SHORTCUTS.find((g) => g.title === title)?.keys ?? []
  const has = (title: string, combo: string[][]) => section(title).some((k) => JSON.stringify(k.combo) === JSON.stringify(combo))

  it('tells how to draw a selection box on the Map', () => {
    expect(has('Map', [['Shift', 'Drag']])).toBe(true)
  })

  it('lists the Map mouse gestures', () => {
    expect(has('Map', [['Drag']])).toBe(true)
    expect(has('Map', [['Double-click']])).toBe(true)
    expect(has('Map', [['Alt']])).toBe(true)
    expect(has('Map', [['Wheel'], ['+'], ['−']])).toBe(true)
  })

  it('lists the task menu and the edit key for cards on every view', () => {
    expect(has('Task cards', [['Right-click'], ['Shift', 'F10']])).toBe(true)
    expect(has('Task cards', [['E']])).toBe(true)
  })

  it('lists the ways to add a task, and the task window and search keys', () => {
    expect(has('Adding a task', [['Enter']])).toBe(true)
    expect(has('Adding a task', [['Shift', 'Enter']])).toBe(true)
    expect(has('Adding a task', [['Ctrl', 'Enter']])).toBe(true)
    expect(has('Task window', [['Ctrl', 'Enter']])).toBe(true)
    expect(has('Search', [['↑'], ['↓']])).toBe(true)
  })

  it('describes every entry once within its section', () => {
    for (const { keys } of SHORTCUTS) expect(new Set(keys.map((k) => k.what)).size).toBe(keys.length)
  })
})
