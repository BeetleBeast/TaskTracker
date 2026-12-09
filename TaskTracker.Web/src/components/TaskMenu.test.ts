import { render } from 'svelte/server'
import { afterEach, beforeEach, describe, expect, it } from 'vitest'
import type { Group, Task } from '../api/types'
import { data } from '../state/data.svelte'
import { statusNotice } from '../state/status-changes.svelte'
import { menu } from '../state/task-menu.svelte'
import TaskMenu from './TaskMenu.svelte'

// Server rendering: the markup only. Keys and clicks need a browser.

const task = (id: number) => ({ id, title: `t${id}`, status: 'ToDo', groupIds: [], subtaskCount: 0 }) as unknown as Task
const open = (...tasks: Task[]) => {
  menu.open = { tasks, x: 10, y: 10, opener: {} as HTMLElement }
  return render(TaskMenu).body
}

beforeEach(() => (data.groups = [{ id: 1, name: 'home', parentId: null } as Group]))
afterEach(() => {
  menu.open = null
  statusNotice.busy = false
})

describe('TaskMenu', () => {
  it('is nothing until asked for', () => {
    expect(render(TaskMenu).body).not.toContain('role="menu"')
  })

  it('lists the actions for one task, with submenus marked', () => {
    const body = open(task(1))
    expect(body).toContain('role="menu"')
    expect(body).toContain('aria-label="Actions for t1"')
    for (const label of ['View', 'Edit', 'Start', 'Complete', 'Other status', 'Priority', 'Due', 'Plan for', 'Groups', 'Duplicate', 'Delete…']) {
      expect(body).toContain(label)
    }
    expect(body.match(/aria-haspopup="menu"/g)).toHaveLength(5)
  })

  it('says how many tasks it is for', () => {
    const body = open(task(1), task(2))
    expect(body).toContain('2 tasks')
    expect(body).not.toContain('>View<')
  })

  it('greys the actions out while a change is saving', () => {
    statusNotice.busy = true
    expect(open(task(1))).toContain('aria-disabled="true"')
  })
})
