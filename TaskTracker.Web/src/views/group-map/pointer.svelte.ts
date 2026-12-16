import { t } from '../../i18n'
import type { Task } from '../../api/types'
import { gesture, releaseVelocity, type PanSample } from '../../lib/group-map/camera'
import { edgeVelocity, loadedText, movedPast, rectBetween } from '../../lib/group-map/drag'
import { contains, type Rect } from '../../lib/group-map/geometry'
import { cardsInRect, groupsAt } from '../../lib/group-map/hit'
import { HOLD_MS, HOLD_SLOP } from '../../lib/touch-drag'
import { hasDrawnGroup, NO_GROUP, withAncestors } from '../../lib/group-map/regions'
import { pan, screenToWorld, worldToScreen, type Viewport } from '../../lib/group-map/viewport'
import { data } from '../../state/data.svelte'
import { addToGroups } from '../../state/group-changes.svelte'
import { groupParents, map } from '../../state/map.svelte'
import { clearSelection, selected, selectMany, toggle } from '../../state/selection.svelte'
import { pointIn, type Camera } from './camera.svelte'

type Point = { x: number; y: number }
type SurfaceEvent = PointerEvent & { currentTarget: HTMLElement }

/** What the pointer controller needs from outside. */
export type PointerHost = {
  /** The element under a point of the window. */
  elementAt: (x: number, y: number) => Element | null
  drop: (tasks: Task[], add: number[]) => void
  /** Whether the map draws cards just now, rather than the overview. */
  cardsShown: () => boolean
  /** Where a click at this screen point of empty space zooms to; null where it zooms nowhere. */
  zoomTarget: (point: Point) => Viewport | null
}

const browser: PointerHost = {
  elementAt: (x, y) => document.elementFromPoint(x, y),
  drop: (tasks, add) => void addToGroups(tasks, add),
  cardsShown: () => true,
  zoomTarget: () => null,
}

// A second press this soon and this near after a click that zoomed is the rest of a double click.
const DOUBLE_CLICK_MS = 500
const DOUBLE_CLICK_SLOP = 16

/** What one pointer is doing, other than panning. */
type Gesture =
  | { kind: 'card'; pointerId: number; taskId: number; start: Point }
  | { kind: 'carry'; pointerId: number }
  /** A finger rested on a card, which is picked up. */
  | { kind: 'held'; pointerId: number; taskId: number; start: Point }
  | { kind: 'marquee'; pointerId: number; start: Point; moved: boolean }
  /** Escape was pressed; the button is still down. */
  | { kind: 'cancelled'; pointerId: number }

const modified = (e: PointerEvent) => e.ctrlKey || e.metaKey || e.shiftKey

const rested = (from: Point, to: Point) => Math.hypot(to.x - from.x, to.y - from.y) <= HOLD_SLOP

/**
 * What the pointers do on the map: pan, glide and pinch, drag cards onto groups, draw a selection
 * rectangle, and select or zoom by clicking. A mouse drags a card at once; a finger pans, and picks a
 * card up by resting on it, to drag it or, let go again, to select it. Points are in screen pixels from
 * the surface's top left corner.
 *
 * pointerdown, lostpointercapture, click (capture) and dblclick belong on the surface; pointermove,
 * pointerup, pointercancel and the keys on the window, as a drag leaves the surface.
 */
export class MapPointer {
  panning = $state(false)
  /** The card a resting finger has picked up, before it moves. */
  held = $state<number | null>(null)
  /** Runs while a finger rests on a card. */
  #resting: ReturnType<typeof setTimeout> | undefined
  /** The tasks being dragged as they were when picked up, the one grabbed first. */
  #lifted = $state.raw<Task[] | null>(null)
  /**
   * The tasks being dragged; null when nothing is. The map may drop or reload them during the drag:
   * a newer copy it has is taken, and the one picked up otherwise.
   */
  readonly carried: Task[] | null = $derived.by(
    () => this.#lifted?.map((task) => map.tasks.get(task.id) ?? task) ?? null,
  )
  /** How many selected tasks are not on the map, and so not dragged. */
  notOnMap = $state(0)
  /** Where the pointer of a drag or a selection rectangle is. */
  at = $state.raw<Point>({ x: 0, y: 0 })
  /** The groups a drop would add. Replaced only when they change. */
  over = $state.raw<number[]>([])
  /** The key entry under a drag. */
  overKey = $state<number | null>(null)
  /** What the last double click selected. */
  note = $state('')

  /** The world point a selection rectangle starts at. */
  #anchor = $state.raw<Point | null>(null)
  /** The selection rectangle, on the screen. */
  readonly marquee: Rect | null = $derived.by(() =>
    this.#anchor ? rectBetween(worldToScreen(this.#camera.viewport, this.#camera.size, this.#anchor), this.at) : null,
  )

