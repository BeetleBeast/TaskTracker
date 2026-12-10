// @vitest-environment svelte-client
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { Camera } from './camera.svelte'

/** Sends one wheel event to a camera whose surface is 800 x 600; `inKey` puts it over the group key. */
function wheel({ inKey = false, ctrlKey = false } = {}) {
  const steered = vi.fn()
  const camera = new Camera(() => {}, steered)
  camera.width = 800
  camera.height = 600
  let send!: (event: unknown) => void
  camera.wheelZoom({
    addEventListener: (_: string, listener: (event: unknown) => void) => (send = listener),
    removeEventListener: () => {},
    getBoundingClientRect: () => ({ left: 0, top: 0 }),
  } as unknown as HTMLElement)
  send({
    ctrlKey,
    deltaY: -100,
    deltaMode: 0,
    clientX: 400,
    clientY: 300,
    target: { closest: () => (inKey ? {} : null) },
    preventDefault: () => {},
  })
  return { camera, steered }
}

describe('the wheel', () => {
  it('zooms and says that the user has moved the map', () => {
    const { camera, steered } = wheel()
    expect(camera.viewport.scale).toBeGreaterThan(1)
    expect(steered).toHaveBeenCalledOnce()
  })

  it('says nothing when it only scrolls the group key', () => {
    const { camera, steered } = wheel({ inKey: true })
    expect(camera.viewport.scale).toBe(1)
    expect(steered).not.toHaveBeenCalled()
  })

  it('counts a zoom over the key with Ctrl', () => {
    expect(wheel({ inKey: true, ctrlKey: true }).steered).toHaveBeenCalledOnce()
  })
})

describe('the zoom limit', () => {
  const rects = new Map([[1, { x: 0, y: 0, w: 4000, h: 1000 }]])

  it('stops the wheel zooming out where all the rectangles fit', () => {
    const camera = new Camera(
      () => {},
      () => {},
      () => rects,
    )
    camera.width = 800
    camera.height = 600
    let send!: (event: unknown) => void
    camera.wheelZoom({
      addEventListener: (_: string, listener: (event: unknown) => void) => (send = listener),
      removeEventListener: () => {},
      getBoundingClientRect: () => ({ left: 0, top: 0 }),
    } as unknown as HTMLElement)
    const out = { ctrlKey: false, deltaY: 200, deltaMode: 0, clientX: 400, clientY: 300, target: { closest: () => null }, preventDefault: () => {} }
    for (let i = 0; i < 20; i++) send(out)

    expect(camera.viewport.scale).toBe(camera.minScale)
    // 48px a side: 6% of an 800px-wide window (fitPadding).
    expect(camera.minScale).toBeCloseTo((800 - 2 * 48) / 4000)
  })
})

describe('the glide', () => {
  let frames: FrameRequestCallback[]
  let reduced: boolean
  let now: number

  beforeEach(() => {
    frames = []
    reduced = false
    now = 0
    vi.stubGlobal('requestAnimationFrame', (run: FrameRequestCallback) => frames.push(run))
    vi.stubGlobal('cancelAnimationFrame', () => (frames = []))
    vi.stubGlobal('matchMedia', () => ({ matches: reduced }))
  })
  afterEach(() => vi.unstubAllGlobals())

  /** Runs the frames asked for, 16 ms apart, until there are none. */
  function run(most = 500) {
    while (frames.length > 0 && most-- > 0) {
      const next = frames.splice(0)
      now += 16
      for (const frame of next) frame(now)
    }
  }

  it('carries the content on, slower and slower, and then stops', () => {
    const landed = vi.fn()
    const camera = new Camera(landed)
    camera.coast({ x: 1, y: 0 })
    expect(camera.coasting).toBe(true)
    run()

    // Content moved right, so the camera looks further left.
    expect(camera.viewport.cx).toBeLessThan(-200)
    expect(camera.viewport.cx).toBeGreaterThan(-260)
    expect(camera.viewport.cy).toBe(0)
    expect(camera.coasting).toBe(false)
    // Loading never paused for it.
    expect(landed).not.toHaveBeenCalled()
  })

  it('is stopped by whatever stops a flight', () => {
    const camera = new Camera(() => {})
    camera.coast({ x: 1, y: 0 })
    run(3)
    const at = camera.viewport
    camera.stopFlight()
    run()

    expect(camera.coasting).toBe(false)
    expect(camera.viewport).toBe(at)
  })

  it('does not happen with reduced motion, or without any speed', () => {
    const camera = new Camera(() => {})
    camera.coast({ x: 0, y: 0 })
    reduced = true
    camera.coast({ x: 1, y: 1 })

    expect(camera.coasting).toBe(false)
    expect(frames).toEqual([])
  })
})
