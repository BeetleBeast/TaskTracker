import { describe, expect, it } from 'vitest'
import { comboOf, tipName } from './shortcuts'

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
