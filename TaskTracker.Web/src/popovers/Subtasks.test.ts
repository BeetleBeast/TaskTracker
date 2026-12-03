import { render } from 'svelte/server'
import { beforeEach, describe, expect, it } from 'vitest'
import type { Task } from '../api/types'
import { subtasks } from '../state/subtasks.svelte'
import Subtasks from './Subtasks.svelte'

// Server rendering: the markup only. Keys and clicks need a browser.

const task = (id: number, status: string, more: Partial<Task> = {}) => ({ id, title: `t${id}`, status, ...more }) as Task
const html = (parent = task(1, 'ToDo')) => render(Subtasks, { props: { task: parent, onshow: () => {} } }).body
const boxes = (body: string) => body.match(/<input[^>]*type="checkbox"[^>]*>/g) ?? []

beforeEach(() => {
  Object.assign(subtasks, {
    of: 1,
    items: [task(2, 'Done'), task(3, 'ToDo'), task(4, 'Cancelled')],
    total: 3,
    parent: null,
    loadFailed: false,
    adding: false,
    addProblem: '',
  })
})

describe('Subtasks', () => {
  it('counts the ones not dropped and ticks the done ones', () => {
    const body = html()
    expect(body).toContain('Subtasks · 1 of 2')
    expect(boxes(body)).toHaveLength(2)
    expect(boxes(body)[0]).toContain('checked')
    expect(boxes(body)[1]).not.toContain('checked')
    expect(body).toMatch(/<s[ >](?:(?!<\/s>).)*t4/s)
    expect(body).toContain('placeholder="Add a subtask…"')
  })

  it('takes no ticks and no new ones under a done task', () => {
    const body = html(task(1, 'Done'))
    expect(boxes(body).every((box) => box.includes('disabled'))).toBe(true)
    expect(body).not.toContain('Add a subtask')
  })

  it('shows nothing for a done task without subtasks', () => {
    subtasks.items = []
    subtasks.total = 0
    expect(html(task(1, 'Done'))).not.toContain('Subtasks')
  })

  it('shows no list that belongs to another task', () => {
    expect(html(task(9, 'ToDo'))).not.toContain('t2')
  })

  it('says when there are more than it shows', () => {
    subtasks.total = 600
    expect(html()).toContain('Showing the first 3')
  })
})
