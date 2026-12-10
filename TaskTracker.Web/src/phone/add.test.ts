import { describe, expect, it } from 'vitest'
import { formFrom, newTaskFrom } from './add'

const form = { title: 'Buy milk', day: null as string | null, groupIds: [] as number[], priority: 'none' as const }

describe('newTaskFrom', () => {
  it('newTaskFrom sets scheduledDate and never dueDate', () => {
    const task = newTaskFrom({ ...form, title: '  Buy milk  ', day: '2026-12-11', groupIds: [2] })
    expect(task).toEqual({ title: 'Buy milk', scheduledDate: '2026-12-11T00:00:00', groupIds: [2], priority: null })
    expect(task && 'dueDate' in task).toBe(false)
  })

  it('leaves the day out when none is picked', () => {
    expect(newTaskFrom(form)?.scheduledDate).toBeNull()
  })

  it('a blank title is refused', () => {
    expect(newTaskFrom({ ...form, title: '   ' })).toBeNull()
  })

  it('priority maps to the bands', () => {
    expect(newTaskFrom({ ...form, priority: 'none' })?.priority).toBeNull()
    expect(newTaskFrom({ ...form, priority: 'normal' })?.priority).toBe(5)
    expect(newTaskFrom({ ...form, priority: 'high' })?.priority).toBe(8)
  })
})

describe('formFrom', () => {
  it('fills the sheet again from a task in the outbox', () => {
    const task = newTaskFrom({ title: 'Call mum', day: '2026-12-12', groupIds: [1, 3], priority: 'high' })!
    expect(formFrom(task)).toEqual({ title: 'Call mum', day: '2026-12-12', groupIds: [1, 3], priority: 'high' })
  })

  it('reads any High number as high and other numbers as normal', () => {
    expect(formFrom({ title: 'x', priority: 9 }).priority).toBe('high')
    expect(formFrom({ title: 'x', priority: 2 }).priority).toBe('normal')
    expect(formFrom({ title: 'x' })).toEqual({ title: 'x', day: null, groupIds: [], priority: 'none' })
  })
})
