import { render } from 'svelte/server'
import { afterEach, describe, expect, it } from 'vitest'
import type { Group } from '../api/types'
import { offeredGroups } from '../lib/sharing'
import { data } from '../state/data.svelte'
import GroupChecks from './GroupChecks.svelte'

// Server rendering: the markup only. Typing and clicks need a browser.

const group = (id: number, name: string, parentId: number | null = null) => ({ id, name, parentId, color: null }) as Group
const html = (selected: number[]) => render(GroupChecks, { props: { selected } }).body
const before = data.groups

afterEach(() => {
  data.groups = before
})

describe('GroupChecks', () => {
  it('lists children indented under their parent, and counts the chosen ones', () => {
    data.groups = [group(1, 'Home'), group(2, 'Garden', 1), group(3, 'Work')]
    const body = html([2])
    const names = [...body.matchAll(/class="name[^"]*">([^<]*)</g)].map((m) => m[1])
    expect(names).toEqual(['Home', 'Garden', 'Work'])
    expect(body).toContain('title="Home / Garden" style="--depth: 1;"')
    expect(body).toContain('1 chosen')
    expect(body).toContain('>Clear<')
    expect(body).not.toContain('Find a group')
  })

  it('offers a search once there are more than six groups', () => {
    data.groups = Array.from({ length: 7 }, (_, i) => group(i + 1, `g${i + 1}`))
    const body = html([])
    expect(body).toContain('Find a group')
    expect(body).toContain('None chosen')
    expect(body).not.toContain('>Clear<')
  })

  it('The_group_picker_of_a_shared_task_offers_the_project_groups_and_your_own', () => {
    const shared = { role: 'member', ownerName: 'anna' }
    data.groups = [{ ...group(1, 'Project'), shared }, { ...group(2, 'Elsewhere'), shared }, group(3, 'Mine')]
    const body = render(GroupChecks, { props: { selected: [1], offered: offeredGroups({ access: 'member', groupIds: [1], projectIds: [1] }, data.groups) } }).body
    expect(body).toContain('title="Project"')
    expect(body).toContain('title="Mine"')
    expect(body).not.toContain('Elsewhere')
  })

  it('says when there are no groups', () => {
    data.groups = []
    expect(html([])).toContain('No groups yet.')
  })
})
