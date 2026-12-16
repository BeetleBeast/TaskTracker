import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { createApi } from '../api/client'
import type { Task } from '../api/types'
import { data } from './data.svelte'
import { popover } from './popover.svelte'
import { clearSelection, selected, selectMany } from './selection.svelte'
import { session } from './session.svelte'
import { loadIn } from '../i18n/load-in'
import { askWait, deleteTasks, editTasks, moveTasks, planTasks, reorderTask, skipOccurrence, statusNotice, undoMove, waiting } from './status-changes.svelte'

const task = (id: number, status: string, more: Partial<Task> = {}) =>
  ({ id, title: `t${id}`, status, version: `V${id}`, waitingOn: null, followUpDate: null, dueDate: null, ...more }) as Task

const json = (body: unknown, status = 200) =>
  new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } })

type Call = { method: string; path: string; ifMatch: string | null; body: unknown }

/** Answers each write with the task in its new status and a new version. */
function server(answer?: (call: Call, id: number) => Response | undefined) {
  const calls: Call[] = []
  const flight = { now: 0, most: 0 }
  let saves = 0
  const stub = async (req: Request) => {
    const path = new URL(req.url).pathname
    const text = await req.clone().text()
    const call = { method: req.method, path, ifMatch: req.headers.get('If-Match'), body: text ? JSON.parse(text) : undefined }
    calls.push(call)
    flight.most = Math.max(flight.most, ++flight.now)
    await new Promise((resolve) => setTimeout(resolve, 1))
    flight.now--
    const id = Number(path.split('/')[3])
    const status = path.endsWith('/complete') ? 'Done' : path.endsWith('/reopen') ? 'ToDo' : (call.body as Task | undefined)?.status
    return answer?.(call, id) ?? json(task(id, status!, { version: `s${++saves}` }))
  }
  return { client: createApi(stub as unknown as typeof fetch, 'http://localhost'), calls, flight }
}

const short = (calls: Call[]) => calls.map((c) => `${c.method} ${c.path.replace('/api/Tasks/', '')} ${c.ifMatch}`)

beforeEach(async () => {
  statusNotice.message = ''
  statusNotice.undoable = false
  statusNotice.busy = false
  session.needsLogin = false
  popover.open = null
  clearSelection()
  vi.spyOn(console, 'error').mockImplementation(() => {})
  // Forget the undo of the test before.
  await moveTasks([], 'ToDo')
})
afterEach(() => vi.restoreAllMocks())

describe('editTasks', () => {
  const patched = () => server((call, id) => json(task(id, 'ToDo', { ...(call.body as object), version: `n${id}` })))

  it('changes the open tasks that differ, and says what was left', async () => {
    const { client, calls } = patched()
    const revision = data.revision

    await editTasks([task(1, 'ToDo', { priority: 3 }), task(2, 'ToDo', { priority: 9 }), task(3, 'Done')], 'priority', 9, client)

    expect(short(calls)).toEqual(['PATCH 1 "V1"'])
    expect(calls[0].body).toEqual({ priority: 9 })
    expect(statusNotice).toMatchObject({ busy: false, undoable: true })
    expect(statusNotice.message).toBe('Set “t1” to High 9. 1 finished task was left as it is.')
    expect(data.revision).toBe(revision + 1)
  })

  it('gives each task its own earlier value back on undo', async () => {
    const { client, calls } = patched()
    await editTasks([task(1, 'ToDo', { priority: 3 }), task(2, 'ToDo', { priority: null })], 'priority', 9, client)
    calls.length = 0

    await undoMove(client)

    expect(calls.map((c) => [c.path, c.body]).sort()).toEqual([
      ['/api/Tasks/1', { priority: 3 }],
      ['/api/Tasks/2', { priority: null }],
    ])
  })

  it('compares due dates by day, so the time alone is not a change', async () => {
    const { client, calls } = patched()
    await editTasks([task(1, 'ToDo', { dueDate: '2026-12-09T09:00:00' })], 'dueDate', '2026-12-09T23:59:00', client)
    expect(calls).toHaveLength(0)
  })

  it('gives a due day to each task with its own time, and the end of the day without one', async () => {
    const { client, calls } = patched()
    await editTasks(
      [task(1, 'ToDo', { dueDate: '2026-12-09T17:00:00' }), task(2, 'ToDo', { dueDate: '2026-12-09T23:59:00' }), task(3, 'ToDo')],
      'dueDate',
      '2026-12-12',
      client,
    )
    expect(calls.map((c) => [c.path, c.body]).sort()).toEqual([
      ['/api/Tasks/1', { dueDate: '2026-12-12T17:00:00' }],
      ['/api/Tasks/2', { dueDate: '2026-12-12T23:59:00' }],
      ['/api/Tasks/3', { dueDate: '2026-12-12T23:59:00' }],
    ])
  })

  it('says why a refused one was not changed', async () => {
    const { client } = server(() => json({ title: 'No', detail: 'Due is before scheduled.' }, 400))
    await editTasks([task(1, 'ToDo')], 'dueDate', '2026-12-09T23:59:00', client)
    expect(statusNotice.message).toContain('Due is before scheduled.')
    expect(statusNotice.undoable).toBe(false)
  })
})

