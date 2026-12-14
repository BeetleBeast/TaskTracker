import type { Group, Milestone, Task } from '../api/types'
import type { Option } from './groups'

// What the screens offer in a shared project. The API enforces the same rules; these keep the choices it would
// refuse out of sight.

type Shareable = Pick<Group, 'id' | 'parentId' | 'shared'>
type Placed = Pick<Task, 'access' | 'groupIds'>

/** A task in your own list, shared or not. Otherwise it is in a project of someone else's. */
export const isMine = (task: Pick<Task, 'access'>): boolean => !task.access || task.access === 'owner'

export const canDelete = (task: Pick<Task, 'access'>): boolean => task.access !== 'member'

/** Whether the group, and what is in it, can be edited. */
export const canManage = (group: Pick<Group, 'shared'> | undefined): boolean => group?.shared?.role !== 'member'

/** A group of another account's project. */
const theirs = (group: Pick<Group, 'shared'> | undefined): boolean => !!group?.shared && group.shared.role !== 'owner'

/** The shared group a shared group belongs to: the highest one above it that is shared too. */
export function projectOf<G extends Shareable>(group: G, all: readonly G[]): G {
  const byId = new Map(all.map((g) => [g.id, g]))
  const seen = new Set<number>()
  let top = group
  for (;;) {
    const parent = byId.get(top.parentId ?? NaN)
    if (!parent?.shared || seen.has(parent.id)) return top
    seen.add(parent.id)
    top = parent
  }
}

/**
 * The groups a task can be put in. Your own task: yours. A task of another account: its project's groups, and your
 * own that nobody else is in, to file it under.
 */
export function offeredGroups<G extends Shareable>(task: Placed, all: readonly G[]): G[] {
  if (isMine(task)) return all.filter((g) => !theirs(g))
  const projects = new Set(
    all.filter((g) => theirs(g) && task.groupIds.includes(g.id)).map((g) => projectOf(g, all).id),
  )
  // A subtask need not be in a group itself: then the server says which of them fit.
  return all.filter((g) => !g.shared || (theirs(g) && (projects.size === 0 || projects.has(projectOf(g, all).id))))
}

/** The milestones a task can be aimed at, by the same rule. */
export function offeredMilestones<M extends Pick<Milestone, 'id' | 'groupId'>>(
  task: Placed,
  milestones: readonly M[],
  groups: readonly Shareable[],
): M[] {
  const byId = new Map(groups.map((g) => [g.id, g]))
  if (isMine(task)) return milestones.filter((m) => !theirs(byId.get(m.groupId ?? NaN)))
  const project = new Set(offeredGroups(task, groups).filter(theirs).map((g) => g.id))
  return milestones.filter((m) => m.groupId !== null && project.has(m.groupId as number))
}

/** Of the groups `group` could go inside, those the API will accept. */
export function parentsFor(group: Shareable, choices: readonly Option[], all: readonly Shareable[]): Option[] {
  const byId = new Map(all.map((g) => [g.id, g]))
  const project = group.shared ? projectOf(group, all).id : null
  return choices.filter(({ id }) => {
    const parent = byId.get(id)
    // A co-owner moves a subgroup within its project only.
    if (theirs(group)) return !!parent?.shared && projectOf(parent, all).id === project
    if (theirs(parent)) return false
    // A shared group can't go inside another shared project.
    return !(project === group.id && parent?.shared)
  })
}

export const privateTasks = (count: number): string => (count === 1 ? 'a private task' : `${count} private tasks`)
