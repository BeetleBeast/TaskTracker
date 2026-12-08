/* Repeat rules (iCalendar RRULEs): read, put into words, and picked with the controls. */

export type Weekday = 'MO' | 'TU' | 'WE' | 'TH' | 'FR' | 'SA' | 'SU'
export type Freq = 'MINUTELY' | 'HOURLY' | 'DAILY' | 'WEEKLY' | 'MONTHLY' | 'YEARLY'
export type Rule = {
  freq: Freq
  interval: number
  /** Weekly BYDAY, Monday first. */
  weekdays: Weekday[]
  /** Monthly BYMONTHDAY: 1 to 31, or -1 for the last day. */
  monthDay: number | null
  /** Monthly BYDAY: the first to fourth (or, with -1, last) weekday of the month. */
  nth: { n: number; day: Weekday } | null
  count: number | null
  /** The UNTIL value as written. */
  until: string | null
}
export type RepeatFrom = 'Schedule' | 'Completion'

export const WEEKDAYS: readonly Weekday[] = ['MO', 'TU', 'WE', 'TH', 'FR', 'SA', 'SU']
export const WEEKDAY_NAMES: Record<Weekday, string> = {
  MO: 'Monday',
  TU: 'Tuesday',
  WE: 'Wednesday',
  TH: 'Thursday',
  FR: 'Friday',
  SA: 'Saturday',
  SU: 'Sunday',
}
const MONTHS = ['January', 'February', 'March', 'April', 'May', 'June', 'July', 'August', 'September', 'October', 'November', 'December']
export const NTH_NAMES: Record<number, string> = { 1: 'first', 2: 'second', 3: 'third', 4: 'fourth', [-1]: 'last' }

const FREQS: Record<Freq, { once: string; unit: string }> = {
  MINUTELY: { once: 'Every minute', unit: 'minute' },
  HOURLY: { once: 'Every hour', unit: 'hour' },
  DAILY: { once: 'Daily', unit: 'day' },
  WEEKLY: { once: 'Weekly', unit: 'week' },
  MONTHLY: { once: 'Monthly', unit: 'month' },
  YEARLY: { once: 'Yearly', unit: 'year' },
}

const PARTS = ['FREQ', 'INTERVAL', 'COUNT', 'UNTIL', 'BYDAY', 'BYMONTHDAY', 'WKST']

const positive = (text: string) => (/^\d+$/.test(text) && Number(text) >= 1 ? Number(text) : null)

/** An UNTIL value as its day and time of day (00:00 for a bare date), or null if it is not one. */
function untilParts(value: string): { day: string; time: string } | null {
  const match = /^(\d{4})(\d{2})(\d{2})(?:T(\d{2})(\d{2})(\d{2})Z?)?$/.exec(value)
  if (!match) return null
  const [, year, month, date, hour = '00', minute = '00', second = '00'] = match
  const day = `${year}-${month}-${date}`
  if (isoDay(utc(day)) !== day || Number(hour) > 23 || Number(minute) > 59 || Number(second) > 59) return null
  return { day, time: `${hour}:${minute}:${second}` }
}

const utc = (day: string) => {
  const [year, month, date] = day.split('-').map(Number)
  return new Date(Date.UTC(year, month - 1, date))
}
const isoDay = (date: Date) => date.toISOString().slice(0, 10)
const dayBefore = (day: string) => isoDay(new Date(utc(day).getTime() - 86_400_000))
/** Monday first, like WEEKDAYS. */
const weekdayOf = (day: string): Weekday => WEEKDAYS[(utc(day).getUTCDay() + 6) % 7]
const shortDate = (day: string) => {
  const date = utc(day)
  return `${date.getUTCDate()} ${MONTHS[date.getUTCMonth()].slice(0, 3)} ${date.getUTCFullYear()}`
}
/** The time of `YYYY-MM-DDTHH:mm[:ss]` as `HH:mm:ss`, or '' without one. */
const timeOf = (anchor: string) => (anchor.length > 10 ? `${anchor.slice(11, 16)}:${anchor.slice(17, 19) || '00'}` : '')

/** The last day a repeat ending at `until` can still fall on, for a task due at the anchor's time. */
function lastDay(until: { day: string; time: string }, anchor: string): string {
  return until.time < timeOf(anchor) ? dayBefore(until.day) : until.day
}

