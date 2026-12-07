import { cardRows } from '../lib/card-content'
import { untrack } from 'svelte'
import { SvelteMap } from 'svelte/reactivity'
import { api, UnauthorizedError } from '../api/client'
import { countTasks, listTasks, type TaskQuery } from '../api/tasks'
import { OPEN_STATUSES, type Task } from '../api/types'
import { weekRange } from '../lib/dashboard'
import { isOverdue } from '../lib/due'
import { combineQueries, toTaskQuery } from '../lib/filter'
import { overlaps, type Rect } from '../lib/group-map/geometry'
import { drawnParents, layoutGroups, type LayoutGroup } from '../lib/group-map/groups-layout'
import { hintsFromTasks } from '../lib/group-map/hints'
import { coversExactly, loadLayout, saveLayout, structureKey } from '../lib/group-map/layout-cache'
import {
  EVICT_ABOVE,
  GROUP_PAGE,
  MAX_GROUP_PAGES,
  NO_GROUP_MAX_PAGES,
  SAMPLE_SIZE,
  applyPage,
  groupPageQuery,
  nextLoads,
  sampleQuery,
  type Cursor,
} from '../lib/group-map/loader'
import { cardBox, type Overflow, type Placed, placeTasks } from '../lib/group-map/place-tasks'
import { hasDrawnGroup, NO_GROUP, placementFor, withAncestors } from '../lib/group-map/regions'
import type { Lod } from '../lib/group-map/viewport'
import { groupWeights } from '../lib/group-map/weights'
import { data } from './data.svelte'
import { filter } from './filter.svelte'
import { handleApiError, session } from './session.svelte'

/*
 * What the Group map shows: where the groups are, which tasks are loaded and where their cards go, and
 * the counts of each group. The layout does not depend on the filter and survives reset(); tasks and
 * counts follow the filter, so the view calls reset() when it or data.revision changes. The counts
 * survive a reset() too while the filter, data.revision and the day are those they were counted for.
 *
 * Calling these functions from an effect makes it depend on nothing, so the effect must itself read
 * what it should run again for (data.groups, the filter, data.revision).
 */

/** Open, top-level tasks of a group (its nested groups included) that match the filter. */
export type GroupStats = {
  open: number
  overdue: number
  dueThisWeek: number
  waiting: number
  /** Waiting tasks to chase up: their follow-up date is today or earlier. */
  followUpDue: number
  /** Set when not every task could be gone through: the counts are the least there are. */
  more?: boolean
}

export const map = $state({
  /** Replaced as a whole by a new layout, never changed in place. */
  rects: new Map<number, Rect>(),
  placed: [] as Placed[],
  overflow: [] as Overflow[],
  // $state does not track what happens inside a Map, so the two that change in place are SvelteMaps.
  tasks: new SvelteMap<number, Task>() as Map<number, Task>,
  stats: new SvelteMap<number, GroupStats>() as Map<number, GroupStats>,
  /** While what a new layout is made from is on its way: the sample, then the group counts. */
  loadingSample: false,
  error: '',
})

/** Page requests, and count requests of either kind, running at once. */
const MAX_REQUESTS = 4

/** While pages arrive, the cards are placed again at most this often: it takes long with many tasks. */
const PLACE_EVERY_MS = 150

const LAYOUT_ERROR = 'Could not load the group map.'
const RETIDY_ERROR = 'Could not re-tidy the map.'
const TASKS_ERROR = 'Could not load some tasks.'
const STATS_ERROR = 'Could not load group counts.'

/** Logs a failed request and shows `message`; a 401 only sends the user to sign in. */
function fail(e: unknown, message: string): void {
  if (handleApiError(e)) return
  console.error(message, e)
  map.error = message
}

// The layout. It lasts as long as the groups keep their ids and parents, also between visits.

let parents = $state.raw<ReadonlyMap<number, number | null>>(new Map())
let layoutKey: string | null = null
/** The newest tasks, for the overlap hints. Kept once loaded. */
let sample: Promise<Task[]> | null = null

/**
 * The nearest drawn ancestor of every group, archived ones too, with cycles cut (see drawnParents). It
 * changes together with map.rects, or when an archived group moves.
 */
export function groupParents(): ReadonlyMap<number, number | null> {
  return parents
}

