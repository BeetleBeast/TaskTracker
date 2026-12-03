import { describe, expect, it } from 'vitest'
import { dayLabel, dayPicks } from './day-picks'

describe('dayPicks', () => {
  it('offers today, tomorrow, the coming Friday and next Monday', () => {
    // Wednesday 3 December 2026.
    expect(dayPicks(new Date(2026, 11, 3, 15, 0)).map(({ label, date }) => `${label} ${date}`)).toEqual([
      'Today 2026-12-03',
      'Tomorrow 2026-12-04',
      'Friday 2026-12-04',
      'Next week 2026-12-07',
    ])
  })

  it('takes the Friday after when it is Friday already', () => {
    expect(dayPicks(new Date(2026, 11, 4)).find((p) => p.label === 'Friday')?.date).toBe('2026-12-11')
  })
})

describe('dayLabel', () => {
  it('is short, with the year only when it is not this one', () => {
    const now = new Date(2026, 11, 3)
    expect(dayLabel('2026-12-12', now)).toMatch(/12/)
    expect(dayLabel('2027-01-05', now)).toMatch(/2027/)
    expect(dayLabel('', now)).toBe('')
  })
})
