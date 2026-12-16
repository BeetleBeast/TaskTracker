import { render } from 'svelte/server'
import { loadIn } from '../i18n/load-in'
import { afterEach, beforeEach, describe, expect, it } from 'vitest'
import type { Task } from '../api/types'
import { formOf } from '../lib/task-edit'
import { subtasks } from '../state/subtasks.svelte'
import { editor } from '../state/task-popover.svelte'
import TaskView from './TaskView.svelte'

// Server rendering: the markup only. Keys and clicks need a browser.

const task = (more: Partial<Task> = {}) =>
  ({ id: 1, title: 'Write it', description: 'All of it', status: 'ToDo', dueDate: null, priority: 9, tags: [], groupIds: [],
     links: [], blockedBy: [], reminders: [], parentId: null, subtaskCount: 1, createdAt: '2026-12-01T10:00:00', ...more }) as Task

function show(more: Partial<Task> = {}, typed?: string) {
  editor.task = task(more)
  editor.form = formOf(editor.task)
  if (typed) editor.form.title = typed
  return render(TaskView).body
}

beforeEach(() => {
  Object.assign(subtasks, { of: 1, items: [{ id: 2, title: 'First part', status: 'Done' } as Task], total: 1, parent: null })
})
afterEach(() => {
  editor.task = null
  editor.form = null
})

describe('TaskView', () => {
  it('shows the task and its details, with nothing to type in or tick', () => {
    const body = show()
    for (const text of ['Write it', 'All of it', 'High 9', 'First part']) expect(body).toContain(text)
    expect(body).not.toMatch(/<(input|textarea|select)\b/)
  })

  it('offers Complete and Edit', () => {
    const body = show()
    expect(body).toContain('>Complete<')
    expect(body).toContain('>Edit<')
    expect(body).not.toContain('>Reopen<')
  })

  it('Hidden_blockers_show_as_a_private_task', () => {
    const body = show({ hiddenBlockers: 1, hiddenParent: true, hiddenMilestone: true, hiddenLink: true, access: 'member' })
    expect(body).toMatch(/Blocked by<\/dt>[\s\S]{0,60}a private task/)
    expect(body).toMatch(/Milestone<\/dt>[\s\S]{0,60}A private milestone/)
    expect(body).toContain('Part of a private task')
    expect(body).toMatch(/Linked to<\/dt>[\s\S]{0,60}a private task/)
    expect(show({ hiddenBlockers: 2 })).toContain('2 private tasks')
    expect(show()).not.toContain('private')
  })

  it('offers Reopen on a finished task', () => {
    for (const status of ['Done', 'Cancelled'] as const) {
      const body = show({ status })
      expect(body).toContain('>Reopen<')
      expect(body).not.toContain('>Complete<')
    }
  })

  it('shows the saved task and says that there are unsaved changes', () => {
    const body = show({}, 'Half typed')
    expect(body).toContain('Write it')
    expect(body).not.toContain('Half typed')
    expect(body).toContain('You have unsaved changes')
    expect(show()).not.toContain('unsaved changes')
  })

  it('reads in Dutch', async () => {
    // The renderer too: it must be the same Svelte as the freshly loaded component's.
    const [server, view, popover, list] = await loadIn('nl', () =>
      Promise.all([import('svelte/server'), import('./TaskView.svelte'), import('../state/task-popover.svelte'), import('../state/subtasks.svelte')]),
    )
    popover.editor.task = task({ status: 'Done' })
    popover.editor.form = formOf(popover.editor.task)
    Object.assign(list.subtasks, { of: 1, items: [], total: 0, parent: null })
    const body = server.render(view.default).body
    for (const text of ['Klaar', 'Heropenen', 'Bewerken', 'Sluiten']) expect(body).toContain(text)
    expect(body).not.toMatch(/>[^<]*\b(Done|Reopen|Edit|Close)\b/)
  })
})
