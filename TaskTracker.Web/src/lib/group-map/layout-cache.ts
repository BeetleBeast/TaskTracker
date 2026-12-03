import type { Rect } from './geometry'

/*
 * The last layout, kept in this browser so that the groups stay put between visits. It is a
 * convenience only: a storage that is missing, blocked, full or holds something else never stops
 * the map.
 */

/** Change the number when the map lays out differently, so that old layouts are not used. */
const STORAGE_KEY = 'tasktracker.groupMap.layout.2'

/** The same for the same non-archived groups with the same parents, in any order. */
export function structureKey(groups: { id: number; parentId: number | null; archived?: boolean }[]): string {
  return groups
    .filter((g) => !g.archived)
    .sort((a, b) => a.id - b.id)
    .map((g) => `${g.id}:${g.parentId}`)
    .join()
}

// Reading localStorage itself throws where the browser blocks it, so this is called inside a try.
const browserStorage = (): Storage => globalThis.localStorage

const isRect = (entry: unknown): entry is [number, number, number, number, number] =>
  Array.isArray(entry) && entry.length === 5 && entry.every(Number.isFinite) && entry[3] > 0 && entry[4] > 0

/** The layout saved for `key`, or null when there is none to use. */
export function loadLayout(key: string, storage?: Storage): Map<number, Rect> | null {
  try {
    const saved: unknown = JSON.parse((storage ?? browserStorage()).getItem(STORAGE_KEY) ?? 'null')
    const { key: savedFor, rects } = (saved ?? {}) as { key?: unknown; rects?: unknown }
    if (savedFor !== key || !Array.isArray(rects) || !rects.every(isRect)) return null
    return new Map(rects.map(([id, x, y, w, h]) => [id, { x, y, w, h }]))
  } catch {
    return null
  }
}

/** Keeps the layout for `key`, in place of any other. */
export function saveLayout(key: string, rects: ReadonlyMap<number, Rect>, storage?: Storage): void {
  try {
    const entries = [...rects].map(([id, r]) => [id, r.x, r.y, r.w, r.h])
    ;(storage ?? browserStorage()).setItem(STORAGE_KEY, JSON.stringify({ key, rects: entries }))
  } catch {
    // The next visit lays out again.
  }
}

/** Whether `rects` has a rectangle for each of `ids` (which do not repeat) and for nothing else. */
export function coversExactly(rects: ReadonlyMap<number, Rect>, ids: number[]): boolean {
  return rects.size === ids.length && ids.every((id) => rects.has(id))
}
