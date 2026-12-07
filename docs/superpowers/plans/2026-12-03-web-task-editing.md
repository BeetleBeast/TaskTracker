# Web: open, edit and move tasks. Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Open a task in a popover, edit it, move it between statuses (buttons and Board drag), finish it with undo, and show a task's content on its card.

**Architecture:** All rules (card content, tall-card placement, status moves, form-to-patch) are pure TypeScript in `src/lib/`, tested first. Two new state modules own the open task and status changes. Views only wire them up. No API changes.

**Tech Stack:** Svelte 5 runes, TypeScript, vitest (node), `openapi-fetch`. **No new dependencies.**

**Spec:** `docs/superpowers/specs/2026-12-03-web-task-editing-design.md`. The API's status table is in `README.md`, section "Status moves"; "Changing part of a task" describes `PATCH`.

## Global Constraints

- Work in `TaskTracker.Web/`; paths are relative to `TaskTracker.Web/src/` unless they start with `TaskTracker.Web/`. No changes to `TaskTracker.Api/`.
- Svelte 5 runes only; no new dependencies; `lib/` imports nothing from `svelte` or `state/`; tests colocated as `*.test.ts`.
- `npm test`, `npm run check` and `npm run build` pass at the end of every task.
- Leave changes uncommitted for the owner (standing rule). Branch: stay on `feat/web-app-shell` unless the owner names another. Run `graphify update .` after the last task.
- Exact values from the spec: at most **3 extra lines** on a card (description 3 lines, or 2 when there is an info line, then the info line); content counts when there is a description, tags, links, or `waitingOn`; card sizes on the map are 160 x 44 and 160 x 96; click or Enter opens, Ctrl/Cmd/Shift-click or Space selects; `PATCH` sends only changed fields with `If-Match`; a Done task is read-only except groups and milestone; a repeating task that is completed is not undoable.
- Writes: every request carries the task's `version`; at most 4 at once and 200 tasks per action.
- My calls (not discussed): only the last status change can be undone, through its message's Undo button (Ctrl+Z stays the map's group undo); an edited due date is sent as `YYYY-MM-DDT23:59:00`, an untouched one is not sent; the sample share of content tasks scales group sizes (the API cannot count them).

## Review Focus

- Saving a task that changed elsewhere must keep what the user typed and must not overwrite fields they never touched. [Tasks 5, 7]
- A due date with a time of day must not move when the user saves without touching it. [Task 5]
- Completing a repeating task must not claim it is done or offer an undo. [Task 6]
- A very long word, many tags or a long `waitingOn` must not widen a card or exceed 3 extra lines. [Tasks 1, 8]
- A task with content in a region only one card high must still be shown (as a normal card), not hidden. [Task 2]

---

### Task 1: Card content

**Files:** Create `lib/card-content.ts`, `lib/card-content.test.ts`.

**Interfaces:**
- Produces: `const EXTRA_LINES = 3`; `type CardContent = { description: string; descriptionLines: 2 | 3; info: string }` (`''` when absent); `cardContent(task: Pick<Task,'description'|'tags'|'links'|'waitingOn'>): CardContent | null`.

- [ ] **Step 1: Failing tests.** Title only, blank description and empty lists give `null`. A description alone gives `{ description, descriptionLines: 3, info: '' }`. With `tags:['a','b']`, two links and `waitingOn:'Sam'`, `info` is `'#a #b · 2 links · Waiting on Sam'` and `descriptionLines` is 2. One link says `'1 link'`. Description whitespace and newlines collapse to single spaces. Missing fields (`undefined`) count as absent.
- [ ] **Step 2:** `npm test -- card-content`: FAIL. **Step 3:** implement. **Step 4:** PASS, `npm run check`.

### Task 2: Tall cards on the map

**Files:** Modify `lib/group-map/place-tasks.ts` (+test), `draw.ts`, `hit.ts`, `keys.ts`, `drag.ts` (landing slots), `layout-cache.ts` (+test), `weights.ts` (+test), `state/map.svelte.ts` (+test).

