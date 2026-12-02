import { api } from './client'
import type { Group, NewGroup } from './types'
import { unwrap } from './unwrap'

export async function listGroups(query?: { archived?: boolean }, client = api): Promise<Group[]> {
  return unwrap(await client.GET('/api/Groups', { params: { query } }))
}

export async function createGroup(body: NewGroup, client = api): Promise<Group> {
  return unwrap(await client.POST('/api/Groups', { body }))
}
