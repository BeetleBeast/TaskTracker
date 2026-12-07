import { describe, expect, it } from 'vitest'
import { reminderDtos, reminderLabel, reminderRows, validateReminders } from './reminders'

describe('reminderRows', () => {
  it('picks the largest whole unit and defaults to the due date', () => {
    expect(reminderRows([{ minutesBefore: 1440 }, { minutesBefore: 120, of: 'Scheduled' }, { minutesBefore: 45 }, { minutesBefore: 0 }])).toEqual([
      { amount: '1', unit: 'days', of: 'Due' },
      { amount: '2', unit: 'hours', of: 'Scheduled' },
      { amount: '45', unit: 'minutes', of: 'Due' },
      { amount: '0', unit: 'minutes', of: 'Due' },
    ])
  })
})

describe('reminderDtos', () => {
  it('counts back in minutes', () => {
    expect(reminderDtos([{ amount: '2', unit: 'hours', of: 'Scheduled' }, { amount: ' 1 ', unit: 'days', of: 'Due' }])).toEqual([
      { minutesBefore: 120, of: 'Scheduled' },
      { minutesBefore: 1440, of: 'Due' },
    ])
  })
})

describe('validateReminders', () => {
  it('takes up to 5 whole amounts within a year', () => {
    expect(validateReminders([{ amount: '1', unit: 'days', of: 'Due' }])).toEqual([])
    expect(validateReminders([{ amount: '1.5', unit: 'days', of: 'Due' }])).toEqual(['A reminder needs a whole number of 0 or more.'])
    expect(validateReminders([{ amount: '366', unit: 'days', of: 'Due' }])).toEqual(['A reminder can be at most a year before.'])
    const six = Array.from({ length: 6 }, () => ({ amount: '1', unit: 'days' as const, of: 'Due' as const }))
    expect(validateReminders(six)).toEqual(['A task can have at most 5 reminders.'])
  })
})

describe('reminderLabel', () => {
  it('says when it fires', () => {
    expect(reminderLabel({ minutesBefore: 0 })).toBe('At the due time')
    expect(reminderLabel({ minutesBefore: 1440 })).toBe('1 day before due')
    expect(reminderLabel({ minutesBefore: 180, of: 'Scheduled' })).toBe('3 hours before scheduled')
  })
})
