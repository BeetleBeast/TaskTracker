// What the service worker keeps, so that the app can be opened and read without the server: the app's own
// files, and what it last read from the API. Nothing is written while offline. The decisions are here,
// apart from the worker itself (sw.ts), so that they can be tested.

/** Set on an answer given from what was kept: when it was read from the server. */
export const CACHED_HEADER = 'X-TaskTracker-Cached-At'

/** The cache of what was read from the API. Cleared on signing in or out, and on a 401. */
export const DATA_CACHE = 'tasktracker-data-1'

export type CacheLike = {
  match(url: string, options?: { ignoreVary?: boolean }): Promise<Response | undefined>
  put(url: string, response: Response): Promise<void>
  delete(url: string): Promise<boolean>
  keys(): Promise<readonly { url: string }[]>
}

/**
 * - data: read from the API, and kept. live: read from the API, never kept (what is due to be reminded now).
 * - forget: signing in or out. page: the app itself. file: one of its files. pass: not the worker's business.
 */
export type Route = 'data' | 'live' | 'forget' | 'page' | 'file' | 'pass'

const under = (path: string, prefix: string) => path === prefix || path.startsWith(prefix + '/')

export function routeFor(
  request: { method: string; url: string; mode: string },
  origin: string,
  shell: ReadonlySet<string>,
): Route {
  const url = new URL(request.url)
  if (url.origin !== origin) return 'pass'
  const path = url.pathname.toLowerCase()
  if (request.method !== 'GET') return path === '/api/account/login' || path === '/api/account/logout' ? 'forget' : 'pass'
  if (under(path, '/api')) {
    // Who is signed in and the calendar feed's switches are of no use without the server, and the stream of
    // changes never ends.
    if (under(path, '/api/account') || under(path, '/api/calendar') || under(path, '/api/events')) return 'pass'
    return url.searchParams.has('remindFrom') ? 'live' : 'data'
  }
  if (['/health', '/openapi', '/swagger'].some((prefix) => under(path, prefix))) return 'pass'
  if (request.mode === 'navigate') return 'page'
  return shell.has(url.pathname) ? 'file' : 'pass'
}

/** What a gateway in front of the API answers when the API is not there. */
const unreachable = (response: Response) => response.status >= 502 && response.status <= 504

const after = (ms: number) => new Promise<null>((resolve) => setTimeout(() => resolve(null), ms))

type DataEnv = {
  fetch: (request: Request) => Promise<Response>
  open: () => Promise<CacheLike>
  /** Deletes the data cache. */
  forget: () => Promise<unknown>
  now: () => Date
  /** How long to wait for the server when there is a kept copy to give instead. */
  timeoutMs: number
  max: number
}

export function createData(env: DataEnv) {
  /** Goes up when everything is forgotten, so that an answer asked for before then is not kept. */
  let epoch = 0

  async function forget(): Promise<void> {
    epoch++
    await env.forget()
  }

  async function keep(url: string, response: Response, asked: number): Promise<void> {
    const headers = new Headers(response.headers)
    headers.set(CACHED_HEADER, env.now().toISOString())
    const copy = new Response(await response.blob(), { status: response.status, statusText: response.statusText, headers })
    const cache = await env.open()
    // Reading the answer takes a while, and the user may have signed out in it.
    if (asked !== epoch) return
    await cache.put(url, copy)
    const keys = await cache.keys()
    await Promise.all(keys.slice(0, Math.max(0, keys.length - env.max)).map((key) => cache.delete(key.url)))
  }

  /**
   * The server's answer, or the kept one when the server cannot be reached or is slow. `later` is handed
   * work that goes on after the answer, so that the worker is not stopped before it ends.
   */
  async function respond(request: Request, keeping: boolean, later: (work: Promise<unknown>) => void = () => {}): Promise<Response> {
    const asked = epoch
    const kept = keeping ? await (await env.open()).match(request.url, { ignoreVary: true }) : undefined

    const fetched = env.fetch(request).then(async (response) => {
      if (response.status === 401) await forget()
      else if (keeping && asked === epoch) {
        // A full disk, or blocked storage, must not lose the answer itself.
        const copy = response.status === 200 ? response.clone() : null
        try {
          if (copy) await keep(request.url, copy, asked)
          else if (response.status === 404) await (await env.open()).delete(request.url)
        } catch (e) {
          console.warn('Could not keep the answer.', e)
        }
      }
      return response
    })

    if (!kept) return fetched

    const settled = fetched.catch(() => null)
    later(settled)
    const response = await Promise.race([settled, after(env.timeoutMs)])
    return !response || unreachable(response) ? kept : response
  }

  return { respond, forget }
}

/** The app's page: from the server so that a new version shows at once, else the kept one. */
export function createPages(env: {
  fetch: (request: Request) => Promise<Response>
  shell: () => Promise<Response | undefined>
  timeoutMs: number
}) {
  return {
    async respond(request: Request): Promise<Response> {
      const fetched = env.fetch(request)
      const settled = fetched.catch(() => null)
      const response = await Promise.race([settled, after(env.timeoutMs)])
      if (response && !unreachable(response)) return response
      return (await env.shell()) ?? fetched
    },
  }
}
