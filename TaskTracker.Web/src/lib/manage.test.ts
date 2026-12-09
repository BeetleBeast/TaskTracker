import { describe, expect, it } from 'vitest'
import type { Group, Milestone } from '../api/types'
import {
  changedFields,
  groupBlockers,
  groupFormOf,
  groupUpdate,
  milestoneFormOf,
  milestoneUpdate,
  moveChoices,
  nextMilestone,
  parentChoices,
  rebaseForm,
  validateGroupEdit,
  validateMilestoneEdit,
} from './manage'

const group = (id: number, name: string, extra: Partial<Group> = {}) =>
  ({ id, name, description: null, color: null, archived: false, parentId: null, links: [], taskCount: 0, version: '1', ...extra }) as Group

const milestone = (id: number, extra: Partial<Milestone> = {}) =>
  ({ id, name: `m${id}`, kind: null, description: null, targetDate: null, status: 'Planned', reachedAt: null, groupId: null, progressOverride: null, finishTaskId: null, version: '1', ...extra }) as Milestone

describe('groupUpdate', () => {
  it('sends every editable field, so that PUT clears none by leaving it out', () => {
    const links = [{ url: 'https://example.com', label: 'Docs', thumbnailUrl: null }]
    const g = group(1, 'Home', { description: 'The house', color: '#E69F00', parentId: 4, links, archived: true })
    expect(groupUpdate(g, groupFormOf(g))).toEqual({
      name: 'Home',
      description: 'The house',
      color: '#E69F00',
      parentId: 4,
      links,
      archived: true,
    })
  })

  it('sends empty fields as null, trims the name and takes an archived override', () => {
    const g = group(1, 'Home')
    const form = { ...groupFormOf(g), name: ' House ', description: '  ' }
    expect(groupUpdate(g, form, true)).toEqual({ name: 'House', description: null, color: null, parentId: null, links: [], archived: true })
  })
})

describe('groupFormOf', () => {
  it('spells a swatch as the picker does, since the API answers in lower case', () => {
    expect(groupFormOf(group(1, 'x', { color: '#e69f00' })).color).toBe('#E69F00')
    expect(groupFormOf(group(1, 'x', { color: '#123abc' })).color).toBe('#123abc')
  })
})

describe('validateGroupEdit', () => {
  it('wants a name without a slash', () => {
    expect(validateGroupEdit({ ...groupFormOf(group(1, 'x')), name: ' ' })).toEqual(['Give the group a name.'])
    expect(validateGroupEdit({ ...groupFormOf(group(1, 'x')), name: 'a/b' })).toEqual(['The group name cannot contain a slash.'])
  })
})

describe('parentChoices', () => {
  const home = group(1, 'Home')
  const garden = group(2, 'Garden', { parentId: 1 })
  const shed = group(3, 'Shed', { parentId: 2 })
  const work = group(4, 'Work')
  const old = group(5, 'Old', { archived: true })

  it('leaves out the group itself and everything inside it', () => {
    expect(parentChoices(garden, [home, garden, shed, work, old]).map((o) => o.label)).toEqual(['Home', 'Work'])
  })

  it('keeps the current parent on offer when it is archived, and says so', () => {
    const child = group(6, 'Child', { parentId: 5 })
    expect(parentChoices(child, [home, old, child]).map((o) => o.label)).toEqual(['Home', 'Old (archived)'])
  })
})

describe('groupBlockers', () => {
  it('is empty for a group with nothing directly in it', () => {
    expect(groupBlockers(group(1, 'Home'), [group(1, 'Home')], [milestone(1, { groupId: 2 })])).toEqual([])
  })

  it('counts subgroups, archived ones too, tasks and milestones', () => {
    const g = group(1, 'Home', { taskCount: 3 })
    const groups = [g, group(2, 'Garden', { parentId: 1 }), group(3, 'Loft', { parentId: 1, archived: true })]
    expect(groupBlockers(g, groups, [milestone(1, { groupId: 1 })])).toEqual(['2 subgroups', '3 tasks', '1 milestone'])
  })
})

