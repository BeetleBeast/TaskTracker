// Small per-browser preferences, such as the theme. Reading or writing localStorage throws where the
// browser blocks it (private windows, blocked site data); the app then works with the default.

const PREFIX = 'tasktracker.'

export function readStored<T extends string>(key: string, allowed: readonly T[], fallback: T, storage = () => globalThis.localStorage): T {
  try {
    const value = storage()?.getItem(PREFIX + key)
    return allowed.find((a) => a === value) ?? fallback
  } catch {
    return fallback
  }
}

export function writeStored(key: string, value: string, storage = () => globalThis.localStorage): void {
  try {
    storage()?.setItem(PREFIX + key, value)
  } catch {
    // Not kept: the choice still holds until the page is reloaded.
  }
}
