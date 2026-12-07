import { beforeEach, describe, expect, it } from 'vitest'
import { createApi, UnauthorizedError } from '../api/client'
import type { Task } from '../api/types'
import { applyAddGroups, DropInterruptedError } from '../lib/group-map/drop'
import { recordChange, undo, undoChanges, undoLast } from './undo.svelte'

beforeEach(() => {
  undo.entries.length = 0
})

const task = (id: number, groupIds: number[], version: string) => ({ id, groupIds, version }) as Task

type Seen = { id: number; ifMatch: string | null; groupIds: number[] }

/**
 * A server with one version per task: a save with another version gets 412, and `statusOf` can refuse
 * one. Returns the client, the requests it saw and the tasks as they now are.
 */
function server(start: Task[], statusOf: (id: number) => number | 'offline' = () => 200) {
  const tasks = new Map(start.map((t) => [t.id, t]))
  const seen: Seen[] = []
  let saves = 0
  const stub = async (req: Request) => {
    const id = Number(new URL(req.url).pathname.split('/')[3])
    const { groupIds } = (await req.clone().json()) as { groupIds: number[] }
    seen.push({ id, ifMatch: req.headers.get('If-Match'), groupIds })
    await new Promise((resolve) => setTimeout(resolve, 1))
    let status = statusOf(id)
    if (status === 'offline') throw new TypeError('Failed to fetch')
    if (status === 200 && req.headers.get('If-Match') !== `"${tasks.get(id)!.version}"`) status = 412
    if (status === 200) tasks.set(id, task(id, groupIds, `s${++saves}`))
    return new Response(JSON.stringify(status === 200 ? tasks.get(id) : { title: 'No' }), {
      status,
      headers: { 'Content-Type': 'application/json' },
    })
  }
  const client = createApi(stub as unknown as typeof fetch, 'http://localhost')
  /** Adds the group to the tasks as they are now, and records it. */
  const add = async (groupId: number, taskIds: number[]) => {
    const before = taskIds.map((id) => tasks.get(id)!)
    const { saved } = await applyAddGroups(before, [groupId], client)
    recordChange(`add ${groupId}`, before, saved)
    seen.length = 0
  }
  return { client, seen, tasks, add }
}

describe('recordChange', () => {
  it('keeps the earlier groups and the new version of the saved tasks only', () => {
    const before = [task(1, [7], 'V1'), task(2, [], 'V2')]
    recordChange('add', before, [task(1, [7, 8], 'V1b')])
    expect(undo.entries).toEqual([{ label: 'add', changes: [{ id: 1, previousGroupIds: [7], version: 'V1b' }] }])
    before[0].groupIds.push(99)
    expect(undo.entries[0].changes[0].previousGroupIds).toEqual([7])
  })

  it('records nothing when nothing was saved', () => {
    recordChange('add', [task(1, [], 'V1')], [])
    expect(undo.entries).toEqual([])
  })

  it('keeps the last 20', () => {
    for (let i = 1; i <= 23; i++) recordChange(`${i}`, [task(i, [], 'a')], [task(i, [1], 'b')])
    expect(undo.entries).toHaveLength(20)
    expect(undo.entries[0].label).toBe('4')
    expect(undo.entries.at(-1)!.label).toBe('23')
  })
})

