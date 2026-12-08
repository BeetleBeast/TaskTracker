import { describe, expect, it } from 'vitest'
import { cardClickAction, cardKeyAction, isRepeatClick } from './card'

const both = { open: true, select: true }
const selectOnly = { open: false, select: true }
const openOnly = { open: true, select: false }
const neither = { open: false, select: false }

describe('cardKeyAction', () => {
  it('opens on Enter where the card can be opened', () => {
    expect(cardKeyAction('Enter', false, both)).toBe('open')
    expect(cardKeyAction('Enter', false, openOnly)).toBe('open')
  })

  it('selects on Enter where it cannot', () => {
    expect(cardKeyAction('Enter', false, selectOnly)).toBe('select')
  })

  it('selects on Space', () => {
    expect(cardKeyAction(' ', false, both)).toBe('select')
    expect(cardKeyAction(' ', false, selectOnly)).toBe('select')
  })

  it('takes a held key without acting again', () => {
    expect(cardKeyAction('Enter', true, selectOnly)).toBe('repeat')
    expect(cardKeyAction('Enter', true, both)).toBe('repeat')
    expect(cardKeyAction(' ', true, selectOnly)).toBe('repeat')
  })

  it('leaves alone what the card has no use for', () => {
    expect(cardKeyAction(' ', false, openOnly)).toBeNull()
    expect(cardKeyAction('Enter', false, neither)).toBeNull()
    expect(cardKeyAction(' ', true, neither)).toBeNull()
    expect(cardKeyAction('a', false, both)).toBeNull()
  })
})

describe('isRepeatClick', () => {
  it('is true from the second click of a double click on', () => {
    expect(isRepeatClick({ detail: 2 })).toBe(true)
    expect(isRepeatClick({ detail: 3 })).toBe(true)
  })

  it('is false for a single click and for a button pressed with the keyboard', () => {
    expect(isRepeatClick({ detail: 1 })).toBe(false)
    expect(isRepeatClick({ detail: 0 })).toBe(false)
  })
})

describe('cardClickAction', () => {
  const click = (more = {}) => ({ ctrlKey: false, metaKey: false, shiftKey: false, ...more })
  const both = { open: true, select: true }

  it('opens on a plain click', () => expect(cardClickAction(click(), both)).toBe('open'))

  it.each(['ctrlKey', 'metaKey', 'shiftKey'])('selects with %s', (key) => {
    expect(cardClickAction(click({ [key]: true }), both)).toBe('select')
  })

  it('adds or removes a tapped card while a finger is selecting', () => {
    expect(cardClickAction(click(), both, true)).toBe('toggle')
    expect(cardClickAction(click(), { open: true, select: false }, true)).toBe('open')
  })

  it('selects where there is nothing to open, and does nothing where there is neither', () => {
    expect(cardClickAction(click(), { open: false, select: true })).toBe('select')
    expect(cardClickAction(click(), { open: false, select: false })).toBeNull()
    expect(cardClickAction(click({ ctrlKey: true }), { open: true, select: false })).toBeNull()
  })
})

describe('cardKeyAction, E', () => {
  it('edits where the card can be edited', () => {
    const can = { open: true, select: true, edit: true }
    expect(cardKeyAction('e', false, can)).toBe('edit')
    expect(cardKeyAction('E', false, can)).toBe('edit')
    // A held key does nothing more.
    expect(cardKeyAction('e', true, can)).toBe('repeat')
  })

  it('is left alone where there is nothing to edit', () => {
    expect(cardKeyAction('e', false, { open: true, select: true })).toBeNull()
  })
})
