// Versions of the phone app's screens (the bundle) and of its native shell (the APK). A bundle's version is the time
// it was built, in UTC, so that versions can be put in order: the app only ever moves to a newer one.

const pad = (n: number) => String(n).padStart(2, '0')

/** `yyyyMMdd.HHmm` in UTC, e.g. 20261210.1432. */
export function bundleVersionAt(date: Date): string {
  return `${date.getUTCFullYear()}${pad(date.getUTCMonth() + 1)}${pad(date.getUTCDate())}.${pad(date.getUTCHours())}${pad(date.getUTCMinutes())}`
}

/** Below 0 when `a` is older than `b`. Both are bundle versions: the same width, so the text order is the time order. */
export function compareBundleVersions(a: string, b: string): number {
  return a < b ? -1 : a > b ? 1 : 0
}

/** Below 0 when native version `a` is older than `b`: dotted numbers, compared number by number (0.0.10 is after 0.0.9). */
export function compareNative(a: string, b: string): number {
  const x = a.split('.').map(Number)
  const y = b.split('.').map(Number)
  for (let i = 0; i < Math.max(x.length, y.length); i++) {
    const d = (x[i] ?? 0) - (y[i] ?? 0)
    if (d !== 0) return Math.sign(d)
  }
  return 0
}
