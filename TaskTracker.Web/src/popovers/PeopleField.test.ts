import { render } from 'svelte/server'
import { describe, expect, it } from 'vitest'
import PeopleField from './PeopleField.svelte'

const show = (value: string, names: string[], searched = value) =>
  render(PeopleField, { props: { value, names, searched, onsearch: () => {} } }).body

describe('PeopleField', () => {
  it('lists the names found as choices of the field, the first one highlighted', () => {
    const body = show('car', ['carl', 'carol'])
    expect(body).toContain('role="combobox"')
    expect(body).toContain('aria-expanded="true"')
    expect(body).toContain('role="listbox"')
    expect(body.match(/role="option"/g)).toHaveLength(2)
    expect(body).toMatch(/aria-selected="true"[^>]*>(<!--[^>]*-->)*carl/)
  })

  it('says so when nobody matches', () => {
    expect(show('zzz', [])).toContain('Nobody to add matches “zzz”.')
  })

  it('stays closed before the answer and for one letter', () => {
    for (const body of [show('zzz', [], ''), show('c', ['carl'])]) {
      expect(body).toContain('aria-expanded="false"')
      expect(body).not.toContain('role="listbox"')
      expect(body).not.toContain('Nobody to add')
    }
  })
})
