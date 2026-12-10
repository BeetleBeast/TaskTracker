import { render } from 'svelte/server'
import { beforeEach, describe, expect, it } from 'vitest'
import { alerts } from '../state/alerts.svelte'
import AppPopover from './AppPopover.svelte'

const html = () => render(AppPopover).body.replace(/<!--.*?-->/g, '').replace(/\s+/g, ' ')

beforeEach(() => {
  Object.assign(alerts, { on: false, permission: 'default', problem: '' })
})

describe('AppPopover alerts', () => {
  it('offers to switch them on, and says they only appear while the app is open', () => {
    expect(html()).toContain('>Switch on<')
    expect(html()).toContain('only while TaskTracker is open')
  })

  it('offers a test and switching off while they are on', () => {
    Object.assign(alerts, { on: true, permission: 'granted' })
    expect(html()).toContain('Send a test alert')
    expect(html()).toContain('>Switch off<')
    expect(html()).not.toContain('>Switch on<')
  })

  it.each([
    ['denied', 'blocked'],
    ['unsupported', 'Add to Home Screen'],
    ['insecure', 'https'],
  ] as const)('says what is in the way when notifications are %s', (permission, words) => {
    Object.assign(alerts, { on: true, permission })
    expect(html()).toContain(words)
    expect(html()).not.toContain('>Switch on<')
  })
})

describe('AppPopover install', () => {
  // Installing from the browser is kept but no longer offered: the phone app is the way onto a phone.
  it('the app menu has no install section', () => {
    expect(html()).not.toContain('Install')
  })

  it('the web app has no About line: that is for the phone app', () => {
    expect(html()).not.toContain('>About<')
  })
})
