import { t } from '../i18n'
import type { Group, Milestone, Task } from '../api/types'
import type { Option } from './groups'

// What the screens offer in a shared project. The API enforces the same rules; these keep the choices it would
// refuse out of sight.

type Shareable = Pick<Group, 'id' | 'parentId' | 'shared'>
type Placed = Pick<Task, 'access' | 'groupIds' | 'projectIds'>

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
 * The groups a task can be put in. Your own task: yours. A task of another account: the groups of the project it is
 * in (`projectIds`, which a subtask in no group of its own has too), and your own that nobody else is in, to file it
 * under.
 */
export function offeredGroups<G extends Shareable>(task: Placed, all: readonly G[]): G[] {
  if (isMine(task)) return all.filter((g) => !theirs(g))
  const projects = new Set(task.projectIds)
  return all.filter((g) => !g.shared || (theirs(g) && projects.has(projectOf(g, all).id)))
}

/** The ids of the groups every one of these tasks can be put in; all of them for no tasks. */
export function offeredToAll<G extends Shareable>(tasks: readonly Placed[], all: readonly G[]): Set<number> {
  const each = tasks.map((task) => new Set(offeredGroups(task, all).map((g) => g.id)))
  return new Set(all.filter((g) => each.every((ids) => ids.has(g.id))).map((g) => g.id))
}

/** A task being made, as these rules see it: a group of another account's project puts it there. */
export function newTask(groupIds: number[], all: readonly Shareable[]): Placed {
  const chosen = all.find((g) => theirs(g) && groupIds.includes(g.id))
  return chosen
    ? { access: 'member', groupIds, projectIds: [projectOf(chosen, all).id] }
    : { groupIds, projectIds: [] }
}

/** The groups a task being made can be in, given those already chosen. */
export function groupsForNew<G extends Shareable>(groupIds: number[], all: readonly G[]): G[] {
  const task = newTask(groupIds, all)
  // With nothing shared chosen it may still become anyone's.
  const decided = all.some((g) => !!g.shared && groupIds.includes(g.id))
  return decided ? offeredGroups(task, all) : [...all]
}

/** Whether `task` may wait for `other`: both yours, or both of the same other account. */
export function sameOwner(task: Placed, other: Placed, all: readonly Shareable[]): boolean {
  if (isMine(task)) return isMine(other)
  const owner = ({ projectIds }: Placed) => all.find((g) => projectIds?.includes(g.id))?.shared?.ownerName
  return !isMine(other) && owner(task) === owner(other)
}

/**
 * Of `choices`, those the open tasks of `milestone` may move to: within its project when that is another account's,
 * and otherwise your own.
 */
export function moveTargets<M extends Pick<Milestone, 'groupId'>>(
  milestone: Pick<Milestone, 'groupId'>,
  choices: readonly M[],
  groups: readonly Shareable[],
): M[] {
  const byId = new Map(groups.map((g) => [g.id, g]))
  const groupOf = (m: Pick<Milestone, 'groupId'>) => byId.get(m.groupId ?? NaN)
  const from = groupOf(milestone)
  if (!from || !theirs(from)) return choices.filter((m) => !theirs(groupOf(m)))
  const project = projectOf(from, groups).id
  return choices.filter((m) => {
    const group = groupOf(m)
    return !!group && theirs(group) && projectOf(group, groups).id === project
  })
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

export const privateTasks = (count: number): string => t.tasks.facts.privateTasks(count)
