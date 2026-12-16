import { describe, expect, it } from 'vitest'
import type { NewTask, Task } from '../api/types'
import { UnauthorizedError } from '../api/client'
import { ApiError } from '../api/unwrap'
import { createOutbox, type Outbox } from './outbox'
import { loadIn } from '../i18n/load-in'
import type { KeyValue } from './storage'

function memoryStore(): KeyValue & { data: Map<string, string> } {
  const data = new Map<string, string>()
  return {
    data,
    get: async (key) => data.get(key) ?? null,
    set: async (key, value) => void data.set(key, value),
  }
}

type Call = { title: string; key: string }

/** A server that answers each send with the next of `answers` ('ok', or an error to throw), then 'ok'. */
function server(answers: ('ok' | Error)[] = []) {
  const calls: Call[] = []
  let id = 0
  const send = async (task: NewTask, key: string): Promise<Task> => {
    calls.push({ title: task.title, key })
    const answer = answers.shift() ?? 'ok'
    if (answer !== 'ok') throw answer
    return { id: ++id, title: task.title } as Task
  }
  return { calls, send }
}

const offline = () => new TypeError('Failed to fetch')

function outbox(
  store = memoryStore(),
  send = server().send,
  waitMs?: number,
  account: () => string | null = () => null,
): Outbox {
  let n = store.data.size === 0 ? 0 : 100 // a second outbox over the same store makes other keys
  return createOutbox({ store, send, now: () => new Date('2026-12-10T14:32:00Z'), newKey: () => `key-${++n}`, waitMs, account })
}

/** A server that holds the send of `title` until `release` is called, and answers the rest at once. */
function gated(title: string) {
  const calls: string[] = []
  let release = () => {}
  const held = new Promise<void>((resolve) => (release = resolve))
  let id = 0
  const send = async (task: NewTask): Promise<Task> => {
    calls.push(task.title)
    if (task.title === title) await held
    return { id: ++id, title: task.title } as Task
  }
  return { calls, send, release: () => release() }
}

const tick = () => new Promise((resolve) => setTimeout(resolve, 0))

describe('outbox accounts', () => {
  const as = (name: string | null) => () => name

  it('add stamps the current account', async () => {
    const box = outbox(memoryStore(), server([offline()]).send, undefined, as('ann@example.com'))
    await box.add({ title: 'A' })
    expect(box.entries()).toMatchObject([{ account: 'ann@example.com' }])
  })

  it('flush skips another account’s entry and sends the rest', async () => {
    const store = memoryStore()
    await outbox(store, server([offline()]).send, undefined, as('ann@example.com')).add({ title: 'Ann’s' })
    const bobs = server()
    const box = outbox(store, bobs.send, undefined, as('bob@example.com'))
    await box.load()

    await box.add({ title: 'Bob’s' })

    expect(bobs.calls.map((c) => c.title)).toEqual(['Bob’s'])
    expect(box.entries()).toMatchObject([{ account: 'ann@example.com', state: 'waiting' }])
  })

  it('sends an entry when either account is not known', async () => {
    const store = memoryStore()
    await outbox(store, server([offline()]).send, undefined, as('ann@example.com')).add({ title: 'Ann’s' })
    const s = server()
    const box = outbox(store, s.send)
    await box.load()

    await box.flush()

    expect(s.calls.map((c) => c.title)).toEqual(['Ann’s'])
  })

  it('a 401 leaves the entry waiting', async () => {
    const box = outbox(memoryStore(), server([new UnauthorizedError()]).send, undefined, as('ann@example.com'))
    await box.add({ title: 'A' })
    expect(box.entries()).toMatchObject([{ state: 'waiting', problem: null }])
  })

  it('claim stamps only entries without an account', async () => {
    const store = memoryStore()
    let who: string | null = null
    const box = outbox(store, server([offline(), offline()]).send, undefined, () => who)
    await box.add({ title: 'before anyone signed in' })
    who = 'ann@example.com'
    await box.add({ title: 'Ann’s' })

    await box.claim('bob@example.com')

    expect(box.entries().map((e) => e.account)).toEqual(['bob@example.com', 'ann@example.com'])
  })

  it('loads entries stored before accounts as belonging to none', async () => {
    const store = memoryStore()
    store.data.set('tasktracker.outbox', JSON.stringify([{ key: 'k', task: { title: 'old' }, queuedAt: '', attempts: 0, state: 'waiting', problem: null }]))
    const box = outbox(store)
    await box.load()
    expect(box.entries()).toMatchObject([{ key: 'k', account: null }])
  })
})

