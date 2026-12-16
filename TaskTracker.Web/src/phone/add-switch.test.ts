import { render } from 'svelte/server'
import { afterEach, describe, expect, it, vi } from 'vitest'
import PopoverHost from '../shell/PopoverHost.svelte'
import { health } from '../state/health.svelte'
import { closePopover, openPopover, popover } from '../state/popover.svelte'
import AddSheet from './AddSheet.svelte'
import { closeAdd, openAdd, phone } from './app-state.svelte'
import type { OutboxEntry } from './outbox'

vi.mock('./config', () => ({ isPhone: true, apiBase: 'https://tasks.example.test' }))

const clean = (body: string) => body.replace(/<!--.*?-->/g, '')
const sheet = (editing?: OutboxEntry) => clean(render(AddSheet, { props: { open: true, editing, onclose: () => {} } }).body)
const pressed = (label: string) => new RegExp(`aria-pressed="true"[^>]*>${label}</button>`)

afterEach(() => {
  closeAdd()
  closePopover()
  phone.offline = false
  health.problem = null
})

describe('the add sheet', () => {
  it('has the switch and starts on a task', () => {
    openAdd()
    const body = sheet()
    expect(body).toContain('aria-label="What to add"')
    expect(body).toMatch(pressed('Task'))
    expect(body).toContain('What needs doing?')
  })

  it('shows the group or the milestone form when picked', () => {
    openAdd()
    phone.addKind = 'group'
    expect(sheet()).toContain('placeholder="Group name"')
    expect(sheet()).not.toContain('What needs doing?')
    phone.addKind = 'milestone'
    expect(sheet()).toContain('aria-label="Milestone name"')
  })

  it('says a connection is needed for those while the server is away', () => {
    openAdd()
    phone.offline = true
    expect(sheet()).not.toContain('needs a connection')
    phone.addKind = 'group'
    expect(sheet()).toContain('Adding a group needs a connection')
    phone.addKind = 'milestone'
    expect(sheet()).toContain('Adding a milestone needs a connection')
  })

  it('has no switch while a task that was not sent is fixed', () => {
    phone.addKind = 'group'
    const editing = { key: 'k', task: { title: 'Fix me' }, state: 'needs-look', problem: 'no' } as unknown as OutboxEntry
    const body = sheet(editing)
    expect(body).not.toContain('What to add')
    expect(body).toContain('Send again')
  })

  it('starts on a task again after closing, and when asked for while open', () => {
    openAdd()
    phone.addKind = 'group'
    closeAdd()
    expect(phone.addKind).toBe('task')
    openAdd()
    phone.addKind = 'milestone'
    openAdd()
    expect(phone.addKind).toBe('task')
  })
})

describe('an add window opened by the phone’s +', () => {
  const host = () => clean(render(PopoverHost).body)

  it('has the switch', () => {
    openPopover('task', null, true)
    expect(host()).toContain('aria-label="What to add"')
  })

  it('has none opened any other way, also right after one that had it', () => {
    openPopover('task', null, true)
    openPopover('group', null)
    expect(popover.switching).toBe(false)
    expect(host()).not.toContain('What to add')
    openPopover('task', null, true)
    closePopover()
    expect(popover.switching).toBe(false)
  })

  it('says a connection is needed for a group while the server is away', () => {
    health.problem = 'server'
    openPopover('group', null, true)
    expect(host()).toContain('Adding a group needs a connection')
  })
})
