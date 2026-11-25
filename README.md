# TaskTracker

A small task-tracking API. A task is anything someone intends to get done, so it works for code, errands or life admin alike. Tasks can nest (subtasks), carry tags, and repeat on a schedule.

Built with ASP.NET Core (.NET 9), EF Core and SQL Server (SQL Express).

## Running it

You need the .NET 9 SDK and SQL Server Express (instance `.\SQLEXPRESS`).

```powershell
dotnet tool restore                                   # installs dotnet-ef
dotnet tool run dotnet-ef database update --project TaskTracker.Api
dotnet run --project TaskTracker.Api
```

- API: `http://localhost:5167/api/tasks`
- Swagger UI (Development only): `http://localhost:5167/swagger`
- Ready-made requests: [`TaskTracker.Api/TaskTracker.Api.http`](TaskTracker.Api/TaskTracker.Api.http)

The connection string is `ConnectionStrings:TaskTracker` in `appsettings.json` (Windows authentication, database `TaskTracker`). Change it there, or override it with the environment variable `ConnectionStrings__TaskTracker`.

After changing the model, add a migration with
`dotnet tool run dotnet-ef migrations add <Name> --project TaskTracker.Api --output-dir Data/Migrations`.

## Tests

```powershell
dotnet test
```

The unit tests need nothing else. The persistence and API tests talk to SQL Express, each creating and dropping its own throwaway database (`TaskTracker_Tests`, `TaskTracker_ApiTests_<guid>`). Your `TaskTracker` database is never touched.

## The task

| Field | Notes |
|---|---|
| `id` | Assigned by the server |
| `title` | Required, up to 200 characters |
| `description` | Optional, up to 4000 characters |
| `status` | `Backlog`, `ToDo`, `InProgress`, `Done`, `Cancelled` |
| `priority` | Optional, 1 to 10 |
| `tags` | Up to 20, each up to 50 characters; matched ignoring case |
| `parentId` | Makes this task a subtask of another |
| `linkedTaskId` | Links back to an earlier task, e.g. a follow-up (see "Done is final") |
| `dueDate` | When it must be done |
| `scheduledDate` | When you plan to work on it (must not be after `dueDate`) |
| `recurrence` | Optional repeat rule (see below) |
| `repeatFrom` | `Schedule` (default) or `Completion` |
| `completionCount`, `createdAt`, `updatedAt`, `completedAt` | Maintained by the server |

Enums are sent and returned by name (`"InProgress"`), never as numbers. Dates are wall-clock values: send them without a timezone offset (`2026-11-27T17:00:00`), and "Friday 17:00" stays 17:00.

## Endpoints

| | |
|---|---|
| `GET /api/tasks` | List. Returns `{ "items": [...], "total": n }`, where `total` is how many tasks match in all, ignoring `limit` and `offset`. Filters: `status` (repeatable), `tag` (repeatable: `tag=home&tag=urgent` needs both), `parentId`, `linkedTaskId`, `topLevel`, `dueFrom`, `dueTo` (whole days, inclusive), `search` (title text), `limit` (1 to 500, default 100), `offset`. Soonest due first; undated last. |
| `GET /api/tasks/{id}` | One task, or 404 |
| `POST /api/tasks` | Create (201 with a `Location` header). New tasks start as `ToDo` or `Backlog`. |
| `PUT /api/tasks/{id}` | Replace every editable field. Anything left out is cleared. Cannot set `Done`, and a task that is already `Done` cannot be updated (409). |
| `DELETE /api/tasks/{id}` | 204, or 409 while the task has subtasks or other tasks link to it |
| `POST /api/tasks/{id}/complete` | Complete the task (see below), or 409 if it is already `Done` or `Cancelled`, or still has open subtasks |

Invalid requests get a 400 listing each problem by field. A `parentId` must point at an existing task that is not `Done`, and cannot create a loop. A `linkedTaskId` must point at an existing task other than the task itself.

## Subtasks and finishing a parent

A parent cannot be completed until every subtask is `Done` or `Cancelled`; otherwise `complete` returns 409 and names the open ones. A `Cancelled` subtask was dropped on purpose, so it does not block. `Backlog`, `ToDo` and `InProgress` subtasks do. This applies to repeating parents too.

## Done is final

A `Done` task cannot be edited or reopened, so the record of what was finished stays true. If it turns out the work was not really finished, create a new task and point `linkedTaskId` at the original:

1. Task 1 "Fix the leak" is completed.
2. The leak is still there. Create task 2 with `"linkedTaskId": 1`.
3. `GET /api/tasks?linkedTaskId=1` lists the follow-ups of task 1.

The link lives on the new task and points back, so the `Done` task is never touched. A task that other tasks link to cannot be deleted until they are.

## Recurrence

`recurrence` is an iCalendar RRULE, for example:

| Rule | Meaning |
|---|---|
| `FREQ=DAILY` | Every day |
| `FREQ=WEEKLY;BYDAY=MO` | Every Monday |
| `FREQ=WEEKLY;INTERVAL=2;BYDAY=FR` | Every second Friday |
| `FREQ=MONTHLY;BYMONTHDAY=1` | The 1st of each month |
| `FREQ=DAILY;INTERVAL=7` | Every 7 days |
| `FREQ=HOURLY;INTERVAL=4` | Every 4 hours |
| `FREQ=MINUTELY` | Every minute (the shortest allowed) |
| `FREQ=WEEKLY;BYDAY=MO;COUNT=10` | Ten Mondays, then it ends |
| `FREQ=WEEKLY;BYDAY=MO;UNTIL=20271231T000000Z` | Every Monday until the end of 2027 |

A rule can repeat as often as every minute (`FREQ=MINUTELY`, `FREQ=HOURLY;INTERVAL=4`), but not every second. A recurring task needs a `dueDate` or `scheduledDate` to count from.

A recurring task is **reset in place**: completing it moves its dates to the next occurrence and puts it back to `ToDo`, instead of creating a new task. There is no per-occurrence history, only `completionCount` and the last `completedAt`.

`repeatFrom` decides what the next date is counted from:

- **`Schedule`**: the calendar. "Every Monday" stays on Mondays whether or not you finished on time. Completing early doesn't drift the schedule, and completing late jumps to the next future occurrence rather than replaying missed ones.
- **`Completion`**: when you actually did it. "7 days after I last did it" counts from today. Rules shorter than a day count from the minute you completed it.

Other details:

- Rules of a day or longer compare whole days, so a late task jumps to the next day after today. Rules shorter than a day compare exact times: a late task jumps to the next slot after now. A task left alone for just under two years on an every-minute rule can no longer be caught up and returns 409.
- The next date keeps the time of day, and `dueDate` and `scheduledDate` move together, so the gap between them stays the same.
- `COUNT` is the number of occurrences left, including the current one. The stored rule is rewritten after each completion (`COUNT=3` becomes `COUNT=2`), and skipped occurrences use up the count too.
- When the series runs out (`COUNT` used up or `UNTIL` passed), completing the task makes it `Done`.
- Completing a recurring task also resets its subtasks, at any depth: `Done` and `InProgress` go back to `ToDo`, while `Cancelled` and `Backlog` stay as they are.
- There is no undo for a recurring completion, because the old dates are gone.
