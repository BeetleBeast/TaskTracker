import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { createApi } from '../api/client'
import type { Milestone, Task } from '../api/types'
import { data } from './data.svelte'
import { finishGate, gateCompletions, type Ask } from './finish-gate.svelte'
import { popover } from './popover.svelte'
import { moveTasks, statusNotice } from './status-changes.svelte'

const task = (id: number, more: Partial<Task> = {}) =>
  ({ id, title: `t${id}`, status: 'ToDo', version: `V${id}`, waitingOn: null, followUpDate: null, dueDate: null, milestoneId: 1, ...more }) as Task

const milestone = (over: Partial<Milestone> = {}) =>
  ({ id: 1, name: 'v1.0', status: 'Planned', groupId: null, targetDate: null, finishTaskId: 5, openBesideFinish: 2, progressOverride: null, ...over }) as Milestone

const json = (body: unknown, status = 200) =>
  new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } })

type Call = { method: string; path: string; search: string; body: unknown }

/** The milestone's open tasks for a list, and each completed task back as Done. */
function server(openOnMilestone: Task[]) {
  const calls: Call[] = []
  const stub = async (req: Request) => {
    const url = new URL(req.url)
    const text = await req.clone().text()
    calls.push({ method: req.method, path: url.pathname, search: url.search, body: text ? JSON.parse(text) : undefined })
    if (req.method === 'GET' && url.pathname === '/api/Tasks') return json({ items: openOnMilestone, total: openOnMilestone.length })
    if (req.method === 'GET' && url.pathname === '/api/Milestones') return json(data.milestones)
    const id = Number(url.pathname.split('/')[3])
    return json(task(id, { status: 'Done', version: `s${id}` }))
  }
  return { client: createApi(stub as unknown as typeof fetch, 'http://localhost'), calls }
}

beforeEach(() => {
  data.milestones = [milestone()]
  statusNotice.busy = false
  popover.open = null
  vi.spyOn(console, 'error').mockImplementation(() => {})
  vi.spyOn(console, 'warn').mockImplementation(() => {})
})
afterEach(() => vi.restoreAllMocks())

describe('gateCompletions', () => {
  it('does not ask when the selection holds every other open task of the milestone', async () => {
    const { client } = server([task(5), task(6), task(7)])
    const ask = vi.fn<Ask>()

    const gate = await gateCompletions([task(5), task(6), task(7)], client, ask)

    expect(ask).not.toHaveBeenCalled()
    expect(gate.send.map((t) => t.id)).toEqual([6, 7, 5])
  })

  it('leaves the finish task out when it is kept open', async () => {
    const { client } = server([task(5), task(6)])
    const ask = vi.fn<Ask>().mockResolvedValue(null)

    const gate = await gateCompletions([task(5), task(8, { milestoneId: null })], client, ask)

    expect(ask).toHaveBeenCalledWith(data.milestones[0], expect.objectContaining({ id: 5 }), [expect.objectContaining({ id: 6 })])
    expect(gate.send.map((t) => t.id)).toEqual([8])
  })

  it('names where the open tasks move when the answer is to finish', async () => {
    const { client } = server([task(5), task(6)])

    const gate = await gateCompletions([task(5)], client, async () => ({ moveTo: 9 }))

    expect(gate.moveTo.get(5)).toBe(9)
    expect(gate.send.map((t) => t.id)).toEqual([5])
  })

  it('sends finish tasks last', async () => {
    const { client } = server([])

    const gate = await gateCompletions([task(5), task(2, { milestoneId: null }), task(3, { milestoneId: null })], client, vi.fn<Ask>())

    expect(gate.send.map((t) => t.id)).toEqual([2, 3, 5])
  })

  it('leaves tasks that finish nothing alone, without asking the server', async () => {
    const { client, calls } = server([])

    const gate = await gateCompletions([task(2)], client, vi.fn<Ask>())

    expect(calls).toEqual([])
    expect(gate.send.map((t) => t.id)).toEqual([2])
  })
})

describe('moveTasks to Done with a finish task', () => {
  it('asks, then sends moveOpenTasksTo with the completion', async () => {
    const { client, calls } = server([task(5), task(6)])

    const moving = moveTasks([task(5)], 'Done', undefined, client)
    await vi.waitFor(() => expect(finishGate.asking).not.toBeNull())
    expect(popover.open).toBe('finishGate')
    finishGate.asking!.answer({ moveTo: 9 })
    await moving

    const complete = calls.find((c) => c.path.endsWith('/complete'))
    expect(complete?.body).toEqual({ moveOpenTasksTo: 9 })
    expect(statusNotice.message).toContain('Milestone “v1.0” is reached.')
  })

  it('keeps the task open and says so', async () => {
    const { client, calls } = server([task(5), task(6)])

    const moving = moveTasks([task(5)], 'Done', undefined, client)
    await vi.waitFor(() => expect(finishGate.asking).not.toBeNull())
    finishGate.asking!.answer(null)
    await moving

    expect(calls.some((c) => c.path.endsWith('/complete'))).toBe(false)
    expect(statusNotice.message).toBe('“t5” was kept open: its milestone still has open tasks.')
  })
})
