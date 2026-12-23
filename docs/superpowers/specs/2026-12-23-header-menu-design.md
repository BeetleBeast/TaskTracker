# One grouped menu at the top right

**Why:** five identical, unlabelled icons (calendar feed, alerts, theme, shortcuts, account) sat ungrouped in the
most visible corner, though each is set once or opened rarely. The header should be calm and its options clear.

## Design (approved 2026-12-23)

- One round button replaces the five: the signed-in person's initial, with the count waiting for approval.
  Without accounts it is a gear, and the account parts of the menu are left out.
- The menu, top to bottom:
  1. Email; "Waiting for approval" with its count (admins only).
  2. Preferences: Theme and Language as visible switches; Alerts and app (On/Off), Calendar feed, Keyboard shortcuts (`?`).
  3. Account: Username, Change password.
  4. Sign out.
- Every row that opens something has an icon and a label.

**Constraints:** the existing windows, the `?` shortcut, English/Dutch/French, light/dark, and the phone layout keep
working. Focus returns to the menu button when a window opened from it closes.

**Not included:** a notifications list, new settings, changes to the windows themselves.

## Approaches

- **One grouped menu (chosen):** everything labelled, most room for search. Costs one extra click for the calendar
  feed, alerts and shortcuts.
- Five icons with dividers: smallest change, still unlabelled.
- Menu plus a separate bell: only worth it if the bell showed notifications; it opens a setting.

**Left to the builder:** icon drawings, spacing, file split.
