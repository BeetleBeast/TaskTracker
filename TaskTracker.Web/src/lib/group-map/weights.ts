import { cardRows } from '../card-content'
import { withAncestors } from './regions'

/*
 * How much room each group needs: the open top-level tasks whose cards are its own. Done and Cancelled
 * tasks are not on the map, so they take none.
 */

type Parents = ReadonlyMap<number, number | null>

/**
 * The weight of each of `groups`, the drawn ones. `counts` are the API's open top-level counts, which
 * include every subgroup, so a parent's own weight is its count less those of its drawn subgroups: they
 * are laid out inside it with room of their own. Archived subgroups are not drawn, so their tasks stay in
 * it. A task in two subgroups is taken off twice, which makes the parent smaller, never below nothing.
 *
 * A group without a count (the request failed) gets the tasks of the `sample` directly in it, at most its
 * `taskCount`. `parentOf` is drawnParents() of all groups.
 */
export function groupWeights(
  groups: readonly { id: number; parentId: number | null; taskCount: number }[],
  counts: ReadonlyMap<number, number>,
  sample: readonly { groupIds: number[] }[],
  // The API cannot count the tasks with content, so their share of the sample stands for every group's.
  parentOf: Parents,
): Map<number, number> {
  const drawn = new Set(groups.map((g) => g.id))
  /** Sampled tasks per group: those drawn in it, and those drawn anywhere inside it. */
  const own = new Map<number, number>()
  const within = new Map<number, number>()
  const tally = (of: Map<number, number>, id: number) => of.set(id, (of.get(id) ?? 0) + 1)

  for (const { groupIds } of sample) {
    // An archived group counts as its nearest drawn ancestor.
    const direct = new Set(groupIds.map((id) => (drawn.has(id) ? id : parentOf.get(id))).filter((id) => id != null))
    const above = new Set([...direct].flatMap((id) => [...withAncestors([id], parentOf)].slice(1)))
    for (const id of direct) if (!above.has(id)) tally(own, id)
    for (const id of new Set([...direct, ...above])) tally(within, id)
  }

  const below = new Map<number, number>()
  for (const { id, parentId } of groups) {
    if (parentId !== null) below.set(parentId, (below.get(parentId) ?? 0) + (counts.get(id) ?? within.get(id) ?? 0))
  }

  const tall = sample.length === 0 ? 0 : sample.filter((t) => cardRows(t as object) === 2).length / sample.length

  return new Map(
    groups.map(({ id, taskCount }) => {
      const count = counts.get(id)
      const weight =
        count === undefined ? Math.min(taskCount, own.get(id) ?? 0) : Math.max(0, count - (below.get(id) ?? 0))
      // A tall card takes two slots.
      return [id, Math.round(weight * (1 + tall))]
    }),
  )
}
