import { diagnose, type Problem } from '../lib/health'

// Whether the server or its database is out of reach, for the message the app shows. The api client
// reports how each request went.

export const health = $state({
  problem: null as Problem | null,
  checking: false,
  /** Set while something shown was kept from before: when the oldest of it was read. */
  cachedAt: null as string | null,
})

/** Goes up with every success, so that a check from before it is not believed. */
let successes = 0
let running: Promise<void> | null = null

/** Finds out what is wrong, once for all the requests that fail together. */
export function requestFailed(check: () => Promise<Problem | null> = diagnose): Promise<void> {
  if (running) return running
  const since = successes
  health.checking = true
  running = check().then((problem) => {
    if (since !== successes) return
    running = null
    health.checking = false
    health.problem = problem
  })
  return running
}

let back = () => {}

/** What to do when the server answers again after kept data was shown: what is on screen is still the old. */
export function whenBack(handler: () => void): void {
  back = handler
}

export function requestWorked(): void {
  const wasKept = health.cachedAt !== null
  successes++
  running = null
  health.checking = false
  health.problem = null
  health.cachedAt = null
  if (wasKept) back()
}

/** The server could not be reached, and what it said before is shown instead. */
export function requestCached(readAt: string): void {
  if (health.cachedAt === null || readAt < health.cachedAt) health.cachedAt = readAt
}
