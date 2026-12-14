import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { createApi } from '../api/client'
import type { Group, Milestone } from '../api/types'
import { data } from './data.svelte'
import { filter, resetFilter } from './filter.svelte'
import {
  addMilestoneTask,
  closeGroup,
  deleteOpenGroup,
  deleteOpenMilestone,
  discardGroup,
  discardMilestone,
  groupEditor,
  milestoneEditor,
  openGroup,
  openMilestone,
  reachOpenMilestone,
  saveGroup,
  saveMilestone,
  setGroupArchived,
} from './manage.svelte'
import { drafts, popover } from './popover.svelte'
import { session } from './session.svelte'
import { statusNotice } from './status-changes.svelte'

const group = (extra: Partial<Group> = {}) =>
  ({ id: 1, name: 'Home', description: null, color: null, archived: false, parentId: null, links: [], taskCount: 0, version: 'AA', ...extra }) as Group

const milestone = (extra: Partial<Milestone> = {}) =>
  ({ id: 5, name: 'v1', kind: null, description: null, targetDate: null, status: 'Active', reachedAt: null, groupId: null, progressOverride: null, finishTaskId: null, version: 'BB', ...extra }) as Milestone

const json = (body: unknown, status = 200) =>
  new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } })

type Seen = { method: string; path: string; ifMatch: string | null; body: unknown }

/** An API holding one group and one milestone. `refuse` answers a write instead of the usual way. */
function stubApi(refuse?: (seen: Seen) => Response | undefined, server = { group: group(), milestone: milestone() }) {
  const writes: Seen[] = []
  const stub = async (req: Request) => {
    const url = new URL(req.url)
    const text = await req.clone().text()
    const seen: Seen = { method: req.method, path: url.pathname, ifMatch: req.headers.get('If-Match'), body: text ? JSON.parse(text) : undefined }
    if (req.method !== 'GET') {
      writes.push(seen)
      const refused = refuse?.(seen)
      if (refused) return refused
      if (req.method === 'DELETE') return new Response(null, { status: 204 })
      if (url.pathname.startsWith('/api/Groups')) return json((server.group = { ...server.group, ...(seen.body as object), version: 'A2' }))
      const reached = url.pathname.endsWith('/reach') ? { status: 'Reached' as const } : (seen.body as object)
      return json((server.milestone = { ...server.milestone, ...reached, version: 'B2' }))
    }
    if (url.pathname === '/api/Tasks') return json({ items: [], total: 0 })
    if (url.pathname === '/api/Groups') return json([server.group])
    if (url.pathname === '/api/Milestones') return json([server.milestone])
    return json(url.pathname.startsWith('/api/Groups') ? server.group : server.milestone)
  }
  return { client: createApi(stub as unknown as typeof fetch, 'http://localhost'), writes, server }
}

const refusal = (status: number, detail: string) => json({ title: 'No', detail }, status)

beforeEach(() => {
  vi.spyOn(console, 'error').mockImplementation(() => {})
  closeGroup()
  popover.open = null
  popover.opener = null
  data.groups = [group()]
  data.archivedGroups = []
  data.milestones = [milestone()]
  data.revision = 0
  session.needsLogin = false
  statusNotice.message = ''
  resetFilter()
})

afterEach(() => vi.restoreAllMocks())

describe('saveGroup', () => {
  it('sends the whole group with If-Match, closes and reloads', async () => {
    const { client, writes } = stubApi()
    await openGroup(1, null, client)
    groupEditor.form!.name = 'House'
    expect(await saveGroup(client)).toBe(true)
    expect(writes).toEqual([
      { method: 'PUT', path: '/api/Groups/1', ifMatch: '"AA"', body: { name: 'House', description: null, color: null, parentId: null, links: [], archived: false } },
    ])
    expect(popover.open).toBeNull()
    expect(data.revision).toBe(1)
  })

  it('keeps the window and says why when the name is taken', async () => {
    const detail = 'A group called "Work" already exists under the same parent.'
    const { client } = stubApi(() => refusal(409, detail))
    await openGroup(1, null, client)
    groupEditor.form!.name = 'Work'
    expect(await saveGroup(client)).toBe(false)
    expect(popover.open).toBe('editGroup')
    expect(groupEditor.problems).toEqual([`Could not save the group. ${detail}`])
  })

  it('shows the newer group under what was typed when it changed elsewhere', async () => {
    const api = stubApi(() => refusal(412, 'If-Match'))
    await openGroup(1, null, api.client)
    groupEditor.form!.name = 'House'
    api.server.group = group({ description: 'Theirs', version: 'ZZ' })
    expect(await saveGroup(api.client)).toBe(false)
    expect(groupEditor.changedElsewhere).toBe(true)
    expect(groupEditor.item!.version).toBe('ZZ')
    expect(groupEditor.form).toMatchObject({ name: 'House', description: 'Theirs' })
  })

  it('keeps what was typed for the next time the group is opened', async () => {
    const { client, writes } = stubApi()
    await openGroup(1, null, client)
    groupEditor.form!.name = 'Half typed'
    closeGroup()
    await openGroup(1, null, client)
    expect(groupEditor.form!.name).toBe('Half typed')
    expect(writes).toEqual([])
    discardGroup()
  })
})

describe('setGroupArchived', () => {
  it('archives with the other fields and takes the group out of the filter', async () => {
    const { client, writes } = stubApi()
    filter.groupIds = [1]
    drafts.task.groupIds = [1]
    await openGroup(1, null, client)
    await setGroupArchived(true, client)
    expect(writes[0].body).toMatchObject({ name: 'Home', archived: true })
    expect(filter.groupIds).toEqual([])
    expect(drafts.task.groupIds).toEqual([])
    expect(statusNotice.message).toContain('Archived “Home”')
    expect(data.archivedGroups.map((g) => g.id)).toEqual([1])
  })
})

