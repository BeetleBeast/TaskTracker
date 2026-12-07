import { afterEach, beforeEach, describe, expect, it, vi, type MockInstance } from 'vitest'
import type { Group, Task } from '../api/types'
import { contains, overlaps, type Rect } from '../lib/group-map/geometry'
import { EVICT_ABOVE, MAX_GROUP_PAGES } from '../lib/group-map/loader'
import { CARD } from '../lib/group-map/place-tasks'
import { NO_GROUP, withAncestors } from '../lib/group-map/regions'

// The module under test keeps its layout and cursors to itself, so every test gets fresh copies.
let state: typeof import('./map.svelte')
let createApi: typeof import('../api/client').createApi
let data: typeof import('./data.svelte').data
let filter: typeof import('./filter.svelte').filter
let session: typeof import('./session.svelte').session
let logged: MockInstance
/** What the browser's local storage holds. */
let stored: Map<string, string>

beforeEach(async () => {
  vi.resetModules()
  state = await import('./map.svelte')
  ;({ createApi } = await import('../api/client'))
  ;({ data } = await import('./data.svelte'))
  ;({ filter } = await import('./filter.svelte'))
  ;({ session } = await import('./session.svelte'))
  logged = vi.spyOn(console, 'error').mockImplementation(() => {})
  stored = new Map()
  vi.stubGlobal('localStorage', {
    getItem: (key: string) => stored.get(key) ?? null,
    setItem: (key: string, value: string) => void stored.set(key, value),
  })
})

afterEach(() => {
  vi.useRealTimers()
  vi.restoreAllMocks()
  vi.unstubAllGlobals()
})

const group = (id: number, taskCount = 10, parentId: number | null = null) =>
  ({ id, name: `g${id}`, parentId, taskCount, archived: false }) as Group

const task = (id: number, groupIds: number[]) =>
  ({ id, groupIds, createdAt: `2026-01-01T00:00:00.${String(id).padStart(7, '0')}` }) as Task

const many = (count: number, groupIds: number[], first = 1) =>
  Array.from({ length: count }, (_, i) => task(first + i, groupIds))

const json = (body: unknown, status = 200) =>
  new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } })

/** One page of `all`, as the API cuts it. */
function page(all: Task[], query: URLSearchParams): Response {
  const offset = Number(query.get('offset') ?? 0)
  const limit = Number(query.get('limit') ?? 50)
  return json({ items: all.slice(offset, offset + limit), total: all.length })
}

const isSample = (q: URLSearchParams) => q.get('order') === 'Desc'
const isCount = (q: URLSearchParams) => q.get('limit') === '1'
/** The group a request is about; "none" for the pages that name no group. */
const groupOf = (q: URLSearchParams) => q.get('groupId') ?? 'none'

/** Answers the layout's counts from the groups' task counts, and hands the rest to `respond`. */
const weighing = (respond: (q: URLSearchParams) => Response | Promise<Response>) => (q: URLSearchParams) => {
  if (!isCount(q)) return respond(q)
  return json({ items: [], total: data.groups.find((g) => g.id === Number(q.get('groupId')))?.taskCount ?? 0 })
}

/** Answers each request from its query, recording the queries and how many were open at once. */
function stubApi(respond: (q: URLSearchParams) => Response | Promise<Response>) {
  const calls: URLSearchParams[] = []
  const flight = { now: 0, most: 0, perGroup: 0 }
  const open: string[] = []
  const stub = async (req: Request) => {
    const query = new URL(req.url).searchParams
    calls.push(query)
    const key = groupOf(query)
    open.push(key)
    flight.most = Math.max(flight.most, ++flight.now)
    flight.perGroup = Math.max(flight.perGroup, open.filter((k) => k === key).length)
    await new Promise((resolve) => setTimeout(resolve, 0))
    try {
      return await respond(query)
    } finally {
      flight.now--
      open.splice(open.indexOf(key), 1)
    }
  }
  return { client: createApi(stub as unknown as typeof fetch, 'http://localhost'), calls, flight }
}

/** Tasks per group id; the "no group" pages and the sample get all of them. */
function serving(byGroup: Record<number, Task[]>, sample?: Task[]) {
  const all = [...new Map(Object.values(byGroup).flat().map((t) => [t.id, t])).values()].sort((a, b) => a.id - b.id)
  return (q: URLSearchParams) => {
    if (isSample(q)) return page(sample ?? [...all].reverse(), q)
    const id = q.get('groupId')
    return page(id === null ? all : (byGroup[Number(id)] ?? []), q)
  }
}

/** Requests that wait until the test answers them. */
function gate() {
  const waiting: ((r: Response) => void)[] = []
  const wait = () => new Promise<Response>((resolve) => waiting.push(resolve))
  return { waiting, wait }
}

const placedIds = () => state.map.placed.map((p) => p.id).sort((a, b) => a - b)

/** Where each card is, by task id. */
const positions = () => new Map(state.map.placed.map((p) => [p.id, `${p.x},${p.y}`]))

const taskIds = () => [...state.map.tasks.keys()].sort((a, b) => a - b)

/** An api that answers at once, so it works while setTimeout is faked. */
function instantApi(respond: (q: URLSearchParams) => Response | Promise<Response>) {
  const stub = async (req: Request) => respond(new URL(req.url).searchParams)
  return createApi(stub as unknown as typeof fetch, 'http://localhost')
}

/** With faked timers: lets requests and promises run until `done`, without moving the clock. */
async function until(done: () => boolean) {
  for (let i = 0; i < 1000 && !done(); i++) await vi.advanceTimersByTimeAsync(0)
  expect(done()).toBe(true)
}

async function laidOut(groups: Group[], byGroup: Record<number, Task[]> = {}, sample?: Task[]) {
  data.groups = groups
  await state.initMap(stubApi(weighing(serving(byGroup, sample))).client)
}

