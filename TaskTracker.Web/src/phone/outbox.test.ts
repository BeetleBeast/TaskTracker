import { describe, expect, it } from 'vitest'
import type { NewTask, Task } from '../api/types'
import { ApiError } from '../api/unwrap'
import { createOutbox, type Outbox } from './outbox'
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

function outbox(store = memoryStore(), send = server().send): Outbox {
  let n = 0
  return createOutbox({ store, send, now: () => new Date('2026-12-10T14:32:00Z'), newKey: () => `key-${++n}` })
}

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

  it('update puts a needs-look entry back to waiting', async () => {
    const box = outbox(memoryStore(), server([new ApiError(400, 'Invalid', 'Bad'), offline()]).send)
    await box.add({ title: 'A' })
    await box.update('key-1', { title: 'A fixed' })
    expect(box.entries()).toMatchObject([{ key: 'key-1', task: { title: 'A fixed' }, state: 'waiting', problem: null }])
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
