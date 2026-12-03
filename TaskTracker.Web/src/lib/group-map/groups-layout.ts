import type { Rect } from './geometry'
import { HEADER_BAND, MIN_SLOT, NO_GROUP } from './regions'

/*
 * Gives every group a rectangle on the map.
 *
 * Each set of siblings (the top-level groups, or the children of one group) is laid out the same way:
 *
 * 1. Chains. Hints between two siblings are taken strongest first, and each one links its two groups
 *    side by side unless that would give a group a third neighbour, close a loop, or make a chain too
 *    long (at most MAX_CHAIN groups, fewer in small sets) (so the weakest links are the ones dropped). This leaves short
 *    chains such as A-B-C. The strongest hint always links. In a chain, neighbours overlap by a vertical strip as wide as one to three
 *    card columns, so a task in both has room in the strip. A group only ever overlaps its left and
 *    right neighbour, and only when they share a hint.
 * 2. Shelves. Chains are placed left to right with a gap between them, so unhinted groups never
 *    touch, wrapping onto a new shelf below once the next chain would pass the shelf width. That
 *    width is sqrt(total area * SHAPE), the width of a SHAPE-shaped set of that area, or the widest
 *    chain when that is wider; capping chains at MAX_CHAIN groups keeps that case rare.
 *
 * A group's rectangle is, left to right: the strip it shares with its left neighbour, its inner part,
 * then the strip it shares with its right neighbour. The inner part has a free band of FREE_BAND at
 * the top for the group's own cards, its children laid out below that (recursively, as above), and
 * room at the bottom for the rest of its own cards. Children stay inside the inner part, so they never
 * reach into a strip: a child never overlaps its parent's neighbours or their children. Nothing but
 * ancestors covers the free band's inner part, and a parent's cards keep out of only the last
 * HEADER_BAND of it, above the children, so every group can hold at least one card of its own.
 *
 * Only hints between siblings count. A hint between groups in different parents, or between a group
 * and its ancestor, is ignored, so those groups stay apart (or simply nested).
 *
 * Sizes come from the task count (`weight`, see weights.ts): a block of card slots about SHAPE times as wide as tall,
 * with a minimum size. Everything is sorted by id first, so the same groups and hints give the same
 * rectangles in any input order. The NO_GROUP rectangle goes left of everything; a group in the input
 * with the id NO_GROUP only sets its size.
 */

/** A group to lay out. `weight` is how many tasks its own cards are for. */
export type LayoutGroup = { id: number; parentId: number | null; weight: number }

/** `weight` tasks were seen in both group `a` and group `b`. */
export type OverlapHint = { a: number; b: number; weight: number }

/** Height, in world units, kept free at the top of every group for its own tasks. */
export const FREE_BAND = 176

/** Space around children inside their parent, and around a group's own card block. */
const PAD = 16
/** Space between rectangles that do not overlap. */
const GAP = 48
/** Preferred width-to-height ratio of a card block and of a set of siblings. */
const SHAPE = 1.5
/** Weights above this stop growing the rectangle; the map shows "+N more" instead. */
const MAX_CARDS = 1000
/** An overlap strip holds one card column per this many shared tasks, from one to three columns. */
const TASKS_PER_STRIP_COLUMN = 4
const MAX_STRIP_COLUMNS = 3
/**
 * Most groups in one chain, so densely hinted groups do not become one long thin row. A set of n
 * siblings allows round(sqrt(n)) + 1 at most, so a few siblings do not end up in one row either.
 */
const MAX_CHAIN = 4

type Size = { w: number; h: number }

/** A rectangle for a group and all its descendants, relative to the top left of their sibling set. */
type Block = Size & { rects: Map<number, Rect> }

/** Room for `cards` card slots: whole columns and rows, both growing with the count. */
function cardBlock(cards: number): Size {
  const n = Math.max(1, cards)
  // Columns per row that makes the block about SHAPE times as wide as tall.
  const ratio = (SHAPE * MIN_SLOT.h) / MIN_SLOT.w
  const cols = Math.ceil(Math.sqrt(n * ratio))
  const rows = Math.max(2, Math.ceil(Math.sqrt(n / ratio)))
  return { w: cols * MIN_SLOT.w, h: rows * MIN_SLOT.h }
}

/** Width of the strip two neighbours share: whole card columns, plus padding. */
function stripWidth(sharedTasks: number): number {
  const cols = Math.min(MAX_STRIP_COLUMNS, Math.max(1, Math.ceil(sharedTasks / TASKS_PER_STRIP_COLUMN)))
  return cols * MIN_SLOT.w + PAD
}

const cleanWeight = (weight: number) => (weight > 0 ? Math.min(weight, MAX_CARDS) : 0)

const pairKey = (a: number, b: number) => (a < b ? `${a},${b}` : `${b},${a}`)

