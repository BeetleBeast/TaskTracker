import { api } from '../api/client'
import type { Task } from '../api/types'
import {
  addGroupIds,
  applyAddGroups,
  BULK_CAP,
  changedGroups,
  DropInterruptedError,
  emptyResult,
  removeGroupIds,
  saveGroups,
  summarize,
  summarizeRemove,
  summarizeRemoveMany,
  summarizeUndo,
  type DropResult,
} from '../lib/group-map/drop'
import { withAncestors } from '../lib/group-map/regions'
import { bump, data } from './data.svelte'
import { groupParents, recountGroups, retidy, updateTasks } from './map.svelte'
import { handleApiError } from './session.svelte'
import { recordChange, undo, undoChanges, undoLast } from './undo.svelte'

/*
 * Changing which groups tasks are in, one change at a time, and what to say about the last one.
 * While one is saving, others are ignored: they would be based on versions about to be replaced.
 */

export const changes = $state({
  busy: false,
  /** What the last change did, or how many tasks are saving, for the toast. */
  message: '',
  /** Whether that change can be undone. */
  undoable: false,
})

/**
 * Takes in what the server saved, has every view load again and, when tasks changed groups, lays the
 * map out anew. `changed` are the groups that tasks joined or left, when they are all known: then only
 * their counts on the map are out of date.
 */
function refresh(result: DropResult, client: typeof api, changed: number[] | null = null): void {
  updateTasks(result.saved)
  // Not waited for: the change is saved, and the map says itself when it cannot be laid out.
  if (result.saved.length > 0) void retidy(client)
  if (result.saved.length + result.changedElsewhere.length + result.failed.length === 0) return
  const since = data.revision
  bump()
  // A task changed elsewhere, or not answered for, may be in any groups by now.
  if (changed && result.changedElsewhere.length + result.failed.length === 0) recountGroups(changed, since)
}

const nameOf = (groupId: number) => data.groups.find((g) => g.id === groupId)?.name ?? 'a group'

/**
 * Saves one change to the tasks in `before` with `send`, records what saved for undo under `label`,
 * and says `message`. `sending` is how many of the tasks have something to save.
 */
async function save(
  before: Task[],
  sending: number,
  send: () => Promise<DropResult>,
  label: (saved: number) => string,
  message: (result: DropResult) => string,
  client: typeof api,
): Promise<void> {
  changes.busy = true
  changes.message = sending > 0 ? `Saving ${sending}…` : ''
  changes.undoable = false
  const record = (result: DropResult) => recordChange(label(result.saved.length), before, result.saved)
  try {
    const result = await send()
    record(result)
    changes.message = message(result)
    changes.undoable = result.saved.length > 0
    refresh(result, client, changedGroups(before, result.saved))
  } catch (e) {
    changes.message = ''
    if (e instanceof DropInterruptedError) {
      record(e.result)
      refresh(e.result, client)
    }
    if (!handleApiError(e)) throw e
  } finally {
    changes.busy = false
  }
}

/** Adds the groups to each task, keeping the ones it has. Never removes. */
export async function addToGroups(tasks: Task[], add: number[], client = api, parents = groupParents()): Promise<void> {
  if (changes.busy || tasks.length === 0 || add.length === 0) return
  // Only the groups some task lacks are worth naming, if any.
  const missing = add.filter((id) => tasks.some((t) => !withAncestors(t.groupIds, parents).has(id)))
  const names = (missing.length > 0 ? missing : add).map(nameOf)
  const sending = tasks.filter((t) => Array.isArray(addGroupIds(t.groupIds, add, parents))).length
  await save(
    tasks,
    Math.min(sending, BULK_CAP),
    () => applyAddGroups(tasks, add, client, parents),
    (count) => `Added ${names.join(', ')} to ${count} ${count === 1 ? 'task' : 'tasks'}`,
    (result) => summarize(result, names),
    client,
  )
}

/**
 * Takes the task out of one group it is directly in, keeping the others. Nothing is done for a group
 * it is only in through a nested one.
 */
export async function removeFromGroup(task: Task, groupId: number, client = api): Promise<void> {
  if (changes.busy || !task.groupIds.includes(groupId)) return
  const name = nameOf(groupId)
  const { id, version, title } = task
  await save(
    [task],
    1,
    () => saveGroups([{ id, version, groupIds: removeGroupIds(task.groupIds, groupId) }], client),
    () => `Removed ${name} from ${title}`,
    (result) => summarizeRemove(result, name, title),
    client,
  )
}

/** Takes every task that is directly in the group out of it, keeping their others. */
export async function removeFromGroups(tasks: Task[], groupId: number, client = api): Promise<void> {
  const members = tasks.filter((task) => task.groupIds.includes(groupId))
  if (changes.busy || members.length === 0) return
  if (members.length === 1) return removeFromGroup(members[0], groupId, client)
  const name = nameOf(groupId)
  const batch = members.slice(0, BULK_CAP)
  await save(
    batch,
    batch.length,
    () =>
      saveGroups(
        batch.map(({ id, version, groupIds }) => ({ id, version, groupIds: removeGroupIds(groupIds, groupId) })),
        client,
        { ...emptyResult(), capped: members.length - batch.length },
      ),
    (count) => `Removed ${name} from ${count} ${count === 1 ? 'task' : 'tasks'}`,
    (result) => summarizeRemoveMany(result, name),
    client,
  )
}

/** Undoes the newest change, if there is one and nothing is saving. */
export async function undoChange(client = api): Promise<void> {
  if (changes.busy || undo.entries.length === 0) return
  changes.busy = true
  changes.message = `Undoing ${undo.entries[undo.entries.length - 1].changes.length}…`
  changes.undoable = false
  const changed = undoChanges()
  try {
    const result = await undoLast(client)
    changes.message = summarizeUndo(result)
    changes.undoable = false
    refresh(result, client, changed)
  } catch (e) {
    changes.message = ''
    if (e instanceof DropInterruptedError) refresh(e.result, client)
    if (!handleApiError(e)) throw e
  } finally {
    changes.busy = false
  }
}
