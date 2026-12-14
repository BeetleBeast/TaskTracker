import { describe, expect, it, vi } from 'vitest'
import { CACHED_HEADER, createData, createPages, routeFor, type CacheLike } from './offline'

const ORIGIN = 'https://tasks.example'
const SHELL = new Set(['/index.html', '/assets/index-abc.js', '/favicon.svg'])

const route = (path: string, more: Partial<{ method: string; mode: string }> = {}) =>
  routeFor({ method: 'GET', mode: 'cors', url: new URL(path, ORIGIN).href, ...more }, ORIGIN, SHELL)

describe('routeFor', () => {
  it('keeps what the app reads from the API', () => {
    expect(route('/api/Tasks?status=ToDo&offset=0')).toBe('data')
    expect(route('/api/Tasks/12')).toBe('data')
    expect(route('/api/Groups')).toBe('data')
  })

  it('asks for reminders and nothing else of the account without keeping them', () => {
    expect(route('/api/Tasks?remindFrom=2026-12-05T08%3A00%3A00')).toBe('live')
    expect(route('/api/calendar/feed')).toBe('pass')
    expect(route('/api/account/manage/info')).toBe('pass')
    // A stream that never ends: kept or timed out, it would be of no use.
    expect(route('/api/events')).toBe('pass')
    expect(route('/health')).toBe('pass')
    expect(route('/openapi/v1.json')).toBe('pass')
  })

  it('forgets what was kept on signing in or out, and leaves other writes alone', () => {
    expect(route('/api/account/logout', { method: 'POST' })).toBe('forget')
    expect(route('/api/account/login?useCookies=true', { method: 'POST' })).toBe('forget')
    expect(route('/api/Tasks/12', { method: 'PATCH' })).toBe('pass')
  })

  it('serves the app itself: pages and its own files', () => {
    expect(route('/', { mode: 'navigate' })).toBe('page')
    expect(route('/tasks/42', { mode: 'navigate' })).toBe('page')
    expect(route('/assets/index-abc.js')).toBe('file')
    expect(route('/favicon.svg')).toBe('file')
    expect(route('/something-else.png')).toBe('pass')
  })

  it('leaves another site alone', () => {
    expect(routeFor({ method: 'GET', mode: 'cors', url: 'https://maps.example/api/Tasks' }, ORIGIN, SHELL)).toBe('pass')
  })
})

/** A cache in memory, in insertion order as the real one. */
function memoryCache() {
  const kept = new Map<string, Response>()
  const cache: CacheLike = {
    match: async (url) => kept.get(String(url))?.clone(),
    put: async (url, response) => {
      kept.delete(String(url))
      kept.set(String(url), response)
    },
    delete: async (url) => kept.delete(url),
    keys: async () => [...kept.keys()].map((url) => ({ url })),
  }
  return { cache, kept }
}

const url = `${ORIGIN}/api/Tasks`
const request = { url } as Request
const ok = (body: string) => new Response(body, { status: 200, headers: { 'Content-Type': 'application/json' } })

function setup(more: { max?: number; timeoutMs?: number } = {}) {
  const { cache, kept } = memoryCache()
  const fetch = vi.fn<(request: Request) => Promise<Response>>(async () => ok('fresh'))
  const forget = vi.fn(async () => kept.clear())
  const data = createData({
    fetch,
    open: async () => cache,
    forget,
    now: () => new Date('2026-12-05T10:00:00Z'),
    timeoutMs: more.timeoutMs ?? 1000,
    max: more.max ?? 300,
  })
  return { data, fetch, forget, kept }
}

