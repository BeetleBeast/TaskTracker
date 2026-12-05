import { describe, expect, it, vi } from 'vitest'
import { ChangedElsewhereError, UnauthorizedError, createApi, ifMatch } from './client'

const reply = (status: number, body: unknown = {}) =>
  (async () =>
    new Response(JSON.stringify(body), {
      status,
      headers: { 'Content-Type': status >= 400 ? 'application/problem+json' : 'application/json' },
    })) as typeof fetch

describe('ifMatch', () => {
  it('quotes the version', () => {
    expect(ifMatch('00000000000007D1')).toEqual({ 'If-Match': '"00000000000007D1"' })
  })
})

describe('api client', () => {
  it('throws UnauthorizedError on 401', async () => {
    const api = createApi(reply(401), 'http://localhost')
    await expect(api.GET('/api/Tasks', {})).rejects.toBeInstanceOf(UnauthorizedError)
  })

  it.each([409, 412])('throws ChangedElsewhereError on %i', async (status) => {
    const api = createApi(reply(status), 'http://localhost')
    await expect(api.GET('/api/Tasks', {})).rejects.toBeInstanceOf(ChangedElsewhereError)
  })

  it('passes data through on 200', async () => {
    const api = createApi(reply(200, { hello: 'world' }), 'http://localhost')
    const { data } = await api.GET('/api/Tasks', {})
    expect(data).toEqual({ hello: 'world' })
  })
})

describe('ChangedElsewhereError', () => {
  it.each([409, 412])('carries the status %i', async (status) => {
    const api = createApi(reply(status, { detail: 'Why.' }), 'http://localhost')
    await expect(api.GET('/api/Tasks', {})).rejects.toMatchObject({ status, detail: 'Why.' })
  })
})

describe('watching for trouble', () => {
  const watched = (fetch: typeof globalThis.fetch) => {
    const watch = { failed: vi.fn(), worked: vi.fn() }
    return { watch, api: createApi(fetch, 'http://localhost', watch) }
  }

  it.each([500, 502, 503])('reports a %i as a failure', async (status) => {
    const { watch, api } = watched(reply(status))
    await api.GET('/api/Tasks', {})
    expect(watch.failed).toHaveBeenCalledOnce()
    expect(watch.worked).not.toHaveBeenCalled()
  })

  it('reports a request that got no answer, and still throws', async () => {
    const offline = (async () => {
      throw new TypeError('Failed to fetch')
    }) as typeof fetch
    const { watch, api } = watched(offline)
    await expect(api.GET('/api/Tasks', {})).rejects.toThrow('Failed to fetch')
    expect(watch.failed).toHaveBeenCalledOnce()
  })

  it('reports a success', async () => {
    const { watch, api } = watched(reply(200))
    await api.GET('/api/Tasks', {})
    expect(watch.worked).toHaveBeenCalledOnce()
    expect(watch.failed).not.toHaveBeenCalled()
  })

  // A refused request says nothing about the server or the database.
  it.each([400, 404])('says nothing about a %i', async (status) => {
    const { watch, api } = watched(reply(status))
    await api.GET('/api/Tasks', {})
    expect(watch.worked).not.toHaveBeenCalled()
    expect(watch.failed).not.toHaveBeenCalled()
  })
})

describe('an answer from what was kept', () => {
  it('is told apart: neither a success nor a failure', async () => {
    const kept = vi.fn(async () => new Response('{}', { headers: { 'Content-Type': 'application/json', 'X-TaskTracker-Cached-At': '2026-12-05T10:00:00.000Z' } }))
    const watch = { failed: vi.fn(), worked: vi.fn(), cached: vi.fn() }
    await createApi(kept, 'http://localhost', watch).GET('/api/Groups')
    expect(watch.cached).toHaveBeenCalledWith('2026-12-05T10:00:00.000Z')
    expect(watch.worked).not.toHaveBeenCalled()
    expect(watch.failed).not.toHaveBeenCalled()
  })
})