describe('skipOccurrence', () => {
  const repeating = () => task(1, 'ToDo', { recurrence: 'FREQ=WEEKLY' })
  const after = (status: string, dueDate: string | null) =>
    json(task(1, status, { dueDate, recurrence: 'FREQ=WEEKLY', version: 's1' }))

  it('skips with the version, says when it is next due and has the views reload', async () => {
    const { client, calls } = server(() => after('ToDo', '2026-12-14T09:00:00'))
    const revision = data.revision

    await skipOccurrence(repeating(), client)

    expect(short(calls)).toEqual(['POST 1/skip "V1"'])
    const day = new Date('2026-12-14T09:00:00').toLocaleDateString('en-GB', { day: 'numeric', month: 'short' })
    expect(statusNotice).toMatchObject({ busy: false, undoable: false, message: `Skipped “t1”: next due ${day}.` })
    expect(data.revision).toBe(revision + 1)
  })

  it('says that the last time makes it Done', async () => {
    const { client } = server(() => after('Done', null))
    selectMany([1])

    await skipOccurrence(repeating(), client)

    expect(statusNotice.message).toBe('Skipped “t1”. That was its last time, so it is now Done.')
    expect(selected.has(1)).toBe(false)
  })

  it('says why it was refused, and has the views reload', async () => {
    const { client } = server(() => json({ title: 'Task cannot be skipped', detail: 'It has open subtasks.' }, 409))
    const revision = data.revision

    await skipOccurrence(repeating(), client)

    expect(statusNotice.message).toBe('Could not skip “t1”. It has open subtasks.')
    expect(statusNotice.busy).toBe(false)
    expect(data.revision).toBe(revision + 1)
  })

  it('sends the user to sign in on a 401', async () => {
    const { client } = server(() => json({}, 401))

    await skipOccurrence(repeating(), client)

    expect(session.needsLogin).toBe(true)
    expect(statusNotice).toMatchObject({ busy: false, message: '' })
  })

  it('ends the undo of the move before it', async () => {
    await moveTasks([task(2, 'ToDo')], 'InProgress', undefined, server().client)
    await skipOccurrence(repeating(), server(() => after('ToDo', null)).client)
    const { client, calls } = server()

    await undoMove(client)

    expect(calls).toEqual([])
  })
})

