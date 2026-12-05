import { render } from 'svelte/server'
import { beforeEach, describe, expect, it } from 'vitest'
import { feed } from '../state/calendar.svelte'
import CalendarPopover from './CalendarPopover.svelte'

const html = () => render(CalendarPopover).body
const local = 'http://localhost:5167/api/calendar/feed/abc.ics'

beforeEach(() => {
  Object.assign(feed, { enabled: null, createdAt: null, url: '', dates: 'Both', busy: false, loadFailed: false, problem: '' })
})

describe('CalendarPopover', () => {
  it('waits until it knows', () => {
    expect(html()).toContain('Loading')
    expect(html()).not.toContain('Turn on the feed')
  })

  it('offers to switch the feed on', () => {
    feed.enabled = false
    expect(html()).toContain('Turn on the feed')
  })

  it('cannot show an address made earlier', () => {
    Object.assign(feed, { enabled: true, createdAt: '2026-12-01T10:00:00' })
    const body = html()
    expect(body).toContain('can’t be shown again')
    expect(body).toContain('New address')
    expect(body).toContain('Switch off')
    expect(body).not.toContain('Copy')
  })

  it('shows a new address with the chosen dates, and how to add it', () => {
    Object.assign(feed, { enabled: true, createdAt: '2026-12-05T10:00:00', url: local, dates: 'Due' })
    const body = html()
    expect(body).toContain(`value="${local}?dates=Due"`)
    expect(body).toContain('Copy')
    expect(body).toContain('Google Calendar')
    expect(body).toContain('Subscribe from web')
  })

  it('warns that online calendars cannot read a local address', () => {
    Object.assign(feed, { enabled: true, createdAt: 'x', url: local })
    expect(html()).toContain('can’t read this address')
    feed.url = 'https://tasks.example.com/api/calendar/feed/abc.ics'
    expect(html()).not.toContain('can’t read this address')
    expect(html()).toContain('reached from the internet')
  })

  it('says why a change was refused', () => {
    Object.assign(feed, { enabled: false, problem: 'Could not make the address.' })
    expect(html()).toContain('Could not make the address.')
  })
})