describe('initMap', () => {
  it('builds rectangles from groups and sample hints', async () => {
    data.groups = [group(1), group(2), group(3)]
    filter.search = 'plants'
    const { client, calls } = stubApi(weighing(serving({}, [task(9, [1, 3]), task(8, [])])))

    const running = state.initMap(client)
    expect(state.map.loadingSample).toBe(true)
    await running

    expect(state.map.loadingSample).toBe(false)
    expect([...state.map.rects.keys()].sort((a, b) => a - b)).toEqual([NO_GROUP, 1, 2, 3])
    expect(overlaps(state.map.rects.get(1)!, state.map.rects.get(3)!)).toBe(true)
    expect(overlaps(state.map.rects.get(1)!, state.map.rects.get(2)!)).toBe(false)
    // The hints come from the newest tasks whatever the filter says.
    expect(calls.filter(isSample)).toHaveLength(1)
    expect(calls[0].get('order')).toBe('Desc')
    expect(calls[0].get('topLevel')).toBe('true')
    expect(calls[0].has('search')).toBe(false)
  })

  it('sizes the rectangles by open task count, the no group one by the sample', async () => {
    await laidOut([group(1, 400), group(2, 1)], {}, many(60, []))
    const { rects } = state.map
    expect(rects.get(1)!.w * rects.get(1)!.h).toBeGreaterThan(rects.get(2)!.w * rects.get(2)!.h)
    expect(rects.get(NO_GROUP)!.w).toBeGreaterThan(rects.get(2)!.w)
  })

  it('takes at most 300 sample tasks, a page at a time', async () => {
    data.groups = [group(1)]
    const { client, calls } = stubApi(serving({}, many(450, [1])))
    await state.initMap(client)
    expect(calls.filter(isSample).map((q) => q.get('offset'))).toEqual(['0', '100', '200'])
  })

  it('does nothing more while the group structure is unchanged', async () => {
    data.groups = [group(1), group(2)]
    const { client, calls } = stubApi(serving({}))
    await state.initMap(client)
    const rects = state.map.rects
    const sent = calls.length

    data.groups = [group(2, 900), group(1)]
    await state.initMap(client)

    expect(state.map.rects).toBe(rects)
    expect(calls).toHaveLength(sent)
  })

  it('lays out again for a new group, without another sample, and places the cards anew', async () => {
    data.groups = [group(1), group(2)]
    const { client, calls } = stubApi(serving({ 1: [task(1, [1])], 2: [task(2, [2])] }))
    await state.initMap(client)
    await state.ensureLoaded([1, 2], 'full', client)
    const samples = () => calls.filter(isSample).length

    data.groups = [group(1), group(2, 10, 1), group(3)]
    await state.initMap(client)

    expect(samples()).toBe(1)
    expect(state.map.rects.has(3)).toBe(true)
    expect(contains(state.map.rects.get(1)!, state.map.rects.get(2)!)).toBe(true)
    expect(state.groupParents().get(2)).toBe(1)
    for (const p of state.map.placed) {
      const card = { x: p.x, y: p.y, w: CARD.w, h: CARD.h }
      expect(contains(state.map.rects.get(p.main)!, card)).toBe(true)
    }
    expect(placedIds()).toEqual([1, 2])
  })

  it('waits for the groups to arrive, and fetches the sample once', async () => {
    data.loading = true
    const { client, calls } = stubApi(serving({}))
    const early = state.initMap(client)
    await early
    expect(state.map.rects.size).toBe(0)

    data.groups = [group(1)]
    data.loading = false
    await Promise.all([state.initMap(client), state.initMap(client)])

    expect(state.map.rects.has(1)).toBe(true)
    expect(calls.filter(isSample)).toHaveLength(1)
    // Two calls at once count each group once.
    expect(calls.filter(isCount)).toHaveLength(1)
  })

  it('uses the groups that arrived while the sample was loading', async () => {
    data.loading = true
    const { client, calls } = stubApi(serving({}))
    const first = state.initMap(client)
    data.groups = [group(1)]
    data.loading = false
    const second = state.initMap(client)
    await Promise.all([first, second])
    expect(state.map.rects.has(1)).toBe(true)
    expect(calls.filter(isSample)).toHaveLength(1)
  })

  it('lays out just the no group area when there are no groups', async () => {
    await laidOut([])
    expect([...state.map.rects.keys()]).toEqual([NO_GROUP])
  })

  it('cuts parent cycles the way the layout does', async () => {
    await laidOut([group(1, 10, 2), group(2, 10, 1)])
    expect(state.groupParents().get(1)).toBeNull()
    expect(state.groupParents().get(2)).toBe(1)
  })

  it('reports a failed sample and tries again on the next call', async () => {
    data.groups = [group(1)]
    await state.initMap(stubApi(() => json({}, 500)).client)
    expect(state.map.error).toBe('Could not load the group map.')
    expect(state.map.loadingSample).toBe(false)
    expect(state.map.rects.size).toBe(0)
    expect(logged).toHaveBeenCalled()

    await state.initMap(stubApi(serving({})).client)
    expect(state.map.rects.has(1)).toBe(true)
    expect(state.map.error).toBe('')
  })

  it('a 401 on the sample flags login and sets no error', async () => {
    data.groups = [group(1)]
    await state.initMap(stubApi(() => new Response(null, { status: 401 })).client)
    expect(session.needsLogin).toBe(true)
    expect(state.map.error).toBe('')
    expect(state.map.loadingSample).toBe(false)
  })

  it('places tasks that were loaded before the layout was there', async () => {
    const { client } = stubApi(serving({ 1: [task(1, [1])] }))
    await state.ensureLoaded([1], 'full', client)
    expect(state.map.placed).toEqual([])
    expect(state.map.overflow).toEqual([])

    data.groups = [group(1)]
    await state.initMap(client)
    expect(placedIds()).toEqual([1])
  })
})

describe('the size of a group', () => {
  const size = (id: number) => state.map.rects.get(id)!.w * state.map.rects.get(id)!.h

  /** Counts each group as `open` says, or fails with the status given. */
  const counts = (open: Record<number, number>, sample: Task[] = [], status = 500) =>
    stubApi((q) => {
      if (!isCount(q)) return page(sample, q)
      const total = open[Number(q.get('groupId'))]
      return total === undefined ? json({}, status) : json({ items: [], total })
    })

  it('follows its open top-level tasks, not every task it ever had', async () => {
    data.groups = [group(1, 800), group(2, 800)]
    filter.search = 'plants'
    const { client, calls } = counts({ 1: 10, 2: 400 })

    await state.initMap(client)

    expect(size(2)).toBeGreaterThan(4 * size(1))
    const sent = calls.filter(isCount)
    expect(sent.map(groupOf).sort()).toEqual(['1', '2'])
    expect(sent.every((q) => q.get('topLevel') === 'true' && !q.has('search'))).toBe(true)
    expect(sent[0].getAll('status')).toEqual(['Backlog', 'ToDo', 'InProgress', 'Waiting', 'InReview'])
  })

  it('does not count a parent for the tasks of its subgroups', async () => {
    data.groups = [group(1), group(2, 10, 1), group(3)]
    await state.initMap(counts({ 1: 400, 2: 400, 3: 400 }).client)
    // Everything counted for 1 is in 2, so 1 is little more than the room around 2.
    expect(state.map.rects.get(1)!.w).toBeLessThan(state.map.rects.get(2)!.w + 100)
  })

  it('counts at most 4 groups at a time', async () => {
    data.groups = Array.from({ length: 9 }, (_, i) => group(i + 1))
    const { client, calls, flight } = stubApi(serving({}))
    await state.initMap(client)
    expect(calls.filter(isCount)).toHaveLength(9)
    expect(flight.most).toBe(4)
  })

  it('is taken from the sample, up to the task count, for a count that fails', async () => {
    vi.spyOn(console, 'warn').mockImplementation(() => {})
    data.groups = [group(1, 900), group(2, 900), group(3, 3)]
    const sample = [...many(200, [1]), ...many(200, [3], 1000)]
    await state.initMap(counts({}, sample).client)

    expect(size(1)).toBeGreaterThan(4 * size(2))
    expect(size(1)).toBeGreaterThan(4 * size(3))
    expect(state.map.error).toBe('')
  })

  it('is counted again by retidy, which reports it as loading', async () => {
    data.groups = [group(1)]
    await state.initMap(counts({ 1: 1 }).client)
    const before = size(1)
    const { client, calls } = counts({ 1: 400 })

    const running = state.retidy(client)
    expect(state.map.loadingSample).toBe(true)
    await running

    expect(state.map.loadingSample).toBe(false)
    expect(calls.filter(isCount)).toHaveLength(1)
    expect(size(1)).toBeGreaterThan(before)
  })

  it('is not worked out after a 401, which sends the user to sign in', async () => {
    data.groups = Array.from({ length: 9 }, (_, i) => group(i + 1))
    const { client, calls } = counts({}, [], 401)

    await state.initMap(client)

    expect(session.needsLogin).toBe(true)
    expect(calls.filter(isCount)).toHaveLength(4)
    expect(state.map.rects.size).toBe(0)
    expect(state.map.loadingSample).toBe(false)
    expect(state.map.error).toBe('')
  })
})

describe('archived subgroups', () => {
  const archived = (id: number, parentId: number | null) => ({ ...group(id, 10, parentId), archived: true }) as Group
  // 2 is an archived subgroup of 1, and 3 a subgroup of 2 that is not archived.
  const byGroup = { 1: [task(1, [2])], 3: [task(2, [3])] }

  async function opened() {
    data.archivedGroups = [archived(2, 1)]
    await laidOut([group(1), group(3, 10, 2), group(4)], byGroup)
    await state.ensureLoaded([1], 'full', stubApi(serving(byGroup)).client)
  }

  it('get no rectangle, and their tasks are drawn in the nearest drawn ancestor', async () => {
    await opened()

    expect([...state.map.rects.keys()].sort((a, b) => a - b)).toEqual([NO_GROUP, 1, 3, 4])
    const card = state.map.placed.find((p) => p.id === 1)!
    expect(card.main).toBe(1)
    expect(contains(state.map.rects.get(1)!, { x: card.x, y: card.y, w: CARD.w, h: CARD.h })).toBe(true)
    // So a drop on 1 adds nothing.
    expect(withAncestors([2], state.groupParents()).has(1)).toBe(true)
  })

  it('leave their subgroups nested in the nearest drawn ancestor', async () => {
    await opened()
    expect(state.groupParents().get(3)).toBe(1)
    expect(contains(state.map.rects.get(1)!, state.map.rects.get(3)!)).toBe(true)
  })

  it('move their tasks when they move, though the layout stays', async () => {
    data.archivedGroups = [archived(2, 1)]
    await laidOut([group(1), group(4)])
    await state.ensureLoaded([1], 'full', stubApi(serving({ 1: [task(1, [2])] })).client)
    const rects = state.map.rects

    data.archivedGroups = [archived(2, 4)]
    await state.initMap(stubApi(serving({})).client)

    expect(state.map.rects).toBe(rects)
    expect(state.map.placed[0].main).toBe(4)
  })
})

