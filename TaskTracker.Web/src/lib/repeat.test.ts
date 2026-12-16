import { loadIn } from '../i18n/load-in'
import { describe, expect, it } from 'vitest'
import {
  anchorIn,
  describeRepeat,
  draftOf,
  monthPartsOf,
  parseRule,
  plainDraft,
  repeatSummary,
  ruleOfDraft,
  skippedDay,
  validateRepeat,
  type RepeatDraft,
} from './repeat'

const MON = '2026-12-14T23:59:00' // a Monday, all day

describe('describeRepeat', () => {
  it.each([
    ['FREQ=DAILY', 'Daily', '1 day after completion'],
    ['FREQ=DAILY;INTERVAL=7', 'Every 7 days', '7 days after completion'],
    ['FREQ=WEEKLY', 'Weekly on Monday', '1 week after completion'],
    ['FREQ=WEEKLY;INTERVAL=2;BYDAY=TH,MO', 'Every 2 weeks on Monday and Thursday', 'Every 2 weeks on Monday and Thursday, counted from completion'],
    ['FREQ=WEEKLY;BYDAY=MO,TU,WE,TH,FR', 'Every weekday', 'Every weekday, counted from completion'],
    ['FREQ=MONTHLY', 'Monthly on day 14', '1 month after completion'],
    ['FREQ=MONTHLY;BYMONTHDAY=-1', 'Monthly on the last day', 'Monthly on the last day, counted from completion'],
    ['FREQ=MONTHLY;BYDAY=2TU', 'Monthly on the second Tuesday', 'Monthly on the second Tuesday, counted from completion'],
    ['FREQ=YEARLY', 'Yearly on 14 December', '1 year after completion'],
    ['FREQ=HOURLY;INTERVAL=4', 'Every 4 hours', '4 hours after completion'],
  ])('%s', (rule, scheduled, completion) => {
    expect(describeRepeat(rule, MON, 'Schedule')).toBe(scheduled)
    expect(describeRepeat(rule, MON, 'Completion')).toBe(completion)
  })

  it('adds the time, the end and the count', () => {
    const nine = '2026-12-29T09:00:00'
    expect(describeRepeat('FREQ=DAILY', nine)).toBe('Daily at 09:00')
    expect(describeRepeat('FREQ=DAILY', '2026-12-29T00:00:00')).toBe('Daily')
    expect(describeRepeat('FREQ=HOURLY', nine)).toBe('Every hour')
    expect(describeRepeat('FREQ=DAILY;UNTIL=20261231', nine)).toBe('Daily at 09:00, until 30 Dec 2026')
    expect(describeRepeat('FREQ=DAILY;UNTIL=20261231T235959', nine)).toBe('Daily at 09:00, until 31 Dec 2026')
    expect(describeRepeat('FREQ=DAILY;UNTIL=20261231T000000Z', MON)).toBe('Daily, until 30 Dec 2026')
    expect(describeRepeat('FREQ=HOURLY;UNTIL=20261231T120000', nine)).toBe('Every hour, until 31 Dec 2026 12:00')
    expect(describeRepeat('FREQ=DAILY;INTERVAL=4;COUNT=3', nine)).toBe('Every 4 days at 09:00, 3 times left')
    expect(describeRepeat('FREQ=DAILY;COUNT=1', MON)).toBe('Daily, last time')
  })

  it('leaves out what comes from the date when there is none', () => {
    expect(describeRepeat('FREQ=WEEKLY', '')).toBe('Weekly')
    expect(describeRepeat('FREQ=MONTHLY', null)).toBe('Monthly')
    expect(describeRepeat(null, MON)).toBe('')
    expect(describeRepeat('  ', MON)).toBe('')
  })

  it('reads any case, order and the RRULE prefix', () => {
    expect(describeRepeat('rrule:byday=th,mo;freq=weekly;wkst=mo;', MON)).toBe('Weekly on Monday and Thursday')
  })

  it.each([
    'BYDAY=MO', 'FREQ=SECONDLY', 'FREQ=DAILY;BYDAY=MO', 'FREQ=WEEKLY;BYDAY=2MO', 'FREQ=MONTHLY;BYDAY=5TU',
    'FREQ=MONTHLY;BYDAY=TU;BYSETPOS=2', 'FREQ=MONTHLY;BYMONTHDAY=1,15', 'FREQ=MONTHLY;BYDAY=2TU;BYMONTHDAY=8',
    'FREQ=YEARLY;BYMONTH=3', 'FREQ=DAILY;INTERVAL=0', 'FREQ=DAILY;COUNT=2;UNTIL=20261231',
    'FREQ=DAILY;FREQ=WEEKLY', 'FREQ=WEEKLY;WKST=SU', 'FREQ=DAILY;UNTIL=20261340',
  ])('never guesses at %s', (rule) => {
    expect(parseRule(rule)).toBeNull()
    expect(describeRepeat(rule, MON)).toBe(`Custom: ${rule}`)
  })
})

