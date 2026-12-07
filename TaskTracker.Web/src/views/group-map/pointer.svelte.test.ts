// @vitest-environment svelte-client
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import type { Group, Task } from '../../api/types'
import { NO_GROUP } from '../../lib/group-map/regions'
import { HOLD_MS } from '../../lib/touch-drag'
import { data } from '../../state/data.svelte'
import { map } from '../../state/map.svelte'
import { selected, selectMany } from '../../state/selection.svelte'
import { Camera } from './camera.svelte'
import { MapPointer } from './pointer.svelte'

// The surface is 800 x 600 at the window's top left. With the camera on (400, 300) at scale 1, a
// screen point is the same world point.

type Fake = { kind: 'surface' | 'card' | 'button' | 'key' | 'overlay'; taskId?: number; groupId?: number }

const element = (fake: Fake) => {
  const self = {
    ...fake,
    closest(selector: string) {
      // A button here is one of a card's own, so it is in a slot too.
      if (selector === 'button') return fake.kind === 'button' ? {} : null
      if (selector === '.slot') {
        const inCard = fake.kind === 'card' || fake.kind === 'button'
        return inCard ? { dataset: { taskId: String(fake.taskId) } } : null
      }
      if (selector === '[data-group-id]') {
        return fake.kind === 'key' ? { dataset: { groupId: String(fake.groupId) } } : null
      }
      return null
    },
  }
  return self as unknown as Element
}

const empty = element({ kind: 'surface' })
const card = (taskId: number) => element({ kind: 'card', taskId })
const keyEntry = (groupId: number) => element({ kind: 'key', groupId })
const overlay = element({ kind: 'overlay' })

const captured: number[] = []
const inSurface = (e: unknown) => ['surface', 'card'].includes((e as Fake).kind)
const surface = {
  getBoundingClientRect: () => ({ left: 0, top: 0, width: 800, height: 600 }),
  setPointerCapture: (id: number) => captured.push(id),
  contains: inSurface,
  parentElement: { contains: () => true },
} as unknown as HTMLElement

type More = Partial<{
  pointerId: number
  pointerType: string
  button: number
  buttons: number
  ctrlKey: boolean
  metaKey: boolean
  shiftKey: boolean
  altKey: boolean
  timeStamp: number
  target: unknown
}>

const at = (x: number, y: number, more: More = {}) =>
  ({
    clientX: x,
    clientY: y,
    pointerId: 1,
    pointerType: 'mouse',
    button: 0,
    buttons: 1,
    ctrlKey: false,
    metaKey: false,
    shiftKey: false,
    altKey: false,
    timeStamp: 0,
    target: empty,
    currentTarget: surface,
    ...more,
  }) as unknown as PointerEvent & { currentTarget: HTMLElement }

const key = (name: string) => {
  const event = { key: name, preventDefault: vi.fn() }
  return event as unknown as KeyboardEvent & typeof event
}

const clickSwallowed = (pointer: MapPointer) => {
  const event = { stopPropagation: vi.fn(), preventDefault: vi.fn() }
  pointer.onclickcapture(event as unknown as MouseEvent)
  return event.stopPropagation.mock.calls.length > 0
}

let camera: Camera
let pointer: MapPointer
let drop: ReturnType<typeof vi.fn<(tasks: Task[], add: number[]) => void>>
let under: Element | null
let frames: Map<number, FrameRequestCallback>
let nextFrame = 0

const group = (id: number, name: string, taskCount = 10) =>
  ({ id, name, parentId: null, taskCount, archived: false }) as Group
const task = (id: number, groupIds: number[]) => ({ id, groupIds, version: `V${id}` }) as Task

