import { api } from '../api/client'
import { listTasks } from '../api/tasks'
import type { Task } from '../api/types'
import { offMapReason } from '../lib/group-map/find'
import { filter } from './filter.svelte'
import { handleApiError } from './session.svelte'

/*
 * The tasks the top bar's search offers to go to on the Group map. It asks for the text alone, so
 * that a task the other filters or the map leave out is still listed, and can be explained.
 */

export const search = $state({
  results: [] as Task[],
  /** How many tasks match, of which `results` are the first. */
  total: 0,
  /** The text the results are for; '' while there are none. */
  text: '',
  failed: false,
  /** The result chosen, until the map takes it. */
  picked: null as Task | null,
})

const SHOWN = 10

/** Hands a chosen result to the Group map. */
export function pickResult(task: Task): void {
  search.picked = task
  // Or the text would go on hiding every other task. For one the map cannot show it stays, to choose again.
  if (offMapReason(task) === null) filter.search = ''
}

/** Goes up with every search, so that late answers to earlier ones are dropped. */
let latest = 0

function show(text: string, results: Task[], total: number, failed = false): void {
  Object.assign(search, { text, results, total, failed })
}

export function clearSearch(): void {
  latest++
  show('', [], 0)
}

/** Fills the results for `text`. Never rejects; a 401 sends the user to sign in. */
export async function findTasks(text: string, client = api): Promise<void> {
  const wanted = text.trim()
  if (!wanted) {
    clearSearch()
    return
  }
  const request = ++latest
  try {
    const page = await listTasks({ search: wanted, limit: SHOWN }, client)
    if (request === latest) show(wanted, page.items, page.total)
  } catch (e) {
    if (request !== latest || handleApiError(e)) return
    console.error('Could not search.', e)
    show(wanted, [], 0, true)
  }
}
