import {
  fitPadding,
  FLIGHT_MS,
  coastStep,
  flightAt,
  focusRect,
  keyViewport,
  minScaleFor,
  wheelFactor,
  zoomView,
} from '../../lib/group-map/camera'
import type { Rect } from '../../lib/group-map/geometry'
import { fitRects, pan, type Size, type Viewport } from '../../lib/group-map/viewport'

/** A pointer or mouse event's place, measured from the element's top left corner. */
export function pointIn(element: Element, event: { clientX: number; clientY: number }) {
  const box = element.getBoundingClientRect()
  return { x: event.clientX - box.left, y: event.clientY - box.top }
}

const reducedMotion = () => matchMedia('(prefers-reduced-motion: reduce)').matches

/** Where the map is looked at from, and the flights, glides, wheel and keys that move it. */
export class Camera {
  /** The size of the window onto the map, in screen pixels. */
  width = $state(0)
  height = $state(0)
  readonly size: Size = $derived({ w: this.width, h: this.height })
  viewport = $state.raw<Viewport>({ cx: 0, cy: 0, scale: 1 })
  /** Nothing is drawn or loaded until the camera has been fitted to the first layout. */
  ready = $state(false)
  /** The same for code that must not depend on it. */
  fitted = false

  #flight = 0
  #coast = 0
  #landed: () => void
  #steered: () => void
  #rects: () => ReadonlyMap<number, Rect>

  /**
   * `landed` runs when a flight is cut short, as loading waits until then. `steered` runs when the
   * wheel moves the map, which the camera hears of by itself. `rects` gives the layout, which says how
   * far out the map zooms.
   */
  constructor(
    landed: () => void,
    steered: () => void = () => {},
    rects: () => ReadonlyMap<number, Rect> = () => new Map(),
  ) {
    this.#landed = landed
    this.#steered = steered
    this.#rects = rects
  }

  get flying(): boolean {
    return this.#flight !== 0
  }

  /** Whether the map is still gliding after a pan. */
  get coasting(): boolean {
    return this.#coast !== 0
  }

  /** The layout, which limits zooming out. */
  get rects(): ReadonlyMap<number, Rect> {
    return this.#rects()
  }

  /** How far out the map zooms: until the whole layout fits. */
  get minScale(): number {
    return minScaleFor(this.#rects(), this.size)
  }

  /** Opens on all the rectangles, once there are any and the window has a size. */
  fit(rects: ReadonlyMap<number, Rect>): void {
    if (this.fitted || rects.size === 0 || this.width === 0 || this.height === 0) return
    this.fitted = true
    this.viewport = fitRects([...rects.values()], { w: this.width, h: this.height }, fitPadding({ w: this.width, h: this.height }))
    this.ready = true
  }

  /** Stops whatever is moving the camera by itself. */
  stopFlight(): void {
    if (this.#coast) {
      cancelAnimationFrame(this.#coast)
      this.#coast = 0
    }
    if (!this.#flight) return
    cancelAnimationFrame(this.#flight)
    this.#flight = 0
    this.#landed()
  }

  flyTo(target: Viewport): void {
    this.stopFlight()
    if (reducedMotion()) {
      this.viewport = target
      return
    }
    const from = this.viewport
    let start: number | undefined
    const step = (now: number) => {
      start ??= now
      const t = (now - start) / FLIGHT_MS
      this.#flight = t < 1 ? requestAnimationFrame(step) : 0
      this.viewport = flightAt(from, target, t)
    }
    this.#flight = requestAnimationFrame(step)
  }

  /**
   * Lets the content glide on after a pan, from the speed it had in screen pixels per millisecond.
   * Loading goes on meanwhile: a glide is short and stays near.
   */
  coast(velocity: { x: number; y: number }): void {
    this.stopFlight()
    if ((velocity.x === 0 && velocity.y === 0) || reducedMotion()) return
    let speed = velocity
    let last: number | undefined
    const step = (now: number) => {
      // Capped, so that a stalled frame does not jump.
      const frame = coastStep(speed, Math.min(50, last === undefined ? 16 : now - last))
      last = now
      this.#coast = frame.velocity ? requestAnimationFrame(step) : 0
      if (frame.velocity) speed = frame.velocity
      this.viewport = pan(this.viewport, frame.dx, frame.dy)
    }
    this.#coast = requestAnimationFrame(step)
  }

  flyToRect(rect: Rect | undefined): void {
    if (this.ready && rect) this.flyTo(focusRect(rect, this.size))
  }

  jumpTo({ x, y }: { x: number; y: number }): void {
    this.stopFlight()
    this.viewport = { cx: x, cy: y, scale: this.viewport.scale }
  }

  // Added by hand: only a listener that is not passive may stop the page from scrolling or zooming.
  // On the whole map, so that Ctrl + wheel over the key or the minimap does not zoom the page either.
  wheelZoom = (container: HTMLElement) => {
    const onwheel = (event: WheelEvent) => {
      // The key scrolls its own list.
      if (!event.ctrlKey && (event.target as Element).closest('.key')) return
      event.preventDefault()
      this.#steered()
      this.stopFlight()
      const factor = wheelFactor(event.deltaY, event.deltaMode, event.ctrlKey)
      // The surface fills the container, so a point in one is the same point in the other.
      this.viewport = zoomView(this.viewport, this.size, pointIn(container, event), factor, this.rects)
    }
    container.addEventListener('wheel', onwheel, { passive: false })
    return () => container.removeEventListener('wheel', onwheel)
  }

  onkeydown = (event: KeyboardEvent, rects: ReadonlyMap<number, Rect>) => {
    // Ctrl or Cmd with plus, minus or 0 zooms the page.
    if (!this.ready || event.ctrlKey || event.metaKey || event.altKey) return
    const next = keyViewport(this.viewport, this.size, event.key, rects)
    if (!next) return
    event.preventDefault()
    this.stopFlight()
    this.viewport = next
  }

  destroy(): void {
    cancelAnimationFrame(this.#flight)
    if (this.#coast) cancelAnimationFrame(this.#coast)
    this.#flight = 0
    this.#coast = 0
  }
}
