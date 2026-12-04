import { describe, expect, it } from 'vitest'
import { comboOf } from './shortcuts'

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
