import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createApi } from '../api/client'
import type { Task } from '../api/types'
import { filter, resetFilter } from './filter.svelte'
import { clearSearch, findTasks, pickResult, search } from './search.svelte'
import { session } from './session.svelte'

const json = (body: unknown, status = 200) =>
  new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } })

const found = (...ids: number[]) => json({ items: ids.map((id) => ({ id }) as Task), total: ids.length })

function stubApi(respond: (q: URLSearchParams) => Response | Promise<Response>) {
  const calls: URLSearchParams[] = []
  const stub = async (req: Request) => {
    const query = new URL(req.url).searchParams
    calls.push(query)
    return respond(query)
  }
  return { client: createApi(stub as unknown as typeof fetch, 'http://localhost'), calls }
}

const ids = () => search.results.map((t) => t.id)

beforeEach(() => {
  clearSearch()
  session.needsLogin = false
})

describe('findTasks', () => {
  it('asks for ten tasks with the text', async () => {
    const { client, calls } = stubApi(() => json({ items: [{ id: 4 }], total: 25 }))

    await findTasks('  web ', client)

    expect([...calls[0]]).toEqual([
      ['search', 'web'],
      ['limit', '10'],
    ])
    expect(ids()).toEqual([4])
    expect(search).toMatchObject({ text: 'web', total: 25, failed: false })
  })

  it('clears without a request for no text', async () => {
    const { client, calls } = stubApi(() => found(1))
    await findTasks('web', client)

    await findTasks('   ', client)

    expect(calls).toHaveLength(1)
    expect(search).toMatchObject({ text: '', total: 0 })
    expect(ids()).toEqual([])
  })

  it('drops an answer that a later search has overtaken', async () => {
    let answer!: (r: Response) => void
    const slow = stubApi(() => new Promise<Response>((resolve) => (answer = resolve)))
    const first = findTasks('we', slow.client)
    await vi.waitFor(() => expect(slow.calls).toHaveLength(1))

    await findTasks('web', stubApi(() => found(2)).client)
    answer(found(1))
    await first

    expect(search.text).toBe('web')
    expect(ids()).toEqual([2])
  })

  it('drops an answer that arrives after the search was cleared', async () => {
    const running = findTasks('web', stubApi(() => found(1)).client)
    clearSearch()
    await running
    expect(ids()).toEqual([])
  })

  it('says when it failed', async () => {
    vi.spyOn(console, 'error').mockImplementation(() => {})
    await findTasks('web', stubApi(() => json({}, 500)).client)
    expect(search).toMatchObject({ text: 'web', failed: true })
    vi.restoreAllMocks()
  })

  it('sends the user to sign in on a 401', async () => {
    await findTasks('web', stubApi(() => new Response(null, { status: 401 })).client)
    expect(session.needsLogin).toBe(true)
    expect(search.failed).toBe(false)
  })
})

describe('pickResult', () => {
  const result = (more: Partial<Task> = {}) => ({ id: 4, title: 'Web', status: 'ToDo', parentId: null, ...more }) as Task

  beforeEach(() => {
    resetFilter()
    search.picked = null
  })

  it('hands the task to the map and empties the box, so that the other tasks show again', () => {
    filter.search = 'web'
    filter.statuses = ['ToDo']
    pickResult(result())
    expect(search.picked?.id).toBe(4)
    expect(filter.search).toBe('')
    expect(filter.statuses).toEqual(['ToDo'])
  })

  it.each([{ status: 'Done' as const }, { parentId: 2 }])('keeps the text for a task the map cannot show (%o)', (more) => {
    filter.search = 'web'
    pickResult(result(more))
    expect(search.picked?.id).toBe(4)
    expect(filter.search).toBe('web')
  })
})
