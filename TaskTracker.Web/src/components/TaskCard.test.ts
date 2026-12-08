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

describe('TaskCard with content to show', () => {
  const full = { ...task, description: 'Ask about the quote', tags: ['phone'], links: [] } as Task

  it('shows the description and the info line, at most as many lines as there is room for', () => {
    const body = html({ task: full })
    expect(body).toContain('Ask about the quote')
    expect(body).toContain('#phone')
    expect(body).toContain('--lines: 2')
  })

  it('shows neither for a card with only a title, as a chip, or when told not to', () => {
    expect(html()).not.toContain('description')
    expect(html({ task: full, size: 'chip' })).not.toContain('Ask about')
    expect(html({ task: full, showContent: false })).not.toContain('Ask about')
  })

  it('shows the group mark on a compact card', () => {
    expect(html({ size: 'compact' })).toContain('coding')
    expect(html({ size: 'compact', groups: [] })).not.toContain('class="end')
  })

  it('has no complete button: completing takes a deliberate action', () => {
    for (const size of ['chip', 'compact', 'full'] as const) {
      // Asked for the old way too, so that the button coming back would show.
      const asked = { oncomplete: noop } as object
      expect(html({ ...asked, onopen: noop, onselect: noop, size })).not.toContain('Complete')
    }
  })
})

describe('TaskCard with subtasks', () => {
  const parent = { ...task, subtaskCount: 5, subtasksDone: 2 } as Task

  it('says how many are done, except on a chip', () => {
    for (const size of ['compact', 'full'] as const) {
      const body = html({ task: parent, size })
      expect(body).toContain('2 of 5')
      expect(body).toContain('subtasks done')
    }
    expect(html({ task: parent, size: 'chip' })).not.toContain('2 of 5')
  })

  it('says nothing for a task without any', () => {
    const body = html({ task: { ...task, subtaskCount: 0, subtasksDone: 0 } as Task, size: 'full' })
    expect(body).not.toContain('subtasks done')
  })
})

describe('TaskCard priority', () => {
  it('shows the band and number on a compact card, not P and a number', () => {
    const body = html({ task: { ...task, priority: 9 }, size: 'compact' })
    expect(body).toContain('High 9')
    expect(body).not.toContain('P9')
  })

  it('shows the band and number on a full card', () => {
    expect(html({ task: { ...task, priority: 9 }, size: 'full' })).toContain('High 9')
  })

  it('shows nothing about priority when there is none', () => {
    const body = html({ task: { ...task, priority: null }, size: 'full' })
    for (const text of ['High', 'Medium', 'Low', 'null']) expect(body).not.toContain(text)
  })
})
