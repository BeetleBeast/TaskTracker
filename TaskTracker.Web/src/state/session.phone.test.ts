import { describe, expect, it, vi } from 'vitest'
import { currentAccount, loadAuth, signIn } from '../account/auth'
import { changePassword, checkSignedIn, session, signOut } from './session.svelte'

vi.mock('../phone/config', () => ({ isPhone: true, apiBase: 'https://tasks.example.test', bundleVersion: '20261210.1600' }))

async function signInOnPhone() {
  const data = new Map<string, string>()
  await loadAuth({ get: async (k) => data.get(k) ?? null, set: async (k, v) => void data.set(k, v) })
  vi.stubGlobal('fetch', async () => Response.json({ token: 'secret-1', email: 'me@example.test' }))
  await signIn('me@example.test', 'x')
  vi.unstubAllGlobals()
}

describe('session in the phone app', () => {
  it('asks the server, not the app itself, whether someone is signed in', async () => {
    const urls: string[] = []
    await checkSignedIn(async (url) => (urls.push(String(url)), new Response(null, { status: 404 })))
    expect(urls).toEqual(['https://tasks.example.test/api/account/manage/info'])
  })

  it('signs in again with a changed password, as the old token ended with the old one', async () => {
    await signInOnPhone()
    const urls: string[] = []
    let signInBody: unknown
    vi.stubGlobal('fetch', async (url: string, init?: RequestInit) => {
      signInBody = JSON.parse(String(init?.body))
      urls.push(url)
      return Response.json({ token: 'secret-2', email: 'me@example.test' })
    })

    const problem = await changePassword('the old password', 'a new long password', async (url) => {
      urls.push(String(url))
      return Response.json({})
    })
    vi.unstubAllGlobals()

    expect(problem).toBeNull()
    expect(urls).toEqual(['https://tasks.example.test/api/account/manage/info', 'https://tasks.example.test/api/account/device'])
    expect(signInBody).toEqual({ email: 'me@example.test', password: 'a new long password' })
    expect(session.needsLogin).toBe(false)
  })

  it("ends this phone's sign-in at the server and forgets it", async () => {
    await signInOnPhone()
    const sent: [string, string | undefined, string | null][] = []

    const done = await signOut(async (url, init) => {
      sent.push([String(url), init?.method, new Headers(init?.headers).get('Authorization')])
      return new Response(null, { status: 204 })
    })

    expect(done).toBe(true)
    expect(sent).toEqual([['https://tasks.example.test/api/account/device', 'DELETE', 'Bearer secret-1']])
    expect(currentAccount()).toBeNull()
    expect(session.needsLogin).toBe(true)
  })

  it('forgets the sign-in even when the server is away', async () => {
    await signInOnPhone()

    const done = await signOut(async () => {
      throw new TypeError('Failed to fetch')
    })

    expect(done).toBe(true)
    expect(currentAccount()).toBeNull()
  })
})
