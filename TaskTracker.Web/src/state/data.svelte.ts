import { api } from '../api/client'
import { listGroups } from '../api/groups'
import { listMilestones } from '../api/milestones'
import type { Group, Milestone } from '../api/types'
import { whenBack } from './health.svelte'
import { handleApiError } from './session.svelte'

export const data = $state({
  /** The groups that are not archived: the only ones shown or offered. */
  groups: [] as Group[],
  /** The rest. The map needs them to know where a task in one of them belongs. */
  archivedGroups: [] as Group[],
  milestones: [] as Milestone[],
  revision: 0,
  loading: false,
  /** Shown by the app until a load succeeds. */
  loadError: '',
})

/** Loads the groups and milestones every view needs. A 401 sends the user to sign in. */
export async function loadReference(client = api): Promise<void> {
  data.loading = true
  try {
    const [groups, milestones] = await Promise.all([listGroups(undefined, client), listMilestones(undefined, client)])
    data.groups = groups.filter((g) => !g.archived)
    data.archivedGroups = groups.filter((g) => g.archived)
    data.milestones = milestones
    data.loadError = ''
  } catch (e) {
    if (handleApiError(e)) return
    data.loadError = 'Could not load groups and milestones.'
    throw e
  } finally {
    data.loading = false
  }
}

/** Views refetch when the revision changes. */
export function bump(): void {
  data.revision++
}

whenBack(() => {
  bump()
  loadReference().catch((e) => console.warn('Still could not load groups and milestones.', e))
})