  #camera: Camera
  #host: PointerHost
  #surface: HTMLElement | null = null
  /** The pointers that are panning the map, where they last were and where they started. */
  #panners = new Map<number, Point & { start: Point }>()
  /** Where the one pointer that pans has been of late, for the glide. */
  #samples: PanSample[] = []
  /** Set once a second finger joins a pan, which then does not glide. */
  #pinched = false
  /** The click that last zoomed to a box of the overview. */
  #zoomed: (Point & { time: number }) | null = null
  #gesture: Gesture | null = null
  /** Whether the press on empty space may still turn out to be a click. */
  #tap = false
  /** Set when the press became a drag, so that the click which follows selects nothing. */
  #swallow = false
  #alt = false
  /** Whether the drag is over the key or another part lying on the map. */
  #onOverlay = false
  #frame = 0
  #lastFrame: number | undefined

  constructor(camera: Camera, host: Partial<PointerHost> = {}) {
    this.#camera = camera
    this.#host = { ...browser, ...host }
  }

  onpointerdown = (event: SurfaceEvent) => {
    const mouse = event.pointerType === 'mouse'
    const left = !mouse || event.button === 0
    // The zoom a click started goes on, and nothing that has come under the pointer is pressed.
    if (left && this.#panners.size === 0 && this.#again(pointIn(event.currentTarget, event), event.timeStamp)) {
      this.#swallow = true
      return
    }
    // A press that stops a glide does nothing else: what was under it was still moving.
    const coasting = this.#camera.coasting
    this.#camera.stopFlight()
    if (!left) return
    const current = this.#gesture
    if (current && current.kind !== 'card') {
      // Another finger during a drag is ignored. The same pointer again means its release was missed.
      if (event.pointerId !== current.pointerId) return
      this.#end()
    }
    clearTimeout(this.#resting)
    this.#gesture = null
    this.#swallow = coasting
    this.note = ''
    this.#surface = event.currentTarget
    // A card's own buttons: a drag from one would take the card along.
    if (mouse && (event.target as Element).closest('button')) return

    const point = pointIn(event.currentTarget, event)
    const slot = (event.target as Element).closest<HTMLElement>('.slot')
    // A mouse drags cards and selects; a finger may pan from anywhere, as cards can fill the screen.
    if (mouse && slot) {
      // Not captured yet, so that a click still reaches the card.
      const taskId = Number(slot.dataset.taskId)
      this.#gesture = { kind: 'card', pointerId: event.pointerId, taskId, start: point }
      return
    }
    if (mouse && event.shiftKey && this.#host.cardsShown()) {
      this.#capture(event.pointerId)
      this.#gesture = { kind: 'marquee', pointerId: event.pointerId, start: point, moved: false }
      this.at = point
      this.#anchor = screenToWorld(this.#camera.viewport, this.#camera.size, point)
      return
    }
    if (!slot) this.#capture(event.pointerId)
    // The same pointer again means its release was missed.
    const first = this.#panners.size === 0 || (this.#panners.size === 1 && this.#panners.has(event.pointerId))
    this.#pinched = !first
    if (first) this.#samples = [{ ...point, t: event.timeStamp }]
    this.#panners.set(event.pointerId, { ...point, start: point })
    this.#tap = this.#panners.size === 1 && slot === null && !modified(event) && !coasting
    this.panning = true
    // A card's own buttons are pressed, not picked up.
    if (!mouse && slot && first && !coasting && !(event.target as Element).closest('button')) {
      const taskId = Number(slot.dataset.taskId)
      const { pointerId } = event
      this.#resting = setTimeout(() => this.#hold(pointerId, taskId), HOLD_MS)
    }
  }

  onpointermove = (event: PointerEvent) => {
    const panner = this.#panners.get(event.pointerId)
    const current = this.#gesture
    if (!this.#surface || (!panner && current?.pointerId !== event.pointerId)) return
    // The button came up where no event told of it.
    if (event.pointerType === 'mouse' && !(event.buttons & 1)) {
      this.#abort(event.pointerId)
      return
    }
    const point = pointIn(this.#surface, event)

    if (panner) {
      if (!rested(panner.start, point)) clearTimeout(this.#resting)
      if (movedPast(panner.start, point)) {
        this.#tap = false
        this.#swallow = true
        this.#capture(event.pointerId)
      }
      if (!this.#pinched) {
        this.#samples.push({ ...point, t: event.timeStamp })
        // Only the last moments count.
        if (this.#samples.length > 30) this.#samples.shift()
      }
      const camera = this.#camera
      const before = [...this.#panners.values()]
      this.#panners.set(event.pointerId, { ...point, start: panner.start })
      camera.viewport = gesture(camera.viewport, camera.size, before, [...this.#panners.values()], camera.rects)
    } else if (current!.kind === 'card') {
      if (movedPast(current!.start, point)) this.#lift(current!.taskId, event, point)
    } else if (current!.kind === 'held') {
      if (!rested(current!.start, point)) {
        this.held = null
        this.#lift(current!.taskId, event, point)
      }
    } else if (current!.kind === 'carry') {
      this.at = point
      this.#alt = event.altKey
      this.retarget()
    } else if (current!.kind === 'marquee') {
      this.at = point
      current!.moved ||= movedPast(current!.start, point)
    }
  }

  onpointerup = (event: PointerEvent) => {
    if (!this.#surface) return
    const panner = this.#panners.get(event.pointerId)
    if (panner) {
      const point = pointIn(this.#surface, event)
      const moved = movedPast(panner.start, point)
      const click = this.#tap && !moved
      const flick = moved && !this.#pinched
      this.#unpan(event.pointerId)
      if (click) this.#click(point, event.timeStamp)
      else if (flick) this.#camera.coast(releaseVelocity(this.#samples, event.timeStamp))
      return
    }
    const current = this.#gesture
    if (current?.pointerId !== event.pointerId) return

    if (current.kind === 'held') toggle(current.taskId)
    if (current.kind === 'carry') {
      this.at = pointIn(this.#surface, event)
      this.#alt = event.altKey
      this.retarget()
      const add = this.over
      const tasks = this.carried!
      this.#end()
      if (add.length > 0) this.#host.drop(tasks, add)
      return
    }
    if (current.kind === 'marquee' && current.moved) {
      const camera = this.#camera
      const end = screenToWorld(camera.viewport, camera.size, pointIn(this.#surface, event))
      selectMany(cardsInRect(map.placed, rectBetween(this.#anchor!, end)))
    }
    this.#end()
  }

  onpointercancel = (event: PointerEvent) => this.#abort(event.pointerId)

  onlostpointercapture = (event: PointerEvent) => {
    // Taking over a finger's capture from a card tells of it here too, from the card.
    if (event.target === this.#surface) this.#abort(event.pointerId)
  }

  onclickcapture = (event: MouseEvent) => {
    if (!this.#swallow) return
    this.#swallow = false
    event.stopPropagation()
    event.preventDefault()
  }

  ondblclick = (event: MouseEvent & { currentTarget: HTMLElement }) => {
    if ((event.target as Element).closest('.slot')) return
    const camera = this.#camera
    const screen = pointIn(event.currentTarget, event)
    // Its first click zoomed to a box of the overview.
    if (this.#again(screen, event.timeStamp)) return
    const point = screenToWorld(camera.viewport, camera.size, screen)
    const parents = groupParents()
    const none = map.rects.get(NO_GROUP)
    const id =
      groupsAt(point, map.rects, parents, true)[0] ??
      (none && contains(none, { ...point, w: 0, h: 0 }) ? NO_GROUP : undefined)
    const group = data.groups.find((g) => g.id === id)
    if (id !== NO_GROUP && !group) return

    const ids = [...map.tasks.values()]
      .filter((t) => (group ? withAncestors(t.groupIds, parents).has(group.id) : !hasDrawnGroup(t.groupIds, parents, map.rects)))
      .map((t) => t.id)
    selectMany(ids)
    this.note = group
      ? loadedText(group.name, ids.length, map.stats.get(group.id)?.open)
      : loadedText(t.manage.noGroup, ids.length)
  }

  onkeydown = (event: KeyboardEvent) => {
    const kind = this.#gesture?.kind
    if (event.key === 'Escape' && (kind === 'carry' || kind === 'marquee')) {
      // Also keeps an open popover from closing.
      event.preventDefault()
      const { pointerId } = this.#gesture!
      this.#end()
      // The capture is kept until the release, so that no card gets a click from it.
      this.#gesture = { kind: 'cancelled', pointerId }
      this.#swallow = true
    } else this.#setAlt(event, true)
  }

  onkeyup = (event: KeyboardEvent) => this.#setAlt(event, false)

  /** Finds what is under the drag again: the pointer, the camera or the key's scrolling has moved. */
  retarget(): void {
    const surface = this.#surface
    if (!this.carried || !surface) return
    const box = surface.getBoundingClientRect()
    const under = this.#host.elementAt(box.left + this.at.x, box.top + this.at.y)
    const onSurface = under !== null && surface.contains(under)
    this.#onOverlay = under !== null && !onSurface && surface.parentElement!.contains(under)

    let entry: number | null = null
    let found: number[] = []
    if (this.#onOverlay) {
      const button = under!.closest<HTMLElement>('[data-group-id]')
      if (button) {
        entry = Number(button.dataset.groupId)
        found = [entry]
      }
    } else if (onSurface) {
      const camera = this.#camera
      const point = screenToWorld(camera.viewport, camera.size, this.at)
      found = groupsAt(point, map.rects, groupParents(), this.#alt)
    }
    // A group that has just gone keeps its rectangle until the next layout.
    found = found.filter((id) => data.groups.some((g) => g.id === id))
    if (found.join() !== this.over.join()) this.over = found
    this.overKey = entry
    this.#autoPan()
  }

  destroy(): void {
    clearTimeout(this.#resting)
    this.#end()
    this.#panners.clear()
    this.panning = false
  }

  /** The finger has rested long enough: it no longer pans, it has the card. */
  #hold(pointerId: number, taskId: number): void {
    const panner = this.#panners.get(pointerId)
    if (!panner || this.#panners.size !== 1 || !this.#host.cardsShown()) return
    this.#unpan(pointerId)
    this.#capture(pointerId)
    this.#gesture = { kind: 'held', pointerId, taskId, start: panner.start }
    this.#swallow = true
    this.held = taskId
    navigator.vibrate?.(10)
  }

  /** Turns a press on a card into a drag of the selection. */
  #lift(taskId: number, event: PointerEvent, point: Point): void {
    if (!selected.has(taskId)) {
      if (!modified(event)) clearSelection()
      selected.add(taskId)
    }
    const ids = [taskId, ...[...selected].filter((id) => id !== taskId)]
    const tasks = ids.flatMap((id) => map.tasks.get(id) ?? [])
    if (tasks.length === 0) {
      this.#gesture = null
      return
    }
    this.#capture(event.pointerId)
    this.#gesture = { kind: 'carry', pointerId: event.pointerId }
    this.#swallow = true
    this.notOnMap = selected.size - tasks.length
    this.at = point
    this.#alt = event.altKey
    this.#lifted = tasks
    this.retarget()
  }

  /** A click on empty space: zooms to the box of the overview there, or else clears the selection. */
  #click(point: Point, time: number): void {
    const target = this.#host.zoomTarget(point)
    this.#zoomed = target ? { ...point, time } : null
    if (target) this.#camera.flyTo(target)
    else clearSelection()
  }

  #again(point: Point, time: number): boolean {
    const last = this.#zoomed
    return (
      last !== null &&
      time - last.time < DOUBLE_CLICK_MS &&
      Math.hypot(point.x - last.x, point.y - last.y) <= DOUBLE_CLICK_SLOP
    )
  }

  #setAlt(event: KeyboardEvent, down: boolean): void {
    if (event.key !== 'Alt' || !this.carried) return
    // On its own, Alt would move the focus to the browser's menu.
    event.preventDefault()
    this.#alt = down
    this.retarget()
  }

  #capture(pointerId: number): void {
    this.#surface?.setPointerCapture(pointerId)
  }

  #abort(pointerId: number): void {
    if (this.#panners.has(pointerId)) this.#unpan(pointerId)
    else if (this.#gesture?.pointerId === pointerId) this.#end()
  }

  #unpan(pointerId: number): void {
    clearTimeout(this.#resting)
    this.#panners.delete(pointerId)
    this.#tap = false
    this.panning = this.#panners.size > 0
  }

  /** Ends a press, a drag or a selection rectangle. */
  #end(): void {
    this.#gesture = null
    this.held = null
    this.#lifted = null
    this.over = []
    this.overKey = null
    this.#anchor = null
    this.#stopAutoPan()
  }

  /** Moves the map while a drag is near its edge or past it. */
  #autoPan(): void {
    const { x, y } = this.#velocity()
    if (x === 0 && y === 0) this.#stopAutoPan()
    else this.#frame ||= requestAnimationFrame(this.#step)
  }

  #velocity(): Point {
    return this.#onOverlay ? { x: 0, y: 0 } : edgeVelocity(this.at, this.#camera.size)
  }

  #step = (now: number) => {
    this.#frame = 0
    if (!this.carried) return
    // Capped, so that a stalled frame does not jump.
    const seconds = Math.min(50, this.#lastFrame === undefined ? 16 : now - this.#lastFrame) / 1000
    this.#lastFrame = now
    const { x, y } = this.#velocity()
    this.#camera.viewport = pan(this.#camera.viewport, x * seconds, y * seconds)
    this.#autoPan()
  }

  #stopAutoPan(): void {
    cancelAnimationFrame(this.#frame)
    this.#frame = 0
    this.#lastFrame = undefined
  }
}
