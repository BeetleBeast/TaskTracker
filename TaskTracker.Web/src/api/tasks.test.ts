import { describe, expect, it } from 'vitest'
import { createApi } from './client'
import { countTasks, createTask, listTasks, setTaskGroups } from './tasks'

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