describe('undoLast', () => {
  it('sends the earlier list with the new version and pops the entry', async () => {
    const { client, seen, tasks, add } = server([task(1, [7], 'V1')])
    await add(8, [1])
    const result = await undoLast(client)
    expect(seen).toEqual([{ id: 1, ifMatch: '"s1"', groupIds: [7] }])
    expect(tasks.get(1)!.groupIds).toEqual([7])
    expect(result.saved.map((t) => t.id)).toEqual([1])
    expect(undo.entries).toEqual([])
  })

  it('skips and reports a task that changed since', async () => {
    const { client, tasks, add } = server([task(1, [], 'V1'), task(2, [], 'V2')])
    await add(8, [1, 2])
    tasks.set(2, task(2, [8, 9], 'elsewhere'))
    const result = await undoLast(client)
    expect(result.changedElsewhere).toEqual([2])
    expect(result.saved.map((t) => t.id)).toEqual([1])
    expect(tasks.get(2)!.groupIds).toEqual([8, 9])
    expect(undo.entries).toEqual([])
  })

  it('can undo one change after another of the same task', async () => {
    const { client, tasks, add } = server([task(1, [7], 'V1')])
    await add(8, [1])
    await add(9, [1])
    await add(10, [1])
    for (const left of [[7, 8, 9], [7, 8], [7]]) {
      const result = await undoLast(client)
      expect(result.changedElsewhere).toEqual([])
      expect(tasks.get(1)!.groupIds).toEqual(left)
    }
  })

  it('undoes one entry at a time when asked twice at once', async () => {
    const { client, tasks, add } = server([task(1, [], 'V1')])
    await add(8, [1])
    await add(9, [1])
    const [first, second] = await Promise.all([undoLast(client), undoLast(client)])
    expect([first.changedElsewhere, second.changedElsewhere]).toEqual([[], []])
    expect(tasks.get(1)!.groupIds).toEqual([])
  })

  it('still reports a change made elsewhere between two changes', async () => {
    const { client, tasks, add } = server([task(1, [], 'V1')])
    await add(8, [1])
    tasks.set(1, task(1, [8, 5], 'elsewhere'))
    await add(9, [1])
    await undoLast(client)
    const result = await undoLast(client)
    expect(result.changedElsewhere).toEqual([1])
    expect(tasks.get(1)!.groupIds).toEqual([8, 5])
  })

  it('does nothing without entries', async () => {
    const { client, seen } = server([])
    expect(await undoLast(client)).toEqual({
      saved: [],
      unchanged: [],
      changedElsewhere: [],
      tooMany: [],
      failed: [],
      capped: 0,
    })
    expect(seen).toEqual([])
  })

  it.each([500, 503, 'offline'] as const)('keeps a change that failed with %s, to try again', async (failure) => {
    let down = false
    const { client, tasks, add } = server([task(1, [7], 'V1'), task(2, [], 'V2')], (id) =>
      down && id === 2 ? failure : 200,
    )
    await add(6, [2])
    await add(8, [1, 2])
    down = true
    const first = await undoLast(client)
    expect(first.failed).toEqual([2])
    expect(undo.entries.map((e) => e.changes.map((c) => c.id))).toEqual([[2], [2]])
    expect(undo.entries[1].label).toBe('add 8')

    down = false
    const second = await undoLast(client)
    expect(second.changedElsewhere).toEqual([])
    expect(tasks.get(2)!.groupIds).toEqual([6])
    // The change before it can still be undone too.
    const third = await undoLast(client)
    expect(third.changedElsewhere).toEqual([])
    expect(tasks.get(2)!.groupIds).toEqual([])
    expect(tasks.get(1)!.groupIds).toEqual([7])
    expect(undo.entries).toEqual([])
  })

  it.each([400, 404, 409, 412])('drops a change refused with %i', async (status) => {
    let refuse = false
    const { client, add } = server([task(1, [], 'V1')], () => (refuse ? status : 200))
    await add(8, [1])
    refuse = true
    const result = await undoLast(client)
    expect([...result.failed, ...result.changedElsewhere]).toEqual([1])
    expect(undo.entries).toEqual([])
  })

  it('keeps both a temporary failure and what a 401 left untried', async () => {
    let broken = false
    const start = Array.from({ length: 9 }, (_, i) => task(i + 1, [], `V${i + 1}`))
    const { client, add } = server(start, (id) => (broken && id === 1 ? 500 : broken && id === 2 ? 401 : 200))
    await add(
      8,
      start.map((t) => t.id),
    )
    broken = true
    await expect(undoLast(client)).rejects.toBeInstanceOf(DropInterruptedError)
    const left = undo.entries[0].changes.map((c) => c.id)
    expect(left).toEqual(expect.arrayContaining([1, 2, 9]))
    expect(left).not.toContain(3)
  })

  it('keeps what a 401 left undone, and can finish later', async () => {
    let signedOut = false
    const start = Array.from({ length: 9 }, (_, i) => task(i + 1, [], `V${i + 1}`))
    const { client, tasks, add } = server(start, (id) => (signedOut && id === 2 ? 401 : 200))
    await add(
      8,
      start.map((t) => t.id),
    )
    signedOut = true
    const error = await undoLast(client).catch((e: unknown) => e)
    expect(error).toBeInstanceOf(UnauthorizedError)
    const undone = (error as DropInterruptedError).result.saved.map((t) => t.id)
    expect(undone).toEqual(expect.arrayContaining([1, 3, 4]))
    expect(undo.entries).toHaveLength(1)
    expect(undo.entries[0].changes.map((c) => c.id)).toEqual(start.map((t) => t.id).filter((id) => !undone.includes(id)))

    signedOut = false
    const rest = await undoLast(client)
    expect(rest.changedElsewhere).toEqual([])
    expect([...tasks.values()].map((t) => t.groupIds)).toEqual(start.map(() => []))
    expect(undo.entries).toEqual([])
  })
})

describe('undoChanges', () => {
  it('names the groups the next undo would change, also after an earlier undo', async () => {
    const { client, add } = server([task(1, [7], 'V1')])
    expect(undoChanges()).toBeNull()
    await add(8, [1])
    await add(9, [1])
    expect(undoChanges()).toEqual([9])
    await undoLast(client)
    expect(undoChanges()).toEqual([8])
  })

  it('does not know for a change it was not told the new groups of', () => {
    undo.entries.push({ label: 'old', changes: [{ id: 1, previousGroupIds: [], version: 'x' }] })
    expect(undoChanges()).toBeNull()
  })
})
