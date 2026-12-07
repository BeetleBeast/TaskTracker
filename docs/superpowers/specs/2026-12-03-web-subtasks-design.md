# Web: subtasks

Date: 2026-12-03. Status: approved by the owner 2026-12-03.

## Intent and why

The API has had subtasks all along and, since V0.3.0, counts them, but the web app cannot show or add them. Completing a task with open subtasks is refused, so today the owner can meet that refusal without being able to see what is open.

## Goals

- See a task's subtasks in the open task, with "2 of 5".
- Add one by typing a title and pressing Enter.
- Tick one off, and untick it.
- Edit one: open it in the same popover, with a way back to the parent.
- Cards show "2 of 5".

## Non-goals

- Reordering or deleting subtasks.
- Subtasks of subtasks in one list: open a subtask to see its own.
- API changes.
- Subtasks on the Group map (it still shows top-level tasks only; a parent's card there shows the count).

## Anti-goals

- Cards must not get bigger: the Group map layout does not change.
- Adding or ticking a subtask must not lose or save what is typed about the parent.
- Opening a subtask must not leave the page.

## Approaches

1. **A checklist in the open task (chosen).** One place, uses the popover that exists.
2. Subtasks listed under the parent's card on the Board. Seen without opening, but cards get much taller and the map placement would have to change.

## Behaviour

- The list is the task's direct subtasks in their own order (`sort=Rank`). Cancelled ones are shown struck through, have no tick box and are not counted.
- Ticking and unticking save at once, without the Save button. Ticking uses the same path as completing anywhere else, so Undo and the reason for a refusal show in the usual message.
- A repeating subtask that is ticked moves to its next date and stays unticked; the message says so.
- A new subtask is added last, as To do.
- A Done task shows its list but takes no ticks and no new subtasks (the API refuses open work under a Done task).
- Opening a subtask keeps the parent's unsaved typing as a draft, as closing does. The subtask shows a link back to its parent.
- Cards: "2 of 5" in the line with the date, only for tasks that have subtasks. Not on the map's smallest cards.

## What is left to the builder

Names of functions and files, and how the list is loaded and refreshed.
