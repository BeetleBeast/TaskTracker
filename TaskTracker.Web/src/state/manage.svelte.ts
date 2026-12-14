import { tick } from 'svelte'
import { api, ChangedElsewhereError } from '../api/client'
import { deleteGroup, getGroup, updateGroup } from '../api/groups'
import { deleteMilestone, getMilestone, reachMilestone, updateMilestone } from '../api/milestones'
import { countTasks, createTask, listTasks, setTaskMilestone } from '../api/tasks'
import { OPEN_STATUSES, type Group, type Milestone, type Task } from '../api/types'
import { ApiError, reasonOf } from '../api/unwrap'
import {
  changedFields,
  groupFormOf,
  groupUpdate,
  milestoneFormOf,
  milestoneUpdate,
  rebaseForm,
  validateGroupEdit,
  validateMilestoneEdit,
  type GroupForm,
  type MilestoneForm,
} from '../lib/manage'
import { bump, data, loadReference, refreshMilestones } from './data.svelte'
import { filter } from './filter.svelte'
import { closePopover, drafts, openPopover, popover, type PopoverKind } from './popover.svelte'
import { handleApiError } from './session.svelte'
import { statusNotice } from './status-changes.svelte'
import { refresh } from './submit.svelte'

/* The group or milestone that is open in its window, what is typed about it, and what is done with it. */

/** How many of the tasks that stand in the way of a delete are listed. */
export const TASKS_SHOWN = 20

/** How many tasks of a milestone its window lists. */
export const MILESTONE_TASKS = 200

type Item = { id: number; name: string; version: string }

/** The tasks that hold an item in place. For a milestone, also how many are in each state. */
export type Holding = { tasks: Task[]; total: number; open: number; done: number }

type Options<T extends Item, F extends object> = {
  what: 'group' | 'milestone'
  window: PopoverKind
  known: (id: number) => T | undefined
  get: (id: number, client: typeof api) => Promise<T>
  formOf: (item: T) => F
  holding: (item: T, client: typeof api) => Promise<Holding>
}

/** Does the work and returns what to say about it. `saved` takes each new copy the server sends back. */
type Action<T, F> = (item: T, form: F, saved: (item: T) => void) => Promise<string>

