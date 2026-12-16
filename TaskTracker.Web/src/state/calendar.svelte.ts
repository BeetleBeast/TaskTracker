import { createFeedAddress, deleteFeed, getFeedStatus } from '../api/calendar'
import { api } from '../api/client'
import { t } from '../i18n'
import { reasonOf } from '../api/unwrap'
import type { FeedDates } from '../lib/calendar'
import { handleApiError } from './session.svelte'

/* The calendar feed: on or off, and the address made on this page. */

export const feed = $state({
  /** Null while not known. */
  enabled: null as boolean | null,
  createdAt: null as string | null,
  /** The address, which the server can't give again; '' when it was not made on this page. */
  url: '',
  dates: 'Both' as FeedDates,
  busy: false,
  loadFailed: false,
  /** Why the last change was refused. */
  problem: '',
})

/** Counts reads and changes, so that an answer that was overtaken is dropped. */
let latest = 0

export async function loadFeed(client = api): Promise<void> {
  const mine = ++latest
  try {
    const status = await getFeedStatus(client)
    if (mine !== latest) return
    // Switched off or replaced on another device: the address here no longer works.
    if (status.createdAt !== feed.createdAt) feed.url = ''
    feed.enabled = status.enabled
    feed.createdAt = status.createdAt
    feed.loadFailed = false
  } catch (e) {
    if (mine !== latest || handleApiError(e)) return
    console.error('Could not read the calendar feed.', e)
    feed.loadFailed = true
  }
}

async function change(failed: string, run: () => Promise<void>): Promise<void> {
  if (feed.busy) return
  feed.busy = true
  feed.problem = ''
  latest++
  try {
    await run()
    feed.loadFailed = false
  } catch (e) {
    if (!handleApiError(e)) {
      console.error(failed, e)
      feed.problem = [failed, reasonOf(e)].filter(Boolean).join(' ')
    }
  } finally {
    feed.busy = false
  }
}

export const newFeedAddress = (client = api) =>
  change(t.manage.addressFailed, async () => {
    const made = await createFeedAddress(client)
    feed.enabled = true
    feed.createdAt = made.createdAt
    feed.url = made.url
  })

export const switchFeedOff = (client = api) =>
  change(t.manage.switchOffFailed, async () => {
    await deleteFeed(client)
    feed.enabled = false
    feed.createdAt = null
    feed.url = ''
  })
