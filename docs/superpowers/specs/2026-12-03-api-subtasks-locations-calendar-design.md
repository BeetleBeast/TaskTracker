# API V0.3.0: subtask counts, locations, calendar

Date: 2026-12-03. Status: the owner asked for the endpoints the web TODO list needs; the choices under "My calls" were made while building and are theirs to change.

## Intent and why

Three items on the web TODO list cannot be built without the API: "2 of 5" on a card, a task's location, and tasks showing in the calendar of the owner's choice. This adds the API side only. Also from the owner the same day: the Board and the Dashboard both count subtasks (a web change).

## Goals

- Every task response says how many subtasks it has and how many are done.
- A task can have a place: a name or address, and optionally coordinates.
- Any calendar app can subscribe to the tasks' dates through one private address, which can be replaced or switched off.
- One task can be downloaded as a calendar file.

## Non-goals

- Web screens for locations, the calendar or editing subtasks.
- Geocoding, maps, or any call to an outside service.
- Two-way calendar sync.
- The map endpoints under "API changes that may come later" in the web design.

## Anti-goals

- The feed must not let anyone without its address read tasks, and the address must not be readable back from the database.
- An update from a client that does not know about locations must not clear one through `PATCH`.

## Approaches

**Calendar** (from the owner's ideas note): add one task as a file; a feed the calendar subscribes to; two-way sync. The feed is built, with the single file as a small extra. Two-way sync needs sign-in and conflict handling per provider.

**Subtask counts:** count on read (chosen: always right, one extra query per page) or store counters on the parent (every subtask write would have to keep them).

## Behaviour

**Subtasks.** `subtaskCount` and `subtasksDone` on every task response: direct subtasks only; cancelled ones are in neither.

**Locations.** `location` (up to 200 characters, trimmed, blank is none), `latitude` (-90 to 90) and `longitude` (-180 to 180), six decimal places. The two coordinates come together or not at all; they do not need a name. Set by create, update, patch and import; copied with a copied task; locked while the task is Done.

**Calendar.**

| Request | Who | What |
|---|---|---|
| `GET /api/calendar` | signed in / API key | whether a feed address exists, and since when |
| `POST /api/calendar/token` | signed in / API key | makes a new address, shown only in this answer; the old one stops working |
| `DELETE /api/calendar/token` | signed in / API key | switches the feed off |
| `GET /api/calendar/feed/{token}.ics` | anyone with the address | the feed; 404 for a wrong or old token |
| `GET /api/tasks/{id}/calendar.ics` | signed in / API key | one task as a calendar file |

- The feed holds open tasks (subtasks included) that have a due or scheduled date. `?dates=Due` or `?dates=Scheduled` narrows it; both by default.
- A due date is an event titled "Due: <title>", a scheduled date one titled "<title>". Description and location go along; coordinates as `GEO`.
- Times stay wall-clock (no time zone). A time of 00:00 or 23:59 means "that day" and becomes an all-day event; any other time lasts 30 minutes.
- A repeating task shows its current occurrence only.
- Only a SHA-256 hash of the token is stored (table `CalendarFeeds`).

## Data

`Tasks` gains `Location`, `Latitude`, `Longitude`; new table `CalendarFeeds`. `schema.sql` and a new `upgrade-to-v0.3.0.sql`.

## My calls (not discussed with the owner)

- One feed for the whole list, not one per account: nothing filters tasks by account yet.
- Both dates in the feed by default; the owner had not said which.
- Cancelled subtasks are not counted.
- Events rather than calendar to-dos, which Google Calendar ignores.
- No alarms in the feed for reminders.
- Version V0.3.0, because `upgrade-to-v0.2.0.sql` already holds the sign-in accounts.

## Watch out

- A calendar service on the internet (Google) can only read the feed if the server is reachable from outside; `AllowedHosts` must include the name it uses.
- The address works like a password. It is part of the request path, so a proxy that logs paths logs it.
- Calendar apps refresh subscriptions on their own schedule, sometimes hours apart.