describe('archived top-level groups', () => {
  const gone = { ...group(2), archived: true } as Group
  const byGroup = { 1: [task(1, [1])], 2: [task(2, [2])] }

  it('leave their tasks in the no-group area instead of off the map', async () => {
    data.archivedGroups = [gone]
    await laidOut([group(1)], byGroup)
    await state.ensureLoaded([1, NO_GROUP], 'full', stubApi(serving(byGroup)).client)

    expect(placedIds()).toEqual([1, 2])
    expect(state.map.placed.find((p) => p.id === 2)!.main).toBe(NO_GROUP)
  })
})

describe('reset after a filter change', () => {
  it('drops the cards of the old filter in the overview, which nothing would otherwise replace', async () => {
    const byGroup = { 1: [task(1, [1])] }
    await laidOut([group(1)], byGroup)
    const { client } = stubApi(serving(byGroup))
    await state.ensureLoaded([1], 'full', client)

    filter.statuses = ['ToDo']
    state.reset()
    await state.ensureLoaded([1], 'overview', client)

    expect(state.map.tasks.size).toBe(0)
    expect(state.map.placed).toEqual([])
  })
})

describe('a layout from partial counts', () => {
  it('is used but not saved for the next visit', async () => {
    data.groups = [group(1), group(2)]
    vi.spyOn(console, 'warn').mockImplementation(() => {})
    const stub = stubApi((q) => {
      if (isCount(q)) return q.get('groupId') === '2' ? json({ title: 'No' }, 500) : json({ items: [], total: 3 })
      return serving({ 1: [task(1, [1])] })(q)
    })

    await state.initMap(stub.client)

    expect(state.map.rects.size).toBeGreaterThan(0)
    expect(stored.size).toBe(0)
  })
})

describe('ensureLoaded', () => {
  it('loads each visible group once and places the tasks', async () => {
    const byGroup = { 1: [task(1, [1]), task(3, [1, 2])], 2: [task(2, [2]), task(3, [1, 2])], 3: [task(4, [3])] }
    await laidOut([group(1), group(2), group(3)], byGroup)
    const { client, calls } = stubApi(serving(byGroup))

    await state.ensureLoaded([1, 2], 'full', client)
    await state.ensureLoaded([1, 2], 'full', client)

    expect(calls.map(groupOf).sort()).toEqual(['1', '2'])
    expect(calls[0].get('topLevel')).toBe('true')
    expect(calls[0].get('order')).toBe('Asc')
    expect([...state.map.tasks.keys()].sort()).toEqual([1, 2, 3])
    expect(placedIds()).toEqual([1, 2, 3])
    expect(state.map.overflow).toEqual([])
    expect(state.map.error).toBe('')
  })

  it('does nothing in the overview', async () => {
    await laidOut([group(1)])
    const { client, calls } = stubApi(serving({ 1: [task(1, [1])] }))
    await state.ensureLoaded([1], 'overview', client)
    expect(calls).toEqual([])
  })

  it('narrows the pages by the filter', async () => {
    filter.search = 'plants'
    await laidOut([group(1)])
    const { client, calls } = stubApi(serving({}))
    await state.ensureLoaded([1], 'chip', client)
    expect(calls[0].get('search')).toBe('plants')
  })

  it('loads every page of the visible groups, 4 requests at a time and one per group', async () => {
    const byGroup = Object.fromEntries([1, 2, 3, 4, 5, 6].map((id) => [id, many(120, [id], id * 1000)]))
    await laidOut([1, 2, 3, 4, 5, 6].map((id) => group(id, 120)), byGroup)
    const { client, calls, flight } = stubApi(serving(byGroup))

    const first = state.ensureLoaded([1, 2, 3, 4, 5, 6], 'full', client)
    const second = state.ensureLoaded([1, 2, 3, 4, 5, 6], 'full', client)
    await Promise.all([first, second])

    expect(calls).toHaveLength(12)
    expect(flight.most).toBe(4)
    expect(flight.perGroup).toBe(1)
    expect(state.map.tasks.size).toBe(720)
  })

  it('stops loading pages of groups that left the view', async () => {
    const byGroup = { 1: many(250, [1]), 2: many(10, [2], 1000) }
    await laidOut([group(1, 250), group(2)], byGroup)
    const { client, calls } = stubApi(serving(byGroup))

    const first = state.ensureLoaded([1], 'full', client)
    const second = state.ensureLoaded([2], 'full', client)
    await Promise.all([first, second])

    expect(calls.filter((q) => groupOf(q) === '1')).toHaveLength(1)
    expect(calls.filter((q) => groupOf(q) === '2')).toHaveLength(1)
  })

  it('keeps shown cards where they are when a later page brings older tasks', async () => {
    const byGroup = { 1: [task(50, [1, 2]), task(51, [1, 2])], 2: [task(2, [1, 2]), task(3, [1, 2])] }
    await laidOut([group(1), group(2)], byGroup, many(8, [1, 2]))
    const { client } = stubApi(serving(byGroup))
    await state.ensureLoaded([1], 'full', client)
    const before = state.map.placed.map((p) => `${p.id}@${p.x},${p.y}`)

    await state.ensureLoaded([2], 'full', client)

    expect(placedIds()).toEqual([2, 3, 50, 51])
    expect(state.map.placed.map((p) => `${p.id}@${p.x},${p.y}`)).toEqual(expect.arrayContaining(before))
  })

  it('sends nothing for a group the filter rules out, and does not ask again', async () => {
    filter.groupIds = [1]
    await laidOut([group(1)])
    const { client, calls } = stubApi(serving({}))
    await state.ensureLoaded([NO_GROUP], 'full', client)
    await state.ensureLoaded([NO_GROUP], 'full', client)
    expect(calls).toEqual([])
  })

  it('still loads the groups behind a ruled out one', async () => {
    filter.groupIds = [1]
    await laidOut([1, 2, 3, 4, 5].map((id) => group(id)))
    const { client, calls } = stubApi(serving({}))
    await state.ensureLoaded([NO_GROUP, 1, 2, 3, 4, 5], 'full', client)
    expect(calls).toHaveLength(5)
  })

  it('keeps only ungrouped tasks for the no group area, paging by what the API sent', async () => {
    const byGroup = { 1: many(150, [1]), [NO_GROUP]: [task(200, []), task(201, [])] }
    await laidOut([group(1, 150)], byGroup)
    const { client, calls } = stubApi(serving(byGroup))

    await state.ensureLoaded([NO_GROUP], 'full', client)

    expect(calls.map((q) => q.get('offset'))).toEqual(['0', '100'])
    expect(calls.every((q) => !q.has('groupId'))).toBe(true)
    expect([...state.map.tasks.keys()]).toEqual([200, 201])
  })

  it('goes on when a no group page holds only grouped tasks', async () => {
    await laidOut([group(1)])
    const { client, calls } = stubApi(serving({ 1: many(1500, [1]) }))
    await state.ensureLoaded([NO_GROUP], 'full', client)
    await state.ensureLoaded([NO_GROUP], 'full', client)
    // 10 pages and no more.
    expect(calls).toHaveLength(10)
    expect(state.map.tasks.size).toBe(0)
    expect(state.map.overflow).toEqual([])
  })

  it('loads at most 10 pages of a group and counts the rest as hidden', async () => {
    expect(MAX_GROUP_PAGES).toBe(10)
    const byGroup = { 1: many(1250, [1]) }
    await laidOut([group(1, 1250)], byGroup)
    const { client, calls } = stubApi(serving(byGroup))

    await state.ensureLoaded([1], 'full', client)
    await state.ensureLoaded([1], 'full', client)

    expect(calls).toHaveLength(10)
    expect(state.map.tasks.size).toBe(1000)
    expect(state.map.placed).toHaveLength(1000)
    expect(state.map.overflow).toEqual([{ main: 1, count: 250 }])
  })

  it('adds the tasks not loaded to those without a slot', async () => {
    const byGroup = { 1: many(1250, [1]) }
    await laidOut([group(1, 10)], byGroup)
    await state.ensureLoaded([1], 'full', stubApi(serving(byGroup)).client)
    expect(state.map.placed.length).toBeLessThan(1000)
    expect(state.map.overflow).toEqual([{ main: 1, count: 1250 - state.map.placed.length }])
  })

  it('gives every group its first page before any gets a second', async () => {
    const ids = [1, 2, 3, 4, 5, 6]
    const byGroup = Object.fromEntries(ids.map((id) => [id, many(250, [id], id * 1000)]))
    await laidOut(ids.map((id) => group(id, 250)), byGroup)
    const { client, calls } = stubApi(serving(byGroup))

    await state.ensureLoaded(ids, 'full', client)

    expect(calls.slice(0, 6).map((q) => `${groupOf(q)}@${q.get('offset')}`).sort()).toEqual(ids.map((id) => `${id}@0`))
    expect(calls.slice(6, 12).every((q) => q.get('offset') === '100')).toBe(true)
  })

  it('places pages that arrive close together at once, and the last ones when loading ends', async () => {
    await laidOut([group(1, 400)])
    vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout'] })
    const all = many(400, [1])
    const held: (() => void)[] = []
    const client = instantApi((q) => new Promise((resolve) => held.push(() => resolve(page(all, q)))))
    const answer = async (pages: number) => {
      await until(() => held.length === pages)
      held[pages - 1]()
      await until(() => state.map.tasks.size === pages * 100)
    }

    const running = state.ensureLoaded([1], 'full', client)
    await answer(1)
    expect(state.map.placed).toHaveLength(0)
    vi.advanceTimersByTime(149)
    expect(state.map.placed).toHaveLength(0)
    vi.advanceTimersByTime(1)
    expect(state.map.placed).toHaveLength(100)

    await answer(2)
    vi.advanceTimersByTime(100)
    await answer(3)
    expect(state.map.placed).toHaveLength(100)
    vi.advanceTimersByTime(50)
    expect(state.map.placed).toHaveLength(300)

    await answer(4)
    await running
    expect(state.map.placed).toHaveLength(400)
  })

  it('does not retry a failed group until reset', async () => {
    await laidOut([group(1), group(2)])
    const answer = serving({ 2: [task(2, [2])] })
    const { client, calls } = stubApi((q) => (groupOf(q) === '1' ? json({}, 500) : answer(q)))

    await state.ensureLoaded([1, 2], 'full', client)
    await state.ensureLoaded([1, 2], 'full', client)

    expect(calls.filter((q) => groupOf(q) === '1')).toHaveLength(1)
    expect(state.map.error).toBe('Could not load some tasks.')
    expect(placedIds()).toEqual([2])

    state.reset()
    expect(state.map.error).toBe('')
    await state.ensureLoaded([1], 'full', client)
    expect(calls.filter((q) => groupOf(q) === '1')).toHaveLength(2)
  })

  it('a 401 while loading flags login via handleApiError and sets no error', async () => {
    await laidOut([1, 2, 3, 4, 5, 6].map((id) => group(id)))
    const { client, calls } = stubApi(() => new Response(null, { status: 401 }))

    await state.ensureLoaded([1, 2, 3, 4, 5, 6], 'full', client)

    expect(session.needsLogin).toBe(true)
    expect(session.accountsOn).toBe(true)
    expect(state.map.error).toBe('')
    expect(logged).not.toHaveBeenCalled()
    // The groups still waiting are not sent after the first refusal.
    expect(calls).toHaveLength(4)
  })

  it('discards a page that arrives after reset', async () => {
    await laidOut([group(1)])
    const held = gate()
    const old = stubApi(held.wait)
    const running = state.ensureLoaded([1], 'full', old.client)
    await vi.waitFor(() => expect(held.waiting).toHaveLength(1))

    state.reset()
    const fresh = stubApi(serving({ 1: [task(7, [1])] }))
    await state.ensureLoaded([1], 'full', fresh.client)
    held.waiting[0](json({ items: [task(1, [1])], total: 1 }))
    await running

    expect(placedIds()).toEqual([7])
    expect([...state.map.tasks.keys()]).toEqual([7])
    expect(old.calls).toHaveLength(1)
  })

  it('discards a failure that arrives after reset', async () => {
    await laidOut([group(1)])
    const held = gate()
    const running = state.ensureLoaded([1], 'full', stubApi(held.wait).client)
    await vi.waitFor(() => expect(held.waiting).toHaveLength(1))
    state.reset()
    held.waiting[0](json({}, 500))
    await running
    expect(state.map.error).toBe('')
  })
})

