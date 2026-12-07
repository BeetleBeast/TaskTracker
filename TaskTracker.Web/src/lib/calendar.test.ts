import { describe, expect, it } from 'vitest'
import type { Task } from '../api/types'
import { eventsOf, feedAddress, googleLink, onlyOnThisNetwork, outlookLink } from './calendar'

const task = (more: Partial<Task> = {}) =>
  ({
    title: 'Call Sam',
    description: null,
    dueDate: null,
    scheduledDate: null,
    location: null,
    latitude: null,
    longitude: null,
    ...more,
  }) as Task

const params = (url: string) => Object.fromEntries(new URL(url).searchParams)
const first = (more: Partial<Task>) => ({ task: task(more), event: eventsOf(task(more))[0] })

describe('eventsOf', () => {
  it('is empty without dates', () => {
    expect(eventsOf(task())).toEqual([])
  })

  it('makes one event for each date, named as the feed names them', () => {
    expect(eventsOf(task({ dueDate: '2026-12-10T23:59:00', scheduledDate: '2026-12-08T09:30:00' }))).toEqual([
      { kind: 'due', title: 'Due: Call Sam', start: '2026-12-10T23:59:00', allDay: true },
      { kind: 'scheduled', title: 'Call Sam', start: '2026-12-08T09:30:00', allDay: false },
    ])
  })

  it('takes midnight as all day', () => {
    expect(eventsOf(task({ scheduledDate: '2026-12-08T00:00:00' }))[0].allDay).toBe(true)
  })
})

describe('googleLink', () => {
  it('ends an all-day event on the next day', () => {
    const { task: t, event } = first({ dueDate: '2026-12-31T23:59:00' })
    const url = googleLink(event, t)
    expect(url).toMatch(/^https:\/\/calendar\.google\.com\/calendar\/render\?/)
    expect(params(url)).toEqual({ action: 'TEMPLATE', text: 'Due: Call Sam', dates: '20261231/20270101' })
  })

  it('gives a timed event half an hour of wall-clock time', () => {
    const { task: t, event } = first({ scheduledDate: '2026-12-08T23:45:00' })
    expect(params(googleLink(event, t)).dates).toBe('20261208T234500/20261209T001500')
  })

  it('carries the description and place, with spaces as %20', () => {
    const { task: t, event } = first({ dueDate: '2026-12-10T23:59:00', description: 'a+b & c', location: 'Queen St' })
    const url = googleLink(event, t)
    expect(params(url)).toMatchObject({ details: 'a+b & c', location: 'Queen St' })
    expect(url).toContain('location=Queen%20St')
    expect(url).not.toContain('+')
  })

  it('uses the coordinates for a place without a name', () => {
    const { task: t, event } = first({ dueDate: '2026-12-10T23:59:00', latitude: -36.8, longitude: 174.7 })
    expect(params(googleLink(event, t)).location).toBe('-36.8, 174.7')
  })

  it('cuts a long description so the address stays usable', () => {
    const { task: t, event } = first({ dueDate: '2026-12-10T23:59:00', description: 'x'.repeat(5000) })
    expect(params(googleLink(event, t)).details).toBe(`${'x'.repeat(1000)}…`)
  })
})

describe('outlookLink', () => {
  it('sends an all-day event as midnight to the next midnight', () => {
    const { task: t, event } = first({ dueDate: '2026-12-10T23:59:00' })
    const url = outlookLink('personal', event, t)
    expect(url).toMatch(/^https:\/\/outlook\.live\.com\/calendar\/0\/deeplink\/compose\?/)
    expect(params(url)).toEqual({
      path: '/calendar/action/compose',
      rru: 'addevent',
      subject: 'Due: Call Sam',
      startdt: '2026-12-10T00:00:00',
      enddt: '2026-12-11T00:00:00',
      allday: 'true',
    })
  })

  it('sends a timed event to a work or school account', () => {
    const { task: t, event } = first({ scheduledDate: '2026-12-08T09:30:00', description: 'Bring the quote', location: 'Office' })
    const url = outlookLink('work', event, t)
    expect(url).toMatch(/^https:\/\/outlook\.office\.com\/calendar\/0\/deeplink\/compose\?/)
    expect(params(url)).toMatchObject({
      startdt: '2026-12-08T09:30:00',
      enddt: '2026-12-08T10:00:00',
      allday: 'false',
      body: 'Bring the quote',
      location: 'Office',
    })
    expect(url).not.toContain('+')
  })
})

describe('feedAddress', () => {
  const url = 'http://localhost:5167/api/calendar/feed/abc.ics'

  it('narrows to one kind of date only when asked', () => {
    expect(feedAddress(url, 'Both')).toBe(url)
    expect(feedAddress(url, 'Due')).toBe(`${url}?dates=Due`)
    expect(feedAddress(url, 'Scheduled')).toBe(`${url}?dates=Scheduled`)
  })
})

describe('onlyOnThisNetwork', () => {
  it.each([
    'http://localhost:5167/x',
    'http://127.0.0.1/x',
    'http://[::1]:5167/x',
    'http://10.0.0.4/x',
    'http://192.168.1.20/x',
    'http://172.31.0.1/x',
    'https://desktop-xk001/x',
    'https://tasks.local/x',
    'https://tasks.home.arpa/x',
  ])('is true for %s', (url) => {
    expect(onlyOnThisNetwork(url)).toBe(true)
  })

  it.each(['https://tasks.example.com/x', 'http://172.32.0.1/x', 'http://8.8.8.8/x', 'https://10.example.com/x'])('is false for %s', (url) => {
    expect(onlyOnThisNetwork(url)).toBe(false)
  })
})
