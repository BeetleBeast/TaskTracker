import { api, ifMatch } from './client'
import type { Milestone, NewMilestone } from './types'
import { unwrap } from './unwrap'

export async function listMilestones(
  query?: { groupId?: number; status?: ('Planned' | 'Active' | 'Reached')[] },
  client = api,
): Promise<Milestone[]> {
  return unwrap(await client.GET('/api/Milestones', { params: { query } }))
}

export async function createMilestone(body: NewMilestone, client = api): Promise<Milestone> {
  return unwrap(await client.POST('/api/Milestones', { body }))
}

export async function getMilestone(id: number, client = api): Promise<Milestone> {
  return unwrap(await client.GET('/api/Milestones/{id}', { params: { path: { id } } }))
}

/** The path and If-Match header of a write to one milestone. */
const writing = (milestone: Pick<Milestone, 'id' | 'version'>) => ({
  params: { path: { id: milestone.id }, header: ifMatch(milestone.version) },
})

/** Replaces every editable field: one left out of `body` is cleared. */
export async function updateMilestone(milestone: Pick<Milestone, 'id' | 'version'>, body: NewMilestone, client = api): Promise<Milestone> {
  return unwrap(await client.PUT('/api/Milestones/{id}', { ...writing(milestone), body }))
}

/** Refused (409) while something still depends on it. */
export async function deleteMilestone(milestone: Pick<Milestone, 'id' | 'version'>, client = api): Promise<void> {
  const result = await client.DELETE('/api/Milestones/{id}', writing(milestone))
  // Nothing comes back from a delete that worked.
  if (!result.response.ok) unwrap(result)
}

/** Marks it Reached. Its open tasks move to `moveOpenTasksTo`, or to the next milestone when that is null. */
export async function reachMilestone(
  milestone: Pick<Milestone, 'id' | 'version'>,
  moveOpenTasksTo: number | null,
  client = api,
): Promise<Milestone> {
  const body = moveOpenTasksTo === null ? undefined : { moveOpenTasksTo }
  return unwrap(await client.POST('/api/Milestones/{id}/reach', { ...writing(milestone), body }))
}