/** The rule, if every part of it is understood; null otherwise, so that nothing is guessed. */
export function parseRule(text: string): Rule | null {
  const body = text.trim().toUpperCase().replace(/^RRULE:/, '').trim().replace(/;+$/, '')
  const parts = new Map<string, string>()
  for (const part of body.split(';')) {
    const [key, value, extra] = part.split('=')
    if (!PARTS.includes(key) || !value || extra !== undefined || parts.has(key)) return null
    parts.set(key, value)
  }

  const freq = parts.get('FREQ') as Freq | undefined
  if (!freq || !(freq in FREQS)) return null
  if (parts.has('WKST') && parts.get('WKST') !== 'MO') return null

  const interval = positive(parts.get('INTERVAL') ?? '1')
  const count = parts.has('COUNT') ? positive(parts.get('COUNT')!) : null
  const until = parts.get('UNTIL') ?? null
  if (interval === null || (parts.has('COUNT') && count === null)) return null
  if (until !== null && (count !== null || !untilParts(until))) return null

  const rule: Rule = { freq, interval, weekdays: [], monthDay: null, nth: null, count, until }
  const byDay = parts.get('BYDAY')
  const byMonthDay = parts.get('BYMONTHDAY')
  if (byDay !== undefined && byMonthDay !== undefined) return null
  if (byDay !== undefined) {
    if (freq === 'WEEKLY') {
      const days = byDay.split(',') as Weekday[]
      if (days.some((day) => !WEEKDAYS.includes(day)) || new Set(days).size !== days.length) return null
      rule.weekdays = WEEKDAYS.filter((day) => days.includes(day))
    } else {
      const match = /^\+?([1-4]|-1)(MO|TU|WE|TH|FR|SA|SU)$/.exec(byDay)
      if (freq !== 'MONTHLY' || !match) return null
      rule.nth = { n: Number(match[1]), day: match[2] as Weekday }
    }
  }
  if (byMonthDay !== undefined) {
    if (freq !== 'MONTHLY' || !/^([1-9]|[12]\d|3[01]|-1)$/.test(byMonthDay)) return null
    rule.monthDay = Number(byMonthDay)
  }
  return rule
}

const list = (items: string[]) => (items.length < 2 ? items.join('') : `${items.slice(0, -1).join(', ')} and ${items.at(-1)}`)

/** What follows "Weekly", "Monthly" or "Yearly": the days it falls on, from the rule or else the date. */
function onDays(rule: Rule, day: string): string {
  if (rule.freq === 'WEEKLY') {
    const days = rule.weekdays.length > 0 ? rule.weekdays : day ? [weekdayOf(day)] : []
    return days.length > 0 ? ` on ${list(days.map((d) => WEEKDAY_NAMES[d]))}` : ''
  }
  if (rule.freq === 'MONTHLY') {
    if (rule.nth) return ` on the ${NTH_NAMES[rule.nth.n]} ${WEEKDAY_NAMES[rule.nth.day]}`
    const date = rule.monthDay ?? (day ? utc(day).getUTCDate() : null)
    return date === null ? '' : date === -1 ? ' on the last day' : ` on day ${date}`
  }
  if (rule.freq === 'YEARLY' && day) return ` on ${utc(day).getUTCDate()} ${MONTHS[utc(day).getUTCMonth()]}`
  return ''
}

/**
 * A repeat as a sentence, '' for none. `anchor` is the task's due date, else its scheduled date, as
 * `YYYY-MM-DDTHH:mm[:ss]`. A rule that is not fully understood is shown as it is.
 */
export function describeRepeat(rule: string | null | undefined, anchor: string | null | undefined, from: RepeatFrom = 'Schedule'): string {
  const text = (rule ?? '').trim()
  if (!text) return ''
  const parsed = parseRule(text)
  if (!parsed) return `Custom: ${text}`

  const date = anchor ?? ''
  const { freq, interval, count, until } = parsed
  const { once, unit } = FREQS[freq]
  const subDaily = freq === 'MINUTELY' || freq === 'HOURLY'
  const named = parsed.weekdays.length > 0 || parsed.monthDay !== null || parsed.nth !== null

  let sentence: string
  if (from === 'Completion' && !named) sentence = `${interval} ${unit}${interval === 1 ? '' : 's'} after completion`
  else if (interval === 1 && parsed.weekdays.join() === 'MO,TU,WE,TH,FR') sentence = 'Every weekday'
  else sentence = (interval === 1 ? once : `Every ${interval} ${unit}s`) + onDays(parsed, date.slice(0, 10))

  // 00:00 and 23:59 mean the whole day.
  const time = timeOf(date).slice(0, 5)
  if (!subDaily && time && time !== '00:00' && time !== '23:59') sentence += ` at ${time}`
  if (from === 'Completion' && named) sentence += ', counted from completion'
  if (until) {
    const end = untilParts(until)!
    sentence += subDaily ? `, until ${shortDate(end.day)} ${end.time.slice(0, 5)}` : `, until ${shortDate(lastDay(end, date))}`
  }
  if (count !== null) sentence += count === 1 ? ', last time' : `, ${count} times left`
  return sentence
}

