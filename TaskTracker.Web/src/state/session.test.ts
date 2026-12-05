import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { UnauthorizedError } from '../api/client'
import { checkSignedIn, handleApiError, session, signedIn, signOut } from './session.svelte'

const respond = (status: number) => (async () => new Response(null, { status })) as unknown as typeof fetch
const throwing = (async () => {
  throw new TypeError('network')
}) as unknown as typeof fetch

beforeEach(() => {
  session.accountsOn = false
  session.needsLogin = false
})

describe('handleApiError', () => {
  it('returns true and flags login for UnauthorizedError', () => {
    expect(handleApiError(new UnauthorizedError())).toBe(true)
    expect(session.accountsOn).toBe(true)
    expect(session.needsLogin).toBe(true)
  })

  it('returns false for other errors', () => {
    expect(handleApiError(new Error('boom'))).toBe(false)
    expect(session.accountsOn).toBe(false)
    expect(session.needsLogin).toBe(false)
  })
})

describe('signOut', () => {
  it('returns true and flags login on 200', async () => {
    let seen: { url: string; method?: string; credentials?: RequestCredentials } | undefined
    const fake = (async (url: string, init?: RequestInit) => {
      seen = { url, method: init?.method, credentials: init?.credentials }
      return new Response(null, { status: 200 })
    }) as unknown as typeof fetch
    expect(await signOut(fake)).toBe(true)
    expect(session.needsLogin).toBe(true)
    expect(seen).toEqual({ url: '/api/account/logout', method: 'POST', credentials: 'same-origin' })
  })

  it('returns false on 500 and on a thrown error', async () => {
    expect(await signOut(respond(500))).toBe(false)
    expect(session.needsLogin).toBe(false)
    expect(await signOut(throwing)).toBe(false)
    expect(session.needsLogin).toBe(false)
  })
})

describe('checkSignedIn', () => {
  it('sets accountsOn on 200 and ignores a thrown error', async () => {
    await checkSignedIn(throwing)
    expect(session.accountsOn).toBe(false)
    await checkSignedIn(respond(401))
    expect(session.accountsOn).toBe(false)
    await checkSignedIn(respond(200))
    expect(session.accountsOn).toBe(true)
  })
})

describe('signedIn', () => {
  it('clears needsLogin', () => {
    session.needsLogin = true
    signedIn('ann@example.com')
    expect(session.needsLogin).toBe(false)
  })
})

describe('signing in again', () => {
  const info = (email: string) => (async () => new Response(JSON.stringify({ email }), { status: 200 })) as unknown as typeof fetch

  beforeEach(async () => {
    session.needsLogin = true
    await checkSignedIn(info('ann@example.com'))
  })

  it('goes straight back for the same user, so that unsent typing is still there', () => {
    const reload = vi.fn()
    signedIn(' Ann@Example.com', reload)
    expect(reload).not.toHaveBeenCalled()
    expect(session.needsLogin).toBe(false)
  })

  it('starts the page afresh for another user, without showing the last one’s screen first', () => {
    const reload = vi.fn()
    signedIn('bob@example.com', reload)
    expect(reload).toHaveBeenCalledOnce()
    expect(session.needsLogin).toBe(true)
  })

  it('remembers who signed in last', () => {
    const reload = vi.fn()
    signedIn('bob@example.com', reload)
    signedIn('bob@example.com', reload)
    expect(reload).toHaveBeenCalledOnce()
  })
})

describe('what was kept for offline use', () => {
  const stubbed = () => {
    const remove = vi.fn(async () => true)
    vi.stubGlobal('caches', { delete: remove })
    return remove
  }
  afterEach(() => vi.unstubAllGlobals())

  it('goes on signing out', async () => {
    const remove = stubbed()
    await signOut(async () => new Response(''))
    expect(remove).toHaveBeenCalledWith('tasktracker-data-1')
  })

  it('goes when a session has ended', () => {
    const remove = stubbed()
    handleApiError(new UnauthorizedError())
    expect(remove).toHaveBeenCalledWith('tasktracker-data-1')
  })
})
