import { t } from '../i18n'
import type { Milestone, Task } from '../api/types'

/** The most lines a card grows by to show what is in a task. */
export const EXTRA_LINES = 3

/** What a card shows besides its title and date. `''` means none. */
export type CardContent = {
  description: string
  /** How many of the extra lines the description may take. */
  descriptionLines: 2 | 3
  /** Place, tags, links and who or what the task waits on, on one line. */
  info: string
}

type Source = Partial<Pick<Task, 'description' | 'tags' | 'links' | 'waitingOn' | 'location'>>

/** How many map slots high the task's card is. */
export const cardRows = (task: Source): 1 | 2 => (cardContent(task) ? 2 : 1)

/**
 * Whether a map card shows its content: only at full zoom, and only in two slots. In one slot the
 * content would push the title out of the card.
 */
export const showsContent = (lod: 'chip' | 'compact' | 'full', rows: 1 | 2): boolean =>
  lod === 'full' && rows === 2

/** Null for a task with nothing to show: its card stays the normal size. */
export function cardContent(task: Source): CardContent | null {
  const description = (task.description ?? '').replace(/\s+/g, ' ').trim()
  const links = task.links?.length ?? 0
  const info = [
    task.location ? t.tasks.card.at(task.location) : '',
    (task.tags ?? []).map((tag) => `#${tag}`).join(' '),
    links === 0 ? '' : t.tasks.card.links(links),
    task.waitingOn ? t.tasks.card.waitingOn(task.waitingOn) : '',
  ]
    .filter(Boolean)
    .join(' · ')
  if (!description && !info) return null
  return { description, descriptionLines: info ? 2 : 3, info }
}

/** "⚑ v1.0 · waits on 3" on the card of a task that finishes an open milestone, or "⚑ v1.0" when it is ready. */
export function finishBadge(
  task: Pick<Task, 'id'>,
  milestones: readonly Pick<Milestone, 'name' | 'finishTaskId' | 'openBesideFinish' | 'status'>[],
): string | null {
  const m = milestones.find((m) => m.finishTaskId === task.id && m.status !== 'Reached')
  if (!m) return null
  return m.openBesideFinish > 0 ? t.tasks.card.finishWaits(m.name, m.openBesideFinish) : `⚑ ${m.name}`
}
