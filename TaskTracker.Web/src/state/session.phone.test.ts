import { describe, expect, it, vi } from 'vitest'
import { checkSignedIn, signOut } from './session.svelte'

vi.mock('../phone/config', () => ({ isPhone: true, apiBase: 'https://tasks.example.test', bundleVersion: '20261210.1600' }))

describe('session in the phone app', () => {
  it('asks the server, not the app itself, whether someone is signed in', async () => {
    const urls: string[] = []
    await checkSignedIn(async (url) => (urls.push(String(url)), new Response(null, { status: 404 })))
    expect(urls).toEqual(['https://tasks.example.test/api/account/manage/info'])
  })

  it('signs out at the server', async () => {
    const urls: string[] = []
    await signOut(async (url) => (urls.push(String(url)), new Response(null, { status: 500 })))
    expect(urls).toEqual(['https://tasks.example.test/api/account/logout'])
  })
})
