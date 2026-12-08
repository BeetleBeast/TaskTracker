import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createApi } from '../api/client'
import type { Group, Task } from '../api/types'
import { overlaps } from '../lib/group-map/geometry'
import { data } from './data.svelte'
import { addToGroups, changes, removeFromGroup, removeFromGroups, undoChange } from './group-changes.svelte'
import { ensureStats, initMap, map, reset, retidy } from './map.svelte'
import { session } from './session.svelte'
import { undo } from './undo.svelte'

const group = (id: number, name: string, parentId: number | null = null) =>
  ({ id, name, parentId, taskCount: 1, archived: false }) as Group

const task = (id: number, groupIds: number[], version = `V${id}`) =>
  ({ id, groupIds, version, createdAt: `2026-01-01T00:00:0${id}` }) as Task

const json = (body: unknown, status = 200) =>
  new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } })

type Put = { id: number; ifMatch: string | null; groupIds: number[] }

/** Saves each group list with a new version; `statusOf` can refuse one. */
function server(statusOf: (id: number) => number = () => 200) {
  const puts: Put[] = []
  let saves = 0
  const stub = async (req: Request) => {
    if (req.method === 'GET') return json({ items: [], total: 0 })
    const id = Number(new URL(req.url).pathname.split('/')[3])
    const { groupIds } = (await req.clone().json()) as { groupIds: number[] }
    puts.push({ id, ifMatch: req.headers.get('If-Match'), groupIds })
    await new Promise((resolve) => setTimeout(resolve, 1))
    const status = statusOf(id)
    return status === 200 ? json(task(id, groupIds, `s${++saves}`)) : json({ title: 'No' }, status)
  }
  return { client: createApi(stub as unknown as typeof fetch, 'http://localhost'), puts }
}

beforeEach(() => {
  undo.entries.length = 0
  changes.busy = false
  changes.message = ''
  changes.undoable = false
  session.needsLogin = false
  map.tasks.clear()
  data.groups = [group(1, 'coding'), group(2, 'home')]
  data.archivedGroups = []
})

describe('removeFromGroups', () => {
  it('takes the group from the tasks directly in it, and can be undone', async () => {
    const { client, puts } = server()

    await removeFromGroups([task(1, [1, 2]), task(2, [2]), task(3, [1])], 2, client)

    expect(puts.map((p) => [p.id, p.groupIds]).sort()).toEqual([[1, [1]], [2, []]])
    expect(changes).toMatchObject({ busy: false, message: 'Removed home from 2 tasks.', undoable: true })

    puts.length = 0
    await undoChange(client)
    expect(puts.map((p) => [p.id, p.groupIds]).sort()).toEqual([[1, [1, 2]], [2, [2]]])
  })

  it('says how many changed elsewhere', async () => {
    const { client } = server((id) => (id === 2 ? 412 : 200))
    await removeFromGroups([task(1, [2]), task(2, [2])], 2, client)
    expect(changes.message).toBe('Removed home from 1 task. 1 changed elsewhere and was skipped.')
  })
})

describe('addToGroups', () => {
  it('sends the old groups plus the new one, records the undo and refreshes', async () => {
    const { client, puts } = server()
    const before = task(1, [1])
    map.tasks.set(1, before)
    const revision = data.revision

    await addToGroups([before], [2], client)

    expect(puts).toEqual([{ id: 1, ifMatch: '"V1"', groupIds: [1, 2] }])
    expect(changes).toMatchObject({ busy: false, message: 'Added home to 1 task.', undoable: true })
    expect(undo.entries).toHaveLength(1)
    expect(undo.entries[0].changes).toEqual([{ id: 1, previousGroupIds: [1], version: 's1' }])
    // The map has the new version before the reload, so a second drop is not refused.
    expect(map.tasks.get(1)!.version).toBe('s1')
    expect(data.revision).toBe(revision + 1)
  })

  it('sends nothing and refreshes nothing for a group the tasks are in', async () => {
    const { client, puts } = server()
    const revision = data.revision

    await addToGroups([task(1, [2])], [2], client)

    expect(puts).toEqual([])
    expect(changes).toMatchObject({ message: 'Nothing was added to home. 1 already had it.', undoable: false })
    expect(undo.entries).toEqual([])
    expect(data.revision).toBe(revision)
  })

  it('names only the groups some task lacked', async () => {
    const { client } = server()
    await addToGroups([task(1, [1])], [1, 2], client)
    expect(changes.message).toBe('Added home to 1 task.')
  })

  it('counts a task in a nested group as being in the parent', async () => {
    data.groups = [group(1, 'coding'), group(2, 'home'), group(3, 'svelte', 1)]
    const { client, puts } = server()
    await initMap(client)

    await addToGroups([task(1, [3])], [1], client)

    expect(puts).toEqual([])
  })

  it('refreshes and says so when a task changed elsewhere', async () => {
    const { client } = server(() => 412)
    const revision = data.revision

    await addToGroups([task(1, [])], [2], client)

    expect(changes.message).toBe('Nothing was added to home. 1 changed elsewhere and was skipped.')
    expect(changes.undoable).toBe(false)
    expect(data.revision).toBe(revision + 1)
  })

  it('ignores a second drop and an undo while a drop is in flight', async () => {
    const { client, puts } = server()
    undo.entries.push({ label: 'old', changes: [{ id: 9, previousGroupIds: [], version: 'x' }] })

    const first = addToGroups([task(1, [])], [2], client)
    expect(changes.busy).toBe(true)
    await Promise.all([addToGroups([task(2, [])], [2], client), undoChange(client)])
    await first

    expect(puts.map((p) => p.id)).toEqual([1])
    expect(undo.entries.map((e) => e.label)).toEqual(['old', 'Added home to 1 task'])
    expect(changes.busy).toBe(false)
  })

  it('records what saved before a 401 and sends the user to sign in', async () => {
    const { client } = server((id) => (id === 2 ? 401 : 200))

    await addToGroups([task(1, []), task(2, [])], [2], client)

    expect(session.needsLogin).toBe(true)
    expect(undo.entries[0].changes.map((c) => c.id)).toEqual([1])
    expect(changes.busy).toBe(false)
  })

  it('does nothing without tasks or groups', async () => {
    const { client, puts } = server()
    await addToGroups([], [2], client)
    await addToGroups([task(1, [])], [], client)
    expect(puts).toEqual([])
    expect(changes.message).toBe('')
  })
})

