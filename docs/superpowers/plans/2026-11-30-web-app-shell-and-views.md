# Web app shell, popovers, Dashboard and Board: Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Replace the one-screen placeholder in `TaskTracker.Web` with the app shell (top bar, view switcher, popovers), the Dashboard and Board views, and the pure-TypeScript and state layers the Group map will build on.

**Architecture:** Plain Svelte 5 (runes) with no router: the current view is in the URL hash. Pure logic (filters, colours, dashboard queries, board paging, form validation) lives in `src/lib/` and is unit-tested; shared reactive state lives in small `src/state/*.svelte.ts` modules; screens live in `src/views/`, `src/shell/`, `src/popovers/`, `src/components/`. The API layer in `src/api/` wraps `openapi-fetch` and is the only code that builds requests.

**Tech Stack:** Svelte 5, TypeScript, Vite, vitest (node environment), `openapi-fetch` and the generated `src/api/schema.d.ts`. **No new dependencies.**

**Spec:** `docs/superpowers/specs/2026-11-30-web-app-structure-design.md` (copy in the design folder: `Web\Versions\V0.0.2\Group map and app shell design.md`). Read it first. The Group map is built in the follow-up plan `docs/superpowers/plans/2026-11-30-web-group-map.md`, which consumes the Interfaces blocks below.

## Global Constraints