function createEditor<T extends Item, F extends object>(options: Options<T, F>) {
  const { what, window, formOf } = options

  const state = $state({
    id: null as number | null,
    item: null as T | null,
    form: null as F | null,
    loading: false,
    busy: false,
    problems: [] as string[],
    /** Someone else changed it: what is shown is theirs, with the typed fields on top. */
    changedElsewhere: false,
    holding: null as Holding | null,
    holdingFailed: false,
  })

  /** Unsaved typing of windows that were closed, with the copy it was typed over. */
  const kept = new Map<number, { base: T; form: F }>()
  const running = new Set<number>()
  let opening = 0

  const copy = () => ({ item: $state.snapshot(state.item) as T, form: $state.snapshot(state.form) as F })

  function keep(): void {
    if (!state.item || !state.form) return
    const { item, form } = copy()
    if (changedFields(formOf(item), form).length === 0) kept.delete(item.id)
    else kept.set(item.id, { base: item, form })
  }

  /** Shows `item`, with whatever was typed about it on top. */
  function show(item: T): void {
    if (state.item && state.form) {
      const was = copy()
      state.form = rebaseForm(formOf(was.item), was.form, formOf(item))
    } else {
      const draft = kept.get(item.id)
      state.form = draft ? rebaseForm(formOf(draft.base), draft.form, formOf(item)) : formOf(item)
    }
    state.item = item
  }

  function clear(): void {
    state.id = null
    state.item = null
    state.form = null
    state.problems = []
    state.changedElsewhere = false
    state.loading = false
    state.holding = null
    state.holdingFailed = false
  }

  async function loadHolding(item: T, client: typeof api): Promise<void> {
    const mine = opening
    state.holdingFailed = false
    try {
      const holding = await options.holding(item, client)
      if (mine === opening) state.holding = holding
    } catch (e) {
      if (mine !== opening || handleApiError(e)) return
      console.warn(`Could not load the tasks of the ${what}.`, e)
      state.holdingFailed = true
    }
  }

  async function open(id: number, opener: HTMLElement | null, client = api): Promise<void> {
    keep()
    clear()
    const mine = ++opening
    openPopover(window, opener)
    state.id = id
    state.busy = running.has(id)
    const known = options.known(id)
    if (known) show($state.snapshot(known) as T)
    state.loading = !known
    // Its subgroups and milestones as they are now: they decide what can be done with it.
    void loadReference(client).catch((e) => console.warn('Could not reload groups and milestones.', e))
    try {
      const item = await options.get(id, client)
      if (mine !== opening) return
      show(item)
      await loadHolding(item, client)
    } catch (e) {
      if (mine !== opening || handleApiError(e)) return
      console.error(`Could not open the ${what}.`, e)
      if (e instanceof ApiError && e.status === 404) return gone(client)
      // The copy the page has is still there to work with; a save checks its version.
      if (!known) state.problems = [`Could not open the ${what}.`]
    } finally {
      if (mine === opening) state.loading = false
    }
  }

  function gone(client: typeof api): void {
    state.item = null
    state.form = null
    state.problems = [`This ${what} no longer exists.`]
    void refresh(client)
  }

  /** Closes the window, keeping what was typed for the next time. */
  function close(): void {
    keep()
    opening++
    clear()
    closePopover()
  }

  /** Closes the window and throws away what was typed. */
  function discard(): void {
    if (state.id !== null) kept.delete(state.id)
    opening++
    clear()
    closePopover()
  }

  /** The button that opened the window may be gone with the item: leave the focus in its list. */
  async function keepFocus(opener: HTMLElement | null): Promise<void> {
    if (typeof document === 'undefined' || !opener) return
    await tick()
    if (!opener.isConnected) document.querySelector<HTMLElement>(`[data-focus="${what}s"]`)?.focus()
  }

  /** Runs one change to the open item. True when it was done; the window then closes. */
  async function run(doing: string, action: Action<T, F>, client: typeof api): Promise<boolean> {
    if (state.busy || !state.item || !state.form) return false
    const { item, form } = copy()
    const here = () => state.id === item.id && popover.open === window
    let latest = item
    const saved = (next: T) => {
      latest = next
      if (state.id !== item.id) return
      state.item = next
      state.form = formOf(next)
    }
    state.busy = true
    state.problems = []
    state.changedElsewhere = false
    running.add(item.id)
    try {
      const message = await action(item, form, saved)
      kept.delete(item.id)
      const opener = popover.opener
      const wasHere = here()
      if (wasHere) discard()
      statusNotice.undoable = false
      statusNotice.message = message
      await refresh(client)
      if (wasHere) await keepFocus(opener)
      return true
    } catch (e) {
      if (handleApiError(e)) return false
      console.error(`Could not ${doing}.`, e)
      // Part of it may have been saved before the rest failed.
      if (latest !== item) await refresh(client)
      if (!here()) {
        // Closed while it ran: the window cannot say it, so the notice does.
        statusNotice.undoable = false
        statusNotice.message = [`Could not ${doing} “${item.name}”.`, reasonOf(e)].filter(Boolean).join(' ')
      } else if (e instanceof ApiError && e.status === 404) {
        kept.delete(item.id)
        gone(client)
      } else if (e instanceof ChangedElsewhereError && e.status === 412) {
        await takeNewer(item.id, client)
      } else {
        state.problems = [[`Could not ${doing}.`, reasonOf(e)].filter(Boolean).join(' ')]
        // What stood in the way may be news to the window.
        void loadReference(client).catch(() => {})
        void loadHolding(latest, client)
      }
      return false
    } finally {
      running.delete(item.id)
      if (state.id === item.id || state.id === null) state.busy = false
    }
  }

  async function takeNewer(id: number, client: typeof api): Promise<void> {
    try {
      const latest = await options.get(id, client)
      if (state.id !== id) return
      show(latest)
      state.changedElsewhere = true
      void loadHolding(latest, client)
    } catch (e) {
      if (!handleApiError(e)) state.problems = [`This ${what} changed elsewhere. Close it and open it again.`]
    }
  }

  /** Loads the tasks that hold the open item again, after they changed from its window. */
  const reloadHolding = (client = api) => (state.item ? loadHolding(state.item, client) : Promise.resolve())

  return { state, open, close, discard, run, reloadHolding }
}