describe('deleteOpenGroup', () => {
  it('deletes with If-Match', async () => {
    const { client, writes } = stubApi()
    await openGroup(1, null, client)
    expect(await deleteOpenGroup(client)).toBe(true)
    expect(writes[0]).toMatchObject({ method: 'DELETE', path: '/api/Groups/1', ifMatch: '"AA"' })
    expect(statusNotice.message).toBe('Deleted “Home”.')
  })

  it('stays open with the reason when refused', async () => {
    const detail = 'Take its tasks out of the group first, or archive the group instead.'
    const { client } = stubApi(() => refusal(409, detail))
    await openGroup(1, null, client)
    expect(await deleteOpenGroup(client)).toBe(false)
    expect(popover.open).toBe('editGroup')
    expect(groupEditor.problems).toEqual([`Could not delete the group. ${detail}`])
  })

  it('says the group is gone on a 404', async () => {
    const { client } = stubApi(() => json({}, 404))
    await openGroup(1, null, client)
    await deleteOpenGroup(client)
    expect(groupEditor.problems).toEqual(['This group no longer exists.'])
    expect(groupEditor.item).toBeNull()
  })
})

describe('addMilestoneTask', () => {
  it('puts the task in the milestone group when the project is another account', async () => {
    data.groups = [group({ shared: { role: 'coOwner', ownerName: 'anna' } })]
    const api = stubApi(undefined, { group: data.groups[0], milestone: milestone({ groupId: 1 }) })
    data.milestones = [api.server.milestone]
    await openMilestone(5, null, api.client)
    await addMilestoneTask('new', api.client)
    expect(api.writes[0].body).toEqual({ title: 'new', milestoneId: 5, groupIds: [1] })
  })

  it('leaves your own task out of any group', async () => {
    const api = stubApi(undefined, { group: group(), milestone: milestone({ groupId: 1 }) })
    data.milestones = [api.server.milestone]
    await openMilestone(5, null, api.client)
    await addMilestoneTask('new', api.client)
    expect(api.writes[0].body).toEqual({ title: 'new', milestoneId: 5 })
  })
})

describe('milestones', () => {
  it('saves every field with If-Match', async () => {
    const { client, writes } = stubApi()
    await openMilestone(5, null, client)
    milestoneEditor.form!.description = 'First release'
    milestoneEditor.form!.progressOverride = 30
    await saveMilestone(client)
    expect(writes[0]).toEqual({
      method: 'PUT',
      path: '/api/Milestones/5',
      ifMatch: '"BB"',
      body: { name: 'v1', kind: null, description: 'First release', targetDate: null, status: 'Active', groupId: null, progressOverride: 30, finishTaskId: null },
    })
  })

  it('saves typed changes first, then reaches with the new version and the chosen target', async () => {
    const { client, writes } = stubApi()
    await openMilestone(5, null, client)
    milestoneEditor.form!.name = 'v1.0'
    expect(await reachOpenMilestone(6, client)).toBe(true)
    expect(writes.map((w) => [w.method, w.path, w.ifMatch])).toEqual([
      ['PUT', '/api/Milestones/5', '"BB"'],
      ['POST', '/api/Milestones/5/reach', '"B2"'],
    ])
    expect(writes[1].body).toEqual({ moveOpenTasksTo: 6 })
    expect(statusNotice.message).toBe('Reached “v1.0”.')
  })

  it('sends no body when there is nowhere to move to', async () => {
    const { client, writes } = stubApi()
    await openMilestone(5, null, client)
    await reachOpenMilestone(null, client)
    expect(writes).toHaveLength(1)
    expect(writes[0].body).toBeUndefined()
  })

  it('explains a refused reach without the words of the request', async () => {
    const { client } = stubApi(() => refusal(409, 'Pass moveOpenTasksTo in the body.'))
    await openMilestone(5, null, client)
    expect(await reachOpenMilestone(null, client)).toBe(false)
    expect(milestoneEditor.problems).toEqual(['Could not mark it Reached. Check where its open tasks go, then try again.'])
  })

  it('gives the reason of the save when the save before a reach is refused', async () => {
    const detail = 'A group can have only one Active milestone.'
    const { client, writes } = stubApi((seen) => (seen.method === 'PUT' ? refusal(409, detail) : undefined))
    await openMilestone(5, null, client)
    milestoneEditor.form!.name = 'v1.1'
    expect(await reachOpenMilestone(null, client)).toBe(false)
    expect(writes).toHaveLength(1)
    expect(milestoneEditor.problems).toEqual([`Could not mark it Reached. ${detail}`])
    discardMilestone()
  })

  it('stays open with the reason when a delete is refused', async () => {
    const detail = 'Move its tasks to another milestone, or take them off it, first.'
    const { client } = stubApi(() => refusal(409, detail))
    filter.milestoneId = 5
    await openMilestone(5, null, client)
    await deleteOpenMilestone(client)
    expect(milestoneEditor.problems).toEqual([`Could not delete the milestone. ${detail}`])
    expect(filter.milestoneId).toBe(5)
  })

  it('takes a deleted milestone out of the filter', async () => {
    const { client } = stubApi()
    filter.milestoneId = 5
    await openMilestone(5, null, client)
    await deleteOpenMilestone(client)
    expect(filter.milestoneId).toBeNull()
    expect(popover.open).toBeNull()
  })

  it('goes to the sign-in screen on a 401, keeping the window', async () => {
    const { client } = stubApi(() => new Response(null, { status: 401 }))
    await openMilestone(5, null, client)
    await deleteOpenMilestone(client)
    expect(session.needsLogin).toBe(true)
    expect(popover.open).toBe('editMilestone')
  })
})