describe('moveTasks', () => {
  it('patches the status with the version, says so and has the views reload', async () => {
    const { client, calls } = server()
    const revision = data.revision

    await moveTasks([task(1, 'ToDo')], 'InProgress', undefined, client)

    expect(short(calls)).toEqual(['PATCH 1 "V1"'])
    expect(calls[0].body).toEqual({ status: 'InProgress' })
    expect(statusNotice).toMatchObject({ message: 'Moved “t1” to In progress.', undoable: true, busy: false })
    expect(data.revision).toBe(revision + 1)
  })

  it('sends the wait with a move to Waiting', async () => {
    const { client, calls } = server()
    await moveTasks([task(1, 'ToDo')], 'Waiting', { waitingOn: ' Sam ', followUpDate: '2026-12-05' }, client)
    expect(calls[0].body).toEqual({ status: 'Waiting', waitingOn: 'Sam', followUpDate: '2026-12-05T09:00:00' })
  })

  it('leaves out the tasks that may not move there, and says how many', async () => {
    const { client, calls } = server()
    await moveTasks([task(1, 'Backlog'), task(2, 'ToDo')], 'InReview', undefined, client)
    expect(short(calls)).toEqual(['PATCH 2 "V2"'])
    expect(statusNotice.message).toBe('Moved “t2” to In review. 1 cannot move there.')
  })

  it('completes through complete, and reopens through reopen', async () => {
    const { client, calls } = server()
    await moveTasks([task(1, 'InProgress')], 'Done', undefined, client)
    expect(statusNotice.message).toBe('Completed “t1”.')
    await moveTasks([task(2, 'Cancelled')], 'ToDo', undefined, client)
    expect(short(calls)).toEqual(['POST 1/complete "V1"', 'POST 2/reopen "V2"'])
  })

  it('does not call a repeating task done, nor offer to undo it', async () => {
    const { client } = server((_, id) => json(task(id, 'ToDo', { dueDate: '2026-12-12T09:00:00', version: 's1' })))
    await moveTasks([task(1, 'InProgress')], 'Done', undefined, client)
    expect(statusNotice.message).toMatch(/^“t1” repeats: next due /)
    expect(statusNotice.undoable).toBe(false)
  })

  it('shows why the API refused, and saves the others', async () => {
    const { client } = server((_, id) =>
      id === 1 ? json({ title: 'Task is blocked', detail: 'Blocked by task 9.' }, 409) : undefined,
    )
    await moveTasks([task(1, 'ToDo'), task(2, 'ToDo')], 'InProgress', undefined, client)
    expect(statusNotice.message).toBe('Moved “t2” to In progress. 1 was not changed: Blocked by task 9.')
  })

  it('moves at most 200 tasks, 4 at a time, and ignores a second action meanwhile', async () => {
    const { client, calls, flight } = server()
    const many = Array.from({ length: 205 }, (_, i) => task(i + 1, 'ToDo'))

    const first = moveTasks(many, 'InProgress', undefined, client)
    await moveTasks([task(900, 'ToDo')], 'Done', undefined, client)
    await first

    expect(calls).toHaveLength(200)
    expect(flight.most).toBe(4)
    expect(statusNotice.message).toBe(
      'Moved 200 tasks to In progress. 5 were left for another go. Another change was asked for while this one saved: do it again.',
    )
  })

  it('signs out on a 401 and keeps what saved undoable', async () => {
    const { client } = server((_, id) => (id === 2 ? json({}, 401) : undefined))
    await moveTasks([task(1, 'ToDo'), task(2, 'ToDo')], 'InProgress', undefined, client)
    expect(session.needsLogin).toBe(true)
    expect(statusNotice.undoable).toBe(true)
  })
})

describe('undoMove', () => {
  it('reopens a completed task and puts its earlier status and wait back, with the new versions', async () => {
    const { client, calls } = server()
    const was = task(1, 'Waiting', { waitingOn: 'Sam', followUpDate: '2026-12-05T14:00:00' })
    await moveTasks([was], 'Done', undefined, client)

    await undoMove(client)

    expect(short(calls)).toEqual(['POST 1/complete "V1"', 'POST 1/reopen "s1"', 'PATCH 1 "s2"'])
    expect(calls[2].body).toEqual({ status: 'Waiting', waitingOn: 'Sam', followUpDate: '2026-12-05T14:00:00' })
    expect(statusNotice).toMatchObject({ message: 'Undone.', undoable: false })
  })

  it('patches an ordinary move back, once', async () => {
    const { client, calls } = server()
    await moveTasks([task(1, 'Backlog')], 'InProgress', undefined, client)
    await undoMove(client)
    await undoMove(client)
    expect(short(calls)).toEqual(['PATCH 1 "V1"', 'PATCH 1 "s1"'])
    expect(calls[1].body).toEqual({ status: 'Backlog' })
  })
})

