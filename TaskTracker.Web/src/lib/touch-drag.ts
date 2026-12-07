// Dragging with a finger: a touch that rests on something picks it up, and moving it then drags it.
// A touch that moves at once scrolls, and one let go at once is a tap, both as before.

export const HOLD_MS = 400
/** How far a resting finger may wander, in pixels. */
export const HOLD_SLOP = 10

type Point = { x: number; y: number }

export type TouchHost = {
  /** Picked up. */
  lift(source: Element): void
  /** The first movement of what was picked up. */
  start(source: Element, at: Point): void
  move(source: Element, at: Point): void
  drop(source: Element, at: Point): void
  /** Picked up and put down without moving. */
  hold(source: Element): void
  /** Ends whatever `lift` began, however it ended. */
  end(source: Element): void
}

const moved = (from: Point, to: Point) => Math.hypot(to.x - from.x, to.y - from.y) > HOLD_SLOP

export class TouchDrag {
  #host: TouchHost
  #state: 'idle' | 'pressing' | 'lifted' | 'dragging' = 'idle'
  #source: Element | null = null
  #from: Point = { x: 0, y: 0 }
  #timer: ReturnType<typeof setTimeout> | undefined

  constructor(host: TouchHost) {
    this.#host = host
  }

  get lifted(): boolean {
    return this.#state === 'lifted' || this.#state === 'dragging'
  }

  /** A touch began on `source`, with `fingers` now down. */
  down(source: Element, fingers: number, at: Point): void {
    this.cancel()
    if (fingers !== 1) return
    this.#state = 'pressing'
    this.#source = source
    this.#from = at
    this.#timer = setTimeout(() => {
      this.#state = 'lifted'
      this.#host.lift(source)
    }, HOLD_MS)
  }

  /** True while the browser must not scroll. */
  move(at: Point): boolean {
    if (this.#state === 'pressing' && moved(this.#from, at)) this.cancel()
    if (this.#state === 'lifted' && moved(this.#from, at)) {
      this.#state = 'dragging'
      this.#host.start(this.#source!, at)
    }
    if (this.#state === 'dragging') this.#host.move(this.#source!, at)
    return this.lifted
  }

  /** True when the touch was not a tap, so that no click must follow it. */
  up(at: Point): boolean {
    const state = this.#state
    if (state === 'dragging') this.#host.drop(this.#source!, at)
    else if (state === 'lifted') this.#host.hold(this.#source!)
    this.cancel()
    return state === 'lifted' || state === 'dragging'
  }

  cancel(): void {
    clearTimeout(this.#timer)
    const source = this.lifted ? this.#source : null
    this.#state = 'idle'
    this.#source = null
    if (source) this.#host.end(source)
  }
}

/** Pixels to scroll in one frame, for a finger at `at` of something from `start` to `end`. */
export function edgeScroll(at: number, start: number, end: number, margin = 48, most = 16): number {
  const near = Math.min(margin, (end - start) / 4)
  const into = at < start + near ? at - (start + near) : at > end - near ? at - (end - near) : 0
  return Math.max(-most, Math.min(most, Math.round((into / near) * most))) || 0
}