describe('ensureStats', () => {
  const counting = (q: URLSearchParams) => {
    const waiting = q.getAll('status').join() === 'Waiting'
    const total = q.has('followUpTo') ? 1 : q.has('overdue') ? 2 : q.has('dueFrom') ? 3 : waiting ? 4 : 9
    return json({ items: [], total })
  }

  it('caches and does at most 4 requests at a time', async () => {
    vi.useFakeTimers({ toFake: ['Date'] })
    vi.setSystemTime(new Date(2026, 11, 2, 12))
    await laidOut([group(1), group(2), group(3)])
    const { client, calls, flight } = stubApi(counting)

    const first = state.ensureStats([1, 2], client)
    const second = state.ensureStats([2, 3], client)
    await Promise.all([first, second])
    await state.ensureStats([1, 2, 3], client)

    expect(calls).toHaveLength(15)
    expect(flight.most).toBe(4)
    expect(state.map.stats.get(1)).toEqual({ open: 9, overdue: 2, dueThisWeek: 3, waiting: 4, followUpDue: 1 })
    const chase = calls.find((q) => q.has('followUpTo'))!
    expect([chase.get('followUpTo'), chase.getAll('status').join()]).toEqual(['2026-12-02', 'Waiting'])
    expect([...state.map.stats.keys()].sort()).toEqual([1, 2, 3])
    expect(calls.every((q) => isCount(q) && q.get('topLevel') === 'true')).toBe(true)
    const week = calls.find((q) => q.has('dueFrom'))!
    expect([week.get('dueFrom'), week.get('dueTo')]).toEqual(['2026-12-02', '2026-12-08'])
  })

  it('waits for a count already running', async () => {
    await laidOut([group(1)])
    const { client } = stubApi(counting)
    const first = state.ensureStats([1], client)
    await state.ensureStats([1], client)
    expect(state.map.stats.has(1)).toBe(true)
    await first
  })

  const open = (id: number, groupIds: number[], more: Partial<Task> = {}) =>
    ({ ...task(id, groupIds), status: 'ToDo', dueDate: null, followUpDate: null, ...more }) as Task

  it('counts the tasks with no group here, as the API cannot ask for them', async () => {
    vi.useFakeTimers({ toFake: ['Date'] })
    vi.setSystemTime(new Date(2026, 11, 2, 12))
    await laidOut([group(1)])
    const all = [
      open(1, [], { dueDate: '2026-12-01T09:00:00' }),
      open(2, [], { dueDate: '2026-12-04T09:00:00' }),
      open(3, [], { status: 'Waiting', followUpDate: '2026-12-02T00:00:00' }),
      open(4, [], { status: 'Waiting', followUpDate: '2026-12-20T00:00:00' }),
      open(5, [1], { dueDate: '2026-12-01T09:00:00' }),
    ]
    const { client, calls } = stubApi((q) => page(all, q))

    await state.ensureStats([NO_GROUP], client)

    expect(state.map.stats.get(NO_GROUP)).toEqual({ open: 4, overdue: 1, dueThisWeek: 1, waiting: 2, followUpDue: 1 })
    expect(calls).toHaveLength(1)
    expect(calls[0].get('topLevel')).toBe('true')
    expect(calls[0].has('groupId')).toBe(false)
  })

  it('says there may be more when there are too many tasks to go through', async () => {
    await laidOut([group(1)])
    const all = Array.from({ length: 1200 }, (_, i) => open(i + 1, []))
    const { client, calls } = stubApi((q) => page(all, q))

    await state.ensureStats([NO_GROUP], client)

    expect(calls).toHaveLength(10)
    expect(state.map.stats.get(NO_GROUP)).toMatchObject({ open: 1000, more: true })
  })

  it('counts no task without a group, and asks nothing, when the filter names a group', async () => {
    filter.groupIds = [1]
    await laidOut([group(1)])
    const { client, calls } = stubApi(counting)

    await state.ensureStats([NO_GROUP], client)

    expect(calls).toEqual([])
    expect(state.map.stats.get(NO_GROUP)).toMatchObject({ open: 0, overdue: 0 })
  })

  it('counts the no group area again after tasks joined or left a group', async () => {
    await laidOut([group(1), group(2)])
    const { client } = stubApi((q) => (isCount(q) ? counting(q) : page([open(1, [])], q)))
    await state.ensureStats([1, 2, NO_GROUP], client)

    data.revision++
    state.recountGroups([1], data.revision - 1)

    expect([...state.map.stats.keys()]).toEqual([2])
  })

  it('counts what the filter rules out as 0 without a request', async () => {
    filter.statuses = ['Waiting']
    await laidOut([group(1)])
    const { client, calls } = stubApi(counting)
    await state.ensureStats([1], client)
    // Every count can still match a waiting task.
    expect(calls).toHaveLength(5)

    filter.statuses = ['Done']
    state.reset()
    await state.ensureStats([1], client)
    expect(calls).toHaveLength(5)
    expect(state.map.stats.get(1)).toEqual({ open: 0, overdue: 0, dueThisWeek: 0, waiting: 0, followUpDue: 0 })
  })

  it('does not retry a failed group until reset', async () => {
    await laidOut([group(1)])
    const failing = stubApi(() => json({}, 500))
    await state.ensureStats([1], failing.client)
    await state.ensureStats([1], failing.client)
    expect(failing.calls).toHaveLength(5)
    expect(state.map.stats.size).toBe(0)
    expect(state.map.error).toBe('Could not load group counts.')

    state.reset()
    await state.ensureStats([1], stubApi(counting).client)
    expect(state.map.stats.get(1)?.open).toBe(9)
  })

  it('a 401 flags login and sets no error', async () => {
    await laidOut([group(1)])
    await state.ensureStats([1], stubApi(() => new Response(null, { status: 401 })).client)
    expect(session.needsLogin).toBe(true)
    expect(state.map.error).toBe('')
  })

  it('discards counts that arrive after reset and sends none still queued', async () => {
    await laidOut([group(1), group(2)])
    const held = gate()
    const old = stubApi(held.wait)
    const running = state.ensureStats([1, 2], old.client)
    await vi.waitFor(() => expect(held.waiting).toHaveLength(4))

    data.revision++
    state.reset()
    for (const answer of held.waiting) answer(json({ items: [], total: 5 }))
    await running

    expect(state.map.stats.size).toBe(0)
    expect(old.calls).toHaveLength(4)
  })

  it('keeps the counts over a reset while the data and the filter are the same', async () => {
    await laidOut([group(1)])
    const { client, calls } = stubApi(counting)
    await state.ensureStats([1], client)

    // As when the map is opened again.
    state.reset()
    await state.ensureStats([1], client)
    expect(calls).toHaveLength(5)
    expect(state.map.stats.get(1)?.open).toBe(9)

    data.revision++
    state.reset()
    expect(state.map.stats.size).toBe(0)
    await state.ensureStats([1], client)
    expect(calls).toHaveLength(10)

    filter.search = 'plants'
    state.reset()
    expect(state.map.stats.size).toBe(0)
    await state.ensureStats([1], client)
    expect(calls).toHaveLength(15)
  })

  it('counts again on another day', async () => {
    vi.useFakeTimers({ toFake: ['Date'] })
    vi.setSystemTime(new Date(2026, 11, 2, 12))
    await laidOut([group(1)])
    const { client, calls } = stubApi(counting)
    await state.ensureStats([1], client)

    vi.setSystemTime(new Date(2026, 11, 3, 12))
    await state.ensureStats([1], client)

    expect(calls).toHaveLength(10)
  })

  it('counts again only the changed groups and their parents, when told which', async () => {
    await laidOut([group(1), group(2, 10, 1), group(3)])
    const { client, calls } = stubApi(counting)
    await state.ensureStats([1, 2, 3], client)

    data.revision++
    state.recountGroups([2], data.revision - 1)
    state.reset()

    expect([...state.map.stats.keys()]).toEqual([3])
    await state.ensureStats([1, 2, 3], client)
    expect(calls.slice(15).map(groupOf).sort()).toEqual(['1', '1', '1', '1', '1', '2', '2', '2', '2', '2'])
  })

  it('counts everything again for a change it was not told of, or with a filter on groups', async () => {
    await laidOut([group(1), group(2)])
    const { client } = stubApi(counting)
    await state.ensureStats([1, 2], client)

    data.revision += 2
    state.recountGroups([2], data.revision - 1)
    state.reset()
    expect(state.map.stats.size).toBe(0)

    // The groups share the filter's tasks, so joining one changes the counts of others.
    filter.groupIds = [2]
    await state.ensureStats([1], client)
    data.revision++
    state.recountGroups([2], data.revision - 1)
    state.reset()
    expect(state.map.stats.size).toBe(0)
  })

  it('does not take an answer from before the change for a changed group', async () => {
    await laidOut([group(1)])
    const held = gate()
    const running = state.ensureStats([1], stubApi(held.wait).client)
    await vi.waitFor(() => expect(held.waiting).toHaveLength(4))

    data.revision++
    state.recountGroups([1], data.revision - 1)
    // The fifth is not sent.
    for (const answer of held.waiting) answer(json({ items: [], total: 5 }))
    await running

    expect(state.map.stats.size).toBe(0)
    expect(held.waiting).toHaveLength(4)
  })

  it('sends none still queued once stopped', async () => {
    await laidOut([group(1), group(2)])
    const held = gate()
    const old = stubApi(held.wait)
    const running = state.ensureStats([1, 2], old.client)
    await vi.waitFor(() => expect(held.waiting).toHaveLength(4))

    state.stopStats()
    for (const answer of held.waiting) answer(json({ items: [], total: 5 }))
    await running

    expect(old.calls).toHaveLength(4)
    expect(state.map.stats.size).toBe(0)
    expect(state.map.error).toBe('')
    // Stopped is not failed: the next view counts them.
    await state.ensureStats([1, 2], stubApi(counting).client)
    expect(state.map.stats.size).toBe(2)
  })

  it('sends none still queued after a 401', async () => {
    await laidOut([1, 2, 3, 4].map((id) => group(id)))
    const { client, calls } = stubApi(() => new Response(null, { status: 401 }))

    await state.ensureStats([1, 2, 3, 4], client)

    expect(calls).toHaveLength(4)
    expect(session.needsLogin).toBe(true)
    expect(state.map.error).toBe('')
  })
})

