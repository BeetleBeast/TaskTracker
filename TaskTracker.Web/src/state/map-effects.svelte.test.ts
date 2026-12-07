// @vitest-environment svelte-client
import { flushSync } from 'svelte'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createApi } from '../api/client'
import type { Group, Task } from '../api/types'
import { saveLayout, structureKey } from '../lib/group-map/layout-cache'
import { EVICT_ABOVE } from '../lib/group-map/loader'
// Imported once for the file: vi.resetModules() would give the module a Svelte runtime of its own,
// which the effects here could not see.
import { data } from './data.svelte'
import * as state from './map.svelte'

beforeEach(async () => {
  state.reset()
  // Loading nothing drops the cards that reset() leaves on the map.
  await state.ensureLoaded([], 'full')
})

const json = (body: unknown) => new Response(JSON.stringify(body), { headers: { 'Content-Type': 'application/json' } })

function stubApi(tasks: Task[]) {
  const calls: URLSearchParams[] = []
  const stub = async (req: Request) => {
    const query = new URL(req.url).searchParams
    calls.push(query)
    const offset = Number(query.get('offset') ?? 0)
    return json({ items: tasks.slice(offset, offset + Number(query.get('limit'))), total: tasks.length })
  }
  return { client: createApi(stub as unknown as typeof fetch, 'http://localhost'), calls }
}

const tasks = [1, 2].map((id) => ({ id, groupIds: [1], createdAt: `2026-01-0${id}` }) as Task)

const settle = async () => {
  for (let i = 0; i < 20; i++) await new Promise((resolve) => setTimeout(resolve, 2))
  flushSync()
}

/** Runs `body` in an effect and returns how often it ran. It gives up on a loop after 30 runs. */
async function effectRuns(body: () => void): Promise<number> {
  let runs = 0
  const stop = $effect.root(() => {
    $effect(() => {
      if (++runs <= 30) body()
    })
  })
  await settle()
  stop()
  return runs
}

async function laidOut() {
  data.groups = [{ id: 1, parentId: null, taskCount: 2, archived: false } as Group]
  const stub = stubApi(tasks)
  await state.initMap(stub.client)
  stub.calls.length = 0
  return stub
}

describe('calling the map from an effect', () => {
  it('initMap with a saved layout does not make it loop', async () => {
    const stored = new Map<string, string>()
    vi.stubGlobal('localStorage', {
      getItem: (key: string) => stored.get(key) ?? null,
      setItem: (key: string, value: string) => void stored.set(key, value),
    })
    const { client } = await laidOut()
    // Another structure and back again: the second one is taken from the storage.
    data.groups = [{ id: 7, parentId: null, taskCount: 1, archived: false } as Group]
    await state.initMap(client)
    data.groups = [{ id: 8, parentId: null, taskCount: 1, archived: false } as Group]
    await state.initMap(client)
    stored.clear()
    saveLayout(structureKey([{ id: 9, parentId: null }]), new Map([
      [-1, { x: -400, y: 0, w: 200, h: 100 }],
      [9, { x: 0, y: 0, w: 200, h: 100 }],
    ]))
    data.groups = [{ id: 9, parentId: null, taskCount: 1, archived: false } as Group]

    const runs = await effectRuns(() => void state.initMap(client))

    expect(runs).toBe(1)
    expect(state.map.rects.get(9)).toEqual({ x: 0, y: 0, w: 200, h: 100 })
    vi.unstubAllGlobals()
  })

  it('runs effects at all', async () => {
    await laidOut()
    expect(await effectRuns(() => void state.map.tasks.size)).toBe(1)
    let runs = 0
    const stop = $effect.root(() => {
      $effect(() => {
        runs++
        void state.map.tasks.size
      })
    })
    flushSync()
    state.map.tasks.set(9, tasks[0])
    flushSync()
    stop()
    expect(runs).toBe(2)
  })

  it('reset and ensureStats do not make it loop', async () => {
    const { client, calls } = await laidOut()
    const runs = await effectRuns(() => {
      state.reset()
      void state.ensureStats([1], client)
    })
    expect(runs).toBe(1)
    expect(calls).toHaveLength(5)
  })

  it('reset and ensureLoaded do not make it loop', async () => {
    const { client, calls } = await laidOut()
    await state.ensureLoaded([1], 'full', client)
    const runs = await effectRuns(() => {
      state.reset()
      void state.ensureLoaded([1], 'full', client)
    })
    expect(runs).toBe(1)
    expect(calls).toHaveLength(2)
  })

  it('ensureLoaded with nothing to load does not tie the effect to the map', async () => {
    const { client } = await laidOut()
    await state.ensureLoaded([1], 'full', client)
    const runs = await effectRuns(() => {
      state.reset()
      void state.ensureLoaded([1], 'overview', client)
    })
    expect(runs).toBe(1)
  })

  it('evictFar does not tie the effect to the loaded tasks', async () => {
    const { client } = await laidOut()
    let runs = 0
    const stop = $effect.root(() => {
      $effect(() => {
        runs++
        state.evictFar({ x: 0, y: 0, w: 1, h: 1 })
      })
    })
    flushSync()
    await state.ensureLoaded([1], 'full', client)
    await settle()
    for (let id = 100; state.map.tasks.size <= EVICT_ABOVE; id++) state.map.tasks.set(id, tasks[0])
    flushSync()
    stop()
    expect(runs).toBe(1)
  })
})
