import type { Task } from '../../api/types'
import { cardRows } from '../card-content'
import { addGroupIds, BULK_CAP, listOf, MAX_GROUPS } from './drop'
import type { Rect } from './geometry'
import { placeTasks, type Placed, type PlaceTask } from './place-tasks'
import { placementFor, withAncestors } from './regions'

// Selecting and dragging on the map: the parts that need no state.

type Point = { x: number; y: number }
type Size = { w: number; h: number }
type Parents = ReadonlyMap<number, number | null>

/** Screen pixels a pointer may wander before a press stops being a click. */
export const DRAG_THRESHOLD = 4

export const movedPast = (from: Point, to: Point): boolean => Math.hypot(to.x - from.x, to.y - from.y) > DRAG_THRESHOLD

/** The rectangle with `a` and `b` as opposite corners. */
export function rectBetween(a: Point, b: Point): Rect {
  return { x: Math.min(a.x, b.x), y: Math.min(a.y, b.y), w: Math.abs(a.x - b.x), h: Math.abs(a.y - b.y) }
}

/** How close to an edge, in screen pixels, a drag starts to move the map. */
export const EDGE_ZONE = 48
/** The speed at the edge itself and beyond it, in screen pixels per second. */
export const EDGE_SPEED = 900

/**
 * How fast the map's content should move while something is dragged at `p`: away from a near edge, so
 * that what lies past it comes into view. Zero in the middle.
 */
export function edgeVelocity(p: Point, size: Size): Point {
  const along = (at: number, length: number) => {
    // In a small window the zones must leave a middle that is still.
    const zone = Math.min(EDGE_ZONE, length / 4)
    const speed = (distance: number) => EDGE_SPEED * Math.min(1, Math.max(0, (zone - distance) / zone))
    return zone > 0 ? speed(at) - speed(length - at) : 0
  }
  return { x: along(p.x, size.w), y: along(p.y, size.h) }
}

/** What dropping some tasks on some groups would do. */
export type DropPreview = {
  /** The new group list of each task that would change. */
  changes: { id: number; groupIds: number[] }[]
  /** The target groups that some task lacks; all of them when none would change. */
  added: number[]
  /** The groups the changing tasks are in already and keep. */
  kept: number[]
  count: number
  /** What else the user should know before letting go. */
  notes: string[]
}

/**
 * Works out a drop by the same rules as applyAddGroups, so that nothing is promised that would not
 * happen. `nameOf` gives a group's name.
 */
export function previewDrop(
  tasks: readonly Pick<PlaceTask, 'id' | 'groupIds'>[],
  target: number[],
  parentOf: Parents,
  rects: ReadonlyMap<number, Rect>,
  nameOf: (id: number) => string,
): DropPreview {
  const changes: DropPreview['changes'] = []
  const added = new Set<number>()
  const kept = new Set<number>()
  let unchanged = 0
  let tooMany = 0
  let capped = 0

  for (const task of tasks) {
    const next = addGroupIds(task.groupIds, target, parentOf)
    if (next === 'unchanged') unchanged++
    else if (next === 'too-many') tooMany++
    else if (changes.length >= BULK_CAP) capped++
    else {
      changes.push({ id: task.id, groupIds: next })
      const have = withAncestors(task.groupIds, parentOf)
      for (const id of target) if (!have.has(id)) added.add(id)
      for (const id of task.groupIds) kept.add(id)
    }
  }

  const notes = echoNotes(changes, added, parentOf, rects, nameOf)
  if (unchanged > 0) {
    notes.push(
      changes.length === 0 && tooMany === 0
        ? `Already in ${listOf(target.map(nameOf))}`
        : `${unchanged} already ${unchanged === 1 ? 'has' : 'have'} ${target.length === 1 ? 'it' : 'them'}`,
    )
  }
  if (tooMany > 0) notes.push(`${tooMany} would be in more than ${MAX_GROUPS} groups`)
  if (capped > 0) {
    notes.push(`At most ${BULK_CAP} tasks change at once; ${capped} ${capped === 1 ? 'is' : 'are'} left out`)
  }

  return {
    changes,
    added: changes.length > 0 ? target.filter((id) => added.has(id)) : [...target],
    kept: [...kept].filter((id) => !added.has(id)),
    count: changes.length,
    notes,
  }
}

