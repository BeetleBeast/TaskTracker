import type { OverlapHint } from './groups-layout'

/**
 * One hint per pair of groups that share tasks, weighted by how many of the tasks are directly in
 * both, with `a < b`, sorted by `a` then `b`.
 */
export function hintsFromTasks(tasks: { groupIds: number[] }[]): OverlapHint[] {
  const hints = new Map<string, OverlapHint>()
  for (const { groupIds } of tasks) {
    const ids = [...new Set(groupIds)].sort((a, b) => a - b)
    for (const [i, a] of ids.entries())
      for (const b of ids.slice(i + 1)) {
        const key = `${a},${b}`
        const hint = hints.get(key)
        if (hint) hint.weight++
        else hints.set(key, { a, b, weight: 1 })
      }
  }
  return [...hints.values()].sort((x, y) => x.a - y.a || x.b - y.b)
}