describe('removeFromGroup', () => {
  const titled = (id: number, groupIds: number[]) => ({ ...task(id, groupIds), title: 'add web design' })

  it('sends the other groups with the version, records the undo and refreshes', async () => {
    const { client, puts } = server()
    const before = titled(1, [1, 2])
    map.tasks.set(1, before)
    const revision = data.revision

    await removeFromGroup(before, 2, client)

    expect(puts).toEqual([{ id: 1, ifMatch: '"V1"', groupIds: [1] }])
    expect(changes).toMatchObject({ busy: false, message: 'Removed home from add web design.', undoable: true })
    expect(undo.entries[0].changes).toEqual([{ id: 1, previousGroupIds: [1, 2], version: 's1' }])
    expect(map.tasks.get(1)!.groupIds).toEqual([1])
    expect(data.revision).toBe(revision + 1)

    await undoChange(client)
    expect(puts[1]).toEqual({ id: 1, ifMatch: '"s1"', groupIds: [1, 2] })
  })

  it('does nothing for a group the task is not directly in', async () => {
    data.groups = [group(1, 'coding'), group(3, 'svelte', 1)]
    const { client, puts } = server()
    await removeFromGroup(titled(1, [3]), 1, client)
    expect(puts).toEqual([])
    expect(changes.message).toBe('')
  })

  it('says why it did not, and refreshes', async () => {
    const { client } = server(() => 412)
    const revision = data.revision

    await removeFromGroup(titled(1, [2]), 2, client)

    expect(changes.message).toBe('Could not remove home from add web design: it changed elsewhere.')
    expect(changes.undoable).toBe(false)
    expect(undo.entries).toEqual([])
    expect(data.revision).toBe(revision + 1)
  })

  it('is ignored while another change is saving, and holds others off itself', async () => {
    const { client, puts } = server()
    const first = removeFromGroup(titled(1, [2]), 2, client)
    expect(changes.busy).toBe(true)
    await Promise.all([removeFromGroup(titled(2, [2]), 2, client), addToGroups([task(3, [])], [1], client)])
    await first
    expect(puts.map((p) => p.id)).toEqual([1])
  })

  it('sends the user to sign in on a 401', async () => {
    const { client } = server(() => 401)
    await removeFromGroup(titled(1, [2]), 2, client)
    expect(session.needsLogin).toBe(true)
    expect(changes.busy).toBe(false)
  })
})

describe('undoChange', () => {
  it('gives the earlier groups back and refreshes', async () => {
    const { client, puts } = server()
    map.tasks.set(1, task(1, [1]))
    await addToGroups([map.tasks.get(1)!], [2], client)
    puts.length = 0
    const revision = data.revision

    await undoChange(client)

    expect(puts).toEqual([{ id: 1, ifMatch: '"s1"', groupIds: [1] }])
    expect(changes).toMatchObject({ message: 'Undone: 1 task has its earlier groups again.', undoable: false })
    expect(map.tasks.get(1)!.groupIds).toEqual([1])
    expect(data.revision).toBe(revision + 1)
  })

  it('says that it is undoing while the requests run', async () => {
    const { client } = server()
    map.tasks.set(1, task(1, [1]))
    await addToGroups([map.tasks.get(1)!], [2], client)

    const undoing = undoChange(client)

    expect(changes).toMatchObject({ message: 'Undoing 1…', undoable: false })
    await undoing
  })

  it('does nothing when there is nothing to undo', async () => {
    const { client, puts } = server()
    changes.message = 'kept'
    await undoChange(client)
    expect(puts).toEqual([])
    expect(changes.message).toBe('kept')
  })

  it('sends the user to sign in on a 401 and keeps the entry', async () => {
    const { client } = server(() => 401)
    undo.entries.push({ label: 'old', changes: [{ id: 1, previousGroupIds: [], version: 'x' }] })

    await undoChange(client)

    expect(session.needsLogin).toBe(true)
    expect(undo.entries).toHaveLength(1)
    expect(changes.busy).toBe(false)
  })
})