**Interfaces:**
- Consumes: `cardContent`.
- Produces: `placeTasks(tasks, rects, parentOf, previous?, rowsOf: (t: PlaceTask) => 1 | 2 = () => 1)`; `Placed` gains `rows: 1 | 2` (as drawn) and `wants: 1 | 2` (as asked); `cardBox(p: Pick<Placed,'x'|'y'|'rows'>): Rect` (width `CARD.w`, height `rows * (CARD.h + CARD.gap) - CARD.gap`).

- [ ] **Step 1: Failing tests** in `place-tasks.test.ts`: a task wanting 2 rows gets a 96-high box and the next card does not overlap it; **in a region one card high it is placed with `rows: 1, wants: 2`**; a normal card fills a single free cell that a tall card passed over; a kept card stays when older tasks arrive; a task whose `wants` changes is placed afresh while others do not move; the existing random property test runs with random `rowsOf` and still finds no card box in a non-member rectangle, no overlaps, and every task placed or counted once.
- [ ] **Step 2:** FAIL. **Step 3:** implement: a tall card takes a free cell whose cell directly below (same x, y + 52) is also a free slot of the region; separate search cursors for 1 and 2 rows; fall back to 1 row; keep a previous card only when region and `wants` match and its cells are free.
- [ ] **Step 4:** Replace every `{ x, y, w: CARD.w, h: CARD.h }` (draw, hit, keys, `map.svelte.ts` eviction) with `cardBox`, and card-centre sums with the box centre. `map.svelte.ts` and `drag.ts` pass `rowsOf = (t) => (cardContent(t as Task) ? 2 : 1)`.
- [ ] **Step 5: Group sizes.** Failing test: with half the sample having content, a group's weight is 1.5 times its count. Implement in the weighting step and bump the layout cache's version so saved layouts are recomputed once (test: an old-version entry is ignored).
- [ ] **Step 6:** `npm test && npm run check && npm run build`: PASS.

### Task 3: API calls

**Files:** Modify `api/tasks.ts`, `api/types.ts` (+`api/tasks.test.ts`).

**Interfaces:**
- Produces: `type TaskPatch = components['schemas']['TaskPatchRequest']`; `getTask(id, client?)`; `patchTask(task: Pick<Task,'id'|'version'>, patch: TaskPatch, client?)`; `completeTask(task, client?)`; `reopenTask(task, client?)`; `setTaskMilestone(task, milestoneId: number | null, client?)`. All return `Promise<Task>`; all writes send `If-Match`.

- [ ] **Step 1: Failing tests:** method, path, `If-Match` and body of each (`PATCH /api/Tasks/5` body `{"priority":null}` keeps the explicit null). **Step 2:** FAIL. **Step 3:** implement with `unwrap`. **Step 4:** PASS, `npm run check`.

### Task 4: Status moves (pure)

**Files:** Create `lib/status-moves.ts` (+test).

**Interfaces:** Produces `canMove(from: Status, to: Status): boolean`; `type MoveButton = { label: 'Start'|'Waiting'|'Review'|'Complete'|'Reopen'|'Cancel'; to: Status }`; `buttonsFor(status: Status): MoveButton[]`.

- [ ] **Step 1: Failing test:** a full 7 x 7 table. Open to Backlog or ToDo: yes (not to itself). Open to InProgress, Waiting, Cancelled, Done: yes (not to itself). InReview: from ToDo, InProgress, Waiting only (**not Backlog**). Done and Cancelled: only to ToDo. `buttonsFor` returns, in the order Start, Waiting, Review, Complete, Cancel, those allowed; Done and Cancelled give only Reopen.
- [ ] **Step 2:** FAIL. **Step 3:** implement. **Step 4:** PASS.

### Task 5: Form and patch (pure)