/** The groups by id (first entry wins) and each one's parent, with lost parents and cycles cut. */
function readTree(groups: LayoutGroup[]) {
  const byId = new Map<number, LayoutGroup>()
  for (const g of groups) if (g.id !== NO_GROUP && !byId.has(g.id)) byId.set(g.id, g)
  const ids = [...byId.keys()].sort((a, b) => a - b)

  const parentOf = new Map<number, number | null>()
  for (const id of ids) {
    const p = byId.get(id)!.parentId
    parentOf.set(id, p !== null && p !== id && byId.has(p) ? p : null)
  }

  // Walk up from each group; a walk that meets itself is a cycle, cut at its lowest id.
  const settled = new Set<number>()
  for (const id of ids) {
    const path: number[] = []
    for (let at: number | null = id; at !== null && !settled.has(at); at = parentOf.get(at)!) {
      const seen = path.indexOf(at)
      if (seen >= 0) {
        parentOf.set(Math.min(...path.slice(seen)), null)
        break
      }
      path.push(at)
    }
    for (const each of path) settled.add(each)
  }

  const childrenOf = new Map<number | null, number[]>()
  for (const id of ids) {
    const p = parentOf.get(id)!
    childrenOf.set(p, [...(childrenOf.get(p) ?? []), id])
  }
  return { byId, parentOf, childrenOf }
}

/** Each group's parent as the layout takes it: lost parents and cycles are cut. NO_GROUP is left out. */
export const parentTree = (groups: LayoutGroup[]): Map<number, number | null> => readTree(groups).parentOf

/**
 * For every group, archived or not, its nearest ancestor that is not archived (null for none), with lost
 * parents and cycles cut. Only the groups that are not archived are drawn, but a task in an archived one
 * is still in every group above it, as for the API's group filter.
 */
export function drawnParents(
  groups: readonly { id: number; parentId: number | null; archived?: boolean }[],
): Map<number, number | null> {
  const parents = parentTree(groups.map(({ id, parentId }) => ({ id, parentId, weight: 0 })))
  const archived = new Set(groups.filter((g) => g.archived).map((g) => g.id))
  return new Map(
    [...parents].map(([id, parent]) => {
      while (parent !== null && archived.has(parent)) parent = parents.get(parent)!
      return [id, parent]
    }),
  )
}

/** The strongest valid hint of each sibling pair, as pair key to shared task count. */
function siblingHints(hints: OverlapHint[], parentOf: Map<number, number | null>): Map<string, number> {
  const strongest = new Map<string, number>()
  for (const { a, b, weight } of hints) {
    if (a === b || !(weight > 0) || !parentOf.has(a) || !parentOf.has(b)) continue
    if (parentOf.get(a) !== parentOf.get(b)) continue
    const key = pairKey(a, b)
    strongest.set(key, Math.max(strongest.get(key) ?? 0, weight))
  }
  return strongest
}

/**
 * Sibling ids (sorted) as chains in which each neighbour pair shares a hint. Chains of one hint
 * component stay next to each other.
 */
function chainsOf(ids: number[], hintOf: Map<string, number>): number[][] {
  const edges: { a: number; b: number; weight: number }[] = []
  for (const [i, a] of ids.entries())
    for (const b of ids.slice(i + 1)) {
      const weight = hintOf.get(pairKey(a, b))
      if (weight !== undefined) edges.push({ a, b, weight })
    }
  edges.sort((x, y) => y.weight - x.weight || x.a - y.a || x.b - y.b)

  // Union-find roots: `chain` for chains being built, `component` for all hints.
  const chain = new Map(ids.map((id) => [id, id]))
  const component = new Map(ids.map((id) => [id, id]))
  const root = (of: Map<number, number>, id: number): number => {
    while (of.get(id) !== id) id = of.get(id)!
    return id
  }
  const join = (of: Map<number, number>, a: number, b: number) => {
    const [x, y] = [root(of, a), root(of, b)]
    of.set(Math.max(x, y), Math.min(x, y))
  }
  const neighbours = new Map<number, number[]>(ids.map((id) => [id, []]))
  // Group count of each chain, kept on its root.
  const length = new Map(ids.map((id) => [id, 1]))
  // Fewer siblings get shorter chains, so a few of them still stack into a roughly square set.
  const maxLength = Math.min(MAX_CHAIN, Math.round(Math.sqrt(ids.length)) + 1)

  for (const { a, b } of edges) {
    join(component, a, b)
    if (neighbours.get(a)!.length >= 2 || neighbours.get(b)!.length >= 2) continue
    const [x, y] = [root(chain, a), root(chain, b)]
    if (x === y || length.get(x)! + length.get(y)! > maxLength) continue
    length.set(Math.min(x, y), length.get(x)! + length.get(y)!)
    join(chain, a, b)
    neighbours.get(a)!.push(b)
    neighbours.get(b)!.push(a)
  }

  // Each chain read from its lower-id end.
  const chains: number[][] = []
  const done = new Set<number>()
  for (const start of ids) {
    if (done.has(start) || neighbours.get(start)!.length > 1) continue
    const line: number[] = []
    for (let at: number | undefined = start; at !== undefined; at = neighbours.get(at)!.find((n) => !done.has(n))) {
      line.push(at)
      done.add(at)
    }
    chains.push(line)
  }
  // Group chains by component (lowest id first); ids are sorted, so chains of one component keep their order.
  const order = (line: number[]) => root(component, line[0])
  return chains.sort((x, y) => order(x) - order(y) || Math.min(...x) - Math.min(...y))
}

