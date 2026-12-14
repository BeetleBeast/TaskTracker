// The last copy of what the phone app read from the server, with when it was read, so the Week and Progress screens
// can still show something with the server out of reach ("Offline · showing 14:32").

import type { KeyValue } from './storage'

export type SnapshotName = 'week' | 'progress' | 'groups'

export type Snapshots = {
  save<T>(name: SnapshotName, value: T, readAt: Date): Promise<void>
  load<T>(name: SnapshotName): Promise<{ value: T; readAt: Date } | null>
  /** Forgets every copy: they are one person's. */
  clear(): Promise<void>
}

const NAMES: SnapshotName[] = ['week', 'progress', 'groups']

const keyOf = (name: SnapshotName) => `tasktracker.snapshot.${name}`

export function createSnapshots(store: KeyValue): Snapshots {
  return {
    save: (name, value, readAt) => store.set(keyOf(name), JSON.stringify({ value, readAt: readAt.toISOString() })),
    clear: async () => {
      for (const name of NAMES) await store.set(keyOf(name), 'null')
    },
    async load<T>(name: SnapshotName) {
      try {
        const stored = JSON.parse((await store.get(keyOf(name))) ?? 'null') as { value: T; readAt: string } | null
        if (!stored || typeof stored.readAt !== 'string') return null
        return { value: stored.value, readAt: new Date(stored.readAt) }
      } catch {
        return null
      }
    },
  }
}
