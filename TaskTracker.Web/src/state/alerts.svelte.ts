// Reminder alerts: browser notifications for the reminders that come due. There is no push server, so
// the app itself asks every half minute, and alerts appear only while it is open.

import { t } from '../i18n'
import { api } from '../api/client'
import { listTasks, type TaskQuery } from '../api/tasks'
import type { Task } from '../api/types'
import { alertsFor, alertWindow, gather, type Alert } from '../lib/alerts'
import { readStored, writeStored } from '../lib/stored'
import { OPEN_TASK } from '../sw/notify'
import { handleApiError, session } from './session.svelte'
import { openTask } from './task-popover.svelte'

export const POLL_MS = 30_000

/** 'insecure': not on https or localhost. 'unsupported': this browser has no notifications here. */
export type Permission = NotificationPermission | 'insecure' | 'unsupported'

function permissionNow(): Permission {
  if (globalThis.isSecureContext === false) return 'insecure'
  return typeof Notification === 'undefined' ? 'unsupported' : Notification.permission
}

export const alerts = $state({
  /** Switched on in this browser. */
  on: readStored('alerts', ['on', 'off'], 'off') === 'on',
  permission: permissionNow(),
  /** Why the last alert did not show. */
  problem: '',
})

const LAST_KEY = 'tasktracker.alerts.checked'

type Deps = {
  now: () => Date
  list: (query: TaskQuery) => Promise<{ items: Task[]; total: number }>
  show: (alert: Alert) => Promise<void>
  storage: () => Pick<Storage, 'getItem' | 'setItem'> | undefined
}

const real: Deps = {
  now: () => new Date(),
  list: (query) => listTasks(query, api),
  show,
  storage: () => globalThis.localStorage,
}

/** Shows one notification: through the service worker where there is one, as phones require. */
async function show({ title, body, tag, taskId }: Alert): Promise<void> {
  const options = { body, tag, icon: '/icons/icon-192.png', data: { taskId } }
  const registration = await navigator.serviceWorker?.getRegistration()
  if (registration) return registration.showNotification(title, options)
  const notification = new Notification(title, options)
  notification.onclick = () => {
    window.focus()
    if (taskId !== null) void openTask(taskId, null)
  }
}

function readLast(storage: Deps['storage']): string | null {
  try {
    return storage()?.getItem(LAST_KEY) ?? null
  } catch {
    return null
  }
}

/** Kept in the browser, so that a second tab or the next start does not repeat an alert. */
let lastHeld: string | null = null

function writeLast(storage: Deps['storage'], value: string): void {
  lastHeld = value
  try {
    storage()?.setItem(LAST_KEY, value)
  } catch {
    // Only this page remembers then.
  }
}

async function showAll(shown: readonly Alert[], deps: Deps): Promise<void> {
  for (const alert of shown) {
    try {
      await deps.show(alert)
      alerts.problem = ''
    } catch (e) {
      console.warn('Could not show a reminder.', e)
      alerts.problem = t.tasks.alerts.failed
    }
  }
}

/** Every page: what is not read now is not looked at again. */
async function dueBetween(window: { from: string; to: string }, deps: Deps): Promise<Task[]> {
  const query = { remindFrom: window.from, remindTo: window.to, limit: 100 }
  const found: Task[] = []
  for (;;) {
    const { items, total } = await deps.list(found.length === 0 ? query : { ...query, offset: found.length })
    found.push(...items)
    if (items.length === 0 || found.length >= total) return found
  }
}

let looking = false

export async function checkReminders(deps: Deps = real): Promise<void> {
  if (looking || !alerts.on || alerts.permission !== 'granted' || session.needsLogin) return
  looking = true
  try {
    const now = deps.now()
    const window = alertWindow(readLast(deps.storage) ?? lastHeld, now)
    if (window.from < window.to) {
      await showAll(gather(alertsFor(await dueBetween(window, deps), window, now)), deps)
    }
    writeLast(deps.storage, window.to)
  } catch (e) {
    // The same time is looked over again, so nothing is lost.
    if (!handleApiError(e)) console.warn('Could not check the reminders.', e)
  } finally {
    looking = false
  }
}

/** Asks the browser, which only allows it from a click. Reminders already past are not shown. */
export async function switchAlertsOn(
  request: () => Promise<NotificationPermission> = () => Notification.requestPermission(),
  deps: Deps = real,
): Promise<void> {
  alerts.problem = ''
  alerts.permission = await request()
  if (alerts.permission !== 'granted') return
  alerts.on = true
  writeStored('alerts', 'on', deps.storage as () => Storage)
  writeLast(deps.storage, alertWindow(null, deps.now()).to)
}

export function switchAlertsOff(deps: Deps = real): void {
  alerts.on = false
  alerts.problem = ''
  writeStored('alerts', 'off', deps.storage as () => Storage)
}

export async function testAlert(deps: Deps = real): Promise<void> {
  await showAll([{ taskId: null, tag: 'test', title: t.tasks.alerts.testTitle, body: t.tasks.alerts.testBody }], deps)
}

/** Looks for due reminders while the app is open, and opens the task of a clicked one. */
export function startAlerts(): () => void {
  const look = () => {
    // The browser's own settings may have changed it.
    alerts.permission = permissionNow()
    void checkReminders()
  }
  const onvisible = () => document.visibilityState === 'visible' && look()
  const onmessage = (event: MessageEvent) => {
    const { type, taskId } = (event.data ?? {}) as { type?: unknown; taskId?: unknown }
    if (type === OPEN_TASK && typeof taskId === 'number' && !session.needsLogin) void openTask(taskId, null)
  }

  // A reminder clicked while the app was closed opens it with the task in the address.
  const address = new URL(location.href)
  const asked = Number(address.searchParams.get('task'))
  if (Number.isInteger(asked) && asked > 0) {
    address.searchParams.delete('task')
    history.replaceState(history.state, '', address)
    void openTask(asked, null)
  }

  const timer = setInterval(look, POLL_MS)
  document.addEventListener('visibilitychange', onvisible)
  navigator.serviceWorker?.addEventListener('message', onmessage)
  look()
  return () => {
    clearInterval(timer)
    document.removeEventListener('visibilitychange', onvisible)
    navigator.serviceWorker?.removeEventListener('message', onmessage)
  }
}
