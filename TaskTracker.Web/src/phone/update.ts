import { compareBundleVersions, compareNative } from './version'

/** What /app-update/latest.json says: the newest screens bundle, and the oldest installed app that can run it. */
export type Latest = { version: string; url: string; checksum: string; minNative: string }

export type UpdateResult = 'download' | 'needs-install' | 'none'

/** Only ever forward: a newer bundle, and only if the installed app is new enough for it. */
export function shouldUpdate(latest: Latest, running: string, native: string): UpdateResult {
  if (compareBundleVersions(latest.version, running) <= 0) return 'none'
  return compareNative(native, latest.minNative) < 0 ? 'needs-install' : 'download'
}

/**
 * Reads latest.json and, for a newer bundle, downloads it and sets it for the next start (never in the middle of
 * use). Anything that goes wrong means no update this time: the app keeps running what it has.
 */
export async function checkForUpdate(deps: {
  getLatest: () => Promise<Latest>
  running: string
  native: string
  download: (latest: Latest) => Promise<{ id: string }>
  next: (id: string) => Promise<void>
}): Promise<UpdateResult> {
  try {
    const latest = await deps.getLatest()
    const result = shouldUpdate(latest, deps.running, deps.native)
    if (result !== 'download') return result
    const { id } = await deps.download(latest)
    await deps.next(id)
    return 'download'
  } catch {
    return 'none'
  }
}
