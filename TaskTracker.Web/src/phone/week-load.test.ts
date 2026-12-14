import { describe, expect, it } from 'vitest'
import { UnauthorizedError } from '../api/client'
import type { TaskQuery } from '../api/tasks'
import type { Task } from '../api/types'
import { arrangeWeek } from '../lib/week'
import type { OutboxEntry } from './outbox'
import { createSnapshots } from './snapshot'
import type { KeyValue } from './storage'
import { latestOnly, loadWeek, withOutbox } from './week-load'

function memoryStore(): KeyValue {
  const data = new Map<string, string>()
  return { get: async (k) => data.get(k) ?? null, set: async (k, v) => void data.set(k, v) }
}

// Thursday 10 December 2026, 09:00 local.
const now = new Date(2026, 11, 10, 9, 0)

const task = (id: number, extra: Partial<Task> = {}) => ({ id, title: `T${id}`, status: 'ToDo', ...extra }) as Task

const server = (tasks: Task[]) => ({
  list: async (q: TaskQuery) => (q.offset !== undefined ? { items: tasks.filter((t) => !t.scheduledDate && !t.dueDate), total: 0 } : { items: tasks.filter((t) => t.scheduledDate || t.dueDate), total: 0 }),
  count: async () => 0,
})

const down = {
  list: async (): Promise<{ items: Task[]; total: number }> => {
    throw new TypeError('Failed to fetch')
  },
  count: async (): Promise<number> => {
    throw new TypeError('Failed to fetch')
  },
}

describe('loadWeek', () => {
  it('fresh load arranges the week and saves a snapshot', async () => {
    const snapshots = createSnapshots(memoryStore())
    const result = await loadWeek({ ...server([task(1, { scheduledDate: '2026-12-11T00:00:00' })]), snapshots, now, offset: 0 })
    expect(result.readAt).toBeNull()
    expect(result.week.days[1].tasks.map((t) => t.id)).toEqual([1])
    expect((await snapshots.load('week'))?.value).toEqual(result.week)
  })

  it('does not show the kept copy when the sign-in has ended', async () => {
    const snapshots = createSnapshots(memoryStore())
    await snapshots.save('week', arrangeWeek([task(2, { scheduledDate: '2026-12-10T00:00:00' })], now, 0), now)
    const signedOut = {
      list: async (): Promise<{ items: Task[]; total: number }> => {
        throw new UnauthorizedError()
      },
      count: async () => 0,
    }
    await expect(loadWeek({ ...signedOut, snapshots, now, offset: 0 })).rejects.toBeInstanceOf(UnauthorizedError)
  })

  it('Week shows the snapshot when loading fails', async () => {
    const snapshots = createSnapshots(memoryStore())
    const earlier = new Date(2026, 11, 10, 8, 0)
    const week = arrangeWeek([task(2, { scheduledDate: '2026-12-10T00:00:00' })], now, 0)
    await snapshots.save('week', week, earlier)
    const result = await loadWeek({ ...down, snapshots, now, offset: 0 })
    expect(result.readAt).toEqual(earlier)
    expect(result.week.days[0].tasks.map((t) => t.id)).toEqual([2])
  })

  it('calls list with the query alone, like listTasks whose second parameter is the client', async () => {
    const snapshots = createSnapshots(memoryStore())
    const strict = {
      list: async (...args: unknown[]) => {
        if (args.length !== 1) throw new TypeError('t.GET is not a function')
        return { items: [], total: 0 }
      },
      count: async () => 0,
    }
    const result = await loadWeek({ ...strict, snapshots, now, offset: 0 })
    expect(result.readAt).toBeNull()
  })

  it('a week ahead is never saved', async () => {
    const snapshots = createSnapshots(memoryStore())
    await loadWeek({ ...server([]), snapshots, now, offset: 1 })
    expect(await snapshots.load('week')).toBeNull()
  })

  it('fails when there is neither the server nor a snapshot', async () => {
    await expect(loadWeek({ ...down, snapshots: createSnapshots(memoryStore()), now, offset: 0 })).rejects.toThrow()
  })
})

describe('withOutbox', () => {
  const entry = (key: string, task: OutboxEntry['task'], state: OutboxEntry['state'] = 'waiting'): OutboxEntry => ({
    key,
    task,
    queuedAt: '2026-12-10T08:00:00.000Z',
    attempts: 1,
    state,
    problem: null,
    account: null,
  })

  it('puts an entry on its day and an undated one under undated', () => {
    const week = arrangeWeek([], now, 0)
    const result = withOutbox(week, [entry('a', { title: 'Plumber', scheduledDate: '2026-12-12T00:00:00' }), entry('b', { title: 'Someday' })], now)
    expect(result.days[2].tasks.map((t) => t.title)).toEqual(['Plumber'])
    expect(result.undated.map((t) => t.title)).toEqual(['Someday'])
    expect(result.days[2].tasks[0].id).toBeLessThan(0)
  })

  it('puts a parked entry in too, so it is not forgotten', () => {
    const result = withOutbox(arrangeWeek([], now, 0), [entry('a', { title: 'Bad', scheduledDate: '2026-12-10T00:00:00' }, 'needs-look')], now)
    expect(result.days[0].tasks.map((t) => t.title)).toEqual(['Bad'])
  })

  it('leaves the week it was given alone', () => {
    const week = arrangeWeek([], now, 0)
    withOutbox(week, [entry('a', { title: 'X' })], now)
    expect(week.undated).toEqual([])
  })
})

describe('latestOnly', () => {
  it('drops an answer that arrives after a newer request started (a fast swipe through the weeks)', () => {
    const next = latestOnly()
    const first = next()
    const second = next()
    expect(first()).toBe(false)
    expect(second()).toBe(true)
  })
})
