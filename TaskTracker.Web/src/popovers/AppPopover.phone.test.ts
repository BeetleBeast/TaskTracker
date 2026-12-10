import { render } from 'svelte/server'
import { describe, expect, it, vi } from 'vitest'
import { about } from '../phone/about.svelte'
import AppPopover from './AppPopover.svelte'

vi.mock('../phone/config', () => ({ isPhone: true, apiBase: 'https://tasks.example.test', bundleVersion: '20261210.1600' }))

const html = () => render(AppPopover).body.replace(/<!--.*?-->/g, '').replace(/\s+/g, ' ')

describe('AppPopover in the phone app', () => {
  it('has an About line with both versions and a way to check for updates', () => {
    about.shell = '0.0.1'
    expect(html()).toContain('>About<')
    expect(html()).toContain('App 0.0.1')
    expect(html()).toContain('Screens 20261210.1600')
    expect(html()).toContain('>Check for updates<')
  })
})
