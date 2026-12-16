import { describe, expect, it } from 'vitest'
import type { Group } from '../api/types'
import { offersPeople, withPerson } from './new-people'

describe('withPerson', () => {
  const anna = { username: 'anna', coOwner: false }

  it('adds the name without the spaces around it', () => {
    expect(withPerson([anna], ' bert ', true)).toEqual([anna, { username: 'bert', coOwner: true }])
  })

  it('ignores a blank name', () => {
    expect(withPerson([anna], '   ', false)).toEqual([anna])
  })

  it('takes the newer role for the same person, whatever the capitals', () => {
    expect(withPerson([anna], 'Anna', true)).toEqual([{ username: 'Anna', coOwner: true }])
  })
})

describe('offersPeople', () => {
  const groups = [{ id: 1, shared: { role: 'owner' } }, { id: 2 }] as unknown as Group[]

  it('is for a group of your own, with accounts on', () => {
    expect(offersPeople(true, null, groups)).toBe(true)
    expect(offersPeople(true, 2, groups)).toBe(true)
  })

  it('is not there without accounts, or inside a shared project', () => {
    expect(offersPeople(false, null, groups)).toBe(false)
    expect(offersPeople(true, 1, groups)).toBe(false)
  })
})
