import { beforeEach, describe, expect, it } from 'vitest'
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
    signedIn()
    expect(session.needsLogin).toBe(false)
  })
})
