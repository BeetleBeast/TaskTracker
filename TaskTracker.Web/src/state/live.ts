import { openEvents } from '../api/events'

// The server says when something you can see changed (GET /api/events), so it shows within a second or two.
// The message holds nothing: whoever listens reads again. One stream, kept while the app is on screen.

/** The server says something at least every 25 seconds; longer than this and the connection is dead. */
export const SILENCE_MS = 60_000
export const FIRST_RETRY_MS = 1000
export const MAX_RETRY_MS = 30_000

type Page = {
  visibilityState: DocumentVisibilityState
  addEventListener: (type: string, listener: () => void) => void
  removeEventListener: (type: string, listener: () => void) => void
}

export function createLive(open: (signal: AbortSignal) => Promise<Response>, page: () => Page) {
  const listeners = new Set<() => void>()
  let stream: AbortController | null = null
  let retry: ReturnType<typeof setTimeout> | undefined
  let wait = FIRST_RETRY_MS
  /** Set once a stream has ended: what changed since then was not heard of. */
  let missed = false

  const tell = () => listeners.forEach((listener) => listener())

  async function read(controller: AbortController): Promise<void> {
    let silence: ReturnType<typeof setTimeout> | undefined
    const stillThere = () => {
      clearTimeout(silence)
      silence = setTimeout(() => controller.abort(), SILENCE_MS)
    }
    try {
      stillThere()
      const response = await open(controller.signal)
      if (!response.ok || !response.body) throw new Error(`events: ${response.status}`)
      if (missed) tell()
      missed = false

      const reader = response.body.getReader()
      const decoder = new TextDecoder()
      let text = ''
      for (let part = await reader.read(); !part.done; part = await reader.read()) {
        stillThere()
        wait = FIRST_RETRY_MS
        text += decoder.decode(part.value, { stream: true })
        const events = text.split('\n\n')
        text = events.pop()!
        for (const event of events) if (event.startsWith('data:')) tell()
      }
    } catch {
      // Out of reach, refused or gone quiet: tried again below. Every request says so itself when it matters.
    } finally {
      clearTimeout(silence)
    }
    // Ended by itself, not by stop().
    if (stream !== controller) return
    stream = null
    missed = true
    retry = setTimeout(start, wait)
    wait = Math.min(wait * 2, MAX_RETRY_MS)
  }

  function start(): void {
    clearTimeout(retry)
    if (stream || listeners.size === 0 || page().visibilityState !== 'visible') return
    stream = new AbortController()
    void read(stream)
  }

  function stop(): void {
    clearTimeout(retry)
    const ended = stream
    stream = null
    if (!ended) return
    missed = true
    ended.abort()
  }

  const onvisibility = () => (page().visibilityState === 'visible' ? start() : stop())

  return {
    /** `changed` is called after each change, and after a gap in listening. Returns what stops it. */
    subscribe(changed: () => void): () => void {
      if (listeners.size === 0) page().addEventListener('visibilitychange', onvisibility)
      listeners.add(changed)
      start()
      return () => {
        if (!listeners.delete(changed) || listeners.size > 0) return
        page().removeEventListener('visibilitychange', onvisibility)
        stop()
        missed = false
      }
    },
    /** For signing in or out: the stream belongs to the sign-in it was opened with. */
    restart(): void {
      stop()
      wait = FIRST_RETRY_MS
      start()
    },
  }
}

export const live = createLive(openEvents, () => document)
