import { render } from 'svelte/server'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import Login from './Login.svelte'
import { signup } from './sign-up-state.svelte'
import SignUp from './SignUp.svelte'

const build = vi.hoisted(() => ({ isPhone: false }))

vi.mock('../phone/config', () => ({
  get isPhone() {
    return build.isPhone
  },
  apiBase: '',
  bundleVersion: '',
}))

const text = (body: string) => body.replace(/<!--.*?-->/g, '').replace(/\s+/g, ' ')
const login = () => text(render(Login, { props: { onsignedin: () => {} } }).body)
const form = () => text(render(SignUp, { props: { onback: () => {} } }).body)

beforeEach(() => {
  build.isPhone = false
  signup.open = false
})

describe('the sign-in screen', () => {
  it('offers an account only while sign-up is open', () => {
    expect(login()).not.toContain('Create an account')

    signup.open = true

    expect(login()).toContain('>Create an account<')
  })

  it('never offers one in the phone app', () => {
    build.isPhone = true
    signup.open = true

    expect(login()).not.toContain('Create an account')
  })
})

describe('the sign-up form', () => {
  it('asks for an email, a username and a password', () => {
    const body = form()

    expect(body).toContain('>Create account<')
    expect(body).toMatch(/<input[^>]*type="email"/)
    expect(body).toMatch(/<input[^>]*minlength="3"[^>]*maxlength="30"/)
    expect(body).toMatch(/<input[^>]*type="password"[^>]*minlength="12"/)
    expect(body).toContain('>Ask for access<')
    expect(body).toContain('>Back to sign in<')
  })
})
