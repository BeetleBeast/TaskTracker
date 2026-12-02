# Web Group map: Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build the Group map view: an infinite pan-and-zoom board where groups are rounded rectangles, tasks are cards placed in the right overlap, tasks load only for what is on screen, and dragging selected tasks onto a group adds that group.

**Architecture:** All geometry, layout, placement and drop rules are pure TypeScript in `src/lib/group-map/` (tested exactly, including the "never draw a card in a group it is not in" rule as a property test). A state module loads tasks and stats lazily for the groups in view. `GroupMap.svelte` is a thin DOM renderer: a transformed container with positioned rectangles and cards, pointer handlers for pan, zoom, select and drag.

**Tech Stack:** Svelte 5 runes, TypeScript, vitest (node). **No new dependencies.**

**Spec:** `docs/superpowers/specs/2026-11-30-web-app-structure-design.md`, sections "Group map behaviour" and "Visual design direction". **Prerequisite:** `docs/superpowers/plans/2026-11-30-web-app-shell-and-views.md` is done (this plan uses its Interfaces: `api/*`, `lib/colors`, `lib/filter`, `lib/dashboard`, `state/*`, `components/*`, the shell and popovers).

**Changed while building the first plan (use these, not older wording):**
- `combineQueries(view, filter): TaskQuery | null` and `searchDebounce(initialSearch)` are in `lib/filter.ts`; `groupsOf(task, groups)` and `isInGroup` are in `lib/groups.ts`; `ALL_STATUSES` and `STATUS_LABELS` are in `lib/status.ts`. Do not write these again.
- The shared filter always narrows, never replaces: every map query (group pages, sample, group stats) is built as `combineQueries(viewQuery, toTaskQuery(filter))`, and a `null` result means no request.
- `isOverdue` is in `lib/due.ts`. The selection click handler `selectOnClick` is in `state/selection.svelte.ts`.
- Fallback group colours are no longer `id * 137.5`; call `groupColor`/`fallbackColor` and do not assume a hue.
- A load error for groups and milestones is `data.loadError`; `loadReference` rethrows non-401 errors, so callers must catch.

## Global Constraints

- Same rules as the first plan: work in `TaskTracker.Web/`, paths relative to `TaskTracker.Web/src/` unless they start with `TaskTracker.Web/`; Svelte 5 runes only; no new dependencies; tests colocated as `*.test.ts` in the vitest node environment; pure code in `lib/` imports nothing from `svelte` or `state/`; `npm test`, `npm run check` and `npm run build` pass at the end of every task; no changes to `TaskTracker.Api/`.
- Branch: continue on `feat/web-app-shell` (or a branch the owner names). **Leave all changes uncommitted**; a task's last step is a checkpoint. If ever asked to commit: no attribution lines. Run `graphify update .` after code changes.
- Exact values from the spec: card styles by zoom scale `< 0.15` dot, `< 0.4` chip, `< 0.8` compact, otherwise full; bulk drops capped at 200 tasks; undo toast lasts 8 seconds; layout cached in local storage and recomputed only when the group structure changes, plus a "Re-tidy" button; open tasks only (`OPEN_STATUSES`) and top-level only (`topLevel: true`); cards ordered by `createdAt` then `id`; a task may be in at most 20 groups (`TaskInput.MaxGroups`); the selection ring uses `--accent`; overlaps are hatched; the key entries are drop targets.
- My calls made while planning (the owner has not ruled on them): world units: a full card is 160 x 44 with an 8 gap; overlap hints come from a sample of the 300 newest open top-level tasks (3 pages of 100) loaded when the map opens, because the API has no overlap counts; a region that runs out of slots shows a "+N more" slot instead of growing the rectangle (growing it would change the geometry the rule depends on); group stats (overdue, due this week, waiting) are fetched lazily only for groups on screen, 4 requests at a time; tasks far outside the view are evicted only when more than 1500 are loaded; the map is DOM, not canvas (only on-screen cards are rendered, and DOM keeps keyboard focus and accessibility simple).

## Review Focus

Each line is pinned by a test in the task named in brackets.

