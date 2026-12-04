import { UnauthorizedError } from '../api/client'
import { reloadForNextUser } from './view.svelte'

// Sign out is offered once we know accounts are on: the API answered 401 in this session,
// or a returning user's cookie is still good (manage/info answers 200).
export const session = $state({ accountsOn: false, needsLogin: false })

/** Who is, or was last, signed in on this page; '' while that is not known. */
let user = ''
const normalised = (email: string) => email.trim().toLowerCase()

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
    if (!response.ok) return
    session.accountsOn = true
    const { email } = (await response.json()) as { email?: unknown }
    if (typeof email === 'string') user = normalised(email)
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

/**
 * Back from the sign-in screen. Drafts, the open task and the selection are still in memory, to carry
 * on with; they are the last user's, so another one gets a freshly loaded page.
 */
export function signedIn(email: string, reload: () => void = reloadForNextUser): void {
  const before = user
  user = normalised(email)
  if (before && before !== user) reload()
  else session.needsLogin = false
}
