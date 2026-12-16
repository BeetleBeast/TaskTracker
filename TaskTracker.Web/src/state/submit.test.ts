import { afterEach, beforeEach, describe, expect, it, vi, type MockInstance } from 'vitest'
import { createApi } from '../api/client'
import { data } from './data.svelte'
import { clearDraft, closePopover, drafts, openPopover, popover, submission } from './popover.svelte'
import { session } from './session.svelte'
import { sharing } from './sharing.svelte'
import { submitGroup, submitMilestone, submitTask } from './submit.svelte'

const json = (body: unknown, status = 200) =>
  new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } })

/** An api whose requests are recorded as "METHOD /path". */
function stubApi(respond: (method: string) => Response | Promise<Response>) {
  const calls: string[] = []
  const bodies: unknown[] = []
  const stub = async (req: Request) => {
    calls.push(`${req.method} ${new URL(req.url).pathname}`)
    if (req.method === 'POST') bodies.push(await req.json())
    return respond(req.method)
  }
  return { client: createApi(stub as unknown as typeof fetch, 'http://localhost'), calls, bodies }
}

const ok = (method: string) => (method === 'POST' ? json({ id: 1 }, 201) : json([]))

let logged: MockInstance

afterEach(() => vi.restoreAllMocks())

beforeEach(() => {
  logged = vi.spyOn(console, 'error').mockImplementation(() => {})
  vi.spyOn(console, 'warn').mockImplementation(() => {})
  for (const kind of ['task', 'group', 'milestone'] as const) {
    clearDraft(kind)
    submission[kind].busy = false
    submission[kind].problems = []
  }
  popover.open = null
  popover.opener = null
  data.groups = []
  data.milestones = []
  data.revision = 0
  data.loadError = ''
  session.accountsOn = false
  session.needsLogin = false
  Object.assign(sharing, { groupId: null, people: null, problem: '' })
})

describe('a failure that arrives after the popover was closed', () => {
  it('is shown once when the form is opened again', async () => {
    const { client } = stubApi(() => json({ title: 'No' }, 500))
    popover.open = 'task'
    drafts.task.title = 'Water plants'
    const sent = submitTask(client)
    closePopover()
    await sent

    openPopover('task', null)
    expect(submission.task.problems).toEqual(['Could not add the task.'])

    closePopover()
    openPopover('task', null)
    expect(submission.task.problems).toEqual([])
  })
})

describe('a refused add', () => {
  it('says why, in the words of the API', async () => {
    const detail = 'A group called "errands" already exists under the same parent.'
    const { client } = stubApi(() => json({ title: 'Group name already used', detail }, 409))
    popover.open = 'group'
    drafts.group.name = 'errands'
    await submitGroup(client)
    expect(submission.group.problems).toEqual([`Could not add the group. ${detail}`])
    expect(drafts.group.name).toBe('errands')
  })
})

describe('submitTask, after adding', () => {
  it('keeps the window open for the next one, in the same status', async () => {
    const { client } = stubApi(ok)
    popover.open = 'task'
    Object.assign(drafts.task, { title: 'First', status: 'Backlog', dueDate: '2026-12-09' })
    await submitTask(client, 'another')
    expect(popover.open).toBe('task')
    expect(drafts.task).toMatchObject({ title: '', status: 'Backlog', dueDate: '' })
  })
})

