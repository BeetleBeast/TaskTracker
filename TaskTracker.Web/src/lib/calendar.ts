import type { Task } from '../api/types'
import { coordinatesText } from './location'

/*
 * A task in someone else's calendar: "add event" links for Google Calendar and Outlook, and the feed
 * address. The events follow the rules of the API's own calendar files (CalendarFile.cs): "Due: title"
 * for a due date, 00:00 and 23:59 are all day, any other time lasts half an hour, and times are
 * wall-clock values without a zone.
 */

export type CalendarEvent = { kind: 'due' | 'scheduled'; title: string; start: string; allDay: boolean }

type Source = Pick<Task, 'title' | 'description' | 'dueDate' | 'scheduledDate' | 'location' | 'latitude' | 'longitude'>

const TIMED_MINUTES = 30
/** Both services take the event in the address, which cannot be very long. */
const DETAILS_MAX = 1000

export function eventsOf(task: Pick<Task, 'title' | 'dueDate' | 'scheduledDate'>): CalendarEvent[] {
  const event = (kind: CalendarEvent['kind'], title: string, start: string): CalendarEvent => {
    const time = start.slice(11, 19)
    return { kind, title, start: start.slice(0, 19), allDay: time === '00:00:00' || time.startsWith('23:59') }
  }
  const events: CalendarEvent[] = []
  if (task.dueDate) events.push(event('due', `Due: ${task.title}`, task.dueDate))
  if (task.scheduledDate) events.push(event('scheduled', task.title, task.scheduledDate))
  return events
}

/** Wall-clock arithmetic done in UTC, so that no clock change falls in between. */
function times(event: CalendarEvent): { start: string; end: string } {
  const start = new Date(`${event.allDay ? `${event.start.slice(0, 10)}T00:00:00` : event.start}Z`)
  const end = new Date(start)
  if (event.allDay) end.setUTCDate(end.getUTCDate() + 1)
  else end.setUTCMinutes(end.getUTCMinutes() + TIMED_MINUTES)
  return { start: start.toISOString().slice(0, 19), end: end.toISOString().slice(0, 19) }
}

function details(task: Source): { text: string; place: string } {
  const text = task.description ?? ''
  return {
    text: text.length > DETAILS_MAX ? `${text.slice(0, DETAILS_MAX)}…` : text,
    place: task.location || coordinatesText(task),
  }
}

/** Empty values are left out. Spaces are %20: Outlook shows a `+` as it is. */
const query = (values: Record<string, string>) =>
  new URLSearchParams(Object.entries(values).filter(([, value]) => value !== ''))
    .toString()
    .replace(/\+/g, '%20')

export function googleLink(event: CalendarEvent, task: Source): string {
  const { start, end } = times(event)
  const compact = (value: string) => (event.allDay ? value.slice(0, 10) : value).replace(/[-:]/g, '')
  const { text, place } = details(task)
  return `https://calendar.google.com/calendar/render?${query({
    action: 'TEMPLATE',
    text: event.title,
    dates: `${compact(start)}/${compact(end)}`,
    details: text,
    location: place,
  })}`
}

/** Personal (outlook.com) and work or school (Microsoft 365) accounts live on different hosts. */
const OUTLOOK_HOSTS = { personal: 'outlook.live.com', work: 'outlook.office.com' } as const

export function outlookLink(account: keyof typeof OUTLOOK_HOSTS, event: CalendarEvent, task: Source): string {
  const { start, end } = times(event)
  const { text, place } = details(task)
  return `https://${OUTLOOK_HOSTS[account]}/calendar/0/deeplink/compose?${query({
    path: '/calendar/action/compose',
    rru: 'addevent',
    subject: event.title,
    startdt: start,
    enddt: end,
    allday: String(event.allDay),
    body: text,
    location: place,
  })}`
}

export type FeedDates = 'Both' | 'Due' | 'Scheduled'

export const feedAddress = (url: string, dates: FeedDates) => (dates === 'Both' ? url : `${url}?dates=${dates}`)

const PRIVATE_IP = /^(127\.|10\.|192\.168\.|169\.254\.|172\.(1[6-9]|2\d|3[01])\.)/
const IP = /^\d+\.\d+\.\d+\.\d+$/

/**
 * Whether an online calendar certainly cannot reach this address. False does not promise that it can:
 * a public name may still point into the home network.
 */
export function onlyOnThisNetwork(url: string): boolean {
  const host = new URL(url).hostname
  if (IP.test(host)) return PRIVATE_IP.test(host)
  return !host.includes('.') || host.startsWith('[') || /\.(local|lan|home\.arpa)$/.test(host)
}