describe('data requests', () => {
  it('give the server’s answer and keep a copy marked with the time', async () => {
    const { data, kept } = setup()
    const response = await data.respond(request, true)
    expect(await response.text()).toBe('fresh')
    expect(response.headers.get(CACHED_HEADER)).toBeNull()
    expect(kept.get(url)!.headers.get(CACHED_HEADER)).toBe('2026-12-05T10:00:00.000Z')
  })

  it('give the kept copy when the server cannot be reached', async () => {
    const { data, fetch } = setup()
    await data.respond(request, true)
    fetch.mockRejectedValue(new TypeError('Failed to fetch'))
    const response = await data.respond(request, true)
    expect(await response.text()).toBe('fresh')
    expect(response.headers.get(CACHED_HEADER)).toBe('2026-12-05T10:00:00.000Z')
  })

  it('fail as before when nothing was kept', async () => {
    const { data, fetch } = setup()
    fetch.mockRejectedValue(new TypeError('Failed to fetch'))
    await expect(data.respond(request, true)).rejects.toThrow('Failed to fetch')
  })

  it.each([502, 503, 504])('take a gateway’s %i for an unreachable server', async (status) => {
    const { data, fetch } = setup()
    await data.respond(request, true)
    fetch.mockResolvedValue(new Response('', { status }))
    expect(await (await data.respond(request, true)).text()).toBe('fresh')
  })

  it('pass a server error on, so the app can say what is wrong', async () => {
    const { data, fetch } = setup()
    await data.respond(request, true)
    fetch.mockResolvedValue(new Response('broken', { status: 500 }))
    expect((await data.respond(request, true)).status).toBe(500)
  })

  it('forget everything on a 401', async () => {
    const { data, fetch, kept } = setup()
    await data.respond(request, true)
    fetch.mockResolvedValue(new Response('', { status: 401 }))
    expect((await data.respond(request, true)).status).toBe(401)
    expect(kept.size).toBe(0)
  })

  it('drop the copy of something that is gone', async () => {
    const { data, fetch, kept } = setup()
    await data.respond(request, true)
    fetch.mockResolvedValue(new Response('', { status: 404 }))
    await data.respond(request, true)
    expect(kept.size).toBe(0)
  })

  it('keep nothing of a live request', async () => {
    const { data, kept, fetch } = setup()
    await data.respond(request, false)
    expect(kept.size).toBe(0)
    fetch.mockRejectedValue(new TypeError('Failed to fetch'))
    await expect(data.respond(request, false)).rejects.toThrow()
  })

  it('do not keep an answer that arrives after signing out', async () => {
    const { data, fetch, kept } = setup()
    let answer!: (response: Response) => void
    fetch.mockImplementation(() => new Promise((resolve) => (answer = resolve)))
    const pending = data.respond(request, true)
    await vi.waitFor(() => expect(fetch).toHaveBeenCalled())
    await data.forget()
    answer(ok('the last user’s'))
    await pending
    expect(kept.size).toBe(0)
  })

  it('do not keep an answer that was still downloading at sign-out', async () => {
    const { data, fetch, kept, forget } = setup()
    let finish!: () => void
    const body = new ReadableStream({
      start: (stream) => {
        finish = () => {
          stream.enqueue(new TextEncoder().encode('the last user’s'))
          stream.close()
        }
      },
    })
    fetch.mockResolvedValue(new Response(body, { status: 200 }))
    const pending = data.respond(request, true)
    await new Promise((resolve) => setTimeout(resolve, 5))
    await data.forget()
    expect(forget).toHaveBeenCalled()
    finish()
    await pending
    expect(kept.size).toBe(0)
  })

  it('give the kept copy when the server is slow, and keep its late answer', async () => {
    const { data, fetch, kept } = setup({ timeoutMs: 5 })
    await data.respond(request, true)
    let answer!: (response: Response) => void
    fetch.mockImplementation(() => new Promise((resolve) => (answer = resolve)))
    const later: Promise<unknown>[] = []
    const response = await data.respond(request, true, (work) => later.push(work))
    expect(await response.text()).toBe('fresh')
    answer(ok('late'))
    await Promise.all(later)
    expect(await kept.get(url)!.clone().text()).toBe('late')
  })

  it('keep no more than the newest few', async () => {
    const { data, kept } = setup({ max: 2 })
    for (const n of [1, 2, 3]) await data.respond({ url: `${url}/${n}` } as Request, true)
    expect([...kept.keys()]).toEqual([`${url}/2`, `${url}/3`])
  })
})

describe('pages', () => {
  const shell = new Response('<!doctype html>kept')
  const pages = (fetch: () => Promise<Response>, kept: Response | undefined = shell) =>
    createPages({ fetch, shell: async () => kept?.clone(), timeoutMs: 5 })

  it('come from the server, so a new version shows at once', async () => {
    expect(await (await pages(async () => new Response('new')).respond(request)).text()).toBe('new')
  })

  it('come from the kept app when the server cannot be reached, errs at the gateway or is slow', async () => {
    const down = [
      async () => {
        throw new TypeError('Failed to fetch')
      },
      async () => new Response('', { status: 502 }),
      () => new Promise<Response>(() => {}),
    ]
    for (const fetch of down) expect(await (await pages(fetch).respond(request)).text()).toContain('kept')
  })

  it('fail as before when the app was never kept', async () => {
    const never = createPages({ fetch: async () => Promise.reject(new TypeError('no')), shell: async () => undefined, timeoutMs: 5 })
    await expect(never.respond(request)).rejects.toThrow('no')
  })
})