describe('outbox', () => {
  it('add online sends once and leaves the outbox empty', async () => {
    const s = server()
    const box = outbox(memoryStore(), s.send)
    const result = await box.add({ title: 'A' })
    expect(result.sent?.title).toBe('A')
    expect(s.calls).toEqual([{ title: 'A', key: 'key-1' }])
    expect(box.entries()).toEqual([])
  })

  it('add with a network error keeps the entry and returns sent null', async () => {
    const box = outbox(memoryStore(), server([offline()]).send)
    const result = await box.add({ title: 'A' })
    expect(result.sent).toBeNull()
    expect(box.entries()).toMatchObject([{ key: 'key-1', task: { title: 'A' }, state: 'waiting', attempts: 1 }])
  })

  it('a 5xx keeps the entry', async () => {
    const box = outbox(memoryStore(), server([new ApiError(502, 'Bad gateway')]).send)
    await box.add({ title: 'A' })
    expect(box.entries()).toMatchObject([{ state: 'waiting' }])
  })

  it('flush sends oldest first', async () => {
    const s = server([offline(), offline(), offline()])
    const box = outbox(memoryStore(), s.send)
    await box.add({ title: 'A' })
    await box.add({ title: 'B' })
    await box.add({ title: 'C' })
    s.calls.length = 0
    await box.flush()
    expect(s.calls.map((c) => c.title)).toEqual(['A', 'B', 'C'])
    expect(box.entries()).toEqual([])
  })

  it('flush resends with the same key after a timeout', async () => {
    const s = server([offline()])
    const box = outbox(memoryStore(), s.send)
    await box.add({ title: 'A' })
    await box.flush()
    expect(s.calls).toEqual([
      { title: 'A', key: 'key-1' },
      { title: 'A', key: 'key-1' },
    ])
    expect(box.entries()).toEqual([])
  })

  it('a 400 parks the entry and the next one is still sent', async () => {
    const s = server([offline(), offline(), new ApiError(400, 'Invalid', 'Group 7 does not exist.')])
    const box = outbox(memoryStore(), s.send)
    await box.add({ title: 'A' })
    await box.add({ title: 'B' })
    await box.flush()
    expect(box.entries()).toMatchObject([{ task: { title: 'A' }, state: 'needs-look', problem: 'Group 7 does not exist.' }])
    expect(s.calls.at(-1)?.title).toBe('B')
  })

  it('a parked entry is not sent again by flush', async () => {
    const s = server([new ApiError(400, 'Invalid', 'Bad')])
    const box = outbox(memoryStore(), s.send)
    await box.add({ title: 'A' })
    await box.flush()
    expect(s.calls).toHaveLength(1)
  })

  it('only one flush runs at a time', async () => {
    const s = server([offline(), offline()])
    const box = outbox(memoryStore(), s.send)
    await box.add({ title: 'A' })
    await box.add({ title: 'B' })
    s.calls.length = 0
    await Promise.all([box.flush(), box.flush()])
    expect(s.calls.map((c) => c.title)).toEqual(['A', 'B'])
  })

  it('a flush stops at the first entry the server still cannot take', async () => {
    const s = server([offline(), offline(), offline()])
    const box = outbox(memoryStore(), s.send)
    await box.add({ title: 'A' })
    await box.add({ title: 'B' })
    s.calls.length = 0
    await box.flush()
    expect(s.calls.map((c) => c.title)).toEqual(['A'])
    expect(box.entries()).toHaveLength(2)
  })

  it('entries survive a reload', async () => {
    const store = memoryStore()
    await outbox(store, server([offline()]).send).add({ title: 'A' })
    const again = outbox(store)
    await again.load()
    expect(again.entries()).toMatchObject([{ key: 'key-1', task: { title: 'A' }, queuedAt: '2026-12-10T14:32:00.000Z' }])
  })

  it('resend puts a needs-look entry back to waiting with the fix', async () => {
    const box = outbox(memoryStore(), server([new ApiError(400, 'Invalid', 'Bad'), offline()]).send)
    await box.add({ title: 'A' })
    const result = await box.resend('key-1', { title: 'A fixed' })
    expect(result.sent).toBeNull()
    expect(box.entries()).toMatchObject([{ key: 'key-1', task: { title: 'A fixed' }, state: 'waiting', problem: null }])
  })

  it('resend leaves a waiting entry as it is: its key may already be on the server with the old task', async () => {
    const s = server([offline(), offline()])
    const box = outbox(memoryStore(), s.send)
    await box.add({ title: 'A' })
    await box.resend('key-1', { title: 'A changed' })
    expect(box.entries()).toMatchObject([{ key: 'key-1', task: { title: 'A' }, state: 'waiting' }])
  })

  it('resend sends the fixed entry even while another flush is running', async () => {
    const g = gated('slow')
    let refuse = true
    const send = async (task: NewTask, key: string) => {
      if (task.title === 'B' && refuse) {
        refuse = false
        throw new ApiError(400, 'Invalid', 'Bad')
      }
      return g.send(task)
    }
    const box = outbox(memoryStore(), send)
    await box.add({ title: 'B' }) // parked
    void box.add({ title: 'slow' }) // a flush that is still sending
    await tick()
    const resent = box.resend('key-1', { title: 'B fixed' })
    g.release()
    expect((await resent).sent?.title).toBe('B fixed')
    expect(box.entries()).toEqual([])
  })

  it('an entry removed while an earlier one is being sent is not sent', async () => {
    const g = gated('A')
    let first = true
    const send = async (task: NewTask, key: string) => {
      if (first) {
        first = false
        throw offline()
      }
      return g.send(task)
    }
    const box = outbox(memoryStore(), send)
    await box.add({ title: 'A' }) // out of reach: waits
    void box.add({ title: 'B' }) // this flush sends A (held), then B
    await tick()
    await box.remove('key-2')
    g.release()
    await box.flush()
    expect(g.calls).toEqual(['A'])
  })

  it('add answers "still waiting" after waitMs when the server does not answer, and keeps the entry', async () => {
    const box = outbox(memoryStore(), () => new Promise<Task>(() => {}), 20)
    const result = await box.add({ title: 'A' })
    expect(result.sent).toBeNull()
    expect(box.entries()).toMatchObject([{ key: 'key-1', task: { title: 'A' }, state: 'waiting' }])
  })

  it('remove forgets an entry', async () => {
    const box = outbox(memoryStore(), server([offline()]).send)
    await box.add({ title: 'A' })
    await box.remove('key-1')
    expect(box.entries()).toEqual([])
  })

  it('tells listeners when the entries change', async () => {
    const box = outbox(memoryStore(), server([offline()]).send)
    const seen: number[] = []
    box.subscribe((entries) => seen.push(entries.length))
    await box.add({ title: 'A' })
    expect(seen.at(-1)).toBe(1)
  })
})

describe('outbox in Dutch', () => {
  it('words a refusal that came without a reason', async () => {
    const [box, client] = await loadIn('nl', () => Promise.all([import('./outbox'), import('../api/client')]))
    const made = box.createOutbox({
      store: memoryStore(),
      send: server([new client.ChangedElsewhereError(undefined, 409)]).send,
      now: () => new Date('2026-12-10T14:32:00Z'),
      newKey: () => 'key-1',
      account: () => null,
    })

    await made.add({ title: 'Huur' })

    expect(made.entries()).toMatchObject([{ state: 'needs-look', problem: 'De server heeft de taak geweigerd.' }])
  })
})
