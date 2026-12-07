import { describe, expect, it } from 'vitest'
import { OPEN_STATUSES } from '../api/types'
import { ALL_STATUSES, STATUS_LABELS } from './status'

describe('statuses', () => {
  it('lists the open statuses first, then Done and Cancelled', () => {
    expect(ALL_STATUSES).toEqual([...OPEN_STATUSES, 'Done', 'Cancelled'])
  })

  it('names every status', () => {
    expect(ALL_STATUSES.map((s) => STATUS_LABELS[s])).toEqual([
      'Backlog',
      'To do',
      'In progress',
      'Waiting',
      'In review',
      'Done',
      'Cancelled',
    ])
  })
})
