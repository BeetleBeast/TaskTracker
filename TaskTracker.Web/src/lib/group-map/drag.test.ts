import { loadIn } from '../../i18n/load-in'
import { describe, expect, it } from 'vitest'
import type { Rect } from './geometry'
import {
  DRAG_THRESHOLD,
  dragNote,
  EDGE_SPEED,
  EDGE_ZONE,
  dropText,
  edgeVelocity,
  isTextEntry,
  isUndoKey,
  landingSlots,
  loadedText,
  movedPast,
  previewDrop,
  rectBetween,
} from './drag'
import { placeTasks } from './place-tasks'
import { NO_GROUP } from './regions'

describe('movedPast', () => {
  it('is false up to the threshold and true past it, in any direction', () => {
    const from = { x: 10, y: 10 }
    expect(movedPast(from, from)).toBe(false)
    expect(movedPast(from, { x: 10 + DRAG_THRESHOLD, y: 10 })).toBe(false)
    expect(movedPast(from, { x: 10 - DRAG_THRESHOLD - 1, y: 10 })).toBe(true)
    expect(movedPast(from, { x: 13, y: 13 })).toBe(true)
  })
})

describe('rectBetween', () => {
  it('has a non-negative size whichever way it was dragged', () => {
    expect(rectBetween({ x: 10, y: 20 }, { x: 4, y: 50 })).toEqual({ x: 4, y: 20, w: 6, h: 30 })
  })
})

describe('edgeVelocity', () => {
  const size = { w: 800, h: 600 }

  it('is still away from the edges', () => {
    expect(edgeVelocity({ x: 400, y: 300 }, size)).toEqual({ x: 0, y: 0 })
    expect(edgeVelocity({ x: EDGE_ZONE, y: 600 - EDGE_ZONE }, size)).toEqual({ x: 0, y: 0 })
  })

  it('moves the content away from the edge the pointer is near', () => {
    expect(edgeVelocity({ x: 0, y: 300 }, size)).toEqual({ x: EDGE_SPEED, y: 0 })
    expect(edgeVelocity({ x: 800, y: 300 }, size)).toEqual({ x: -EDGE_SPEED, y: 0 })
    expect(edgeVelocity({ x: 400, y: 0 }, size)).toEqual({ x: 0, y: EDGE_SPEED })
    expect(edgeVelocity({ x: 400, y: 600 }, size)).toEqual({ x: 0, y: -EDGE_SPEED })
  })

  it('is faster the nearer the edge, and no faster past it', () => {
    expect(edgeVelocity({ x: EDGE_ZONE / 2, y: 300 }, size).x).toBe(EDGE_SPEED / 2)
    expect(edgeVelocity({ x: -500, y: 300 }, size).x).toBe(EDGE_SPEED)
  })

  it('leaves the middle of a small window still', () => {
    expect(edgeVelocity({ x: 50, y: 40 }, { w: 100, h: 80 })).toEqual({ x: 0, y: 0 })
  })
})

// Two groups that overlap (1 and 2), one apart (3), one nested in the first (4).
const rects = new Map<number, Rect>([
  [1, { x: 0, y: 0, w: 800, h: 800 }],
  [2, { x: 400, y: 0, w: 800, h: 800 }],
  [3, { x: 2000, y: 0, w: 600, h: 600 }],
  [4, { x: 16, y: 500, w: 360, h: 200 }],
  [NO_GROUP, { x: 0, y: 1000, w: 600, h: 400 }],
])
const parents = new Map<number, number | null>([
  [1, null],
  [2, null],
  [3, null],
  [4, 1],
])
const names = new Map([
  [1, 'coding'],
  [2, 'work'],
  [3, 'home'],
  [4, 'svelte'],
])
const nameOf = (id: number) => names.get(id)!
const task = (id: number, groupIds: number[]) => ({
  id,
  groupIds,
  createdAt: `2026-01-01T00:00:00.${String(id).padStart(4, '0')}`,
})
const preview = (tasks: ReturnType<typeof task>[], target: number[]) =>
  previewDrop(tasks, target, parents, rects, nameOf)

