import { describe, expect, it } from 'vitest'
import { PRIORITY_BANDS, priorityBand, priorityFilterLabel, priorityLabel } from './priority'

describe('priorityBand', () => {
  it('puts 8 to 10 in High, 4 to 7 in Medium and 1 to 3 in Low', () => {
    expect([10, 8].map(priorityBand)).toEqual(['high', 'high'])
    expect([7, 4].map(priorityBand)).toEqual(['medium', 'medium'])
    expect([3, 1].map(priorityBand)).toEqual(['low', 'low'])
  })
})

describe('priorityLabel', () => {
  it('names the band, then the number', () => {
    expect(priorityLabel(9)).toBe('High 9')
    expect(priorityLabel(4)).toBe('Medium 4')
    expect(priorityLabel(1)).toBe('Low 1')
  })
})

describe('PRIORITY_BANDS', () => {
  it('lists every number once, most important first', () => {
    expect(PRIORITY_BANDS.flatMap((b) => b.values)).toEqual([10, 9, 8, 7, 6, 5, 4, 3, 2, 1])
  })

  it('holds in each band only numbers of that band', () => {
    for (const { band, values } of PRIORITY_BANDS) expect(values.map(priorityBand)).toEqual(values.map(() => band))
  })
})

describe('priorityFilterLabel', () => {
  it('names the preset a minimum belongs to', () => {
    expect(priorityFilterLabel(8)).toBe('High')
    expect(priorityFilterLabel(4)).toBe('Medium or higher')
    expect(priorityFilterLabel(1)).toBe('Any priority set')
    expect(priorityFilterLabel(null)).toBe('')
  })
})
