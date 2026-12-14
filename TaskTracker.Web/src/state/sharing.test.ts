import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createApi } from '../api/client'
import type { Group, Milestone, Task } from '../api/types'
import { canDelete, canManage, offeredGroups, offeredMilestones, parentsFor } from '../lib/sharing'
import { data } from './data.svelte'
import { filter, resetFilter } from './filter.svelte'
import { popover } from './popover.svelte'
import { addMember, handOverTo, leaveProject, openSharing, removePerson, sharing } from './sharing.svelte'
import { statusNotice } from './status-changes.svelte'

const group = (id: number, name: string, extra: Partial<Group> = {}) =>
  ({ id, name, description: null, color: null, archived: false, parentId: null, links: [], taskCount: 0, version: 'AA', ...extra }) as Group

const theirs = (role: 'member' | 'coOwner', ownerName = 'anna') => ({ shared: { role, ownerName } })
const own = { shared: { role: 'owner', ownerName: 'me' } }

const json = (body: unknown, status = 200) =>
  new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } })

/** An API with one project of anna's that bert, the person signed in, is in. */
function stubApi() {
  const writes: string[] = []
  let members = [{ id: 'b', username: 'bert', coOwner: true }]
  let groups = [group(1, 'Project', theirs('coOwner')), group(9, 'Mine')]
  const stub = async (req: Request) => {
    const path = new URL(req.url).pathname
    if (req.method !== 'GET') writes.push(`${req.method} ${path}`)
    if (path === '/api/account/username') return json({ username: 'bert' })
    if (path === '/api/groups/1/owner') return new Response(null, { status: 204 })
    if (path === '/api/groups/1/members') {
      if (req.method === 'PUT') members = [...members, { id: 'c', username: 'carol', coOwner: false }]
      return json({ owner: { id: 'a', username: 'anna' }, members })
    }
    if (path.startsWith('/api/groups/1/members/')) {
      const gone = path.split('/').at(-1)
      members = members.filter((m) => m.id !== gone)
      if (gone === 'b') groups = [group(9, 'Mine')]
      return new Response(null, { status: 204 })
    }
    if (path === '/api/Groups') return json(groups)
    return json([])
  }
  return { client: createApi(stub as unknown as typeof fetch, 'http://localhost'), writes }
}

beforeEach(() => {
  vi.spyOn(console, 'error').mockImplementation(() => {})
  resetFilter()
  data.groups = []
  data.archivedGroups = []
  data.milestones = []
  data.revision = 0
})

describe('sharing', () => {
  it('Adding_and_removing_members_reloads_the_groups', async () => {
    const { client, writes } = stubApi()
    await openSharing(1, client)
    expect(sharing.people?.members.map((m) => m.username)).toEqual(['bert'])
    expect(sharing.me).toBe('bert')

    expect(await addMember('carol', false, client)).toBe(true)
    expect(data.groups.map((g) => g.name)).toEqual(['Project', 'Mine'])
    expect(data.revision).toBe(1)
    expect(sharing.people?.members.map((m) => m.username)).toEqual(['bert', 'carol'])

    await removePerson('c', client)
    expect(data.revision).toBe(2)
    expect(sharing.people?.members.map((m) => m.username)).toEqual(['bert'])
    expect(writes).toEqual(['PUT /api/groups/1/members', 'DELETE /api/groups/1/members/c'])
  })

  it('leaving takes the project off the screen and out of the filter', async () => {
    const { client } = stubApi()
    data.groups = [group(1, 'Project', theirs('coOwner')), group(9, 'Mine')]
    filter.groupIds = [1, 9]
    await openSharing(1, client)

    await leaveProject(client)

    expect(data.groups.map((g) => g.name)).toEqual(['Mine'])
    expect(filter.groupIds).toEqual([9])
    expect(sharing.groupId).toBeNull()
  })

  it('handing over closes the window, whose group is now another owner’s', async () => {
    const { client, writes } = stubApi()
    data.groups = [group(1, 'Project', own)]
    popover.open = 'editGroup'
    await openSharing(1, client)

    expect(await handOverTo('b', client)).toBe(true)

    expect(writes).toEqual(['POST /api/groups/1/owner'])
    expect(popover.open).toBeNull()
    expect(statusNotice.message).toBe('Handed “Project” over to bert.')
  })

  it('A_member_may_not_delete_or_manage', () => {
    expect(canDelete({ access: 'member' })).toBe(false)
    expect(canDelete({ access: 'coOwner' })).toBe(true)
    expect(canDelete({})).toBe(true)
    expect(canManage(group(1, 'p', theirs('member')))).toBe(false)
    expect(canManage(group(1, 'p', theirs('coOwner')))).toBe(true)
    expect(canManage(group(1, 'p'))).toBe(true)
  })

  const all = [
    group(1, 'Project', theirs('member')),
    group(2, 'Sub', { parentId: 1, ...theirs('member') }),
    group(3, 'Other project', theirs('member')),
    group(8, 'My shared', own),
    group(9, 'My private'),
  ]
  const names = (groups: Group[]) => groups.map((g) => g.name)

  it('offers a task of another account only its project and your own private groups', () => {
    const task = { access: 'member', groupIds: [2, 9] } as unknown as Task
    expect(names(offeredGroups(task, all))).toEqual(['Project', 'Sub', 'My private'])
  })

  it('offers a task of your own nothing of another account', () => {
    const task = { groupIds: [] } as unknown as Task
    expect(names(offeredGroups(task, all))).toEqual(['My shared', 'My private'])
  })

  it('offers a task of another account the milestones of its project only', () => {
    const milestones = [{ id: 1, groupId: 2 }, { id: 2, groupId: 3 }, { id: 3, groupId: 9 }, { id: 4, groupId: null }] as Milestone[]
    expect(offeredMilestones({ access: 'member', groupIds: [1] }, milestones, all).map((m) => m.id)).toEqual([1])
    expect(offeredMilestones({ groupIds: [] }, milestones, all).map((m) => m.id)).toEqual([3, 4])
  })

  it('offers parents the server will accept', () => {
    const choices = all.map((g) => ({ id: g.id, label: g.name }))
    const under = (of: Group) => parentsFor(of, choices, all).map((c) => c.label)
    expect(under(group(20, 'mine'))).toEqual(['My shared', 'My private'])
    expect(under(all[1])).toEqual(['Project', 'Sub'])
    expect(under(all[3])).toEqual(['My private'])
  })
})
