import { OPEN_STATUSES, type Task } from '../../api/types'
import { STATUS_LABELS } from '../status'

// Going to a task or a group by its name: what to offer, and what to say when it cannot be shown.

type Searched = Pick<Task, 'title' | 'status' | 'parentId'>

const quoted = (title: string) => `“${title}”`

/** Why a task can have no card on the map whatever is loaded; null when it can have one. */
export function offMapReason({ title, status, parentId }: Searched): string | null {
  if (!OPEN_STATUSES.includes(status)) {
    return `${quoted(title)} is ${STATUS_LABELS[status].toLowerCase()}. The map shows only open tasks.`
  }
  return parentId === null ? null : `${quoted(title)} is a subtask. The map shows only top-level tasks.`
}

/**
 * What to say when a task that could have a card has none. 'hidden': there is no slot for it.
 * 'capped': its group has more tasks than the map loads. 'failed': a page did not load. 'absent': the
 * group's pages did not bring it. `filtered` says a filter other than the search is set.
 */
export function notFoundText(
  title: string,
  state: 'hidden' | 'capped' | 'absent' | 'failed',
  groupName: string,
  filtered: boolean,
): string {
  if (state === 'hidden') {
    return `${quoted(title)} has no room on the map: it is counted in the “+ more” of ${groupName}.`
  }
  const notFound = `Could not find ${quoted(title)} on the map`
  if (state === 'capped') return `${notFound}: ${groupName} has more tasks than the map loads.`
  if (state === 'failed') return `${notFound}: some tasks did not load.`
  return `${notFound}.${filtered ? ' The filter may be hiding it.' : ''}`
}

/** The small print of a search result. `groupNames` are the task's groups. */
export function resultHint(task: Searched, groupNames: string[]): string {
  const hints = []
  if (!OPEN_STATUSES.includes(task.status)) hints.push(STATUS_LABELS[task.status])
  if (task.parentId !== null) hints.push('Subtask')
  hints.push(...(groupNames.length > 0 ? groupNames : ['No group']))
  return hints.join(', ')
}

/**
 * The groups a typed name may mean, best first: the whole name, then names that start with the text,
 * then labels that hold it anywhere. Every group, as given, for no text. `options` are labelled
 * "Parent / Child".
 */
export function matchGroups<O extends { label: string }>(options: readonly O[], text: string): O[] {
  const wanted = text.trim().toLowerCase()
  if (!wanted) return [...options]
  const rank = (option: O) => {
    const label = option.label.toLowerCase()
    const name = label.slice(label.lastIndexOf('/') + 1).trim()
    if (label === wanted) return 0
    if (name === wanted) return 1
    if (name.startsWith(wanted)) return 2
    return label.includes(wanted) ? 3 : null
  }
  return options
    .map((option) => ({ option, rank: rank(option) }))
    .filter((each) => each.rank !== null)
    .sort((a, b) => a.rank! - b.rank!)
    .map((each) => each.option)
}
