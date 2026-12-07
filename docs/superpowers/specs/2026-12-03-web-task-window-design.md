# Web: the task window and quick add

Date: 2026-12-03. Status: approved by the owner 2026-12-03 ("approved, you have my GO"), from a drawn mockup.

## Intent and why

The owner wants everything a task holds to be editable in the web app (notes, links and the rest), and creating a task to be quick and pleasant. Calendar and map come later. It also settles three TODOs: popovers in the centre, the add popovers' design, and too many buttons in the task view.

## Goals

- **Quick add**, centred: the title first (the cursor starts there), a description line, then chips with sensible defaults: Status, Due, Groups, Priority, Milestone, and "+ More" for scheduled date, repeat, reminders, tags, assignee, progress and blocked by. Each chip opens a small picker usable from the keyboard (due: Today, Tomorrow, Friday, Next week, pick a date, no date).
- Keys: Enter adds; Shift+Enter adds and keeps the window open for the next; Ctrl+Enter adds and opens the new task. N opens quick add when not typing.
- The next task starts in the same status and groups as the last one added.
- **The open task**: the same look, wider and centred. Left: title, description, subtasks, then tabs Notes, Links, History. Right: one column of properties, changed in place.
- Property changes wait for Save, as today; the footer says how many are unsaved. Subtasks, notes and links save at once.
- Footer: the likely next move as the main button (Complete, or Reopen for a finished task), the other moves under "Move", Discard and Save, and "⋯" with Duplicate and Delete.
- Delete asks first; the API refuses a task with subtasks or follow-ups, and that reason is shown.
- A Done task stays locked except for what the API allows on it: groups, milestone, assignee, blocked by and links.

## Non-goals

Locations, calendar, the map; editing or deleting notes (the API cannot); notifications for reminders (stored only); editing groups and milestones; reordering cards.

## Anti-goals

- Never overwrite a change made elsewhere without saying so; never clear a field the window does not show.
- The bigger window must not hide what quick add needs: a title and Enter is still a task.

## Approaches

1. **Wide centred window with a property column (chosen).**
2. The narrow column with folding sections: least work, long scroll.
3. Tabs for everything: short, but hides properties and makes Save unclear.

## Rules the builder must keep

- Repeat: Never, Daily, Weekly, Monthly, Yearly (`FREQ=…`) or Custom (a typed RRULE). A rule needs a due or scheduled date.
- Reminders: up to 5, each an amount in minutes, hours or days before the due or scheduled date.
- Scheduled date is a whole day (`T00:00:00`) and may not be after the due date.
- Progress: amount, target and unit; a unit needs an amount or a target.
- Blocked by: search tasks by title; a task cannot block itself.
