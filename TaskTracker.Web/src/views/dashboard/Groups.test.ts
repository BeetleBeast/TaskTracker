import { render } from 'svelte/server'
import { afterEach, describe, expect, it } from 'vitest'
import type { Group } from '../../api/types'
import { data } from '../../state/data.svelte'
import Groups from './Groups.svelte'

const group = (id: number, name: string, shared?: Group['shared']) =>
  ({ id, name, parentId: null, color: null, taskCount: 0, shared }) as Group

afterEach(() => void (data.groups = []))

describe('Groups', () => {
  it('A_shared_group_shows_whose_it_is', () => {
    data.groups = [
      group(1, 'Party', { role: 'member', ownerName: 'anna' }),
      group(2, 'Trip', { role: 'owner', ownerName: 'me' }),
      group(3, 'Home'),
    ]
    const body = render(Groups, { props: { taskCounts: null } }).body.replace(/<!--[^>]*-->/g, '')
    expect(body).toMatch(/Party[\s\S]{0,80}anna/)
    expect(body).toMatch(/Trip[\s\S]{0,80}shared/)
    expect(body.slice(body.indexOf('Home'), body.indexOf('Party'))).not.toContain('shared')
  })
})
