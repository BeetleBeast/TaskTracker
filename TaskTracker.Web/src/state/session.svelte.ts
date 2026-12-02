import { UnauthorizedError } from '../api/client'

// Sign out is offered once we know accounts are on: the API answered 401 in this session,
// or a returning user's cookie is still good (manage/info answers 200).
export const session = $state({ accountsOn: false, needsLogin: false })

/** Routes a 401 to the sign-in screen. Returns true when it handled the error. */
export function handleApiError(e: unknown): boolean {
  if (!(e instanceof UnauthorizedError)) return false
  session.accountsOn = true
  session.needsLogin = true
  return true
}

export async function checkSignedIn(fetchFn: typeof fetch = fetch): Promise<void> {
  try {
    const response = await fetchFn('/api/account/manage/info', { credentials: 'same-origin' })
    if (response.ok) session.accountsOn = true
  } catch {
    // Not knowing only hides the button; the tasks still show.
  }
}

/** Returns false when the sign-out did not go through, so the caller can say so. */
export async function signOut(fetchFn: typeof fetch = fetch): Promise<boolean> {
  try {
    const response = await fetchFn('/api/account/logout', { method: 'POST', credentials: 'same-origin' })
    if (!response.ok) return false
  } catch {
    return false
  }
  session.needsLogin = true
  return true
}

export function signedIn(): void {
  session.needsLogin = false
}
