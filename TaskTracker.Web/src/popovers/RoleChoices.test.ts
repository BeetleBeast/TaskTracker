import { render } from 'svelte/server'
import { describe, expect, it } from 'vitest'
import { loadIn } from '../i18n/load-in'
import RoleChoices from './RoleChoices.svelte'

const none = () => {}

describe('RoleChoices', () => {
  it('offers both roles with what they may do, the present one checked', () => {
    const body = render(RoleChoices, { props: { coOwner: true, onpick: none } }).body
    expect(body.match(/role="menuitemradio"/g)).toHaveLength(2)
    expect(body).toMatch(/aria-checked="true"[^>]*>(<[^>]*>)*Co-owner/)
    expect(body).toContain('Adds, edits and completes tasks')
    expect(body).toContain('Also deletes, and manages groups and people')
    expect(body).not.toContain('Make owner')
    expect(body).not.toContain('Remove')
  })

  it('has handing over and removing below, for a person already in', () => {
    const body = render(RoleChoices, { props: { coOwner: false, onpick: none, onhand: none, onremove: none } }).body
    expect(body).toContain('Make owner…')
    expect(body).toContain('Remove')
  })

  it('names the roles in French', async () => {
    const [server, view] = await loadIn('fr', () => Promise.all([import('svelte/server'), import('./RoleChoices.svelte')]))
    const body = server.render(view.default, { props: { coOwner: true, onpick: none } }).body
    expect(body).toContain('Copropriétaire')
    expect(body).not.toContain('Co-owner')
    expect(body).not.toContain('Member')
  })
})
