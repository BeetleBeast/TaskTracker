import { render } from 'svelte/server'
import { afterEach, describe, expect, it } from 'vitest'
import type { Group } from '../api/types'
import { groupFormOf } from '../lib/manage'
import { data } from '../state/data.svelte'
import { groupEditor } from '../state/manage.svelte'
import { session } from '../state/session.svelte'
import EditGroupPopover from './EditGroupPopover.svelte'

const group = (shared?: Group['shared']) =>
  ({ id: 1, name: 'Party', description: 'Saturday', color: null, archived: false, parentId: null, links: [], taskCount: 0, version: 'AA', shared }) as unknown as Group

function show(shared?: Group['shared']) {
  data.groups = [group(shared)]
  Object.assign(groupEditor, { id: 1, item: group(shared), form: groupFormOf(group(shared)), loading: false })
  return render(EditGroupPopover).body
}

afterEach(() => {
  Object.assign(groupEditor, { id: null, item: null, form: null })
  data.groups = []
  session.accountsOn = false
})

describe('EditGroupPopover of a shared group', () => {
  it('gives a member nothing to edit', () => {
    session.accountsOn = true
    const body = show({ role: 'member', ownerName: 'anna' })
    expect(body).toContain('Party')
    expect(body).toContain('Saturday')
    expect(body).toContain('Shared by anna')
    expect(body).not.toMatch(/<(input|textarea)\b/)
    expect(body).not.toContain('Delete')
    expect(body).not.toContain('Archive')
  })

  it('lets a co-owner rename it but not move or delete it', () => {
    session.accountsOn = true
    const body = show({ role: 'coOwner', ownerName: 'anna' })
    expect(body).toContain('aria-label="Group name"')
    expect(body).not.toContain('Top level')
    expect(body).not.toContain('Delete')
  })

  it('keeps People above the buttons, and Save still saves the fields', () => {
    session.accountsOn = true
    data.groups = [group()]
    Object.assign(groupEditor, { id: 1, item: group(), form: { ...groupFormOf(group()), name: 'Feast' }, loading: false })
    const body = render(EditGroupPopover).body
    expect(body.indexOf('People')).toBeLessThan(body.indexOf('Delete…'))
    const form = body.match(/<form[^>]*id="([^"]+)"/)![1]
    expect(body).toMatch(new RegExp(`<button type="submit" form="${form}"`))
  })

  it('offers sharing only with accounts on', () => {
    expect(show()).not.toContain('People')
    session.accountsOn = true
    expect(show()).toContain('People')
  })
})
