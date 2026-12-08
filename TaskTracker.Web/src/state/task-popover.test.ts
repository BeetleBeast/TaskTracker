import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { createApi } from '../api/client'
import type { Group, Task } from '../api/types'
import { data } from './data.svelte'
import { map, retidy } from './map.svelte'
import { popover } from './popover.svelte'
import { session } from './session.svelte'
import { statusNotice } from './status-changes.svelte'
import { closeTask, discardTask, editor, editTask, openTask, refreshTask, saveTask, startEditing } from './task-popover.svelte'

const task = (id: number, more: Partial<Task> = {}) =>
  ({ id, title: `t${id}`, description: null, status: 'ToDo', dueDate: null, priority: null, tags: [], groupIds: [1],
     milestoneId: null, waitingOn: null, followUpDate: null, version: `V${id}`, ...more }) as Task

const json = (body: unknown, status = 200) =>
  new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } })

type Call = { method: string; path: string; ifMatch: string | null; body: unknown }

/** Serves the tasks in `store`; `write` can refuse a change. */
function server(store: Record<number, Task>, write?: (call: Call) => Response | undefined) {
  const calls: Call[] = []
  const stub = async (req: Request) => {
    const path = new URL(req.url).pathname
    const text = await req.clone().text()
    const call = { method: req.method, path, ifMatch: req.headers.get('If-Match'), body: text ? JSON.parse(text) : undefined }
    calls.push(call)
    const id = Number(path.split('/')[3])
    await new Promise((resolve) => setTimeout(resolve, id === 1 && req.method === 'GET' ? 5 : 1))
    // The list, which the map is laid out from.
    if (path === '/api/Tasks') return json({ items: [], total: 0 })
    if (req.method === 'GET') return json(store[id])
    return write?.(call) ?? json({ ...store[id], ...(call.body as object), version: 's1' })
  }
  return { client: createApi(stub as unknown as typeof fetch, 'http://localhost'), calls }
}

const writes = (calls: Call[]) => calls.filter((c) => c.method !== 'GET').map((c) => `${c.method} ${c.path} ${c.ifMatch}`)

beforeEach(() => {
  session.needsLogin = false
  popover.open = null
  vi.spyOn(console, 'error').mockImplementation(() => {})
})
afterEach(async () => {
  // Drop whatever draft the test left.
  editor.task = null
  editor.form = null
  editor.saving = false
  vi.restoreAllMocks()
})

describe('openTask', () => {
  it('reads the task fresh and fills the form', async () => {
    const { client } = server({ 2: task(2) })
    await openTask(2, null, client)
    expect(popover.open).toBe('view')
    expect(editor.task?.id).toBe(2)
    expect(editor.form?.title).toBe('t2')
    expect(editor.loading).toBe(false)
  })

  it('ignores a slower answer for a task opened earlier', async () => {
    const { client } = server({ 1: task(1), 2: task(2) })
    const slow = openTask(1, null, client)
    await openTask(2, null, client)
    await slow
    expect(editor.task?.id).toBe(2)
  })

  it('brings back what was typed before closing, on the newer task', async () => {
    const store: Record<number, Task> = { 3: task(3) }
    const { client } = server(store)
    await openTask(3, null, client)
    editor.form!.title = 'Typed'
    closeTask()
    expect(popover.open).toBeNull()

    store[3] = task(3, { priority: 7, version: 'V9' })
    await openTask(3, null, client)

    expect(editor.form).toMatchObject({ title: 'Typed', priority: '7' })
  })
})

describe('openTask from a card', () => {
  it('shows the card copy at once, then the fresh one under what was typed meanwhile', async () => {
    const { client } = server({ 1: task(1, { priority: 9, version: 'V9' }) })
    const opening = openTask(1, null, client, task(1))
    expect(editor.loading).toBe(false)
    expect(editor.task?.version).toBe('V1')
    editor.form!.title = 'Typed at once'
    await opening
    expect(editor.task?.version).toBe('V9')
    expect(editor.form).toMatchObject({ title: 'Typed at once', priority: '9' })
  })
})

