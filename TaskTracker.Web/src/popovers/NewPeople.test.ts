import { render } from 'svelte/server'
import { afterEach, beforeEach, describe, expect, it } from 'vitest'
import type { Group } from '../api/types'
import { data } from '../state/data.svelte'
import { clearDraft, drafts } from '../state/popover.svelte'
import { session } from '../state/session.svelte'
import AddGroupPopover from './AddGroupPopover.svelte'

const html = () => render(AddGroupPopover).body.replace(/<!--.*?-->/g, '')

beforeEach(() => {
  clearDraft('group')
  session.accountsOn = true
})

afterEach(() => {
  session.accountsOn = false
  data.groups = []
})

describe('People in the Add group form', () => {
  it('is there with accounts on', () => {
    expect(html()).toContain('>People<')
    expect(html()).toContain('Find by username')
  })

  it('is not there without accounts', () => {
    session.accountsOn = false
    expect(html()).not.toContain('>People<')
  })

  it('is not there inside a shared project', () => {
    data.groups = [{ id: 3, name: 'Holiday', parentId: null, shared: { role: 'owner' } }] as unknown as Group[]
    drafts.group.parentId = 3
    expect(html()).not.toContain('>People<')
  })

  it('lists who will be added, with their role and a way to take them off', () => {
    drafts.group.members = [
      { username: 'anna', coOwner: false },
      { username: 'bert', coOwner: true },
    ]
    const body = html()
    expect(body).toMatch(/anna.*Member.*bert.*Co-owner/s)
    expect(body).toContain('aria-label="Remove anna"')
  })
})
