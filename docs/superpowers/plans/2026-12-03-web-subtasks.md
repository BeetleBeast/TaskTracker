# Web subtasks Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** See, add, tick off and open a task's subtasks in the web app, and show "2 of 5" on cards.

**Architecture:** Rules in `lib/`, loading and writing in a new `state/subtasks.svelte.ts`, one new component inside the task popover. Ticking goes through the existing `moveTasks`, so Undo and refusal reasons come for free. The list reloads when `data.revision` changes.

**Tech Stack:** Svelte 5 runes, TypeScript, vitest, openapi-fetch.

**Spec:** `docs/superpowers/specs/2026-12-03-web-subtasks-design.md`

## Global Constraints

- Paths are under `TaskTracker.Web/src/`. Tests: `npm test` and `npm run check` in `TaskTracker.Web`.
- No API changes.
- No commits: the owner's standing rule is to leave work uncommitted on `feat/web-app-shell`.
- Cards must not get bigger; the map placement code is not touched.
- The list is the direct subtasks, `sort=Rank`, `limit=500`. Cancelled ones are struck through, not tickable, not counted.

## Review Focus

- Enter in the "Add a subtask" box (it sits inside the parent's form) must add the subtask, not save and close the parent. (Task 4, live check)
- A refused tick leaves the box as it was and says why. (Task 3 test, Task 4 live check)
- Undo in the message must not close the open parent. (Task 4 live check)
- Opening another task while a list loads must not show the first task's subtasks. (Task 3 test)
- A failed add keeps the typed title. (Task 3 test)

---

### Task 1: Counting

**Files:** Create `lib/subtasks.ts`, `lib/subtasks.test.ts`. Modify `api/tasks.ts` (add `parentId?: number` to `TaskQuery`).

**Produces:** `tally(items: Pick<Task,'status'>[]): { done: number; total: number }`, `progressLabel(done: number, total: number): string` (`''` when total is 0).

- [x] Test: `tally` of `Done, ToDo, Cancelled, InProgress` is `{ done: 1, total: 3 }`; `progressLabel(2, 5)` is `'2 of 5'`; `progressLabel(0, 0)` is `''`.
- [x] Run, see it fail; implement; run, see it pass.

### Task 2: "2 of 5" on cards

**Files:** Modify `components/TaskCard.svelte`, `components/TaskCard.test.ts`.

**Consumes:** `progressLabel`; `task.subtaskCount`, `task.subtasksDone`.

- [x] Test: a task with `subtaskCount: 5, subtasksDone: 2` renders `2 of 5` and `subtasks done` at sizes `compact` and `full`, not at `chip`; with `subtaskCount: 0` neither appears.
- [x] Run, see it fail; add the span to the meta row after the date (`title="2 of 5 subtasks done"`, "subtasks done" as `sr-only`); run, see it pass.

### Task 3: Loading and writing

**Files:** Create `state/subtasks.svelte.ts`, `state/subtasks.test.ts`.

**Consumes:** `listTasks`, `getTask`, `createTask`, `moveTasks`, `bump`, `handleApiError`, `reasonOf`.

**Produces:**
- `subtasks: { of: number | null; items: Task[]; total: number; parent: Task | null; loadFailed: boolean; adding: boolean; addProblem: string }`
- `newTitles: Record<number, string>` (typed, unsent titles by parent id)
- `loadSubtasks(task: Pick<Task,'id'|'parentId'>, client?)`: clears when the id differs from `of`, keeps items when it is the same, ignores late answers; loads the task's own parent too when it has one.
- `addSubtask(parentId: number, client?)`: trims, ignores blank and double sends; POST `{ title, parentId }`; on success clears the typed title and bumps; on failure keeps it and sets `addProblem` to `['Could not add the subtask.', reasonOf(e)]`.
- `setSubtaskDone(sub: Task, done: boolean, client?)`: `moveTasks([sub], done ? 'Done' : 'ToDo')`, then bump if the move did not.

- [x] Tests (stubbed fetch, as in `task-popover.test.ts`):
  - loads with `parentId=1&sort=Rank&limit=500` and keeps `total`
  - loads `parent` for a subtask
  - a slow answer for task 1 does not replace task 2's list
  - `addSubtask` sends `{ title: 'Order food', parentId: 1 }`, clears the title, raises `data.revision`
  - a blank title sends nothing
  - a refused add keeps the title and shows the reason
  - ticking posts `/complete` with `If-Match`, unticking posts `/reopen`
  - a refused tick (409) raises `data.revision` and `statusNotice.message` contains the API's detail
- [x] Run, see them fail; implement; run, see them pass.

### Task 4: The popover

**Files:** Create `popovers/Subtasks.svelte`, `popovers/Subtasks.test.ts`. Modify `popovers/TaskPopover.svelte`, `popovers/Popover.svelte`, `components/Toast.svelte`.

**Consumes:** Task 3. Props of `Subtasks.svelte`: `{ task: Task; onshow: (id: number) => void }`.

- [x] Tests (server render): heading "Subtasks · 1 of 2" for Done, ToDo and Cancelled items; two checkboxes, the Done one checked; the Cancelled title in `<s>`; the add box present; a Done parent has `disabled` checkboxes and no add box; a Done parent with no subtasks renders no section.
- [x] Run, see them fail; implement the component; run, see them pass.
  - Checkbox: `onclick` calls `preventDefault()` then `setSubtaskDone`, so it only ever shows what the server holds.
  - Add box: `maxlength="200"`, `placeholder="Add a subtask…"`; `keydown` Enter (not composing) calls `preventDefault()` and `addSubtask`; the Add button is `type="button"`.
  - Over 500: say "Showing the first 500."
- [x] `TaskPopover.svelte`: `$effect` on `data.revision` and the open task's id calls `loadSubtasks` (untracked); `<Subtasks>` after the fieldset; "← Parent: <title>" button at the top for a subtask; `onshow` runs `openTask(id, popover.opener)` and then focuses the dialog.
- [x] `Toast.svelte` root gets `data-keeps-popover`; `Popover.svelte` ignores clicks inside such an element.
- [x] `npm test`, `npm run check`.
- [x] Live check in a browser against the real API on a temporary database: add by Enter, tick, untick, Undo, refused tick (a subtask with an open subtask), open a subtask and go back with the parent's typing intact, card counts on Dashboard, Board and Group map.

### Task 5: Records

- [x] Obsidian: `Web\Versions\V0.0.4\README.md` (needs API V0.3.0), link it and tick the Subtasks TODO in `Web\README.md`.
- [x] `graphify update .`
