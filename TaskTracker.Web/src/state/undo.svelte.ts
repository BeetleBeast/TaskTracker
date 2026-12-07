import { api } from '../api/client'
import type { Task } from '../api/types'
import { emptyResult, saveGroups, type DropResult } from '../lib/group-map/drop'

/*
 * The last group changes, newest last, so they can be undone. `version` is the one the task had after
 * the change: undoing is refused for a task that has changed since.
 */

export type UndoEntry = { label: string; changes: { id: number; previousGroupIds: number[]; version: string }[] }

const KEEP = 20

export const undo = $state({ entries: [] as UndoEntry[] })

/** For each recorded save, the version it replaced, and the groups the task then had. */
const replaced = new Map<string, string>()
const groupsAfter = new Map<string, number[]>()
const key = (id: number, version: string) => `${id}:${version}`

function trim(): void {
  if (undo.entries.length > KEEP) undo.entries.splice(0, undo.entries.length - KEEP)
}

/** Records one change: `before` are the tasks as they were, `saved` those of them the server took. */
export function recordChange(label: string, before: Task[], saved: Task[]): void {
  const earlier = new Map(before.map((t) => [t.id, t]))
  const changes = saved.flatMap((task) => {
    const was = earlier.get(task.id)
    if (!was) return []
    replaced.set(key(task.id, task.version), was.version)
    groupsAfter.set(key(task.id, task.version), [...task.groupIds])
    return [{ id: task.id, previousGroupIds: [...was.groupIds], version: task.version }]
  })
  if (changes.length === 0) return
  undo.entries.push({ label, changes })
  trim()
}

/**
 * Undoing a change gives the task a new version, but leaves it as the change before did. So that one
 * is moved on to the new version, or it would be refused as changed elsewhere.
 */
function carryVersions(undone: UndoEntry, saved: Task[]): void {
  const sent = new Map(undone.changes.map((c) => [c.id, c.version]))
  for (const task of saved) {
    const base = replaced.get(key(task.id, sent.get(task.id)!))
    if (base === undefined) continue
    for (const entry of undo.entries) {
      for (const change of entry.changes) {
        if (change.id !== task.id || change.version !== base) continue
        change.version = task.version
        const groups = groupsAfter.get(key(task.id, base))
        if (groups) groupsAfter.set(key(task.id, task.version), groups)
        const further = replaced.get(key(task.id, base))
        if (further !== undefined) replaced.set(key(task.id, task.version), further)
      }
    }
  }
}

/** The groups the next undo would take a task out of or put it back in; null when that is not known. */
export function undoChanges(): number[] | null {
  const entry = undo.entries.at(-1)
  if (!entry) return null
  const changed = new Set<number>()
  for (const { id, previousGroupIds, version } of entry.changes) {
    const now = groupsAfter.get(key(id, version))
    if (!now) return null
    for (const group of [...now, ...previousGroupIds]) {
      if (now.includes(group) !== previousGroupIds.includes(group)) changed.add(group)
    }
  }
  return [...changed].sort((a, b) => a - b)
}

async function undoNewest(client: typeof api): Promise<DropResult> {
  const entry = undo.entries.pop()
  if (!entry) return emptyResult()
  const at = undo.entries.length
  const changes = entry.changes.map((c) => ({ id: c.id, version: c.version, groupIds: [...c.previousGroupIds] }))
  const result = emptyResult()
  const temporary = new Set<number>()
  try {
    return await saveGroups(changes, client, result, temporary)
  } finally {
    carryVersions(entry, result.saved)
    // What a 401 left untried, and what failed only for now, goes back where it was. A change that
    // was refused does not, or it would stay in the way of the ones before it.
    const settled = new Set([
      ...result.saved.map((t) => t.id),
      ...result.changedElsewhere,
      ...result.failed.filter((id) => !temporary.has(id)),
    ])
    const left = entry.changes.filter((c) => !settled.has(c.id))
    if (left.length > 0) {
      undo.entries.splice(at, 0, { label: entry.label, changes: left })
      trim()
    }
  }
}

let last: Promise<unknown> = Promise.resolve()

/**
 * Gives the tasks of the newest change their earlier groups back and drops it from the list. Tasks
 * changed since are reported in `changedElsewhere`; without a change to undo the result is empty.
 * Tasks that failed for now (no answer, or a 5xx) stay in the list, as does what was not undone when
 * a 401 throws a DropInterruptedError. Calls run one after another.
 */
export function undoLast(client = api): Promise<DropResult> {
  const run = last.then(() => undoNewest(client))
  last = run.catch(() => {})
  return run
}
