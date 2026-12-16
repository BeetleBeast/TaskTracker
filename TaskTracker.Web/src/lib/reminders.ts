import { t } from '../i18n'
import type { components } from '../api/schema'

/* Reminders as typed: an amount and a unit before the due or scheduled date. */

export type ReminderDto = components['schemas']['ReminderDto']
export type ReminderUnit = 'minutes' | 'hours' | 'days'
export type ReminderRow = { amount: string; unit: ReminderUnit; of: 'Due' | 'Scheduled' }

export const MAX_REMINDERS = 5
const MINUTES: Record<ReminderUnit, number> = { minutes: 1, hours: 60, days: 1440 }
const YEAR = 525600

export function reminderRows(dtos: readonly ReminderDto[] | null | undefined): ReminderRow[] {
  return (dtos ?? []).map(({ minutesBefore, of }) => {
    const m = minutesBefore ?? 0
    const unit: ReminderUnit = m > 0 && m % 1440 === 0 ? 'days' : m > 0 && m % 60 === 0 ? 'hours' : 'minutes'
    return { amount: String(m / MINUTES[unit]), unit, of: of ?? 'Due' }
  })
}

export const emptyReminder = (): ReminderRow => ({ amount: '1', unit: 'days', of: 'Due' })

const minutesOf = (row: ReminderRow) => Number(row.amount.trim()) * MINUTES[row.unit]

export const reminderDtos = (rows: readonly ReminderRow[]): ReminderDto[] =>
  rows.map((row) => ({ minutesBefore: minutesOf(row), of: row.of }))

export function validateReminders(rows: readonly ReminderRow[]): string[] {
  const problems: string[] = []
  if (rows.length > MAX_REMINDERS) problems.push(t.tasks.reminders.tooMany(MAX_REMINDERS))
  if (rows.some((row) => !/^\d+$/.test(row.amount.trim()))) problems.push(t.tasks.reminders.wholeNumber)
  else if (rows.some((row) => minutesOf(row) > YEAR)) problems.push(t.tasks.reminders.tooEarly)
  return problems
}

/** The same list, whatever the order it was typed in. */
export const reminderKey = (dtos: readonly ReminderDto[]): string =>
  dtos
    .map((d) => `${d.of ?? 'Due'}:${d.minutesBefore ?? 0}`)
    .sort()
    .join(',')

export function reminderLabel({ minutesBefore, of }: ReminderDto): string {
  const anchor = of === 'Scheduled' ? 'Scheduled' : 'Due'
  const [row] = reminderRows([{ minutesBefore }])
  if (row.amount === '0') return t.tasks.reminders.atTime(anchor)
  return t.tasks.reminders.before(Number(row.amount), row.unit, anchor)
}
