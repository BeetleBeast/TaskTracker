import { describe, expect, it } from 'vitest'
import { VIEWS, parseView, viewHash } from './view'

describe('parseView', () => {
  it('defaults to the dashboard for an empty hash', () => {
    expect(parseView('')).toBe('dashboard')
  })

  it('reads the board and groups views', () => {
    expect(parseView('#/board')).toBe('board')
    expect(parseView('#/groups')).toBe('groups')
  })

  it('falls back to the dashboard for an unknown view', () => {
    expect(parseView('#/nonsense')).toBe('dashboard')
  })

  it('ignores anything after the view name', () => {
    expect(parseView('#/groups/extra')).toBe('groups')
  })

  it('ignores the filter after the view name', () => {
    expect(parseView('#/board?status=ToDo')).toBe('board')
  })

  it('is case-sensitive', () => {
    expect(parseView('#/BOARD')).toBe('dashboard')
  })
})

describe('viewHash', () => {
  it('produces the expected hashes', () => {
    expect(viewHash('dashboard')).toBe('#/dashboard')
    expect(viewHash('board')).toBe('#/board')
    expect(viewHash('groups')).toBe('#/groups')
  })

  it('round-trips every view', () => {
    expect(VIEWS).toEqual(['dashboard', 'board', 'groups'])
    for (const view of VIEWS) expect(parseView(viewHash(view))).toBe(view)
  })
})
