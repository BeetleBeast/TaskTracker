// Who asked for an account and is waiting. Only the admin's account is given the list; the server answers anyone
// else as if there were no such thing.

import { authFetch } from '../account/auth'
import { CLIENT_HEADER, clientId, UnauthorizedError } from '../api/client'
import { apiBase, isPhone } from '../phone/config'
import { REQUEST_TIMEOUT_MS, withTimeout } from '../phone/timeout'
import { handleApiError } from './session.svelte'

export type SignUpRequest = { id: string; email: string; username: string | null; requestedAt: string }

export const requests = $state({ admin: false, waiting: [] as SignUpRequest[], problem: '' })

const url = () => `${apiBase}/api/account/requests`
const sender = (fetchFn: typeof fetch) => authFetch(isPhone ? withTimeout(REQUEST_TIMEOUT_MS, fetchFn) : fetchFn)

export async function loadRequests(fetchFn: typeof fetch = fetch): Promise<void> {
  try {
    const response = await sender(fetchFn)(url(), { credentials: 'same-origin' })
    if (response.status === 401 || response.status === 404) {
      Object.assign(requests, { admin: false, waiting: [] })
      return
    }
    if (!response.ok) return
    const waiting = (await response.json()) as unknown
    if (Array.isArray(waiting)) Object.assign(requests, { admin: true, waiting })
  } catch {
    // Not knowing leaves what was there; the next look may know.
  }
}

export const approveRequest = (id: string, fetchFn: typeof fetch = fetch) => answer(id, 'POST', '/approve', fetchFn)

export const declineRequest = (id: string, fetchFn: typeof fetch = fetch) => answer(id, 'DELETE', '', fetchFn)

async function answer(id: string, method: string, action: string, fetchFn: typeof fetch): Promise<void> {
  requests.problem = ''
  try {
    const response = await sender(fetchFn)(`${url()}/${encodeURIComponent(id)}${action}`, {
      method,
      credentials: 'same-origin',
      headers: { [CLIENT_HEADER]: clientId },
    })
    if (response.status === 401) return void handleApiError(new UnauthorizedError())
    if (response.status === 404) requests.problem = 'That request was already handled.'
    else if (!response.ok) requests.problem = `Could not do that (${response.status}).`
  } catch {
    requests.problem = 'Could not reach the server.'
  }
  await loadRequests(fetchFn)
}