beforeEach(() => {
  frames = new Map()
  vi.stubGlobal('requestAnimationFrame', (run: FrameRequestCallback) => {
    frames.set(++nextFrame, run)
    return nextFrame
  })
  vi.stubGlobal('cancelAnimationFrame', (id: number) => frames.delete(id))
  captured.length = 0
  selected.clear()
  data.groups = [group(1, 'coding'), group(2, 'home', 1204)]
  map.rects = new Map([
    [1, { x: 0, y: 0, w: 400, h: 600 }],
    [2, { x: 300, y: 0, w: 400, h: 600 }],
    [NO_GROUP, { x: 0, y: 700, w: 400, h: 200 }],
  ])
  map.tasks.clear()
  map.stats.clear()
  for (const t of [task(10, [1]), task(11, [1]), task(12, [2])]) map.tasks.set(t.id, t)
  map.placed = [
    { id: 10, x: 100, y: 100, main: 1, echoes: [], region: 'a', rows: 1 as const, wants: 1 as const },
    { id: 11, x: 100, y: 200, main: 1, echoes: [], region: 'a', rows: 1 as const, wants: 1 as const },
    { id: 12, x: 500, y: 100, main: 2, echoes: [], region: 'b', rows: 1 as const, wants: 1 as const },
  ]
  camera = new Camera(() => {})
  camera.width = 800
  camera.height = 600
  camera.viewport = { cx: 400, cy: 300, scale: 1 }
  under = empty
  drop = vi.fn()
  pointer = new MapPointer(camera, { drop, elementAt: () => under })
})

afterEach(() => {
  pointer.destroy()
  vi.unstubAllGlobals()
})

/** The ids of what is being dragged. */
const carried = () => pointer.carried?.map((t) => t.id) ?? null

/** Presses card 10 and moves the pointer to (x, y). */
function carry(x: number, y: number, more: More = {}) {
  pointer.onpointerdown(at(100, 100, { target: card(10), ...more }))
  pointer.onpointermove(at(x, y, more))
}

describe('pressing a card', () => {
  it('leaves a click without movement to the card, and does not pan', () => {
    pointer.onpointerdown(at(100, 100, { target: card(10) }))
    pointer.onpointermove(at(102, 101))
    pointer.onpointerup(at(102, 101))

    expect(captured).toEqual([])
    expect(camera.viewport).toEqual({ cx: 400, cy: 300, scale: 1 })
    expect(pointer.carried).toBeNull()
    expect(clickSwallowed(pointer)).toBe(false)
  })

  it('lifts the selection when dragged from a selected card, without panning', () => {
    selectMany([11, 10, 99])
    carry(160, 160)

    expect(carried()).toEqual([10, 11])
    expect(pointer.notOnMap).toBe(1)
    expect(captured).toEqual([1])
    expect(camera.viewport).toEqual({ cx: 400, cy: 300, scale: 1 })
    expect(pointer.panning).toBe(false)
  })

  it('selects an unselected card that is dragged, alone', () => {
    selectMany([11, 12])
    carry(160, 160)

    expect([...selected]).toEqual([10])
    expect(carried()).toEqual([10])
  })

  it('adds an unselected card to the drag when a modifier is held', () => {
    selectMany([11])
    carry(160, 160, { ctrlKey: true })

    expect(carried()).toEqual([10, 11])
  })

  it('drops the press when the button was released unseen', () => {
    pointer.onpointerdown(at(100, 100, { target: card(10) }))
    pointer.onpointermove(at(200, 200, { buttons: 0 }))

    expect(pointer.carried).toBeNull()
  })

  it('leaves a press on a button of the card to the button', () => {
    pointer.onpointerdown(at(100, 100, { target: element({ kind: 'button', taskId: 10 }) }))
    pointer.onpointermove(at(200, 200))
    pointer.onpointerup(at(200, 200))

    expect(pointer.carried).toBeNull()
    expect(captured).toEqual([])
    expect(camera.viewport).toEqual({ cx: 400, cy: 300, scale: 1 })
  })

  it('pans when a finger on it moves at once', () => {
    pointer.onpointerdown(at(100, 100, { target: card(10), pointerType: 'touch' }))
    // Not captured at once, or a tap would not reach the card.
    expect(captured).toEqual([])
    pointer.onpointermove(at(160, 100, { pointerType: 'touch' }))

    expect(pointer.carried).toBeNull()
    expect(captured).toEqual([1])
    expect(camera.viewport.cx).toBe(340)
    pointer.onpointerup(at(160, 100, { pointerType: 'touch' }))
    expect(clickSwallowed(pointer)).toBe(true)
  })
})