describe('evictFar', () => {
  const everything = { x: -1e7, y: -1e7, w: 2e7, h: 2e7 }
  const nowhere = { x: 1e7, y: 1e7, w: 100, h: 100 }

  /** The area evictFar keeps around a view. */
  const kept = (v: Rect) => ({ x: v.x - v.w, y: v.y - v.h, w: 3 * v.w, h: 3 * v.h })
  /** A tiny window on the top left corner of a group. */
  const cornerOf = (id: number) => {
    const { x, y } = state.map.rects.get(id)!
    return { x, y, w: 10, h: 10 }
  }
  const reaches = (view: Rect, id: number) => overlaps(kept(view), state.map.rects.get(id)!)

  /** Lays the groups out with these task counts and loads them all. */
  async function loaded(byGroup: Record<number, Task[]>, taskCounts: Record<number, number>) {
    const ids = Object.keys(byGroup).map(Number)
    await laidOut(
      ids.map((id) => group(id, taskCounts[id])),
      byGroup,
    )
    const stub = stubApi(serving(byGroup))
    await state.ensureLoaded(ids, 'full', stub.client)
    return stub
  }

  it('does nothing under 1500 tasks', async () => {
    const { client, calls } = await loaded({ 1: many(100, [1]) }, { 1: 100 })

    state.evictFar(nowhere)

    expect(state.map.tasks.size).toBe(100)
    expect(state.map.placed).toHaveLength(100)
    await state.ensureLoaded([1], 'full', client)
    expect(calls).toHaveLength(1)
  })

  it('drops tasks far from the view and loads their groups again', async () => {
    const byGroup = { 1: many(800, [1]), 2: many(800, [2], 1000) }
    const { client, calls } = await loaded(byGroup, { 1: 800, 2: 800 })
    expect(state.map.tasks.size).toBe(1600)
    const sent = calls.length
    const before = positions()

    state.evictFar(everything)
    expect(state.map.tasks.size).toBe(1600)

    const view = cornerOf(1)
    expect(reaches(view, 2)).toBe(false)
    state.evictFar(view)

    // The whole of group 1 stays, also the cards far from the view.
    expect(taskIds()).toEqual(byGroup[1].map((t) => t.id))
    expect(placedIds()).toEqual(taskIds())
    const outside = state.map.placed.filter((p) => !overlaps(kept(view), { x: p.x, y: p.y, w: CARD.w, h: CARD.h }))
    expect(outside.length).toBeGreaterThan(0)

    await state.ensureLoaded([1, 2], 'full', client)
    const again = calls.slice(sent)
    expect(again.every((q) => groupOf(q) === '2')).toBe(true)
    expect(again.map((q) => q.get('offset'))).toEqual(['0', '100', '200', '300', '400', '500', '600', '700'])
    expect(positions()).toEqual(before)
  })

  it('sends no requests for small pans over more than 1500 loaded tasks', async () => {
    const byGroup = { 1: many(3000, [1]), 2: many(3000, [2], 10000) }
    const { client, calls } = await loaded(byGroup, { 1: 3000, 2: 3000 })
    expect(state.map.tasks.size).toBeGreaterThan(EVICT_ABOVE)
    const sent = calls.length
    const before = positions()
    // Zoomed in on the bottom of group 1, with group 2 below within reach and much of group 1 far.
    const first = state.map.rects.get(1)!
    const view = { x: first.x, y: first.y + first.h - 800, w: first.w, h: 800 }
    expect(reaches(view, 2)).toBe(true)
    expect(state.map.placed.some((p) => p.y + CARD.h < kept(view).y)).toBe(true)

    for (let i = 0; i < 40; i++) {
      view.x += 3
      await state.ensureLoaded([1], 'full', client)
      state.evictFar(view)
    }

    expect(calls).toHaveLength(sent)
    expect(state.map.tasks.size).toBe(2000)
    expect(positions()).toEqual(before)
  })

  it('drops no old card while a reload is on its way', async () => {
    // Group 1 has far more tasks than slots, so any slot freed would be taken at once.
    const byGroup = { 1: many(1000, [1]), 2: many(900, [2], 2000) }
    await loaded(byGroup, { 1: 10, 2: 900 })
    const before = positions()
    const view = cornerOf(1)
    expect(state.map.overflow[0].main).toBe(1)
    expect(state.map.placed.some((p) => p.main === 1 && p.y > kept(view).y + kept(view).h)).toBe(true)

    state.reset()
    let arrive = () => {}
    const onTheWay = new Promise<void>((resolve) => (arrive = resolve))
    const answer = serving(byGroup)
    const { client } = stubApi(async (q) => {
      await onTheWay
      return answer(q)
    })
    const running = state.ensureLoaded([1, 2], 'full', client)
    state.evictFar(view)
    expect(positions()).toEqual(before)
    arrive()
    await running

    expect(positions()).toEqual(before)
    expect(state.map.tasks.size).toBe(1900)
  })

  it('keeps the cursor of a group that lost nothing', async () => {
    const byGroup = { 1: many(1000, [1]), 2: many(600, [2], 2000), 3: [task(5000, [3])] }
    const { client, calls } = await loaded(byGroup, { 1: 10, 2: 10, 3: 10 })
    const sent = calls.length
    const view = cornerOf(3)
    expect([reaches(view, 1), reaches(view, 2)]).toEqual([false, false])

    state.evictFar(view)

    expect(taskIds()).toEqual([5000])
    await state.ensureLoaded([3], 'full', client)
    expect(calls).toHaveLength(sent)
  })

  it('drops the hidden tasks of a far group too', async () => {
    await loaded({ 1: many(1000, [1]), 2: many(900, [2], 2000) }, { 1: 10, 2: 10 })
    expect(state.map.overflow).toHaveLength(2)

    state.evictFar(nowhere)

    expect(state.map.tasks.size).toBe(0)
    expect(state.map.placed).toEqual([])
    expect(state.map.overflow).toEqual([])
  })

  it('forgets what a far group had left unloaded', async () => {
    await loaded({ 1: many(1250, [1]), 2: many(900, [2], 2000) }, { 1: 10, 2: 10 })
    state.evictFar(nowhere)
    expect(state.map.overflow).toEqual([])
  })

  it('never has two requests open for a group it evicts from while loading', async () => {
    const byGroup = { 1: many(1000, [1]), 2: many(900, [2], 2000) }
    await laidOut([group(1, 10), group(2, 10)], byGroup)
    const answer = serving(byGroup)
    let evicted = false
    const { client, calls, flight } = stubApi((q) => {
      if (groupOf(q) === '2' && q.get('offset') === '600' && !evicted) {
        evicted = true
        state.evictFar(nowhere)
      }
      return answer(q)
    })

    await state.ensureLoaded([1], 'full', client)
    await state.ensureLoaded([2], 'full', client)

    expect(evicted).toBe(true)
    expect(flight.perGroup).toBe(1)
    // 7 pages, then all 9 again: the page that was open during the eviction does not count.
    expect(calls.filter((q) => groupOf(q) === '2')).toHaveLength(16)
    expect(taskIds()).toEqual(byGroup[2].map((t) => t.id))
  })
})