describe('askWait', () => {
  it('opens the waiting popover for the tasks', () => {
    askWait([task(1, 'ToDo')], null)
    expect(popover.open).toBe('waiting')
    expect(waiting.tasks.map((t) => t.id)).toEqual([1])
  })
})

describe('a refused change says why', () => {
  const invalid = () => json({ title: 'Invalid', errors: { Status: ['Not allowed here.'] } }, 400)

  it('gives the API’s message for a refused move', async () => {
    const { client } = server(invalid)
    await moveTasks([task(1, 'ToDo')], 'InProgress', undefined, client)
    expect(statusNotice.message).toBe('1 was not changed: Not allowed here.')
  })

  it('says in plain words that an undo found the task changed elsewhere, and has the views reload', async () => {
    const done = server()
    await moveTasks([task(1, 'ToDo')], 'InProgress', undefined, done.client)
    const stale = server(() => json({ detail: 'The If-Match header does not match.' }, 412))
    const revision = data.revision

    await undoMove(stale.client)

    expect(statusNotice.message).toBe('1 could not be put back: It was changed elsewhere.')
    expect(data.revision).toBe(revision + 1)
  })

  it('says when an undo reopened the task but could not move it back', async () => {
    const done = server()
    await moveTasks([task(1, 'InProgress')], 'Done', undefined, done.client)
    const half = server((call) => (call.method === 'PATCH' ? json({ detail: 'It is blocked.' }, 409) : undefined))

    await undoMove(half.client)

    expect(statusNotice.message).toBe(
      '1 could not be put back: It was reopened as To do, but not moved back to In progress. It is blocked.',
    )
  })
})

describe('selection after a move', () => {
  it('drops the tasks that are finished, which no card shows any more', async () => {
    const { client } = server()
    selectMany([1, 2])
    await moveTasks([task(1, 'ToDo')], 'Done', undefined, client)
    await moveTasks([task(2, 'ToDo')], 'InProgress', undefined, client)
    expect([...selected]).toEqual([2])
  })
})

describe('deleteTasks', () => {
  const gone = () => new Response(null, { status: 204 })
  const held = (detail: string) => json({ detail }, 409)
  const plain = (id: number, more: Partial<Task> = {}) => task(id, 'ToDo', { parentId: null, linkedTaskId: null, ...more })

  it('deletes one at a time with the version, subtasks first, deselects them and reloads', async () => {
    const { client, calls, flight } = server(gone)
    const revision = data.revision
    selectMany([1, 2, 3])

    await deleteTasks([plain(1), plain(2, { parentId: 1 })], client)

    expect(short(calls)).toEqual(['DELETE 2 "V2"', 'DELETE 1 "V1"'])
    expect(flight.most).toBe(1)
    expect([...selected]).toEqual([3])
    expect(statusNotice).toMatchObject({ message: 'Deleted 2 tasks.', undoable: false, busy: false })
    expect(data.revision).toBeGreaterThan(revision)
  })

  it('names the task when there is only one', async () => {
    const { client } = server(gone)
    await deleteTasks([plain(1)], client)
    expect(statusNotice.message).toBe('Deleted “t1”.')
  })

  it('keeps what the server refuses, says why and leaves it selected', async () => {
    const { client } = server((_, id) => (id === 1 ? held('Delete or move its subtasks first.') : gone()))
    selectMany([1, 2])

    await deleteTasks([plain(1), plain(2)], client)

    expect([...selected]).toEqual([1])
    expect(statusNotice.message).toBe('Deleted “t2”. 1 was kept: Delete or move its subtasks first.')
  })

  it('gives each reason once when tasks are kept for different ones', async () => {
    const { client } = server((_, id) => held(id === 3 ? 'Others link to it.' : 'It has subtasks.'))
    await deleteTasks([plain(1), plain(2), plain(3)], client)
    expect(statusNotice.message).toBe('3 were kept: It has subtasks. Others link to it.')
  })

  it('offers no undo for the move before it', async () => {
    const { client } = server((call) => (call.method === 'DELETE' ? gone() : undefined))
    await moveTasks([task(1, 'ToDo')], 'InProgress', undefined, client)
    await deleteTasks([plain(2)], client)
    expect(statusNotice.undoable).toBe(false)
    await undoMove(client)
    expect(statusNotice.message).toBe('Deleted “t2”.')
  })

  it('stops at a 401 and asks to sign in', async () => {
    const { client, calls } = server(() => json({}, 401))
    await deleteTasks([plain(1), plain(2)], client)
    expect(calls).toHaveLength(1)
    expect(session.needsLogin).toBe(true)
    expect(statusNotice.busy).toBe(false)
  })

  it('does nothing while another change is saving', async () => {
    const { client, calls } = server(gone)
    statusNotice.busy = true
    await deleteTasks([plain(1)], client)
    expect(calls).toEqual([])
  })
})

