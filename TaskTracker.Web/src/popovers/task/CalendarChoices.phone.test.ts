import { render } from 'svelte/server'
import { describe, expect, it, vi } from 'vitest'
import type { Task } from '../../api/types'
import CalendarChoices from './CalendarChoices.svelte'

vi.mock('../../phone/config', () => ({ isPhone: true, apiBase: 'https://tasks.example.test', bundleVersion: '20261210.1600' }))

describe('CalendarChoices in the phone app', () => {
  it('fetches the calendar file from the server', () => {
    const task = { id: 7, title: 'Call', description: null, dueDate: '2026-12-10T23:59:00', scheduledDate: null, location: null } as Task
    const body = render(CalendarChoices, { props: { task, onchoose: () => {} } }).body
    expect(body).toContain('href="https://tasks.example.test/api/tasks/7/calendar.ics"')
  })
})
