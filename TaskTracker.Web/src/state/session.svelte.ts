import { language } from '../i18n/language'
import { t } from '../i18n'
import { authFetch, currentAccount, forgetToken, signIn } from '../account/auth'
import { UnauthorizedError } from '../api/client'
import { apiBase, isPhone } from '../phone/config'
import { REQUEST_TIMEOUT_MS, withTimeout } from '../phone/timeout'
import { DATA_CACHE } from '../sw/offline'
import { live } from './live'
import { reloadForNextUser } from './view.svelte'

// Sign out is offered once we know accounts are on: the API answered 401 in this session,
// or a returning user's cookie is still good (manage/info answers 200).
export const session = $state({
  accountsOn: false,
  needsLogin: false,
  /** Who is, or was last, signed in on this page; '' while that is not known. */
  email: '',
})

/** The server's rule for passwords (AccountsExtensions). */
export const MIN_PASSWORD = 12

const normalised = (email: string) => email.trim().toLowerCase()

/** The phone knows who was signed in even when the server can no longer say. */
export function rememberUser(email: string | null): void {
  if (email) session.email = normalised(email)
}

/** What the phone app holds for the person signed in; the app sets these. The web app holds nothing. */
export const phoneData = {
  /** How many of their tasks are not sent yet. */
  waiting: () => 0,
  forget: async (): Promise<void> => {},
}

/**
 * What was kept to be read offline belongs to whoever was signed in. The service worker drops it too, but a
 * page it does not control (after a hard reload) has to do it itself.
 */
async function forgetOfflineData(): Promise<void> {
  try {
    await globalThis.caches?.delete(DATA_CACHE)
  } catch (e) {
    console.warn('Could not clear what was kept for offline use.', e)
  }
}

/** Routes a 401 to the sign-in screen. Returns true when it handled the error. */
export function handleApiError(e: unknown): boolean {
  if (!(e instanceof UnauthorizedError)) return false
  void forgetOfflineData()
  session.accountsOn = true
  session.needsLogin = true
  return true
}

export async function checkSignedIn(fetchFn: typeof fetch = fetch): Promise<void> {
  try {
    const response = await authFetch(fetchFn)(`${apiBase}/api/account/manage/info`, { credentials: 'same-origin' })
    if (!response.ok) return
    session.accountsOn = true
    const { email } = (await response.json()) as { email?: unknown }
    if (typeof email === 'string') session.email = normalised(email)
  } catch {
    // Not knowing only hides the button; the tasks still show.
  }
}

/**
 * Returns false when the sign-out did not go through, so the caller can say so. The phone always goes through: it
 * forgets its token whether or not the server could be told.
 */
export async function signOut(fetchFn: typeof fetch = fetch): Promise<boolean> {
  if (isPhone) {
    const send = authFetch(withTimeout(REQUEST_TIMEOUT_MS, fetchFn))
    await send(`${apiBase}/api/account/device`, { method: 'DELETE' }).catch(() => undefined)
    await forgetToken()
    await phoneData.forget()
  } else {
    try {
      const response = await fetchFn(`${apiBase}/api/account/logout`, { method: 'POST', credentials: 'same-origin' })
      if (!response.ok) return false
    } catch {
      return false
    }
  }
  await forgetOfflineData()
  session.needsLogin = true
  live.restart() // lets go of the stream opened as the one who left
  return true
}

/** Returns null when the password was changed, otherwise what to show. */
export async function changePassword(current: string, next: string, fetchFn: typeof fetch = fetch): Promise<string | null> {
  if (next.length < MIN_PASSWORD) return t.account.tooShort(MIN_PASSWORD)
  try {
    const send = authFetch(isPhone ? withTimeout(REQUEST_TIMEOUT_MS, fetchFn) : fetchFn)
    const response = await send(`${apiBase}/api/account/manage/info`, {
      method: 'POST',
      credentials: 'same-origin',
      headers: { 'Content-Type': 'application/json', 'Accept-Language': language },
      body: JSON.stringify({ oldPassword: current, newPassword: next }),
    })
    if (response.status === 401) {
      handleApiError(new UnauthorizedError())
      return t.account.signedOut
    }
    if (response.status === 400) {
      const problem = (await response.json().catch(() => null)) as { errors?: Record<string, string[]> } | null
      return Object.values(problem?.errors ?? {}).flat().join(' ') || t.account.notAccepted
    }
    if (!response.ok) return t.account.changeFailed(response.status)
  } catch {
    return t.account.noServer
  }
  // The phone's token ended with the old password; the browser got a new cookie with the answer.
  const email = currentAccount()
  if (isPhone && email && !(await signIn(email, next)).ok) session.needsLogin = true
  return null
}

/**
 * Back from the sign-in screen. Drafts, the open task and the selection are still in memory, to carry
 * on with; they are the last user's, so another one gets a freshly loaded page.
 */
export function signedIn(email: string, reload: () => void = reloadForNextUser): void {
  const before = session.email
  session.email = normalised(email)
  if (before && before !== session.email) reload()
  else {
    session.needsLogin = false
    live.restart()
  }
}