- A task in two groups whose rectangles do not overlap: the card is in its main group with an echo for the other, and never inside a rectangle of a group it is not in. [Task 4]
- A task directly in a child group, a task only in the parent, and a task in no group: the child's card is inside the child; the parent-only card is in the parent's free band, outside every child; the ungrouped card is in the no-group area. [Tasks 2, 4]
- Dropping a selection where some tasks already have the group (no request for those), where one is at 20 groups (refused with a message), and where one answers 412 (skipped and reported, the rest saved). [Task 9]
- An app with zero groups, one group, or only ungrouped tasks: the map fits the view without `NaN` and still shows the cards. [Tasks 3, 5]
- Local storage that throws (private window) or returns garbage: the layout is still computed and the map still works. [Task 11]

---

### Task 1: Geometry

**Files:**
- Create: `lib/group-map/geometry.ts`
- Test: `lib/group-map/geometry.test.ts`

**Interfaces:**
- Produces (exact): `type Rect = { x: number; y: number; w: number; h: number }`; `intersect(a: Rect, b: Rect): Rect | null` (null when the overlap has no area); `subtract(a: Rect, b: Rect): Rect[]` (`a` minus `b` as at most four non-overlapping rectangles; `[a]` when they do not overlap; `[]` when `b` covers `a`); `subtractAll(a: Rect, others: Rect[]): Rect[]`; `overlaps(a: Rect, b: Rect): boolean` (positive area); `contains(outer: Rect, inner: Rect): boolean`; `area(r: Rect): number`; `inflate(r: Rect, d: number): Rect`; `union(rects: Rect[]): Rect` (bounding box; throws on an empty list).

- [ ] **Step 1: Write failing tests.** `intersect of touching edges is null`; `intersect returns the shared rectangle`; `subtract returns [a] when disjoint`, `[] when covered`, `four pieces when b is strictly inside a` whose areas sum to `area(a) - area(b)` and which do not overlap each other; `subtractAll removes several rectangles`; `contains` and `inflate` basic cases; `union` of two rectangles.
- [ ] **Step 2: Run** `npm test -- lib/group-map/geometry`. Expected: FAIL.
- [ ] **Step 3: Implement** the functions above.
- [ ] **Step 4: Run** `npm test && npm run check`. Expected: PASS.
- [ ] **Step 5: Checkpoint.** Leave uncommitted.

---

### Task 2: Regions (where a card may go)

**Files:**
- Create: `lib/group-map/regions.ts`
- Test: `lib/group-map/regions.test.ts`

**Interfaces:**
- Consumes: `Rect`, `intersect`, `subtractAll`, `area`.
- Produces (exact): `const NO_GROUP = -1` (id of the "no group" rectangle the layout provides); `withAncestors(groupIds: number[], parentOf: ReadonlyMap<number, number | null>): Set<number>` (the ids plus every ancestor); `type Placement = { main: number; pieces: Rect[]; echoes: number[] }`; `placementFor(taskGroupIds: number[], rects: ReadonlyMap<number, Rect>, parentOf: ReadonlyMap<number, number | null>): Placement`.
  - Rule: `S = withAncestors(taskGroupIds)` (just `{NO_GROUP}` for a task with no groups). Region = intersection of `rects.get(g)` for `g` in `S` that have a rectangle, minus every rectangle of a group not in `S`. If that region has area, `main` is the deepest group of `taskGroupIds` (depth, then lowest id; `NO_GROUP` for none) and `echoes` is `[]`. If it has none, fall back: `main` is the deepest group whose own rectangle minus the non-member rectangles has area, `pieces` is that area, and `echoes` is the task's other direct groups sorted by id. A task whose every group has no free area returns `pieces: []` (the placer shows it in overflow).

- [ ] **Step 1: Write failing tests** on hand-built rectangles: `a task in A and B is placed in the A-and-B overlap`; `a task only in A is placed in A minus B`; `groups that do not overlap give main plus an echo` (`echoes` is the other group, `pieces` lie inside `main`'s rectangle and outside the other's); `a task in a child is placed inside the child, and counts as in the parent` (parent P contains child C: a task in C gets `pieces` inside C); `a task only in the parent gets pieces outside every child`; `a task with no groups is placed in the NO_GROUP rectangle`; `withAncestors adds all ancestors`; and `no piece ever overlaps the rectangle of a group the task is not in` over these cases.
- [ ] **Step 2: Run** `npm test -- lib/group-map/regions`. Expected: FAIL.
- [ ] **Step 3: Implement** `regions.ts` with the rule above.
- [ ] **Step 4: Run** `npm test && npm run check`. Expected: PASS.
- [ ] **Step 5: Checkpoint.** Leave uncommitted.

