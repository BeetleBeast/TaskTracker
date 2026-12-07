import { describe, expect, it } from 'vitest'
import { createApi, UnauthorizedError } from '../../api/client'
import type { Task } from '../../api/types'
import {
  addGroupIds,
  applyAddGroups,
  BULK_CAP,
  changedGroups,
  DropInterruptedError,
  emptyResult,
  MAX_GROUPS,
  removeGroupIds,
  summarize,
  summarizeRemove,
  summarizeUndo,
  type DropResult,
} from './drop'

const task = (id: number, groupIds: number[] = []) => ({ id, groupIds, version: `V${id}` }) as Task
const tasks = (count: number) => Array.from({ length: count }, (_, i) => task(i + 1))
const range = (count: number) => Array.from({ length: count }, (_, i) => i + 1)

type Seen = { id: number; method: string; ifMatch: string | null; groupIds: number[] }

/**
 * Answers each save with the task and a new version, or with the status `statusOf` names for it;
 * 'offline' makes the request itself fail.
 */
function stubApi(statusOf: (id: number) => number | 'offline' = () => 200) {
  const seen: Seen[] = []
  const load = { now: 0, most: 0 }
  const stub = async (req: Request) => {
    const id = Number(new URL(req.url).pathname.split('/')[3])
    const { groupIds } = (await req.clone().json()) as { groupIds: number[] }
    seen.push({ id, method: req.method, ifMatch: req.headers.get('If-Match'), groupIds })
    load.most = Math.max(load.most, ++load.now)
    await new Promise((resolve) => setTimeout(resolve, 1))
    load.now--
    const status = statusOf(id)
    if (status === 'offline') throw new TypeError('Failed to fetch')
    const body = status === 200 ? { id, groupIds, version: `new${id}` } : { title: 'No' }
    return new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } })
  }
  return { client: createApi(stub as unknown as typeof fetch, 'http://localhost'), seen, load }
}

const ids = (list: Task[]) => list.map((t) => t.id).sort((a, b) => a - b)

describe('addGroupIds', () => {
  it('is unchanged when every group is there already', () => {
    expect(addGroupIds([1, 2, 3], [3, 1])).toBe('unchanged')
    expect(addGroupIds([1], [])).toBe('unchanged')
  })

  it('appends the new ones, without duplicates', () => {
    expect(addGroupIds([2, 1], [1, 5, 5, 4])).toEqual([2, 1, 5, 4])
  })

  it('refuses more than MAX_GROUPS', () => {
    expect(addGroupIds(range(MAX_GROUPS - 1), [100])).toHaveLength(MAX_GROUPS)
    expect(addGroupIds(range(MAX_GROUPS), [100])).toBe('too-many')
    expect(addGroupIds(range(MAX_GROUPS - 1), [100, 101])).toBe('too-many')
    expect(addGroupIds(range(MAX_GROUPS), [1])).toBe('unchanged')
  })
})

// 1 holds 2, which holds 3; 4 is on its own.
const tree = new Map<number, number | null>([
  [1, null],
  [2, 1],
  [3, 2],
  [4, null],
])

describe('addGroupIds with a group tree', () => {
  it('counts a task in a child or grandchild as in the group', () => {
    expect(addGroupIds([2], [1], tree)).toBe('unchanged')
    expect(addGroupIds([3], [1], tree)).toBe('unchanged')
    expect(addGroupIds([3], [2, 1], tree)).toBe('unchanged')
  })

  it('adds the child to a task in the parent, which keeps the parent', () => {
    expect(addGroupIds([1], [2], tree)).toEqual([1, 2])
    expect(addGroupIds([1], [3], tree)).toEqual([1, 3])
  })

  it('adds only the part that is not covered, keeping every current group', () => {
    expect(addGroupIds([3], [1, 4], tree)).toEqual([3, 4])
    expect(addGroupIds([2, 9], [1, 4], tree)).toEqual([2, 9, 4])
  })

  it('is unchanged, not too many, for a covered group on a full task', () => {
    const full = [3, ...range(MAX_GROUPS - 1).map((n) => n + 100)]
    expect(addGroupIds(full, [1], tree)).toBe('unchanged')
    expect(addGroupIds(full, [1, 4], tree)).toBe('too-many')
  })
})

describe('removeGroupIds', () => {
  it('takes one group out and leaves the list it was given alone', () => {
    const current = [3, 1, 2]
    expect(removeGroupIds(current, 1)).toEqual([3, 2])
    expect(removeGroupIds(current, 9)).toEqual([3, 1, 2])
    expect(current).toEqual([3, 1, 2])
  })
})

