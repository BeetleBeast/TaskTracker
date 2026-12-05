import { describe, expect, it } from 'vitest'
import type { Status } from '../api/types'
import { buttonsFor, canMove, canSkip } from './status-moves'
import { ALL_STATUSES } from './status'

/** The API's table (README, "Status moves"): from each status, where it may go. */
const allowed: Record<Status, Status[]> = {
  Backlog: ['ToDo', 'InProgress', 'Waiting', 'Done', 'Cancelled'],
  ToDo: ['Backlog', 'InProgress', 'Waiting', 'InReview', 'Done', 'Cancelled'],
  InProgress: ['Backlog', 'ToDo', 'Waiting', 'InReview', 'Done', 'Cancelled'],
  Waiting: ['Backlog', 'ToDo', 'InProgress', 'InReview', 'Done', 'Cancelled'],
  InReview: ['Backlog', 'ToDo', 'InProgress', 'Waiting', 'Done', 'Cancelled'],
  Done: ['ToDo'],
  Cancelled: ['ToDo'],
}

describe('canSkip', () => {
  it.each(ALL_STATUSES)('a repeating task in %s only while it is open', (status) => {
    expect(canSkip({ status, recurrence: 'FREQ=DAILY' })).toBe(status !== 'Done' && status !== 'Cancelled')
  })

  it('never a task that does not repeat', () => {
    expect(canSkip({ status: 'ToDo', recurrence: null })).toBe(false)
  })
})

describe('canMove', () => {
  it.each(ALL_STATUSES)('from %s follows the table', (from) => {
    for (const to of ALL_STATUSES) expect([to, canMove(from, to)]).toEqual([to, allowed[from].includes(to)])
  })
})

describe('buttonsFor', () => {
  const labels = (status: Status) => buttonsFor(status).map((b) => b.label)

  it('offers what the status allows, in a fixed order', () => {
    expect(labels('ToDo')).toEqual(['Start', 'Waiting', 'Review', 'Complete', 'Cancel'])
    expect(labels('Backlog')).toEqual(['Start', 'Waiting', 'Complete', 'Cancel'])
    expect(labels('InProgress')).toEqual(['Waiting', 'Review', 'Complete', 'Cancel'])
  })

  it('offers only Reopen for a finished or dropped task', () => {
    expect(buttonsFor('Done')).toEqual([{ label: 'Reopen', to: 'ToDo' }])
    expect(buttonsFor('Cancelled')).toEqual([{ label: 'Reopen', to: 'ToDo' }])
  })
})
