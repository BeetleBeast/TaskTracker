// The phone app's native side: over-the-air updates of the screens, and the "Add task" shortcut. In a browser
// (the preview) there is no native side, and all of this is skipped.

import { App } from '@capacitor/app'
import { Capacitor, CapacitorHttp } from '@capacitor/core'
import { CapacitorUpdater } from '@capgo/capacitor-updater'
import { about } from './about.svelte'
import { openAdd, phone } from './app-state.svelte'
import { backAction } from './back'
import { apiBase, bundleVersion } from './config'
import { sheetHistory } from './sheet-history'
import { REQUEST_TIMEOUT_MS } from './timeout'
import { checkForUpdate, type Latest, type UpdateResult } from './update'

const ADD_URL = 'tasktracker://add'

/** The version already downloaded and set for the next start, so a second check does not fetch it again. */
let pending: string | null = null

export async function startNative(): Promise<void> {
  if (!Capacitor.isNativePlatform()) return
  try {
    // First: tells the updater these screens started fine, or it rolls back to the previous ones.
    await CapacitorUpdater.notifyAppReady()
  } catch {
    // An older updater, or none: carry on.
  }
  try {
    about.shell = (await App.getInfo()).version
  } catch {
    about.shell = ''
  }

  const launch = await App.getLaunchUrl().catch(() => undefined)
  if (launch?.url) openFrom(launch.url)
  void App.addListener('appUrlOpen', ({ url }) => openFrom(url))

  // Android's Back, decided here: the WebView's own Back skips history entries added without a tap (a sheet opened
  // from the shortcut), so it would not close the sheet.
  void App.addListener('backButton', ({ canGoBack }) => {
    const action = backAction({ closedSheet: sheetHistory().closeTop(), tab: phone.tab, canGoBack })
    if (action === 'history') history.back()
    else if (action === 'week') phone.tab = 'week'
    else if (action === 'leave') void App.minimizeApp()
  })

  // Back in front: look for new screens again.
  void App.addListener('resume', () => void checkNow())
  void checkNow()
}

function openFrom(url: string) {
  if (!url.toLowerCase().startsWith(ADD_URL)) return
  if (phone.tab === 'all') phone.tab = 'week'
  openAdd()
}

/** Looks for newer screens; a newer bundle is downloaded and used from the next start. */
export async function checkNow(): Promise<UpdateResult | 'unavailable'> {
  if (!Capacitor.isNativePlatform()) return 'unavailable'
  if (about.checking) return 'none'
  about.checking = true
  try {
    let fetched: string | null = null
    const result = await checkForUpdate({
      getLatest,
      // The screens running now know their own version; one already set for the next start counts as running.
      running: pending ?? bundleVersion,
      native: about.shell || (await App.getInfo()).version,
      download: async (latest) => {
        const bundle = await CapacitorUpdater.download({ url: latest.url, version: latest.version, checksum: latest.checksum })
        fetched = latest.version
        return bundle
      },
      next: async (id) => void (await CapacitorUpdater.next({ id })),
    })
    if (result === 'download') pending = fetched
    phone.needsInstall = result === 'needs-install'
    about.result =
      result === 'download'
        ? 'New screens downloaded: they are used from the next start.'
        : result === 'needs-install'
          ? 'A new version of the app needs installing.'
          : 'Up to date.'
    return result
  } finally {
    about.checking = false
  }
}

async function getLatest(): Promise<Latest> {
  // Native HTTP: the update files are served before the API's CORS, and the phone's origin is not the server's.
  const response = await CapacitorHttp.get({
    url: `${apiBase}/app-update/latest.json`,
    headers: { 'Cache-Control': 'no-cache' },
    connectTimeout: REQUEST_TIMEOUT_MS,
    readTimeout: REQUEST_TIMEOUT_MS,
  })
  if (response.status !== 200) throw new Error(`latest.json: ${response.status}`)
  const body: unknown = typeof response.data === 'string' ? JSON.parse(response.data) : response.data
  const latest = body as Partial<Latest>
  if (!latest.version || !latest.url || !latest.checksum || !latest.minNative) throw new Error('latest.json is incomplete')
  return latest as Latest
}