describe('previewDrop', () => {
  it('adds the target to each task that lacks it and keeps the rest', () => {
    const p = preview([task(1, [1]), task(2, [1, 2]), task(3, [])], [2])
    expect(p.changes).toEqual([
      { id: 1, groupIds: [1, 2] },
      { id: 3, groupIds: [2] },
    ])
    expect(p.added).toEqual([2])
    expect(p.kept).toEqual([1])
    expect(p.count).toBe(2)
    expect(p.notes).toEqual(['1 already has it'])
  })

  it('counts a task in a nested group as being in the parent', () => {
    const p = preview([task(1, [4])], [1])
    expect(p.changes).toEqual([])
    expect(p.count).toBe(0)
    expect(p.added).toEqual([1])
    expect(p.notes).toEqual(['Already in coding'])
  })

  it('names only the groups of an overlap that some task lacks', () => {
    const p = preview([task(1, [1])], [1, 2])
    expect(p.added).toEqual([2])
    expect(p.kept).toEqual([1])
  })

  // The card shows in the group the placement picks: the deepest, then the lowest id, added or not.
  it('warns when the groups do not overlap, naming where the card will show', () => {
    expect(preview([task(1, [3])], [1]).notes).toEqual([
      "home and coding don't overlap; the card will show in coding with a home echo",
    ])
    expect(preview([task(1, [1])], [3]).notes).toEqual([
      "home and coding don't overlap; the card will show in coding with a home echo",
    ])
    // A nested group is deeper than the group added.
    expect(preview([task(1, [4])], [3]).notes).toEqual([
      "home and svelte don't overlap; the card will show in svelte with a home echo",
    ])
  })

  it('says "the cards" when several tasks end up the same way', () => {
    const p = preview([task(1, [1]), task(2, [1])], [3])
    expect(p.notes).toEqual(["home and coding don't overlap; the cards will show in coding with a home echo"])
  })

  it('counts the tasks that echo in another way', () => {
    const p = preview([task(1, [1]), task(2, [2])], [3])
    expect(p.notes).toEqual([
      "home and coding don't overlap; the card will show in coding with a home echo",
      '1 more task will show with echoes too',
    ])
  })

  it('says nothing of echoes when the groups overlap', () => {
    expect(preview([task(1, [1])], [2]).notes).toEqual([])
  })

  it('caps only the tasks that would change, so a repeated drop reaches the rest', () => {
    const selection = Array.from({ length: 500 }, (_, i) => task(i + 1, i < 200 ? [3] : []))
    const p = preview(selection, [3])
    expect(p.count).toBe(200)
    expect(p.changes[0].id).toBe(201)
    expect(p.changes.at(-1)!.id).toBe(400)
    expect(p.notes).toEqual(['200 already have it', 'At most 200 tasks change at once; 100 are left out'])
  })

  it('says which tasks the limits leave out', () => {
    const full = task(
      1,
      Array.from({ length: 20 }, (_, i) => 100 + i),
    )
    expect(preview([full], [2])).toMatchObject({ count: 0, notes: ['1 would be in more than 20 groups'] })
    const many = Array.from({ length: 203 }, (_, i) => task(i + 1, []))
    const p = preview(many, [3])
    expect(p.count).toBe(200)
    expect(p.notes).toContain('At most 200 tasks change at once; 3 are left out')
  })
})

describe('dropText', () => {
  it('words the drop', () => {
    expect(dropText(['home'], 2)).toBe('Adds home to 2 tasks, keeps the rest')
    expect(dropText(['coding', 'work'], 1)).toBe('Adds coding and work to 1 task, keeps the rest')
    expect(dropText(['home'], 0)).toBe('Nothing to add to home')
  })
})

