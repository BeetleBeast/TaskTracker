import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createApi } from '../api/client'
import { bump, data, loadReference } from './data.svelte'
import { requestCached, requestWorked } from './health.svelte'
import { session } from './session.svelte'

function stubApi(respond: (url: string) => Response) {
  const stub = async (req: Request) => respond(req.url)
  return createApi(stub as unknown as typeof fetch, 'http://localhost')
}

const json = (body: unknown, status = 200) =>
  new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } })

beforeEach(() => {
  data.groups = []
  data.archivedGroups = []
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
      if (!url.includes('/api/Groups')) return json([{ id: 5, name: 'Beta' }])
      return json([
        { id: 1, name: 'Home', archived: false },
        { id: 2, name: 'Old', archived: true },
      ])
    })
    await loadReference(client)
    expect(data.groups.map((g) => g.name)).toEqual(['Home'])
    expect(data.milestones.map((m) => m.name)).toEqual(['Beta'])
    // Archived groups are kept apart: nothing offers them, but the map needs where they are.
    expect(data.archivedGroups.map((g) => g.name)).toEqual(['Old'])
    expect(urls.filter((u) => u.includes('/api/Groups'))).toEqual([expect.not.stringContaining('archived')])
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

describe('when the server is back after kept data was shown', () => {
  it('has the views read again', () => {
    vi.spyOn(console, 'warn').mockImplementation(() => {})
    const before = data.revision
    requestCached('2026-12-05T10:00:00.000Z')
    requestWorked()
    expect(data.revision).toBe(before + 1)
  })
})
