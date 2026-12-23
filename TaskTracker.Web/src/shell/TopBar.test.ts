import { render } from 'svelte/server'
import { beforeEach, describe, expect, it } from 'vitest'
import { requests } from '../state/requests.svelte'
import { session } from '../state/session.svelte'
import TopBar from './TopBar.svelte'

const html = () => render(TopBar).body.replace(/<!--.*?-->/g, '').replace(/\s+/g, ' ')

const one = { id: 'u1', email: 'new@example.test', username: 'newcomer', requestedAt: '2026-12-14T12:00:00' }

describe('the menu button', () => {
  beforeEach(() => {
    Object.assign(session, { accountsOn: true, email: 'ann@example.test' })
    Object.assign(requests, { admin: true, waiting: [], problem: '' })
  })

  it('is the only one at the end of the bar, with the initial of who is signed in', () => {
    expect(html().match(/icon-button/g)).toHaveLength(1)
    expect(html()).toMatch(/class="initial[^"]*" aria-hidden="true">A</)
  })

  it('shows how many are waiting, and says it to a screen reader', () => {
    requests.waiting = [one, { ...one, id: 'u2' }]

    expect(html()).toMatch(/class="waiting-count[^"]*" aria-hidden="true">2</)
    expect(html()).toContain('>Account and preferences, 2 waiting for approval<')
  })

  it('shows no number when nobody is waiting', () => {
    expect(html()).not.toContain('waiting-count')
    expect(html()).toContain('>Account and preferences<')
  })

  it('is for the preferences alone without accounts', () => {
    session.accountsOn = false

    expect(html()).not.toContain('class="initial')
    expect(html()).toContain('>Preferences<')
  })
})