async function fetchSample(client: typeof api): Promise<Task[]> {
  map.loadingSample = true
  try {
    const tasks: Task[] = []
    while (tasks.length < SAMPLE_SIZE) {
      // The unfiltered query is never ruled out.
      const page = await listTasks(sampleQuery({}, tasks.length)!, client)
      tasks.push(...page.items)
      if (page.items.length === 0 || tasks.length >= page.total) break
    }
    if (map.error === LAYOUT_ERROR) map.error = ''
    return tasks
  } catch (e) {
    // Fetched again by the next call.
    sample = null
    throw e
  } finally {
    map.loadingSample = false
  }
}

/** The groups are still on their way; the view calls again when they arrive. */
const groupsPending = () => data.loading && data.groups.length === 0

const currentTree = () => drawnParents([...data.groups, ...data.archivedGroups])

/** The groups to draw, each nested in its nearest drawn ancestor. Their sizes are not worked out yet. */
const layoutInput = (tree: ReadonlyMap<number, number | null>): LayoutGroup[] =>
  data.groups.filter((g) => !g.archived).map((g) => ({ id: g.id, parentId: tree.get(g.id) ?? null, weight: 0 }))

/** Changes when the layout of data.groups would: other groups, or other nesting. */
const currentKey = () => structureKey(layoutInput(currentTree()))

const sameTree = (a: ReadonlyMap<number, number | null>, b: ReadonlyMap<number, number | null>) =>
  a.size === b.size && [...a].every(([id, parent]) => b.get(id) === parent)

/** Takes the tree, and the rectangles if new ones came with it. */
function applyTree(tree: Map<number, number | null>, rects?: Map<number, Rect>): void {
  parents = tree
  if (rects) map.rects = rects
  // Cards keep their places only within one layout and tree.
  shown = []
  remembered.clear()
  place()
}

function applyLayout(key: string, tree: Map<number, number | null>, rects: Map<number, Rect>): void {
  layoutKey = key
  applyTree(tree, rects)
}

/**
 * The open top-level tasks of each group, whatever the filter says, MAX_REQUESTS at a time. A group
 * whose count fails is left out. Only a 401 rejects, and no more are sent after one.
 */
async function countOpen(ids: number[], client: typeof api): Promise<Map<number, number>> {
  const counts = new Map<number, number>()
  let next = 0
  let refused: UnauthorizedError | undefined
  const worker = async () => {
    while (!refused && next < ids.length) {
      const id = ids[next++]
      try {
        counts.set(id, await countTasks({ status: [...OPEN_STATUSES], groupId: [id], topLevel: true }, client))
      } catch (e) {
        if (e instanceof UnauthorizedError) refused = e
        else console.warn('Could not count the tasks of a group.', e)
      }
    }
  }
  map.loadingSample = true
  try {
    await Promise.all(Array.from({ length: Math.min(MAX_REQUESTS, ids.length) }, worker))
  } finally {
    map.loadingSample = false
  }
  if (refused) throw refused
  return counts
}

/** The counts under way for a layout, so that calls arriving meanwhile do not send them again. */
let weighing: { key: string; counts: Promise<Map<number, number>> } | null = null

/**
 * Counts the groups, then lays data.groups out from the counts and from the overlaps in `tasks`, and
 * keeps the layout for the next visit. `wanted` is asked once the counts are in. False when nothing was
 * laid out. Rejects only with an UnauthorizedError.
 */
async function computeLayout(tasks: Task[], client: typeof api, wanted: () => boolean = () => true): Promise<boolean> {
  const key = untrack(currentKey)
  if (weighing?.key !== key) {
    const ids = untrack(() => layoutInput(currentTree()).map((g) => g.id))
    const mine = { key, counts: countOpen(ids, client) }
    weighing = mine
    const done = () => {
      if (weighing === mine) weighing = null
    }
    void mine.counts.then(done, done)
  }
  const counts = await weighing.counts

  // The groups changed while they were counted: the call made for the new ones lays them out.
  if (groupsPending() || currentKey() !== key || !wanted()) return false
  const tree = currentTree()
  const input = layoutInput(tree)
  const taskCounts = new Map(data.groups.map((g) => [g.id, g.taskCount]))
  const weights = groupWeights(
    input.map((g) => ({ ...g, taskCount: taskCounts.get(g.id)! })),
    counts,
    tasks,
    tree,
  )
  const groups = input.map((g) => ({ ...g, weight: weights.get(g.id)! }))
  // The API does not count tasks without a group, so the sample sizes their area.
  const drawn = new Set(input.map((g) => g.id))
  const ungrouped = { id: NO_GROUP, parentId: null, weight: tasks.filter((t) => !hasDrawnGroup(t.groupIds, tree, drawn)).length }
  const rects = layoutGroups([...groups, ungrouped], hintsFromTasks(tasks))
  applyLayout(key, tree, rects)
  // Without groups there is nothing worth keeping, and it may only be that they did not load.
  // Nor one sized partly by guess: the next visit counts again.
  if (groups.length > 0 && counts.size === input.length) saveLayout(key, rects)
  return true
}

