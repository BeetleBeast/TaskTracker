// The phone app's outbox: every task added on the phone goes in here first, with a key of its own, and leaves once
// the server has it. Sends go oldest first, each with its Idempotency-Key, so a send that timed out after the server
// saved it is answered with that task the next time, never a second one (API "Sending a task once").
//
// - The server out of reach (no answer, or 5xx from the gateway): the entry waits for the next flush.
// - The server refused it (a 4xx, such as a group deleted since): the entry is parked as 'needs-look' with the
//   reason, and the entries after it are still sent. Parked entries go again only after `update`.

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
}

export type Outbox = {
  entries(): OutboxEntry[]
  subscribe(listener: (entries: OutboxEntry[]) => void): () => void
  load(): Promise<void>
  /** Queues the task and sends what is waiting. `sent` is the created task, or null when it is still waiting or parked. */
  add(task: NewTask): Promise<{ sent: Task | null }>
  flush(): Promise<void>
  remove(key: string): Promise<void>
  /** Changes a queued task, and puts a parked one back to waiting. */
  update(key: string, task: NewTask): Promise<void>
}

const STORAGE_KEY = 'tasktracker.outbox'

/** The reason the server refused a send for good, or null when it may take it later. */
function refusal(e: unknown): string | null {
  if (e instanceof ChangedElsewhereError) return e.detail || 'The server refused it.'
  if (e instanceof ApiError && e.status >= 400 && e.status < 500 && e.status !== 408 && e.status !== 429)
    return e.detail || e.message
  return null
}

export function createOutbox(deps: {
  store: KeyValue
  send: (task: NewTask, key: string) => Promise<Task>
  now: () => Date
  newKey: () => string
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
    for (const entry of list.filter((e) => e.state === 'waiting')) {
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

  return {
    entries: () => [...list],
    subscribe(listener) {
      listeners.add(listener)
      return () => listeners.delete(listener)
    },
    async load() {
      try {
        const stored = JSON.parse((await deps.store.get(STORAGE_KEY)) ?? '[]') as unknown
        list = Array.isArray(stored) ? (stored as OutboxEntry[]) : []
      } catch {
        list = []
      }
      for (const listener of listeners) listener([...list])
    },
    async add(task) {
      const key = deps.newKey()
      await save([...list, { key, task, queuedAt: deps.now().toISOString(), attempts: 0, state: 'waiting', problem: null }])
      // A flush already under way may have started before this entry: wait for it, then send.
      if (running) await running
      const created = await flushOnce()
      return { sent: created.get(key) ?? null }
    },
    async flush() {
      await flushOnce()
    },
    remove: (key) => save(list.filter((e) => e.key !== key)),
    update: (key, task) => patch(key, { task, state: 'waiting', problem: null }),
  }
}
