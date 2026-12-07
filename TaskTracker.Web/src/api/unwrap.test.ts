import { describe, expect, it } from 'vitest'
import { ChangedElsewhereError } from './client'
import { ApiError, reasonOf, unwrap } from './unwrap'

describe('unwrap', () => {
  it('returns data', () => {
    const data = { id: 1 }
    expect(unwrap({ data, response: new Response(null, { status: 200 }) })).toBe(data)
  })

  it('throws ApiError with status 400 and the ProblemDetails title', () => {
    const result = { error: { title: 'Title is required' }, response: new Response(null, { status: 400 }) }
    let thrown: unknown
    try {
      unwrap<unknown>(result)
    } catch (e) {
      thrown = e
    }
    expect(thrown).toBeInstanceOf(ApiError)
    expect((thrown as ApiError).status).toBe(400)
    expect((thrown as ApiError).message).toBe('Title is required')
  })

  it('falls back to a generic message without a title', () => {
    const result = { error: undefined, response: new Response(null, { status: 500 }) }
    expect(() => unwrap<unknown>(result)).toThrow('Request failed (500)')
  })
})

describe('reasonOf', () => {
  const refused = (status: number, error: unknown): unknown => {
    try {
      unwrap<unknown>({ error, response: new Response(null, { status }) })
    } catch (e) {
      return e
    }
  }

  it('gives the messages of a validation problem', () => {
    const errors = { ScheduledDate: ['ScheduledDate must be on or before DueDate.'], Priority: ['Too high.'] }
    const e = refused(400, { title: 'One or more validation errors occurred.', errors })
    expect(reasonOf(e)).toBe('ScheduledDate must be on or before DueDate. Too high.')
  })

  it('gives the detail of any other refusal', () => {
    expect(reasonOf(refused(404, { title: 'Not found', detail: 'There is no task 4.' }))).toBe('There is no task 4.')
  })

  it('says nothing about a server fault, or an error that is not the API’s', () => {
    expect(reasonOf(refused(500, { title: 'Oops', detail: 'Stack trace' }))).toBe('')
    expect(reasonOf(new TypeError('network'))).toBe('')
    expect(reasonOf(refused(400, { title: 'Bad request' }))).toBe('')
  })

  it('says a stale version in plain words, and keeps the rule a 409 gives', () => {
    expect(reasonOf(new ChangedElsewhereError('The If-Match header does not match.', 412))).toBe('It was changed elsewhere.')
    expect(reasonOf(new ChangedElsewhereError('Task is blocked by 9.', 409))).toBe('Task is blocked by 9.')
  })
})