/**
 * True when data.groups are laid out, taking this browser's saved layout for them if need be.
 */
function restoreLayout(): boolean {
  if (groupsPending()) return false
  const tree = currentTree()
  const groups = layoutInput(tree)
  const key = structureKey(groups)
  if (key === layoutKey) {
    // An archived group may have moved, which moves its tasks and nothing else.
    if (!sameTree(tree, parents)) applyTree(tree)
    return true
  }
  const rects = loadLayout(key)
  if (!rects || !coversExactly(rects, [...groups.map((g) => g.id), NO_GROUP])) return false
  applyLayout(key, tree, rects)
  return true
}

/**
 * Lays out data.groups, unless they are laid out already or this browser has a layout for them. Safe
 * to call at any time: call it when the map opens and whenever data.groups changes.
 */
export async function initMap(client = api): Promise<void> {
  if (untrack(restoreLayout)) return
  try {
    const tasks = await (sample ??= fetchSample(client))
    if (groupsPending() || restoreLayout()) return
    // Another call may have laid them out, or found a saved layout, while they were counted.
    await computeLayout(tasks, client, () => !restoreLayout())
  } catch (e) {
    // Another call may have found a saved layout meanwhile; then these requests were not needed.
    if (!untrack(restoreLayout)) fail(e, LAYOUT_ERROR)
  }
}

/** Goes up with every retidy, so that only the latest one is laid out. */
let tidying = 0

/**
 * Lays data.groups out again from the newest tasks and counts, whatever is saved, and places every card
 * anew. False when that could not be done, or a later call took its place; the layout then stays.
 * Never rejects.
 */
export async function retidy(client = api): Promise<boolean> {
  const mine = ++tidying
  const latest = () => mine === tidying
  try {
    const tasks = await (sample = fetchSample(client))
    if (!latest() || groupsPending()) return false
    // Counts already under way may be from before what this call is for.
    weighing = null
    if (!(await computeLayout(tasks, client, latest))) return false
  } catch (e) {
    fail(e, RETIDY_ERROR)
    return false
  }
  if (map.error === RETIDY_ERROR) map.error = ''
  return true
}

// Placement.

/** A task with content to show gets a tall card. */
const rowsOf = (task: object) => cardRows(task as Task)

/** What map.placed holds, without the $state proxy, which is slow to read through. */
let shown: Placed[] = []
/** Where each task's card last was in this layout, so that a task loaded again goes back there. */
const remembered = new Map<number, Placed>()
/** How many tasks of each group are past its last page. */
const unloaded = new Map<number, number>()
let placeTimer: ReturnType<typeof setTimeout> | undefined

/** Puts the loaded tasks on the map; cards already there stay where they are. */
function place(): void {
  clearTimeout(placeTimer)
  placeTimer = undefined
  if (map.rects.size === 0) return
  // The shown cards come first, so that no task coming back takes the place of one of them.
  const previous = [...shown, ...remembered.values()]
  const { placed, overflow } = placeTasks([...map.tasks.values()], map.rects, parents, previous, rowsOf)
  shown = placed
  for (const card of placed) remembered.set(card.id, card)
  map.placed = placed

  const hidden = new Map(overflow.map((o) => [o.main, o.count]))
  for (const [id, count] of unloaded) hidden.set(id, (hidden.get(id) ?? 0) + count)
  map.overflow = [...hidden].map(([main, count]) => ({ main, count })).sort((a, b) => a.main - b.main)
}

/** Places soon, together with whatever else arrives until then. */
function placeSoon(): void {
  placeTimer ??= setTimeout(place, PLACE_EVERY_MS)
}

