import { t } from '../i18n'
import { formatDate } from '../i18n/format'
/* The days a date picker offers first, as YYYY-MM-DD in local time. */

export type DayPick = { label: string; date: string }

const iso = (d: Date) =>
  `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`

const plus = (d: Date, days: number) => new Date(d.getFullYear(), d.getMonth(), d.getDate() + days)

export function dayPicks(now: Date): DayPick[] {
  const day = now.getDay()
  const toFriday = (5 - day + 7) % 7 || 7
  const toMonday = (1 - day + 7) % 7 || 7
  return [
    { label: t.tasks.days.today, date: iso(now) },
    { label: t.tasks.days.tomorrow, date: iso(plus(now, 1)) },
    { label: t.tasks.days.friday, date: iso(plus(now, toFriday)) },
    { label: t.tasks.days.nextWeek, date: iso(plus(now, toMonday)) },
  ]
}

/** "Fri 12 Dec", with the year when it is not this one; `''` for no date. */
export function dayLabel(date: string, now = new Date()): string {
  if (!date) return ''
  const [y, m, d] = date.split('-').map(Number)
  const value = new Date(y, m - 1, d)
  const year = y === now.getFullYear() ? undefined : 'numeric'
  return formatDate(value, { weekday: 'short', day: 'numeric', month: 'short', year })
}
