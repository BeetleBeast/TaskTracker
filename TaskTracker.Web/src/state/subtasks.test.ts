import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { createApi } from '../api/client'
import type { Task } from '../api/types'
import { data } from './data.svelte'
import { session } from './session.svelte'
import { statusNotice } from './status-changes.svelte'
import { addSubtask, loadSubtasks, newTitles, setSubtaskDone, subtasks } from './subtasks.svelte'

const task = (id: number, more: Partial<Task> = {}) =>
  ({ id, title: `t${id}`, status: 'ToDo', parentId: null, dueDate: null, version: `V${id}`, ...more }) as Task

const json = (body: unknown, status = 200) =>
  new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } })

type Call = { method: string; path: string; query: string; ifMatch: string | null; body: unknown }

/** Lists `children` by parent id and serves any task by id; `write` can refuse a change. */
function server(children: Record<number, Task[]> = {}, write?: (call: Call) => Response | undefined) {
  const calls: Call[] = []
  const stub = async (req: Request) => {
    const url = new URL(req.url)
    const text = await req.clone().text()
    const call = {
      method: req.method,
      path: url.pathname,
      query: url.search.slice(1),
      ifMatch: req.headers.get('If-Match'),
      body: text ? JSON.parse(text) : undefined,
    }
    calls.push(call)
    const parentId = Number(url.searchParams.get('parentId'))
    // The first parent's list is slow to arrive.
    await new Promise((resolve) => setTimeout(resolve, parentId === 1 ? 5 : 1))
    if (req.method !== 'GET') return write?.(call) ?? json(task(99, { status: 'Done' }))
    if (url.pathname !== '/api/Tasks') return json(task(Number(url.pathname.split('/')[3])))
    const items = children[parentId] ?? []
    return json({ items, total: items.length })
  }
  return { client: createApi(stub as unknown as typeof fetch, 'http://localhost'), calls }
}

beforeEach(async () => {
  session.needsLogin = false
  statusNotice.message = ''
  statusNotice.busy = false
  vi.spyOn(console, 'error').mockImplementation(() => {})
  // Forget the list of the test before.
  await loadSubtasks(task(500), server().client)
  for (const id of Object.keys(newTitles)) delete newTitles[Number(id)]
})
afterEach(() => vi.restoreAllMocks())

describe('loadSubtasks', () => {
  it('reads the direct subtasks in their own order', async () => {
    const { client, calls } = server({ 2: [task(3), task(4)] })
    await loadSubtasks(task(2), client)
    expect(calls.map((c) => c.query)).toEqual(['parentId=2&sort=Rank&limit=500'])
    expect(subtasks).toMatchObject({ of: 2, total: 2, parent: null, loadFailed: false })
    expect(subtasks.items.map((t) => t.id)).toEqual([3, 4])
  })

  it('reads the parent of a subtask, for the way back', async () => {
    const { client } = server()
    await loadSubtasks(task(5, { parentId: 2 }), client)
    expect(subtasks.parent?.title).toBe('t2')
  })

  it('ignores a slower answer for a task opened earlier', async () => {
    const { client } = server({ 1: [task(11)], 2: [task(22)] })
    const slow = loadSubtasks(task(1), client)
    await loadSubtasks(task(2), client)
    await slow
    expect(subtasks.items.map((t) => t.id)).toEqual([22])
  })

  it('says when the list could not be read', async () => {
    const stub = async () => json({}, 500)
    await loadSubtasks(task(6), createApi(stub as unknown as typeof fetch, 'http://localhost'))
    expect(subtasks.loadFailed).toBe(true)
  })
})

describe('addSubtask', () => {
  it('creates it under the task, clears the box and has the views reload', async () => {
    const { client, calls } = server()
    const revision = data.revision
    newTitles[1] = '  Order food '
    await addSubtask(1, client)
    expect(calls[0]).toMatchObject({ method: 'POST', path: '/api/Tasks', body: { title: 'Order food', parentId: 1 } })
    expect(newTitles[1]).toBeUndefined()
    expect(data.revision).toBeGreaterThan(revision)
  })

  it('sends nothing for a blank title', async () => {
    const { client, calls } = server()
    newTitles[1] = '   '
    await addSubtask(1, client)
    expect(calls).toEqual([])
  })

  it('sends once while the first send is on its way', async () => {
    const { client, calls } = server()
    newTitles[1] = 'Once'
    await Promise.all([addSubtask(1, client), addSubtask(1, client)])
    expect(calls).toHaveLength(1)
  })

  it('keeps the title and says why when it is refused', async () => {
    const { client } = server({}, () => json({ detail: "Task 1 is Done, so it can't take new open subtasks." }, 400))
    await loadSubtasks(task(1), client)
    newTitles[1] = 'Late'
    await addSubtask(1, client)
    expect(newTitles[1]).toBe('Late')
    expect(subtasks.addProblem).toContain('Could not add the subtask.')
    expect(subtasks.addProblem).toContain("can't take new open subtasks")
  })
})

describe('addSubtask, refused after another task was opened', () => {
  it('says it in the message, not under the other task', async () => {
    const { client } = server({}, () => json({ detail: 'No.' }, 400))
    await loadSubtasks(task(7), client)
    newTitles[7] = 'Late'
    const adding = addSubtask(7, client)
    await loadSubtasks(task(8), client)
    await adding
    expect(subtasks.addProblem).toBe('')
    expect(statusNotice.message).toContain('“Late” was not added')
    expect(newTitles[7]).toBe('Late')
  })
})

describe('setSubtaskDone', () => {
  it('completes with the version, and reopens', async () => {
    const { client, calls } = server()
    await setSubtaskDone(task(3), true, client)
    await setSubtaskDone(task(4, { status: 'Done' }), false, client)
    expect(calls.map((c) => `${c.method} ${c.path} ${c.ifMatch}`)).toEqual([
      'POST /api/Tasks/3/complete "V3"',
      'POST /api/Tasks/4/reopen "V4"',
    ])
  })

  it('says why a tick was refused and has the list read again', async () => {
    const { client } = server({}, () => json({ detail: 'It still has open subtasks.' }, 409))
    const revision = data.revision
    await setSubtaskDone(task(3), true, client)
    expect(statusNotice.message).toContain('It still has open subtasks.')
    expect(data.revision).toBeGreaterThan(revision)
  })
})