const groups = createEditor<Group, GroupForm>({
  what: 'group',
  window: 'editGroup',
  known: (id) => [...data.groups, ...data.archivedGroups].find((g) => g.id === id),
  get: getGroup,
  formOf: groupFormOf,
  holding: async (group, client) => {
    if (group.taskCount === 0) return { tasks: [], total: 0, open: 0, done: 0 }
    // The API's group filter takes in subgroups too, so only the direct ones are kept.
    const page = await listTasks({ groupId: [group.id], limit: 200 }, client)
    const direct = page.items.filter((t) => t.groupIds.includes(group.id))
    return { tasks: direct.slice(0, TASKS_SHOWN), total: group.taskCount, open: 0, done: 0 }
  },
})

const milestones = createEditor<Milestone, MilestoneForm>({
  what: 'milestone',
  window: 'editMilestone',
  known: (id) => data.milestones.find((m) => m.id === id),
  get: getMilestone,
  formOf: milestoneFormOf,
  holding: async ({ id: milestoneId }, client) => {
    // All of them: the window lists every task aimed at it, open ones first.
    const [page, open, done] = await Promise.all([
      listTasks({ milestoneId, limit: MILESTONE_TASKS }, client),
      countTasks({ milestoneId, status: [...OPEN_STATUSES] }, client),
      countTasks({ milestoneId, status: ['Done'] }, client),
    ])
    return { tasks: page.items, total: page.total, open, done }
  },
})

export const groupEditor = groups.state
export const openGroup = groups.open
export const closeGroup = groups.close
export const discardGroup = groups.discard

export const milestoneEditor = milestones.state
export const openMilestone = milestones.open
export const closeMilestone = milestones.close
export const discardMilestone = milestones.discard

/** A group that is archived, deleted or left is no longer offered, so it must not stay chosen anywhere. */
export function forgetGroup(id: number): void {
  if (filter.groupIds.includes(id)) filter.groupIds = filter.groupIds.filter((g) => g !== id)
  if (drafts.task.groupIds.includes(id)) drafts.task.groupIds = drafts.task.groupIds.filter((g) => g !== id)
  if (drafts.group.parentId === id) drafts.group.parentId = null
  if (drafts.milestone.groupId === id) drafts.milestone.groupId = null
}

export function saveGroup(client = api): Promise<boolean> {
  const { item, form } = groupEditor
  if (!item || !form) return Promise.resolve(false)
  const problems = validateGroupEdit(form)
  if (problems.length > 0) {
    groupEditor.problems = problems
    return Promise.resolve(false)
  }
  return groups.run(
    'save the group',
    async (group, typed) => `Saved “${(await updateGroup(group, groupUpdate(group, typed), client)).name}”.`,
    client,
  )
}

/** Archives or unarchives, saving what was typed with it. */
export function setGroupArchived(archived: boolean, client = api): Promise<boolean> {
  const { form } = groupEditor
  if (!form) return Promise.resolve(false)
  const problems = validateGroupEdit(form)
  if (problems.length > 0) {
    groupEditor.problems = problems
    return Promise.resolve(false)
  }
  return groups.run(
    archived ? 'archive the group' : 'unarchive the group',
    async (group, typed) => {
      const saved = await updateGroup(group, groupUpdate(group, typed, archived), client)
      if (!archived) return `Unarchived “${saved.name}”.`
      forgetGroup(saved.id)
      return `Archived “${saved.name}”. It is under “Archived” in By group.`
    },
    client,
  )
}

export function deleteOpenGroup(client = api): Promise<boolean> {
  return groups.run(
    'delete the group',
    async (group) => {
      await deleteGroup(group, client)
      forgetGroup(group.id)
      return `Deleted “${group.name}”.`
    },
    client,
  )
}

export function saveMilestone(client = api): Promise<boolean> {
  const { form } = milestoneEditor
  if (!form) return Promise.resolve(false)
  const problems = validateMilestoneEdit(form)
  if (problems.length > 0) {
    milestoneEditor.problems = problems
    return Promise.resolve(false)
  }
  return milestones.run(
    'save the milestone',
    async (milestone, typed) =>
      `Saved “${(await updateMilestone(milestone, milestoneUpdate(milestone, typed), client)).name}”.`,
    client,
  )
}

