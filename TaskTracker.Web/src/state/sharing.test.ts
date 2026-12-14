import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createApi } from '../api/client'
import type { Group, Milestone, Task } from '../api/types'
import {
  canDelete,
  canManage,
  groupsForNew,
  moveTargets,
  newTask,
  offeredGroups,
  offeredMilestones,
  offeredToAll,
  parentsFor,
  sameOwner,
} from '../lib/sharing'
import { data } from './data.svelte'
import { filter, resetFilter } from './filter.svelte'
import { popover } from './popover.svelte'
import { addMember, findPeople, handOverTo, leaveProject, openSharing, peopleSearch, removePerson, sharing } from './sharing.svelte'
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
    const task = { access: 'member', groupIds: [2, 9], projectIds: [1] } as unknown as Task
    expect(names(offeredGroups(task, all))).toEqual(['Project', 'Sub', 'My private'])
  })

  it('offers a task of your own nothing of another account', () => {
    const task = { groupIds: [] } as unknown as Task
    expect(names(offeredGroups(task, all))).toEqual(['My shared', 'My private'])
  })

  it('offers a task of another account the milestones of its project only', () => {
    const milestones = [{ id: 1, groupId: 2 }, { id: 2, groupId: 3 }, { id: 3, groupId: 9 }, { id: 4, groupId: null }] as Milestone[]
    expect(offeredMilestones({ access: 'member', groupIds: [1], projectIds: [1] }, milestones, all).map((m) => m.id)).toEqual([1])
    expect(offeredMilestones({ groupIds: [] }, milestones, all).map((m) => m.id)).toEqual([3, 4])
  })

  it('offers a subtask in no group of its own only the project its parent is in', () => {
    const subtask = { access: 'member', groupIds: [], projectIds: [1] } as unknown as Task
    expect(names(offeredGroups(subtask, all))).toEqual(['Project', 'Sub', 'My private'])
    const milestones = [{ id: 1, groupId: 2 }, { id: 2, groupId: 3 }] as Milestone[]
    expect(offeredMilestones(subtask, milestones, all).map((m) => m.id)).toEqual([1])
  })

  it('offers several tasks only the groups every one of them may take', () => {
    const mine = { groupIds: [] } as unknown as Task
    const shared = { access: 'member', groupIds: [], projectIds: [1] } as unknown as Task
    const names_ = (tasks: Task[]) => names(all.filter((g) => offeredToAll(tasks, all).has(g.id)))
    expect(names_([shared])).toEqual(['Project', 'Sub', 'My private'])
    expect(names_([shared, mine])).toEqual(['My private'])
    expect(names_([])).toEqual(names(all))
  })

  it('lets a task wait only for tasks of the same owner', () => {
    const groups = [group(1, 'Anna one', theirs('member')), group(2, 'Anna two', theirs('member')), group(3, 'Carl', theirs('member', 'carl'))]
    const annas = { access: 'member', groupIds: [], projectIds: [1] } as unknown as Task
    const other = (access: string | undefined, projectIds: number[]) => ({ access, groupIds: [], projectIds }) as unknown as Task
    expect(sameOwner(annas, other('member', [2]), groups)).toBe(true)
    expect(sameOwner(annas, other('member', [3]), groups)).toBe(false)
    expect(sameOwner(annas, other(undefined, []), groups)).toBe(false)
    expect(sameOwner(other(undefined, []), other('owner', [8]), groups)).toBe(true)
    expect(sameOwner(other(undefined, []), annas, groups)).toBe(false)
  })

  it('narrows a new task to where the chosen groups put it', () => {
    const milestones = [{ id: 1, groupId: 2 }, { id: 2, groupId: 3 }, { id: 3, groupId: 9 }] as Milestone[]
    const offered = (chosen: number[]) => ({
      groups: names(groupsForNew(chosen, all)),
      milestones: offeredMilestones(newTask(chosen, all), milestones, all).map((m) => m.id),
    })
    expect(offered([])).toEqual({ groups: names(all), milestones: [3] })
    expect(offered([9])).toEqual({ groups: names(all), milestones: [3] })
    expect(offered([2])).toEqual({ groups: ['Project', 'Sub', 'My private'], milestones: [1] })
    expect(offered([8])).toEqual({ groups: ['My shared', 'My private'], milestones: [3] })
  })

  it('moves open tasks on within the milestone project only', () => {
    const milestones = [{ id: 1, groupId: 1 }, { id: 2, groupId: 2 }, { id: 3, groupId: 3 }, { id: 4, groupId: 9 }] as Milestone[]
    const targets = (from: number) => moveTargets(milestones[from], milestones, all).map((m) => m.id)
    expect(targets(0)).toEqual([1, 2])
    expect(targets(3)).toEqual([4])
  })

  it('offers parents the server will accept', () => {
    const choices = all.map((g) => ({ id: g.id, label: g.name }))
    const under = (of: Group) => parentsFor(of, choices, all).map((c) => c.label)
    expect(under(group(20, 'mine'))).toEqual(['My shared', 'My private'])
    expect(under(all[1])).toEqual(['Project', 'Sub'])
    expect(under(all[3])).toEqual(['My private'])
  })
})

describe('finding somebody to add', () => {
  /** Answers each search with the names given for it, when released. */
  function searchApi(found: Record<string, string[]>) {
    const asked: string[] = []
    const waiting: (() => void)[] = []
    const stub = async (req: Request) => {
      const url = new URL(req.url)
      if (url.pathname.endsWith('/candidates')) {
        const text = url.searchParams.get('search')!
        asked.push(`${url.pathname} ${text}`)
        await new Promise<void>((done) => waiting.push(done))
        return json(found[text] ?? [])
      }
      if (url.pathname === '/api/account/username') return json({ username: 'bert' })
      return json({ owner: { id: 'a', username: 'anna' }, members: [] })
    }
    const release = async (index: number) => {
      await vi.waitFor(() => expect(waiting.length).toBeGreaterThan(index))
      waiting[index]()
    }
    return { client: createApi(stub as unknown as typeof fetch, 'http://localhost'), asked, release }
  }

  beforeEach(() => Object.assign(sharing, { groupId: null, people: null, problem: '' }))

  it('asks for the open group and keeps the names', async () => {
    const { client, asked, release } = searchApi({ ca: ['carl', 'carol'] })
    await openSharing(1, client)

    const search = findPeople(' ca ', client)
    await release(0)
    await search

    expect(asked).toEqual(['/api/groups/1/members/candidates ca'])
    expect(peopleSearch.names).toEqual(['carl', 'carol'])
    expect(peopleSearch.searched).toBe('ca')
  })

  it('asks nothing for one letter', async () => {
    const { client, asked } = searchApi({})
    await openSharing(1, client)

    await findPeople('c', client)

    expect(asked).toEqual([])
    expect(peopleSearch.names).toEqual([])
  })

  it('ignores an answer to text that is no longer typed', async () => {
    const { client, release } = searchApi({ ca: ['carl', 'carol'], car: ['carl'] })
    await openSharing(1, client)

    const first = findPeople('ca', client)
    const second = findPeople('car', client)
    await release(1)
    await second
    await release(0)
    await first

    expect(peopleSearch.names).toEqual(['carl'])
    expect(peopleSearch.searched).toBe('car')
  })

  it('forgets the names with another group', async () => {
    const { client, release } = searchApi({ ca: ['carl'] })
    await openSharing(1, client)
    const search = findPeople('ca', client)
    await release(0)
    await search

    await openSharing(2, client)

    expect(peopleSearch.names).toEqual([])
    expect(peopleSearch.searched).toBe('')
  })
})
