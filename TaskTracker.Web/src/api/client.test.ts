import { describe, expect, it } from 'vitest'
import { ChangedElsewhereError, UnauthorizedError, createApi, ifMatch } from './client'

const reply = (status: number, body: unknown = {}) =>
  (async () =>
    new Response(JSON.stringify(body), {
      status,
      headers: { 'Content-Type': status >= 400 ? 'application/problem+json' : 'application/json' },
    })) as typeof fetch

describe('ifMatch', () => {
  it('quotes the version', () => {
    expect(ifMatch('00000000000007D1')).toEqual({ 'If-Match': '"00000000000007D1"' })
  })
})

describe('api client', () => {
  it('throws UnauthorizedError on 401', async () => {
    const api = createApi(reply(401), 'http://localhost')
    await expect(api.GET('/api/Tasks', {})).rejects.toBeInstanceOf(UnauthorizedError)
  })

  it.each([409, 412])('throws ChangedElsewhereError on %i', async (status) => {
    const api = createApi(reply(status), 'http://localhost')
    await expect(api.GET('/api/Tasks', {})).rejects.toBeInstanceOf(ChangedElsewhereError)
  })

  it('passes data through on 200', async () => {
    const api = createApi(reply(200, { hello: 'world' }), 'http://localhost')
    const { data } = await api.GET('/api/Tasks', {})
    expect(data).toEqual({ hello: 'world' })
  })
})

describe('ChangedElsewhereError', () => {
  it.each([409, 412])('carries the status %i', async (status) => {
    const api = createApi(reply(status, { detail: 'Why.' }), 'http://localhost')
    await expect(api.GET('/api/Tasks', {})).rejects.toMatchObject({ status, detail: 'Why.' })
  })
})
