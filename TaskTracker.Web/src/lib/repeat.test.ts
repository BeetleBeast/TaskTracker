import { describe, expect, it } from 'vitest'
import { repeatChoice, repeatLabel, ruleOf } from './repeat'

describe('repeatChoice', () => {
  it('names the plain rules and calls the rest custom', () => {
    expect(repeatChoice(null)).toBe('Never')
    expect(repeatChoice('')).toBe('Never')
    expect(repeatChoice('FREQ=WEEKLY')).toBe('Weekly')
    expect(repeatChoice('freq=monthly')).toBe('Monthly')
    expect(repeatChoice('FREQ=WEEKLY;BYDAY=MO')).toBe('Custom')
  })
})

describe('ruleOf', () => {
  it('turns a choice back into a rule, null for never', () => {
    expect(ruleOf('Never', 'FREQ=DAILY')).toBeNull()
    expect(ruleOf('Daily', '')).toBe('FREQ=DAILY')
    expect(ruleOf('Yearly', '')).toBe('FREQ=YEARLY')
    expect(ruleOf('Custom', '  FREQ=WEEKLY;BYDAY=MO ')).toBe('FREQ=WEEKLY;BYDAY=MO')
    expect(ruleOf('Custom', ' ')).toBeNull()
  })
})

describe('repeatLabel', () => {
  it('reads as a sentence', () => {
    expect(repeatLabel(null)).toBe('Never')
    expect(repeatLabel('FREQ=DAILY')).toBe('Every day')
    expect(repeatLabel('FREQ=WEEKLY;BYDAY=MO')).toBe('FREQ=WEEKLY;BYDAY=MO')
  })
})
