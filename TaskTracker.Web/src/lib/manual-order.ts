import type { TaskQuery } from '../api/tasks'
import type { Task } from '../api/types'
import { BOARD_STATUSES } from './board'
import { combineQueries } from './filter'

// The Board's Manual sort. The API keeps one order per parent (the top-level tasks are one list, each
// task's subtasks another), so a column shows its tasks as a tree: top-level tasks in their order, and
// under each its subtasks in theirs. A parent that is not in the column is only a heading there.

export type Row = { task: Task; depth: number; heading: boolean }

/** Where among its siblings to put a task. */
export type Place = { before: number } | { after: number }

type Lookup = (id: number) => Task | undefined

const byRank = (a: Task, b: Task) => a.rank - b.rank || a.id - b.id

/** The rows of a column holding `items`; `lookup` knows their parents. */
export function arrange(items: readonly Task[], lookup: Lookup): Row[] {
  const own = new Map(items.map((t) => [t.id, t]))
  const children = new Map<number | null, Task[]>()
  const added = new Set<number>()
  for (const item of items) {
    // Up from the task until the top, or a branch that is there already.
    let task: Task | undefined = item
    while (task && !added.has(task.id)) {
      added.add(task.id)
      const parent: Task | undefined =
        task.parentId === null ? undefined : (own.get(task.parentId) ?? lookup(task.parentId))
      const under = parent?.id ?? null
      const list = children.get(under)
      if (list) list.push(task)
      else children.set(under, [task])
      task = parent
    }
  }
  const rows: Row[] = []
  const visit = (under: number | null, depth: number) => {
    for (const task of (children.get(under) ?? []).sort(byRank)) {
      rows.push({ task, depth, heading: !own.has(task.id) })
      visit(task.id, depth + 1)
    }
  }
  visit(null, 0)
  return rows
}

/**
 * Where `dragged` would go when held over the upper or lower half of the row of task `over`: before or
 * after the sibling it is over, or after that sibling's block when it is over one of its subtasks.
 * `anchor` is the sibling. Null outside its own siblings, and over itself.
 */
export function reorderTarget(
  dragged: Task,
  over: number,
  upper: boolean,
  lookup: Lookup,
): { anchor: number; request: Place } | null {
  let at = lookup(over)
  while (at && at.id !== dragged.id && at.parentId !== dragged.parentId) {
    at = at.parentId === null ? undefined : lookup(at.parentId)
  }
  if (!at || at.id === dragged.id) return null
  const before = upper && at.id === over
  return { anchor: at.id, request: before ? { before: at.id } : { after: at.id } }
}

/** The move one sibling up (-1) or down (1) among those the column shows; null at an end. */
export function neighbourMove(rows: readonly Row[], id: number, by: -1 | 1): Place | null {
  const task = rows.find((r) => r.task.id === id)?.task
  if (!task) return null
  const siblings = rows.filter((r) => r.task.parentId === task.parentId)
  const other = siblings[siblings.findIndex((r) => r.task.id === id) + by]
  if (!other) return null
  return by < 0 ? { before: other.task.id } : { after: other.task.id }
}

/** The most the API gives in one page, and the most the Manual sort loads. */
const PAGE = 500
export const MANUAL_MAX = 2000
/** With more parents missing than this, reading the open tasks is cheaper than asking for each. */
const ONE_BY_ONE = 4

type List = (query: TaskQuery) => Promise<{ items: Task[]; total: number }>

async function everyPage(query: TaskQuery, list: List): Promise<{ items: Task[]; truncated: boolean }> {
  const items = new Map<number, Task>()
  let offset = 0
  for (;;) {
    const page = await list({ ...query, limit: PAGE, offset })
    for (const task of page.items) items.set(task.id, task)
    offset += page.items.length
    const done = page.items.length === 0 || offset >= page.total
    if (done || offset >= MANUAL_MAX) return { items: [...items.values()], truncated: !done }
  }
}

export type ManualLoad = {
  /** The open tasks that match the filter. */
  tasks: Task[]
  /** Those, and every parent above them. */
  known: Map<number, Task>
  truncated: boolean
}

/** All a Manual Board shows: it cannot page by column, as a task's place depends on its parents'. */
export async function loadManual(filter: TaskQuery, list: List, get: (id: number) => Promise<Task>): Promise<ManualLoad> {
  const query = combineQueries({ status: [...BOARD_STATUSES] }, filter)
  if (!query) return { tasks: [], known: new Map(), truncated: false }
  const { items: tasks, truncated } = await everyPage(query, list)
  const known = new Map(tasks.map((t) => [t.id, t]))

  const gone = new Set<number>()
  const missing = () => {
    const ids = new Set<number>()
    for (const task of tasks) {
      let at: Task = task
      while (at.parentId !== null) {
        const parent = known.get(at.parentId)
        if (!parent) {
          if (!gone.has(at.parentId)) ids.add(at.parentId)
          break
        }
        at = parent
      }
    }
    return [...ids]
  }

  let wanted = missing()
  if (wanted.length > ONE_BY_ONE) {
    const open = await everyPage({ status: [...BOARD_STATUSES], sort: 'Rank' }, list)
    for (const task of open.items) if (!known.has(task.id)) known.set(task.id, task)
    wanted = missing()
  }
  while (wanted.length > 0) {
    await Promise.all(
      wanted.slice(0, ONE_BY_ONE).map(async (id) => {
        try {
          known.set(id, await get(id))
        } catch (e) {
          // Deleted meanwhile: its subtasks are shown as top-level until the next load.
          if ((e as { status?: number }).status !== 404) throw e
          gone.add(id)
        }
      }),
    )
    wanted = missing()
  }
  return { tasks, known, truncated }
}