---

### Task 3: Group layout

**Files:**
- Create: `lib/group-map/groups-layout.ts`
- Test: `lib/group-map/groups-layout.test.ts`

**Interfaces:**
- Consumes: `Rect`, geometry, `NO_GROUP`.
- Produces (exact): `type LayoutGroup = { id: number; parentId: number | null; weight: number }` (`weight` is the group's task count); `type OverlapHint = { a: number; b: number; weight: number }` (tasks seen in both); `const FREE_BAND = 120` (height, in world units, kept free at the top of every parent for its own tasks); `layoutGroups(groups: LayoutGroup[], hints: OverlapHint[]): Map<number, Rect>` (also returns a rectangle for `NO_GROUP`, to the left of everything).
  - Required properties: deterministic (same input gives the same output); every rectangle has positive area; a rectangle's area grows (not shrinks) with `weight`, with a minimum size; a child is contained in its parent and does not cover the parent's `FREE_BAND`; siblings that have no hint between them never overlap; for the strongest hint of each sibling pair that is adjacent in layout order, the two rectangles overlap; unknown group ids in `hints` are ignored; zero groups gives a map with only `NO_GROUP`.
  - Suggested approach (the builder may change it): connected components of the hint graph, each laid out as a row ordered by strongest hint with neighbours overlapped by a strip, components stacked on a grid, children laid out the same way inside their parent below its free band.

- [ ] **Step 1: Write failing tests** for each required property on sample data: 5 top-level groups (two hinted pair), one parent with two children, `weight`s of 5, 50 and 500, no groups, a single group, and a hint naming a group id that does not exist.
- [ ] **Step 2: Run** `npm test -- lib/group-map/groups-layout`. Expected: FAIL.
- [ ] **Step 3: Implement** `layoutGroups`.
- [ ] **Step 4: Run** `npm test && npm run check`. Expected: PASS.
- [ ] **Step 5: Checkpoint.** Leave uncommitted.

---

### Task 4: Placing cards

**Files:**
- Create: `lib/group-map/place-tasks.ts`
- Test: `lib/group-map/place-tasks.test.ts`

**Interfaces:**
- Consumes: `placementFor`, `Rect`, geometry, `layoutGroups`.
- Produces (exact): `const CARD = { w: 160, h: 44, gap: 8 }`; `type PlaceTask = { id: number; groupIds: number[]; createdAt: string }`; `type Placed = { id: number; x: number; y: number; main: number; echoes: number[] }`; `type Overflow = { main: number; piece: Rect; count: number }`; `placeTasks(tasks: PlaceTask[], rects: ReadonlyMap<number, Rect>, parentOf: ReadonlyMap<number, number | null>): { placed: Placed[]; overflow: Overflow[] }`.
  - Rule: tasks with the same `(main, echoes, pieces)` share a region and are ordered by `createdAt` then `id`; the i-th task of a region takes the i-th slot, where slots are `CARD.w + CARD.gap` by `CARD.h + CARD.gap` cells filled row by row, piece by piece (pieces in order of `y` then `x`), counting only cells fully inside a piece. When a region runs out of slots the last slot holds an `Overflow` with the count of tasks that did not fit, and those tasks are not in `placed`.

- [ ] **Step 1: Write failing tests.** `cards are ordered by createdAt then id`; `positions are stable when tasks are appended` (place 10, then 15 with the same first 10: the first 10 `x`,`y` are equal); `no two cards in a region overlap`; `an overflowing region returns an Overflow with the right count`; `a card box never overlaps the rectangle of a group the task is not in` as a property test: for 200 seeded-random layouts (random `LayoutGroup`s with one nested pair, random hints via `layoutGroups`) and random tasks (0 to 3 direct groups, sometimes none) assert it for every placed card (use a fixed seed, no new dependency); `a card in two non-overlapping groups carries an echo for the second`.
- [ ] **Step 2: Run** `npm test -- lib/group-map/place-tasks`. Expected: FAIL.
- [ ] **Step 3: Implement** `placeTasks`.
- [ ] **Step 4: Run** `npm test && npm run check`. Expected: PASS.
- [ ] **Step 5: Checkpoint.** Leave uncommitted.

---

### Task 5: Viewport maths

**Files:**
- Create: `lib/group-map/viewport.ts`
- Test: `lib/group-map/viewport.test.ts`

**Interfaces:**
- Produces (exact): `type Viewport = { cx: number; cy: number; scale: number }` (world point at the centre of the screen, and screen pixels per world unit); `type Size = { w: number; h: number }`; `const MIN_SCALE = 0.02`, `MAX_SCALE = 2`; `type Lod = 'dot' | 'chip' | 'compact' | 'full'`; `lodFor(scale: number): Lod` (thresholds 0.15, 0.4, 0.8); `worldToScreen(v: Viewport, size: Size, p: {x:number;y:number}): {x:number;y:number}`; `screenToWorld(v, size, p)`; `pan(v: Viewport, dxScreen: number, dyScreen: number): Viewport`; `zoomAt(v: Viewport, size: Size, screenPoint: {x:number;y:number}, factor: number): Viewport` (the world point under the cursor stays under it; scale clamped to the limits); `fitRects(rects: Rect[], size: Size, padding: number): Viewport` (an empty list or a zero-size window gives `{ cx: 0, cy: 0, scale: 1 }`, never `NaN`); `visibleWorldRect(v: Viewport, size: Size): Rect`; `visibleGroupIds(v: Viewport, size: Size, rects: ReadonlyMap<number, Rect>): number[]` (ids of rectangles that intersect the visible area, `NO_GROUP` included; callers filter it out when they need real groups).

- [ ] **Step 1: Write failing tests.** `screenToWorld inverts worldToScreen`; `zoomAt keeps the point under the cursor`; `zoomAt clamps at MIN_SCALE and MAX_SCALE` (zooming far in and far out); `fitRects with an empty list is finite`; `fitRects with a zero-size window is finite`; `fitRects shows every rectangle inside the window`; `lodFor at 0.14, 0.15, 0.39, 0.4, 0.79, 0.8`; `visibleGroupIds lists only intersecting rectangles`.
- [ ] **Step 2: Run** `npm test -- lib/group-map/viewport`. Expected: FAIL.
- [ ] **Step 3: Implement** the functions.
- [ ] **Step 4: Run** `npm test && npm run check`. Expected: PASS.
- [ ] **Step 5: Checkpoint.** Leave uncommitted.

---

### Task 6: Hints and loading rules (pure)

**Files:**
- Create: `lib/group-map/hints.ts`, `lib/group-map/loader.ts`
- Test: `lib/group-map/hints.test.ts`, `lib/group-map/loader.test.ts`

**Interfaces:**
- Consumes: `OverlapHint`, `Lod`, `Task`, `TaskQuery`, `OPEN_STATUSES`.
- Produces (exact):
  - `lib/group-map/hints.ts`: `hintsFromTasks(tasks: { groupIds: number[] }[]): OverlapHint[]` (one hint per unordered pair of direct group ids that share tasks, `weight` the number of tasks, `a < b`, sorted by `a` then `b`).
  - `lib/group-map/loader.ts`: `const GROUP_PAGE = 100`, `SAMPLE_SIZE = 300`, `EVICT_ABOVE = 1500`; `type Cursor = { loaded: number; total: number | null; loading: boolean }`; `groupPageQuery(groupId: number, base: TaskQuery, offset: number): TaskQuery | null` (`combineQueries({ status: [...OPEN_STATUSES], groupId: [groupId], topLevel: true, sort: 'CreatedAt', order: 'Asc', limit: GROUP_PAGE, offset }, base)`, where `base` is `toTaskQuery(filter)`; `null` means the filter excludes everything, so no request. If the filter also names groups, both must apply: check that `combineQueries` keeps the filter's `groupId` entries alongside this one, and extend it with a test if it does not); `sampleQuery(base: TaskQuery, offset: number): TaskQuery | null` (the same combination with `sort: 'CreatedAt'`, `order: 'Desc'`, `limit: 100`); `nextLoads(visible: number[], cursors: ReadonlyMap<number, Cursor>, lod: Lod, maxConcurrent: number): number[]` (group ids to start loading now: only when `lod !== 'dot'`, skipping groups that are loading or complete (`total !== null && loaded >= total`), never more than `maxConcurrent` minus the number already loading); `applyPage(c: Cursor, page: { items: unknown[]; total: number }): Cursor` (`loaded += items.length`, `total` set, `loading` false; an empty page marks the cursor complete by setting `total = loaded`).

- [ ] **Step 1: Write failing tests.** `hintsFromTasks counts pairs and sorts`; `a task in three groups gives three pairs`; `a task in one group gives none`; `groupPageQuery keeps the base filter and adds the paging fields`; `nextLoads skips dot level, loading and complete groups and respects maxConcurrent`; `applyPage with an empty page completes the cursor even when total is larger`.
- [ ] **Step 2: Run** `npm test -- lib/group-map/hints lib/group-map/loader`. Expected: FAIL.
- [ ] **Step 3: Implement** both files.
- [ ] **Step 4: Run** `npm test && npm run check`. Expected: PASS.
- [ ] **Step 5: Checkpoint.** Leave uncommitted.

---

### Task 7: Map state (layout, tasks, stats)

**Files:**
- Create: `state/map.svelte.ts`
- Test: `state/map.test.ts`

**Interfaces:**
- Consumes: layout/placement/loader/hints/viewport libs; `listTasks`, `countTasks`; `data`, `filter`, `handleApiError`; `localDate`, `weekRange`.
- Produces (exact): `const map = $state({ rects: new Map<number, Rect>(), placed: [] as Placed[], overflow: [] as Overflow[], tasks: new Map<number, Task>(), stats: new Map<number, GroupStats>(), loadingSample: false, error: '' })`; `type GroupStats = { open: number; overdue: number; dueThisWeek: number; waiting: number }`; `initMap(client?): Promise<void>` (loads the sample pages, builds hints, runs `layoutGroups` from `data.groups` with `weight = taskCount`, fills `map.rects`); `ensureLoaded(visible: number[], lod: Lod, client?): Promise<void>` (starts `nextLoads` pages, adds tasks to `map.tasks`, re-runs `placeTasks`); `ensureStats(visible: number[], client?): Promise<void>` (4 at a time, cached, only for groups not yet in `map.stats`); `evictFar(visibleWorld: Rect): void` (only when `map.tasks.size > EVICT_ABOVE`: drops tasks placed outside the visible rectangle inflated to 3 times its size and resets the cursors of the groups that lost tasks); `reset(): void` (on filter change or `data.revision` change: clears tasks, cursors, stats, keeps `rects`).

- [ ] **Step 1: Write failing tests** with a fake client (`createApi` and a stub `fetch` answering by URL): `initMap builds rectangles from groups and sample hints`; `ensureLoaded loads each visible group once and places the tasks`; `ensureLoaded does nothing at the dot level`; `ensureStats caches and does at most 4 requests at a time`; `a 401 while loading flags login via handleApiError and sets no error`; `evictFar does nothing under 1500 tasks`; `reset keeps the layout and clears tasks`.
- [ ] **Step 2: Run** `npm test -- state/map`. Expected: FAIL.
- [ ] **Step 3: Implement** `state/map.svelte.ts`. Placement is recomputed with `placeTasks` from `map.tasks` after each page (cheap: pure and linear).
- [ ] **Step 4: Run** `npm test && npm run check`. Expected: PASS.
- [ ] **Step 5: Checkpoint.** Leave uncommitted.

---

### Task 8: Map view (rendering, pan, zoom, key, minimap)

**Files:**
- Modify: `views/group-map/GroupMap.svelte`
- Create: `views/group-map/GroupKey.svelte`, `views/group-map/Minimap.svelte`, `views/group-map/GroupRect.svelte`

**Interfaces:**
- Consumes: `map`, `initMap`, `ensureLoaded`, `ensureStats`, `evictFar`, `reset`; viewport maths; `ui.keyOpen`; `data`; `groupColor`, `groupTokens`; `TaskCard`, `GroupMark`; `filter`, `session`.
- Produces: `GroupRect` props `{ group: Group | null; rect: Rect; stats?: GroupStats; lod: Lod }` (tinted fill and outline from `groupTokens`, name and open count, badges for overdue (with "!"), due this week, waiting, active milestone with days left from `data.milestones`); `GroupKey` (every group with colour and monogram; hover sets `ui.highlightGroupId` (highlights its rectangle, and dims the other cards in every view); click flies the camera to its rectangle); `Minimap` props `{ rects: ReadonlyMap<number, Rect>; viewport: Viewport; size: Size; onjump: (world: {x:number;y:number}) => void }`.

- [ ] **Step 1: Implement `GroupMap.svelte`**: a container filling the area under the top bar; an inner div with `transform: translate(...) scale(...)` from the viewport; one `GroupRect` per rectangle; overlap areas (pairwise `intersect` of group rectangles) drawn hatched; only cards inside `visibleWorldRect` rendered, styled by `lodFor(scale)` (`dot`: 4 px status-coloured dot; `chip`, `compact`, `full` via `TaskCard size`); overflow slots as "+N more"; a card with `echoes` shows a small `GroupMark` for each echo group. It starts in `fitRects` of all rectangles, calls `initMap()` on mount, and on each viewport change (throttled to one animation frame) calls `ensureLoaded`, `ensureStats`, `evictFar`. A change of `filter` or `data.revision` calls `reset()` then reloads.
- [ ] **Step 2: Pointer handling.** Drag on empty space pans (`pan`), the wheel zooms about the cursor (`zoomAt`, listener not passive), two-pointer pinch zooms and pans. Keyboard when the map has focus: arrows pan, `+` and `-` zoom, `0` fits everything.
- [ ] **Step 3: Implement `GroupKey` and `Minimap`** and place them (key bottom-left, hidden when `ui.keyOpen` is false; minimap bottom-right). Add a "Re-tidy" button in the corner (wired in Task 11).
- [ ] **Step 4: Verify.** Run `npm test && npm run check && npm run build`. Run the app with several groups and tasks: the map opens fitted; zoom in and cards appear and load; panning to another group loads its tasks; the network panel shows only requests for the groups on screen; zero groups and one group render without errors.
- [ ] **Step 5: Checkpoint.** Leave uncommitted.

---

### Task 9: Selecting and adding to groups (rules and state)

**Files:**
- Create: `lib/group-map/hit.ts`, `lib/group-map/drop.ts`, `state/undo.svelte.ts`
- Test: `lib/group-map/hit.test.ts`, `lib/group-map/drop.test.ts`, `state/undo.test.ts`

**Interfaces:**
- Consumes: `Placed`, `Rect`, `Task`, `setTaskGroups`, `ChangedElsewhereError`, `ApiError`, `UnauthorizedError`.
- Produces (exact):
  - `lib/group-map/hit.ts`: `cardsInRect(placed: Placed[], r: Rect): number[]` (ids of cards whose box intersects `r`); `groupsAt(p: {x:number;y:number}, rects: ReadonlyMap<number, Rect>, parentOf: ReadonlyMap<number, number | null>, topmostOnly?: boolean): number[]` (groups whose rectangle contains `p`, excluding `NO_GROUP`; an ancestor is dropped when a descendant of it is also hit; with `topmostOnly` only the smallest-area one).
  - `lib/group-map/drop.ts`: `const BULK_CAP = 200`, `MAX_GROUPS = 20`; `addGroupIds(current: number[], add: number[]): number[] | 'unchanged' | 'too-many'`; `removeGroupIds(current: number[], remove: number): number[]`; `type DropResult = { saved: Task[]; unchanged: number[]; changedElsewhere: number[]; tooMany: number[]; failed: number[]; capped: number }`; `applyAddGroups(tasks: Task[], add: number[], client?: typeof api): Promise<DropResult>` (at most `BULK_CAP` tasks, the rest counted in `capped`; sends nothing for `unchanged` or `too-many`; 4 requests at a time; `ChangedElsewhereError` goes to `changedElsewhere`, other `ApiError` to `failed`, `UnauthorizedError` is rethrown); `summarize(r: DropResult, groupNames: string[]): string` (plain sentence such as "Added home to 3 tasks. 2 changed elsewhere and were skipped.").
  - `state/undo.svelte.ts`: `const undo = $state({ entries: [] as UndoEntry[] })` with `type UndoEntry = { label: string; changes: { id: number; previousGroupIds: number[]; version: string }[] }`; `recordChange(label: string, before: Task[], saved: Task[]): void` (keeps the last 20; `version` is the saved task's new version); `undoLast(client?): Promise<DropResult>` (sends `previousGroupIds` with the new `version`; stale ones are reported in `changedElsewhere`; pops the entry).

- [ ] **Step 1: Write failing tests.** `cardsInRect` (inside, touching, outside); `groupsAt` returns the overlap's groups, drops an ancestor when its child is hit, returns only the smallest with `topmostOnly`, excludes `NO_GROUP`, and returns `[]` outside every rectangle. `addGroupIds` returns `'unchanged'` when all are present, appends otherwise without duplicates, `'too-many'` past 20. `applyAddGroups` with a stub client: skips unchanged tasks (no request), sends the full new list with `If-Match`, reports a 412 as `changedElsewhere` while saving the rest, refuses a task already in 20 groups, caps at 200 and reports `capped`, rethrows on 401. `summarize` wording for success and for mixed results. `undo`: `recordChange` then `undoLast` sends the earlier list with the new version, and a stale task is skipped and reported.
- [ ] **Step 2: Run** `npm test -- lib/group-map/hit lib/group-map/drop state/undo`. Expected: FAIL.
- [ ] **Step 3: Implement** the three files.
- [ ] **Step 4: Run** `npm test && npm run check`. Expected: PASS.
- [ ] **Step 5: Checkpoint.** Leave uncommitted.

---

### Task 10: Selecting and dragging in the view

**Files:**
- Modify: `views/group-map/GroupMap.svelte`, `views/group-map/GroupKey.svelte`
- Create: `views/group-map/DropChip.svelte`, `views/group-map/Toast.svelte`

**Interfaces:**
- Consumes: `hit`, `drop`, `undo`, `selection` state, `map`, `data`, `handleApiError`, `bump`, `GroupMark`.
- Produces: `DropChip` props `{ kept: Group[]; added: Group[]; count: number; note?: string }` (muted outlined chips for the groups kept, solid chips marked "+" for those added, text "Adds <group> to N tasks, keeps the rest", plus `note` such as "coding and home don't overlap; the card will show in home with a coding echo"); `Toast` props `{ message: string; onundo?: () => void }` (8 seconds, Undo button, `role="status"`).

- [ ] **Step 0: Make `TaskCard` usable on the map.** Today the card is one `<button>` with only `onselect`, and a button cannot contain the per-mark remove buttons the map needs. Change `components/TaskCard.svelte` to a focusable container (`role="button"`, `tabindex="0"`, `aria-pressed`) with its own key handling (Enter calls a new optional `onopen`, Space calls `onselect`) and an optional `onremovegroup?: (groupId: number) => void` that renders an "x" beside the group mark, outside the clickable area. Keep the `task`, `groups`, `size`, `selected` and `onselect` props as they are, and check the Board and Dashboard still select by click and keyboard.
- [ ] **Step 1: Selection.** Click a card: `select`; Ctrl/Shift-click: `toggle`; Shift-drag on empty space: a selection rectangle then `selectMany(cardsInRect(...))`; double-click a group rectangle: select its loaded cards and show "143 of 1,204 loaded" (`map.stats`/group `taskCount`); click empty space clears. The selection is the shared `selected` set (cards picked on the Board stay selected here).
- [ ] **Step 2: Dragging.** Pointer-drag from a selected card lifts a stack with a count badge; the originals stay dimmed; the group under the pointer (`groupsAt`, Alt for `topmostOnly`) gets a dashed outline and tint and its landing slots outlined; `DropChip` follows the pointer; edge auto-pan runs while dragging; the key entries are drop targets too. Dropping calls `applyAddGroups` for the selected loaded tasks, then `recordChange`, `bump()` and a `Toast` with Undo ("Added home to 5 tasks. Undo"; `undoLast` on click or Ctrl+Z); a 401 goes through `handleApiError`. Dropping on a group a task is already in sends nothing for it.
- [ ] **Step 3: Verify.** Run `npm test && npm run check && npm run build`. Run the app: drag one card onto a second group (the card moves into the overlap; the network panel shows one `PUT /api/Tasks/{id}/groups` with the old groups plus the new); Undo restores it; select several and drop; drop on a group they already have (no request).
- [ ] **Step 4: Checkpoint.** Leave uncommitted.

---

### Task 11: Removing, keyboard, search, cached layout

**Files:**
- Create: `lib/group-map/layout-cache.ts`, `popovers/AddToGroupPopover.svelte`
- Test: `lib/group-map/layout-cache.test.ts`
- Modify: `views/group-map/GroupMap.svelte`, `state/map.svelte.ts`, `shell/PopoverHost.svelte`, `lib/group-map/drop.ts` (no change expected)

**Interfaces:**
- Consumes: `Rect`, `Group`, `removeGroupIds`, `applyAddGroups`, `listTasks`.
- Produces (exact): `lib/group-map/layout-cache.ts`: `structureKey(groups: { id: number; parentId: number | null; archived?: boolean }[]): string` (stable for the same set of non-archived ids and parents, whatever the order); `loadLayout(key: string, storage?: Storage): Map<number, Rect> | null` (null when absent, for another key, unparsable, or when storage is missing or throws); `saveLayout(key: string, rects: ReadonlyMap<number, Rect>, storage?: Storage): void` (swallows storage errors). `AddToGroupPopover`: type a group name, Enter adds that group to the current selection (via `applyAddGroups`, with the same toast and undo).

- [ ] **Step 1: Write failing tests** for the cache: `structureKey ignores order and archived groups and changes when a group is added`; `loadLayout returns the saved layout for the same key`; `loadLayout returns null for a different key`; `loadLayout returns null when storage throws on getItem`; `loadLayout returns null for garbage JSON`; `saveLayout does not throw when storage throws`.
- [ ] **Step 2: Run** `npm test -- lib/group-map/layout-cache`. Expected: FAIL.
- [ ] **Step 3: Implement** `layout-cache.ts`, then use it in `initMap`: reuse the cached layout when the structure key matches, otherwise run `layoutGroups` and save. The "Re-tidy" button recomputes from the current hints and saves.
- [ ] **Step 4: Remove from a group.** An `x` on each group mark of a card and a right-click "Remove from <group>" call `removeGroupIds` then `setTaskGroups` with the task's `version`, `recordChange` and a Toast with Undo.
- [ ] **Step 5: Keyboard and search.** `G` opens `AddToGroupPopover` for the selection; `F` fits the selection (`fitRects` of its cards' boxes); Tab moves between cards in reading order inside a rectangle, Enter opens, Space selects; Ctrl+K search (already in the top bar) shows matching tasks from `listTasks({ search, limit: 10 })` and choosing one flies the camera to its card, loading that group's pages from the start until it is found (stop after 20 pages and say "Could not find it on the map").
- [ ] **Step 6: Run** `npm test && npm run check && npm run build`. Expected: PASS. Then run the app: reload keeps the layout; with `localStorage` blocked in the browser settings the map still opens; `G`, `F`, `0` and Ctrl+K work.
- [ ] **Step 7: Checkpoint.** Leave uncommitted.

---

### Task 12: Final check and notes

- [ ] **Step 1:** Run `npm test && npm run check && npm run build` in `TaskTracker.Web`. Expected: all pass.
- [ ] **Step 2:** Run `graphify update .` from the repo root.
- [ ] **Step 3:** Re-read the Review Focus list and tick each line against its named test; report any line without a passing test.
- [ ] **Step 4:** Update `TaskTracker.Web/README.md`'s folder guide for `lib/group-map/` and `views/group-map/` (one line each).
- [ ] **Step 5:** Update the design folder note `Web\Versions\V0.0.2\README.md`: tick the Group map scope items. Do not edit other version folders.
- [ ] **Step 6: Checkpoint.** Leave everything uncommitted and tell the owner what to review.
