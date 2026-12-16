import { api, ifMatch } from './client'
import type { components } from './schema'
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

export type Members = components['schemas']['MembersResponse']

/** Who is in the project the group belongs to. */
export async function listMembers(id: number, client = api): Promise<Members> {
  return unwrap(await client.GET('/api/groups/{id}/members', { params: { path: { id } } }))
}

/** Usernames that could be added, for two or more letters of one. */
export async function findCandidates(id: number, search: string, client = api): Promise<string[]> {
  return unwrap(await client.GET('/api/groups/{id}/members/candidates', { params: { path: { id }, query: { search } } }))
}

/** The same before there is a group to add them to. */
export async function searchPeople(search: string, client = api): Promise<string[]> {
  return unwrap(await client.GET('/api/account/people', { params: { query: { search } } }))
}

/** Adds a person by username, or changes whether they are a co-owner. */
export async function setMember(id: number, body: { username: string; coOwner: boolean }, client = api): Promise<Members> {
  return unwrap(await client.PUT('/api/groups/{id}/members', { params: { path: { id } }, body }))
}

/** Removing yourself is leaving. */
export async function removeMember(id: number, memberId: string, client = api): Promise<void> {
  const result = await client.DELETE('/api/groups/{id}/members/{memberId}', { params: { path: { id, memberId } } })
  if (!result.response.ok) unwrap(result)
}

export async function handOver(id: number, memberId: string, client = api): Promise<void> {
  const result = await client.POST('/api/groups/{id}/owner', { params: { path: { id } }, body: { memberId } })
  if (!result.response.ok) unwrap(result)
}

/** The name others find you by; null before you choose one. */
export async function getUsername(client = api): Promise<string | null> {
  return unwrap(await client.GET('/api/account/username')).username ?? null
}

export async function setUsername(username: string, client = api): Promise<void> {
  unwrap(await client.PUT('/api/account/username', { body: { username } }))
}

/** Refused (409) while something still depends on it. */
export async function deleteGroup(group: Pick<Group, 'id' | 'version'>, client = api): Promise<void> {
  const result = await client.DELETE('/api/Groups/{id}', writing(group))
  // Nothing comes back from a delete that worked.
  if (!result.response.ok) unwrap(result)
}
