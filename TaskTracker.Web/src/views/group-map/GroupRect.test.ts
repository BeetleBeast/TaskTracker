import { render } from 'svelte/server'
import { describe, expect, it } from 'vitest'
import type { Group } from '../../api/types'
import type { Lod } from '../../lib/group-map/viewport'
import type { GroupStats } from '../../state/map.svelte'
import GroupRect from './GroupRect.svelte'

// Server rendering: the markup only. Zooming, fading and the pulse need a browser.

const group = { id: 1, name: 'coding', color: '#3366cc', activeMilestoneId: null } as Group
const rect = { x: 0, y: 0, w: 400, h: 300 }
const stats: GroupStats = { open: 12, overdue: 3, dueThisWeek: 2, waiting: 1, followUpDue: 0 }

/** The words on the group, without markup. */
function text(lod: Lod, more: Partial<{ group: Group | null; stats: GroupStats }> = {}) {
  const { body } = render(GroupRect, { props: { group, rect, stats, lod, ...more } })
  const words = body
    .replace(/<!--.*?-->/gs, '')
    .replace(/<[^>]*>/g, ' ')
    .replace(/\s+/g, ' ')
    .trim()
  return { body, words }
}

describe('a group in the overview', () => {
  it('is a button with the name, the open count and the overdue count', () => {
    const { body, words } = text('overview')
    expect(body).toContain('<button')
    expect(words).toBe('coding 12 open ! 3 overdue')
    expect(body).toContain('title="coding: 12 open, 3 overdue. Click to zoom in."')
  })

  it('says nothing about overdue tasks when there are none', () => {
    expect(text('overview', { stats: { ...stats, overdue: 0 } }).words).toBe('coding 12 open')
  })

  it('shows the name alone until the counts are in', () => {
    expect(text('overview', { stats: undefined }).words).toBe('coding')
  })

  it('counts the no group area too, saying when there may be more', () => {
    expect(text('overview', { group: null, stats: { ...stats, more: true } }).words).toBe('No group 12+ open ! 3+ overdue')
  })
})

describe('a group among cards', () => {
  it('keeps the no group count for the overview, the only place it is counted anew', () => {
    expect(text('compact', { group: null }).words).toBe('No group')
  })

  it('keeps its one-line label with every badge, and no button', () => {
    const { body, words } = text('compact')
    expect(body).not.toContain('<button')
    expect(body).not.toContain('Click to zoom in')
    expect(words).toBe('coding 12 open ! 3 overdue 1 waiting due 2 this week')
  })
})
