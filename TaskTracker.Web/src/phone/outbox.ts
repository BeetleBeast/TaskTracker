// The phone app's outbox: every task added on the phone goes in here first, with a key of its own, and leaves once
// the server has it. Sends go oldest first, each with its Idempotency-Key, so a send that timed out after the server
// saved it is answered with that task the next time, never a second one (API "Sending a task once").
//
// - The server out of reach (no answer, or 5xx from the gateway): the entry waits for the next flush.
// - The server refused it (a 4xx, such as a group deleted since): the entry is parked as 'needs-look' with the
//   reason, and the entries after it are still sent. Parked entries go again only after `resend`.
// - A waiting entry can't be changed: its send may have reached the server already, and a resend with the same key
//   is answered with the task as first sent. It can only be removed.
// - An entry belongs to the account that added it: while another is signed in it is neither sent nor shown.

import { t } from '../i18n'
import { ChangedElsewhereError } from '../api/client'
import type { NewTask, Task } from '../api/types'
import { ApiError } from '../api/unwrap'
import type { KeyValue } from './storage'

export type OutboxEntry = {
  key: string
  task: NewTask
  /** When it was added on the phone, ISO. */
  queuedAt: string
  attempts: number
  state: 'waiting' | 'needs-look'
  /** Why the server refused it, for a parked entry. */
  problem: string | null
  /** Whose task it is (the email signed in when it was added); null when nobody was. Never sent as another's. */
  account: string | null
}

export type Outbox = {
  entries(): OutboxEntry[]
  subscribe(listener: (entries: OutboxEntry[]) => void): () => void
  load(): Promise<void>
  /**
   * Queues the task and sends what is waiting. `sent` is the created task, or null when it is still waiting (no
   * answer within `waitMs`; it keeps going) or parked.
   */
  add(task: NewTask): Promise<{ sent: Task | null }>
  flush(): Promise<void>
  remove(key: string): Promise<void>
  /** Fixes a parked task, puts it back to waiting and sends it, as `add` does. Leaves a waiting entry as it is. */
  resend(key: string, task: NewTask): Promise<{ sent: Task | null }>
  /** Gives the entries that belong to nobody to this account. */
  claim(account: string): Promise<void>
}

const STORAGE_KEY = 'tasktracker.outbox'

/** The reason the server refused a send for good, or null when it may take it later. */
function refusal(e: unknown): string | null {
  if (e instanceof ChangedElsewhereError) return e.detail || t.phone.refused
  if (e instanceof ApiError && e.status >= 400 && e.status < 500 && e.status !== 408 && e.status !== 429)
    return e.detail || e.message
  return null
}

export function createOutbox(deps: {
  store: KeyValue
  send: (task: NewTask, key: string) => Promise<Task>
  now: () => Date
  newKey: () => string
  /** Who is signed in, or null when that is not known. */
  account: () => string | null
  /** How long `add` and `resend` wait for the server before answering "still waiting". */
  waitMs?: number
}): Outbox {
  let list: OutboxEntry[] = []
  const listeners = new Set<(entries: OutboxEntry[]) => void>()
  let running: Promise<Map<string, Task>> | null = null

  async function save(next: OutboxEntry[]) {
    list = next
    for (const listener of listeners) listener([...list])
    await deps.store.set(STORAGE_KEY, JSON.stringify(list))
  }

  const patch = (key: string, change: Partial<OutboxEntry>) => save(list.map((e) => (e.key === key ? { ...e, ...change } : e)))

  /** Sends the waiting entries in order; returns what the server created, by key. */
  async function sendAll(): Promise<Map<string, Task>> {
    const created = new Map<string, Task>()
    for (const key of list.filter((e) => e.state === 'waiting').map((e) => e.key)) {
      // As it is now: removed or parked while an earlier one was being sent means it is not sent.
      const entry = list.find((e) => e.key === key)
      if (!entry || entry.state !== 'waiting') continue
      // Someone else's: it waits until they sign in again.
      const me = deps.account()
      if (me && entry.account && entry.account !== me) continue
      try {
        const task = await deps.send(entry.task, entry.key)
        created.set(entry.key, task)
        await save(list.filter((e) => e.key !== entry.key))
      } catch (e) {
        const reason = refusal(e)
        if (reason === null) {
          await patch(entry.key, { attempts: entry.attempts + 1 })
          break // still out of reach: the rest would fail the same way, and must not overtake it
        }
        await patch(entry.key, { attempts: entry.attempts + 1, state: 'needs-look', problem: reason })
      }
    }
    return created
  }

  function flushOnce(): Promise<Map<string, Task>> {
    running ??= sendAll().finally(() => (running = null))
    return running
  }

  /** Sends what waits, after any flush already under way (which may have started before `key` was waiting). */
  async function sendKey(key: string): Promise<{ sent: Task | null }> {
    const sending = (async () => {
      if (running) await running
      return (await flushOnce()).get(key) ?? null
    })()
    if (deps.waitMs === undefined) return { sent: await sending }
    let timer: ReturnType<typeof setTimeout> | undefined
    const gaveUp = new Promise<null>((resolve) => (timer = setTimeout(() => resolve(null), deps.waitMs)))
    try {
      return { sent: await Promise.race([sending, gaveUp]) }
    } finally {
      clearTimeout(timer)
    }
  }

  return {
    entries: () => [...list],
    subscribe(listener) {
      listeners.add(listener)
      return () => listeners.delete(listener)
    },
    async load() {
      try {
        const stored = JSON.parse((await deps.store.get(STORAGE_KEY)) ?? '[]') as unknown
        list = Array.isArray(stored) ? (stored as OutboxEntry[]).map((e) => ({ ...e, account: e.account ?? null })) : []
      } catch {
        list = []
      }
      for (const listener of listeners) listener([...list])
    },
    async add(task) {
      const key = deps.newKey()
      const queuedAt = deps.now().toISOString()
      await save([...list, { key, task, queuedAt, attempts: 0, state: 'waiting', problem: null, account: deps.account() }])
      return sendKey(key)
    },
    async flush() {
      await flushOnce()
    },
    remove: (key) => save(list.filter((e) => e.key !== key)),
    claim: (account) => save(list.map((e) => (e.account ? e : { ...e, account }))),
    async resend(key, task) {
      // A parked entry was refused, so the server never kept its key: the same key is safe with the fix.
      if (list.find((e) => e.key === key)?.state !== 'needs-look') return { sent: null }
      await patch(key, { task, state: 'waiting', problem: null })
      return sendKey(key)
    },
  }
}
