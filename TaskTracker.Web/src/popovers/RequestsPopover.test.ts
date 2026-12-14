import { render } from 'svelte/server'
import { beforeEach, describe, expect, it } from 'vitest'
import { requests } from '../state/requests.svelte'
import RequestsPopover from './RequestsPopover.svelte'

const html = () => render(RequestsPopover).body.replace(/<!--.*?-->/g, '').replace(/\s+/g, ' ')

describe('RequestsPopover', () => {
  beforeEach(() => Object.assign(requests, { admin: true, waiting: [], problem: '' }))

  it('lists who is waiting, each with Approve and Decline', () => {
    requests.waiting = [
      { id: 'u1', email: 'new@example.test', username: 'newcomer', requestedAt: '2026-12-14T12:00:00' },
      { id: 'u2', email: 'other@example.test', username: 'other', requestedAt: '2026-12-15T12:00:00' },
    ]

    const body = html()

    for (const text of ['newcomer', 'new@example.test', 'other@example.test', '14', '15']) expect(body).toContain(text)
    expect(body.match(/>Approve</g)).toHaveLength(2)
    expect(body.match(/>Decline</g)).toHaveLength(2)
    expect(body).not.toContain('Nobody is waiting.')
  })

  it('says when nobody is waiting', () => {
    expect(html()).toContain('Nobody is waiting.')
  })

  it('shows what went wrong', () => {
    requests.problem = 'That request was already handled.'

    expect(html()).toContain('That request was already handled.')
  })
})
