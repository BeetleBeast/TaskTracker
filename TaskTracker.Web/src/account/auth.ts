// Signing in. The web app gets a session cookie. The phone app runs from https://localhost, where that cookie can't
// follow it to the server, so it swaps the password for a token, keeps it on the phone and sends it with every request.

import { language } from '../i18n/language'
import { apiBase, isPhone } from '../phone/config'
import type { KeyValue } from '../phone/storage'
import { REQUEST_TIMEOUT_MS, withTimeout } from '../phone/timeout'

export type SignIn = { ok: true } | { ok: false; status: number | null }

const KEY = 'tasktracker.auth'

let store: KeyValue | null = null
let token = ''
let account = ''

type SignedIn = (account: string, before: string | null) => Promise<void>

let signedInListener: SignedIn = async () => {}

/** Runs after each sign-in on the phone, before `signIn` answers: with who signed in and who the phone had before. */
export function onSignedIn(listener: SignedIn): void {
  signedInListener = listener
}

/** Reads what the phone kept from the last sign-in. Call before the first request. */
export async function loadAuth(kept: KeyValue): Promise<void> {
  store = kept
  token = account = ''
  try {
    const read = JSON.parse((await kept.get(KEY)) ?? 'null') as { token?: unknown; email?: unknown } | null
    if (typeof read?.token === 'string' && typeof read.email === 'string') [token, account] = [read.token, read.email]
  } catch {
    // Unreadable: the sign-in screen shows at the first refused request.
  }
}

/** Whose sign-in the phone holds (lower-cased), or null. Stays after the token has stopped working. */
export const currentAccount = (): string | null => account || null

/** `fetch`, with the token the phone holds; without one it is just `fetch`. */
export function authFetch(base: typeof fetch = (input, init) => globalThis.fetch(input, init)): typeof fetch {
  return (input, init) => {
    if (!token) return base(input, init)
    const headers = new Headers(init?.headers ?? (input instanceof Request ? input.headers : undefined))
    headers.set('Authorization', `Bearer ${token}`)
    return base(input, { ...init, headers })
  }
}

/** `status` is null when the server could not be reached. */
export async function signIn(email: string, password: string): Promise<SignIn> {
  const send = isPhone ? withTimeout(REQUEST_TIMEOUT_MS) : globalThis.fetch
  try {
    // Not the api client: it turns every 401 into UnauthorizedError.
    const response = await send(`${apiBase}/api/account/${isPhone ? 'device' : 'login?useCookies=true'}`, {
      method: 'POST',
      credentials: 'same-origin',
      headers: { 'Content-Type': 'application/json', 'Accept-Language': language },
      body: JSON.stringify({ email, password }),
    })
    if (!response.ok) return { ok: false, status: response.status }
    if (isPhone) await keep((await response.json()) as { token: string; email: string })
    return { ok: true }
  } catch {
    return { ok: false, status: null }
  }
}

async function keep(signedIn: { token: string; email: string }): Promise<void> {
  const before = account || null
  token = signedIn.token
  account = signedIn.email.trim().toLowerCase()
  await store?.set(KEY, JSON.stringify({ token, email: account }))
  await signedInListener(account, before)
}

export async function forgetToken(): Promise<void> {
  token = account = ''
  await store?.set(KEY, 'null')
}
