import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { createApi } from '../api/client'
import type { Task } from '../api/types'
import { data } from './data.svelte'
import { popover } from './popover.svelte'
import { session } from './session.svelte'
import { statusNotice } from './status-changes.svelte'
import { subtasks } from './subtasks.svelte'
import { addTaskNote, deleteOpenTask, duplicateTask, duplicateOpenTask, extras, loadExtras, saveLinks } from './task-extras.svelte'
import { editor } from './task-popover.svelte'
import { formOf } from '../lib/task-edit'

const task = (id: number, more: Partial<Task> = {}) =>
  ({ id, title: `t${id}`, description: null, status: 'ToDo', dueDate: null, priority: null, tags: [], groupIds: [],
     parentId: null, milestoneId: null, waitingOn: null, followUpDate: null, links: [], version: `V${id}`, ...more }) as Task

const json = (body: unknown, status = 200) =>
  new Response(body === null ? null : JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } })

type Call = { method: string; path: string; ifMatch: string | null; body: unknown }

function server(answer: (call: Call) => Response | undefined = () => undefined) {
  const calls: Call[] = []
  const stub = async (req: Request) => {
    const url = new URL(req.url)
    const text = await req.clone().text()
    const call = { method: req.method, path: url.pathname, ifMatch: req.headers.get('If-Match'), body: text ? JSON.parse(text) : undefined }
    calls.push(call)
    await new Promise((resolve) => setTimeout(resolve, url.pathname.includes('/1/') ? 5 : 1))
    const given = answer(call)
    if (given) return given
    if (call.path.endsWith('/notes') && call.method === 'GET') return json({ items: [{ id: 1, body: 'old', kind: null, createdAt: '2026-12-01T10:00:00' }], total: 1 })
    if (call.path.endsWith('/notes')) return json({ id: 2, ...(call.body as object), createdAt: '2026-12-03T10:00:00' }, 201)
    if (call.path.endsWith('/completions')) return json({ items: [], total: 0 })
    if (call.method === 'DELETE') return new Response(null, { status: 204 })
    if (call.path.endsWith('/copy')) return json({ root: task(50), items: [task(50)], tasksCopied: 1 }, 201)
    if (call.method === 'GET') return json(task(Number(call.path.split('/')[3])))
    return json(task(Number(call.path.split('/')[3]), { ...(call.body as object), version: 'S1' }))
  }
  return { client: createApi(stub as unknown as typeof fetch, 'http://localhost'), calls }
}

const openOn = (t: Task) => {
  editor.task = t
  editor.form = formOf(t)
  popover.open = 'edit'
}

describe('duplicateTask', () => {
  it('copies beside the original and opens nothing', async () => {
    const { client, calls } = server()
    popover.open = null

    await duplicateTask(task(4, { parentId: null }), false, client)

    expect(calls.map((c) => `${c.method} ${c.path}`)).toEqual(['POST /api/Tasks/4/copy'])
    expect(calls[0].body).toEqual({ includeSubtasks: false })
    expect(popover.open).toBeNull()
    expect(statusNotice.message).toBe('Duplicated “t4” without its subtasks.')
  })
})

beforeEach(() => {
  session.needsLogin = false
  statusNotice.message = ''
  editor.problems = []
  vi.spyOn(console, 'error').mockImplementation(() => {})
})
afterEach(() => {
  editor.task = null
  editor.form = null
  popover.open = null
  vi.restoreAllMocks()
})

describe('loadExtras', () => {
  it('reads the notes and the history, and ignores a slower answer for another task', async () => {
    const { client } = server()
    const slow = loadExtras(1, client)
    await loadExtras(2, client)
    await slow
    expect(extras.of).toBe(2)
    expect(extras.notes.map((n) => n.body)).toEqual(['old'])
  })
})

