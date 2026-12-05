import { api } from './client'
import { unwrap } from './unwrap'

export const getFeedStatus = async (client = api) => unwrap(await client.GET('/api/calendar'))

/** Makes a new feed address. It is in this answer only; an earlier address stops working. */
export const createFeedAddress = async (client = api) => unwrap(await client.POST('/api/calendar/token'))

export async function deleteFeed(client = api): Promise<void> {
  const result = await client.DELETE('/api/calendar/token')
  // Nothing comes back from a delete that worked.
  if (!result.response.ok) unwrap(result)
}
