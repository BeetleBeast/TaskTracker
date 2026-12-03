// @vitest-environment svelte-client
import { describe, expect, it, vi } from 'vitest'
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
