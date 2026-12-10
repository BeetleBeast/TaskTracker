import { afterEach, describe, expect, it, vi } from 'vitest'

vi.mock('../phone/config', () => ({ isPhone: true, apiBase: 'https://tasks.example.test', bundleVersion: '20261210.1600' }))

afterEach(() => vi.unstubAllGlobals())

describe('the API client in the phone app', () => {
  it('gives every request a time limit, as the phone has no service worker to give up on a silent server', async () => {
    const signals: (AbortSignal | undefined)[] = []
    vi.stubGlobal('fetch', async (_input: RequestInfo | URL, init?: RequestInit) => {
      signals.push(init?.signal ?? undefined)
      return Response.json([])
    })
    const { api } = await import('./client')
    await api.GET('/api/Tasks')
    expect(signals).toHaveLength(1)
    expect(signals[0]).toBeInstanceOf(AbortSignal)
  })
})