/** Lays out the children of `parent` (null for the top level), with all their descendants. */
function layoutSiblings(
  parent: number | null,
  tree: ReturnType<typeof readTree>,
  hintOf: Map<string, number>,
): Block {
  const ids = tree.childrenOf.get(parent) ?? []
  const chains = chainsOf(ids, hintOf)

  // The strips each group shares with its left and right neighbour.
  const strips = new Map<number, { left: number; right: number }>(ids.map((id) => [id, { left: 0, right: 0 }]))
  for (const line of chains)
    for (let i = 1; i < line.length; i++) {
      const width = stripWidth(hintOf.get(pairKey(line[i - 1], line[i]))!)
      strips.get(line[i - 1])!.right = width
      strips.get(line[i])!.left = width
    }

  const blocks = new Map(ids.map((id) => [id, layoutGroup(id, strips.get(id)!, tree, hintOf)]))

  // A chain's size: its groups side by side, each overlapping the one before by their strip.
  const chainSize = (line: number[]): Size => ({
    w: line.reduce((w, id) => w + blocks.get(id)!.w - strips.get(id)!.left, 0),
    h: Math.max(...line.map((id) => blocks.get(id)!.h)),
  })
  const sizes = chains.map(chainSize)
  const totalArea = sizes.reduce((sum, s) => sum + (s.w + GAP) * (s.h + GAP), 0)
  const shelfWidth = Math.max(...sizes.map((s) => s.w), Math.sqrt(totalArea * SHAPE))

  const rects = new Map<number, Rect>()
  let x = 0
  let y = 0
  let shelfHeight = 0
  let width = 0
  for (const [i, line] of chains.entries()) {
    if (x > 0 && x + sizes[i].w > shelfWidth) {
      x = 0
      y += shelfHeight + GAP
      shelfHeight = 0
    }
    let at = x
    for (const id of line) {
      at -= strips.get(id)!.left
      for (const [each, r] of blocks.get(id)!.rects) rects.set(each, { ...r, x: r.x + at, y: r.y + y })
      at += blocks.get(id)!.w
    }
    width = Math.max(width, at)
    shelfHeight = Math.max(shelfHeight, sizes[i].h)
    x = at + GAP
  }
  return { w: width, h: y + shelfHeight, rects }
}

/** One group's rectangle (at 0, 0) and those of its descendants, given the strips it shares. */
function layoutGroup(
  id: number,
  strips: { left: number; right: number },
  tree: ReturnType<typeof readTree>,
  hintOf: Map<string, number>,
): Block {
  const own = cardBlock(cleanWeight(tree.byId.get(id)!.weight))
  const children = tree.childrenOf.has(id) ? layoutSiblings(id, tree, hintOf) : null

  // The inner part, between the strips.
  const innerWidth = Math.max(own.w, children?.w ?? 0) + 2 * PAD
  const innerHeight = children
    ? // The free band, less the room for the children's names, holds the first rows of own cards; the
      // rest go below the children.
      FREE_BAND + children.h + PAD + Math.max(0, own.h + PAD - (FREE_BAND - HEADER_BAND))
    : own.h + 2 * PAD

  const rects = new Map<number, Rect>([[id, { x: 0, y: 0, w: strips.left + innerWidth + strips.right, h: innerHeight }]])
  for (const [each, r] of children?.rects ?? [])
    rects.set(each, { ...r, x: r.x + strips.left + PAD, y: r.y + FREE_BAND })
  return { w: strips.left + innerWidth + strips.right, h: innerHeight, rects }
}

/**
 * A rectangle for every group, and one for NO_GROUP left of them all. See the comment at the top of
 * this file for how they are placed.
 */
export function layoutGroups(groups: LayoutGroup[], hints: OverlapHint[]): Map<number, Rect> {
  const tree = readTree(groups)
  const hintOf = siblingHints(hints, tree.parentOf)
  const top = layoutSiblings(null, tree, hintOf)

  const noGroupWeight = groups.find((g) => g.id === NO_GROUP)?.weight ?? 0
  const own = cardBlock(cleanWeight(noGroupWeight))
  const noGroup: Rect = { x: -GAP - own.w - 2 * PAD, y: 0, w: own.w + 2 * PAD, h: own.h + 2 * PAD }

  const sorted = [...top.rects].sort(([a], [b]) => a - b)
  return new Map([[NO_GROUP, noGroup], ...sorted])
}