describe('viewing and editing', () => {
  it('opens the edit window directly when asked to edit', async () => {
    const { client } = server({ 30: task(30) })
    await editTask(30, null, client)
    expect(popover.open).toBe('edit')
    expect(editor.task?.id).toBe(30)
  })

  it('goes from the view to the edit window with the same task and opener', async () => {
    const { client, calls } = server({ 31: task(31) })
    const opener = { focus: () => {} } as HTMLElement
    await openTask(31, opener, client)
    startEditing()
    expect(popover.open).toBe('edit')
    expect(popover.opener).toBe(opener)
    expect(editor.task?.id).toBe(31)
    expect(calls).toHaveLength(1)
  })

  it('does not turn anything else into an edit window', () => {
    startEditing()
    expect(popover.open).toBeNull()
  })

  it('keeps what was typed through a look at the view', async () => {
    const { client } = server({ 32: task(32) })
    await editTask(32, null, client)
    editor.form!.title = 'Half typed'
    closeTask()
    await openTask(32, null, client)
    expect(editor.task?.title).toBe('t32')
    closeTask()
    await editTask(32, null, client)
    expect(editor.form?.title).toBe('Half typed')
  })

  it('takes a newer copy on refresh, keeping what was typed', async () => {
    const store: Record<number, Task> = { 33: task(33) }
    const { client } = server(store)
    await openTask(33, null, client)
    editor.form!.title = 'Typed'
    store[33] = task(33, { priority: 4, version: 'V99' })
    await refreshTask(client)
    expect(editor.task?.version).toBe('V99')
    expect(editor.form?.priority).toBe('4')
    expect(editor.form?.title).toBe('Typed')
  })

  it('asks for nothing on refresh with no task open', async () => {
    const { client, calls } = server({})
    closeTask()
    await refreshTask(client)
    expect(calls).toHaveLength(0)
  })
})

describe('discardTask', () => {
  it('closes and forgets what was typed', async () => {
    const { client } = server({ 20: task(20) })
    await editTask(20, null, client)
    editor.form!.title = 'Never mind'
    discardTask()
    expect(popover.open).toBeNull()
    await editTask(20, null, client)
    expect(editor.form?.title).toBe('t20')
  })
})

describe('saveTask', () => {
  it('sends nothing when nothing changed, and closes', async () => {
    const { client, calls } = server({ 4: task(4) })
    await editTask(4, null, client)
    await saveTask(client)
    expect(writes(calls)).toEqual([])
    expect(popover.open).toBeNull()
  })

  it('sends only the changes, closes and has the views reload', async () => {
    const { client, calls } = server({ 5: task(5) })
    await editTask(5, null, client)
    editor.form!.title = 'New'
    const revision = data.revision

    const saved = await saveTask(client)

    expect(writes(calls)).toEqual(['PATCH /api/Tasks/5 "V5"'])
    expect(calls.at(-1)!.body).toEqual({ title: 'New' })
    expect(saved?.title).toBe('New')
    expect(popover.open).toBeNull()
    expect(data.revision).toBe(revision + 1)
  })

  it('keeps what was typed and says so when the task changed elsewhere', async () => {
    const store: Record<number, Task> = { 6: task(6) }
    const { client } = server(store, () => {
      store[6] = task(6, { priority: 2, version: 'V9' })
      return json({ title: 'Stale' }, 412)
    })
    await editTask(6, null, client)
    editor.form!.title = 'Mine'

    expect(await saveTask(client)).toBeNull()

    expect(editor.changedElsewhere).toBe(true)
    expect(editor.task?.version).toBe('V9')
    expect(editor.form).toMatchObject({ title: 'Mine', priority: '2' })
    expect(popover.open).toBe('edit')
  })

  it('shows the reason when the API refuses a change by rule', async () => {
    const { client } = server({ 7: task(7) }, () => json({ title: 'Task is blocked', detail: 'Blocked by 9.' }, 409))
    await editTask(7, null, client)
    editor.form!.status = 'InProgress'
    await saveTask(client)
    expect(editor.problems).toEqual(['Blocked by 9.'])
    expect(editor.changedElsewhere).toBe(false)
  })

  it('keeps the form on a 401', async () => {
    const { client } = server({ 8: task(8) }, () => json({}, 401))
    await editTask(8, null, client)
    editor.form!.title = 'Kept'
    await saveTask(client)
    expect(session.needsLogin).toBe(true)
    expect(editor.form?.title).toBe('Kept')
    expect(popover.open).toBe('edit')
  })

  it('changes only groups and milestone of a Done task, never by patch', async () => {
    const { client, calls } = server({ 9: task(9, { status: 'Done' }) })
    await editTask(9, null, client)
    Object.assign(editor.form!, { title: 'ignored', groupIds: [2], milestoneId: 3 })
    await saveTask(client)
    expect(writes(calls)).toEqual(['PUT /api/Tasks/9/groups "V9"', 'PUT /api/Tasks/9/milestone "s1"'])
  })

  it('changes the assignee and blockers of a Done task through their own requests', async () => {
    const { client, calls } = server({ 12: task(12, { status: 'Done', assignee: null, blockedBy: [] }) })
    await editTask(12, null, client)
    Object.assign(editor.form!, { assignee: ' Sam ', blockedBy: [4] })
    await saveTask(client)
    expect(writes(calls)).toEqual(['PUT /api/Tasks/12/assignee "V12"', 'PUT /api/Tasks/12/blocked-by "s1"'])
    expect(calls.filter((c) => c.method === 'PUT').map((c) => c.body)).toEqual([{ assignee: 'Sam' }, { blockedBy: [4] }])
    expect(popover.open).toBeNull()
  })

  it('saves once however often it is asked', async () => {
    const { client, calls } = server({ 10: task(10) })
    await editTask(10, null, client)
    editor.form!.title = 'x'
    await Promise.all([saveTask(client), saveTask(client)])
    expect(writes(calls)).toHaveLength(1)
  })

  it('does not send an invalid form', async () => {
    const { client, calls } = server({ 11: task(11) })
    await editTask(11, null, client)
    editor.form!.title = ' '
    await saveTask(client)
    expect(writes(calls)).toEqual([])
    expect(editor.problems).toHaveLength(1)
  })
})

