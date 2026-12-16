// What the phone app's screens share: the outbox, the kept copies, which tab and sheet are open, and the one
// message at the bottom.

import { currentAccount, onSignedIn } from '../account/auth'
import { createTaskOnce } from '../api/tasks'
import type { Task } from '../api/types'
import { data } from '../state/data.svelte'
import type { AddKind } from '../state/popover.svelte'
import { handleApiError, phoneData } from '../state/session.svelte'
import type { AddForm } from './add'
import { createOutbox, type OutboxEntry } from './outbox'
import { createSnapshots } from './snapshot'
import { preferences } from './storage'

export type Tab = 'week' | 'progress' | 'all'

export const snapshots = createSnapshots(preferences)

export const outbox = createOutbox({
  store: preferences,
  // A sign-in that ended shows the sign-in screen; the task keeps waiting.
  send: (task, key) =>
    createTaskOnce(task, key).catch((error: unknown) => {
      handleApiError(error)
      throw error
    }),
  now: () => new Date(),
  newKey: () => crypto.randomUUID(),
  account: currentAccount,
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
  /** What the Add sheet is adding. */
  addKind: 'task' as AddKind,
  editing: null as OutboxEntry | null,
  /** The task whose progress sheet is open. */
  progressTask: null as Task | null,
  // What is typed in an open sheet. Kept here because the sign-in screen takes the sheet's place for a while.
  addDraft: null as AddForm | null,
  progressDraft: null as { id: number; value: number; typing: boolean; text: string } | null,
  outboxOpen: false,
  /** The last screen that read showed a kept copy: the server can't be reached. */
  offline: false,
  /** Set when the screens need a newer APK than the one installed (see update.ts). */
  needsInstall: false,
})

outbox.subscribe((entries) => {
  // Another account's waiting tasks are not shown.
  const me = currentAccount()
  const mine = entries.filter((e) => e.account === null || e.account === me)
  // Fewer entries than before: something reached the server, which the screens should show.
  if (mine.length < phone.entries.length) phone.revision++
  phone.entries = mine
})

function forgetWhatWasRead(): Promise<void> {
  data.groups = []
  data.archivedGroups = []
  data.milestones = []
  return snapshots.clear()
}

phoneData.waiting = () => phone.entries.length
phoneData.forget = forgetWhatWasRead

// After a sign-in, from whichever screen: what nobody owned is this person's, and what waits can go.
onSignedIn(async (account, before) => {
  if (before && before !== account) {
    // What the other person was typing is theirs.
    closeAdd()
    closeProgress()
    await forgetWhatWasRead()
  }
  await outbox.claim(account)
  phone.revision++
  void outbox.flush()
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
  // Asked again while open (the home screen shortcut), the sheet keeps what it has.
  if (!phone.adding || phone.editing?.key !== editing?.key) phone.addDraft = null
  phone.editing = editing
  phone.addKind = 'task'
  phone.adding = true
}

export function closeAdd(): void {
  phone.adding = false
  phone.addKind = 'task'
  phone.editing = null
  phone.addDraft = null
}

export function closeProgress(): void {
  phone.progressTask = null
  phone.progressDraft = null
}
