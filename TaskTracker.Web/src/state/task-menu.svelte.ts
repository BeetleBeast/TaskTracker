import { api } from '../api/client'
import type { Task } from '../api/types'
import { menuTargets, type MenuAction } from '../lib/task-menu'
import { addToGroups, changes, removeFromGroups } from './group-changes.svelte'
import { selected } from './selection.svelte'
import { askWait, deleteTasks, editTasks, moveTasks, planTasks, skipOccurrence, statusNotice } from './status-changes.svelte'
import { duplicateTask } from './task-extras.svelte'
import { editor, editTask, openTask } from './task-popover.svelte'

/* The one menu of task cards: where it is, what it is for, and carrying out what is picked. */

export type OpenMenu = {
  tasks: Task[]
  /** Where it was asked for, from the top left of the window. */
  x: number
  y: number
  /** The card, to give the focus back to. */
  opener: HTMLElement
}

export const menu = $state({ open: null as OpenMenu | null })

/** A change is saving, so another would be ignored or be based on a version about to be replaced. */
export const menuBusy = () => statusNotice.busy || changes.busy || editor.saving

/** `visible` are the tasks with a card in this view: of the selection, only those are changed. */
export function openTaskMenu(event: MouseEvent, card: HTMLElement, task: Task, visible: readonly Task[]): void {
  event.preventDefault()
  // A finger resting on a card selects it or picks it up instead.
  const press = (event as MouseEvent & { pointerType?: string }).pointerType
  if (press === 'touch' || press === 'pen') return
  let { clientX: x, clientY: y } = event
  // The menu key and Shift+F10 may give no place.
  if (x === 0 && y === 0) {
    const box = card.getBoundingClientRect()
    x = box.left + box.width / 2
    y = box.top + box.height / 2
  }
  const tasks = menuTargets(task, selected, visible).map((t) => $state.snapshot(t) as Task)
  menu.open = { tasks, x, y, opener: card }
}

export function closeTaskMenu(refocus: boolean): void {
  const opener = menu.open?.opener
  menu.open = null
  if (refocus && opener?.isConnected) opener.focus({ preventScroll: true })
}

export async function runMenuAction(
  picked: MenuAction,
  chosen: Task[],
  opener: HTMLElement | null,
  client = api,
): Promise<void> {
  const action = $state.snapshot(picked) as MenuAction
  const tasks = $state.snapshot(chosen) as Task[]
  const [first] = tasks
  switch (action.kind) {
    case 'view':
      return openTask(first.id, opener, client, first)
    case 'edit':
      return editTask(first.id, opener, client, first)
    case 'move':
      if (action.to === 'Waiting') return askWait(action.tasks, opener)
      return moveTasks(action.tasks, action.to, undefined, client)
    case 'skip':
      return skipOccurrence(first, client)
    case 'delete':
      return deleteTasks(tasks, client)
    case 'priority':
      return editTasks(tasks, 'priority', action.value, client)
    case 'due':
      return editTasks(tasks, 'dueDate', action.day, client)
    case 'plan':
      return planTasks(tasks, action.day, 'menu', client)
    case 'group':
      return action.add ? addToGroups(tasks, [action.id], client) : removeFromGroups(tasks, action.id, client)
    case 'duplicate':
      return duplicateTask(first, action.withSubtasks, client)
  }
}