/**
 * Takes the server's new copy of tasks already on the map, so that their cards move, and their
 * versions are current, before the reload brings them again.
 */
export function updateTasks(saved: Task[]): void {
  untrack(() => {
    const known = saved.filter((task) => map.tasks.has(task.id))
    if (known.length === 0) return
    for (const task of known) map.tasks.set(task.id, task)
    place()
  })
}

// Loading. reset() starts it over.

/** Goes up on every reset, so that answers to earlier requests can be told apart. */
let generation = 0
const cursors = new Map<number, Cursor>()
/** The groups whose pages brought each task. */
const loadedBy = new Map<number, Set<number>>()
const failedLoads = new Set<number>()
/** Groups that lost tasks while a page was on its way: they start over when it arrives. */
const restart = new Set<number>()
/** Tasks from before the last reset() that no page has brought again yet. */
const stale = new Set<number>()
const running = new Set<Promise<void>>()
/** The filter's query the latest pages were asked with. */
let loadedFilter = JSON.stringify({})
/** The filter has changed since: the tasks from before the reset() may not match it. */
let refiltered = false
/** What the latest ensureLoaded asked for. */
let wanted: { visible: number[]; lod: Lod; base: TaskQuery; client: typeof api } | null = null
/** The task findCard is looking for, and the group whose pages should bring it. */
let sought: { task: number; group: number } | null = null

/** Whether a task is on the map as the latest loading left it, not from before a reset(). */
const isCurrent = (id: number) => map.tasks.has(id) && !stale.has(id)

const fresh = (): Cursor => ({ loaded: 0, total: null, loading: false })

/** Starts as many pages of the wanted groups as may run. */
function startLoads(): void {
  if (!wanted) return
  const { visible, lod, base, client } = wanted
  // The groups with the fewest tasks first, so that every group shows its first ones early.
  const loaded = (id: number) => cursors.get(id)?.loaded ?? 0
  const usable = visible.filter((id) => !failedLoads.has(id)).sort((a, b) => loaded(a) - loaded(b))
  let ruledOut: boolean
  const start = (id: number) => {
    const cursor = cursors.get(id) ?? fresh()
    const query = groupPageQuery(id, base, cursor.loaded)
    if (!query) {
      // The filter excludes every task: the group is complete, and its turn goes to the next one.
      cursors.set(id, { ...cursor, total: cursor.loaded })
      ruledOut = true
      return
    }
    cursors.set(id, { ...cursor, loading: true })
    const started = generation
    const load: Promise<void> = loadPage(id, cursor, query, client).finally(() => {
      running.delete(load)
      // After a reset(), only the next ensureLoaded says what to load.
      if (started !== generation) return
      startLoads()
      if (running.size === 0) settle()
    })
    running.add(load)
  }
  do {
    ruledOut = false
    // The group searched for goes first, and is loaded whatever the zoom.
    if (sought && !isCurrent(sought.task) && !failedLoads.has(sought.group)) {
      nextLoads([sought.group], cursors, 'full', MAX_REQUESTS).forEach(start)
    }
    nextLoads(usable, cursors, lod, MAX_REQUESTS).forEach(start)
  } while (ruledOut)
}

/** Loading is over: drops what a reload did not bring again, and places what is still waiting. */
function settle(): void {
  // Nothing is loaded for the overview, so nothing could take the place of the tasks from before a
  // reset(). They stay, unless the filter changed: then they would be selectable against it.
  const replaced = wanted?.lod !== 'overview' || refiltered
  const dropped = replaced && stale.size > 0
  if (dropped) {
    for (const id of stale) map.tasks.delete(id)
    stale.clear()
  }
  if (dropped || placeTimer !== undefined) place()
}