describe('the map layout after a save', () => {
  const group = (id: number) => ({ id, name: `g${id}`, parentId: null, taskCount: 1, archived: false }) as Group

  /** Opens task `id` with the map laid out, and gives that layout. */
  async function opened(id: number, more: Partial<Task> = {}) {
    data.groups = [group(1), group(2)]
    data.archivedGroups = []
    const { client } = server({ [id]: task(id, more) })
    await retidy(client)
    await editTask(id, null, client)
    return { client, before: map.rects }
  }

  it.each(['ToDo', 'Done'] as const)('is worked out again when the groups of a %s task change', async (status) => {
    const { client, before } = await opened(40, { status })
    editor.form!.groupIds = [2]

    await saveTask(client)

    await vi.waitFor(() => expect(map.rects).not.toBe(before))
  })

  it('stays as it is when the groups do not change', async () => {
    const { client, before } = await opened(41)
    editor.form!.title = 'New'

    await saveTask(client)
    await new Promise((resolve) => setTimeout(resolve, 20))

    expect(map.rects).toBe(before)
  })
})

describe('saving before a move button', () => {
  it('leaves the status to the button, whatever the dropdown says', async () => {
    const { client, calls } = server({ 30: task(30) })
    await editTask(30, null, client)
    Object.assign(editor.form!, { status: 'Cancelled', title: 'Edited' })
    await saveTask(client, { keepStatus: true })
    expect(calls.at(-1)!.body).toEqual({ title: 'Edited' })
  })
})

describe('a Done task with other typing', () => {
  it('says what was not saved, and keeps it', async () => {
    const { client, calls } = server({ 31: task(31, { status: 'Done' }) })
    await editTask(31, null, client)
    Object.assign(editor.form!, { title: 'Typed before it was done', groupIds: [2] })

    await saveTask(client)

    expect(writes(calls)).toEqual(['PUT /api/Tasks/31/groups "V31"'])
    expect(popover.open).toBe('edit')
    expect(editor.problems).toEqual(['Only groups, milestone, assignee and blockers were saved: reopen the task to save the rest.'])
    expect(editor.form?.title).toBe('Typed before it was done')
  })
})

describe('a save that fails after the popover was closed', () => {
  it('is said where it will be seen', async () => {
    const { client } = server({ 32: task(32) }, () => json({ title: 'No' }, 500))
    await editTask(32, null, client)
    editor.form!.title = 'New'
    const saving = saveTask(client)
    closeTask()
    await saving
    expect(statusNotice.message).toBe('“t32” was not saved. What you typed is kept: open it again.')
  })
})

describe('a save the API rejects', () => {
  it('says why', async () => {
    const errors = { ScheduledDate: ['ScheduledDate must be on or before DueDate.'] }
    const { client } = server({ 40: task(40) }, () => json({ title: 'One or more validation errors occurred.', errors }, 400))
    await editTask(40, null, client)
    editor.form!.dueDate = '2026-12-01'

    await saveTask(client)

    expect(editor.problems).toEqual(['Could not save the task. ScheduledDate must be on or before DueDate.'])
    expect(popover.open).toBe('edit')
  })
})
