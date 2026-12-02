import { describe, expect, it } from 'vitest'
import { ApiError, unwrap } from './unwrap'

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
