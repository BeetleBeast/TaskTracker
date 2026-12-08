import { api, ChangedElsewhereError, UnauthorizedError } from '../../api/client'
import { setTaskGroups } from '../../api/tasks'
import type { Task } from '../../api/types'
import { ApiError } from '../../api/unwrap'
import { withAncestors } from './regions'

// The rules for adding tasks to groups, and saving the new lists. Each task is saved on its own, and
// what saved stays saved.

/** Most tasks changed by one drop: each needs its own request. Those with nothing to send do not count. */
export const BULK_CAP = 200
/** Most groups one task may be in (TaskInput.MaxGroups in the API). */
export const MAX_GROUPS = 20

const AT_ONCE = 4

type Parents = ReadonlyMap<number, number | null>

/**
 * The list to save for a task in `current` that is added to `add`: every group of `current`, then the
 * new ones. A task in a group nested in one of `add` (by `parentOf`) is in that one already.
 * 'unchanged' when it is in them all, 'too-many' when that would put it in more than MAX_GROUPS.
 */
export function addGroupIds(
  current: number[],
  add: number[],
  parentOf: Parents = new Map(),
): number[] | 'unchanged' | 'too-many' {
  const have = withAncestors(current, parentOf)
  const missing = add.filter((id) => !have.has(id))
  if (missing.length === 0) return 'unchanged'
  const all = [...new Set([...current, ...missing])]
  return all.length > MAX_GROUPS ? 'too-many' : all
}

export function removeGroupIds(current: number[], remove: number): number[] {
  return current.filter((id) => id !== remove)
}

/** The groups some task of `saved` joined or left, against how it was in `before`; sorted. */
export function changedGroups(before: readonly Pick<Task, 'id' | 'groupIds'>[], saved: readonly Task[]): number[] {
  const earlier = new Map(before.map((t) => [t.id, t.groupIds]))
  const changed = saved.flatMap((task) => {
    const was = earlier.get(task.id) ?? []
    return [...was, ...task.groupIds].filter((id) => was.includes(id) !== task.groupIds.includes(id))
  })
  return [...new Set(changed)].sort((a, b) => a - b)
}

/** What became of each task. `saved` holds the tasks as the server returned them, the rest hold ids. */
export type DropResult = {
  saved: Task[]
  unchanged: number[]
  changedElsewhere: number[]
  tooMany: number[]
  failed: number[]
  /** How many tasks needed the change but were past BULK_CAP and left alone. */
  capped: number
}

export const emptyResult = (): DropResult => ({
  saved: [],
  unchanged: [],
  changedElsewhere: [],
  tooMany: [],
  failed: [],
  capped: 0,
})

/**
 * A 401 stopped the saving part-way. `result` holds what had happened by then; the tasks it does not
 * name were not changed.
 */
export class DropInterruptedError extends UnauthorizedError {
  result: DropResult

  constructor(result: DropResult) {
    super()
    this.name = 'DropInterruptedError'
    this.result = result
  }
}

/** The groups to give a task, and the version they are based on. */
export type GroupChange = { id: number; version: string; groupIds: number[] }

/**
 * Saves the changes, 4 at a time, adding what happens to `result`. A refused or failed task does not
 * stop the others. A 401 does: no more are started, and once those under way have answered, a
 * DropInterruptedError is thrown. The failed tasks that may save if sent again (no answer, or a 5xx)
 * are also added to `temporary`.
 */
export async function saveGroups(
  changes: GroupChange[],
  client = api,
  result = emptyResult(),
  temporary = new Set<number>(),
): Promise<DropResult> {
  let next = 0
  let signedOut = false
  const worker = async () => {
    while (!signedOut && next < changes.length) {
      const change = changes[next++]
      try {
        result.saved.push(await setTaskGroups(change, change.groupIds, client))
      } catch (e) {
        if (e instanceof UnauthorizedError) signedOut = true
        else if (e instanceof ChangedElsewhereError) result.changedElsewhere.push(change.id)
        else {
          // A request that never arrived too: throwing it would lose track of the tasks that saved.
          result.failed.push(change.id)
          if (!(e instanceof ApiError) || e.status >= 500) temporary.add(change.id)
        }
      }
    }
  }
  await Promise.all(Array.from({ length: Math.min(AT_ONCE, changes.length) }, worker))
  if (signedOut) throw new DropInterruptedError(result)
  return result
}

