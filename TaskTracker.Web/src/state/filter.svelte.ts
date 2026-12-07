import { emptyFilter, type Filter } from '../lib/filter'

export const filter = $state<Filter>({ ...emptyFilter, statuses: [], groupIds: [] })

/** Takes out one part of the filter, as the × on its chip does. */
export function clearPart(part: 'statuses' | 'groupIds' | 'milestoneId' | 'due' | 'minPriority'): void {
  if (part === 'statuses' || part === 'groupIds') filter[part] = []
  else if (part === 'milestoneId') filter.milestoneId = null
  else if (part === 'minPriority') filter.minPriority = null
  else Object.assign(filter, { overdue: false, dueFrom: null, dueTo: null })
}

export function resetFilter(): void {
  Object.assign(filter, emptyFilter, { statuses: [], groupIds: [] })
}
