import { emptyFilter, type Filter } from '../lib/filter'

export const filter = $state<Filter>({ ...emptyFilter, statuses: [], groupIds: [] })

export function resetFilter(): void {
  Object.assign(filter, emptyFilter, { statuses: [], groupIds: [] })
}
