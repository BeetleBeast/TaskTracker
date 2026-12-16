import { t } from '../i18n'
import type { Milestone, Task } from '../api/types'
import { dayLabel } from './day-picks'
import { localDate } from './dashboard'
import { daysBetween } from './week'

/* What a milestone's row and the timeline show: its progress, where it should be by now, and where it is heading. */

export type Progress = { percent: number; manual: boolean; done: number; total: number }

/** Reached is 100. Otherwise the value set by hand, or the share of its tasks that are done (cancelled ones left out). */
export function progressOf(m: Milestone): Progress {
  const total = m.done + m.open
  const manual = m.progressOverride !== null
  if (m.status === 'Reached') return { percent: 100, manual, done: m.done, total }
  const percent = manual ? m.progressOverride! : total === 0 ? 0 : Math.round((m.done / total) * 100)
  return { percent, manual, done: m.done, total }
}

const time = (value: string) => new Date(value).getTime()

/**
 * Where progress should be today, on a straight line from when the target date was set to the target date. Null
 * without either date.
 */
export function paceOf(m: Milestone, today: Date): number | null {
  if (!m.targetDate || !m.targetSetAt) return null
  const start = time(m.targetSetAt)
  const end = time(m.targetDate)
  if (end <= start) return 100
  const share = (today.getTime() - start) / (end - start)
  return Math.round(Math.min(1, Math.max(0, share)) * 100)
}

export type Note = { text: string; late: boolean }

/**
 * How the milestone is doing. From its tasks: when it lands at the pace of the last two weeks, against its target.
 * Set by hand: whether it is ahead of the pace line. Null when there is nothing to tell.
 */
export function forecastNote(m: Milestone, today: Date): Note | null {
  if (m.status === 'Reached') return null
  if (m.progressOverride !== null) {
    const pace = paceOf(m, today)
    if (pace === null) return null
    return m.progressOverride >= pace ? { text: t.manage.onPace, late: false } : { text: t.manage.behind, late: true }
  }
  if (!m.forecastDate) return null
  const forecast = m.forecastDate.slice(0, 10)
  if (!m.targetDate) return { text: t.manage.atThisPace(dayLabel(forecast, today)), late: false }
  const late = daysBetween(m.targetDate.slice(0, 10), forecast)
  if (late <= 0) return { text: t.manage.onPace, late: false }
  return { text: t.manage.paceLate(dayLabel(forecast, today), late), late: true }
}

export type TimelineItem = { id: number; x: number; percent: number; forecastX: number | null; undated: boolean }

export type Timeline = { start: string; end: string; todayX: number; items: TimelineItem[] }

/** The dated part of the strip runs from 0 to this; the undated milestones sit after a gap. */
export const DATED_END = 0.86
const UNDATED_AT = 0.94

const addDays = (day: string, n: number) => {
  const [y, m, d] = day.split('-').map(Number)
  return localDate(new Date(y, m - 1, d + n))
}

/**
 * The strip of milestones: from the Monday of this week to the last target date (two weeks at least), each milestone
 * placed on its date (0 to DATED_END), and a late forecast placed where it lands. Undated ones go at the end.
 */
export function timeline(milestones: readonly Milestone[], today: Date): Timeline {
  const day = localDate(today)
  const weekday = (today.getDay() + 6) % 7
  const start = addDays(day, -weekday)
  const dates = milestones.flatMap((m) => (m.targetDate ? [m.targetDate.slice(0, 10)] : []))
  const end = [addDays(start, 14), ...dates].reduce((a, b) => (b > a ? b : a))
  const span = daysBetween(start, end)
  const at = (date: string) => (Math.min(span, Math.max(0, daysBetween(start, date))) / span) * DATED_END

  const items = milestones.map((m): TimelineItem => {
    const percent = progressOf(m).percent
    if (!m.targetDate) return { id: m.id, x: UNDATED_AT, percent, forecastX: null, undated: true }
    const target = m.targetDate.slice(0, 10)
    const forecast = m.progressOverride === null && m.forecastDate ? m.forecastDate.slice(0, 10) : null
    return { id: m.id, x: at(target), percent, forecastX: forecast && forecast > target ? at(forecast) : null, undated: false }
  })
  return { start, end, todayX: at(day), items }
}

/**
 * The open milestones whose finish task is among `tasks`: completing those may have to wait for the milestone's
 * other open tasks. Which ones those are is read fresh before asking.
 */
export function finishHolds(tasks: readonly Pick<Task, 'id'>[], milestones: readonly Milestone[]): Milestone[] {
  const ids = new Set(tasks.map((t) => t.id))
  return milestones.filter((m) => m.status !== 'Reached' && m.finishTaskId !== null && ids.has(m.finishTaskId))
}
