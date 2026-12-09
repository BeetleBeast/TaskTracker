import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { createApi } from '../api/client'
import type { Task } from '../api/types'
import { popover, } from './popover.svelte'
import { clearSelection, selectMany } from './selection.svelte'
import { statusNotice } from './status-changes.svelte'
import { closeTaskMenu, menu, openTaskMenu, runMenuAction } from './task-menu.svelte'
import { editor } from './task-popover.svelte'

const task = (id: number, status = 'ToDo') => ({ id, title: `t${id}`, status, version: `V${id}`, groupIds: [] }) as unknown as Task

const press = (more: object = {}) => {
  const event = { clientX: 40, clientY: 50, pointerType: 'mouse', prevented: false, preventDefault() { this.prevented = true }, ...more }
  return event as unknown as MouseEvent & { prevented: boolean }
}

const card = () => {
  const el = { focused: 0, isConnected: true, focus: () => void el.focused++, getBoundingClientRect: () => ({ left: 100, top: 200, width: 20, height: 10 }) }
  return el as unknown as HTMLElement & { focused: number; isConnected: boolean }
}

function server() {
  const calls: string[] = []
  const stub = async (req: Request) => {
    const path = new URL(req.url).pathname
    calls.push(`${req.method} ${path}`)
    const id = Number(path.split('/')[3])
    return new Response(JSON.stringify(task(id, path.endsWith('/complete') ? 'Done' : 'ToDo')), { headers: { 'Content-Type': 'application/json' } })
  }
  return { client: createApi(stub as unknown as typeof fetch, 'http://localhost'), calls }
}

beforeEach(() => {
  clearSelection()
  statusNotice.busy = false
  popover.open = null
})
afterEach(() => {
  menu.open = null
  editor.task = null
  editor.form = null
  vi.restoreAllMocks()
})

describe('openTaskMenu', () => {
  it('opens where it was asked, for that task, in place of the browser menu', () => {
    const event = press()
    openTaskMenu(event, card(), task(1), [task(1), task(2)])
    expect(event.prevented).toBe(true)
    expect(menu.open).toMatchObject({ x: 40, y: 50 })
    expect(menu.open!.tasks.map((t) => t.id)).toEqual([1])
  })

  it('takes the selection when the card is in it', () => {
    selectMany([1, 2])
    openTaskMenu(press(), card(), task(1), [task(1), task(2)])
    expect(menu.open!.tasks.map((t) => t.id)).toEqual([1, 2])
  })

  it('opens in the middle of the card for a key that gives no place', () => {
    openTaskMenu(press({ clientX: 0, clientY: 0 }), card(), task(1), [])
    expect(menu.open).toMatchObject({ x: 110, y: 205 })
  })

  it('does nothing for a finger or a pen, nor shows the browser menu', () => {
    for (const pointerType of ['touch', 'pen']) {
      const event = press({ pointerType })
      openTaskMenu(event, card(), task(1), [])
      expect(menu.open).toBeNull()
      expect(event.prevented).toBe(true)
    }
  })

  it('gives the focus back to the card only when asked', () => {
    const el = card()
    openTaskMenu(press(), el, task(1), [])
    closeTaskMenu(false)
    expect(el.focused).toBe(0)
    openTaskMenu(press(), el, task(1), [])
    closeTaskMenu(true)
    expect(el.focused).toBe(1)
    expect(menu.open).toBeNull()
  })
})

describe('runMenuAction', () => {
  it('reopens only the tasks the action names', async () => {
    const { client, calls } = server()
    const done = task(2, 'Done')
    await runMenuAction({ kind: 'move', to: 'ToDo', tasks: [done] }, [task(1), done], null, client)
    expect(calls).toEqual(['POST /api/Tasks/2/reopen'])
  })

  it('plans the tasks for a day', async () => {
    const { client, calls } = server()
    await runMenuAction({ kind: 'plan', day: '2026-12-11' }, [task(1)], null, client)
    expect(calls).toEqual(['PATCH /api/Tasks/1'])
  })

  it('opens the view or the edit window', async () => {
    const { client } = server()
    await runMenuAction({ kind: 'view' }, [task(1)], null, client)
    expect(popover.open).toBe('view')
    await runMenuAction({ kind: 'edit' }, [task(1)], null, client)
    expect(popover.open).toBe('edit')
  })

  it('asks what a task waits on rather than moving it', async () => {
    const { client, calls } = server()
    await runMenuAction({ kind: 'move', to: 'Waiting', tasks: [task(1)] }, [task(1)], null, client)
    expect(popover.open).toBe('waiting')
    expect(calls).toHaveLength(0)
  })
})