describe('milestoneUpdate', () => {
  it('sends every editable field, and the kind and status the milestone already has', () => {
    const m = milestone(1, {
      kind: 'release',
      description: 'First',
      targetDate: '2026-12-09T00:00:00',
      status: 'Active',
      groupId: 2,
      progressOverride: 40,
      finishTaskId: 7,
    })
    expect(milestoneUpdate(m, milestoneFormOf(m))).toEqual({
      name: 'm1',
      kind: 'release',
      description: 'First',
      targetDate: '2026-12-09T00:00:00',
      status: 'Active',
      groupId: 2,
      progressOverride: 40,
      finishTaskId: 7,
    })
  })

  it('sends progress set by hand and the finish task from the form', () => {
    const m = milestone(1)
    const update = milestoneUpdate(m, { ...milestoneFormOf(m), progressOverride: 55, finishTaskId: 3 })
    expect(update.progressOverride).toBe(55)
    expect(update.finishTaskId).toBe(3)
  })

  it('keeps the time of a target date that was not changed', () => {
    const m = milestone(1, { targetDate: '2026-12-09T17:30:00' })
    expect(milestoneUpdate(m, milestoneFormOf(m)).targetDate).toBe('2026-12-09T17:30:00')
    expect(milestoneUpdate(m, { ...milestoneFormOf(m), targetDate: '2026-12-10' }).targetDate).toBe('2026-12-10T00:00:00')
    expect(milestoneUpdate(m, { ...milestoneFormOf(m), targetDate: '' }).targetDate).toBeNull()
  })

  it('keeps a Reached milestone Reached, unless it is taken back', () => {
    const m = milestone(1, { status: 'Reached' })
    expect(milestoneUpdate(m, milestoneFormOf(m)).status).toBe('Reached')
    expect(milestoneUpdate(m, milestoneFormOf(m), 'Planned').status).toBe('Planned')
  })

  it('wants a name', () => {
    expect(validateMilestoneEdit({ ...milestoneFormOf(milestone(1)), name: '' })).toEqual(['Give the milestone a name.'])
  })
})

describe('changedFields and rebaseForm', () => {
  const base = group(1, 'Home')

  it('names what was typed over the saved copy', () => {
    expect(changedFields(groupFormOf(base), groupFormOf(base))).toEqual([])
    expect(changedFields(groupFormOf(base), { ...groupFormOf(base), name: 'House' })).toEqual(['name'])
  })

  it('shows the newer copy with the typed fields on top', () => {
    const typed = { ...groupFormOf(base), name: 'House' }
    const newer = group(1, 'Home 2', { description: 'theirs', version: '2' })
    expect(rebaseForm(groupFormOf(base), typed, groupFormOf(newer))).toEqual({ ...groupFormOf(newer), name: 'House' })
  })
})

describe('nextMilestone', () => {
  const current = milestone(1, { groupId: 7, targetDate: '2026-12-10T00:00:00' })

  it('is the earliest one of the same group that is not Reached and not dated before this one', () => {
    const all = [
      current,
      milestone(2, { groupId: 7, targetDate: '2026-12-01T00:00:00' }),
      milestone(3, { groupId: 7 }),
      milestone(4, { groupId: 7, targetDate: '2027-01-01T00:00:00' }),
      milestone(5, { groupId: 7, targetDate: '2026-12-20T00:00:00', status: 'Reached' }),
      milestone(6, { groupId: 8, targetDate: '2026-12-11T00:00:00' }),
    ]
    expect(nextMilestone(current, all)?.id).toBe(4)
    expect(nextMilestone(current, all.filter((m) => m.id !== 4))?.id).toBe(3)
    expect(nextMilestone(current, all.filter((m) => m.id !== 4 && m.id !== 3))).toBeUndefined()
  })

  it('takes the lowest id among equals', () => {
    const m = milestone(1)
    expect(nextMilestone(m, [m, milestone(9), milestone(3)])?.id).toBe(3)
  })
})

describe('moveChoices', () => {
  it('offers every other milestone that is not Reached', () => {
    const m = milestone(1)
    expect(moveChoices(m, [m, milestone(2, { groupId: 5 }), milestone(3, { status: 'Reached' })]).map((c) => c.id)).toEqual([2])
  })
})
