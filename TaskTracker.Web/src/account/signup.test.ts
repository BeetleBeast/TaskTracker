import { loadIn } from '../i18n/load-in'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { checkSignUp, signUp, signup } from './sign-up-state.svelte'

const details = { email: 'new@example.test', username: 'newcomer', password: 'a long enough password' }

function server(status: number, body: unknown = null) {
  const sent: { url: string; method?: string; body?: string }[] = []
  const fetchFn = async (input: RequestInfo | URL, init?: RequestInit) => {
    sent.push({ url: String(input), method: init?.method, body: init?.body as string | undefined })
    return body === null ? new Response(null, { status }) : Response.json(body, { status })
  }
  return { sent, fetchFn: fetchFn as typeof fetch }
}

const unreachable = (async () => {
  throw new TypeError('fetch failed')
}) as typeof fetch

describe('checkSignUp', () => {
  beforeEach(() => {
    signup.open = false
  })

  it('offers sign-up when the server says it is open', async () => {
    const api = server(204)

    await checkSignUp(api.fetchFn)

    expect(signup.open).toBe(true)
    expect(api.sent[0].url).toBe('/api/account/signup')
  })

  it.each([200, 401, 404, 500])('does not offer it on %i', async (status) => {
    signup.open = true

    await checkSignUp(server(status).fetchFn)

    expect(signup.open).toBe(false)
  })

  it('does not offer it when the server cannot be reached', async () => {
    signup.open = true

    await checkSignUp(unreachable)

    expect(signup.open).toBe(false)
  })
})

describe('signUp', () => {
  it('posts the details, and answers null once the request is waiting', async () => {
    const api = server(202)

    expect(await signUp(details, api.fetchFn)).toBeNull()
    expect(api.sent[0]).toMatchObject({ url: '/api/account/signup', method: 'POST' })
    expect(JSON.parse(api.sent[0].body!)).toEqual(details)
  })

  it.each([400, 409])('says what the server says on %i', async (status) => {
    expect(await signUp(details, server(status, { detail: 'The username newcomer is taken.' }).fetchFn)).toBe(
      'The username newcomer is taken.',
    )
  })

  it('says when there were too many attempts', async () => {
    expect(await signUp(details, server(429).fetchFn)).toBe('Too many attempts, try again in a minute.')
  })

  it('says when the server cannot be reached', async () => {
    expect(await signUp(details, unreachable)).toBe('Could not reach the server.')
  })

  it('names any other failure by its status', async () => {
    expect(await signUp(details, server(500).fetchFn)).toBe('Sign-up failed (500).')
    expect(await signUp(details, server(409).fetchFn)).toBe('Sign-up failed (409).')
  })
})

describe('asking for an account in another language', () => {
  it('asks the server to answer in it, and says so itself when there is no answer', async () => {
    const { signUp: vraag } = await loadIn('nl', () => import('./sign-up-state.svelte'))
    let asked: string | null = null
    const unreachable = (async (_input: RequestInfo | URL, init?: RequestInit) => {
      asked = new Headers(init?.headers).get('Accept-Language')
      throw new TypeError('Failed to fetch')
    }) as typeof fetch
    expect(await vraag({ email: 'a@b.c', username: 'abc', password: 'x' }, unreachable)).toBe('De server is niet bereikbaar.')
    expect(asked).toBe('nl')
  })
})