describe('submitTask', () => {
  it('sends nothing while the draft is invalid', async () => {
    const { client, calls } = stubApi(ok)
    popover.open = 'task'
    await submitTask(client)
    expect(calls).toEqual([])
    expect(submission.task.problems).toEqual(['Give the task a title.'])
    expect(popover.open).toBe('task')
  })

  it('creates the task, clears the draft, closes the popover and bumps', async () => {
    const { client, calls, bodies } = stubApi(ok)
    popover.open = 'task'
    drafts.task.title = ' Water plants '
    drafts.task.groupIds = [2]
    await submitTask(client)
    expect(calls).toEqual(['POST /api/Tasks'])
    expect(bodies).toEqual([{ title: 'Water plants', status: 'ToDo', groupIds: [2] }])
    expect(drafts.task.title).toBe('')
    // The next one starts in the same group.
    expect(drafts.task.groupIds).toEqual([2])
    expect(popover.open).toBeNull()
    expect(data.revision).toBe(1)
    expect(submission.task).toEqual({ busy: false, problems: [] })
  })

  it('keeps the draft and the popover on a 401, without an error', async () => {
    const { client } = stubApi(() => new Response(null, { status: 401 }))
    popover.open = 'task'
    drafts.task.title = 'Water plants'
    await submitTask(client)
    expect(session.needsLogin).toBe(true)
    expect(drafts.task.title).toBe('Water plants')
    expect(popover.open).toBe('task')
    expect(submission.task).toEqual({ busy: false, problems: [] })
    expect(data.revision).toBe(0)
    expect(logged).not.toHaveBeenCalled()
  })

  it('says it could not add the task on any other error and keeps the draft', async () => {
    const { client } = stubApi(() => json({ title: 'One or more validation errors occurred.' }, 400))
    popover.open = 'task'
    drafts.task.title = 'Water plants'
    await submitTask(client)
    expect(submission.task).toEqual({ busy: false, problems: ['Could not add the task.'] })
    expect(logged).toHaveBeenCalledWith('Could not add the task.', expect.any(Error))
    expect(drafts.task.title).toBe('Water plants')
    expect(popover.open).toBe('task')
    expect(data.revision).toBe(0)
  })

  it('ignores a second submit while the first is in flight', async () => {
    let answer!: () => void
    const held = new Promise<Response>((resolve) => (answer = () => resolve(json({ id: 1 }, 201))))
    const { client, calls } = stubApi(() => held)
    drafts.task.title = 'Water plants'
    const first = submitTask(client)
    expect(submission.task.busy).toBe(true)
    const second = submitTask(client)
    answer()
    await Promise.all([first, second])
    expect(calls).toHaveLength(1)
    expect(submission.task.busy).toBe(false)
  })

  it('leaves another popover open when the user has moved on', async () => {
    const { client } = stubApi(ok)
    drafts.task.title = 'Water plants'
    popover.open = 'group'
    await submitTask(client)
    expect(popover.open).toBe('group')
  })
})

describe('submitGroup', () => {
  it('sends nothing while the name is empty', async () => {
    const { client, calls } = stubApi(ok)
    await submitGroup(client)
    expect(calls).toEqual([])
    expect(submission.group.problems).toEqual(['Give the group a name.'])
  })

  it('creates the group, then reloads the reference data and bumps', async () => {
    const { client, calls } = stubApi(ok)
    popover.open = 'group'
    drafts.group.name = 'Home'
    await submitGroup(client)
    expect(calls[0]).toBe('POST /api/Groups')
    expect(calls.slice(1).sort()).toEqual(['GET /api/Groups', 'GET /api/Milestones'])
    expect(drafts.group.name).toBe('')
    expect(popover.open).toBeNull()
    expect(data.revision).toBe(1)
  })

  it('still counts as added when the reload fails', async () => {
    const { client } = stubApi((method) => (method === 'POST' ? json({ id: 1 }, 201) : json({}, 500)))
    popover.open = 'group'
    drafts.group.name = 'Home'
    await submitGroup(client)
    expect(submission.group).toEqual({ busy: false, problems: [] })
    expect(drafts.group.name).toBe('')
    expect(popover.open).toBeNull()
    expect(data.revision).toBe(1)
    expect(data.loadError).toBe('Could not load groups and milestones.')
  })

  it('says it could not add the group when the name is taken (409)', async () => {
    const { client } = stubApi(() => json({}, 409))
    drafts.group.name = 'Home'
    await submitGroup(client)
    expect(submission.group.problems).toEqual(['Could not add the group.'])
    expect(drafts.group.name).toBe('Home')
  })
})

