import { render } from 'svelte/server'
import { afterEach, describe, expect, it } from 'vitest'
import type { Group, Milestone, Task } from '../api/types'
import { data } from '../state/data.svelte'
import { finishGate } from '../state/finish-gate.svelte'
import FinishGatePopover from './FinishGatePopover.svelte'

// Server rendering: the markup only. Typing and clicks need a browser.

const theirs = { role: 'member', ownerName: 'anna' }
const group = (id: number, name: string) => ({ id, name, parentId: null, color: null, shared: theirs }) as Group
const milestone = (id: number, name: string, groupId: number) => ({ id, name, groupId, status: 'Active', targetDate: null }) as Milestone
const before = { groups: data.groups, milestones: data.milestones }

afterEach(() => {
  Object.assign(data, before)
  finishGate.asking = null
})

describe('FinishGatePopover', () => {
  it('offers to move open tasks to milestones of the same project only', () => {
    data.groups = [group(1, 'Project'), group(2, 'Other')]
    data.milestones = [milestone(1, 'v1', 1), milestone(2, 'v2', 1), milestone(3, 'elsewhere', 2)]
    finishGate.asking = { milestone: data.milestones[0], finish: { id: 7, title: 'ship' } as Task, open: [], answer: () => {} }

    const body = render(FinishGatePopover).body

    expect(body).toContain('v2')
    expect(body).not.toContain('elsewhere')
  })
})
