import { render } from 'svelte/server'
import { beforeEach, describe, expect, it } from 'vitest'
import { health } from '../state/health.svelte'
import ConnectionProblem from './ConnectionProblem.svelte'

// Server rendering: the markup only. Typing and clicks need a browser.

// Without the renderer's comment markers, and with the source's line breaks as spaces.
const html = (retry = true) =>
  render(ConnectionProblem, { props: { retry } }).body.replace(/<!--.*?-->/g, '').replace(/\s+/g, ' ')

beforeEach(() => {
  health.problem = null
  health.checking = false
  health.cachedAt = null
})

describe('ConnectionProblem', () => {
  it('shows nothing while nothing is wrong', () => {
    expect(html()).toBe('')
  })

  it('says it is looking while the check runs', () => {
    health.checking = true
    expect(html()).toContain('Checking the server and the database')
  })

  it('says what to check when the database cannot be reached', () => {
    health.problem = 'database'
    const body = html()
    expect(body).toContain('role="alert"')
    expect(body).toContain('can’t reach its database')
    expect(body).toContain('SQL Server is running')
    expect(body).toContain('.\\SQLEXPRESS')
    expect(body).toContain('ConnectionStrings:TaskTracker')
    expect(body).toContain('schema.sql')
    expect(body).toContain('Setting up another machine')
    expect(body).toContain('>Try again<')
    // The API's connection pool repeats an old failure for a while.
    expect(body).toContain('up to a minute')
  })

  it('says what to check when the server cannot be reached', () => {
    health.problem = 'server'
    const body = html()
    expect(body).toContain('Can’t reach the TaskTracker server')
    expect(body).toContain('dotnet run --project TaskTracker.Api')
    expect(body).not.toContain('SQL Server')
  })

  it('leaves the button out where there is nothing of its own to try', () => {
    health.problem = 'server'
    expect(html(false)).not.toContain('Try again')
  })
})

describe('ConnectionProblem while showing what was kept', () => {
  it('says that it is old, from when, and that changes are not saved', () => {
    health.cachedAt = new Date(2026, 11, 4, 9, 5).toISOString()
    health.problem = 'server'
    const body = html()
    expect(body).toContain('Can’t reach the TaskTracker server')
    expect(body).toContain('4 Dec')
    expect(body).toContain('09:05')
    expect(body).toContain('changes can’t be saved')
    expect(body).toContain('>Try again<')
    expect(body).not.toContain('dotnet run')
  })

  it('still explains a database that cannot be reached', () => {
    health.cachedAt = new Date(2026, 11, 4, 9, 5).toISOString()
    health.problem = 'database'
    expect(html()).toContain('can’t reach its database')
  })
})
