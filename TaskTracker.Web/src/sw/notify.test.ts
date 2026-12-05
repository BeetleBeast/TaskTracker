import { describe, expect, it, vi } from 'vitest'
import { OPEN_TASK, openFor } from './notify'

const client = () => {
  const self = { focus: vi.fn(async () => self), postMessage: vi.fn() }
  return self
}
const clients = (open: ReturnType<typeof client>[]) => ({
  matchAll: vi.fn(async () => open),
  openWindow: vi.fn(async () => null),
})

describe('openFor', () => {
  it('brings the open app forward and tells it which task to open', async () => {
    const one = client()
    const all = clients([one])
    await openFor(all, 12)
    expect(one.focus).toHaveBeenCalled()
    expect(one.postMessage).toHaveBeenCalledWith({ type: OPEN_TASK, taskId: 12 })
    expect(all.openWindow).not.toHaveBeenCalled()
  })

  it('opens the app at the task when it is closed', async () => {
    const all = clients([])
    await openFor(all, 12)
    expect(all.openWindow).toHaveBeenCalledWith('/?task=12')
  })

  it('only brings the app forward for a reminder about several tasks', async () => {
    const one = client()
    await openFor(clients([one]), null)
    expect(one.focus).toHaveBeenCalled()
    expect(one.postMessage).not.toHaveBeenCalled()
    const closed = clients([])
    await openFor(closed, null)
    expect(closed.openWindow).toHaveBeenCalledWith('/')
  })
})
