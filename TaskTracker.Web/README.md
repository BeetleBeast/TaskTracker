# TaskTracker.Web

The browser app (Svelte + TypeScript + Vite). See "Web app" in the repository README for running and building it.

## Folder guide

Everything lives under `src/`. A `.svelte` file is a component: markup, script and styles in one file. Files ending `.svelte.ts` hold shared reactive state, meaning values that several components read and that update the screen when they change.

- `api/`: talks to the TaskTracker API. The typed fetch client and the types generated from the API's schema.
- `state/`: shared reactive state (`.svelte.ts` files), such as the loaded tasks, the current view and the open popover. Components import from here instead of passing data down through many layers.
- `lib/`: plain TypeScript helpers with no Svelte in them (dates, colours, grouping and filtering). Easy to test on their own.
- `shell/`: the frame around every screen: the top bar, the view switcher and the area where the current view is shown.
- `views/`: the main screens, one folder each: `dashboard/`, `board/` and `group-map/`.
- `popovers/`: the small floating panels opened from the top bar or a task, such as Add task, Add group, Group key and Filter.
- `components/`: small reusable pieces used by several views and popovers, such as task cards and status icons.
- `account/`: sign-in. The login form and anything else that only matters when accounts are switched on.

### Opening, editing and moving tasks

- `state/task-popover.svelte.ts` holds the open task and saves it; `popovers/TaskPopover.svelte` is its form.
- `state/status-changes.svelte.ts` moves and completes tasks, with undo; `popovers/WaitingPopover.svelte` asks what a task waits on.
- The rules are in plain TypeScript: `lib/task-edit.ts` (form to changed fields), `lib/status-moves.ts` (which moves are allowed), `lib/board-drag.ts` (dragging on the Board) and `lib/card-content.ts` (what a card shows).

### The Group map

It is split in two so the drawing rules can be read and tested without knowing Svelte.

- `lib/group-map/`: the rules, in plain TypeScript. Start with `groups-layout.ts` (where each group's rectangle goes), `regions.ts` (where a task may be drawn so it is never inside a group it is not in) and `place-tasks.ts` (which slot each card gets). The rest covers zoom maths (`viewport.ts`, `camera.ts`), loading (`loader.ts`, `hints.ts`), dragging and dropping (`hit.ts`, `drag.ts`, `drop.ts`), keys, search and the saved layout.
- `views/group-map/`: the screen. `GroupMap.svelte` is the board, the other `.svelte` files are its parts (group rectangle, key, minimap, drag chip, message), and the `.svelte.ts` files hold the camera, pointer and search-flight behaviour.
- `state/map.svelte.ts`: what the map has loaded and where its cards are.
