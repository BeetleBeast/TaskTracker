import { render } from 'svelte/server'
import { describe, expect, it } from 'vitest'
import type { Task } from '../../api/types'
import CalendarChoices from './CalendarChoices.svelte'

const task = (more: Partial<Task> = {}) =>
  ({ id: 7, title: 'Call', description: null, dueDate: null, scheduledDate: null, location: null, latitude: null, longitude: null, ...more }) as Task
const html = (more: Partial<Task>) => render(CalendarChoices, { props: { task: task(more), onchoose: () => {} } }).body
const hrefs = (body: string) => [...body.matchAll(/href="([^"]+)"/g)].map((m) => m[1])

describe('CalendarChoices', () => {
  it('offers Google, both Outlooks and a file', () => {
    const links = hrefs(html({ dueDate: '2026-12-10T23:59:00' }))
    expect(links.map((href) => href.split('?')[0])).toEqual([
      'https://calendar.google.com/calendar/render',
      'https://outlook.live.com/calendar/0/deeplink/compose',
      'https://outlook.office.com/calendar/0/deeplink/compose',
      '/api/tasks/7/calendar.ics',
    ])
  })

  it('opens the calendar sites apart from the app', () => {
    const body = html({ dueDate: '2026-12-10T23:59:00' })
    expect(body.match(/target="_blank"/g)).toHaveLength(3)
    expect(body.match(/rel="noopener noreferrer"/g)).toHaveLength(3)
    expect(body).toContain('download')
  })

  it('offers each date by itself, and one file for both', () => {
    const body = html({ dueDate: '2026-12-10T23:59:00', scheduledDate: '2026-12-08T00:00:00' })
    expect(hrefs(body)).toHaveLength(7)
    expect(body).toContain('Due date')
    expect(body).toContain('Scheduled date')
  })

  it('does not head a single date', () => {
    expect(html({ dueDate: '2026-12-10T23:59:00' })).not.toContain('Due date')
  })
})
