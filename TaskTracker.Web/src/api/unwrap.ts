import { t } from '../i18n'
import { language } from '../i18n/language'
import { ChangedElsewhereError } from './client'

export class ApiError extends Error {
  status: number
  /** What was wrong with the request, if the API said: its field messages, or the problem's detail. */
  detail: string

  constructor(status: number, message: string, detail = '') {
    super(message)
    this.name = 'ApiError'
    this.status = status
    this.detail = detail
  }
}

type Problem = { title?: unknown; detail?: unknown; errors?: Record<string, string[]> }

/** Why the API refused a change, in words to show; '' when it did not say. */
export function reasonOf(e: unknown): string {
  // A stale version's own text is about request headers.
  if (e instanceof ChangedElsewhereError) return e.status === 412 ? t.changes.changedElsewhere : (e.detail ?? '')
  // A server fault's text is not for the user.
  return e instanceof ApiError && e.status < 500 ? e.detail : ''
}

/**
 * What to show when something failed, where the error's own message was shown before there were other languages.
 * That message is the API's title, which is always English, so Dutch and French show the reason if there is one.
 */
export function shownError(e: unknown): string {
  const message = e instanceof Error ? e.message : String(e)
  return language === 'en' ? message : reasonOf(e) || message
}

/** Returns the data of an openapi-fetch result, or throws an ApiError when there is none. */
export function unwrap<T>(result: { data?: T; error?: unknown; response: Response }): T {
  if (result.data !== undefined) return result.data
  const problem = result.error as Problem | undefined
  const title = problem?.title
  const message = typeof title === 'string' && title ? title : t.changes.requestFailed(result.response.status)
  const fields = Object.values(problem?.errors ?? {}).flat().join(' ')
  const detail = fields || (typeof problem?.detail === 'string' ? problem.detail : '')
  throw new ApiError(result.response.status, message, detail)
}
