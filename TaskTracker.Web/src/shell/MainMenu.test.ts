import { render } from 'svelte/server'
import { beforeEach, describe, expect, it } from 'vitest'
import { alerts } from '../state/alerts.svelte'
import { requests } from '../state/requests.svelte'
import { session } from '../state/session.svelte'
import { theme } from '../state/theme.svelte'
import MainMenu from './MainMenu.svelte'

const html = () => render(MainMenu, { props: { close: () => {}, onopen: () => {} } }).body.replace(/<!--.*?-->/g, '').replace(/\s+/g, ' ')
const text = () => html().replace(/<svg.*?<\/svg>/g, '').replace(/<[^>]+>/g, ' ').replace(/\s+/g, ' ')

const one = { id: 'u1', email: 'new@example.test', username: 'newcomer', requestedAt: '2026-12-14T12:00:00' }

describe('the menu', () => {
  beforeEach(() => {
    Object.assign(session, { accountsOn: true, email: 'ann@example.test' })
    Object.assign(requests, { admin: false, waiting: [], problem: '' })
    Object.assign(alerts, { on: false, permission: 'default' })
    theme.choice = 'system'
  })

  it('says who is signed in, then the preferences, the account and signing out', () => {
    const order = ['ann@example.test', 'Preferences', 'Theme', 'Language', 'Alerts and app', 'Calendar feed', 'Keyboard shortcuts', 'Account', 'Username', 'Change password', 'Sign out']
    const at = order.map((part) => text().indexOf(` ${part} `))

    expect(at).not.toContain(-1)
    expect(at).toEqual([...at].sort((a, b) => a - b))
  })

  it('leaves out everything about the account without accounts', () => {
    session.accountsOn = false

    for (const part of ['ann@example.test', 'Username', 'Change password', 'Sign out']) expect(text()).not.toContain(part)
    expect(text()).toContain('Calendar feed')
  })

  it('shows who is waiting for approval to the admin only', () => {
    expect(text()).not.toContain('Waiting for approval')

    Object.assign(requests, { admin: true, waiting: [one, { ...one, id: 'u2' }] })
    expect(text()).toContain('Waiting for approval 2')
  })

  it('marks the chosen theme and language', () => {
    theme.choice = 'dark'

    expect(html().match(/aria-pressed="true"[^>]*>.*?<\/button>/g)?.map((b) => b.replace(/<[^>]+>/g, '').replace(/.*>/, '').trim())).toEqual(['Dark', 'EN English'])
  })

  it('says alerts are on only when the browser lets them through', () => {
    alerts.on = true
    alerts.permission = 'denied'
    expect(text()).toContain('Alerts and app Off')

    alerts.permission = 'granted'
    expect(text()).toContain('Alerts and app On')
  })
})