/** Where a task would end up with an echo mark because of the drop, said before it happens. */
function echoNotes(
  changes: DropPreview['changes'],
  added: ReadonlySet<number>,
  parentOf: Parents,
  rects: ReadonlyMap<number, Rect>,
  nameOf: (id: number) => string,
): string[] {
  // placementFor is costly with many groups, so it runs once per distinct list.
  const seen = new Map<string, ReturnType<typeof placementFor>>()
  const cases = new Map<string, { main: number; echoes: number[]; count: number }>()
  for (const { groupIds } of changes) {
    const list = groupIds.join()
    let placement = seen.get(list)
    if (!placement) seen.set(list, (placement = placementFor(groupIds, rects, parentOf)))
    const { main, echoes } = placement
    // Only echoes the drop has a part in.
    if (echoes.length === 0 || ![main, ...echoes].some((id) => added.has(id))) continue
    const key = `${main}:${echoes.join()}`
    const found = cases.get(key)
    if (found) found.count++
    else cases.set(key, { main, echoes, count: 1 })
  }

  const [first, ...others] = cases.values()
  if (!first) return []
  const main = nameOf(first.main)
  const echoes = first.echoes.map(nameOf)
  const apart = echoes.length > 1 ? "don't all overlap" : "don't overlap"
  const marks = echoes.length > 1 ? `${listOf(echoes)} echoes` : `a ${echoes[0]} echo`
  const cards = first.count === 1 ? 'the card' : 'the cards'
  const notes = [`${listOf([...echoes, main])} ${apart}; ${cards} will show in ${main} with ${marks}`]
  const more = others.reduce((sum, each) => sum + each.count, 0)
  if (more > 0) notes.push(`${more} more ${more === 1 ? 'task' : 'tasks'} will show with echoes too`)
  return notes
}

/** The drag chip's small print: the preview's notes, and what else holds for this drag. */
export function dragNote(notes: readonly string[], notOnMap: number, saving: boolean): string {
  const all = [...notes]
  if (notOnMap > 0) {
    all.push(
      notOnMap === 1
        ? '1 selected task is not on the map and stays as it is'
        : `${notOnMap} selected tasks are not on the map and stay as they are`,
    )
  }
  if (saving) all.push('The last change is still saving, so this drop would be ignored')
  return all.join('. ')
}

/** The drag chip's main line. */
export function dropText(names: string[], count: number): string {
  if (count === 0) return `Nothing to add to ${listOf(names)}`
  return `Adds ${listOf(names)} to ${count} ${count === 1 ? 'task' : 'tasks'}, keeps the rest`
}

/** The slots the changed cards would take. `previous` are the cards on the map now. */
export function landingSlots(
  tasks: readonly PlaceTask[],
  changes: DropPreview['changes'],
  rects: ReadonlyMap<number, Rect>,
  parentOf: Parents,
  previous: readonly Placed[],
): Placed[] {
  if (changes.length === 0) return []
  const next = new Map(changes.map((c) => [c.id, c.groupIds]))
  // The whole of each task: what it has to show decides how big its card is.
  const after = tasks.map((task) => ({ ...task, groupIds: next.get(task.id) ?? task.groupIds }))
  return placeTasks(after, rects, parentOf, previous, (t) => cardRows(t as object as Task)).placed.filter((p) => next.has(p.id))
}

/** What double-clicking a group says. `total` is not known for the tasks in no group. */
export function loadedText(name: string, loaded: number, total?: number): string {
  // The count can lag behind the tasks.
  const of = total === undefined ? '' : ` of ${Math.max(total, loaded).toLocaleString()}`
  return `${name}: ${loaded.toLocaleString()}${of} loaded`
}

/** Ctrl or Cmd with Z, and nothing else held: Shift would be redo. */
export function isUndoKey(
  event: Pick<KeyboardEvent, 'key' | 'ctrlKey' | 'metaKey' | 'shiftKey' | 'altKey'>,
): boolean {
  return (event.ctrlKey || event.metaKey) && !event.shiftKey && !event.altKey && event.key.toLowerCase() === 'z'
}

/** Whether an event's target is a field, which has an undo of its own. */
export function isTextEntry(target: unknown): boolean {
  if (!target) return false
  const { tagName, isContentEditable } = target as { tagName?: string; isContentEditable?: boolean }
  return isContentEditable === true || ['INPUT', 'TEXTAREA', 'SELECT'].includes(tagName ?? '')
}
