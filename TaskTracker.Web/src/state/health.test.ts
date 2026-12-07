import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { Problem } from '../lib/health'
import { health, requestCached, requestFailed, requestWorked, whenBack } from './health.svelte'

beforeEach(() => requestWorked())

/** A check that answers when told to. */
function pending() {
  let answer!: (problem: Problem | null) => void
  const check = vi.fn(() => new Promise<Problem | null>((resolve) => (answer = resolve)))
  return { check, answer: (problem: Problem | null) => answer(problem) }
}

describe('requestFailed', () => {
  it('checks what is wrong and keeps the answer', async () => {
    const { check, answer } = pending()
    const done = requestFailed(check)
    expect(health.checking).toBe(true)
    expect(health.problem).toBeNull()
    answer('database')
    await done
    expect(health.problem).toBe('database')
    expect(health.checking).toBe(false)
  })

  it('checks once for failures that arrive together', async () => {
    const { check, answer } = pending()
    const first = requestFailed(check)
    const second = requestFailed(check)
    answer('server')
    await Promise.all([first, second])
    expect(check).toHaveBeenCalledOnce()
  })

  it('checks again after the last check ended, still showing what it found', async () => {
    await requestFailed(async () => 'server')
    const { check, answer } = pending()
    const done = requestFailed(check)
    expect(health.problem).toBe('server')
    answer('database')
    await done
    expect(health.problem).toBe('database')
  })
})

describe('requestWorked', () => {
  it('takes the message away', async () => {
    await requestFailed(async () => 'database')
    requestWorked()
    expect(health.problem).toBeNull()
  })

  it('discards the answer of a check still running, and lets the next failure check anew', async () => {
    const old = pending()
    const stale = requestFailed(old.check)
    requestWorked()
    expect(health.checking).toBe(false)
    const next = pending()
    const done = requestFailed(next.check)
    old.answer('database')
    await stale
    expect(health.problem).toBeNull()
    expect(health.checking).toBe(true)
    next.answer('server')
    await done
    expect(health.problem).toBe('server')
  })
})

describe('showing what was kept', () => {
  it('keeps the oldest time shown, until a request reaches the server again', () => {
    requestCached('2026-12-05T10:00:00.000Z')
    requestCached('2026-12-04T09:00:00.000Z')
    requestCached('2026-12-05T11:00:00.000Z')
    expect(health.cachedAt).toBe('2026-12-04T09:00:00.000Z')
    requestWorked()
    expect(health.cachedAt).toBeNull()
  })

  it('keeps saying so when a request with nothing kept fails', async () => {
    requestCached('2026-12-05T10:00:00.000Z')
    await requestFailed(async () => 'server')
    expect(health.cachedAt).toBe('2026-12-05T10:00:00.000Z')
    expect(health.problem).toBe('server')
  })
})

describe('when the server is back', () => {
  it('says so once, and only after something kept was shown', () => {
    const back = vi.fn()
    whenBack(back)
    requestWorked()
    expect(back).not.toHaveBeenCalled()
    requestCached('2026-12-05T10:00:00.000Z')
    requestWorked()
    requestWorked()
    expect(back).toHaveBeenCalledOnce()
  })
})