async function loadPage(id: number, cursor: Cursor, query: TaskQuery, client: typeof api): Promise<void> {
  const started = generation
  let page: Awaited<ReturnType<typeof listTasks>>
  try {
    page = await listTasks(query, client)
  } catch (e) {
    if (started !== generation) return
    restart.delete(id)
    cursors.set(id, { ...cursor, loading: false })
    failedLoads.add(id)
    fail(e, TASKS_ERROR)
    // Every other request would be refused too.
    if (session.needsLogin) wanted = null
    return
  }
  if (started !== generation) return
  // The page starts where tasks have since been dropped.
  if (restart.delete(id)) {
    cursors.set(id, fresh())
    return
  }

  const next = applyPage(cursor, page)
  // The API cannot ask for tasks without a group, so they are picked out of pages of all of them.
  const maxPages = id === NO_GROUP ? NO_GROUP_MAX_PAGES : MAX_GROUP_PAGES
  if (next.loaded >= maxPages * GROUP_PAGE && next.loaded < page.total) {
    // NO_GROUP's total counts the grouped tasks too, so it says nothing about those left out.
    if (id !== NO_GROUP) unloaded.set(id, page.total - next.loaded)
    next.total = next.loaded
  }
  cursors.set(id, next)

  for (const task of id === NO_GROUP ? page.items.filter((t) => !hasDrawnGroup(t.groupIds, parents, map.rects)) : page.items) {
    map.tasks.set(task.id, task)
    stale.delete(task.id)
    const groups = loadedBy.get(task.id)
    if (groups) groups.add(id)
    else loadedBy.set(task.id, new Set([id]))
  }
  placeSoon()
}

/**
 * Loads the tasks of the visible groups, page after page, until each has them all or MAX_GROUP_PAGES
 * pages of them, a later call asks for other groups, or reset() is called. Nothing is loaded for the
 * overview.
 * A group that failed is left alone until reset(). Resolves when no page is on its way, with the cards
 * placed; never rejects.
 */
export async function ensureLoaded(visible: number[], lod: Lod, client = api): Promise<void> {
  untrack(() => {
    wanted = { visible: [...visible], lod, base: toTaskQuery(filter), client }
    if (lod !== 'overview') loadedFilter = JSON.stringify(wanted.base)
    startLoads()
    if (running.size === 0) settle()
  })
  while (running.size > 0) await Promise.race(running)
}

// Going to one task.

/** What findCard came to. `main` is the group the task's card belongs in. */
export type Found =
  | { state: 'found'; card: Placed }
  /** 'hidden': there is no slot for it. 'capped': its group has more tasks than are loaded. */
  | { state: 'hidden' | 'capped' | 'absent' | 'failed'; main: number }
  /** A reset() or a newer search came first; ask again if the task is still wanted. */
  | { state: 'stale' }

/** Goes up with every search, so that an older one can tell it has been overtaken. */
let searches = 0

/** Gives up the search under way, if any: it comes back 'stale' and loads nothing more. */
export function cancelFind(): void {
  searches++
  sought = null
}

/**
 * Finds the card of an open top-level task, loading its group's pages from where they got to, up to
 * the group's page cap, until the task is there. Call it after ensureLoaded, which says how to load,
 * and with the layout there. Never rejects.
 */
export async function findCard(task: Pick<Task, 'id' | 'groupIds'>): Promise<Found> {
  const search = ++searches
  const started = generation
  const overtaken = () => search !== searches || started !== generation
  const main = untrack(() => placementFor(task.groupIds, map.rects, parents).main)
  const complete = () => {
    const cursor = cursors.get(main)
    return cursor !== undefined && !cursor.loading && cursor.total !== null && cursor.loaded >= cursor.total
  }

  sought = { task: task.id, group: main }
  try {
    while (untrack(() => !isCurrent(task.id)) && !complete() && !failedLoads.has(main)) {
      if (!wanted) return { state: 'stale' }
      untrack(startLoads)
      // The filter rules the group out, so there is nothing to wait for.
      if (running.size === 0) break
      await Promise.race(running)
      if (overtaken()) return { state: 'stale' }
    }
  } finally {
    if (search === searches) sought = null
  }

  return untrack((): Found => {
    if (!isCurrent(task.id)) {
      if (failedLoads.has(main)) return { state: 'failed', main }
      // NO_GROUP's pages hold every task, so for it only the number of them tells.
      const capped =
        main === NO_GROUP
          ? (cursors.get(main)?.loaded ?? 0) >= NO_GROUP_MAX_PAGES * GROUP_PAGE
          : unloaded.has(main)
      return { state: capped ? 'capped' : 'absent', main }
    }
    // It may have arrived after the cards were last placed.
    place()
    const card = shown.find((p) => p.id === task.id)
    return card ? { state: 'found', card } : { state: 'hidden', main }
  })
}

// Counts.