const built = (rule: string, change: Partial<RepeatDraft> = {}) => ruleOfDraft({ ...draftOf(rule, MON), ...change })

describe('draftOf and ruleOfDraft', () => {
  it.each([
    'FREQ=DAILY', 'FREQ=DAILY;INTERVAL=7', 'FREQ=WEEKLY;INTERVAL=2;BYDAY=MO,TH', 'FREQ=MONTHLY',
    'FREQ=MONTHLY;BYMONTHDAY=-1', 'FREQ=MONTHLY;BYDAY=-1FR', 'FREQ=YEARLY;COUNT=3',
    'FREQ=DAILY;UNTIL=20261231', 'FREQ=HOURLY;INTERVAL=4;UNTIL=20261231T120000Z',
  ])('builds %s back as it was', (rule) => {
    expect(draftOf(rule, MON).mode).toBe('controls')
    expect(built(rule)).toBe(rule)
  })

  it('keeps what the controls cannot say as typed text', () => {
    for (const rule of ['FREQ=YEARLY;BYMONTH=3', 'FREQ=DAILY;INTERVAL=1000', 'FREQ=DAILY;COUNT=1000']) {
      expect(draftOf(rule, MON).mode).toBe('text')
      expect(built(rule)).toBe(rule)
    }
    expect(draftOf(null, MON).mode).toBe('never')
    expect(built('')).toBeNull()
  })

  it('writes a changed end date so that the day counts', () => {
    expect(built('FREQ=DAILY', { ends: 'date', until: '2026-12-31' })).toBe('FREQ=DAILY;UNTIL=20261231T235959')
  })

  it('drops the days when none is picked, and does not hide an empty box', () => {
    expect(built('FREQ=WEEKLY;BYDAY=MO', { weekdays: [] })).toBe('FREQ=WEEKLY')
    expect(built('FREQ=DAILY', { interval: '' })).toBe('FREQ=DAILY;INTERVAL=')
  })

  it('offers hours and minutes only to a task that repeats that way', () => {
    expect(draftOf('FREQ=HOURLY', MON).subDaily).toBe(true)
    expect(draftOf('FREQ=DAILY', MON).subDaily).toBe(false)
  })

  it('a quick pick is plain: every one, no days, no end', () => {
    const draft = draftOf('FREQ=WEEKLY;INTERVAL=3;BYDAY=MO;COUNT=2', MON)
    expect(ruleOfDraft(plainDraft(draft, 'months'))).toBe('FREQ=MONTHLY')
  })
})

describe('validateRepeat', () => {
  const check = (change: Partial<RepeatDraft>, anchor = MON) => validateRepeat({ ...draftOf('FREQ=DAILY', MON), ...change }, anchor)

  it('says what is missing or impossible', () => {
    expect(check({}, '')).toEqual(['A repeating task needs a due or scheduled date.'])
    expect(check({ mode: 'text', text: ' ' })).toEqual(['Type a repeat rule, such as FREQ=WEEKLY;BYDAY=MO.'])
    for (const interval of ['', '0', '1.5', '1000'])
      expect(check({ interval })).toEqual(['The repeat interval must be a whole number from 1 to 999.'])
    expect(check({ ends: 'count', count: '' })).toEqual(['The number of times must be a whole number from 1 to 999.'])
    expect(check({ ends: 'date', until: '' })).toEqual(['Pick the date the repeat ends.'])
    expect(check({ ends: 'date', until: '2026-12-13' })).toEqual(["The repeat cannot end before the task's date."])
    expect(check({ mode: 'never', interval: '' }, '')).toEqual([])
  })

  it('leaves a stored end that has passed alone until it or the date changes', () => {
    const past = draftOf('FREQ=DAILY;UNTIL=20261201T235959', MON)
    expect(validateRepeat(past, MON)).toEqual([])
    expect(validateRepeat(past, '2026-12-15T23:59:00')).toHaveLength(1)
  })
})

