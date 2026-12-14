import { authFetch } from '../account/auth'
import { apiBase } from '../phone/config'
import { CLIENT_HEADER, clientId } from './client'

/**
 * The server's stream of "something changed". Read with fetch, not EventSource, which can't send the phone's token;
 * and without a time limit, unlike every other request.
 */
export const openEvents = (signal: AbortSignal): Promise<Response> =>
  authFetch()(`${apiBase}/api/events`, {
    signal,
    credentials: 'same-origin',
    headers: { Accept: 'text/event-stream', [CLIENT_HEADER]: clientId },
  })
