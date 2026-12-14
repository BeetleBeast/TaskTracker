import { render } from 'svelte/server'
import { afterEach, beforeEach, describe, expect, it } from 'vitest'
import type { Group } from '../api/types'
import { data } from '../state/data.svelte'
import { sharing } from '../state/sharing.svelte'
import Sharing from './Sharing.svelte'

const group = (role: 'owner' | 'coOwner' | 'member') =>
  ({ id: 1, name: 'Holiday', parentId: null, shared: { role, ownerName: 'anna' } }) as unknown as Group

function show(role: 'owner' | 'coOwner' | 'member', me: string) {
  data.groups = [group(role)]
  return render(Sharing, { props: { group: group(role) } }).body.replace(/<!--[^>]*-->/g, '')
}

beforeEach(() => {
  Object.assign(sharing, {
    groupId: 1,
    me: '',
    busy: false,
    problem: '',
    people: {
      owner: { id: 'a', username: 'anna' },
      members: [
        { id: 'b', username: 'bert', coOwner: false },
        { id: 'c', username: 'carol', coOwner: true },
      ],
    },
  })
})

afterEach(() => {
  Object.assign(sharing, { groupId: null, people: null, me: '' })
  data.groups = []
})

describe('the People of a shared group', () => {
  it('gives the owner one role menu a person, and no second button naming a role', () => {
    sharing.me = 'anna'
    const body = show('owner', 'anna')
    expect(body).toContain('aria-label="Role of bert"')
    expect(body).toContain('aria-label="Role of carol"')
    expect(body).not.toContain('Make co-owner')
    expect(body).not.toContain('Make member')
    expect(body).not.toContain('Make owner')
  })

  it('has the owner pick the role of a new person from a menu, not a checkbox', () => {
    sharing.me = 'anna'
    const body = show('owner', 'anna')
    expect(body).toContain('aria-label="Username of the person to add"')
    expect(body).toContain('aria-label="Role of the person to add"')
    expect(body).not.toContain('type="checkbox"')
  })

  it('lets a co-owner remove members only, and choose no role', () => {
    data.groups = []
    sharing.me = 'carol'
    const body = show('coOwner', 'carol')
    expect(body).toContain('aria-label="Username of the person to add"')
    expect(body).not.toContain('aria-label="Role of')
    expect(body).toContain('aria-label="Remove bert"')
    expect(body).not.toContain('aria-label="Remove carol"')
  })

  it('only shows a member who is in it', () => {
    sharing.me = 'bert'
    const body = show('member', 'bert')
    expect(body).toContain('carol')
    expect(body).not.toContain('<input')
    expect(body).not.toContain('aria-label="Remove')
    expect(body).toContain('Leave this project')
  })
})