/** The loads under way whose answers are wanted, by group. One that is taken out is given up. */
const countsRunning = new Map<number, { done?: Promise<void> }>()
const failedStats = new Set<number>()
let counting = 0
const countQueue: (() => void)[] = []
/** What map.stats, and the loads under way, are counted for. */
let countedFor = { view: '', revision: -1 }

/** The filter and the day, which the counts depend on: overdue and this week move with it. */
const statsView = () => JSON.stringify([toTaskQuery(filter), weekRange(new Date()).from])

/** Forgets the counts when they were counted for another filter, day or data.revision. */
function syncStats(): void {
  const view = statsView()
  if (countedFor.view === view && countedFor.revision === data.revision) return
  countedFor = { view, revision: data.revision }
  countsRunning.clear()
  failedStats.clear()
  map.stats.clear()
}

/** Sends a request once one is free; null when the answer is not wanted any more. */
async function inTurn<T>(request: () => Promise<T>, wanted: () => boolean): Promise<T | null> {
  while (counting >= MAX_REQUESTS) await new Promise<void>((resolve) => countQueue.push(resolve))
  counting++
  try {
    return wanted() ? await request() : null
  } catch (e) {
    // Before the next in line goes: every other request would be refused too.
    if (handleApiError(e)) stopStats()
    throw e
  } finally {
    counting--
    countQueue.shift()?.()
  }
}

/**
 * The counts of the tasks with no group on the map, gone through page by page here: the API cannot ask
 * for them. Null when the answer is not wanted any more.
 */
async function countUngrouped(base: TaskQuery, wanted: () => boolean, client: typeof api): Promise<GroupStats | null> {
  const now = new Date()
  const { from: today, to } = weekRange(now)
  const stats: GroupStats = { open: 0, overdue: 0, dueThisWeek: 0, waiting: 0, followUpDue: 0 }
  let offset = 0
  for (let pages = 0; pages < NO_GROUP_MAX_PAGES; pages++) {
    const query = groupPageQuery(NO_GROUP, base, offset)
    if (!query) return stats
    const page = await inTurn(() => listTasks(query, client), wanted)
    if (!page) return null
    for (const task of page.items) {
      if (hasDrawnGroup(task.groupIds, parents, map.rects)) continue
      const due = task.dueDate?.slice(0, 10)
      stats.open++
      if (isOverdue(task, now)) stats.overdue++
      if (due && due >= today && due <= to) stats.dueThisWeek++
      if (task.status !== 'Waiting') continue
      stats.waiting++
      if (task.followUpDate && task.followUpDate.slice(0, 10) <= today) stats.followUpDue++
    }
    offset += page.items.length
    if (page.items.length === 0 || offset >= page.total) return stats
  }
  return { ...stats, more: true }
}

async function loadStats(id: number, base: TaskQuery, wanted: () => boolean, client: typeof api): Promise<void> {
  const { from: today, to } = weekRange(new Date())
  const open = [...OPEN_STATUSES]
  const view: TaskQuery = { groupId: [id], topLevel: true }
  const count = (more: TaskQuery) => {
    const query = combineQueries({ ...view, ...more }, base)
    return query ? inTurn(() => countTasks(query, client), wanted) : Promise.resolve(0)
  }
  try {
    if (id === NO_GROUP) {
      const stats = await countUngrouped(base, wanted, client)
      if (stats && wanted()) map.stats.set(id, stats)
      return
    }
    const [all, overdue, dueThisWeek, waiting, followUpDue] = await Promise.all([
      count({ status: open }),
      count({ overdue: true }),
      count({ status: open, dueFrom: today, dueTo: to }),
      count({ status: ['Waiting'] }),
      count({ status: ['Waiting'], followUpTo: today }),
    ])
    if (!wanted()) return
    map.stats.set(id, {
      open: all!,
      overdue: overdue!,
      dueThisWeek: dueThisWeek!,
      waiting: waiting!,
      followUpDue: followUpDue!,
    })
  } catch (e) {
    if (!wanted()) return
    failedStats.add(id)
    fail(e, STATS_ERROR)
  }
}

/**
 * Counts the visible groups that have no counts yet. NO_GROUP takes many requests, so ask for it only
 * where its counts show. A group that failed is left alone until reset(). Never rejects.
 */
