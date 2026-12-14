import { render } from 'svelte/server'
import { afterEach, describe, expect, it } from 'vitest'
import type { Group, Task } from '../api/types'
import { data } from '../state/data.svelte'
import { map } from '../state/map.svelte'
import { selected } from '../state/selection.svelte'
import { view } from '../state/view.svelte'
import AddToGroupPopover from './AddToGroupPopover.svelte'

// Server rendering: the markup only. Typing and clicks need a browser.

const theirs = { role: 'member', ownerName: 'anna' }
const group = (id: number, name: string, shared?: typeof theirs) => ({ id, name, parentId: null, color: null, shared }) as Group
const before = { groups: data.groups, view: view.current }

afterEach(() => {
  data.groups = before.groups
  view.current = before.view
  selected.clear()
  map.tasks.clear()
})

describe('AddToGroupPopover', () => {
  it('offers a task of another account its project and your private groups only', () => {
    data.groups = [group(1, 'Project', theirs), group(2, 'Elsewhere', theirs), group(3, 'Mine')]
    view.current = 'groups'
    map.tasks.set(5, { id: 5, title: 't', access: 'member', groupIds: [1], projectIds: [1] } as Task)
    selected.add(5)

    const body = render(AddToGroupPopover).body

    expect(body).toContain('Project')
    expect(body).toContain('Mine')
    expect(body).not.toContain('Elsewhere')
  })
})
