import type { Group, Milestone, Task } from '../api/types'

export type Option = { id: number; label: string }

type NamedGroup = Pick<Group, 'id' | 'name' | 'parentId'>

/**
 * Select options for groups, labelled "Parent / Child" and sorted by label: names are only unique
 * under one parent, and cannot contain a slash.
 */
export function groupOptions(groups: readonly NamedGroup[]): Option[] {
  const byId = new Map(groups.map((g) => [g.id, g]))
  const path = (group: NamedGroup) => {
    const names: string[] = []
    const seen = new Set<number>()
    for (let g: NamedGroup | undefined = group; g && !seen.has(g.id); g = byId.get(g.parentId ?? NaN)) {
      names.unshift(g.name)
      seen.add(g.id)
    }
    return names.join(' / ')
  }
  return groups.map((g) => ({ id: g.id, label: path(g) })).sort((a, b) => a.label.localeCompare(b.label))
}

/** Select options for milestones, with the group's name: milestone names are only unique within one group. */
export function milestoneOptions(
  milestones: readonly Pick<Milestone, 'id' | 'name' | 'groupId'>[],
  groups: readonly NamedGroup[],
): Option[] {
  const labels = new Map(groupOptions(groups).map((o) => [o.id, o.label]))
  return milestones.map((m) => {
    const group = m.groupId === null ? undefined : labels.get(m.groupId)
    return { id: m.id, label: group ? `${m.name} (${group})` : m.name }
  })
}

/** The groups the task is directly in, for its card's mark. Ids that are not loaded are left out. */
export function groupsOf<G extends Pick<Group, 'id'>>(task: Pick<Task, 'groupIds'>, groups: readonly G[]): G[] {
  return groups.filter((g) => task.groupIds.includes(g.id))
}

/**
 * True if one of `groupIds` is `groupId` or is nested inside it, at any depth. A task in a
 * subgroup counts as being in the parent, as in the API's group filter.
 */
export function isInGroup(
  groupIds: readonly number[],
  groupId: number,
  groups: readonly Pick<Group, 'id' | 'parentId'>[],
): boolean {
  const parents = new Map(groups.map((g) => [g.id, g.parentId]))
  const seen = new Set<number>()
  return groupIds.some((start) => {
    // `seen` ends cycles; a parent that is not loaded ends the chain.
    for (let id: number | null | undefined = start; id != null && !seen.has(id); id = parents.get(id)) {
      if (id === groupId) return true
      seen.add(id)
    }
    return false
  })
}
