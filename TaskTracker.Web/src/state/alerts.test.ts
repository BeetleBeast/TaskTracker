import { beforeEach, describe, expect, it, vi } from 'vitest'
import { UnauthorizedError } from '../api/client'
import type { Task } from '../api/types'
import type { Alert } from '../lib/alerts'
import { alerts, checkReminders, switchAlertsOff, switchAlertsOn } from './alerts.svelte'
import { session } from './session.svelte'

let stored: Map<string, string>
const storage = () => ({ getItem: (k: string) => stored.get(k) ?? null, setItem: (k: string, v: string) => void stored.set(k, v) }) as Storage
const LAST = 'tasktracker.alerts.checked'

let now: Date
let list: ReturnType<typeof vi.fn<(query: object) => Promise<{ items: Task[]; total: number }>>>
let show: ReturnType<typeof vi.fn<(alert: Alert) => Promise<void>>>
const deps = () => ({ now: () => now, list, show, storage })

const task = { id: 7, title: 'Call', dueDate: '2026-12-05T16:00:00', scheduledDate: null, reminderTimes: ['2026-12-05T15:00:00'] } as Task

beforeEach(() => {
  stored = new Map([[LAST, '2026-12-05T14:59:00']])
  now = new Date(2026, 11, 5, 15, 0, 30)
  list = vi.fn(async () => ({ items: [task], total: 1 }))
  show = vi.fn(async () => {})
  Object.assign(alerts, { on: true, permission: 'granted', problem: '' })
  session.needsLogin = false
})

describe('checkReminders', () => {
  it('asks for what came due since the last look, shows it and remembers the look', async () => {
    await checkReminders(deps())
    expect(list).toHaveBeenCalledWith({ remindFrom: '2026-12-05T14:59:00', remindTo: '2026-12-05T15:00:30', limit: 100 })
    expect(show).toHaveBeenCalledWith(expect.objectContaining({ taskId: 7, title: 'Call' }))
    expect(stored.get(LAST)).toBe('2026-12-05T15:00:30')
  })

  it('reads every page before it counts the time as looked over', async () => {
    const many = Array.from({ length: 130 }, (_, i) => ({ ...task, id: i + 1 }) as Task)
    list.mockImplementation(async (query) => {
      const from = (query as { offset?: number }).offset ?? 0
      return { items: many.slice(from, from + 100), total: many.length }
    })
    await checkReminders(deps())
    expect(list).toHaveBeenCalledTimes(2)
    expect(show).toHaveBeenCalledWith(expect.objectContaining({ title: '130 reminders' }))
    expect(stored.get(LAST)).toBe('2026-12-05T15:00:30')
  })

  it('does nothing while alerts are off or not allowed', async () => {
    alerts.on = false
    await checkReminders(deps())
    Object.assign(alerts, { on: true, permission: 'denied' })
    await checkReminders(deps())
    expect(list).not.toHaveBeenCalled()
  })

  it('only notes the time on the first look', async () => {
    stored.clear()
    await checkReminders(deps())
    expect(list).not.toHaveBeenCalled()
    expect(stored.get(LAST)).toBe('2026-12-05T15:00:30')
  })

  it('looks again over the same time after a failure', async () => {
    vi.spyOn(console, 'warn').mockImplementation(() => {})
    list.mockRejectedValue(new TypeError('Failed to fetch'))
    await checkReminders(deps())
    expect(stored.get(LAST)).toBe('2026-12-05T14:59:00')
  })

  it('sends a 401 to the sign-in screen', async () => {
    list.mockRejectedValue(new UnauthorizedError())
    await checkReminders(deps())
    expect(session.needsLogin).toBe(true)
  })

  it('looks once at a time', async () => {
    await Promise.all([checkReminders(deps()), checkReminders(deps())])
    expect(list).toHaveBeenCalledOnce()
  })

  it('says when an alert could not be shown', async () => {
    vi.spyOn(console, 'warn').mockImplementation(() => {})
    show.mockRejectedValue(new TypeError('Illegal constructor'))
    await checkReminders(deps())
    expect(alerts.problem).toContain('could not show')
    expect(stored.get(LAST)).toBe('2026-12-05T15:00:30')
  })
})

describe('switching alerts', () => {
  beforeEach(() => Object.assign(alerts, { on: false, permission: 'default' }))

  it('turns them on once the browser allows it, starting from now', async () => {
    await switchAlertsOn(async () => 'granted', deps())
    expect(alerts.on).toBe(true)
    expect(stored.get('tasktracker.alerts')).toBe('on')
    expect(stored.get(LAST)).toBe('2026-12-05T15:00:30')
  })

  it('leaves them off when the browser refuses', async () => {
    await switchAlertsOn(async () => 'denied', deps())
    expect(alerts.on).toBe(false)
    expect(alerts.permission).toBe('denied')
  })

  it('turns them off', async () => {
    alerts.on = true
    switchAlertsOff(deps())
    expect(alerts.on).toBe(false)
    expect(stored.get('tasktracker.alerts')).toBe('off')
  })
})
