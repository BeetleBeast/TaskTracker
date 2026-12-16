import { t } from '../../i18n'
import type { Task } from '../../api/types'
import { isFilterActive, toTaskQuery } from '../../lib/filter'
import { notFoundText, offMapReason } from '../../lib/group-map/find'
import type { Placed } from '../../lib/group-map/place-tasks'
import { data } from '../../state/data.svelte'
import { filter } from '../../state/filter.svelte'
import { cancelFind, findCard, map } from '../../state/map.svelte'

/** What going to a task needs from outside. */
export type SeekHost = {
  /** Asks for a load of the view, after which it calls look(). */
  schedule: () => void
  flyTo: (card: Placed) => void
  find: typeof findCard
  cancel: typeof cancelFind
}

/** The filter as a task is chosen under it, the search box to the letter. */
const filtering = () => JSON.stringify([filter.search, toTaskQuery(filter)])

/**
 * Goes to the card of a task chosen from the search. It gives the choice up as soon as the user turns
 * to something else, so that the camera and the focus are not taken from them later.
 */
export class Seek {
  /** What to tell about the choice; the map says other things in the same place. */
  note = $state('')
  /** The card gone to, marked until the next press or choice. */
  marked = $state.raw<{ id: number } | null>(null)

  /** The task being looked for. */
  #task: Task | null = null
  /** The filter when it was chosen. */
  #filtering = ''
  /** Whether the card gone to is still to get the focus. */
  #focusDue = false
  #host: SeekHost

  constructor(host: Pick<SeekHost, 'schedule' | 'flyTo'> & Partial<SeekHost>) {
    this.#host = { find: findCard, cancel: cancelFind, ...host }
  }

  start(task: Task): void {
    this.stop()
    const reason = offMapReason(task)
    if (reason !== null) {
      this.note = reason
      return
    }
    this.#task = task
    this.#filtering = filtering()
    this.note = t.views.lookingFor(task.title)
    this.#host.schedule()
  }

  /** Looks for the chosen task, if there is one. Call it after each ensureLoaded. */
  async look(): Promise<void> {
    this.follow()
    const task = this.#task
    if (!task || map.rects.size === 0) return
    const found = await this.#host.find(task)
    this.follow()
    // Another was chosen or the search given up meanwhile. After a reset() the next load asks again.
    if (this.#task !== task || found.state === 'stale') return
    this.#task = null
    if (found.state !== 'found') {
      const name = data.groups.find((g) => g.id === found.main)?.name ?? t.manage.noGroup
      this.note = notFoundText(task.title, found.state, name, isFilterActive({ ...filter, search: '' }))
      return
    }
    this.note = ''
    this.marked = { id: task.id }
    this.#focusDue = true
    this.#host.flyTo(found.card)
  }

  /** Gives up if the filter has changed while there is still something to do. Call it when it does. */
  follow(): void {
    if ((this.#task || this.#focusDue) && filtering() !== this.#filtering) this.stop()
  }

  /** Forgets the choice, the focus still due and what was said: the user has turned to something else. */
  stop(): void {
    this.#host.cancel()
    this.#task = null
    this.#focusDue = false
    this.marked = null
    this.note = ''
  }

  /** An attachment for the marked card: gives it the focus, once, as soon as it is drawn. */
  takeFocus = (slot: HTMLElement): void => {
    if (!this.#focusDue) return
    this.#focusDue = false
    slot.querySelector<HTMLElement>('[role="button"]')?.focus({ preventScroll: true })
  }
}
