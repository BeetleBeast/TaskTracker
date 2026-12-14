import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import type { KeyValue } from '../phone/storage'

function memoryStore(): KeyValue & { data: Map<string, string> } {
  const data = new Map<string, string>()
  return { data, get: async (k) => data.get(k) ?? null, set: async (k, v) => void data.set(k, v) }
}

type Sent = { url: string; method?: string; headers: Headers; body?: string; credentials?: RequestCredentials }

/** A server that answers every request the same, and notes what it was sent. */
function server(status: number, body: unknown = {}) {
  const sent: Sent[] = []
  const fetchFn = async (input: RequestInfo | URL, init?: RequestInit) => {
    const request = input instanceof Request ? input : null
    sent.push({
      url: request ? request.url : String(input),
      method: init?.method ?? request?.method,
      headers: new Headers(init?.headers ?? request?.headers),
      body: init?.body as string | undefined,
      credentials: init?.credentials,
    })
    return Response.json(body, { status })
  }
  return { sent, fetchFn: fetchFn as typeof fetch }
}

async function load(isPhone: boolean) {
  vi.resetModules()
  vi.doMock('../phone/config', () => ({ isPhone, apiBase: isPhone ? 'https://tasks.example.test' : '', bundleVersion: '' }))
  return import('./auth')
}

afterEach(() => vi.unstubAllGlobals())

describe('in the phone app', () => {
  let auth: Awaited<ReturnType<typeof load>>
  let store: ReturnType<typeof memoryStore>
  beforeEach(async () => {
    auth = await load(true)
    store = memoryStore()
    await auth.loadAuth(store)
  })

  it('swaps the password for a token, and keeps the token and the email', async () => {
    const api = server(200, { token: 'secret-1', email: 'Me@Example.test' })
    vi.stubGlobal('fetch', api.fetchFn)

    expect(await auth.signIn('me@example.test', 'pass word')).toEqual({ ok: true })

    expect(api.sent).toHaveLength(1)
    expect(api.sent[0].url).toBe('https://tasks.example.test/api/account/device')
    expect(api.sent[0].method).toBe('POST')
    expect(JSON.parse(api.sent[0].body!)).toEqual({ email: 'me@example.test', password: 'pass word' })
    expect(auth.currentAccount()).toBe('me@example.test')
    expect([...store.data.values()].join()).toContain('secret-1')
    expect([...store.data.values()].join()).not.toContain('pass word')
  })

  it('sends the token with every request once it has one, and nothing before', async () => {
    const api = server(200, { token: 'secret-1', email: 'me@example.test' })
    const send = auth.authFetch(api.fetchFn)

    await send('https://tasks.example.test/api/Tasks')
    vi.stubGlobal('fetch', api.fetchFn)
    await auth.signIn('me@example.test', 'x')
    await send(new Request('https://tasks.example.test/api/Tasks', { method: 'POST', headers: { 'Idempotency-Key': 'k' } }))

    expect(api.sent[0].headers.get('Authorization')).toBeNull()
    expect(api.sent[2].headers.get('Authorization')).toBe('Bearer secret-1')
    expect(api.sent[2].headers.get('Idempotency-Key')).toBe('k')
  })

  it('has the token again after a restart, until it is forgotten', async () => {
    vi.stubGlobal('fetch', server(200, { token: 'secret-1', email: 'me@example.test' }).fetchFn)
    await auth.signIn('me@example.test', 'x')

    const restarted = await load(true)
    await restarted.loadAuth(store)
    const api = server(200)
    await restarted.authFetch(api.fetchFn)('https://tasks.example.test/api/Tasks')
    expect(api.sent[0].headers.get('Authorization')).toBe('Bearer secret-1')

    await restarted.forgetToken()
    await restarted.authFetch(api.fetchFn)('https://tasks.example.test/api/Tasks')
    expect(api.sent[1].headers.get('Authorization')).toBeNull()
  })

  it('tells who signed in, and who was before, before answering', async () => {
    const heard: [string, string | null][] = []
    auth.onSignedIn(async (account, before) => void heard.push([account, before]))
    for (const email of ['Ann@example.com', 'bob@example.com']) {
      vi.stubGlobal('fetch', server(200, { token: 't', email }).fetchFn)
      await auth.signIn(email, 'x')
    }
    expect(heard).toEqual([
      ['ann@example.com', null],
      ['bob@example.com', 'ann@example.com'],
    ])
  })

  it('keeps no token when refused or out of reach', async () => {
    vi.stubGlobal('fetch', server(401).fetchFn)
    expect(await auth.signIn('me@example.test', 'x')).toEqual({ ok: false, status: 401 })
    vi.stubGlobal('fetch', async () => {
      throw new TypeError('Failed to fetch')
    })
    expect(await auth.signIn('me@example.test', 'x')).toEqual({ ok: false, status: null })
    expect(auth.currentAccount()).toBeNull()
  })
})

describe('on the web', () => {
  it('signs in with the session cookie', async () => {
    const auth = await load(false)
    const api = server(200)
    vi.stubGlobal('fetch', api.fetchFn)

    expect(await auth.signIn('me@example.test', 'x')).toEqual({ ok: true })

    expect(api.sent[0].url).toBe('/api/account/login?useCookies=true')
    expect(api.sent[0].credentials).toBe('same-origin')
  })
})
