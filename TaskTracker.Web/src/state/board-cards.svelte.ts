import { SvelteMap } from 'svelte/reactivity'
import type { Status, Task } from '../api/types'
import { selectedTasks } from '../lib/board-selection'
import { selected } from './selection.svelte'

/** The cards each Board column has loaded: a selection, and a drag, can span columns. */
export const boardCards = new SvelteMap<Status, Task[]>()

/** The selected tasks that have a card on the Board. */
export const selectedCards = (): Task[] => selectedTasks(boardCards.values(), selected)
