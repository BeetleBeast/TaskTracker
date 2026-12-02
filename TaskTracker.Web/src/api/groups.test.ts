import { describe, expect, it } from 'vitest'
import { createApi } from './client'
import { createGroup, listGroups } from './groups'

type Seen = { url: string; method: string; body: unknown }

function stubApi(responseBody: unknown, status = 200) {
  const seen: Seen[] = []
  const stub = async (req: Request) => {
    const text = await req.clone().text()
    seen.push({ url: req.url, method: req.method, body: text ? JSON.parse(text) : undefined })
    return new Response(JSON.stringify(responseBody), {
      status,
      headers: { 'Content-Type': 'application/json' },
    })
  }
  return { client: createApi(stub as unknown as typeof fetch, 'http://localhost'), seen }
}

describe('listGroups', () => {
  it('passes archived=false', async () => {
    const groups = [{ id: 1, name: 'Home' }]
    const { client, seen } = stubApi(groups)
    const result = await listGroups({ archived: false }, client)
    expect(seen[0].method).toBe('GET')
    expect(new URL(seen[0].url).pathname).toBe('/api/Groups')
    expect(seen[0].url).toContain('archived=false')
    expect(result).toEqual(groups)
  })
})

describe('createGroup', () => {
  it('posts the body', async () => {
    const group = { id: 2, name: 'Work' }
    const { client, seen } = stubApi(group, 201)
    const result = await createGroup({ name: 'Work' }, client)
    expect(seen[0].method).toBe('POST')
    expect(new URL(seen[0].url).pathname).toBe('/api/Groups')
    expect(seen[0].body).toEqual({ name: 'Work' })
    expect(result).toEqual(group)
  })
})
