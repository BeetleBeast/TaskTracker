# Web task window Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task.

**Goal:** Quick add with chips, and a wide task window where every field the API offers can be changed.

**Architecture:** One form type (`TaskForm` in `lib/task-edit.ts`) serves adding and editing; a create request is the form's changes against a blank task. Field rules in `lib/repeat.ts` and `lib/reminders.ts`. Notes, links, history, delete and duplicate in `state/task-extras.svelte.ts`. Components in `popovers/task/`.

**Spec:** `docs/superpowers/specs/2026-12-03-web-task-window-design.md`

## Global Constraints

- No API changes. No commits (owner's standing rule). Paths under `TaskTracker.Web/src/`.
- `npm test` and `npm run check` pass after every task.

## Review Focus

- Enter in a picker or search box inside the form must not add or save the task.
- Escape in an open chip picker closes the picker, not the window.
- A Done task: saving assignee or blockers works; other changes are kept and said.
- Delete refused (subtasks) shows the reason and leaves the window open.
- Untouched new fields send nothing on save (no cleared reminders or rule).

### ✓ Task 1: Form rules
`lib/repeat.ts` (`repeatChoice(rule)`, `ruleOf(choice, custom)`), `lib/reminders.ts` (`reminderRows`, `reminderDtos`, `reminderLabel`), `lib/task-edit.ts` (new fields in `TaskForm`, `patchOf`, `validateEdit`, `emptyForm`, `createRequestOf`), `lib/forms.ts` delegating. Tests first.

### ✓ Task 2: Centred popovers and the wide window
`app.css`, `Popover.svelte` (`wide`), `PopoverHost.svelte`, `TaskPopover.svelte` split into `popovers/task/*`: properties column, footer with Move and ⋯ menus, unsaved count.

### ✓ Task 3: Quick add
`AddTaskPopover.svelte` with chips (`popovers/task/Dropdown.svelte`, also used for the Move and ⋯ menus and the groups and reminders panels), keys, remembering status and groups (`state/submit.svelte.ts`), N shortcut (`App.svelte`).

### ✓ Task 4: Notes, links, history
`state/task-extras.svelte.ts` and tests; `Notes.svelte`, `Links.svelte`, `History.svelte` tabs.

### ✓ Task 5: The remaining fields
Scheduled, repeat, reminders, progress, assignee, blocked by (search) in `MoreFields.svelte`; Done-task saving through the assignee and blocked-by endpoints.

### ✓ Task 6: Delete and duplicate, then check
State and tests; live browser check against a temporary database; Obsidian Web V0.0.5 note and TODOs; `graphify update .`
