import { render } from 'svelte/server'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { signIn } from '../account/auth'
import type { Task } from '../api/types'
import AddSheet from './AddSheet.svelte'
import { closeAdd, closeProgress, openAdd, phone } from './app-state.svelte'
import ProgressSheet from './ProgressSheet.svelte'

// The sign-in screen takes the place of the open sheet. What was typed has to be there when the sheet comes back.

vi.mock('./config', () => ({ isPhone: true, apiBase: 'https://tasks.example.test' }))

const task = { id: 7, title: 'Paint the fence', progress: 3, progressTarget: 10 } as Task

const addSheet = () => render(AddSheet, { props: { open: true, onclose: () => {} } }).body
const progressSheet = (shown: Task = task) =>
  render(ProgressSheet, { props: { task: shown, online: true, onsaved: () => {}, onclose: () => {} } }).body

async function signInAs(email: string) {
  vi.stubGlobal('fetch', async () => Response.json({ token: 't', email }))
  await signIn(email, 'a long enough password')
}

afterEach(() => {
  closeAdd()
  closeProgress()
  vi.unstubAllGlobals()
})

describe('a sheet shown again', () => {
  it('has the title that was typed', () => {
    openAdd()
    addSheet()
    phone.addDraft!.title = 'half typed'

    expect(addSheet()).toContain('value="half typed"')
  })

  it('has the progress that was not saved', () => {
    phone.progressTask = task
    progressSheet()
    phone.progressDraft!.value = 8

    expect(progressSheet()).toMatch(/8<small/)
  })

  it('starts empty once it was closed', () => {
    openAdd()
    addSheet()
    phone.addDraft!.title = 'half typed'
    closeAdd()
    openAdd()

    expect(addSheet()).not.toContain('half typed')
  })

  it('keeps what was typed when Add is asked for while it is open', () => {
    openAdd()
    addSheet()
    phone.addDraft!.title = 'half typed'
    openAdd()

    expect(addSheet()).toContain('value="half typed"')
  })

  it('does not give one task the progress typed for another', () => {
    phone.progressTask = task
    progressSheet()
    phone.progressDraft!.value = 8

    expect(progressSheet({ ...task, id: 9, progress: 1 })).toMatch(/1<small/)
  })
})

describe('another person signing in', () => {
  it('does not see what the first one was typing', async () => {
    await signInAs('ann@example.test')
    openAdd()
    addSheet()
    phone.addDraft!.title = 'for Ann only'
    phone.progressTask = task

    await signInAs('bob@example.test')

    expect([phone.adding, phone.addDraft, phone.progressTask]).toEqual([false, null, null])
  })

  it('is not what the same person signing in again is', async () => {
    await signInAs('ann@example.test')
    openAdd()
    addSheet()
    phone.addDraft!.title = 'still mine'

    await signInAs('Ann@example.test')

    expect(phone.adding).toBe(true)
    expect(phone.addDraft?.title).toBe('still mine')
  })
})