export async function ensureStats(visible: number[], client = api): Promise<void> {
  // Untracked, or an effect would run again for each group counted.
  const waits = untrack(() => {
    syncStats()
    const base = toTaskQuery(filter)
    return visible
      .filter((id) => !map.stats.has(id) && !failedStats.has(id))
      .map((id) => {
        const running = countsRunning.get(id)
        if (running) return running.done
        const load: { done?: Promise<void> } = {}
        const wanted = () => countsRunning.get(id) === load
        countsRunning.set(id, load)
        load.done = loadStats(id, base, wanted, client).finally(() => {
          if (wanted()) countsRunning.delete(id)
        })
        return load.done
      })
  })
  await Promise.all(waits)
}

/** Sends none of the count requests still waiting, and ignores the answers to those sent. */
export function stopStats(): void {
  countsRunning.clear()
}

/**
 * Says that data.revision has moved on from `since` only because tasks joined or left the groups in
 * `changed`: just their counts, and those of the groups above them, are out of date. Call it right after
 * bump(). With a filter on groups every count may be, so then all of them go at the next reset().
 */
export function recountGroups(changed: number[], since: number): void {
  untrack(() => {
    if (countedFor.revision !== since || countedFor.view !== statsView() || filter.groupIds.length > 0) return
    countedFor.revision = data.revision
    // A task that joined or left a group may have left or joined the no group area.
    for (const id of [...withAncestors(changed, parents), NO_GROUP]) {
      map.stats.delete(id)
      countsRunning.delete(id)
      failedStats.delete(id)
    }
  })
}

// Dropping what is far away.

/**
 * When more than EVICT_ABOVE tasks are loaded, drops those outside the area three times the size of
 * `visibleWorld` around it, and has the groups that brought them load from the start again. A task
 * without a card counts as being where its group is. Tasks brought by a group that reaches into that
 * area all stay, or the group would be loaded over and over; so more than EVICT_ABOVE may stay.
 */
export function evictFar(visibleWorld: Rect): void {
  untrack(() => {
    if (map.tasks.size <= EVICT_ABOVE) return
    const { x, y, w, h } = visibleWorld
    const keep = { x: x - w, y: y - h, w: 3 * w, h: 3 * h }
    const near = (groupId: number) => {
      const rect = map.rects.get(groupId)
      return rect !== undefined && overlaps(rect, keep)
    }

    const cards = new Map(shown.map((p) => [p.id, p]))
    // placementFor is costly with many groups, so it runs once per distinct set of group ids.
    const areas = new Map<string, Rect | undefined>()
    const areaOf = (task: Task): Rect | undefined => {
      const card = cards.get(task.id)
      if (card) return cardBox(card)
      const set = task.groupIds.join()
      if (!areas.has(set)) areas.set(set, map.rects.get(placementFor(task.groupIds, map.rects, parents).main))
      return areas.get(set)
    }

    const gone = [...map.tasks.values()].filter((task) => {
      // Until a reload brings a task again, which groups bring it is not known.
      if (stale.has(task.id)) return false
      if ([...(loadedBy.get(task.id) ?? [])].some(near)) return false
      const area = areaOf(task)
      return area !== undefined && !overlaps(area, keep)
    })
    if (gone.length === 0) return

    const lost = new Set<number>()
    for (const { id } of gone) {
      map.tasks.delete(id)
      for (const groupId of loadedBy.get(id) ?? []) lost.add(groupId)
      loadedBy.delete(id)
    }
    for (const id of lost) {
      unloaded.delete(id)
      // One page per group at a time: a running one is let finish, then thrown away.
      if (cursors.get(id)?.loading) restart.add(id)
      else cursors.delete(id)
    }
    shown = shown.filter((p) => map.tasks.has(p.id))
    place()
  })
}

/**
 * Starts the loading over, for a changed filter or changed data, and forgets the errors, and the counts
 * when they are for another filter or other data. The layout stays. So do the cards, until the next
 * ensureLoaded that is not for dots is through: a task it brings again keeps its place unless its groups
 * changed, and the others go.
 */
export function reset(): void {
  untrack(() => {
    generation++
    wanted = null
    sought = null
    cursors.clear()
    loadedBy.clear()
    failedLoads.clear()
    restart.clear()
    running.clear()
    unloaded.clear()
    syncStats()
    failedStats.clear()
    for (const id of map.tasks.keys()) stale.add(id)
    refiltered = JSON.stringify(toTaskQuery(filter)) !== loadedFilter
    map.error = ''
  })
}