export type Unit = 'minutes' | 'hours' | 'days' | 'weeks' | 'months' | 'years'

const UNIT_FREQS: Record<Unit, Freq> = { minutes: 'MINUTELY', hours: 'HOURLY', days: 'DAILY', weeks: 'WEEKLY', months: 'MONTHLY', years: 'YEARLY' }
/** The most the controls take for "every" and "after … times". */
const MOST = 999

/** A task's two dates as stored, each `YYYY-MM-DDTHH:mm:ss` or `''`. */
export type LoadedDates = { due: string; scheduled: string }

/** The repeat as the controls hold it: what is typed stays typed, right or wrong, until it is checked. */
export type RepeatDraft = {
  mode: 'never' | 'controls' | 'text'
  /** The typed rule, in text mode. */
  text: string
  unit: Unit
  interval: string
  weekdays: Weekday[]
  monthly: 'same' | 'day' | 'weekday'
  /** 1 to 31, or -1 for the last day. */
  monthDay: number
  /** 1 to 4, or -1 for the last. */
  nth: number
  weekday: Weekday
  ends: 'never' | 'date' | 'count'
  /** `''` or `YYYY-MM-DD`: the last day included. */
  until: string
  count: string
  /** The task's dates as loaded. */
  dates: LoadedDates
  /** The stored UNTIL, reused while the end day is not changed. */
  kept: { day: string; value: string } | null
  /** Loaded as minutes or hours, so those units are offered. */
  subDaily: boolean
}

/** The date's own place in its month, to start the monthly choices from. */
export function monthPartsOf(anchor: string): Pick<RepeatDraft, 'monthDay' | 'nth' | 'weekday'> {
  if (!anchor) return { monthDay: 1, nth: 1, weekday: 'MO' }
  const day = anchor.slice(0, 10)
  const date = utc(day).getUTCDate()
  return { monthDay: date, nth: date > 28 ? -1 : Math.ceil(date / 7), weekday: weekdayOf(day) }
}

/** The controls for a stored rule; one they cannot say stays as typed text. */
export function draftOf(rule: string | null | undefined, due: string, scheduled = ''): RepeatDraft {
  const anchor = due || scheduled
  const blank: RepeatDraft = {
    mode: 'never',
    text: '',
    unit: 'weeks',
    interval: '1',
    weekdays: [],
    monthly: 'same',
    ...monthPartsOf(anchor),
    ends: 'never',
    until: '',
    count: '',
    dates: { due, scheduled },
    kept: null,
    subDaily: false,
  }
  const text = (rule ?? '').trim()
  if (!text) return blank
  const parsed = parseRule(text)
  if (!parsed || parsed.interval > MOST || (parsed.count ?? 0) > MOST) return { ...blank, mode: 'text', text }

  const unit = (Object.keys(UNIT_FREQS) as Unit[]).find((u) => UNIT_FREQS[u] === parsed.freq)!
  const subDaily = unit === 'minutes' || unit === 'hours'
  const draft: RepeatDraft = { ...blank, mode: 'controls', unit, subDaily, interval: String(parsed.interval), weekdays: parsed.weekdays }
  if (parsed.monthDay !== null) Object.assign(draft, { monthly: 'day', monthDay: parsed.monthDay })
  if (parsed.nth) Object.assign(draft, { monthly: 'weekday', nth: parsed.nth.n, weekday: parsed.nth.day })
  if (parsed.count !== null) Object.assign(draft, { ends: 'count', count: String(parsed.count) })
  if (parsed.until !== null) {
    const end = untilParts(parsed.until)!
    const day = subDaily ? end.day : lastDay(end, anchor)
    Object.assign(draft, { ends: 'date', until: day, kept: { day, value: parsed.until } })
  }
  return draft
}

