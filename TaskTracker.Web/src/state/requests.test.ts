import { afterEach, describe, expect, it, vi } from 'vitest'
import type { KeyValue } from '../phone/storage'

const one = { id: 'u1', email: 'new@example.test', username: 'newcomer', requestedAt: '2026-12-14T12:00:00' }

type Sent = { url: string; method: string; headers: Headers }

/** Answers each request with the next of `answers`; the last one repeats. A number is a status, a list a 200. */
function server(...answers: (number | unknown[])[]) {
  const sent: Sent[] = []
  const fetchFn = async (input: RequestInfo | URL, init?: RequestInit) => {
    sent.push({ url: String(input), method: init?.method ?? 'GET', headers: new Headers(init?.headers) })
    const answer = answers.length > 1 ? answers.shift()! : answers[0]
    if (Array.isArray(answer)) return Response.json(answer)
    return new Response(null, { status: answer })
  }
  return { sent, fetchFn: fetchFn as typeof fetch }
}

const unreachable = (async () => {
  throw new TypeError('fetch failed')
}) as typeof fetch

async function load(isPhone = false) {
  vi.resetModules()
  vi.doMock('../phone/config', () => ({ isPhone, apiBase: isPhone ? 'https://tasks.example.test' : '', bundleVersion: '' }))
  const [store, session, auth] = await Promise.all([
    import('./requests.svelte'),
    import('./session.svelte'),
    import('../account/auth'),
  ])
  return { ...store, session: session.session, auth }
}

afterEach(() => vi.unstubAllGlobals())

describe('loadRequests', () => {
  it('holds the list, and that you are the admin', async () => {
    const page = await load()
    const api = server([one])

    await page.loadRequests(api.fetchFn)

    expect(page.requests.admin).toBe(true)
    expect(page.requests.waiting).toEqual([one])
    expect(api.sent[0].url).toBe('/api/account/requests')
  })

  it.each([404, 401])('is not the admin on %i', async (status) => {
    const page = await load()
    await page.loadRequests(server([one]).fetchFn)

    await page.loadRequests(server(status).fetchFn)

    expect(page.requests).toMatchObject({ admin: false, waiting: [] })
    expect(page.session.needsLogin).toBe(false)
  })

  it('keeps what it had when the server fails or cannot be reached', async () => {
    const page = await load()
    await page.loadRequests(server([one]).fetchFn)

    await page.loadRequests(server(500).fetchFn)
    await page.loadRequests(unreachable)

    expect(page.requests).toMatchObject({ admin: true, waiting: [one] })
    expect(page.session.needsLogin).toBe(false)
  })
})

describe.each([
  ['approveRequest', 'POST', '/api/account/requests/u1/approve'],
  ['declineRequest', 'DELETE', '/api/account/requests/u1'],
] as const)('%s', (name, method, url) => {
  it('tells the server and reads the list again', async () => {
    const page = await load()
    const api = server(204, [])

    await page[name]('u1', api.fetchFn)

    expect(api.sent.map((s) => [s.method, s.url])).toEqual([
      [method, url],
      ['GET', '/api/account/requests'],
    ])
    expect(api.sent[0].headers.get('X-TaskTracker-Client')).toBeTruthy()
    expect(page.requests.problem).toBe('')
  })

  it('says when the request was handled already, and reads the list again', async () => {
    const page = await load()
    const api = server(404, [])

    await page[name]('u1', api.fetchFn)

    expect(page.requests.problem).toBe('That request was already handled.')
    expect(api.sent).toHaveLength(2)
  })

  it('says when it did not go through', async () => {
    const page = await load()

    await page[name]('u1', unreachable)

    expect(page.requests.problem).toBe('Could not reach the server.')
  })

  it('shows the sign-in screen when the session has ended', async () => {
    const page = await load()

    await page[name]('u1', server(401).fetchFn)

    expect(page.session.needsLogin).toBe(true)
  })
})

describe('in the phone app', () => {
  it('calls the server with the token', async () => {
    const page = await load(true)
    const data = new Map([['tasktracker.auth', JSON.stringify({ token: 'secret-1', email: 'a@example.test' })]])
    const kept: KeyValue = { get: async (k) => data.get(k) ?? null, set: async (k, v) => void data.set(k, v) }
    await page.auth.loadAuth(kept)
    const api = server([one])

    await page.loadRequests(api.fetchFn)

    expect(api.sent[0].url).toBe('https://tasks.example.test/api/account/requests')
    expect(api.sent[0].headers.get('Authorization')).toBe('Bearer secret-1')
  })
})
