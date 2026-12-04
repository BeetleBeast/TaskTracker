// The filter as part of the page's address, `#/board?status=ToDo&due=week`, so that a filtered view
// survives a reload and can be bookmarked.

import type { Status } from '../api/types'
import { localDate } from './dashboard'
import { duePresets, emptyFilter, type Filter } from './filter'
import { PRIORITY_PRESETS } from './priority'
import { ALL_STATUSES } from './status'
import { viewHash, type View } from './view'

/** The Due presets by their names in the address, in the order duePresets lists them. */
const DUE_NAMES = ['overdue', 'week', '30days']

/** The largest id the API can take. */
const MAX_ID = 2_147_483_647

/** The filter as the address's query, without the `?`; '' while nothing is set. */
function queryOf(f: Filter, today: Date): string {
  const query = new URLSearchParams()
  const search = f.search.trim()
  if (search) query.set('q', search)
  if (f.statuses.length > 0) query.set('status', f.statuses.join(','))
  if (f.groupIds.length > 0) query.set('group', f.groupIds.join(','))
  if (f.milestoneId !== null) query.set('milestone', String(f.milestoneId))

  // A preset goes by its name, not its dates: "Due this week" bookmarked stays this week.
  const preset = duePresets(today).findIndex(
    ({ set }) => set.overdue === f.overdue && set.dueFrom === f.dueFrom && set.dueTo === f.dueTo,
  )
  if (preset >= 0) query.set('due', DUE_NAMES[preset])
  else {
    if (f.dueFrom) query.set('from', f.dueFrom)
    if (f.dueTo) query.set('to', f.dueTo)
    if (f.overdue) query.set('overdue', '1')
  }

  if (f.minPriority !== null) query.set('priority', String(f.minPriority))
  // A comma needs no escaping in a query, and the lists are easier to read with it.
  return query.toString().replaceAll('%2C', ',')
}

export function addressOf(view: View, f: Filter, today = new Date()): string {
  const query = queryOf(f, today)
  return query ? `${viewHash(view)}?${query}` : viewHash(view)
}

function idIn(text: string): number | null {
  const id = /^[1-9]\d*$/.test(text) ? Number(text) : 0
  return id > 0 && id <= MAX_ID ? id : null
}

/** A real day written `YYYY-MM-DD`, or null. */
function dayIn(text: string | null): string | null {
  const parts = text?.match(/^(\d{4})-(\d{2})-(\d{2})$/)
  if (!parts) return null
  const [, y, m, d] = parts.map(Number)
  return localDate(new Date(y, m - 1, d)) === text ? text : null
}

/**
 * The filter an address asks for. An address can be typed or out of date, so whatever the filter could
 * not have written is left out: the API would refuse some of it.
 */
export function filterFromAddress(hash: string, today = new Date()): Filter {
  const at = hash.indexOf('?')
  const query = new URLSearchParams(at < 0 ? '' : hash.slice(at + 1))
  const list = (name: string) => query.get(name)?.split(',') ?? []

  const statuses = [...new Set(list('status'))].filter((s): s is Status => (ALL_STATUSES as readonly string[]).includes(s))
  const groupIds = [...new Set(list('group').map(idIn))].filter((id) => id !== null)
  const named = duePresets(today)[DUE_NAMES.indexOf(query.get('due') ?? '')]?.set
  const due = named ?? { dueFrom: dayIn(query.get('from')), dueTo: dayIn(query.get('to')), overdue: query.get('overdue') === '1' }
  const priority = PRIORITY_PRESETS.find((p) => String(p.min) === query.get('priority'))

  return {
    ...emptyFilter,
    search: query.get('q') ?? '',
    statuses,
    groupIds,
    milestoneId: idIn(query.get('milestone') ?? ''),
    ...due,
    minPriority: priority?.min ?? null,
  }
}