describe('reset', () => {
  const both = (id: number) => task(id, [1, 2])
  /** Group 1 brings its newer tasks first, so the order on the map is not the order of age. */
  const outOfOrder = { 1: [both(50), both(51)], 2: [both(2), both(3)] }

  async function shownOutOfOrder() {
    await laidOut([group(1), group(2)], outOfOrder, many(8, [1, 2]))
    const stub = stubApi(serving(outOfOrder))
    await state.ensureLoaded([1], 'full', stub.client)
    await state.ensureLoaded([2], 'full', stub.client)
    return stub
  }

  it('keeps the layout and the shown cards, and loads from the start', async () => {
    const byGroup = { 1: [task(1, [1])] }
    await laidOut([group(1)], byGroup)
    const { client, calls } = stubApi(serving(byGroup))
    await state.ensureLoaded([1], 'full', client)
    const rects = state.map.rects
    const before = positions()

    state.reset()

    expect(state.map.rects).toBe(rects)
    expect(positions()).toEqual(before)
    expect(taskIds()).toEqual([1])

    const sent = calls.length
    await state.ensureLoaded([1], 'full', client)
    expect(calls).toHaveLength(sent + 1)
    expect(calls.at(-1)!.get('offset')).toBe('0')
    expect(positions()).toEqual(before)
  })

  it('moves only a regrouped task, and drops a task that is gone once loading ends', async () => {
    const first = { 1: [task(11, [1]), task(12, [1]), task(13, [1])], 2: [task(14, [2])] }
    await laidOut([group(1), group(2)], first)
    await state.ensureLoaded([1, 2], 'full', stubApi(serving(first)).client)
    const before = positions()

    state.reset()
    // 12 was deleted, 13 moved to group 2, and 5 is new and older than all of them.
    const then = { 1: [task(5, [1]), task(11, [1])], 2: [task(13, [2]), task(14, [2])] }
    await state.ensureLoaded([1, 2], 'full', stubApi(serving(then)).client)

    expect(taskIds()).toEqual([5, 11, 13, 14])
    expect(placedIds()).toEqual([5, 11, 13, 14])
    const after = positions()
    expect(after.get(11)).toBe(before.get(11))
    expect(after.get(14)).toBe(before.get(14))
    expect(after.get(13)).not.toBe(before.get(13))
    expect(state.map.placed.find((p) => p.id === 13)!.main).toBe(2)
  })

  it('keeps the old cards while the new ones are on their way', async () => {
    await shownOutOfOrder()
    const before = positions()
    state.reset()
    const held = gate()
    const answer = serving(outOfOrder)
    const { client } = stubApi((q) => (groupOf(q) === '1' ? answer(q) : held.wait()))

    const running = state.ensureLoaded([1, 2], 'full', client)
    await vi.waitFor(() => expect(held.waiting).toHaveLength(1))
    expect(positions()).toEqual(before)

    held.waiting[0](json({ items: [both(2)], total: 1 }))
    await running
    expect(placedIds()).toEqual([2, 50, 51])
    for (const [id, at] of positions()) expect(at).toBe(before.get(id))
  })

  it('keeps the cards in the overview until a load can replace them', async () => {
    const { client } = await shownOutOfOrder()
    const before = positions()

    state.reset()
    // Nothing is loaded for the overview, so nothing could take their place.
    await state.ensureLoaded([1, 2], 'overview', client)
    expect(positions()).toEqual(before)

    await state.ensureLoaded([1, 2], 'full', stubApi(serving({ 1: [both(50)] })).client)
    expect(placedIds()).toEqual([50])
  })

  it('keeps the cards when the zoom reaches the overview while a reload is on its way', async () => {
    await shownOutOfOrder()
    const before = positions()
    state.reset()
    const held = gate()
    const { client } = stubApi(held.wait)
    const running = state.ensureLoaded([1], 'full', client)
    await vi.waitFor(() => expect(held.waiting).toHaveLength(1))

    void state.ensureLoaded([1], 'overview', client)
    held.waiting[0](json({ items: [both(50)], total: 2 }))
    await running

    expect(positions()).toEqual(before)
  })

  it('gives a task loaded again later its old place', async () => {
    const { client } = await shownOutOfOrder()
    const before = positions()

    state.reset()
    await state.ensureLoaded([], 'full', client)
    expect(taskIds()).toEqual([])
    expect(state.map.placed).toEqual([])

    await state.ensureLoaded([2], 'full', client)
    await state.ensureLoaded([1], 'full', client)
    expect(positions()).toEqual(before)
  })

  it('drops the old cards of a group that fails to load again', async () => {
    await shownOutOfOrder()
    state.reset()
    await state.ensureLoaded([1, 2], 'full', stubApi(() => json({}, 500)).client)
    expect(taskIds()).toEqual([])
    expect(state.map.placed).toEqual([])
  })

  it('keeps the old cards when an answer from before it arrives', async () => {
    await shownOutOfOrder()
    state.reset()
    const held = gate()
    const early = state.ensureLoaded([1], 'full', stubApi(held.wait).client)
    await vi.waitFor(() => expect(held.waiting).toHaveLength(1))
    const before = positions()

    state.reset()
    held.waiting[0](json({ items: [], total: 0 }))
    await early

    expect(positions()).toEqual(before)
  })

  it('forgets the old places with a new layout', async () => {
    const { client } = await shownOutOfOrder()
    state.reset()
    data.groups = [group(1), group(2), group(3)]
    await state.initMap(client)
    await state.ensureLoaded([1, 2], 'full', client)
    for (const p of state.map.placed) {
      const card = { x: p.x, y: p.y, w: CARD.w, h: CARD.h }
      expect(contains(state.map.rects.get(p.main)!, card)).toBe(true)
    }
    expect(placedIds()).toEqual([2, 3, 50, 51])
  })
})

