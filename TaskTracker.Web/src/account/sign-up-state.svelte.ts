// Asking for an account on the sign-in screen. Whether that is offered is the server's say: only with accounts on
// and an admin there to approve it. The web app only: the phone app just signs in.

import { t } from '../i18n'
import { language } from '../i18n/language'
import { apiBase } from '../phone/config'

export const signup = $state({ open: false })

export async function checkSignUp(fetchFn: typeof fetch = fetch): Promise<void> {
  try {
    const response = await fetchFn(`${apiBase}/api/account/signup`, { credentials: 'same-origin' })
    signup.open = response.status === 204
  } catch {
    signup.open = false
  }
}

/** Returns null once the request is waiting for approval, otherwise what to show. */
export async function signUp(
  details: { email: string; username: string; password: string },
  fetchFn: typeof fetch = fetch,
): Promise<string | null> {
  try {
    const response = await fetchFn(`${apiBase}/api/account/signup`, {
      method: 'POST',
      credentials: 'same-origin',
      headers: { 'Content-Type': 'application/json', 'Accept-Language': language },
      body: JSON.stringify(details),
    })
    if (response.status === 202) return null
    if (response.status === 429) return t.account.tooMany
    if (response.status === 400 || response.status === 409) {
      const { detail } = ((await response.json().catch(() => ({}))) ?? {}) as { detail?: unknown }
      if (typeof detail === 'string') return detail
    }
    return t.account.signUpFailed(response.status)
  } catch {
    return t.account.noServer
  }
}
