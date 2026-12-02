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