describe('landingSlots', () => {
  const tasks = [task(1, [1]), task(2, [3])]
  const { placed } = placeTasks(tasks, rects, parents)

  it('gives the slots the changed cards will take, and no others', () => {
    const slots = landingSlots(tasks, [{ id: 1, groupIds: [1, 2] }], rects, parents, placed)
    expect(slots.map((s) => s.id)).toEqual([1])
    // Inside both rectangles: their shared area is from x 400 to 800.
    expect(slots[0].x).toBeGreaterThanOrEqual(400)
    expect(slots[0].x + 160).toBeLessThanOrEqual(800)
  })

  it('is empty without a change', () => {
    expect(landingSlots(tasks, [], rects, parents, placed)).toEqual([])
  })
})

describe('loadedText', () => {
  it('says how many of the group are loaded', () => {
    expect(loadedText('home', 143, 1204)).toBe(`home: 143 of ${(1204).toLocaleString('en-GB')} loaded`)
    expect(loadedText('No group', 12)).toBe('No group: 12 loaded')
  })

  it('never says more are loaded than there are', () => {
    expect(loadedText('home', 5, 3)).toBe('home: 5 of 5 loaded')
  })
})

describe('isUndoKey', () => {
  const key = (more: Partial<KeyboardEvent>) => ({
    key: 'z',
    ctrlKey: false,
    metaKey: false,
    shiftKey: false,
    altKey: false,
    ...more,
  })

  it('is Ctrl or Cmd with Z only', () => {
    expect(isUndoKey(key({ ctrlKey: true }))).toBe(true)
    expect(isUndoKey(key({ metaKey: true }))).toBe(true)
    expect(isUndoKey(key({ ctrlKey: true, key: 'Z' }))).toBe(true)
    expect(isUndoKey(key({}))).toBe(false)
    expect(isUndoKey(key({ ctrlKey: true, shiftKey: true }))).toBe(false)
    expect(isUndoKey(key({ ctrlKey: true, altKey: true }))).toBe(false)
    expect(isUndoKey(key({ ctrlKey: true, key: 'y' }))).toBe(false)
  })
})

describe('isTextEntry', () => {
  it('is true for fields that have their own undo', () => {
    for (const tagName of ['INPUT', 'TEXTAREA', 'SELECT']) expect(isTextEntry({ tagName })).toBe(true)
    expect(isTextEntry({ tagName: 'DIV', isContentEditable: true })).toBe(true)
    expect(isTextEntry({ tagName: 'DIV' })).toBe(false)
    expect(isTextEntry(null)).toBe(false)
  })
})

describe('dragNote', () => {
  it('is nothing when there is nothing to say', () => {
    expect(dragNote([], 0, false)).toBe('')
  })

  it('joins what the user should know before letting go', () => {
    expect(dragNote(['1 already has it'], 2, true)).toBe(
      '1 already has it. 2 selected tasks are not on the map and stay as they are. The last change is still saving, so this drop would be ignored',
    )
    expect(dragNote([], 1, false)).toBe('1 selected task is not on the map and stays as it is')
  })
})

describe('landingSlots with a tall card', () => {
  it('places the cards as they will be, tall ones included', () => {
    // Group 1 is one card wide and three high, so a tall card in it leaves exactly the third slot.
    const narrow = new Map([
      [1, { x: 0, y: 0, w: 168, h: 156 }],
      [2, { x: 1000, y: 0, w: 168, h: 52 }],
    ])
    const flat = new Map<number, number | null>()
    const tasks = [{ ...task(1, [1]), description: 'Long' }, task(2, [2])]
    const rows = (t: { id: number }) => (t.id === 1 ? 2 : 1) as 1 | 2
    const { placed } = placeTasks(tasks, narrow, flat, [], rows)

    const slots = landingSlots(tasks, [{ id: 2, groupIds: [1] }], narrow, flat, placed)

    const real = placeTasks([tasks[0], { ...tasks[1], groupIds: [1] }], narrow, flat, placed, rows)
    expect(slots).toEqual(real.placed.filter((p) => p.id === 2))
  })
})

describe('in another language', () => {
  it('says in Dutch what was loaded, with a Dutch number', async () => {
    const { loadedText } = await loadIn('nl', () => import('./drag'))
    expect(loadedText('home', 143, 1204)).toBe('home: 143 van 1.204 geladen')
  })
})
