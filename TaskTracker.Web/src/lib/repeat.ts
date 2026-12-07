/* Repeat rules as the owner picks them: a few plain ones, or an iCalendar RRULE typed out. */

export const REPEAT_CHOICES = ['Never', 'Daily', 'Weekly', 'Monthly', 'Yearly', 'Custom'] as const
export type RepeatChoice = (typeof REPEAT_CHOICES)[number]

const PLAIN: Record<string, RepeatChoice> = {
  'FREQ=DAILY': 'Daily',
  'FREQ=WEEKLY': 'Weekly',
  'FREQ=MONTHLY': 'Monthly',
  'FREQ=YEARLY': 'Yearly',
}

const SENTENCES: Partial<Record<RepeatChoice, string>> = {
  Daily: 'Every day',
  Weekly: 'Every week',
  Monthly: 'Every month',
  Yearly: 'Every year',
}

export function repeatChoice(rule: string | null | undefined): RepeatChoice {
  const text = (rule ?? '').trim()
  if (!text) return 'Never'
  return PLAIN[text.toUpperCase()] ?? 'Custom'
}

/** The rule to send: null for a task that does not repeat. */
export function ruleOf(choice: RepeatChoice, custom: string): string | null {
  if (choice === 'Never') return null
  if (choice === 'Custom') return custom.trim() || null
  return `FREQ=${choice.toUpperCase()}`
}

export function repeatLabel(rule: string | null | undefined): string {
  const choice = repeatChoice(rule)
  return choice === 'Never' ? 'Never' : (SENTENCES[choice] ?? (rule ?? '').trim())
}
