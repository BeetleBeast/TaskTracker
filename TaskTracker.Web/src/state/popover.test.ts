import { beforeEach, describe, expect, it } from 'vitest'
import { drafts, openPopover, popover, submission } from './popover.svelte'

beforeEach(() => {
  popover.open = null
  popover.opener = null
  for (const kind of ['task', 'group', 'milestone'] as const) {
    submission[kind].busy = false
    submission[kind].problems = ['Old message.']
  }
})

describe('openPopover', () => {
  it('clears the old messages of the kind it opens, and only those', () => {
    openPopover('task', null)
    expect(popover.open).toBe('task')
    expect(submission.task.problems).toEqual([])
    expect(submission.group.problems).toEqual(['Old message.'])
    expect(submission.milestone.problems).toEqual(['Old message.'])
  })

  it('keeps the draft and a request that is still in flight', () => {
    drafts.group.name = 'Home'
    submission.group.busy = true
    openPopover('group', null)
    expect(drafts.group.name).toBe('Home')
    expect(submission.group.busy).toBe(true)
  })

  it('opens a popover that has no form', () => {
    openPopover('addToGroup', null)
    expect(popover.open).toBe('addToGroup')
    expect(submission.task.problems).toEqual(['Old message.'])
  })
})
