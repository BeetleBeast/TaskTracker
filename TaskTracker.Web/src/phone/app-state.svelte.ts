// What the phone app's screens share: the outbox, the kept copies, which tab and sheet are open, and the one
// message at the bottom.

import { createTaskOnce } from '../api/tasks'
import type { Task } from '../api/types'
import { createOutbox, type OutboxEntry } from './outbox'
import { createSnapshots } from './snapshot'
import { preferences } from './storage'

export type Tab = 'week' | 'progress' | 'all'

export const snapshots = createSnapshots(preferences)

export const outbox = createOutbox({
  store: preferences,
  send: (task, key) => createTaskOnce(task, key),
  now: () => new Date(),
  newKey: () => crypto.randomUUID(),
  // Add answers after this; a send still under way carries on, and the screens update when it lands.
  waitMs: 4000,
})

export const phone = $state({
  tab: 'week' as Tab,
  /** The outbox, as shown. */
  entries: [] as OutboxEntry[],
  /** Goes up when something changed that the screens should read again (a task sent from the outbox, a save). */
  revision: 0,
  /** The message at the bottom, and what Undo does, if anything. */
  notice: '',
  undo: null as (() => void) | null,
  /** The Add sheet: open, and the parked outbox entry it is fixing, if any. */
  adding: false,
  editing: null as OutboxEntry | null,
  /** The task whose progress sheet is open. */
  progressTask: null as Task | null,
  outboxOpen: false,
  /** The last screen that read showed a kept copy: the server can't be reached. */
  offline: false,
  /** Set when the screens need a newer APK than the one installed (see update.ts). */
  needsInstall: false,
})

outbox.subscribe((entries) => {
  // Fewer entries than before: something reached the server, which the screens should show.
  if (entries.length < phone.entries.length) phone.revision++
  phone.entries = entries
})

export function say(message: string, undo: (() => void) | null = null): void {
  // The same text again would not restart the message's timer.
  phone.notice = ''
  queueMicrotask(() => {
    phone.notice = message
    phone.undo = undo
  })
}

export function openAdd(editing: OutboxEntry | null = null): void {
  phone.editing = editing
  phone.adding = true
}
