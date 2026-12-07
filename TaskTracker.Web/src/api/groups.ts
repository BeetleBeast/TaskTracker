import { api, ifMatch } from './client'
import type { Group, NewGroup } from './types'
import { unwrap } from './unwrap'

export async function listGroups(query?: { archived?: boolean }, client = api): Promise<Group[]> {
  return unwrap(await client.GET('/api/Groups', { params: { query } }))
}

export async function createGroup(body: NewGroup, client = api): Promise<Group> {
  return unwrap(await client.POST('/api/Groups', { body }))
}

export async function getGroup(id: number, client = api): Promise<Group> {
  return unwrap(await client.GET('/api/Groups/{id}', { params: { path: { id } } }))
}

/** The path and If-Match header of a write to one group. */
const writing = (group: Pick<Group, 'id' | 'version'>) => ({
  params: { path: { id: group.id }, header: ifMatch(group.version) },
})

/** Replaces every editable field: one left out of `body` is cleared. */
export async function updateGroup(group: Pick<Group, 'id' | 'version'>, body: NewGroup, client = api): Promise<Group> {
  return unwrap(await client.PUT('/api/Groups/{id}', { ...writing(group), body }))
}

/** Refused (409) while something still depends on it. */
export async function deleteGroup(group: Pick<Group, 'id' | 'version'>, client = api): Promise<void> {
  const result = await client.DELETE('/api/Groups/{id}', writing(group))
  // Nothing comes back from a delete that worked.
  if (!result.response.ok) unwrap(result)
}
