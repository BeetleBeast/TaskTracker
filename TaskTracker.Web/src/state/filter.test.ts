import { describe, expect, it } from 'vitest'
import { clearPart, filter, resetFilter } from './filter.svelte'

describe('clearing the priority filter', () => {
  it('is what the chip × does', () => {
    filter.minPriority = 8
    clearPart('minPriority')
    expect(filter.minPriority).toBeNull()
  })

  it('is part of Clear all', () => {
    filter.minPriority = 4
    resetFilter()
    expect(filter.minPriority).toBeNull()
  })
})
