import type { Group, Milestone, NewGroup, NewMilestone } from '../api/types'
import { SWATCHES } from './colors'
import { validateGroup, validateMilestone } from './forms'
import { groupOptions, type Option } from './groups'

/* Editing, archiving, reaching and deleting groups and milestones: what the forms hold and send. */

export type GroupForm = { name: string; description: string; color: string; parentId: number | null }

export type MilestoneForm = {
  name: string
  description: string
  /** `YYYY-MM-DD`, or ''. */
  targetDate: string
  groupId: number | null
  /** 0 to 100, or null for progress counted from its tasks. */
  progressOverride: number | null
  finishTaskId: number | null
}

export function groupFormOf(g: Group): GroupForm {
  // The API answers colours in lower case; the picker finds its swatch by the exact text.
  const color = g.color ?? ''
  const swatch = SWATCHES.find((hex) => hex.toLowerCase() === color.toLowerCase())
  return { name: g.name, description: g.description ?? '', color: swatch ?? color, parentId: g.parentId }
}

/** The whole of a PUT: what it leaves out, the API clears. Links have no editor yet, so they go back as they are. */
export function groupUpdate(g: Group, form: GroupForm, archived = g.archived): NewGroup {
  return {
    name: form.name.trim(),
    description: form.description.trim() || null,
    color: form.color.trim() || null,
    parentId: form.parentId,
    links: g.links,
    archived,
  }
}

export const validateGroupEdit = (form: GroupForm): string[] => validateGroup(form)

export function milestoneFormOf(m: Milestone): MilestoneForm {
  return {
    name: m.name,
    description: m.description ?? '',
    targetDate: m.targetDate?.slice(0, 10) ?? '',
    groupId: m.groupId,
    progressOverride: m.progressOverride,
    finishTaskId: m.finishTaskId,
  }
}

/**
 * The whole of a PUT: what it leaves out, the API clears. Kind and status have no editor any more, so they go back
 * as they are, unless `status` takes a Reached milestone back.
 */
export function milestoneUpdate(m: Milestone, form: MilestoneForm, status: Milestone['status'] = m.status): NewMilestone {
  // The form holds the day only: a time the milestone already had stays while the day does.
  const sameDay = m.targetDate !== null && m.targetDate.slice(0, 10) === form.targetDate
  return {
    name: form.name.trim(),
    kind: m.kind,
    description: form.description.trim() || null,
    targetDate: sameDay ? m.targetDate : form.targetDate ? `${form.targetDate}T00:00:00` : null,
    status,
    groupId: form.groupId,
    progressOverride: form.progressOverride,
    finishTaskId: form.finishTaskId,
  }
}

export const validateMilestoneEdit = (form: MilestoneForm): string[] => validateMilestone(form)

/** The fields typed over the saved copy. */
export function changedFields<F extends object>(saved: F, form: F): (keyof F)[] {
  return (Object.keys(saved) as (keyof F)[]).filter((key) => saved[key] !== form[key])
}

/** `latest`, with what was typed over `base` put back on top. */
export function rebaseForm<F extends object>(base: F, typed: F, latest: F): F {
  const form = { ...latest }
  for (const key of changedFields(base, typed)) form[key] = typed[key]
  return form
}

/** Where `group` may be nested: not in itself or anything inside it, and not in an archived group it is not in already. */
export function parentChoices(group: Group, all: readonly Group[]): Option[] {
  const byId = new Map(all.map((g) => [g.id, g]))
  const isInside = (start: Group) => {
    const seen = new Set<number>()
    for (let g: Group | undefined = start; g && !seen.has(g.id); g = byId.get(g.parentId ?? NaN)) {
      if (g.id === group.id) return true
      seen.add(g.id)
    }
    return false
  }
  return groupOptions(all)
    .filter(({ id }) => {
      const g = byId.get(id)!
      return !isInside(g) && (!g.archived || id === group.parentId)
    })
    .map(({ id, label }) => ({ id, label: byId.get(id)!.archived ? `${label} (archived)` : label }))
}

const counted = (n: number, what: string) => `${n} ${what}${n === 1 ? '' : 's'}`

/** What stops `group` being deleted, as "2 subgroups"; empty when nothing known does. */
export function groupBlockers(group: Group, groups: readonly Group[], milestones: readonly Milestone[]): string[] {
  const subgroups = groups.filter((g) => g.parentId === group.id).length
  const inIt = milestones.filter((m) => m.groupId === group.id).length
  return [
    ...(subgroups ? [counted(subgroups, 'subgroup')] : []),
    ...(group.taskCount ? [counted(group.taskCount, 'task')] : []),
    ...(inIt ? [counted(inIt, 'milestone')] : []),
  ]
}

/** Where the open tasks of `milestone` may be moved when it is reached. */
export function moveChoices(milestone: Milestone, all: readonly Milestone[]): Milestone[] {
  return all.filter((m) => m.id !== milestone.id && m.status !== 'Reached')
}

/**
 * Where the API would move them by itself: the same group, not Reached, not dated before this one,
 * the earliest date (none last), then the lowest id.
 */
export function nextMilestone(milestone: Milestone, all: readonly Milestone[]): Milestone | undefined {
  // Dates are ISO text, which sorts by time; '~' sorts after every digit.
  const when = (m: Milestone) => m.targetDate ?? '~'
  return moveChoices(milestone, all)
    .filter((m) => m.groupId === milestone.groupId)
    .filter((m) => milestone.targetDate === null || m.targetDate === null || m.targetDate >= milestone.targetDate)
    .sort((a, b) => (when(a) < when(b) ? -1 : when(a) > when(b) ? 1 : a.id - b.id))[0]
}
