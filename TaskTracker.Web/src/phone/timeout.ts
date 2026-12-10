// The phone app has no service worker to give up on a slow server (the web app's does, sw.ts), and with the PC off
// a request over Tailscale can wait minutes for the connection to fail. Its API calls go through this instead.

/** How long a phone request waits for the server. */
export const REQUEST_TIMEOUT_MS = 8000

/** `fetch`, failing with a TimeoutError after `ms` (which the outbox and the screens treat as "out of reach"). */
export function withTimeout(ms: number, base: typeof fetch = (input, init) => globalThis.fetch(input, init)): typeof fetch {
  return (input, init) => {
    const own = init?.signal ?? (input instanceof Request ? input.signal : null)
    const limit = AbortSignal.timeout(ms)
    return base(input, { ...init, signal: own ? AbortSignal.any([own, limit]) : limit })
  }
}