describe('the layout after a change', () => {
  /** Saves group lists, and lists the tasks as they now stand, so that the map can be laid out from them. */
  function keeping(tasks: Task[], status = 200) {
    const store = new Map(tasks.map((t) => [t.id, t]))
    const stub = async (req: Request) => {
      if (req.method === 'GET') return json({ items: [...store.values()], total: store.size })
      const id = Number(new URL(req.url).pathname.split('/')[3])
      const { groupIds } = (await req.clone().json()) as { groupIds: number[] }
      if (status !== 200) return json({ title: 'No' }, status)
      store.set(id, task(id, groupIds, `n${groupIds.length}`))
      return json(store.get(id))
    }
    return createApi(stub as unknown as typeof fetch, 'http://localhost')
  }
  const together = () => overlaps(map.rects.get(1)!, map.rects.get(2)!)

  it('overlaps two groups once a task is in both, and parts them again on undo', async () => {
    const client = keeping([task(1, [1])])
    await retidy(client)
    expect(together()).toBe(false)

    await addToGroups([task(1, [1])], [2], client)
    await vi.waitFor(() => expect(together()).toBe(true))

    await undoChange(client)
    await vi.waitFor(() => expect(together()).toBe(false))
  })

  it('parts them when a task is taken out of one', async () => {
    const client = keeping([task(1, [1, 2])])
    await retidy(client)
    expect(together()).toBe(true)

    await removeFromGroup({ ...task(1, [1, 2]), title: 't' }, 2, client)

    await vi.waitFor(() => expect(together()).toBe(false))
  })

  it('stays as it is when nothing was saved', async () => {
    const client = keeping([task(1, [1])], 412)
    await retidy(client)
    const before = map.rects

    await addToGroups([task(1, [1])], [2], client)
    await new Promise((resolve) => setTimeout(resolve, 20))

    expect(map.rects).toBe(before)
  })
})

describe('while saving', () => {
  it('says how many tasks are saving, with nothing to undo, until it has saved', async () => {
    const { client } = server()
    changes.undoable = true

    const adding = addToGroups([task(1, []), task(2, []), task(3, [2])], [2], client)
    expect(changes).toMatchObject({ busy: true, message: 'Saving 2…', undoable: false })
    await adding
    expect(changes.message).toBe('Added home to 2 tasks. 1 already had it.')

    const removing = removeFromGroup({ ...task(3, [2]), title: 't' }, 2, client)
    expect(changes).toMatchObject({ message: 'Saving 1…', undoable: false })
    await removing
  })

  it('stops saying so when a 401 or an unexpected error ends it', async () => {
    const { client } = server(() => 401)
    await addToGroups([task(1, [])], [2], client)
    expect(changes.message).toBe('')
  })
})

describe('the group counts after a change', () => {
  /** Counts the three groups, then gives the ids counted again after `change` and a reload. */
  async function recounted(change: (client: ReturnType<typeof server>['client']) => Promise<void>, status = 200) {
    data.groups = [group(1, 'coding'), group(2, 'home'), group(3, 'svelte', 1), group(4, 'garden')]
    const counted = new Set<number>()
    const saving = server(() => status)
    const counting = createApi(
      (async (req: Request) => {
        counted.add(Number(new URL(req.url).searchParams.get('groupId')))
        return json({ items: [], total: 1 })
      }) as unknown as typeof fetch,
      'http://localhost',
    )
    await initMap(counting)
    const recount = async () => {
      counted.clear()
      reset()
      await ensureStats([1, 2, 3, 4], counting)
      return [...counted].sort()
    }
    // Another filter or revision than in earlier tests, so that all four are counted first.
    data.revision++
    await recount()
    await change(saving.client)
    return recount()
  }

  it('counts again only the groups a task joined, and their parents', async () => {
    expect(await recounted((client) => addToGroups([task(1, [])], [3], client))).toEqual([1, 3])
  })

  it('counts again only the group a task left, and the one an undo gives back', async () => {
    const titled = { ...task(1, [2, 4]), title: 't' }
    expect(await recounted((client) => removeFromGroup(titled, 2, client))).toEqual([2])
    expect(await recounted((client) => undoChange(client))).toEqual([2])
  })

  it('counts everything again when a task changed elsewhere', async () => {
    expect(await recounted((client) => addToGroups([task(1, [])], [2], client), 412)).toEqual([1, 2, 3, 4])
  })
})
