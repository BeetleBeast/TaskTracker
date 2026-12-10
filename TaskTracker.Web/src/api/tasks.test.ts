import { describe, expect, it } from 'vitest'
import { createApi } from './client'
import {
  completeTask,
  countTasks,
  createTask,
  createTaskOnce,
  getTask,
  listTasks,
  patchTask,
  reopenTask,
  setTaskGroups,
  setTaskMilestone,
} from './tasks'

type Seen = { url: string; method: string; ifMatch: string | null; body: unknown }

function stubApi(responseBody: unknown, status = 200) {
  const seen: Seen[] = []
  const stub = async (req: Request) => {
    const text = await req.clone().text()
    seen.push({
      url: req.url,
      method: req.method,
      ifMatch: req.headers.get('If-Match'),
      body: text ? JSON.parse(text) : undefined,
    })
    return new Response(JSON.stringify(responseBody), {
      status,
      headers: { 'Content-Type': 'application/json' },
    })
  }
  return { client: createApi(stub as unknown as typeof fetch, 'http://localhost'), seen }
}

describe('listTasks', () => {
  it('sends repeated array params', async () => {
    const { client, seen } = stubApi({ items: [], total: 7 })
    const page = await listTasks(
      { groupId: [1, 2], status: ['ToDo', 'Waiting'], topLevel: true, limit: 50 },
      client,
    )
    expect(seen).toHaveLength(1)
    expect(seen[0].method).toBe('GET')
    expect(seen[0].url).toContain('groupId=1&groupId=2')
    expect(seen[0].url).toContain('status=ToDo&status=Waiting')
    expect(seen[0].url).toContain('topLevel=true')
    expect(seen[0].url).toContain('limit=50')
    expect(page).toEqual({ items: [], total: 7 })
  })
})

describe('countTasks', () => {
  it('sends limit=1 and returns total', async () => {
    const { client, seen } = stubApi({ items: [], total: 12 })
    const total = await countTasks({ overdue: true }, client)
    expect(seen[0].url).toContain('limit=1')
    expect(seen[0].url).toContain('overdue=true')
    expect(total).toBe(12)
  })
})

describe('setTaskGroups', () => {
  it('sends PUT with If-Match and the full list', async () => {
    const task = { id: 5, version: 'V1', title: 'x' }
    const { client, seen } = stubApi(task)
    const result = await setTaskGroups({ id: 5, version: 'V1' }, [1, 2], client)
    expect(seen[0].method).toBe('PUT')
    expect(new URL(seen[0].url).pathname).toBe('/api/Tasks/5/groups')
    expect(seen[0].ifMatch).toBe('"V1"')
    expect(seen[0].body).toEqual({ groupIds: [1, 2] })
    expect(result).toEqual(task)
  })
})

describe('createTask', () => {
  it('posts the body and returns the task', async () => {
    const task = { id: 9, version: 'V1', title: 'Water plants' }
    const { client, seen } = stubApi(task, 201)
    const result = await createTask({ title: 'Water plants' }, client)
    expect(seen[0].method).toBe('POST')
    expect(new URL(seen[0].url).pathname).toBe('/api/Tasks')
    expect(seen[0].body).toEqual({ title: 'Water plants' })
    expect(result).toEqual(task)
  })
})

describe('changing one task', () => {
  const task = { id: 5, version: 'V1' }
  const path = (url: string) => new URL(url).pathname

  it('getTask reads it fresh', async () => {
    const { client, seen } = stubApi({ id: 5 })
    await getTask(5, client)
    expect([seen[0].method, path(seen[0].url)]).toEqual(['GET', '/api/Tasks/5'])
  })

  it('patchTask sends the fields given, nulls included, with If-Match', async () => {
    const { client, seen } = stubApi({ id: 5 })
    await patchTask(task, { priority: null }, client)
    expect([seen[0].method, path(seen[0].url), seen[0].ifMatch]).toEqual(['PATCH', '/api/Tasks/5', '"V1"'])
    expect(seen[0].body).toEqual({ priority: null })
  })

  it.each([
    ['complete', completeTask],
    ['reopen', reopenTask],
  ])('%s posts with If-Match', async (action, call) => {
    const { client, seen } = stubApi({ id: 5 })
    await call(task, client)
    expect([seen[0].method, path(seen[0].url), seen[0].ifMatch]).toEqual(['POST', `/api/Tasks/5/${action}`, '"V1"'])
  })

  it('setTaskMilestone puts the id, or null', async () => {
    const { client, seen } = stubApi({ id: 5 })
    await setTaskMilestone(task, null, client)
    expect([seen[0].method, path(seen[0].url), seen[0].ifMatch]).toEqual(['PUT', '/api/Tasks/5/milestone', '"V1"'])
    expect(seen[0].body).toEqual({ milestoneId: null })
  })
})

describe('createTaskOnce', () => {
  function keyedStub(status: number) {
    const keys: (string | null)[] = []
    const stub = async (req: Request) => {
      keys.push(req.headers.get('Idempotency-Key'))
      return new Response(JSON.stringify({ id: 4, title: 'A' }), { status, headers: { 'Content-Type': 'application/json' } })
    }
    return { client: createApi(stub as unknown as typeof fetch, 'http://localhost'), keys }
  }

  it('sends the key as Idempotency-Key and returns a new task', async () => {
    const { client, keys } = keyedStub(201)
    const task = await createTaskOnce({ title: 'A' }, 'k-1', client)
    expect(keys).toEqual(['k-1'])
    expect(task.id).toBe(4)
  })

  it('takes the 200 of a key the server already had as the task', async () => {
    const { client } = keyedStub(200)
    expect((await createTaskOnce({ title: 'A' }, 'k-1', client)).id).toBe(4)
  })
})
