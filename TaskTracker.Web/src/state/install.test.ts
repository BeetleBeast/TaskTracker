import { beforeEach, describe, expect, it, vi } from 'vitest'
import { install, promptInstall, watchInstall } from './install.svelte'

const prompting = (outcome: 'accepted' | 'dismissed') =>
  Object.assign(new Event('beforeinstallprompt', { cancelable: true }), {
    prompt: vi.fn(async () => {}),
    userChoice: Promise.resolve({ outcome }),
  })

let page: EventTarget

beforeEach(() => {
  Object.assign(install, { canPrompt: false, installed: false })
  page = new EventTarget()
  watchInstall(page)
})

describe('installing', () => {
  it('is offered once the browser says it can be, in place of the browser’s own banner', () => {
    expect(install.canPrompt).toBe(false)
    const event = prompting('accepted')
    page.dispatchEvent(event)
    expect(install.canPrompt).toBe(true)
    expect(event.defaultPrevented).toBe(true)
  })

  it('asks the browser once', async () => {
    const event = prompting('dismissed')
    page.dispatchEvent(event)
    await promptInstall()
    await promptInstall()
    expect(event.prompt).toHaveBeenCalledOnce()
    expect(install.canPrompt).toBe(false)
  })

  it('is done once the browser says so', () => {
    page.dispatchEvent(prompting('accepted'))
    page.dispatchEvent(new Event('appinstalled'))
    expect(install).toMatchObject({ canPrompt: false, installed: true })
  })
})
