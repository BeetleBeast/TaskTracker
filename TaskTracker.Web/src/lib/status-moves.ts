import { OPEN_STATUSES, type Status, type Task } from '../api/types'

// Which status a task may move to, as the API allows it (README, "Status moves").

export function canMove(from: Status, to: Status): boolean {
  if (from === to) return false
  // Done and Cancelled can only be reopened.
  if (!OPEN_STATUSES.includes(from)) return to === 'ToDo'
  // Something not started yet has nothing to review.
  return !(from === 'Backlog' && to === 'InReview')
}

/** Whether the task has an occurrence to skip: it repeats and is not finished. */
export function canSkip(task: Pick<Task, 'status' | 'recurrence'>): boolean {
  return !!task.recurrence && OPEN_STATUSES.includes(task.status)
}

export type MoveButton = {
  label: 'Start' | 'Waiting' | 'Review' | 'Complete' | 'Reopen' | 'Cancel'
  to: Status
}

const BUTTONS: MoveButton[] = [
  { label: 'Start', to: 'InProgress' },
  { label: 'Waiting', to: 'Waiting' },
  { label: 'Review', to: 'InReview' },
  { label: 'Complete', to: 'Done' },
  { label: 'Cancel', to: 'Cancelled' },
]

export function buttonsFor(status: Status): MoveButton[] {
  if (!OPEN_STATUSES.includes(status)) return [{ label: 'Reopen', to: 'ToDo' }]
  return BUTTONS.filter((button) => canMove(status, button.to))
}
