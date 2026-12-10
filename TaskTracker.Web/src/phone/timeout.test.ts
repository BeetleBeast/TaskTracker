import { describe, expect, it } from 'vitest'
import { withTimeout } from './timeout'

/** A fetch that answers only when its signal aborts, with the abort's reason. */
const silent: typeof fetch = (_input, init) =>
  new Promise((_resolve, reject) => init?.signal?.addEventListener('abort', () => reject(init.signal?.reason)))

describe('withTimeout', () => {
  it('gives up on a server that does not answer', async () => {
    await expect(withTimeout(20, silent)('https://pc/api/tasks')).rejects.toMatchObject({ name: 'TimeoutError' })
  })

  it('passes an answer through', async () => {
    const answer = new Response('ok')
    expect(await withTimeout(1000, async () => answer)('https://pc/api/tasks')).toBe(answer)
  })

  it("still stops when the caller's own signal aborts", async () => {
    const caller = new AbortController()
    const call = withTimeout(10_000, silent)(new Request('https://pc/api/tasks', { signal: caller.signal }))
    caller.abort()
    await expect(call).rejects.toMatchObject({ name: 'AbortError' })
  })
})