describe('addTaskNote', () => {
  it('adds it with its kind and shows it', async () => {
    const { client, calls } = server()
    await loadExtras(3, client)
    expect(await addTaskNote(3, '  Decided on Friday ', 'Decision', client)).toBe(true)
    expect(calls.at(-1)).toMatchObject({ method: 'POST', path: '/api/tasks/3/notes', body: { body: 'Decided on Friday', kind: 'Decision' } })
    expect(extras.notes.map((n) => n.body)).toEqual(['old', 'Decided on Friday'])
  })

  it('sends nothing blank, and says why a note was refused', async () => {
    const { client, calls } = server((c) => (c.method === 'POST' ? json({ detail: 'Too long.' }, 400) : undefined))
    await loadExtras(3, client)
    const before = calls.length
    expect(await addTaskNote(3, '  ', null, client)).toBe(false)
    expect(calls.length).toBe(before)
    expect(await addTaskNote(3, 'x', null, client)).toBe(false)
    expect(extras.problem).toBe('Could not add the note. Too long.')
  })
})

describe('saveLinks', () => {
  it('saves at once with the version and keeps the typing on top of the newer task', async () => {
    const { client, calls } = server()
    openOn(task(4))
    editor.form!.title = 'Typed'
    await saveLinks([{ url: 'https://example.com', label: 'Spec' }], client)
    expect(calls[0]).toMatchObject({ method: 'PUT', path: '/api/Tasks/4/links', ifMatch: '"V4"' })
    expect(editor.task?.version).toBe('S1')
    expect(editor.form?.title).toBe('Typed')
  })
})

describe('deleteOpenTask', () => {
  it('deletes with the version, closes and says so', async () => {
    const { client, calls } = server()
    openOn(task(5))
    const revision = data.revision
    await deleteOpenTask(client)
    expect(calls[0]).toMatchObject({ method: 'DELETE', path: '/api/Tasks/5', ifMatch: '"V5"' })
    expect(popover.open).toBeNull()
    expect(statusNotice.message).toBe('Deleted “t5”.')
    expect(data.revision).toBeGreaterThan(revision)
  })

  it('stays open and says why when it is refused', async () => {
    const { client } = server(() => json({ detail: 'Task 6 still has subtasks.' }, 409))
    openOn(task(6))
    await deleteOpenTask(client)
    expect(popover.open).toBe('edit')
    expect(editor.problems).toEqual(['Could not delete the task. Task 6 still has subtasks.'])
  })
})

describe('duplicateOpenTask', () => {
  it('copies it and opens the copy', async () => {
    const { client, calls } = server()
    openOn(task(7))
    await duplicateOpenTask(true, client)
    expect(calls[0]).toMatchObject({ method: 'POST', path: '/api/Tasks/7/copy', body: {} })
    expect(editor.task?.id).toBe(50)
    expect(statusNotice.message).toBe('Duplicated “t7”.')
  })

  it('can leave the subtasks behind, and says so', async () => {
    const { client, calls } = server()
    openOn(task(7, { subtaskCount: 2 }))
    await duplicateOpenTask(false, client)
    expect(calls[0].body).toEqual({ includeSubtasks: false })
    expect(statusNotice.message).toBe('Duplicated “t7” without its subtasks.')
  })

  it('puts the copy of a subtask under the same parent', async () => {
    const { client, calls } = server()
    openOn(task(7, { parentId: 3 }))
    await duplicateOpenTask(true, client)
    expect(calls.find((c) => c.method === 'POST')?.body).toEqual({ parentId: 3 })
  })

  it('reads the parent when it is not at hand, and does not put the copy under a done one', async () => {
    const { client, calls } = server((call) => (call.path === '/api/Tasks/3' ? json(task(3, { status: 'Done' })) : undefined))
    openOn(task(7, { parentId: 3, status: 'Done' }))
    await duplicateOpenTask(true, client)
    expect(calls[0]).toMatchObject({ method: 'GET', path: '/api/Tasks/3' })
    expect(calls.find((c) => c.method === 'POST')?.body).toEqual({})
  })

  it('makes it a task of its own when the parent is done, which takes no open subtasks', async () => {
    const { client, calls } = server()
    openOn(task(7, { parentId: 3, status: 'Done' }))
    subtasks.of = 7
    subtasks.parent = task(3, { status: 'Done' })
    await duplicateOpenTask(true, client)
    expect(calls[0].body).toEqual({})
    subtasks.of = null
    subtasks.parent = null
  })
})
