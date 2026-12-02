import { api } from './client'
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
