// A task's priority is 1 to 10, 10 the most important (as in the API). People see it as a band and
// the number, "High 9", instead of "P9", which reads as low to anyone used to P1 being the top.

export type PriorityBand = 'high' | 'medium' | 'low'

export const PRIORITY_BAND_LABELS: Record<PriorityBand, string> = { high: 'High', medium: 'Medium', low: 'Low' }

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
  { band: 'high', label: 'High', values: [10, 9, 8] },
  { band: 'medium', label: 'Medium', values: [7, 6, 5, 4] },
  { band: 'low', label: 'Low', values: [3, 2, 1] },
]

/** The Priority filter's choices: each asks for that priority or higher. */
export const PRIORITY_PRESETS: { label: string; min: number }[] = [
  { label: 'High', min: 8 },
  { label: 'Medium or higher', min: 4 },
  { label: 'Any priority set', min: 1 },
]

export function priorityFilterLabel(min: number | null): string {
  return PRIORITY_PRESETS.find((p) => p.min === min)?.label ?? ''
}
