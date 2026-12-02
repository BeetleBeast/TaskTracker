# Web app structure and first screens

Date: 2026-11-30. Status: approved 2026-11-30.

## Intent and why

`TaskTracker.Web` is a placeholder. `App.svelte` does everything (load, login, error, sign-out) and the only thing it shows is "TaskTracker: N tasks". The API can already do much more: tasks with subtasks, groups (a task can be in several), milestones, notes, links, reminders, progress, assignees, "blocked by".

The owner wants a real web app, and a folder structure they can find their way around even though they don't know Svelte yet. The owner's picture of it:

- An **overview page** with three views the user switches between: **Dashboard**, **Board**, **Group map**.
- A **top bar full of action buttons**. Actions such as adding a task happen in a **popover** over the current page, never on a separate page.
- The **Group map** is a new idea: groups drawn as overlapping **rounded rectangles** (as in the owner's sketch), tasks as cards, and a task that is in two groups sits in the overlap. It is an **infinite board** the user pans and zooms, opening zoomed to fit what is needed. The app will one day hold **thousands of tasks**, so it must load only what is on screen.

## Goals

- Replace the placeholder with a clear folder structure and an app shell (top bar, view switcher, popover host) that the three views plug into.
- Dashboard, Board and Group map views, working against the real API.
- Add task / add group / add milestone through popovers from the top bar.
- Group map: an infinite pan-and-zoom board. The user chooses which groups a task is in, and the app decides how to draw it. Nothing about the layout is stored on the server.
- Group map loads tasks only for the groups in view, so it stays usable with thousands of tasks. The Board loads its columns in pages as you scroll.
- Selecting one or more tasks and dragging them onto a group **adds** that group. It never removes the task from its other groups. There is also a way to remove a group and to undo.
- A group key (colour legend) so cards show coloured marks instead of group names.
- One visual language across the three views: the same cards, status icons and group marks.
- Code the owner can read: small files, one purpose each, and a short note in the web README explaining each folder.

## Non-goals (this round)

- No changes to the API. No new endpoints. (See "API changes that may come later".)
- Not a full editor. Editing existing tasks' fields, notes, reminders, links and so on come later. (Proposal; the owner has not ruled on it.)
- No server-side rendering, no SvelteKit.
- No mobile-specific design beyond not breaking at narrow widths, and touch support for the map (pinch zoom, two-finger pan, "Add to group" popover instead of dragging). (Proposal.)

## Anti-goals

- Not a page-per-action app. If adding a task navigates away from the overview, the design has failed.
- Layout logic must not be tangled into Svelte components. If the owner can't read or test the drawing code on its own, it is in the wrong place.
- The group map must not need every task loaded to draw anything. And a card must not jump to a new place just because more tasks loaded around it.
- The group map must not mislead: a card is never drawn inside the rectangle of a group it is not in, and a card drawn in an overlap is really in all the groups that overlap there.
- Colour must never be the only way to tell groups apart.

## Constraints

- Svelte 5 (already installed), TypeScript, Vite, `openapi-fetch` with the generated `src/api/schema.d.ts`. Build output goes to `TaskTracker.Api/wwwroot/` and the API serves it. Dev server proxies `/api` to `http://localhost:5167`.
- Sign-in is opt-in. When accounts are on, an API call that answers 401 shows the login screen; the existing `UnauthorizedError` and `ChangedElsewhereError` in `api/client.ts` stay as they are.
- Tasks carry a `version` and need `If-Match` on edits (`ifMatch()` in `api/client.ts`).
- Tests are vitest. `npm test` and `npm run check` must keep passing.

## Approaches

### How the group map is drawn

History: the owner first chose "tasks in a physics layout with soft shapes around them". That needs every task loaded before any can be placed, so it was dropped when the owner said the app will hold thousands of tasks. Then a separate design thread proposed rectangles, and the owner agreed.

1. **Rectangle territories, load only what is in view (chosen).** Groups are few, so all groups load up front and are laid out once as rounded rectangles with a name and counts. Overlaps are hatched, so overlap is not shown by colour alone. A task with group set S may only be drawn in the intersection of the rectangles of S, minus the rectangles of every group not in S. Rectangle subtraction gives at most four rectangular pieces, and cards are packed into fixed slots there. Because every region is a rectangle, "never draw a card in a group it is not in" is plain geometry that unit tests can check exactly. A child group's rectangle sits inside its parent's, so "in the child means in the parent" needs no special case. Zoomed in, the app requests only the tasks of the groups on screen, in pages.
2. **Soft blobs or hulls around task positions.** Looks organic, but the rule is only best-effort and needs repair logic. Dropped.
3. **Metro map (groups are lines, tasks are stations, a task in two groups is an interchange).** Honest for any number of groups, but hard to lay out and far from the owner's picture. A possible later view.
4. **Zoomable nested circles, or a hex mosaic.** Circles cannot show overlap, and hexes only imply the group outlines. Their ideas are borrowed (echo marks, density when far out) but they are not the main view.
5. **Load everything in the background and make the board just a viewport.** Simpler, but it slows as data grows and does not deliver "load only what is needed".

**Where a task's groups do not overlap on the map** (groups A and B have no overlap): the card is drawn in its main group (the first of its groups in the layout) with a small coloured **echo** mark in each other group. No card is ever drawn inside a group it is not in, so the rule holds, and no task is ever left without a place. This replaces the earlier "could not place" strip.

Rectangle layouts cannot show every combination for four or more mutually overlapping groups. The echo marks are the answer to that, not a bug.

The placement rule and the shape layout are plain TypeScript, kept outside any Svelte file so they can be unit-tested on their own.

### Folders, routing and state (my calls, not discussed with the owner)

- **Plain Svelte with no router library.** The current view lives in the URL hash (`#/dashboard`, `#/board`, `#/groups`), so a refresh keeps the view and the browser back button works. There are only three views, and popovers are not routes.
- **Folders by feature** (`views/dashboard`, `views/board`, `views/group-map`, `popovers`, `shell`) rather than by file type, so everything for one screen is in one place.
- **Shared state in small `*.svelte.ts` files** (Svelte 5 "runes" modules) rather than a state library. One for the loaded data, one for the selection, one for the current view, one for the session.

## Folder structure

```
TaskTracker.Web/src/
  main.ts                    starts the app (exists)
  app.css                    colours, spacing, fonts as CSS variables (exists)
  App.svelte                 only the shell: top bar + current view + popover host
  api/                       exists: client.ts, schema.d.ts. Stays as is.
  state/                     data shared between screens
    session.svelte.ts          signed in? are accounts on?
    data.svelte.ts             tasks, groups, milestones loaded from the API; refresh
    selection.svelte.ts        which tasks are selected (shared by all views)
    view.svelte.ts             current view, kept in the URL hash
    filter.svelte.ts           search text and filters shared by all three views
    undo.svelte.ts             the last group changes, so they can be undone
  lib/                       plain TypeScript, no Svelte, unit-tested
    group-map/
      groups-layout.ts         groups (+ counts) -> a rectangle for each group
      regions.ts               a set of groups -> the rectangles a card may be drawn in
      place-tasks.ts           fixed rule: a task's group set + its order -> a slot
      viewport.ts              pan/zoom maths; which groups are on screen at this zoom
    dashboard.ts               overdue / due this week / chase-up / milestone progress
    colors.ts                  group colour (and fallback), tokens for light/dark, closeness check
  shell/
    TopBar.svelte              the row of buttons
    ViewSwitcher.svelte        Dashboard | Board | Group map
    PopoverHost.svelte         shows whichever popover is open
  views/
    dashboard/Dashboard.svelte
    board/Board.svelte
    group-map/GroupMap.svelte (the pan/zoom board), GroupKey.svelte, Minimap.svelte
  popovers/
    Popover.svelte             the generic frame: position, close on Escape/outside click
    AddTaskPopover.svelte
    AddGroupPopover.svelte
    AddMilestonePopover.svelte
    AddToGroupPopover.svelte   type a group name: the keyboard and touch way to "drop on a group"
  components/                reused in more than one place
    TaskCard.svelte, StatusGlyph.svelte, GroupMark.svelte
  account/
    Login.svelte             moved from src/
```

Top bar buttons (owner's sketch plus mockups): TaskTracker (home), + Task, + Group, + Milestone, Group key, Search, Filter, the view switcher, and Sign out when accounts are on. + Group and + Milestone are my additions, shown in the mockup the owner saw.

## The three views

- **Dashboard** (contents are my proposal, from the mockup): counts for overdue, due this week, waiting, in progress; short lists of overdue tasks, tasks to chase up (waiting with a follow-up date), and milestone progress. A "by group" strip uses the same group colours and marks as the map.
- **Board**: one column per open status (Backlog, To do, In progress, Waiting, In review), cards with title and due date. Each column scrolls and loads the next page when you reach the end (task list `status`, `limit`, `offset`).
- **Group map**: described below.

All three honour the shared search, filter and selection. The owner said the Dashboard is necessary and to keep all three views.

## Group map behaviour

**The board**
- An infinite board: drag to pan, wheel or pinch to zoom. It opens zoomed to fit all the groups.
- Group rectangles have a tinted fill, an outline, a name, and overlaps are hatched. Nested groups sit inside their parent. Tasks in no group sit in a "no group" area outside all rectangles.
- Zoomed out, each rectangle shows its name and open count, with badges: overdue (red-orange, with a "!" so it is not colour only), due this week, waiting (highlighted when a follow-up date has passed), the active milestone and its days left (`activeMilestoneId` on the group). Open tasks only: Done and Cancelled are hidden by default, which is the biggest lever for scale. Top-level tasks only (`topLevel=true`); a subtask shows as "x of y" progress on its parent card. The counts come from `limit=1` requests per group and filter (fine for around 20 groups; see later API changes).
- Cards appear by zoom: below about 15% they are 3-4 px dots coloured by status; up to 40% a small chip with a due marker; up to 80% a compact card with title and status icon; above that a full card with title, due date, priority, up to three group marks plus "+N", and subtask progress.
- Position tells you the groups, so group marks on cards matter mainly for echoes and for the other views.
- Tasks already loaded are kept while they are near the view and dropped when far away.
- A minimap in the bottom right shows the rectangles and the current view.

**Selecting**
- Click a card to select, Ctrl/Shift-click to add more. Shift-drag on empty board draws a selection rectangle. Double-click a rectangle to select its loaded cards, and say how many are loaded ("143 of 1,204 loaded"). Selection is shared with the other views, so cards picked on the Board stay selected on the map.
- Bulk changes are capped at about 200 tasks per drop, with a message when the cap applies, because each task needs its own request.

**Adding to groups (dragging)**
- The selection lifts as a stack with a count badge. The originals stay in place, dimmed, since nothing leaves a group.
- The target rectangle gets a dashed outline and tint. A chip follows the cursor listing the groups the tasks keep (muted) and the group being added (solid, marked "+"), with the text "Adds home to 2 tasks, keeps the rest".
- Dropping onto an overlap adds all the overlapping groups; holding Alt limits the drop to the topmost group. If the target group does not overlap the task's other groups, the chip says so before the drop ("coding and home don't overlap; the card will show in home with a coding echo").
- Dropping on a group a task is already in sends nothing for that task.
- Each task is saved on its own (`PUT /api/tasks/{id}/groups` with its current groups plus the new one, using its version). Tasks that saved stay saved. Tasks that hit 409/412 are reported together ("2 of 5 changed elsewhere and were skipped") and the data is refreshed. No rollback.
- The group key entries are drop targets too, so a group that is off screen can still be reached.
- Edge auto-pan runs during a drag, and the wheel still zooms.

**Removing and undo** (dragging only adds, so these are needed)
- Remove a group from a task with an × on a group mark, or a right-click "Remove from X" on a card.
- A toast with Undo for 8 seconds after a change ("Added home to 5 tasks. Undo"), and Ctrl+Z. Undo sends the earlier group list using the task's new version; tasks that changed elsewhere are skipped and reported.

**Keyboard, touch, search**
- Arrow keys pan, `+`/`-` zoom, `0` fits everything, `F` fits the selection. Tab moves between cards in reading order inside a rectangle; Enter opens, Space selects.
- `G` opens "Add to group...": type a group name and press Enter. This is the keyboard and touch way to do a drop.
- Ctrl+K search flies the camera to the task. A task that is not loaded yet needs its slot worked out (see "Card order" below).
- The group key: lists every group with its colour and monogram; hovering an entry highlights that group's rectangle and cards; clicking flies to it. The Group key button shows or hides it.

**Card order and stability**
- A card's position comes from a fixed rule: the task's set of groups (which picks the region) plus its order inside the region. The order is creation time with the id as tie-break (`sort=CreatedAt`), not `rank` (which is only the order among siblings and changes when tasks are moved). New tasks go at the end, so cards already on screen do not move when more tasks load or arrive.
- A task that gets a new group moves to its new region, and that is the only time it moves. Deleting a task shifts later cards by one slot (animated).
- The group layout is kept steady: the last computed layout is cached in the browser's local storage (this viewer only, never sent to the server) and recomputed only when the group structure changes (a group added or archived, a large change in overlaps). A "Re-tidy" button recomputes it by hand.

## Visual design direction

- **Colour is for groups only.** Status is shown by shape: Backlog is a dashed circle, To do an empty circle, In progress half-filled, Waiting a clock, In review an eye. Overdue gets one dedicated red-orange hue plus a "!"; that hue band is kept out of group colours.
- **Group colours.** A group's own `color` is used if it has one. Otherwise a stable colour from its id (in OKLCH: golden-ratio steps from the id over the allowed hues only, avoiding the overdue band and the selection accent; changed while building, because the earlier formula produced identical colours). The Add group popover offers 12 swatches (the 8 Okabe-Ito colour-blind-safe colours plus 4) and a free colour picker, and warns when two groups' colours are too close, also under colour-blind simulation.
- **Light and dark tokens** are derived from the group colour in OKLCH: light mode fill about L 0.93 at low chroma, outline about L 0.55; dark mode fill about L 0.28, outline about L 0.70. Outlines keep at least 3:1 contrast with the page background. Card text is neutral, never tinted.
- **Marks.** A task in one group gets a coloured disc with a one- or two-letter monogram. A task in several groups gets one **gradient mark**: a disc blending the groups' own colours, each group's pure colour visible at its own end of the blend (not an averaged mix, which would look like a different group). The mark uses the first three groups and a "+N" badge beyond that; hovering it lists every group. Colour is never the only cue: monograms, the key (colour and monogram) and hatched overlaps stay.
- **Selected** cards get a 2.5 px ring in an accent colour not used for groups.
- **Motion.** The camera feels physical: inertia on pan, zoom about the cursor, about 220 ms ease-out when flying to a task. Cards move to new slots over about 180 ms; level-of-detail changes crossfade over about 120 ms; nothing animates on first load. Only the overdue pulse loops, and it becomes a static ring under `prefers-reduced-motion`.
- **One language across views.** The same card (compact and full), status icons and group marks appear on the Board, the Dashboard and the map. Hovering a group in the key dims everything not in that group in every view.

## Decided by the owner

- Overview page, with Dashboard, Board and Group map all kept.
- Top bar of action buttons; add-task is a popover on the page.
- The user decides group membership and the app decides how it is drawn.
- Group key is a colour legend instead of writing group names on each task.
- Dragging into a group is additive and works on a multi-selection.
- Group map is an infinite pan-and-zoom board; the app will hold thousands of tasks; load only what is in view.
- Groups are drawn as rounded rectangles (as in the owner's sketch), per the design thread's proposal, and the owner agreed to fold that and the supporting ideas in.
- A task in several groups shows one gradient mark blending its groups' colours (the owner picked the gradient over a flat mix or faceted shards).

## What the API already answers

- `PUT /api/tasks/{id}/groups` takes `{ groupIds: [...] }`, replaces the task's direct groups, and returns the task. It works on Done tasks. `If-Match` with the task's version gives 412 if the task changed since it was read; without it a race gives 409. A task can be in at most `TaskInput.MaxGroups` groups (400 beyond that). So "add a group" means: read the task's current group ids, send them plus the new one.
- The task list takes `groupId` (repeatable), `topLevel`, `overdue`, `status`, `sort` (including `CreatedAt`), `limit` (default 100) and `offset`, and returns `total`. A `groupId` filter matches tasks in the group or its nested subgroups, and subtasks count as being in their parent's groups. Repeated `groupId` means "in all of these". It cannot ask for "exactly these groups and no others".
- A group has `taskCount` (directly in it), `totalTaskCount` (with subgroups and subtasks), `color` (may be null), `parentId`, `archived`, `activeMilestoneId`. It does not say how many tasks two groups share.
- "Waiting" is a status with `waitingOn` and `followUpDate` on the task itself (not a reminder or note). "Overdue" is due before now and still open, as the API's own overdue filter defines it.

## API changes that may come later (not in this round, ask the owner first)

- `GET /api/groups/regions`: for each distinct set of direct group ids, the number of open tasks (one GROUP BY). It would size overlaps correctly when zoomed out, give each task's slot without loading its neighbours, and replace the per-group stat requests. Without it, overlap sizes are approximate (sized from group counts and the tasks already loaded) and refined as tasks load. Start client-only; add this if the map looks wrong in use.
- An exact-set filter on the task list, and a bulk "add this group to these task ids" endpoint (to replace hundreds of separate requests).

## My calls (the builder check and design thread raised these; the owner has not ruled on them)

- **Nested groups.** A task directly in a child group counts as being in the parent (matching how the API's group filter works). It is drawn inside the child rectangle, which sits inside the parent's, and its marks show the child only. Dropping a task onto a child adds only the child.
- **Filter button.** Status, group, milestone, due date range, and the search text. (Assignee is left out until there is a use for it.) All three views use the same filter state.
- **Add popovers.** Add task: title, status, due date, priority, groups, milestone, matching the mockup the owner saw, plus a "More" area for description and tags. Add group: name, colour, parent group. Add milestone: name, target date, optional group. Fields beyond these wait for the editing round.
- **401 while a popover is open.** The login screen replaces the view; the open popover and its unsent input are kept and shown again after sign-in.
- **Dashboard counts** use exact numbers from the API (`total` from a limit-1 request per filter), not counts from the loaded page.

## Left to the builder

- Page sizes, the zoom levels at which card styles change, how far from the view loaded tasks are kept, and the refresh strategy after adds and drops.
- The group-rectangle layout algorithm and the slot packing inside regions. The result must satisfy the strict anti-goal above, and the tests should assert it on sample data (including nested groups, groups that do not overlap, and tasks in three groups).
- Drag and drop mechanics (native HTML drag events or pointer events).
- Popover mechanics (native `popover` attribute or a component), as long as Escape and outside click close it and focus returns to the button.
- Exact type, spacing and the colour numbers above. Use CSS variables in `app.css`.
- The text for `TaskTracker.Web/README.md` explaining each folder in a line, written for someone new to Svelte.
- Tests: unit tests for everything in `lib/` and `state/`; component tests only where cheap.
