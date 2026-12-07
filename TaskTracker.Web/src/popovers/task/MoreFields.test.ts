import { render } from 'svelte/server'
import { describe, expect, it } from 'vitest'
import { emptyForm, type TaskForm } from '../../lib/task-edit'
import MoreFields from './MoreFields.svelte'

const html = (more: Partial<TaskForm>, locked = false) =>
  render(MoreFields, { props: { form: { ...emptyForm(), ...more }, locked } }).body

describe('MoreFields place', () => {
  it('has fields for the place and its coordinates', () => {
    const body = html({ location: 'Bunnings', coordinates: '1, 2' })
    expect(body).toContain('value="Bunnings"')
    expect(body).toContain('value="1, 2"')
  })

  it('links to Google Maps only when there is a place', () => {
    expect(html({})).not.toContain('Open in Maps')
    const body = html({ location: 'Bunnings' })
    expect(body).toContain('Open in Maps')
    expect(body).toContain('href="https://www.google.com/maps/search/?api=1&amp;query=Bunnings"')
    expect(body).toContain('rel="noopener noreferrer"')
  })

  it('still shows where a done task was', () => {
    expect(html({ location: 'Bunnings' }, true)).toContain('Open in Maps')
  })
})
