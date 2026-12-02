import { beforeEach, describe, expect, it } from 'vitest'
import { createApi } from '../api/client'
import { bump, data, loadReference } from './data.svelte'
import { session } from './session.svelte'

function stubApi(respond: (url: string) => Response) {
  const stub = async (req: Request) => respond(req.url)
  return createApi(stub as unknown as typeof fetch, 'http://localhost')
}

const json = (body: unknown, status = 200) =>
  new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } })

beforeEach(() => {
  data.groups = []
  data.milestones = []
  data.revision = 0
  data.loading = false
  data.loadError = ''
  session.accountsOn = false
  session.needsLogin = false
})

describe('loadReference', () => {
  it('fills groups and milestones', async () => {
    const urls: string[] = []
    const client = stubApi((url) => {
      urls.push(url)
      return url.includes('/api/Groups') ? json([{ id: 1, name: 'Home' }]) : json([{ id: 5, name: 'Beta' }])
    })
    await loadReference(client)
    expect(data.groups.map((g) => g.name)).toEqual(['Home'])
    expect(data.milestones.map((m) => m.name)).toEqual(['Beta'])
    expect(urls.some((u) => u.includes('/api/Groups') && u.includes('archived=false'))).toBe(true)
    expect(data.loading).toBe(false)
  })

  it('records a failed load and clears it on the next successful one', async () => {
    await expect(loadReference(stubApi(() => json({}, 500)))).rejects.toThrow()
    expect(data.loadError).toBe('Could not load groups and milestones.')
    await loadReference(stubApi(() => json([])))
    expect(data.loadError).toBe('')
  })

  it('a 401 during loadReference flags login', async () => {
    const client = stubApi(() => new Response(null, { status: 401 }))
    await loadReference(client)
    expect(session.needsLogin).toBe(true)
    expect(session.accountsOn).toBe(true)
    expect(data.loading).toBe(false)
  })
})

describe('bump', () => {
  it('increments revision', () => {
    bump()
    bump()
    expect(data.revision).toBe(2)
  })
})
