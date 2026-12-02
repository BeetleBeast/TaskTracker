export class ApiError extends Error {
  status: number

  constructor(status: number, message: string) {
    super(message)
    this.name = 'ApiError'
    this.status = status
  }
}

/** Returns the data of an openapi-fetch result, or throws an ApiError when there is none. */
export function unwrap<T>(result: { data?: T; error?: unknown; response: Response }): T {
  if (result.data !== undefined) return result.data
  const title = (result.error as { title?: unknown } | undefined)?.title
  const message = typeof title === 'string' && title ? title : `Request failed (${result.response.status})`
  throw new ApiError(result.response.status, message)
}
