import { t } from '../i18n'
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

/**
 * The names the Group filter shows. A bookmark can hold a group that has since been archived or
 * deleted, which the filter still narrows by, so those are named too. Nothing before any group loads.
 */
export function chosenGroupNames(ids: readonly number[], groups: readonly NamedGroup[], archived: readonly NamedGroup[]): string[] {
  if (groups.length === 0 && archived.length === 0) return []
  const options = groupOptions([...groups, ...archived]).filter((o) => ids.includes(o.id))
  const isArchived = (id: number) => archived.some((g) => g.id === id)
  const gone = ids.some((id) => !options.some((o) => o.id === id))
  return [
    ...options.filter((o) => !isArchived(o.id)).map((o) => o.label),
    ...options.filter((o) => isArchived(o.id)).map((o) => t.manage.archived(o.label)),
    ...(gone ? [t.manage.unknownGroup] : []),
  ]
}

/** The name the Milestone filter shows; '' without a choice or before any milestone loads. */
export function chosenMilestoneName(
  id: number | null,
  milestones: Parameters<typeof milestoneOptions>[0],
  groups: readonly NamedGroup[],
): string {
  if (id === null || milestones.length === 0) return ''
  return milestoneOptions(milestones, groups).find((o) => o.id === id)?.label ?? t.manage.unknownMilestone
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

/** One row of the group picker: a group under its parent, with every group nested inside it. */
export type GroupRow = { id: number; name: string; path: string; depth: number; inside: number[] }

/**
 * The groups as a tree, parents first and children by name under them. A group whose parent is
 * not loaded, or that sits in a parent loop, is shown at the top level.
 */
export function groupTree(groups: readonly NamedGroup[]): GroupRow[] {
  const byName = [...groups].sort((a, b) => a.name.localeCompare(b.name))
  const ids = new Set(groups.map((g) => g.id))
  const children = new Map<number | null, NamedGroup[]>()
  for (const g of byName) {
    const parent = g.parentId !== null && ids.has(g.parentId) && g.parentId !== g.id ? g.parentId : null
    children.set(parent, [...(children.get(parent) ?? []), g])
  }
  const rows: GroupRow[] = []
  const seen = new Set<number>()
  const visit = (g: NamedGroup, depth: number, parentPath: string): number[] => {
    seen.add(g.id)
    const path = parentPath ? `${parentPath} / ${g.name}` : g.name
    const row: GroupRow = { id: g.id, name: g.name, path, depth, inside: [] }
    rows.push(row)
    for (const child of children.get(g.id) ?? []) {
      if (!seen.has(child.id)) row.inside.push(child.id, ...visit(child, depth + 1, path))
    }
    return row.inside
  }
  for (const g of children.get(null) ?? []) visit(g, 0, '')
  // A loop has no top: start it at its first group by name.
  for (const g of byName) if (!seen.has(g.id)) visit(g, 0, '')
  return rows
}

/** The rows whose path holds `query`, ignoring case; all of them for an empty query. */
export function searchGroups(rows: readonly GroupRow[], query: string): GroupRow[] {
  const q = query.trim().toLocaleLowerCase()
  return q ? rows.filter((r) => r.path.toLocaleLowerCase().includes(q)) : [...rows]
}

/** A row's box: on when chosen, "some" when only groups inside it are. */
export function pickState(row: GroupRow, selected: readonly number[]): 'on' | 'some' | 'off' {
  if (selected.includes(row.id)) return 'on'
  return row.inside.some((id) => selected.includes(id)) ? 'some' : 'off'
}