describe('anchorIn', () => {
  const loaded = { due: '2026-12-14T09:00:00', scheduled: '2026-12-14T08:00:00' }

  it('keeps a date’s loaded time while its day is the same', () => {
    expect(anchorIn('2026-12-14', '2026-12-14', loaded)).toBe('2026-12-14T09:00:00')
    expect(anchorIn('2026-12-15', '', loaded)).toBe('2026-12-15T23:59:00')
    expect(anchorIn('', '2026-12-15', loaded)).toBe('2026-12-15T00:00:00')
    expect(anchorIn('', '', loaded)).toBe('')
  })

  it('never gives one date the other’s time', () => {
    expect(anchorIn('', '2026-12-14', loaded)).toBe('2026-12-14T08:00:00')
    expect(anchorIn('2026-12-14', '2026-12-14', { due: '', scheduled: '2026-12-14T00:00:00' })).toBe('2026-12-14T23:59:00')
  })
})

describe('months', () => {
  it('suggests the date’s own place in the month', () => {
    expect(monthPartsOf(MON)).toEqual({ monthDay: 14, nth: 2, weekday: 'MO' })
    expect(monthPartsOf('2026-12-31T23:59:00')).toEqual({ monthDay: 31, nth: -1, weekday: 'TH' })
    expect(monthPartsOf('')).toEqual({ monthDay: 1, nth: 1, weekday: 'MO' })
  })

  it('knows when months are skipped', () => {
    expect(skippedDay(draftOf('FREQ=MONTHLY', MON), '2026-12-31T23:59:00')).toBe(31)
    expect(skippedDay(draftOf('FREQ=MONTHLY;BYMONTHDAY=30', MON), MON)).toBe(30)
    expect(skippedDay(draftOf('FREQ=MONTHLY;BYMONTHDAY=-1', MON), MON)).toBeNull()
    expect(skippedDay(draftOf('FREQ=DAILY', MON), '2026-12-31T23:59:00')).toBeNull()
  })
})

describe('repeatSummary', () => {
  const ending = { ...draftOf('FREQ=DAILY', ''), ends: 'date' as const, until: '2026-12-31' }

  it('reads as the sentence, or says what to look at', () => {
    expect(repeatSummary(draftOf(null, MON), MON, 'Schedule')).toBe('Never')
    expect(repeatSummary(draftOf('FREQ=DAILY', MON), MON, 'Completion')).toBe('1 day after completion')
    expect(repeatSummary({ ...draftOf('FREQ=DAILY', MON), interval: '' }, MON, 'Schedule')).toBe('Check the repeat')
  })

  it('still reads before the task has a date', () => {
    expect(repeatSummary(ending, '', 'Schedule')).toBe('Daily, until 31 Dec 2026')
  })
})

describe('repeats in other languages', () => {
  const nine = '2026-12-29T09:00:00'
  const cases = [
    ['FREQ=WEEKLY;INTERVAL=2;BYDAY=TH,MO', MON, 'Schedule'],
    ['FREQ=DAILY;UNTIL=20261231', nine, 'Schedule'],
    ['FREQ=DAILY;INTERVAL=4;COUNT=3', nine, 'Schedule'],
    ['FREQ=DAILY', MON, 'Completion'],
  ] as const

  const said = async (language: 'nl' | 'fr') => {
    const { describeRepeat: describe } = await loadIn(language, () => import('./repeat'))
    return cases.map(([rule, anchor, from]) => describe(rule, anchor, from))
  }

  it('reads as Dutch', async () => {
    expect(await said('nl')).toEqual([
      'Elke 2 weken op maandag en donderdag',
      'Dagelijks om 09:00, tot en met 30 dec 2026',
      'Elke 4 dagen om 09:00, nog 3 keer',
      '1 dag na afronden',
    ])
  })

  it('reads as French', async () => {
    expect(await said('fr')).toEqual([
      'Toutes les 2 semaines le lundi et le jeudi',
      'Tous les jours à 09:00, jusqu’au 30 déc. 2026',
      'Tous les 4 jours à 09:00, encore 3 fois',
      '1 jour après la fin',
    ])
  })
})
