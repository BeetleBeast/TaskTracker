# Web: open, edit and move tasks

Date: 2026-12-03. Status: approved 2026-12-03; the "Cards that show their content" section was added afterwards at the owner's request and confirmed the same day.

## Intent and why

The web app can show tasks, add them and change which groups they are in. It cannot open a task, change anything about it, or move it along. The owner described it as static. After this round, the day-to-day work (look at a task, change it, move it on, finish it) happens in the app.

Builds on `2026-11-30-web-app-structure-design.md`. No API changes: everything here exists in the API already.

## Goals

- Click a task anywhere (Dashboard, Board, Group map) to open it in a popover over the page, and see all its main details.
- Edit title, description, status, due date, priority, tags, groups and milestone there.
- Change status by dragging cards between Board columns, and with buttons in the popover.
- Finish a task, and undo that.
- Tasks that have a description or other information show it on the card, without being opened. Title-only cards stay as they are.
- Group marks on Board and Dashboard cards. The first design asked for the same marks in every view; today only the map shows them.

## Non-goals (this round)

- Subtasks, notes, links, reminders, repeat rules, progress, assignee, "blocked by": shown at most as read-only text, edited later.
- Reordering cards inside a column.
- Deleting tasks; editing or deleting groups and milestones.
- API changes.
- Locations and calendar connection: the owner's new ideas, written down for a later version (they need API changes).

## Anti-goals

- Opening a task must never leave the page.
- A save must never overwrite a change made elsewhere without saying so.
- An edit must never clear a field the popover does not show.

## Approaches

**Where a task opens**
1. **Popover over the page (chosen).** The same pattern as adding, which the owner asked for.
2. Side panel. Lets you keep using the board or map beside it, but is a second pattern and squeezes the map.
3. Separate page. Rejected: the first design forbids a page per action.

**How edits save**
1. **A Save button (chosen).** One request with only the changed fields; Cancel is possible; one conflict to handle.
2. Save each field as you leave it. Fewer clicks, but many requests, many chances of conflict, and no cancel.

## Behaviour

**Opening and selecting** (changes today's behaviour)
- Click, or Enter, opens the task. Ctrl or Shift-click, or Space, selects it. Dragging is unchanged.

**The task popover**
- Fields as in the goals, plus read-only: created and completed dates, waiting on, follow-up date, and counts or text for what is not editable yet.
- Save sends only what changed (`PATCH /api/tasks/{id}` with the task's version). Closing with unsaved changes keeps them as a draft for that task, as the add forms do.
- If the task changed elsewhere (412 or 409), say so, load the new version, keep what the user typed, and let them save again.
- A Done task is locked by the API: show it read-only with a Reopen button. Groups and milestone stay editable.

**Moving status**
- Buttons for what makes sense from the current status: Start, Waiting, Review, Complete, Reopen, Cancel.
- On the Board, drag a card (or a selection) to another column. With the keyboard, open the task and use the buttons.
- Moving to Waiting asks who or what it waits on and when to chase it up. Both can be left empty.
- The API refuses to start a blocked task; show its reason.

**Finishing**
- Complete is a button on the card and in the popover. The Board also gets a **Done drop area** that appears while dragging.
- A message with Undo follows (Undo reopens the task, which returns it as To do, then puts its earlier status back; the completion stays in the task's history).
- A repeating task moves to its next date instead of becoming Done; say so ("Next due 12 Dec"), and offer no Undo, because the API cannot take it back.

## Cards that show their content

The owner wants to read a task's information without clicking it. Cards with something to show are bigger, by at most 3 extra lines; title-only cards are unchanged.

- **What counts:** a description, tags, links, or what a Waiting task is waiting on. Due date, priority and group marks are already on the card and do not make it bigger.
- **What shows:** at most **3 extra lines in all**, the same in every view. The description as plain text, cut off with "…" (3 lines, or 2 when there is an info line), then the info line: tags, the number of links and "Waiting on …". The full text is in the popover.
- **Board and Dashboard:** the card grows to fit, up to those 3 lines.
- **Group map:** cards sit in fixed slots, so there are two sizes only: the normal card (160 x 44) and a tall one (160 x 96) that takes two slots. Content shows at full zoom; further out a tall card keeps its space and draws like any other. A card that gains or loses content is placed again; other cards do not move. Groups with many tall cards need more room, so group sizes count a tall card as two.
- **Cost:** the task list already returns description, tags and links, so no extra requests. The map placement code changes, which is the riskiest part of this round; its rules (never inside a group the task is not in, no overlaps, cards do not jump) and their tests must keep holding.

## Structure

```
src/lib/card-content.ts       does a task have content to show, and what
src/lib/group-map/            slots for tall cards
src/lib/task-edit.ts          task -> form, form -> only the changed fields, validation
src/lib/status-moves.ts       from status + target -> which request, or why not
src/api/tasks.ts              add patch, complete, reopen, wait
src/state/task-popover.svelte.ts   which task is open, its draft, saving, conflicts
src/state/status-changes.svelte.ts  moving and completing, with undo
src/popovers/TaskPopover.svelte, WaitingPopover.svelte
src/views/board/              drag between columns, Done drop area
```

All rules go in `lib/` with tests first. The end-to-end check runs against the real API on a temporary database, as the bug fixes were checked.

## My calls (not discussed with the owner)

- Click opens; selecting moves to Ctrl or Shift-click and Space.
- Save button, not save-as-you-type.
- A Done drop area during a drag, not a permanent Done column.
- No deleting this round.

## Decided by the owner (2026-12-03)

- The design above is approved: popover, Save button, click opens, Done drop area, group marks everywhere.
- Cards with a description or more information are bigger and show it.
- It belongs in the design folder as Web V0.0.3.

## Open questions for the owner

- None. The owner confirmed the card details, with the limit of about 3 extra lines, and that locations and calendar wait for a later version.
