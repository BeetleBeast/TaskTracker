// @vitest-environment svelte-client
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { Group, Task } from '../../api/types'
import type { Placed } from '../../lib/group-map/place-tasks'
import { data } from '../../state/data.svelte'
import { filter, resetFilter } from '../../state/filter.svelte'
import { map, type Found } from '../../state/map.svelte'
import { Seek } from './seek.svelte'

const task = (id: number, more: Partial<Task> = {}) =>
  ({ id, title: `t${id}`, status: 'ToDo', parentId: null, groupIds: [1], ...more }) as Task

const card: Placed = { id: 1, x: 100, y: 200, main: 1, echoes: [], region: 'a', rows: 1 as const, wants: 1 as const }
const found: Found = { state: 'found', card }

/** A seek whose answers the test gives, when it likes. */
function setup() {
  const answers: ((found: Found) => void)[] = []
  const host = {
    schedule: vi.fn(),
    flyTo: vi.fn<(card: Placed) => void>(),
    find: vi.fn((_task: Pick<Task, 'id'>) => new Promise<Found>((resolve) => answers.push(resolve))),
    cancel: vi.fn(),
  }
  const seek = new Seek(host)
  /** Runs look() and answers it. */
  const answer = async (reply: Found) => {
    const looking = seek.look()
    answers.at(-1)?.(reply)
    await looking
  }
  return { seek, host, answers, answer }
}

/** A drawn card's slot, recording whether it was given the focus. */
function slot() {
  const focus = vi.fn()
  return { element: { querySelector: () => ({ focus }) } as unknown as HTMLElement, focus }
}

beforeEach(() => {
  resetFilter()
  filter.search = 't1'
  map.rects = new Map([[1, { x: 0, y: 0, w: 400, h: 300 }]])
  data.groups = [{ id: 1, name: 'home' } as Group]
})

describe('going to a chosen task', () => {
  it('asks for a load, then flies to the card, marks it and gives it the focus once', async () => {
    const { seek, host, answer } = setup()
    seek.start(task(1))
    expect(host.schedule).toHaveBeenCalledOnce()
    expect(seek.note).toBe('Looking for “t1”…')

    await answer(found)

    expect(host.flyTo).toHaveBeenCalledWith(card)
    expect(seek.marked).toEqual({ id: 1 })
    expect(seek.note).toBe('')
    const { element, focus } = slot()
    seek.takeFocus(element)
    seek.takeFocus(element)
    expect(focus).toHaveBeenCalledOnce()
  })

  it('says why a done task has no card, without looking', async () => {
    const { seek, host } = setup()
    seek.start(task(1, { status: 'Done' }))
    await seek.look()
    expect(seek.note).toBe('“t1” is done. The map shows only open tasks.')
    expect(host.find).not.toHaveBeenCalled()
    expect(host.schedule).not.toHaveBeenCalled()
  })

  it('says when the task could not be shown', async () => {
    const { seek, host, answer } = setup()
    seek.start(task(1))
    await answer({ state: 'hidden', main: 1 })
    expect(seek.note).toBe('“t1” has no room on the map: it is counted in the “+ more” of home.')
    expect(host.flyTo).not.toHaveBeenCalled()
  })

  it('waits for the layout', async () => {
    const { seek, host } = setup()
    map.rects = new Map()
    seek.start(task(1))
    await seek.look()
    expect(host.find).not.toHaveBeenCalled()
  })

  it('goes on seeking after a stale answer, as after a reload', async () => {
    const { seek, host, answer } = setup()
    seek.start(task(1))
    await answer({ state: 'stale' })
    await answer(found)
    expect(host.find).toHaveBeenCalledTimes(2)
    expect(host.flyTo).toHaveBeenCalledOnce()
  })

  it('drops the answer for an earlier choice', async () => {
    const { seek, host, answers } = setup()
    seek.start(task(1))
    const first = seek.look()
    seek.start(task(2))
    answers[0](found)
    await first
    expect(host.flyTo).not.toHaveBeenCalled()
    expect(seek.note).toBe('Looking for “t2”…')
  })
})

describe('giving up', () => {
  it.each([
    ['more is typed', () => (filter.search = 't1 and more')],
    ['a space is typed', () => (filter.search = 't1 ')],
    ['the search is cleared', () => (filter.search = '')],
    ['another filter changes', () => (filter.statuses = ['Waiting'])],
  ])('happens when %s before the card is found', async (_, change) => {
    const { seek, host, answers } = setup()
    seek.start(task(1))
    const looking = seek.look()
    change()
    answers[0](found)
    await looking

    expect(host.flyTo).not.toHaveBeenCalled()
    expect(host.cancel).toHaveBeenCalled()
    expect(seek.marked).toBeNull()
    expect(seek.note).toBe('')
  })

  it('means a reload does not seek the old choice under the new text', async () => {
    const { seek, host } = setup()
    seek.start(task(1))
    filter.search = 'other'
    await seek.look()
    expect(host.find).not.toHaveBeenCalled()
  })

  it('happens as soon as the change is followed', () => {
    const { seek, host } = setup()
    seek.start(task(1))
    host.cancel.mockClear()
    seek.follow()
    expect(host.cancel).not.toHaveBeenCalled()

    filter.search = 'other'
    seek.follow()
    expect(host.cancel).toHaveBeenCalledOnce()
    expect(seek.note).toBe('')
  })

  it('drops the focus still to be given when the text changes during the flight', async () => {
    const { seek, answer } = setup()
    seek.start(task(1))
    await answer(found)
    filter.search = 't1x'
    seek.follow()

    const { element, focus } = slot()
    seek.takeFocus(element)
    expect(focus).not.toHaveBeenCalled()
  })

  it('leaves what was said once there is nothing more to give up', async () => {
    const { seek, answer } = setup()
    seek.start(task(1))
    await answer({ state: 'absent', main: 1 })
    filter.search = 'other'
    seek.follow()
    expect(seek.note).toBe('Could not find “t1” on the map.')
  })

  it('on stop, as for a wheel or a minimap jump, drops both the seek and the focus', async () => {
    const first = setup()
    first.seek.start(task(1))
    const looking = first.seek.look()
    first.seek.stop()
    first.answers[0](found)
    await looking
    expect(first.host.flyTo).not.toHaveBeenCalled()
    expect(first.host.cancel).toHaveBeenCalled()

    const second = setup()
    second.seek.start(task(1))
    await second.answer(found)
    second.seek.stop()
    const { element, focus } = slot()
    second.seek.takeFocus(element)
    expect(focus).not.toHaveBeenCalled()
    expect(second.seek.marked).toBeNull()
  })
})