describe('updateTasks', () => {
  it('moves the cards of tasks already loaded and ignores the others', async () => {
    const byGroup = { 1: [task(1, [1]), task(2, [1])], 2: [] }
    await laidOut([group(1), group(2)], byGroup)
    const { client } = stubApi(serving(byGroup))
    await state.ensureLoaded([1], 'full', client)
    const at = (id: number) => state.map.placed.find((p) => p.id === id)!
    const still = at(2)

    state.updateTasks([task(1, [2]), task(99, [1])])

    expect(at(1).main).toBe(2)
    expect(at(2)).toEqual(still)
    expect(state.map.tasks.has(99)).toBe(false)
  })
})

/** The next visit: fresh modules, the same local storage. */
async function reopen() {
  vi.resetModules()
  state = await import('./map.svelte')
  ;({ createApi } = await import('../api/client'))
  ;({ data } = await import('./data.svelte'))
  ;({ filter } = await import('./filter.svelte'))
}

/** The saved layout with every rectangle moved, so that it can be told from a computed one. */
function shiftSaved(by: number) {
  for (const [name, text] of stored) {
    const saved = JSON.parse(text) as { key: string; rects: number[][] }
    for (const entry of saved.rects) entry[1] += by
    stored.set(name, JSON.stringify(saved))
  }
}

const corners = () => [...state.map.rects].map(([id, r]) => `${id}:${r.x},${r.y}`).sort()

describe('the cached layout', () => {
  const groups = () => [group(1), group(2)]

  /** Lays out once, then marks the saved copy and opens the map again. */
  async function visitedBefore() {
    await laidOut(groups(), {}, [task(9, [1, 2])])
    shiftSaved(1000)
    const expected = [...state.map.rects].map(([id, r]) => `${id}:${r.x + 1000},${r.y}`).sort()
    await reopen()
    data.groups = groups()
    return expected
  }

  it('is used on the next visit, without waiting for a sample', async () => {
    const expected = await visitedBefore()
    const { client, calls } = stubApi(serving({}))

    await state.initMap(client)

    expect(corners()).toEqual(expected)
    expect(calls).toEqual([])
    expect(state.map.loadingSample).toBe(false)
    expect(state.groupParents().get(2)).toBeNull()
  })

  it('is used when the groups arrive after the map has opened', async () => {
    const expected = await visitedBefore()
    data.groups = []
    const { client } = stubApi(serving({}))
    const early = state.initMap(client)
    data.loading = true
    data.groups = groups()
    data.loading = false
    await Promise.all([early, state.initMap(client)])

    expect(corners()).toEqual(expected)
  })

  it('is not used for other groups', async () => {
    const expected = await visitedBefore()
    data.groups = [group(1), group(2), group(3)]
    const { client, calls } = stubApi(serving({}))

    await state.initMap(client)

    expect(calls.filter(isSample)).toHaveLength(1)
    expect(state.map.rects.has(3)).toBe(true)
    expect(corners()).not.toEqual(expected)
  })

  it('is ignored when it does not cover exactly the groups', async () => {
    await visitedBefore()
    for (const [name, text] of stored) {
      const saved = JSON.parse(text) as { rects: number[][] }
      saved.rects = saved.rects.filter(([id]) => id !== 2)
      stored.set(name, JSON.stringify(saved))
    }
    const { client, calls } = stubApi(serving({}))

    await state.initMap(client)

    expect(calls.filter(isSample)).toHaveLength(1)
    expect(state.map.rects.has(2)).toBe(true)
  })

  it('is not overwritten when there are no groups, as after a failed load', async () => {
    await laidOut(groups())
    const before = [...stored.values()]
    await reopen()
    await laidOut([])
    expect([...stored.values()]).toEqual(before)
  })

  it('does not stop the map when local storage is blocked', async () => {
    vi.stubGlobal('localStorage', undefined)
    await laidOut(groups())
    expect(state.map.rects.size).toBe(3)

    const blocked = () => {
      throw new Error('blocked')
    }
    vi.stubGlobal('localStorage', { getItem: blocked, setItem: blocked })
    await reopen()
    await laidOut(groups())
    expect(state.map.rects.size).toBe(3)
    expect(state.map.error).toBe('')
  })
})