/** The rule to send: null for a task that does not repeat. */
export function ruleOfDraft(draft: RepeatDraft): string | null {
  if (draft.mode === 'never') return null
  if (draft.mode === 'text') return draft.text.trim() || null
  const parts = [`FREQ=${UNIT_FREQS[draft.unit]}`]
  if (draft.interval.trim() !== '1') parts.push(`INTERVAL=${draft.interval.trim()}`)
  if (draft.unit === 'weeks' && draft.weekdays.length > 0)
    parts.push(`BYDAY=${WEEKDAYS.filter((day) => draft.weekdays.includes(day)).join(',')}`)
  if (draft.unit === 'months' && draft.monthly === 'day') parts.push(`BYMONTHDAY=${draft.monthDay}`)
  if (draft.unit === 'months' && draft.monthly === 'weekday') parts.push(`BYDAY=${draft.nth}${draft.weekday}`)
  if (draft.ends === 'count') parts.push(`COUNT=${draft.count.trim()}`)
  if (draft.ends === 'date') {
    // The end of the day, so that the day itself counts.
    parts.push(`UNTIL=${draft.kept?.day === draft.until ? draft.kept.value : `${draft.until.replaceAll('-', '')}T235959`}`)
  }
  return parts.join(';')
}

/** A quick pick: every one of the unit, on the date's own days, without an end. */
export function plainDraft(draft: RepeatDraft, unit: Unit): RepeatDraft {
  return { ...draft, mode: 'controls', unit, interval: '1', weekdays: [], monthly: 'same', ends: 'never', until: '', count: '' }
}

/**
 * The date a form's repeat counts from: its due day, else its scheduled day. As in a save, a date keeps
 * its own loaded time while its day is the same; a newly picked day gets the time the form gives it.
 */
export function anchorIn(dueDate: string, scheduledDate: string, loaded: LoadedDates): string {
  if (dueDate) return loaded.due.startsWith(dueDate) ? loaded.due : `${dueDate}T23:59:00`
  if (scheduledDate) return loaded.scheduled.startsWith(scheduledDate) ? loaded.scheduled : `${scheduledDate}T00:00:00`
  return ''
}

/** The day of the month, if it is one that some months do not have and so are skipped. */
export function skippedDay(draft: RepeatDraft, anchor: string): number | null {
  if (draft.mode !== 'controls' || draft.unit !== 'months' || draft.monthly === 'weekday') return null
  const date = draft.monthly === 'day' ? draft.monthDay : anchor ? utc(anchor.slice(0, 10)).getUTCDate() : 0
  return date >= 29 ? date : null
}

export const NEEDS_DATE = 'A repeating task needs a due or scheduled date.'

const inRange = (text: string) => (positive(text.trim()) ?? Infinity) <= MOST

export function validateRepeat(draft: RepeatDraft, anchor: string): string[] {
  if (draft.mode === 'never') return []
  if (draft.mode === 'text' && !draft.text.trim()) return ['Type a repeat rule, such as FREQ=WEEKLY;BYDAY=MO.']
  const problems: string[] = []
  if (!anchor) problems.push(NEEDS_DATE)
  if (draft.mode === 'text') return problems
  if (!inRange(draft.interval)) problems.push(`The repeat interval must be a whole number from 1 to ${MOST}.`)
  if (draft.ends === 'count' && !inRange(draft.count)) problems.push(`The number of times must be a whole number from 1 to ${MOST}.`)
  if (draft.ends === 'date') {
    // A stored end that has passed must not block saving other fields.
    const changed = draft.kept?.day !== draft.until || (draft.dates.due || draft.dates.scheduled).slice(0, 10) !== anchor.slice(0, 10)
    if (!draft.until) problems.push('Pick the date the repeat ends.')
    else if (anchor && changed && draft.until < anchor.slice(0, 10)) problems.push("The repeat cannot end before the task's date.")
  }
  return problems
}

/** What the repeat button reads. A missing date is said in its panel, so it does not hide the sentence. */
export function repeatSummary(draft: RepeatDraft, anchor: string, from: RepeatFrom): string {
  if (draft.mode === 'never') return 'Never'
  if (validateRepeat(draft, anchor).some((problem) => problem !== NEEDS_DATE)) return 'Check the repeat'
  return describeRepeat(ruleOfDraft(draft), anchor, from)
}
