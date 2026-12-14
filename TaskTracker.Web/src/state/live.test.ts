import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { createLive, FIRST_RETRY_MS, MAX_RETRY_MS, SILENCE_MS } from './live'

function fakePage() {
  const listeners = new Set<() => void>()
  return {
    visibilityState: 'visible' as DocumentVisibilityState,
    addEventListener: (_: string, listener: () => void) => void listeners.add(listener),
    removeEventListener: (_: string, listener: () => void) => void listeners.delete(listener),
    show(state: DocumentVisibilityState) {
      this.visibilityState = state
      listeners.forEach((listener) => listener())
    },
  }
}

/** A server whose streams the test writes and ends. */
function fakeServer() {
  const streams: { send: (text: string) => Promise<unknown>; end: () => Promise<unknown>; closed: boolean }[] = []
  let status = 200
  let asked = 0
  const open = async (signal: AbortSignal) => {
    asked++
    if (status !== 200) return new Response(null, { status })
    let controller!: ReadableStreamDefaultController<Uint8Array>
    const body = new ReadableStream<Uint8Array>({ start: (c) => void (controller = c) })
    const stream = {
      closed: false,
      send: (text: string) => (controller.enqueue(new TextEncoder().encode(text)), settle()),
      end: () => (controller.close(), settle()),
    }
    signal.addEventListener('abort', () => {
      stream.closed = true
      controller.error(new DOMException('Aborted', 'AbortError'))
    })
    streams.push(stream)
    return new Response(body)
  }
  return { open, streams, refuse: (code = 503) => (status = code), accept: () => (status = 200), asked: () => asked }
}

const settle = () => vi.advanceTimersByTimeAsync(0)

beforeEach(() => void vi.useFakeTimers())
afterEach(() => void vi.useRealTimers())

async function listening() {
  const server = fakeServer()
  const page = fakePage()
  const live = createLive(server.open, () => page)
  const changed = vi.fn()
  const stop = live.subscribe(changed)
  await settle()
  return { server, page, live, changed, stop }
}

describe('live updates', () => {
  it('tells of each change, and not of the greeting or a heartbeat', async () => {
    const { server, changed } = await listening()

    await server.streams[0].send(': listening\n\n')
    await server.streams[0].send(':\n\n')
    expect(changed).not.toHaveBeenCalled()

    await server.streams[0].send('data: chan')
    await server.streams[0].send('ged\n\ndata: changed\n\n')
    expect(changed).toHaveBeenCalledTimes(2)
  })

  it('connects again after a dropped stream, and then reads what was missed', async () => {
    const { server, changed } = await listening()
    await server.streams[0].send(': listening\n\n')

    await server.streams[0].end()
    expect(changed).not.toHaveBeenCalled()
    await vi.advanceTimersByTimeAsync(FIRST_RETRY_MS)

    expect(server.streams).toHaveLength(2)
    expect(changed).toHaveBeenCalledTimes(1)
  })

  it('tries less and less often while refused, but never gives up', async () => {
    const server = fakeServer()
    server.refuse()
    const live = createLive(server.open, () => fakePage())
    live.subscribe(vi.fn())

    await vi.advanceTimersByTimeAsync(MAX_RETRY_MS * 4)
    const tries = server.asked()
    expect(tries).toBeGreaterThan(5)
    expect(tries).toBeLessThan(12)

    server.accept()
    await vi.advanceTimersByTimeAsync(MAX_RETRY_MS)
    expect(server.streams).toHaveLength(1)
  })

  it('takes a silent connection for a dead one', async () => {
    const { server } = await listening()

    await vi.advanceTimersByTimeAsync(SILENCE_MS + FIRST_RETRY_MS)

    expect(server.streams[0].closed).toBe(true)
    expect(server.streams).toHaveLength(2)
  })

  it('listens only while the app is on screen', async () => {
    const { server, page, changed } = await listening()

    page.show('hidden')
    await vi.advanceTimersByTimeAsync(SILENCE_MS * 2)
    expect(server.streams[0].closed).toBe(true)
    expect(server.streams).toHaveLength(1)

    page.show('visible')
    await settle()
    expect(server.streams).toHaveLength(2)
    expect(changed).toHaveBeenCalledTimes(1)
  })

  it('has one stream for everyone listening, and none without them', async () => {
    const { server, live, stop } = await listening()
    const other = vi.fn()
    const stopOther = live.subscribe(other)
    await settle()
    expect(server.streams).toHaveLength(1)

    await server.streams[0].send('data: changed\n\n')
    expect(other).toHaveBeenCalledTimes(1)

    stop()
    expect(server.streams[0].closed).toBe(false)
    stopOther()
    await vi.advanceTimersByTimeAsync(MAX_RETRY_MS)
    expect(server.streams[0].closed).toBe(true)
    expect(server.streams).toHaveLength(1)
  })

  it('starts over when the sign-in changes', async () => {
    const { server, live } = await listening()

    live.restart()
    await settle()

    expect(server.streams[0].closed).toBe(true)
    expect(server.streams).toHaveLength(2)
  })
})