**Files:** Create `lib/task-edit.ts` (+test).

**Interfaces:**
- Produces: `type TaskForm = { title: string; description: string; status: Status; dueDate: string; priority: string; tags: string; groupIds: number[]; milestoneId: number | null; waitingOn: string; followUpDate: string }`; `formOf(task: Task): TaskForm`; `validateEdit(form): string[]` (same limits as `lib/forms`); `patchOf(task, form): TaskPatch` (only changed fields); `rebase(base: Task, form: TaskForm, latest: Task): TaskForm` (fields the user changed from `base` keep the typed value, all others take `latest`'s).

- [ ] **Step 1: Failing tests:** `patchOf(task, formOf(task))` is `{}`, also for `dueDate: '2026-12-04T09:30:00'` and for tags or groups in another order; changing the date sends `...T23:59:00`; clearing date, priority, description or milestone sends `null`; leaving Waiting sends `status` and no wait fields; entering Waiting sends `status`, `waitingOn`, `followUpDate`; title is trimmed. `rebase`: typed title survives while an untouched priority takes the new value, and `patchOf(latest, rebased)` contains only the title.
- [ ] **Step 2:** FAIL. **Step 3:** implement. **Step 4:** PASS.

### Task 6: Status changes with undo

**Files:** Create `state/status-changes.svelte.ts` (+test). Move `views/group-map/Toast.svelte` to `components/Toast.svelte`.

**Interfaces:**
- Consumes: Task 3, `canMove`, `updateTasks`, `bump`, `handleApiError`.
- Produces: `const statusNotice = $state({ message: '', undoable: false, busy: false })`; `moveTasks(tasks: Task[], to: Status, wait?: { waitingOn: string; followUpDate: string }, client?): Promise<void>`; `undoMove(client?): Promise<void>`; `waiting = $state<{ tasks: Task[] }>` plus `askWait(tasks, opener)`.

- [ ] **Step 1: Failing tests:** a move sends `PATCH` with the version and skips tasks `canMove` refuses (said in the message); `Done` uses complete; undo of a completion reopens and then patches back the earlier status (with its wait fields), using the new versions; **a completion that returns a status other than Done says "Next due <date>" and is not undoable**; 409 shows the API's `detail` (a blocked task); 412 is reported as changed elsewhere and the others still save; a second action while busy is ignored; at most 4 requests at once, 200 tasks; a 401 goes to `handleApiError` and keeps what saved undoable.
- [ ] **Step 2:** FAIL. **Step 3:** implement. **Step 4:** PASS, check, build.

### Task 7: The open task

**Files:** Create `state/task-popover.svelte.ts` (+test). Modify `state/popover.svelte.ts` (kinds `'edit' | 'waiting'`).

**Interfaces:**
- Produces: `const editor = $state({ task: null as Task | null, form: null as TaskForm | null, loading: false, saving: false, problems: [] as string[], changedElsewhere: false })`; `openTask(id: number, opener: HTMLElement | null, client?): Promise<void>`; `saveTask(client?): Promise<void>`; `closeTask(): void`.

- [ ] **Step 1: Failing tests:** opening fetches the task fresh and fills the form; a slower answer for an earlier task is ignored; closing with unsaved changes keeps a draft that reopening restores (rebased on the fresh task); saving with no changes sends nothing and closes; a save sends only the changed fields, closes and bumps; **a 412 refetches, keeps the typed values (via `rebase`), sets `changedElsewhere` and stays open**; a 409 with `detail` shows it; a 401 keeps the draft; a Done task saves groups through `setTaskGroups` and milestone through `setTaskMilestone`, never `PATCH`; no double save.
- [ ] **Step 2:** FAIL. **Step 3:** implement. **Step 4:** PASS, check.

### Task 8: Cards

**Files:** Modify `components/TaskCard.svelte` (+test), `lib/card.ts` (+test), `views/dashboard/Dashboard.svelte`, `views/board/BoardColumn.svelte`, `views/group-map/GroupMap.svelte`, `App.svelte`.

**Interfaces:** Produces: `cardClickAction(event, can: { open: boolean; select: boolean }): 'open' | 'select' | null`; `TaskCard` gains `oncomplete?: () => void`.

- [ ] **Step 1: Failing tests:** `cardClickAction` opens on a plain click, selects with Ctrl, Cmd or Shift, selects when there is nothing to open. SSR markup test: a card with content renders the description and info lines; a title-only card renders neither; a compact card renders a group mark.
- [ ] **Step 2:** FAIL. **Step 3:** implement. Content shows at sizes `compact` and `full`, with `-webkit-line-clamp` of `descriptionLines` and the info line on one line with an ellipsis; `overflow-wrap: anywhere`; `compact` also shows `GroupMark`; a complete button appears like the remove buttons (hover, focus, selected) and ignores a second click.
- [ ] **Step 4:** Pass `onopen={() => openTask(task.id, element)}` and `oncomplete` in all three views. On the map, size each slot from `cardBox`; content only at full zoom. `App.svelte` shows the status notice in a `Toast`.
- [ ] **Step 5:** `npm test && npm run check && npm run build`: PASS.

### Task 9: The popovers

**Files:** Create `popovers/TaskPopover.svelte`, `popovers/WaitingPopover.svelte`. Modify `shell/PopoverHost.svelte`.

- [ ] **Step 1:** `TaskPopover`: the fields of `TaskForm` (status options limited by `canMove`, without Done), read-only created and completed dates plus, as plain text, what is not editable yet (links, reminders, assignee, progress, "blocked by"), Save and Cancel, the `buttonsFor` buttons (Waiting opens `WaitingPopover`; moving with unsaved edits saves them first), problems in `role="alert"`, "This task changed elsewhere. Check and save again." when `changedElsewhere`. A Done task: everything read-only except groups and milestone, with Reopen. Reuse `GroupChecks` and `FormProblems`.
- [ ] **Step 2:** `WaitingPopover`: "Waiting on" and "Chase up on" (both optional), Confirm calls `moveTasks(waiting.tasks, 'Waiting', ...)`.
- [ ] **Step 3:** `npm test && npm run check && npm run build`: PASS.

### Task 10: Board drag

**Files:** Modify `views/board/Board.svelte`, `BoardColumn.svelte`. Create `lib/board-drag.ts` (+test).

**Interfaces:** Produces: `draggedTasks(id: number, selected: ReadonlySet<number>, loaded: Task[]): Task[]` (the selection if it holds the card, else the card); `dropTarget(tasks: Task[], to: Status): { allowed: number; refused: number }`.

- [ ] **Step 1: Failing tests** for both. **Step 2:** FAIL. **Step 3:** implement.
- [ ] **Step 4:** Native drag and drop: columns highlight when `allowed > 0` and not otherwise; a "Done" drop area shows only during a drag; dropping on Waiting calls `askWait`; Escape or dropping elsewhere does nothing.
- [ ] **Step 5:** `npm test && npm run check && npm run build`: PASS.

### Task 11: End to end, notes, review

- [ ] **Step 1:** Against the real API on a temporary database built from `TaskTracker.Api/Data/schema.sql`, on a port other than 5167 (the owner's own API may be running), drive headless Chrome: open a card, edit and save, start, wait, complete and undo, drag a card between columns, complete a repeating task, edit a task changed behind the popover's back, open a task from the map. Check the stored values after each, and no console errors beyond the expected 404 of `/api/account/manage/info`. Drop the database.
- [ ] **Step 2:** `graphify update .`; folder guide in `TaskTracker.Web/README.md`; tick the scope in the design folder's `Web\Versions\V0.0.3\README.md`.
- [ ] **Step 3:** One fresh reviewer over the whole change, with the Review Focus list; fix what it finds.
