import { describe, expect, it } from 'vitest'
import { createSnapshots } from './snapshot'
import type { KeyValue } from './storage'

function memoryStore(): KeyValue & { data: Map<string, string> } {
  const data = new Map<string, string>()
  return { data, get: async (k) => data.get(k) ?? null, set: async (k, v) => void data.set(k, v) }
}

describe('snapshots', () => {
  it('saved then loaded gives the value and its time', async () => {
    const snapshots = createSnapshots(memoryStore())
    const readAt = new Date('2026-12-10T14:32:00Z')
    await snapshots.save('week', { tasks: [1, 2] }, readAt)
    expect(await snapshots.load('week')).toEqual({ value: { tasks: [1, 2] }, readAt })
  })

  it('nothing saved gives null', async () => {
    expect(await createSnapshots(memoryStore()).load('progress')).toBeNull()
  })

  it('broken JSON gives null', async () => {
    const store = memoryStore()
    store.data.set('tasktracker.snapshot.groups', '{not json')
    expect(await createSnapshots(store).load('groups')).toBeNull()
  })

  it('clear removes every kept copy', async () => {
    const snapshots = createSnapshots(memoryStore())
    for (const name of ['week', 'progress', 'groups'] as const) await snapshots.save(name, name, new Date())

    await snapshots.clear()

    for (const name of ['week', 'progress', 'groups'] as const) expect(await snapshots.load(name)).toBeNull()
  })

  it('keeps each name apart', async () => {
    const snapshots = createSnapshots(memoryStore())
    await snapshots.save('week', 'w', new Date())
    expect(await snapshots.load('progress')).toBeNull()
  })
})