describe('a finger resting on a card', () => {
  beforeEach(() => vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout'] }))
  afterEach(() => vi.useRealTimers())

  const finger = (x: number, y: number, more: More = {}) => at(x, y, { pointerType: 'touch', ...more })
  const rest = (more: More = {}) => {
    pointer.onpointerdown(finger(100, 100, { target: card(10), ...more }))
    vi.advanceTimersByTime(HOLD_MS)
  }

  it('picks it up', () => {
    rest()
    expect(pointer.held).toBe(10)
    expect(captured).toEqual([1])
    expect(pointer.panning).toBe(false)
  })

  it('selects it when let go without moving, and no click follows', () => {
    rest()
    pointer.onpointermove(finger(103, 100))
    pointer.onpointerup(finger(103, 100))
    expect([...selected]).toEqual([10])
    expect(pointer.held).toBeNull()
    expect(pointer.carried).toBeNull()
    expect(clickSwallowed(pointer)).toBe(true)
  })

  it('takes it out of the selection again', () => {
    selectMany([10, 11])
    rest()
    pointer.onpointerup(finger(100, 100))
    expect([...selected]).toEqual([11])
  })

  it('drags it once it moves, without panning, and drops it', () => {
    rest()
    pointer.onpointermove(finger(350, 100))
    expect(carried()).toEqual([10])
    expect(pointer.held).toBeNull()
    expect(camera.viewport.cx).toBe(400)
    pointer.onpointerup(finger(350, 100))
    expect(drop).toHaveBeenCalledOnce()
  })

  it.each([
    ['let go at once', () => pointer.onpointerup(finger(100, 100))],
    ['joined by a second finger', () => pointer.onpointerdown(finger(300, 100, { pointerId: 2 }))],
    ['moved away', () => pointer.onpointermove(finger(130, 100))],
    ['taken away', () => pointer.onpointercancel(finger(100, 100))],
  ])('is not picked up when %s first', (_, then) => {
    pointer.onpointerdown(finger(100, 100, { target: card(10) }))
    then()
    vi.advanceTimersByTime(HOLD_MS)
    expect(pointer.held).toBeNull()
    expect(selected.size).toBe(0)
  })

  it('is not for a mouse, or on empty space', () => {
    pointer.onpointerdown(at(100, 100, { target: card(10) }))
    vi.advanceTimersByTime(HOLD_MS)
    expect(pointer.held).toBeNull()
    pointer.onpointerup(at(100, 100))
    pointer.onpointerdown(finger(500, 500))
    vi.advanceTimersByTime(HOLD_MS)
    expect(pointer.held).toBeNull()
  })
})

describe('dragging', () => {
  it('finds the groups under the pointer and drops on all of an overlap', () => {
    carry(350, 300)
    expect(pointer.over).toEqual([1, 2])

    pointer.onpointerup(at(350, 300))

    expect(drop).toHaveBeenCalledExactlyOnceWith([map.tasks.get(10)], [1, 2])
    expect(pointer.carried).toBeNull()
    expect(pointer.over).toEqual([])
    expect(clickSwallowed(pointer)).toBe(true)
  })

  it('limits an overlap to the topmost group with Alt, also pressed while still', () => {
    carry(350, 300)
    const alt = key('Alt')
    pointer.onkeydown(alt)

    expect(alt.preventDefault).toHaveBeenCalled()
    expect(pointer.over).toEqual([1])
    pointer.onkeyup(key('Alt'))
    expect(pointer.over).toEqual([1, 2])
    pointer.onpointerup(at(350, 300, { altKey: true }))
    expect(drop.mock.calls[0][1]).toEqual([1])
  })

  it('drops on a key entry, without moving the map under the key', () => {
    carry(10, 590)
    frames.clear()
    under = keyEntry(2)
    pointer.onpointermove(at(10, 590))

    expect(pointer.overKey).toBe(2)
    expect(pointer.over).toEqual([2])
    expect(frames.size).toBe(0)
    pointer.onpointerup(at(10, 590))
    expect(drop.mock.calls[0][1]).toEqual([2])
  })

  it('drops nowhere on another part of the map, or outside it', () => {
    for (const element of [overlay, null]) {
      under = element
      carry(350, 300)
      expect(pointer.over).toEqual([])
      pointer.onpointerup(at(350, 300))
    }
    expect(drop).not.toHaveBeenCalled()
  })

  it('is cancelled by Escape, and the release then does nothing', () => {
    carry(350, 300)
    const escape = key('Escape')
    pointer.onkeydown(escape)

    expect(escape.preventDefault).toHaveBeenCalled()
    expect(pointer.carried).toBeNull()
    pointer.onpointermove(at(360, 310))
    pointer.onpointerup(at(360, 310))
    expect(drop).not.toHaveBeenCalled()
    expect(clickSwallowed(pointer)).toBe(true)
  })

  it('leaves Escape alone when nothing is dragged', () => {
    const escape = key('Escape')
    pointer.onkeydown(escape)
    expect(escape.preventDefault).not.toHaveBeenCalled()
  })

  it('is cleaned up by a cancelled pointer or a lost capture', () => {
    for (const end of [
      () => pointer.onpointercancel(at(350, 300)),
      () => pointer.onlostpointercapture(at(350, 300, { target: surface })),
    ]) {
      carry(350, 300)
      end()
      expect(pointer.carried).toBeNull()
      pointer.onpointerup(at(350, 300))
    }
    expect(drop).not.toHaveBeenCalled()
  })

  it('is not ended by a capture lost inside the surface', () => {
    carry(350, 300)
    pointer.onlostpointercapture(at(350, 300, { target: card(10) }))
    expect(carried()).toEqual([10])
  })

  it('moves the map near an edge, and stops when the drag ends or the view goes', () => {
    carry(795, 300)
    expect(frames.size).toBe(1)
    const [run] = frames.values()
    frames.clear()
    run(1000)
    // The camera goes towards the right edge.
    expect(camera.viewport.cx).toBeGreaterThan(400)
    expect(frames.size).toBe(1)

    pointer.onpointerup(at(795, 300))
    expect(frames.size).toBe(0)

    carry(795, 300)
    pointer.destroy()
    expect(frames.size).toBe(0)
  })

  it('stops moving the map away from the edge', () => {
    carry(795, 300)
    pointer.onpointermove(at(400, 300))
    expect(frames.size).toBe(0)
  })

  it('finds the target again when the camera has moved', () => {
    carry(200, 300)
    expect(pointer.over).toEqual([1])
    camera.viewport = { cx: 700, cy: 300, scale: 1 }
    pointer.retarget()
    expect(pointer.over).toEqual([2])
  })
})

describe('tasks leaving the map during a drag', () => {
  it('keeps what was picked up, and drops all of it', () => {
    selectMany([10, 11])
    const picked = [map.tasks.get(10), map.tasks.get(11)]
    carry(600, 300)
    // As an eviction, or a reload that does not bring them again, would.
    map.tasks.clear()

    expect(carried()).toEqual([10, 11])
    pointer.retarget()
    expect(pointer.over).toEqual([2])
    pointer.onpointerup(at(600, 300))
    expect(drop).toHaveBeenCalledExactlyOnceWith(picked, [2])
  })

  it('takes the newer copy of a task the map has loaded again', () => {
    selectMany([10, 11])
    const kept = map.tasks.get(11)
    carry(600, 300)
    expect(carried()).toEqual([10, 11])
    const newer = { ...task(10, [1]), version: 'later' }
    map.tasks.set(10, newer)
    map.tasks.delete(11)

    pointer.onpointerup(at(600, 300))

    expect(drop.mock.calls[0][0]).toEqual([newer, kept])
  })
})

describe('empty space', () => {
  it('clears the selection on a click', () => {
    selectMany([10, 11])
    pointer.onpointerdown(at(50, 50))
    pointer.onpointerup(at(51, 50))
    expect(selected.size).toBe(0)
  })

  it('pans on a drag and keeps the selection', () => {
    selectMany([10])
    pointer.onpointerdown(at(50, 50))
    expect(pointer.panning).toBe(true)
    pointer.onpointermove(at(150, 50))
    pointer.onpointerup(at(150, 50))

    expect(camera.viewport.cx).toBe(300)
    expect(selected.size).toBe(1)
    expect(pointer.panning).toBe(false)
  })

  it('keeps the selection on a Ctrl click and after a second finger', () => {
    selectMany([10])
    pointer.onpointerdown(at(50, 50, { ctrlKey: true }))
    pointer.onpointerup(at(50, 50, { ctrlKey: true }))
    expect(selected.size).toBe(1)

    pointer.onpointerdown(at(50, 50, { pointerType: 'touch' }))
    pointer.onpointerdown(at(90, 50, { pointerType: 'touch', pointerId: 2 }))
    pointer.onpointerup(at(90, 50, { pointerType: 'touch', pointerId: 2 }))
    pointer.onpointerup(at(50, 50, { pointerType: 'touch' }))
    expect(selected.size).toBe(1)
  })

  it('selects the cards in a Shift-drag rectangle, adding to the selection', () => {
    selectMany([12])
    pointer.onpointerdown(at(300, 300, { shiftKey: true }))
    pointer.onpointermove(at(90, 90, { shiftKey: true }))
    expect(pointer.marquee).toEqual({ x: 90, y: 90, w: 210, h: 210 })
    pointer.onpointerup(at(90, 90, { shiftKey: true }))

    expect([...selected].sort()).toEqual([10, 11, 12])
    expect(camera.viewport).toEqual({ cx: 400, cy: 300, scale: 1 })
    expect(pointer.marquee).toBeNull()
  })

  it('drops a Shift-drag rectangle on Escape', () => {
    pointer.onpointerdown(at(300, 300, { shiftKey: true }))
    pointer.onpointermove(at(90, 90, { shiftKey: true }))
    pointer.onkeydown(key('Escape'))
    pointer.onpointerup(at(90, 90, { shiftKey: true }))
    expect(selected.size).toBe(0)
    expect(pointer.marquee).toBeNull()
  })
})

describe('double click', () => {
  it('selects the loaded tasks of the group and says how many are loaded', () => {
    pointer.ondblclick(at(600, 400))
    expect([...selected]).toEqual([12])
    // The group's taskCount includes finished tasks, so no total is given until the open count is in.
    expect(pointer.note).toBe('home: 1 loaded')
    pointer.onpointerdown(at(50, 50))
    expect(pointer.note).toBe('')
  })

  it('takes the open count when it is known', () => {
    map.stats.set(1, { open: 7, overdue: 0, dueThisWeek: 0, waiting: 0, followUpDue: 0 })
    pointer.ondblclick(at(50, 400))
    expect(pointer.note).toBe('coding: 2 of 7 loaded')
  })

  it('does nothing on a card or outside every group', () => {
    pointer.ondblclick(at(600, 400, { target: card(12) }))
    pointer.ondblclick(at(750, 400))
    expect(selected.size).toBe(0)
    expect(pointer.note).toBe('')
  })
})

describe('gliding after a pan', () => {
  beforeEach(() => vi.stubGlobal('matchMedia', () => ({ matches: false })))

  /** Drags empty space 100 px to the right in 50 ms, and lets go at `released`. */
  function flick(released = 50, more: More = {}) {
    pointer.onpointerdown(at(100, 100, { timeStamp: 0, ...more }))
    pointer.onpointermove(at(150, 100, { timeStamp: 25, ...more }))
    pointer.onpointermove(at(200, 100, { timeStamp: 50, ...more }))
    pointer.onpointerup(at(200, 100, { timeStamp: released, ...more }))
  }

  it('lets the map glide on from the speed it was let go at', () => {
    const coast = vi.spyOn(camera, 'coast')
    flick()
    expect(coast).toHaveBeenCalledExactlyOnceWith({ x: 2, y: 0 })
    expect(camera.coasting).toBe(true)
  })

  it('does so for a finger as well', () => {
    flick(50, { pointerType: 'touch' })
    expect(camera.coasting).toBe(true)
  })

  it('does not glide when the pointer rested before it was let go', () => {
    flick(400)
    expect(camera.coasting).toBe(false)
  })

  it('does not glide after two fingers', () => {
    const finger = (pointerId: number, x: number, timeStamp: number) => at(x, 100, { pointerId, pointerType: 'touch', timeStamp })
    pointer.onpointerdown(finger(1, 100, 0))
    pointer.onpointerdown(finger(2, 300, 0))
    pointer.onpointermove(finger(2, 340, 20))
    pointer.onpointerup(finger(2, 340, 25))
    pointer.onpointermove(finger(1, 150, 30))
    pointer.onpointermove(finger(1, 200, 50))
    pointer.onpointerup(finger(1, 200, 50))
    expect(camera.coasting).toBe(false)
  })

  it('stops on a press, which then neither clears the selection nor opens a card', () => {
    selectMany([10])
    camera.coast({ x: 1, y: 0 })
    pointer.onpointerdown(at(100, 100))
    pointer.onpointerup(at(100, 100))

    expect(camera.coasting).toBe(false)
    expect([...selected]).toEqual([10])

    camera.coast({ x: 1, y: 0 })
    pointer.onpointerdown(at(100, 100, { target: card(10) }))
    pointer.onpointerup(at(100, 100))
    expect(clickSwallowed(pointer)).toBe(true)
  })

  it('pinches out no further than the map allows', () => {
    camera = new Camera(
      () => {},
      () => {},
      () => map.rects,
    )
    camera.width = 800
    camera.height = 600
    camera.viewport = { cx: 400, cy: 300, scale: 1 }
    pointer = new MapPointer(camera, { drop, elementAt: () => under })
    const finger = (pointerId: number, x: number) => at(x, 300, { pointerId, pointerType: 'touch' })

    pointer.onpointerdown(finger(1, 100))
    pointer.onpointerdown(finger(2, 700))
    pointer.onpointermove(finger(1, 395))
    pointer.onpointermove(finger(2, 405))

    expect(camera.viewport.scale).toBeCloseTo(camera.minScale)
  })
})

describe('the overview', () => {
  const target = { cx: 200, cy: 300, scale: 0.5 }
  let zoomTarget: ReturnType<typeof vi.fn<(point: { x: number; y: number }) => typeof target | null>>

  beforeEach(() => {
    // Reduced motion, so that a flight is there at once.
    vi.stubGlobal('matchMedia', () => ({ matches: true }))
    zoomTarget = vi.fn(() => target)
    pointer = new MapPointer(camera, { drop, elementAt: () => under, cardsShown: () => false, zoomTarget })
  })

  const press = (x: number, y: number, timeStamp: number) => {
    pointer.onpointerdown(at(x, y, { timeStamp }))
    pointer.onpointerup(at(x, y, { timeStamp: timeStamp + 20 }))
  }

  it('zooms to the box clicked, and keeps the selection', () => {
    selectMany([10])
    press(100, 120, 1000)

    expect(zoomTarget).toHaveBeenCalledExactlyOnceWith({ x: 100, y: 120 })
    expect(camera.viewport).toEqual(target)
    expect([...selected]).toEqual([10])
  })

  it('clears the selection on a click outside the boxes', () => {
    zoomTarget.mockReturnValue(null)
    selectMany([10])
    press(100, 120, 1000)

    expect(selected.size).toBe(0)
    expect(camera.viewport.scale).toBe(1)
  })

  it('takes no notice of the second click of a double click', () => {
    press(100, 120, 1000)
    selectMany([10])
    // The card that has since appeared under the pointer.
    pointer.onpointerdown(at(101, 120, { timeStamp: 1150, target: card(10) }))
    pointer.onpointerup(at(101, 120, { timeStamp: 1170 }))

    expect(clickSwallowed(pointer)).toBe(true)
    expect(zoomTarget).toHaveBeenCalledOnce()
    pointer.ondblclick({ clientX: 101, clientY: 120, timeStamp: 1170, target: empty, currentTarget: surface } as unknown as MouseEvent & {
      currentTarget: HTMLElement
    })
    expect([...selected]).toEqual([10])
    expect(pointer.note).toBe('')
  })

  it('takes a click elsewhere, or a later one, as usual', () => {
    press(100, 120, 1000)
    zoomTarget.mockReturnValue(null)
    selectMany([10])
    press(400, 120, 1100)
    expect(selected.size).toBe(0)

    selectMany([10])
    press(100, 120, 5000)
    expect(selected.size).toBe(0)
  })

  it('pans on a drag from a box, without zooming to it', () => {
    pointer.onpointerdown(at(100, 100, { timeStamp: 1000 }))
    pointer.onpointermove(at(160, 100, { timeStamp: 1200 }))
    pointer.onpointerup(at(160, 100, { timeStamp: 1600 }))

    expect(zoomTarget).not.toHaveBeenCalled()
    expect(camera.viewport.cx).toBe(340)
  })

  it('draws no selection box, as there are no cards to see in it', () => {
    pointer.onpointerdown(at(100, 100, { shiftKey: true }))
    pointer.onpointermove(at(200, 200, { shiftKey: true }))

    expect(pointer.marquee).toBeNull()
    expect(camera.viewport.cx).toBe(300)
  })
})
