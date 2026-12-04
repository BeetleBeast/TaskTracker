# Web: top bar, filters, dashboard and add forms

Date: 2026-12-04. Status: approved by the owner 2026-12-04 from a drawn mockup ("almost good"), with one change: no emoji date icon; a plain outline calendar instead.

## Intent

Finish the design TODOs: filters with good UI, a better top bar, the group and milestone add forms, faster task opening, a more interactive Dashboard, and better names.

## Decided

- **Names:** "Group map" is **Map**, "Group key" is **Legend**.
- **Top bar:** logo, views as a segmented switch, search, one "+ New task" button (N) with a ▾ menu for Group (G) and Milestone (M); sign-out in an account menu, shown only when accounts are on.
- **Filters:** always in view as chips in a second row: Status, Groups, Milestone, Due. They apply at once; a set chip shows its value and an ×; "Clear all" and the match count show only when something is set. Due offers Overdue, Due this week, Next 30 days, then a from–to range. The filter popover goes. On the Map, the Legend toggle sits at the end of this row.
- **Dashboard:** a tile opens its tasks (up to 20) under the row; clicking it again closes them. "Show on the Board" sets the same filter and goes to the Board.
- **Add group / milestone:** name first, as large as quick add's title; colours as a row of swatches with a custom one; "Inside" and "Group" as chips; Enter adds.
- **Opening a task:** the window fills from the card at once and refreshes in the background, keeping anything typed.

## My calls

- The mockup's "+ Filter" and "No due date" are left out: there is no further filter in the app yet, and the API has no "no due date" filter.
- The account menu shows only when accounts are on; without them there is nothing to put in it.
