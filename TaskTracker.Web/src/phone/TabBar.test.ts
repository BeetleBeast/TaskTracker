import { render } from 'svelte/server'
import { afterEach, describe, expect, it } from 'vitest'
import { session } from '../state/session.svelte'
import TabBar from './TabBar.svelte'

const html = () => render(TabBar).body

describe('TabBar', () => {
  afterEach(() => {
    session.needsLogin = false
  })

  it('offers the three screens', () => {
    for (const label of ['Week', 'Progress', 'All']) expect(html()).toContain(label)
  })

  it('is gone while signing in is needed', () => {
    session.needsLogin = true
    expect(html()).not.toContain('<nav')
  })
})
