import { api } from '../api/client'
import { listGroups } from '../api/groups'
import { listMilestones } from '../api/milestones'
import type { Group, Milestone } from '../api/types'
import { handleApiError } from './session.svelte'

export const data = $state({
  groups: [] as Group[],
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
    const [groups, milestones] = await Promise.all([listGroups({ archived: false }, client), listMilestones(undefined, client)])
    data.groups = groups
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