/** Saves what was typed, then marks it Reached. `moveTo` takes its open tasks. */
export function reachOpenMilestone(moveTo: number | null, client = api): Promise<boolean> {
  const { form } = milestoneEditor
  if (!form) return Promise.resolve(false)
  const problems = validateMilestoneEdit(form)
  if (problems.length > 0) {
    milestoneEditor.problems = problems
    return Promise.resolve(false)
  }
  const moving = moveTo === null ? 0 : (milestoneEditor.holding?.open ?? 0)
  const target = data.milestones.find((m) => m.id === moveTo)?.name
  return milestones.run(
    'mark it Reached',
    async (milestone, typed, saved) => {
      let current = milestone
      if (changedFields(milestoneFormOf(milestone), typed).length > 0) {
        current = await updateMilestone(milestone, milestoneUpdate(milestone, typed), client)
        saved(current)
      }
      const reached = await reachMilestone(current, moveTo, client).catch((e: unknown) => {
        // The API's own words for this one are about the request, not about what to do here.
        if (e instanceof ChangedElsewhereError && e.status === 409) {
          throw new ChangedElsewhereError('Check where its open tasks go, then try again.', 409)
        }
        throw e
      })
      const moved = moving && target ? ` ${moving} open ${moving === 1 ? 'task' : 'tasks'} moved to “${target}”.` : ''
      return `Reached “${reached.name}”.${moved}`
    },
    client,
  )
}

export function deleteOpenMilestone(client = api): Promise<boolean> {
  return milestones.run(
    'delete the milestone',
    async (milestone) => {
      await deleteMilestone(milestone, client)
      if (filter.milestoneId === milestone.id) filter.milestoneId = null
      if (drafts.task.milestoneId === milestone.id) drafts.task.milestoneId = null
      return `Deleted “${milestone.name}”.`
    },
    client,
  )
}

/** Takes a Reached milestone back: it is open again. */
export function reopenOpenMilestone(client = api): Promise<boolean> {
  return milestones.run(
    'take it back',
    async (milestone, typed) => {
      const saved = await updateMilestone(milestone, milestoneUpdate(milestone, typed, 'Planned'), client)
      return `“${saved.name}” is open again.`
    },
    client,
  )
}

/** Sets a milestone's progress by hand, or hands it back to its tasks with null, right away. */
export async function setMilestoneProgress(milestone: Milestone, value: number | null, client = api): Promise<void> {
  try {
    const saved = await updateMilestone(milestone, milestoneUpdate(milestone, { ...milestoneFormOf(milestone), progressOverride: value }), client)
    data.milestones = data.milestones.map((m) => (m.id === saved.id ? saved : m))
    if (milestoneEditor.item?.id === saved.id && milestoneEditor.form) {
      milestoneEditor.item = saved
      milestoneEditor.form.progressOverride = value
    }
  } catch (e) {
    if (handleApiError(e)) return
    console.error('Could not set the progress.', e)
    statusNotice.undoable = false
    statusNotice.message = [`Could not set the progress of “${milestone.name}”.`, reasonOf(e)].filter(Boolean).join(' ')
    void refreshMilestones(client)
  }
}

/** Changes a task from the open milestone's window, then shows the milestone and its tasks as they are now. */
async function changeFromWindow(doing: string, change: (milestoneId: number) => Promise<unknown>, client: typeof api): Promise<boolean> {
  const id = milestoneEditor.id
  if (id === null) return false
  milestoneEditor.problems = []
  try {
    await change(id)
    await milestones.reloadHolding(client)
    bump()
    return true
  } catch (e) {
    if (handleApiError(e)) return false
    console.error(`Could not ${doing}.`, e)
    milestoneEditor.problems = [[`Could not ${doing}.`, reasonOf(e)].filter(Boolean).join(' ')]
    void milestones.reloadHolding(client)
    return false
  }
}

/** Aims the task at the open milestone. */
export const attachTask = (task: Task, client = api) =>
  changeFromWindow('add the task', (milestoneId) => setTaskMilestone(task, milestoneId, client), client)

/** Takes the task off the open milestone: it is aimed at none. */
export const detachTask = (task: Task, client = api) =>
  changeFromWindow('take the task off', () => setTaskMilestone(task, null, client), client)

/** Adds a new task aimed at the open milestone. Returns it, or null when it could not be added. */
export async function addMilestoneTask(title: string, client = api): Promise<Task | null> {
  let made: Task | null = null
  // In another account's project the task has to say where it goes: the milestone alone puts it nowhere.
  const group = data.groups.find((g) => g.id === milestoneEditor.item?.groupId)
  const groupIds = group?.shared && group.shared.role !== 'owner' ? [group.id] : undefined
  const done = await changeFromWindow(
    'add the task',
    async (milestoneId) => (made = await createTask({ title: title.trim(), milestoneId, groupIds }, client)),
    client,
  )
  return done ? made : null
}
