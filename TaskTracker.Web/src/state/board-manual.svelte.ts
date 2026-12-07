import { api } from '../api/client'
import { getTask, listTasks, type TaskQuery } from '../api/tasks'
import type { Status, Task } from '../api/types'
import { loadManual, type ManualLoad } from '../lib/manual-order'

// The Manual sort loads the whole Board at once, and its columns share that one load.

/** The parents the columns draw their trees with, and whether there are more tasks than are loaded. */
export const manual = $state({ known: new Map<number, Task>(), truncated: false })

let current: { key: string; load: Promise<ManualLoad> } | null = null

/** One column's share of the load for this filter and data revision, as a page of all its tasks. */
export async function manualColumn(
  filter: TaskQuery,
  status: Status,
  revision: number,
  client = api,
): Promise<{ items: Task[]; total: number }> {
  const key = `${revision} ${JSON.stringify(filter)}`
  let mine = current
  if (mine?.key !== key) {
    const started = {
      key,
      load: loadManual(
        filter,
        (query) => listTasks(query, client),
        (id) => getTask(id, client),
      ),
    }
    current = mine = started
    // Taken in before the columns, which asked later, get their tasks.
    started.load.then(
      ({ known, truncated }) => {
        if (current === started) Object.assign(manual, { known, truncated })
      },
      // A retry loads again.
      () => {
        if (current === started) current = null
      },
    )
  }
  const { tasks } = await mine.load
  const items = tasks.filter((task) => task.status === status)
  return { items, total: items.length }
}

/** The next visit to the Board loads again. */
export function forgetManual(): void {
  current = null
}