describe('submitGroup with people', () => {
  /** An api for a new group 7; `bert` is nobody's username. */
  function peopleApi() {
    const calls: string[] = []
    const added: unknown[] = []
    const stub = async (req: Request) => {
      const path = new URL(req.url).pathname
      calls.push(`${req.method} ${path}`)
      if (req.method === 'POST') return json({ id: 7, name: 'Home' }, 201)
      if (req.method === 'PUT') {
        const body = (await req.json()) as { username: string }
        if (body.username === 'bert') return json({ errors: { Username: ['Nobody has the username bert.'] } }, 400)
        added.push(body)
        return json({ owner: { id: 'me' }, members: [] })
      }
      return path === '/api/Groups/7' ? json({ id: 7, name: 'Home', taskCount: 0, version: 'v' }) : json([])
    }
    return { client: createApi(stub as unknown as typeof fetch, 'http://localhost'), calls, added }
  }

  beforeEach(() => {
    session.accountsOn = true
    popover.open = 'group'
    drafts.group.name = 'Home'
  })

  it('creates the group, then adds everyone listed', async () => {
    const { client, calls, added } = peopleApi()
    drafts.group.members = [{ username: 'anna', coOwner: true }]
    expect(await submitGroup(client)).toBe(true)
    expect(calls.slice(0, 2)).toEqual(['POST /api/Groups', 'PUT /api/groups/7/members'])
    expect(added).toEqual([{ username: 'anna', coOwner: true }])
    expect(popover.open).toBeNull()
    expect(drafts.group.members).toEqual([])
  })

  it('also adds a name typed but not put on the list yet', async () => {
    const { client, added } = peopleApi()
    drafts.group.username = ' carol '
    await submitGroup(client)
    expect(added).toEqual([{ username: 'carol', coOwner: false }])
  })

  it('sends nobody when the group goes inside a shared project', async () => {
    const { client, calls } = peopleApi()
    data.groups = [{ id: 3, name: 'Holiday', shared: { role: 'owner' } }] as unknown as typeof data.groups
    drafts.group.parentId = 3
    drafts.group.members = [{ username: 'anna', coOwner: false }]
    await submitGroup(client)
    expect(calls.filter((c) => c.startsWith('PUT'))).toEqual([])
  })

  it('keeps the one group and opens it, saying who was not added', async () => {
    const { client, calls, added } = peopleApi()
    drafts.group.members = [
      { username: 'bert', coOwner: false },
      { username: 'anna', coOwner: false },
    ]
    expect(await submitGroup(client)).toBe(true)
    expect(added).toEqual([{ username: 'anna', coOwner: false }])
    expect(calls.filter((c) => c === 'POST /api/Groups')).toHaveLength(1)
    expect(popover.open).toBe('editGroup')
    expect(sharing.groupId).toBe(7)
    expect(sharing.problem).toBe('The group was added, but not bert: Nobody has the username bert.')
  })

  it('adds one group when pressed again while people are still being added', async () => {
    const { client, calls } = peopleApi()
    drafts.group.members = [{ username: 'anna', coOwner: false }]
    const first = submitGroup(client)
    expect(await submitGroup(client)).toBe(false)
    await first
    expect(calls.filter((c) => c === 'POST /api/Groups')).toHaveLength(1)
  })
})

describe('submitMilestone', () => {
  it('creates the milestone, then reloads the reference data and bumps', async () => {
    const { client, calls } = stubApi(ok)
    popover.open = 'milestone'
    drafts.milestone.name = 'v1.0'
    await submitMilestone(client)
    expect(calls[0]).toBe('POST /api/Milestones')
    expect(calls).toHaveLength(3)
    expect(drafts.milestone.name).toBe('')
    expect(popover.open).toBeNull()
    expect(data.revision).toBe(1)
  })

  it('says it could not add the milestone on an error', async () => {
    const { client } = stubApi(() => json({}, 500))
    drafts.milestone.name = 'v1.0'
    await submitMilestone(client)
    expect(submission.milestone.problems).toEqual(['Could not add the milestone.'])
  })
})

describe('a rejected add says why', () => {
  it('shows the API’s validation message', async () => {
    const errors = { DueDate: ['DueDate is not a date.'] }
    const { client } = stubApi(() => json({ title: 'One or more validation errors occurred.', errors }, 400))
    popover.open = 'task'
    drafts.task.title = 'Water plants'

    await submitTask(client)

    expect(submission.task.problems).toEqual(['Could not add the task. DueDate is not a date.'])
  })
})