/**
 * Adds the groups in `add` to each task, keeping the ones it has. Nothing is sent for a task that is
 * in them all (see addGroupIds for `parentOf`) or would be in too many. Rejects only with a
 * DropInterruptedError (an UnauthorizedError).
 */
export async function applyAddGroups(
  tasks: Task[],
  add: number[],
  client = api,
  parentOf: Parents = new Map(),
): Promise<DropResult> {
  const result = emptyResult()
  const changes: GroupChange[] = []
  for (const { id, version, groupIds } of tasks) {
    const next = addGroupIds(groupIds, add, parentOf)
    if (next === 'unchanged') result.unchanged.push(id)
    else if (next === 'too-many') result.tooMany.push(id)
    else if (changes.length < BULK_CAP) changes.push({ id, version, groupIds: next })
    else result.capped++
  }
  return saveGroups(changes, client, result)
}

/** "a", "a and b" or "a, b and c". */
export const listOf = (names: string[]) =>
  names.length < 2 ? (names[0] ?? '') : `${names.slice(0, -1).join(', ')} and ${names.at(-1)}`

/** What an undo did, in plain sentences. */
export function summarizeUndo(r: DropResult): string {
  const saved = r.saved.length
  const sentences = [
    saved === 0
      ? 'Nothing was undone.'
      : `Undone: ${saved} ${saved === 1 ? 'task has its' : 'tasks have their'} earlier groups again.`,
  ]
  const changed = r.changedElsewhere.length
  if (changed > 0) sentences.push(`${changed} changed elsewhere and ${changed === 1 ? 'was' : 'were'} skipped.`)
  // Some of these stay undoable and some do not, so nothing is promised either way.
  if (r.failed.length > 0) sentences.push(`${r.failed.length} could not be saved.`)
  return sentences.join(' ')
}

/** What removing one group from one task did. */
export function summarizeRemove(r: DropResult, groupName: string, title: string): string {
  if (r.saved.length > 0) return `Removed ${groupName} from ${title}.`
  const why = r.changedElsewhere.length > 0 ? 'it changed elsewhere' : 'it could not be saved'
  return `Could not remove ${groupName} from ${title}: ${why}.`
}

/** What taking one group off several tasks did. */
export function summarizeRemoveMany(r: DropResult, groupName: string): string {
  const saved = r.saved.length
  const elsewhere = r.changedElsewhere.length
  return [
    saved > 0 ? `Removed ${groupName} from ${saved} ${saved === 1 ? 'task' : 'tasks'}.` : `${groupName} was not removed.`,
    elsewhere > 0 ? `${elsewhere} changed elsewhere and ${elsewhere === 1 ? 'was' : 'were'} skipped.` : '',
    r.failed.length > 0 ? `${r.failed.length} could not be saved.` : '',
    r.capped > 0 ? `${r.capped} were left for another go.` : '',
  ]
    .filter(Boolean)
    .join(' ')
}

/** What a drop did, in plain sentences. `groupNames` are the names of the groups added. */
export function summarize(r: DropResult, groupNames: string[]): string {
  const names = listOf(groupNames)
  const saved = r.saved.length
  const sentences = [
    saved > 0 ? `Added ${names} to ${saved} ${saved === 1 ? 'task' : 'tasks'}.` : `Nothing was added to ${names}.`,
  ]
  const say = (count: number, one: string, more: string) => {
    if (count > 0) sentences.push(`${count} ${count === 1 ? one : more}`)
  }
  const had = `already had ${groupNames.length === 1 ? 'it' : 'them'}.`
  const tooMany = `would be in more than ${MAX_GROUPS} groups and`
  const capped = `left out: at most ${BULK_CAP} tasks change at once.`
  say(r.unchanged.length, had, had)
  say(r.changedElsewhere.length, 'changed elsewhere and was skipped.', 'changed elsewhere and were skipped.')
  say(r.tooMany.length, `${tooMany} was skipped.`, `${tooMany} were skipped.`)
  say(r.failed.length, 'could not be saved.', 'could not be saved.')
  say(r.capped, `more was ${capped}`, `more were ${capped}`)
  return sentences.join(' ')
}