describe('applyAddGroups', () => {
  it('sends the full new list with If-Match', async () => {
    const { client, seen } = stubApi()
    const result = await applyAddGroups([task(1, [7])], [8, 9], client)
    expect(seen).toEqual([{ id: 1, method: 'PUT', ifMatch: '"V1"', groupIds: [7, 8, 9] }])
    expect(result).toEqual({
      saved: [{ id: 1, groupIds: [7, 8, 9], version: 'new1' }],
      unchanged: [],
      changedElsewhere: [],
      tooMany: [],
      failed: [],
      capped: 0,
    })
  })

  it('sends nothing for a task that has the groups or would have too many', async () => {
    const { client, seen } = stubApi()
    const result = await applyAddGroups([task(1, [8]), task(2, range(MAX_GROUPS).map((n) => n + 100)), task(3)], [8], client)
    expect(seen.map((s) => s.id)).toEqual([3])
    expect(result.unchanged).toEqual([1])
    expect(result.tooMany).toEqual([2])
    expect(ids(result.saved)).toEqual([3])
  })

  it.each([412, 409])('reports a %i as changed elsewhere and saves the rest', async (status) => {
    const { client } = stubApi((id) => (id === 2 ? status : 200))
    const result = await applyAddGroups(tasks(6), [8], client)
    expect(result.changedElsewhere).toEqual([2])
    expect(ids(result.saved)).toEqual([1, 3, 4, 5, 6])
    expect(result.failed).toEqual([])
  })

  it('reports other errors, and a request that never arrived, as failed and saves the rest', async () => {
    const { client } = stubApi((id) => (id === 2 ? 400 : id === 3 ? 'offline' : id === 4 ? 500 : 200))
    const result = await applyAddGroups(tasks(6), [8], client)
    expect(result.failed.sort()).toEqual([2, 3, 4])
    expect(ids(result.saved)).toEqual([1, 5, 6])
  })

  it('runs 4 requests at a time', async () => {
    const { client, load, seen } = stubApi()
    await applyAddGroups(tasks(11), [8], client)
    expect(seen).toHaveLength(11)
    expect(load.most).toBe(4)
  })

  it('sends nothing for a task in a group nested in the one added', async () => {
    const { client, seen } = stubApi()
    const full = [2, ...range(MAX_GROUPS - 1).map((n) => n + 100)]
    const result = await applyAddGroups([task(1, [2]), task(2, [3]), task(3, full), task(4, [4])], [1], client, tree)
    expect(seen).toEqual([{ id: 4, method: 'PUT', ifMatch: '"V4"', groupIds: [4, 1] }])
    expect(result.unchanged).toEqual([1, 2, 3])
    expect(result.tooMany).toEqual([])
  })

  it('gets to the next BULK_CAP tasks when the same selection is dropped again', async () => {
    const { client, seen } = stubApi()
    let selection = tasks(500)
    const drop = async () => {
      seen.length = 0
      const result = await applyAddGroups(selection, [8], client)
      const saved = new Map(result.saved.map((t) => [t.id, t]))
      selection = selection.map((t) => saved.get(t.id) ?? t)
      return { result, sent: seen.map((s) => s.id).sort((a, b) => a - b) }
    }

    const first = await drop()
    expect(first.sent).toEqual(range(200))
    expect(first.result.capped).toBe(300)

    const second = await drop()
    expect(second.sent).toEqual(range(200).map((n) => n + 200))
    expect(second.result.unchanged).toHaveLength(200)
    expect(second.result.capped).toBe(100)

    const third = await drop()
    expect(third.sent).toEqual(range(100).map((n) => n + 400))
    expect(third.result.capped).toBe(0)
  })

  it('does not count tasks with nothing to send against the cap', async () => {
    const { client, seen } = stubApi()
    const there = range(BULK_CAP + 50).map((id) => task(id, [8]))
    const full = task(1000, range(MAX_GROUPS).map((n) => n + 100))
    const result = await applyAddGroups([...there, full, task(2000), task(2001)], [8], client)
    expect(seen.map((s) => s.id).sort()).toEqual([2000, 2001])
    expect(result.unchanged).toHaveLength(BULK_CAP + 50)
    expect(result.tooMany).toEqual([1000])
    expect(result.capped).toBe(0)
  })

  it('stops at BULK_CAP tasks and counts the rest', async () => {
    const { client, seen } = stubApi()
    const result = await applyAddGroups(tasks(BULK_CAP + 5), [8], client)
    expect(seen).toHaveLength(BULK_CAP)
    expect(result.saved).toHaveLength(BULK_CAP)
    expect(result.capped).toBe(5)
    expect(Math.max(...seen.map((s) => s.id))).toBe(BULK_CAP)
  })

  it('rethrows a 401, sends no more, and hands over what was saved by then', async () => {
    // Task 2 is refused while 1, 3 and 4 are on their way.
    const { client, seen } = stubApi((id) => (id === 2 ? 401 : 200))
    const error = await applyAddGroups(tasks(20), [8], client).catch((e: unknown) => e)
    expect(error).toBeInstanceOf(UnauthorizedError)
    expect(error).toBeInstanceOf(DropInterruptedError)
    const { result } = error as DropInterruptedError
    expect(seen.length).toBeLessThan(8)
    // Everything the server took is there, the requests still running at the 401 included.
    expect(ids(result.saved)).toEqual(seen.map((s) => s.id).filter((id) => id !== 2).sort((a, b) => a - b))
    expect(ids(result.saved)).toEqual(expect.arrayContaining([1, 3, 4]))
  })
})