describe('reorderTask', () => {
  const placed = () => json(task(1, 'ToDo', { version: 'moved' }))

  it('asks for the place without a version, says so and has the views reload', async () => {
    const { client, calls } = server(placed)
    const revision = data.revision

    await reorderTask(task(1, 'ToDo'), { before: 2 }, client)

    expect(calls).toEqual([{ method: 'POST', path: '/api/Tasks/1/move', ifMatch: null, body: { before: 2 } }])
    expect(statusNotice).toMatchObject({ message: 'Reordered “t1”.', undoable: false, busy: false })
    expect(data.revision).toBeGreaterThan(revision)
  })

  it('says why when it is refused, and reloads', async () => {
    const { client } = server(() => json({ detail: 'Task 2 is not a sibling.' }, 400))
    const revision = data.revision
    await reorderTask(task(1, 'ToDo'), { after: 2 }, client)
    expect(statusNotice.message).toContain('Could not reorder “t1”.')
    expect(data.revision).toBeGreaterThan(revision)
  })

  it('does nothing while another change is saving', async () => {
    const { client, calls } = server(placed)
    statusNotice.busy = true
    await reorderTask(task(1, 'ToDo'), { before: 2 }, client)
    expect(calls).toEqual([])
  })
})

describe('planTasks', () => {
  // The words for a day depend on how far it is from today.
  beforeEach(() => void vi.useFakeTimers({ toFake: ['Date'], now: new Date(2026, 11, 8, 9, 20) }))
  afterEach(() => void vi.useRealTimers())

  const patched = (answer?: (call: Call, id: number) => Response | undefined) =>
    server((call, id) => answer?.(call, id) ?? json(task(id, 'ToDo', { ...(call.body as object), version: `n${id}` })))

  it('plans a task for a day by its scheduled date and says so', async () => {
    const { client, calls } = patched()
    await planTasks([task(1, 'ToDo', { dueDate: '2026-12-14T23:59:00' })], '2026-12-11', 'drop', client)
    expect(calls).toHaveLength(1)
    expect(calls[0].body).toEqual({ scheduledDate: '2026-12-11T00:00:00' })
    expect(statusNotice).toMatchObject({ busy: false, undoable: true })
    expect(statusNotice.message).toBe('Planned “t1” for Fri 11.')
  })

  it('says how many were planned, and leaves a finished task as it is', async () => {
    const { client, calls } = patched()
    await planTasks([task(1, 'ToDo'), task(2, 'ToDo'), task(3, 'Done')], '2026-12-11', 'menu', client)
    expect(calls).toHaveLength(2)
    expect(statusNotice.message).toBe('Planned 2 tasks for Fri 11. 1 finished task was left as it is.')
  })

  it('saves the others when one is refused, says why, and undoes only the saved ones', async () => {
    const { client, calls } = patched((_, id) => (id === 2 ? json({ title: 'No', detail: 'It is locked.' }, 409) : undefined))
    await planTasks([task(1, 'ToDo', { scheduledDate: '2026-12-09T00:00:00' }), task(2, 'ToDo')], '2026-12-11', 'drop', client)
    expect(statusNotice.message).toContain('Planned “t1” for Fri 11.')
    expect(statusNotice.message).toContain('1 was not changed: It is locked.')
    expect(statusNotice.undoable).toBe(true)

    calls.length = 0
    await undoMove(client)
    expect(calls.map((c) => [c.path, c.body])).toEqual([['/api/Tasks/1', { scheduledDate: '2026-12-09T00:00:00' }]])
  })

  it('gives a Waiting task its follow-up date, and takes that back on undo', async () => {
    const { client, calls } = patched()
    await planTasks([task(1, 'Waiting', { followUpDate: '2026-12-09T14:00:00' })], '2026-12-11', 'drop', client)
    expect(calls[0].body).toEqual({ followUpDate: '2026-12-11T14:00:00' })
    calls.length = 0
    await undoMove(client)
    expect(calls[0].body).toEqual({ followUpDate: '2026-12-09T14:00:00' })
  })

  it('removes the planned day', async () => {
    const { client, calls } = patched()
    await planTasks([task(1, 'ToDo', { scheduledDate: '2026-12-09T00:00:00' })], null, 'menu', client)
    expect(calls[0].body).toEqual({ scheduledDate: null })
    expect(statusNotice.message).toBe('Removed the planned day of “t1”.')
  })

  it('leaves a task with a due date on its day when dropped on No date, and says so', async () => {
    const { client, calls } = patched()
    await planTasks(
      [task(1, 'ToDo', { scheduledDate: '2026-12-09T00:00:00' }), task(2, 'ToDo', { scheduledDate: '2026-12-09T00:00:00', dueDate: '2026-12-11T23:59:00' }), task(3, 'ToDo', { scheduledDate: '2026-12-09T00:00:00', dueDate: '2026-12-12T23:59:00' })],
      null,
      'drop',
      client,
    )
    expect(calls.map((c) => c.path)).toEqual(['/api/Tasks/1'])
    expect(statusNotice.message).toBe('Removed the planned day of “t1”. 2 have a due date and stay on it.')
  })

  it('says so when nothing can be dropped on No date', async () => {
    const { client, calls } = patched()
    await planTasks([task(2, 'ToDo', { scheduledDate: '2026-12-09T00:00:00', dueDate: '2026-12-11T23:59:00' })], null, 'drop', client)
    expect(calls).toHaveLength(0)
    expect(statusNotice.message).toBe('1 has a due date and stays on it.')
    expect(statusNotice.undoable).toBe(false)
  })

  it('does nothing for a task already on the day', async () => {
    const { client, calls } = patched()
    await planTasks([task(1, 'ToDo', { scheduledDate: '2026-12-11T00:00:00' })], '2026-12-11', 'drop', client)
    expect(calls).toHaveLength(0)
  })
})

describe('in Dutch', () => {
  it('says what was refused, with the reason the server gave', async () => {
    const [changes, clients] = await loadIn('nl', () => Promise.all([import('./status-changes.svelte'), import('../api/client')]))
    const client = clients.createApi(async () => json({ title: 'Task cannot be skipped', detail: 'Reden van de server.' }, 409), 'http://localhost')

    await changes.skipOccurrence(task(1, 'ToDo', { title: 'Huur', recurrence: 'FREQ=WEEKLY' }), client)

    expect(changes.statusNotice.message).toBe('Kon “Huur” niet overslaan. Reden van de server.')
  })

  it('words a change made elsewhere itself', async () => {
    const [unwrap, clients] = await loadIn('nl', () => Promise.all([import('../api/unwrap'), import('../api/client')]))

    expect(unwrap.reasonOf(new clients.ChangedElsewhereError(undefined, 412))).toBe('Het is ergens anders gewijzigd.')
  })
})
