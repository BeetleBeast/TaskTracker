import createClient, { type Middleware } from 'openapi-fetch'
import type { paths } from './schema'

export class UnauthorizedError extends Error {
  constructor() {
    super('Not signed in')
    this.name = 'UnauthorizedError'
  }
}

/** The task changed elsewhere: 412 (stale version) or 409 (lost race). */
export class ChangedElsewhereError extends Error {
  constructor() {
    super('Changed elsewhere')
    this.name = 'ChangedElsewhereError'
  }
}

export const ifMatch = (version: string) => ({ 'If-Match': `"${version}"` })

const throwOnAuthAndConflict: Middleware = {
  onResponse({ response }) {
    if (response.status === 401) throw new UnauthorizedError()
    if (response.status === 409 || response.status === 412) throw new ChangedElsewhereError()
  },
}

export function createApi(fetch?: typeof globalThis.fetch, baseUrl?: string) {
  const client = createClient<paths>({ credentials: 'same-origin', ...(fetch && { fetch }), ...(baseUrl && { baseUrl }) })
  client.use(throwOnAuthAndConflict)
  return client
}

export const api = createApi()