describe('retidy', () => {
  it('lays out from a new sample, saves, and places the cards anew', async () => {
    const byGroup = { 1: [task(1, [1])], 2: [task(2, [2])] }
    await laidOut([group(1), group(2)], byGroup, [])
    await state.ensureLoaded([1, 2], 'full', stubApi(serving(byGroup)).client)
    const apart = state.map.rects
    expect(overlaps(apart.get(1)!, apart.get(2)!)).toBe(false)
    const before = [...stored.values()]

    const { client, calls } = stubApi(serving(byGroup, [task(9, [1, 2])]))
    expect(await state.retidy(client)).toBe(true)

    expect(calls.filter(isSample)).toHaveLength(1)
    expect(overlaps(state.map.rects.get(1)!, state.map.rects.get(2)!)).toBe(true)
    expect([...stored.values()]).not.toEqual(before)
    expect(placedIds()).toEqual([1, 2])
    for (const p of state.map.placed) {
      expect(contains(state.map.rects.get(p.main)!, { x: p.x, y: p.y, w: CARD.w, h: CARD.h })).toBe(true)
    }
  })

  it('replaces a cached layout that the structure key would reuse', async () => {
    await laidOut([group(1), group(2)])
    const computed = corners()
    shiftSaved(1000)
    await reopen()
    data.groups = [group(1), group(2)]
    await state.initMap(stubApi(serving({})).client)
    expect(corners()).not.toEqual(computed)

    await state.retidy(stubApi(weighing(serving({}))).client)

    expect(corners()).toEqual(computed)
  })

  it('counts again when asked while an earlier count is still running, and lays out from the later one', async () => {
    await laidOut([group(1), group(2)])
    const counting = (first: number) => {
      return stubApi((q) => {
        if (!isCount(q)) return page([], q)
        return json({ items: [], total: q.get('groupId') === '1' ? first : 1 })
      })
    }
    const older = counting(400)
    const newer = counting(1)

    const [first, second] = await Promise.all([state.retidy(older.client), state.retidy(newer.client)])

    expect(newer.calls.filter(isCount)).toHaveLength(2)
    expect([first, second]).toEqual([false, true])
    expect(state.map.rects.get(1)!.w).toBe(state.map.rects.get(2)!.w)
  })

  it('keeps the layout when the sample fails, and says so', async () => {
    await laidOut([group(1)])
    const rects = state.map.rects

    expect(await state.retidy(stubApi(() => json({}, 500)).client)).toBe(false)

    expect(state.map.rects).toBe(rects)
    expect(state.map.error).toBe('Could not re-tidy the map.')
    expect(state.map.loadingSample).toBe(false)

    expect(await state.retidy(stubApi(serving({})).client)).toBe(true)
    expect(state.map.error).toBe('')
  })
})

describe('findCard', () => {
  /** Laid out, with a view that shows nothing yet, as when zoomed far out. */
  async function opened(byGroup: Record<number, Task[]>, groups = [group(1), group(2)]) {
    await laidOut(groups, byGroup, [])
    const stub = stubApi(serving(byGroup))
    await state.ensureLoaded([], 'overview', stub.client)
    return stub
  }

  it('loads the pages of the main group until the task is there, even in the overview', async () => {
    const byGroup = { 1: many(350, [1]), 2: many(5, [2], 5000) }
    const { calls } = await opened(byGroup, [group(1, 350), group(2)])
    const wanted = byGroup[1][150]

    const result = await state.findCard(wanted)

    expect(calls.map((q) => [groupOf(q), q.get('offset')])).toEqual([
      ['1', '0'],
      ['1', '100'],
    ])
    expect(result.state).toBe('found')
    if (result.state !== 'found') return
    expect(result.card).toEqual(state.map.placed.find((p) => p.id === wanted.id))
  })

  it('sends nothing for a task that is on the map already', async () => {
    const byGroup = { 1: [task(1, [1])] }
    await opened(byGroup)
    await state.findCard(byGroup[1][0])
    const { client, calls } = stubApi(serving(byGroup))
    await state.ensureLoaded([], 'overview', client)

    expect((await state.findCard(byGroup[1][0])).state).toBe('found')
    expect(calls).toEqual([])
  })

  it('finds a task without a group among the pages of all tasks', async () => {
    const lone = task(500, [])
    const { calls } = await opened({ 1: many(120, [1]), 2: [lone] })
    // Group 2 serves it only to put it in the list of all tasks.
    const result = await state.findCard(lone)
    expect(calls.every((q) => !q.has('groupId'))).toBe(true)
    expect(result.state).toBe('found')
  })

  it('stops at the page cap of a group', async () => {
    const byGroup = { 1: many(MAX_GROUP_PAGES * 100 + 150, [1]) }
    const { calls } = await opened(byGroup, [group(1, byGroup[1].length)])

    const result = await state.findCard(byGroup[1].at(-1)!)

    expect(result).toEqual({ state: 'capped', main: 1 })
    expect(calls).toHaveLength(MAX_GROUP_PAGES)
  })

  it('says a task is hidden when its group has no slot left for it', async () => {
    const byGroup = { 1: many(60, [1]) }
    await opened(byGroup, [group(1, 1)])

    const result = await state.findCard(byGroup[1].at(-1)!)

    expect(result).toEqual({ state: 'hidden', main: 1 })
  })

  it('says a task is absent when its group does not bring it', async () => {
    const { calls } = await opened({ 1: [task(1, [1])] })
    expect(await state.findCard(task(7, [1]))).toEqual({ state: 'absent', main: 1 })
    expect(calls).toHaveLength(1)
  })

  it('sends nothing when the filter rules the group out', async () => {
    filter.groupIds = [2]
    const { calls } = await opened({ 1: [task(1, [1])] })
    expect(await state.findCard(task(1, []))).toEqual({ state: 'absent', main: NO_GROUP })
    expect(calls).toEqual([])
  })

  it('says a page failed', async () => {
    await laidOut([group(1)])
    await state.ensureLoaded([], 'overview', stubApi(() => json({}, 500)).client)
    expect(await state.findCard(task(1, [1]))).toEqual({ state: 'failed', main: 1 })
    expect(state.map.error).toBe('Could not load some tasks.')
  })

  it('is stale before the view has said what to load', async () => {
    await laidOut([group(1)])
    expect(await state.findCard(task(1, [1]))).toEqual({ state: 'stale' })
  })

  it('is stale when the map starts over while it looks', async () => {
    const byGroup = { 1: many(250, [1]) }
    await opened(byGroup, [group(1, 250)])

    const looking = state.findCard(byGroup[1][220])
    state.reset()

    expect(await looking).toEqual({ state: 'stale' })
  })

  it('does not take a card from before a reset for an answer', async () => {
    const byGroup = { 1: [task(1, [1])] }
    await opened(byGroup)
    await state.findCard(byGroup[1][0])

    state.reset()
    // While something is loading, the cards from before are still there.
    const loading = state.ensureLoaded([2], 'full', stubApi(serving({})).client)
    expect(taskIds()).toEqual([1])

    expect((await state.findCard(byGroup[1][0])).state).toBe('absent')
    await loading
  })

  it('loads no further once the search is given up', async () => {
    const byGroup = { 1: many(550, [1]) }
    const { calls } = await opened(byGroup, [group(1, 550)])

    const looking = state.findCard(byGroup[1][520])
    state.cancelFind()

    expect(await looking).toEqual({ state: 'stale' })
    expect(calls).toHaveLength(1)
  })

  it('drops an older search for a newer one, and stops loading for it', async () => {
    const byGroup = { 1: many(550, [1]), 2: many(5, [2], 5000) }
    const { calls } = await opened(byGroup, [group(1, 550), group(2)])

    const first = state.findCard(byGroup[1][520])
    const second = state.findCard(byGroup[2][0])

    expect(await first).toEqual({ state: 'stale' })
    expect((await second).state).toBe('found')
    expect(calls.filter((q) => groupOf(q) === '1')).toHaveLength(1)
  })
})
