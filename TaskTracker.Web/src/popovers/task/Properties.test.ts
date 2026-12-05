import { render } from 'svelte/server'
import { describe, expect, it } from 'vitest'
import type { Task } from '../../api/types'
import { emptyForm, formOf, patchOf } from '../../lib/task-edit'
import Properties from './Properties.svelte'

// Server rendering: the markup only.

const task = { ...({} as Task), id: 1, title: 'Write it', status: 'ToDo', priority: 9, groupIds: [] } as Task
const body = () => render(Properties, { props: { task, form: { ...emptyForm(), priority: '9' } } }).body

describe('the priority picker', () => {
  it('groups the numbers under High, Medium and Low, in that order', () => {
    const html = body()
    const at = ['label="High"', 'label="Medium"', 'label="Low"'].map((l) => html.indexOf(l))
    expect(at.every((i) => i >= 0)).toBe(true)
    expect([...at].sort((a, b) => a - b)).toEqual(at)
  })

  it('names each option by band and number, never P and a number', () => {
    const html = body()
    expect(html).toMatch(/<option value="9"[^>]*>High 9<\/option>/)
    expect(html).not.toContain('P9')
  })

  it('offers None, which clears a set priority on save', () => {
    expect(body()).toMatch(/<option value=""[^>]*>None<\/option>/)
    expect(patchOf(task, { ...formOf(task), priority: '' }).priority).toBeNull()
  })
})

describe('the calendar button', () => {
  const dated = (more: Partial<Task>) => {
    const t = { ...task, dueDate: null, scheduledDate: null, ...more } as Task
    return render(Properties, { props: { task: t, form: formOf(t) } }).body
  }

  it('is only there for a task with a date', () => {
    expect(dated({})).not.toContain('Add to calendar')
    expect(dated({ scheduledDate: '2026-12-10T00:00:00' })).toContain('Add to calendar')
  })

  it('sits by the due date, where it is in sight', () => {
    const html = dated({ dueDate: '2026-12-10T23:59:00' })
    expect(html.indexOf('Add to calendar')).toBeGreaterThan(html.indexOf('>Due<'))
    expect(html.indexOf('Add to calendar')).toBeLessThan(html.indexOf('>Priority<'))
  })
})
