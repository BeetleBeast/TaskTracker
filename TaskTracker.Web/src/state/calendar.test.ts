import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { createApi } from '../api/client'
import { feed, loadFeed, newFeedAddress, switchFeedOff } from './calendar.svelte'
import { session } from './session.svelte'

const json = (body: unknown, status = 200) =>
  new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } })

/** An API with one feed. `answer` overrides the usual way for one request. */
function stubApi(answer?: (method: string) => Response | undefined) {
  const server = { createdAt: null as string | null, made: 0 }
  const stub = async (req: Request) => {
    const instead = answer?.(req.method)
    if (instead) return instead
    if (req.method === 'DELETE') {
      server.createdAt = null
      return new Response(null, { status: 204 })
    }
    if (req.method === 'POST') {
      server.made += 1
      server.createdAt = `2026-12-05T10:00:0${server.made}`
      return json({ token: `t${server.made}`, url: `http://localhost/api/calendar/feed/t${server.made}.ics`, createdAt: server.createdAt })
    }
    return json({ enabled: server.createdAt !== null, createdAt: server.createdAt })
  }
  return { server, client: createApi(stub as typeof fetch, 'http://localhost') }
}

beforeEach(() => {
  Object.assign(feed, { enabled: null, createdAt: null, url: '', dates: 'Both', busy: false, loadFailed: false, problem: '' })
  session.needsLogin = false
  vi.spyOn(console, 'error').mockImplementation(() => {})
})

afterEach(() => vi.restoreAllMocks())

describe('the calendar feed', () => {
  it('reads whether it is on', async () => {
    await loadFeed(stubApi().client)
    expect(feed).toMatchObject({ enabled: false, url: '', loadFailed: false })
  })

  it('says when it cannot be read', async () => {
    await loadFeed(stubApi(() => json({ title: 'Boom' }, 500)).client)
    expect(feed).toMatchObject({ enabled: null, loadFailed: true })
  })

  it('keeps a new address until the page goes, as the server cannot give it again', async () => {
    const { client } = stubApi()
    await newFeedAddress(client)
    expect(feed).toMatchObject({ enabled: true, url: 'http://localhost/api/calendar/feed/t1.ics', createdAt: '2026-12-05T10:00:01' })
    await loadFeed(client)
    expect(feed.url).toBe('http://localhost/api/calendar/feed/t1.ics')
  })

  it('forgets an address that was replaced elsewhere', async () => {
    const { client, server } = stubApi()
    await newFeedAddress(client)
    server.createdAt = '2026-12-06T08:00:00'
    await loadFeed(client)
    expect(feed).toMatchObject({ enabled: true, url: '', createdAt: '2026-12-06T08:00:00' })
  })

  it('switches off and forgets the address', async () => {
    const { client } = stubApi()
    await newFeedAddress(client)
    await switchFeedOff(client)
    expect(feed).toMatchObject({ enabled: false, url: '', createdAt: null, problem: '' })
  })

  it('keeps what it had when a change is refused, and says so', async () => {
    const { client } = stubApi((method) => (method === 'GET' ? undefined : json({ title: 'No' }, 500)))
    await loadFeed(client)
    await newFeedAddress(client)
    expect(feed).toMatchObject({ enabled: false, url: '', busy: false, problem: 'Could not make the address.' })
    await switchFeedOff(client)
    expect(feed.problem).toBe('Could not switch the feed off.')
  })

  it('goes to sign-in on a 401', async () => {
    await newFeedAddress(stubApi(() => new Response(null, { status: 401 })).client)
    expect(session.needsLogin).toBe(true)
    expect(feed.problem).toBe('')
  })

  it('does not let a slow read undo a newer change', async () => {
    let release = () => {}
    const held = new Promise<void>((done) => (release = done))
    const { client } = stubApi()
    const slow = createApi(
      (async () => {
        await held
        return json({ enabled: false, createdAt: null })
      }) as typeof fetch,
      'http://localhost',
    )
    const reading = loadFeed(slow)
    await newFeedAddress(client)
    release()
    await reading
    expect(feed.enabled).toBe(true)
  })
})