describe('summarize', () => {
  const none: DropResult = { saved: [], unchanged: [], changedElsewhere: [], tooMany: [], failed: [], capped: 0 }
  const result = (more: Partial<DropResult>) => ({ ...none, ...more })

  it('says what was added', () => {
    expect(summarize(result({ saved: tasks(1) }), ['home'])).toBe('Added home to 1 task.')
    expect(summarize(result({ saved: tasks(3) }), ['home', 'coding'])).toBe('Added home and coding to 3 tasks.')
    expect(summarize(result({ saved: tasks(2) }), ['a', 'b', 'c'])).toBe('Added a, b and c to 2 tasks.')
  })

  it('says what was skipped and why', () => {
    expect(summarize(result({ saved: tasks(3), changedElsewhere: [4, 5] }), ['home'])).toBe(
      'Added home to 3 tasks. 2 changed elsewhere and were skipped.',
    )
    expect(
      summarize(
        result({ saved: tasks(2), unchanged: [3], changedElsewhere: [4], tooMany: [5], failed: [6, 7], capped: 1 }),
        ['home'],
      ),
    ).toBe(
      'Added home to 2 tasks. 1 already had it. 1 changed elsewhere and was skipped. ' +
        '1 would be in more than 20 groups and was skipped. 2 could not be saved. ' +
        '1 more was left out: at most 200 tasks change at once.',
    )
  })

  it('says so when nothing was added', () => {
    expect(summarize(result({ unchanged: [1, 2] }), ['home', 'coding'])).toBe(
      'Nothing was added to home and coding. 2 already had them.',
    )
    expect(summarize(result({ tooMany: [1, 2] }), ['home'])).toBe(
      'Nothing was added to home. 2 would be in more than 20 groups and were skipped.',
    )
  })
})

describe('summarizeRemove', () => {
  const say = (r: Partial<ReturnType<typeof emptyResult>>) =>
    summarizeRemove({ ...emptyResult(), ...r }, 'home', 'add web design')

  it('says which group the task left', () => {
    expect(say({ saved: tasks(1) })).toBe('Removed home from add web design.')
  })

  it('says why it did not', () => {
    expect(say({ changedElsewhere: [1] })).toBe('Could not remove home from add web design: it changed elsewhere.')
    expect(say({ failed: [1] })).toBe('Could not remove home from add web design: it could not be saved.')
  })
})

describe('summarizeUndo', () => {
  const saved = (n: number) => ({ ...emptyResult(), saved: tasks(n) })

  it('says how many have their earlier groups again', () => {
    expect(summarizeUndo(saved(1))).toBe('Undone: 1 task has its earlier groups again.')
    expect(summarizeUndo(saved(5))).toBe('Undone: 5 tasks have their earlier groups again.')
  })

  it('says what was not undone', () => {
    expect(summarizeUndo({ ...emptyResult(), changedElsewhere: [1, 2], failed: [3] })).toBe(
      'Nothing was undone. 2 changed elsewhere and were skipped. 1 could not be saved.',
    )
  })
})

describe('changedGroups', () => {
  it('names the groups some saved task joined or left', () => {
    const before = [task(1, [1, 2]), task(2, [1]), task(3, [9])]
    expect(changedGroups(before, [task(1, [1, 3]), task(2, [1, 3, 4])])).toEqual([2, 3, 4])
    expect(changedGroups(before, [])).toEqual([])
  })
})
