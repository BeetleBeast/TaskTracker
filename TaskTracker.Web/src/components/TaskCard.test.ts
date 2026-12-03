import type { ComponentProps } from 'svelte'
import { render } from 'svelte/server'
import { describe, expect, it } from 'vitest'
import type { Group, Task } from '../api/types'
import { data } from '../state/data.svelte'
import { ui } from '../state/ui.svelte'
import TaskCard from './TaskCard.svelte'

// Server rendering: the markup only. Keys and clicks need a browser.

const task = { id: 1, title: 'Write it', status: 'ToDo', dueDate: null, priority: null, groupIds: [1, 2] } as Task
const groups = [
  { id: 1, name: 'coding' },
  { id: 2, name: 'home' },
] as Group[]
const noop = () => {}
const html = (props: Partial<ComponentProps<typeof TaskCard>> = {}) =>
  render(TaskCard, { props: { task, groups, ...props } }).body

describe('TaskCard', () => {
  it('is a focusable toggle button when it can be selected', () => {
    const body = html({ onselect: noop, selected: true })
    expect(body).toContain('role="button"')
    expect(body).toContain('tabindex="0"')
    expect(body).toContain('aria-pressed="true"')
    // A button element could not hold the remove buttons.
    expect(body).not.toContain('<button')
  })

  it('is plain content without a handler', () => {
    const body = html()
    expect(body).not.toContain('role="button"')
    expect(body).not.toContain('tabindex')
    expect(body).not.toContain('aria-pressed')
  })

  it('can be opened without being selectable', () => {
    const body = html({ onopen: noop })
    expect(body).toContain('role="button"')
    expect(body).not.toContain('aria-pressed')
  })

  it('has a remove button beside each mark, outside the clickable area', () => {
    const body = html({ size: 'full', onselect: noop, onremovegroup: noop })
    expect(body).toContain('aria-label="Remove from coding"')
    expect(body).toContain('aria-label="Remove from home"')
    // The card's own element is closed before the first of them.
    const card = body.indexOf('role="button"')
    const removals = body.indexOf('class="removals')
    expect(removals).toBeGreaterThan(card)
    const between = body.slice(body.lastIndexOf('<div', card), removals)
    expect(between.match(/<div/g)!.length).toBe(between.match(/<\/div>/g)!.length)
  })

  it('has no remove buttons where it shows no mark', () => {
    expect(html({ size: 'compact', onremovegroup: noop })).not.toContain('Remove from')
  })
})

describe('TaskCard under a highlighted group', () => {
  it('counts an archived subgroup as being in the group', () => {
    data.groups = [{ id: 7, name: 'work', parentId: null, archived: false } as Group]
    data.archivedGroups = [{ id: 1, name: 'old', parentId: 7, archived: true } as Group]
    ui.highlightGroupId = 7
    expect(html()).not.toContain('dimmed')
    ui.highlightGroupId = 8
    expect(html()).toContain('dimmed')
    ui.highlightGroupId = null
  })
})