- Work in `TaskTracker.Web/`. Paths below are relative to `TaskTracker.Web/src/` unless they start with `TaskTracker.Web/`. Do not touch `TaskTracker.Api/` (no API changes in this version).
- Svelte 5 runes only (`$state`, `$derived`, `$props`, `$effect`). No `svelte/store`, no router library, no SvelteKit, no UI or state library.
- Colocate tests: `foo.ts` is tested by `foo.test.ts` (the existing pattern is `api/client.test.ts`). vitest runs in the node environment: no jsdom, no component tests. Svelte files are checked with `npm run check` and by running the app.
- Pure logic in `lib/` imports nothing from `svelte` or from `state/`.
- `npm test`, `npm run check` and `npm run build` must pass at the end of every task. `npm run build` writes into `TaskTracker.Api/wwwroot/` (generated, not committed).
- Running the app locally: start the API (`dotnet run --project TaskTracker.Api` with environment variable `TASKTRACKER_SQL_SERVER=.\SQLEXPRESS`), then `npm run dev` in `TaskTracker.Web` (proxies `/api` to `http://localhost:5167`).
- Git: create branch `feat/web-app-shell` from `master`. **Leave all changes uncommitted** for the owner to review (their standing rule); a task's last step is a checkpoint, not a commit. If ever asked to commit: no `Co-Authored-By` or "Generated with" lines.
- After modifying code run `graphify update .` from the repo root (project rule).
- Exact values from the spec: statuses shown on the Board are `Backlog, ToDo, InProgress, Waiting, InReview`; status glyphs are Backlog dashed circle, ToDo empty circle, InProgress half-filled, Waiting clock, InReview eye; group fallback colour is OKLCH hue = `id * 137.5` degrees at fixed lightness and chroma, skipping the overdue band; overdue uses one red-orange hue plus a "!"; top bar buttons are TaskTracker (home), + Task, + Group, + Milestone, Group key, Search, Filter, view switcher, Sign out (only when accounts are on).
- My calls made while planning (the owner has not ruled on them): due dates from the Add task popover are sent as `YYYY-MM-DDT23:59:00` so a task due today is not overdue until tomorrow; "due this week" means today through today + 6 days, in local time; Board page size is 50; Filter button opens a `FilterPopover` (the spec's folder list omitted it).

## Review Focus

Each line is pinned by a test in the task named in brackets.

- A task title that is blank, only spaces, or 201 characters must be rejected before any request is sent. [Task 5]
- A hash such as `#/nonsense`, an empty hash, or `#/groups/extra` must open the Dashboard (or Groups) rather than a blank screen. [Task 3]
- A Board column whose `total` shrinks between pages (a task completed elsewhere) must not duplicate cards or request pages forever. [Task 6]
- "Due this week" near local midnight must use the local date, not the UTC date (`toISOString` is off by one near midnight). [Task 6]
- Two groups with `color: null`, or two near-identical colours, must still get stable and distinguishable fallback colours, and the closeness check must flag the near-identical pair. [Task 4]

---

### Task 1: Branch, folder skeleton, move Login

**Files:**
- Create directories: `state/`, `lib/`, `shell/`, `views/dashboard/`, `views/board/`, `views/group-map/`, `popovers/`, `components/`, `account/`
- Move: `Login.svelte` to `account/Login.svelte` (update its import in `App.svelte`)
- Modify: `TaskTracker.Web/README.md`

**Interfaces:**
- Produces: the folder layout in the spec's "Folder structure". Later tasks create files in these folders.

- [ ] **Step 1: Create the branch.** Run `git checkout -b feat/web-app-shell` from `master`. Expected: `git status` is clean on the new branch.
- [ ] **Step 2: Create the directories and move `Login.svelte`** with `git mv src/Login.svelte src/account/Login.svelte`. Directories only appear in git once a file is in them; later tasks add the files, so no placeholder files.
- [ ] **Step 3: Fix the import in `App.svelte`** (`./account/Login.svelte`).
- [ ] **Step 4: Write the folder guide in `TaskTracker.Web/README.md`**: one line per folder (`api`, `state`, `lib`, `shell`, `views`, `popovers`, `components`, `account`) written for someone new to Svelte (what lives there, and "files ending `.svelte.ts` hold shared reactive state"). Keep the existing first paragraph.
- [ ] **Step 5: Verify.** Run `npm test && npm run check && npm run build`. Expected: all pass.
- [ ] **Step 6: Checkpoint.** Leave uncommitted.

---

### Task 2: API layer

**Files:**
- Create: `api/types.ts`, `api/unwrap.ts`, `api/tasks.ts`, `api/groups.ts`, `api/milestones.ts`
- Test: `api/unwrap.test.ts`, `api/tasks.test.ts`, `api/groups.test.ts`

**Interfaces:**
- Consumes: `api`, `createApi`, `ifMatch` from `api/client.ts`.
- Produces (exact):
  - `api/types.ts`: `type Task = components['schemas']['TaskResponse']`; `type Group = components['schemas']['GroupResponse']`; `type Milestone = components['schemas']['MilestoneResponse']`; `type Status = components['schemas']['StatusType']`; `type NewTask = components['schemas']['CreateTaskRequest']`; `type NewGroup = components['schemas']['GroupRequest']`; `type NewMilestone = components['schemas']['MilestoneRequest']`; `const OPEN_STATUSES: readonly Status[] = ['Backlog','ToDo','InProgress','Waiting','InReview']`.
  - `api/unwrap.ts`: `class ApiError extends Error { status: number }`; `function unwrap<T>(result: { data?: T; error?: unknown; response: Response }): T`. Throws `ApiError` (message from a ProblemDetails `title`, or `Request failed (<status>)`) when `data` is undefined.
  - `api/tasks.ts`: `type TaskQuery = { status?: Status[]; groupId?: number[]; topLevel?: boolean; overdue?: boolean; milestoneId?: number; search?: string; dueFrom?: string; dueTo?: string; followUpTo?: string; sort?: 'DueDate'|'CreatedAt'|'Priority'|'Title'|'Rank'; order?: 'Asc'|'Desc'; limit?: number; offset?: number }`; `listTasks(query: TaskQuery, client = api): Promise<{ items: Task[]; total: number }>`; `countTasks(query: TaskQuery, client = api): Promise<number>` (sends `limit=1`, returns `total`); `createTask(body: NewTask, client = api): Promise<Task>`; `setTaskGroups(task: Pick<Task,'id'|'version'>, groupIds: number[], client = api): Promise<Task>` (PUT with `If-Match`).
  - `api/groups.ts`: `listGroups(query?: { archived?: boolean }, client = api): Promise<Group[]>`; `createGroup(body: NewGroup, client = api): Promise<Group>`.
  - `api/milestones.ts`: `listMilestones(query?: { groupId?: number; status?: ('Planned'|'Active'|'Reached')[] }, client = api): Promise<Milestone[]>`; `createMilestone(body: NewMilestone, client = api): Promise<Milestone>`.

- [ ] **Step 1: Write failing tests.** In `api/unwrap.test.ts`: `unwrap returns data`, and `unwrap throws ApiError with status 400 and the ProblemDetails title`. In `api/tasks.test.ts` (use `createApi(stub, 'http://localhost')` where `stub = async (req: Request) => ...` records `req.url`, `req.method`, header `If-Match` and the JSON body, and answers 200 JSON): `listTasks sends repeated array params` (`groupId:[1,2], status:['ToDo','Waiting'], topLevel:true, limit:50` gives a URL containing `groupId=1&groupId=2`, `status=ToDo&status=Waiting`, `topLevel=true`, `limit=50`, and the result has `total` 7 from a stub answering `{items:[],total:7}`); `countTasks sends limit=1 and returns total`; `setTaskGroups sends PUT with If-Match and the full list` (URL ends `/api/Tasks/5/groups`, `If-Match` is `"V1"`, body `{"groupIds":[1,2]}`); `createTask posts the body and returns the task`. In `api/groups.test.ts`: `listGroups passes archived=false`; `createGroup posts the body`.
- [ ] **Step 2: Run** `npm test -- api` . Expected: FAIL (modules missing).
- [ ] **Step 3: Implement** the files with the signatures above. `unwrap` is used by every function; array params rely on `openapi-fetch`'s default repeated-key serialisation (the test pins it). Check the exact path keys and the `StatusType` union in `api/schema.d.ts` and adapt the types if the union is not plain strings.
- [ ] **Step 4: Run** `npm test && npm run check`. Expected: PASS.
- [ ] **Step 5: Checkpoint.** Leave uncommitted.

---

### Task 3: View and filter logic (pure)

**Files:**
- Create: `lib/view.ts`, `lib/filter.ts`
- Test: `lib/view.test.ts`, `lib/filter.test.ts`

**Interfaces:**
- Consumes: `Status`, `TaskQuery` types.
- Produces:
  - `lib/view.ts`: `type View = 'dashboard' | 'board' | 'groups'`; `const VIEWS: readonly View[]`; `parseView(hash: string): View` (default `'dashboard'`); `viewHash(view: View): string` (`'#/dashboard'`, `'#/board'`, `'#/groups'`).
  - `lib/filter.ts`: `type Filter = { search: string; statuses: Status[]; groupIds: number[]; milestoneId: number | null; dueFrom: string | null; dueTo: string | null }`; `const emptyFilter: Filter`; `toTaskQuery(f: Filter): TaskQuery` (empty search is omitted, trimmed otherwise; empty arrays are omitted); `isFilterActive(f: Filter): boolean`.

- [ ] **Step 1: Write failing tests.** `parseView` for `''`, `'#/board'`, `'#/groups'`, `'#/nonsense'`, `'#/groups/extra'` (Groups), `'#/BOARD'` (Dashboard, case-sensitive): assert the results. `viewHash` round-trips every view. `toTaskQuery(emptyFilter)` equals `{}`; a filter with `search:'  plants '`, `groupIds:[1,2]`, `statuses:['ToDo']`, `milestoneId:4`, `dueFrom:'2026-12-01'` maps to the matching query with `search:'plants'`; `isFilterActive` is false for `emptyFilter` and for whitespace-only search, true otherwise.
- [ ] **Step 2: Run** `npm test -- lib/view lib/filter`. Expected: FAIL.
- [ ] **Step 3: Implement** both files with the signatures above.
- [ ] **Step 4: Run** `npm test && npm run check`. Expected: PASS.
- [ ] **Step 5: Checkpoint.** Leave uncommitted.

---

### Task 4: Colours and marks (pure)

**Files:**
- Create: `lib/colors.ts`
- Test: `lib/colors.test.ts`

**Interfaces:**
- Consumes: `Group` type.
- Produces (exact):
  - `const OVERDUE_HUE: [number, number] = [20, 50]` (OKLCH degrees, the band group colours must avoid).
  - `const SWATCHES: readonly string[]` (12 distinct hex colours for the Add group popover: start from the Okabe-Ito colours `#E69F00 #56B4E9 #009E73 #F0E442 #0072B2 #CC79A7` (black and vermilion `#D55E00` are left out, vermilion sits in the overdue band) and add six more colour-blind-safe ones; none in `OVERDUE_HUE`, no two within `TOO_CLOSE` of each other).
  - `fallbackColor(id: number): string` (hex; hue `(id * 137.5) % 360`, plus 40 degrees if it lands in `OVERDUE_HUE`; OKLCH L 0.65, C 0.14, converted to sRGB hex and clamped).
  - `groupColor(g: Pick<Group, 'id' | 'color'>): string` (the group's `color` if set, else `fallbackColor(g.id)`).
  - `groupTokens(hex: string, scheme: 'light' | 'dark'): { fill: string; outline: string }` (CSS `oklch(...)` strings; light fill L 0.93 low chroma, outline L 0.55; dark fill L 0.28, outline L 0.70; hue from `hex`).
  - `colorDistance(a: string, b: string): number` (Euclidean distance in OKLab); `const TOO_CLOSE = 0.08`.
  - `markBackground(colors: string[]): string` (CSS `background` value: one colour gives the flat colour; two or three give `linear-gradient(135deg, c1, c2[, c3])` with each pure colour at its own end; four or more use the first three).
  - `monogram(name: string): string` (first letter, upper case; if the name has two or more words, the first letters of the first two; empty name gives `'?'`).

- [ ] **Step 1: Write failing tests.** `fallbackColor is stable` (same id twice is equal); `fallbackColor never lands in the overdue band` (for ids 0 to 200 convert the result back to OKLCH hue and assert it is outside `[20, 50)`); `two groups with color null get different colours` (ids 1 and 2); `groupColor prefers the stored colour`; `colorDistance flags near-identical colours` (`'#2f8cff'` vs `'#2f8dff'` is below `TOO_CLOSE`, `'#2f8cff'` vs `'#f2b705'` is above); `SWATCHES has 12 entries and none pair is closer than TOO_CLOSE`; `markBackground` for 1, 2, 3 and 5 colours (assert the exact strings, and that 5 uses only the first three); `monogram` for `'coding'` (`'C'`), `'Task Tracker'` (`'TT'`), `''` (`'?'`); `groupTokens` returns `oklch(` strings that differ between `'light'` and `'dark'`.
- [ ] **Step 2: Run** `npm test -- lib/colors`. Expected: FAIL.
- [ ] **Step 3: Implement** `lib/colors.ts` with the standard sRGB-to-OKLab and OKLab-to-sRGB matrices (Bjorn Ottosson's), written once in the file and shared by every function.
- [ ] **Step 4: Run** `npm test && npm run check`. Expected: PASS.
- [ ] **Step 5: Checkpoint.** Leave uncommitted.

---

### Task 5: Form drafts and validation (pure)

**Files:**
- Create: `lib/forms.ts`
- Test: `lib/forms.test.ts`

**Interfaces:**
- Consumes: `NewTask`, `NewGroup`, `NewMilestone`, `Status` types.
- Produces (exact):
  - `type TaskDraft = { title: string; status: Status; dueDate: string; priority: string; groupIds: number[]; milestoneId: number | null; description: string; tags: string }` (`dueDate` is `''` or `YYYY-MM-DD`; `priority` is `''` or `'1'`..`'10'`; `tags` is comma separated).
  - `type GroupDraft = { name: string; color: string; parentId: number | null }`; `type MilestoneDraft = { name: string; targetDate: string; groupId: number | null }`.
  - `emptyTaskDraft(): TaskDraft` (status `'ToDo'`), `emptyGroupDraft(): GroupDraft`, `emptyMilestoneDraft(): MilestoneDraft`.
  - `validateTask(d: TaskDraft): string[]`, `validateGroup(d: GroupDraft): string[]`, `validateMilestone(d: MilestoneDraft): string[]` (empty array means valid; messages are plain sentences).
  - `taskRequest(d: TaskDraft): NewTask`, `groupRequest(d: GroupDraft): NewGroup`, `milestoneRequest(d: MilestoneDraft): NewMilestone`.

- [ ] **Step 1: Write failing tests.** `validateTask` rejects `''`, `'   '` and a 201-character title, accepts a 200-character title, rejects priority `'0'`, `'11'` and `'abc'`, accepts `''` and `'10'`. `taskRequest` trims the title, turns `dueDate:'2026-12-04'` into `dueDate:'2026-12-04T23:59:00'`, omits empty optional fields, parses `tags:'home, urgent ,'` into `['home','urgent']`, and sends `priority` as a number. `validateGroup` rejects a blank name and a name over 100 characters. `validateMilestone` rejects a blank name. `groupRequest` omits an empty `color`.
- [ ] **Step 2: Run** `npm test -- lib/forms`. Expected: FAIL.
- [ ] **Step 3: Implement** `lib/forms.ts`. Limits come from the schema descriptions (task title 200, group name 100); check `GroupRequest` and `MilestoneRequest` in `api/schema.d.ts` for required fields and use their exact property names.
- [ ] **Step 4: Run** `npm test && npm run check`. Expected: PASS.
- [ ] **Step 5: Checkpoint.** Leave uncommitted.

---

### Task 6: Dashboard and Board logic (pure)

**Files:**
- Create: `lib/dashboard.ts`, `lib/board.ts`
- Test: `lib/dashboard.test.ts`, `lib/board.test.ts`

**Interfaces:**
- Consumes: `TaskQuery`, `Task`, `Status`, `OPEN_STATUSES`.
- Produces (exact):
  - `lib/dashboard.ts`: `localDate(d: Date): string` (`YYYY-MM-DD` from the local fields, never `toISOString`); `weekRange(today: Date): { from: string; to: string }` (today through today + 6 days); `dashboardQueries(today: Date): { overdue: TaskQuery; dueThisWeek: TaskQuery; waiting: TaskQuery; inProgress: TaskQuery; overdueList: TaskQuery; chaseUp: TaskQuery }` (counts are queries meant for `countTasks`; `overdue` is `{ overdue: true }`; `dueThisWeek` is the open statuses with `dueFrom`/`dueTo` from `weekRange`; `waiting` is `{ status: ['Waiting'] }`; `inProgress` is `{ status: ['InProgress'] }`; `overdueList` is `{ overdue: true, sort: 'DueDate', order: 'Asc', limit: 5 }`; `chaseUp` is `{ status: ['Waiting'], followUpTo: <today>, sort: 'DueDate', limit: 5 }`); `milestonePercent(done: number, open: number): number` (0 when both are 0, otherwise rounded `done / (done + open) * 100`).
  - `lib/board.ts`: `const BOARD_STATUSES = OPEN_STATUSES`; `const PAGE_SIZE = 50`; `type Column = { status: Status; items: Task[]; total: number; loading: boolean; done: boolean }`; `emptyColumn(status: Status): Column`; `appendPage(col: Column, page: { items: Task[]; total: number }): Column` (skips ids already in the column; sets `total`; sets `done` true when the page is empty or `items.length >= total`); `nextOffset(col: Column): number` (`col.items.length`); `columnQuery(status: Status, base: TaskQuery, offset: number): TaskQuery` (the shared filter plus `status: [status]`, `topLevel: true`, `limit: PAGE_SIZE`, `offset`).

- [ ] **Step 1: Write failing tests.** `localDate` of `new Date(2026, 11, 4, 23, 30)` is `'2026-12-04'` and of `new Date(2026, 11, 5, 0, 30)` is `'2026-12-05'` (independent of the machine's UTC offset). `weekRange(new Date(2026, 11, 28))` is `{ from: '2026-12-28', to: '2027-01-03' }`. `dashboardQueries` returns the exact queries above. `milestonePercent(0, 0)` is 0, `(1, 2)` is 33, `(3, 0)` is 100. `appendPage` never duplicates ids when the same task appears on two pages; `done` is true when a page is empty even though `total` still exceeds `items.length` (total shrank); `nextOffset` equals the item count; `columnQuery` keeps the base filter's `search` and adds `topLevel`, `limit: 50` and the offset.
- [ ] **Step 2: Run** `npm test -- lib/dashboard lib/board`. Expected: FAIL.
- [ ] **Step 3: Implement** both files with the signatures above.
- [ ] **Step 4: Run** `npm test && npm run check`. Expected: PASS.
- [ ] **Step 5: Checkpoint.** Leave uncommitted.

---

### Task 7: Shared state

**Files:**
- Create: `state/session.svelte.ts`, `state/view.svelte.ts`, `state/filter.svelte.ts`, `state/selection.svelte.ts`, `state/data.svelte.ts`, `state/popover.svelte.ts`, `state/ui.svelte.ts`
- Test: `state/selection.test.ts`, `state/session.test.ts`, `state/data.test.ts`

**Interfaces:**
- Consumes: `lib/view`, `lib/filter`, `lib/forms`, `api/*`.
- Produces (exact):
  - `state/session.svelte.ts`: `const session = $state({ accountsOn: false, needsLogin: false })`; `handleApiError(e: unknown): boolean` (true and sets `session.accountsOn = true; session.needsLogin = true` when `e` is `UnauthorizedError`; false otherwise); `checkSignedIn(fetchFn?: typeof fetch): Promise<void>` (GET `/api/account/manage/info`; a 200 sets `accountsOn`); `signOut(fetchFn?: typeof fetch): Promise<boolean>` (POST `/api/account/logout`; on ok sets `needsLogin = true` and returns true; returns false on a non-ok response or a thrown error); `signedIn(): void` (clears `needsLogin`). Same endpoints and behaviour as the current `App.svelte`.
  - `state/view.svelte.ts`: `const view = $state({ current: View })`; `goTo(v: View): void` (sets `location.hash`); listens to `hashchange` only when `window` exists.
  - `state/filter.svelte.ts`: `const filter = $state<Filter>({ ...emptyFilter })`; `resetFilter(): void`.
  - `state/selection.svelte.ts`: `const selected = new SvelteSet<number>()` (from `svelte/reactivity`); `select(id: number): void` (replaces the selection with just this id); `toggle(id: number): void`; `selectMany(ids: number[]): void` (adds); `clearSelection(): void`.
  - `state/data.svelte.ts`: `const data = $state({ groups: [] as Group[], milestones: [] as Milestone[], revision: 0, loading: false })`; `loadReference(client?): Promise<void>` (loads non-archived groups and all milestones into `data`; routes a 401 through `handleApiError`); `bump(): void` (`revision++`; views refetch when it changes).
  - `state/popover.svelte.ts`: `type PopoverKind = 'task' | 'group' | 'milestone' | 'filter' | 'addToGroup'`; `const popover = $state<{ open: PopoverKind | null; opener: HTMLElement | null }>({ open: null, opener: null })`; `openPopover(kind: PopoverKind, opener: HTMLElement | null): void`; `closePopover(): void` (closes and returns focus to `opener`); `const drafts = $state({ task: emptyTaskDraft(), group: emptyGroupDraft(), milestone: emptyMilestoneDraft() })`; `clearDraft(kind: 'task' | 'group' | 'milestone'): void`.
  - `state/ui.svelte.ts`: `const ui = $state({ keyOpen: true, highlightGroupId: null as number | null })` (the Group key's visibility, and the group whose entry is hovered in the key: every view dims cards that are not in it).

- [ ] **Step 1: Write failing tests.** `selection.test.ts`: `select replaces`, `toggle adds then removes`, `selectMany adds without dropping existing`, `clearSelection empties`. `session.test.ts` (with fake `fetch`): `handleApiError returns true and flags login for UnauthorizedError`, `handleApiError returns false for other errors`, `signOut returns true and flags login on 200`, `signOut returns false on 500 and on a thrown error`, `checkSignedIn sets accountsOn on 200 and ignores a thrown error`. `data.test.ts` (with a fake client via `createApi`): `loadReference fills groups and milestones`, `a 401 during loadReference flags login`, `bump increments revision`.
- [ ] **Step 2: Run** `npm test -- state`. Expected: FAIL.
- [ ] **Step 3: Implement** the modules. These are `.svelte.ts` files; vitest compiles them through the Svelte plugin already in `vite.config.ts`. Do not use `$effect` in them.
- [ ] **Step 4: Run** `npm test && npm run check`. Expected: PASS.
- [ ] **Step 5: Checkpoint.** Leave uncommitted.

---

### Task 8: App shell

**Files:**
- Modify: `App.svelte` (shrinks to the shell), `app.css` (tokens and layout), `main.ts` (unchanged unless needed)
- Create: `shell/TopBar.svelte`, `shell/ViewSwitcher.svelte`, `shell/PopoverHost.svelte`, `popovers/Popover.svelte`, `views/dashboard/Dashboard.svelte`, `views/board/Board.svelte`, `views/group-map/GroupMap.svelte` (each of the three a one-line "coming next" placeholder so the shell runs)

**Interfaces:**
- Consumes: `session`, `view`, `popover`, `filter`, `ui`, `data` state; `Login` (props: `onsignedin: () => void`).
- Produces: `popovers/Popover.svelte` props `{ title: string; onclose: () => void; children: Snippet }` (a `role="dialog"` frame under the top bar; Escape and an outside click call `onclose`; focuses its first focusable element on open). `shell/PopoverHost.svelte` renders the open popover from `popover.open` (later tasks fill in the cases). CSS variables on `:root` in `app.css`: `--bg`, `--fg`, `--muted`, `--border`, `--surface`, `--accent`, `--overdue` (a red-orange in the 20-50 degree OKLCH band), each with a dark-mode value under `@media (prefers-color-scheme: dark)`.

- [ ] **Step 1: Implement `App.svelte`** as only: `{#if session.needsLogin}<Login onsignedin={…}/>{:else}<TopBar/><main>{current view}</main><PopoverHost/>{/if}`. On mount it calls `checkSignedIn()` and `loadReference()`. `onsignedin` calls `signedIn()`, `loadReference()` and `bump()`. The popover and its draft stay in state while the login screen shows, and reappear after sign-in (spec: "401 while a popover is open").
- [ ] **Step 2: Implement `TopBar.svelte`.** Buttons, left to right: TaskTracker (link to `#/dashboard`), `+ Task`, `+ Group`, `+ Milestone` (each calls `openPopover(kind, event.currentTarget)`), `Group key` (only when `view.current === 'groups'`; toggles `ui.keyOpen`), a search input bound to `filter.search` (Ctrl+K focuses it), `Filter` (opens the `'filter'` popover; shows a dot when `isFilterActive(filter)`), `ViewSwitcher`, and `Sign out` when `session.accountsOn` (calls `signOut()`; shows "Could not sign out. Try again." on false, as the current `App.svelte` does). All buttons are real `<button>` elements with visible focus.
- [ ] **Step 3: Implement `ViewSwitcher.svelte`** as three buttons from `VIEWS`, `aria-current` on the active one, calling `goTo`.
- [ ] **Step 4: Implement `Popover.svelte` and `PopoverHost.svelte`** as described in Interfaces. Closing uses `closePopover()` so focus returns to the opener.
- [ ] **Step 5: Style** in `app.css`: a sticky top bar, a main area that fills the rest of the window, light and dark variables. Remove the old `main { max-width: 24rem }` rule and keep the `.error` colour.
- [ ] **Step 6: Verify.** Run `npm test && npm run check && npm run build`. Expected: all pass. Then run the app (see Global Constraints): the top bar shows; the three view buttons change `location.hash` and the placeholder; `+ Task` opens an empty popover that closes on Escape and returns focus to the button; with accounts on, the login screen still appears on 401.
- [ ] **Step 7: Checkpoint.** Leave uncommitted.

---

### Task 9: Shared components

**Files:**
- Create: `components/StatusGlyph.svelte`, `components/GroupMark.svelte`, `components/TaskCard.svelte`

**Interfaces:**
- Consumes: `Task`, `Group`, `Status`; `groupColor`, `markBackground`, `monogram` from `lib/colors`.
- Produces (props, exact):
  - `StatusGlyph`: `{ status: Status; size?: number }` (inline SVG: Backlog dashed circle, ToDo empty circle, InProgress half-filled, Waiting clock, InReview eye; Done a check, Cancelled a cross; `aria-label` is the status name).
  - `GroupMark`: `{ groups: Group[]; size?: number }` (one group: a disc with its monogram; several: one disc whose `background` is `markBackground(colors)`, a `+N` badge when more than three, and a `title` listing every group name; `size` defaults to 16).
  - `TaskCard`: `{ task: Task; groups: Group[]; size?: 'chip' | 'compact' | 'full'; selected?: boolean; onselect?: (e: MouseEvent) => void }` where `groups` is the task's groups resolved from `task.groupIds` by the caller. `compact`: `StatusGlyph`, title, due date. `full`: adds priority, a `GroupMark`, and an overdue "!" in the overdue colour when `task.dueDate` is past and the status is open. `chip`: a status-coloured bar and the due marker only. A selected card has a 2.5 px ring in `--accent`. When `ui.highlightGroupId` is set and not in `task.groupIds`, the card is dimmed (opacity 0.35).

- [ ] **Step 1: Implement** the three components with the props above. Colour is never the only cue (monogram, glyph shape, "!").
- [ ] **Step 2: Verify.** Run `npm run check && npm run build`. Expected: pass. (Seen in use from Tasks 11 and 12.)
- [ ] **Step 3: Checkpoint.** Leave uncommitted.

---

### Task 10: Add popovers and Filter popover

**Files:**
- Create: `popovers/AddTaskPopover.svelte`, `popovers/AddGroupPopover.svelte`, `popovers/AddMilestonePopover.svelte`, `popovers/FilterPopover.svelte`
- Modify: `shell/PopoverHost.svelte` (render the four kinds)

**Interfaces:**
- Consumes: `drafts`, `clearDraft`, `closePopover` (state/popover); `taskRequest`, `validateTask` etc. (lib/forms); `createTask`, `createGroup`, `createMilestone`; `data` (groups, milestones), `bump`; `handleApiError`; `filter`, `resetFilter`; `colorDistance`, `TOO_CLOSE`, `SWATCHES`, `groupColor`.
- Produces: the four popovers, bound to `drafts.*` (so unsent input survives a 401 and a re-login).

- [ ] **Step 1: `AddTaskPopover`**: fields title, status select, due date, priority, groups (multi-select from `data.groups`), milestone select, and a "More" disclosure with description and tags (matches the mockup the owner saw). Submit calls `validateTask`; on errors shows them in an `role="alert"` list and sends nothing. Otherwise `createTask(taskRequest(draft))`, then `clearDraft('task')`, `bump()`, `closePopover()`. On a 401 (`handleApiError` true) it keeps the draft and the popover state. Any other error shows "Could not add the task." and keeps the draft.
- [ ] **Step 2: `AddGroupPopover`**: name, colour (the 12 `SWATCHES` plus an `<input type="color">`), parent group select. Shows "This colour looks a lot like <group>" when `colorDistance` to an existing group's colour is below `TOO_CLOSE`. Submit as above; on success `loadReference()` and `bump()`.
- [ ] **Step 3: `AddMilestonePopover`**: name, target date, optional group. Submit as above; on success `loadReference()` and `bump()`.
- [ ] **Step 4: `FilterPopover`**: status checkboxes, group multi-select, milestone select, due-from and due-to dates, bound directly to `filter`; a Reset button calls `resetFilter()`. No submit; changes apply as they are made.
- [ ] **Step 5: Wire** the four kinds in `PopoverHost.svelte`.
- [ ] **Step 6: Verify.** Run `npm test && npm run check && npm run build`. Then run the app: add a task with an empty title (error, no request in the browser's network panel); add a valid task (popover closes, appears once the Dashboard or Board is built, check with `GET /api/Tasks` in the browser); add a group and a milestone.
- [ ] **Step 7: Checkpoint.** Leave uncommitted.

---

### Task 11: Dashboard view

**Files:**
- Modify: `views/dashboard/Dashboard.svelte`

**Interfaces:**
- Consumes: `dashboardQueries`, `milestonePercent`, `localDate`; `countTasks`, `listTasks`; `data` (milestones, groups, revision); `filter`/`toTaskQuery`; `TaskCard`, `GroupMark`; `handleApiError`.
- Produces: the Dashboard screen.

- [ ] **Step 1: Implement** with `$effect` that runs on mount and whenever `data.revision` or the filter changes (cancel stale responses with a request counter). It shows four count tiles (Overdue in the overdue colour with "!", Due this week, Waiting, In progress, each from `countTasks(query merged with toTaskQuery(filter))`); an Overdue list and a "Chase up" list from `listTasks` rendered with `TaskCard size="compact"`; a Milestones list: for each milestone that is not Reached, `done` = `countTasks({ milestoneId, status: ['Done'] })`, `open` = `countTasks({ milestoneId, status: OPEN_STATUSES })`, shown with a progress bar and `milestonePercent`; and a "by group" strip of `GroupMark` plus name and `taskCount`. A 401 goes through `handleApiError`; any other error shows "Could not load the dashboard." with a Retry button; an empty list shows a plain sentence ("Nothing overdue").
- [ ] **Step 2: Verify.** Run `npm test && npm run check && npm run build`. Run the app against the API: counts match `GET /api/Tasks?overdue=true&limit=1` `total`; adding a task through the popover updates the counts without a reload.
- [ ] **Step 3: Checkpoint.** Leave uncommitted.

---

### Task 12: Board view

**Files:**
- Modify: `views/board/Board.svelte`

**Interfaces:**
- Consumes: `BOARD_STATUSES`, `emptyColumn`, `appendPage`, `nextOffset`, `columnQuery`, `PAGE_SIZE`; `listTasks`; `filter`/`toTaskQuery`; `data` (groups, revision); `selected`, `toggle`, `select`; `TaskCard`; `handleApiError`.
- Produces: the Board screen.

- [ ] **Step 1: Implement** one scrolling column per status. Each column loads its first page on mount and whenever `data.revision` or the filter changes (reset the column first), then the next page when a sentinel element at the bottom enters view (`IntersectionObserver`), until `col.done`. A column header shows the status glyph, name and `total`. Cards are `TaskCard size="compact"` with groups resolved from `data.groups`; click selects (Ctrl/Shift-click toggles). Guard against overlapping requests with `col.loading`. Errors: a 401 goes through `handleApiError`; otherwise the column shows "Could not load. Retry".
- [ ] **Step 2: Verify.** Run `npm test && npm run check && npm run build`. Run the app with more than 50 tasks in one status (create them with a short loop against `POST /api/Tasks`): the column loads 50, then more on scroll, never duplicates; the header total is correct.
- [ ] **Step 3: Checkpoint.** Leave uncommitted.

---

### Task 13: Final check and graph

- [ ] **Step 1:** Run `npm test && npm run check && npm run build` in `TaskTracker.Web`. Expected: all pass.
- [ ] **Step 2:** Run `graphify update .` in the repo root.
- [ ] **Step 3:** Re-read the Review Focus list and tick each line against its named test. Report any line without a passing test.
- [ ] **Step 4:** Update the design folder note `Web\Versions\V0.0.2\README.md`: tick the shell, popovers, Dashboard and Board scope items. Do not edit other version folders.
- [ ] **Step 5: Checkpoint.** Leave everything uncommitted and tell the owner what to review.
