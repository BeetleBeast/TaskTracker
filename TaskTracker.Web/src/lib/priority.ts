import { t } from '../i18n'

// A task's priority is 1 to 10, 10 the most important (as in the API). People see it as a band and
// the number, "High 9", instead of "P9", which reads as low to anyone used to P1 being the top.

export type PriorityBand = 'high' | 'medium' | 'low'

export const PRIORITY_BAND_LABELS: Record<PriorityBand, string> = t.tasks.priority.bands

export function priorityBand(priority: number): PriorityBand {
  if (priority >= 8) return 'high'
  if (priority >= 4) return 'medium'
  return 'low'
}

export function priorityLabel(priority: number): string {
  return `${PRIORITY_BAND_LABELS[priorityBand(priority)]} ${priority}`
}

/** The bands with their numbers, most important first: for pickers. */
export const PRIORITY_BANDS: { band: PriorityBand; label: string; values: number[] }[] = [
  { band: 'high', label: PRIORITY_BAND_LABELS.high, values: [10, 9, 8] },
  { band: 'medium', label: PRIORITY_BAND_LABELS.medium, values: [7, 6, 5, 4] },
  { band: 'low', label: PRIORITY_BAND_LABELS.low, values: [3, 2, 1] },
]

/** The Priority filter's choices: each asks for that priority or higher. */
export const PRIORITY_PRESETS: { label: string; min: number }[] = [
  { label: PRIORITY_BAND_LABELS.high, min: 8 },
  { label: t.tasks.priority.mediumUp, min: 4 },
  { label: t.tasks.priority.any, min: 1 },
]

export function priorityFilterLabel(min: number | null): string {
  return PRIORITY_PRESETS.find((p) => p.min === min)?.label ?? ''
}
