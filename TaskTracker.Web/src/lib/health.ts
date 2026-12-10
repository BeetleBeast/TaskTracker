// What is wrong when a request fails, as the API's /health tells it. That endpoint needs no sign-in
// and, besides answering at all, checks that the database can be reached.

import { apiBase } from '../phone/config'

/** 'database': the API answers but cannot reach its database. 'server': the API does not answer. */
export type Problem = 'database' | 'server'

type Report = { checks?: { name?: unknown; status?: unknown }[] }

/**
 * Null when neither can be blamed, so the request failed for a reason of its own. Never rejects. The
 * wait is long because looking for a database that is not there takes the API 15 seconds or more.
 */
export async function diagnose(fetchFn: typeof fetch = fetch, timeoutMs = 60_000): Promise<Problem | null> {
  let response: Response
  try {
    response = await fetchFn(`${apiBase}/health`, { cache: 'no-store', signal: AbortSignal.timeout(timeoutMs) })
  } catch {
    return 'server'
  }
  const report = (await response.json().catch(() => null)) as Report | null
  const database = report?.checks?.find((c) => c.name === 'database')
  if (database) return database.status === 'Healthy' ? null : 'database'
  // Something in between, such as the dev server's proxy, answering for an API that is not there.
  return response.status >= 500 ? 'server' : null
}
