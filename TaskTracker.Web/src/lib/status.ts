import { t } from '../i18n'
import type { Status } from '../api/types'

/** Every status, in the order they are listed. */
export const ALL_STATUSES: readonly Status[] = ['Backlog', 'ToDo', 'InProgress', 'Waiting', 'InReview', 'Done', 'Cancelled']

/** The name a status is shown by. */
export const STATUS_LABELS: Record<Status, string> = t.tasks.statuses
