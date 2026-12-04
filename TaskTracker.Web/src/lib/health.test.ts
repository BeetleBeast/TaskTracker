import { describe, expect, it } from 'vitest'
import { diagnose } from './health'

const answers = (status: number, body: string) => (async () => new Response(body, { status })) as unknown as typeof fetch
const report = (database: string) =>
  JSON.stringify({ status: database, totalDurationMs: 1, checks: [{ name: 'database', status: database, durationMs: 1 }] })

describe('diagnose', () => {
  it('asks /health', async () => {
    let asked = ''
    const fetchFn = (async (url: string) => {
      asked = url
      return new Response(report('Healthy'))
    }) as unknown as typeof fetch
    await diagnose(fetchFn)
    expect(asked).toBe('/health')
  })

  it('blames the database when its check fails', async () => {
    expect(await diagnose(answers(503, report('Unhealthy')))).toBe('database')
  })

  it('finds nothing to blame when the database check passes', async () => {
    expect(await diagnose(answers(200, report('Healthy')))).toBeNull()
  })

  it('blames the server when it cannot be reached', async () => {
    const offline = (async () => {
      throw new TypeError('Failed to fetch')
    }) as unknown as typeof fetch
    expect(await diagnose(offline)).toBe('server')
  })

  // The dev server's proxy answers like this while the API is not running.
  it.each([500, 502, 503])('blames the server for a %i that is not a health report', async (status) => {
    expect(await diagnose(answers(status, ''))).toBe('server')
  })

  it.each([
    [200, '<!doctype html>'],
    [429, '{}'],
  ])('does not guess from another %i answer', async (status, body) => {
    expect(await diagnose(answers(status, body))).toBeNull()
  })

  it('gives up on a server that never answers', async () => {
    const silent = ((_url: string, init: RequestInit) =>
      new Promise((_, reject) => init.signal!.addEventListener('abort', () => reject(init.signal!.reason)))) as unknown as typeof fetch
    expect(await diagnose(silent, 5)).toBe('server')
  })
})
