import { language } from '../i18n/language'
import createClient, { type Middleware } from 'openapi-fetch'
import { authFetch } from '../account/auth'
import { requestCached, requestFailed, requestWorked } from '../state/health.svelte'
import { apiBase, isPhone } from '../phone/config'
import { REQUEST_TIMEOUT_MS, withTimeout } from '../phone/timeout'
import { CACHED_HEADER } from '../sw/offline'
import type { paths } from './schema'

export class UnauthorizedError extends Error {
  constructor() {
    super('Not signed in')
    this.name = 'UnauthorizedError'
  }
}

/** The task changed elsewhere: 412 (stale version) or 409 (lost race). */
export class ChangedElsewhereError extends Error {
  /** What the API said was wrong, if it did: a 409 can also be a name already in use. */
  detail: string | undefined
  status: number | undefined

  constructor(detail?: string, status?: number) {
    super('Changed elsewhere')
    this.name = 'ChangedElsewhereError'
    this.detail = detail
    this.status = status
  }
}

export const ifMatch = (version: string) => ({ 'If-Match': `"${version}"` })

/** Names this open app to the server, which then does not tell it of its own changes (see state/live.ts). */
export const CLIENT_HEADER = 'X-TaskTracker-Client'
export const clientId = Math.random().toString(36).slice(2).padEnd(8, '0')

const nameClient: Middleware = {
  onRequest({ request }) {
    request.headers.set(CLIENT_HEADER, clientId)
    // What the server words its refusals in.
    request.headers.set('Accept-Language', language)
    return request
  },
}

const throwOnAuthAndConflict: Middleware = {
  async onResponse({ response }) {
    if (response.status === 401) throw new UnauthorizedError()
    if (response.status !== 409 && response.status !== 412) return
    const problem: unknown = await response.clone().json().catch(() => null)
    const detail = (problem as { detail?: unknown } | null)?.detail
    throw new ChangedElsewhereError(typeof detail === 'string' ? detail : undefined, response.status)
  },
}

/**
 * Told how requests went: `failed` for no answer or a server error, `worked` for a success, `cached` for an
 * answer the service worker gave from what it kept, with when that was read.
 */
export type Watch = { failed: () => void; worked: () => void; cached?: (readAt: string) => void }

const reportTo = (watch: Watch): Middleware => ({
  onResponse({ response }) {
    const readAt = response.headers.get(CACHED_HEADER)
    if (readAt) watch.cached?.(readAt)
    else if (response.status >= 500) watch.failed()
    else if (response.ok) watch.worked()
  },
  onError() {
    watch.failed()
  },
})

export function createApi(fetch?: typeof globalThis.fetch, baseUrl?: string, watch?: Watch) {
  const client = createClient<paths>({ credentials: 'same-origin', ...(fetch && { fetch }), ...(baseUrl && { baseUrl }) })
  client.use(nameClient)
  client.use(throwOnAuthAndConflict)
  if (watch) client.use(reportTo(watch))
  return client
}

export const appWatch: Watch = {
  failed: () => void requestFailed(),
  worked: requestWorked,
  cached(readAt) {
    requestCached(readAt)
    // The server's own answer may be a slow database error, which the worker does not wait for.
    void requestFailed()
  },
}

// The phone app has no service worker to give up on a silent server: its requests carry their own time limit.
export const api = createApi(
  isPhone ? authFetch(withTimeout(REQUEST_TIMEOUT_MS)) : undefined,
  apiBase || undefined,
  appWatch,
)
