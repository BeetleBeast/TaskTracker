# TaskTracker

A small task-tracking API. A task is anything someone intends to get done, so it works for code, errands or life admin alike. Tasks can nest (subtasks), carry tags, belong to groups (projects or areas, which nest too), and repeat on a schedule.

Built with ASP.NET Core (.NET 9), EF Core and SQL Server (SQL Express).

## Running it

You need the .NET 9 SDK and a local SQL Server (the default instance, `.`).

```powershell
sqlcmd -S . -E -i TaskTracker.Api\Data\schema.sql    # once: creates the TaskTracker database and its tables
dotnet run --project TaskTracker.Api
```

[`TaskTracker.Api/Data/schema.sql`](TaskTracker.Api/Data/schema.sql) is the whole database setup in one plain SQL file. You can also open it in SSMS or Azure Data Studio and run it there.

- API: `http://localhost:5167/api/tasks` and `http://localhost:5167/api/groups`
- Swagger UI (Development only): `http://localhost:5167/swagger`
- Ready-made requests: [`TaskTracker.Api/TaskTracker.Api.http`](TaskTracker.Api/TaskTracker.Api.http)

The connection string is `ConnectionStrings:TaskTracker` in `appsettings.json` (Windows authentication, database `TaskTracker`). Change it there, or override it with the environment variable `ConnectionStrings__TaskTracker`.

After changing the model, update `TaskTracker.Api/Data/schema.sql` to match. The tests build their databases from that file, so one that has drifted from the model fails them.

## Tests

```powershell
dotnet test
```

The unit tests need nothing else. The persistence and API tests talk to your local SQL Server (set `TASKTRACKER_SQL_SERVER` to use an instance other than the default `.`), each creating (from `TaskTracker.Api/Data/schema.sql`) and dropping its own throwaway database (`TaskTracker_Tests`, `TaskTracker_ApiTests_<guid>`). Your `TaskTracker` database is never touched.

## The task

| Field | Notes |
|---|---|
| `id` | Assigned by the server |
| `title` | Required, up to 200 characters |
| `description` | Optional, up to 4000 characters |
| `status` | `Backlog`, `ToDo`, `InProgress`, `Done`, `Cancelled` |
| `priority` | Optional, 1 to 10 |
| `tags` | Up to 20, each up to 50 characters; matched ignoring case |
| `groupIds` | Ids of the groups the task is in, up to 20 (see "Groups"). Returned sorted, and only the groups it was put in directly. |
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
| `GET /api/tasks` | List. Returns `{ "items": [...], "total": n }`, where `total` is how many tasks match in all, ignoring `limit` and `offset`. Filters: `status` (repeatable), `tag` (repeatable: `tag=home&tag=urgent` needs both), `groupId` (repeatable, needs all; includes subgroups, see "Groups"), `parentId`, `linkedTaskId`, `topLevel`, `dueFrom`, `dueTo` (whole days, inclusive), `search` (title text), `limit` (1 to 500, default 100), `offset`. Soonest due first; undated last. |
| `GET /api/tasks/{id}` | One task, or 404 |
| `POST /api/tasks` | Create (201 with a `Location` header). New tasks start as `ToDo` or `Backlog`. |
| `PUT /api/tasks/{id}` | Replace every editable field. Anything left out is cleared. Cannot set `Done`, and a task that is already `Done` cannot be updated (409). |
| `DELETE /api/tasks/{id}` | 204, or 409 while the task has subtasks or other tasks link to it. Its group memberships go with it. |
| `PUT /api/tasks/{id}/groups` | Replace which groups the task is in, **Done tasks included**. Body `{ "groupIds": [1, 2] }`; an empty list clears them. Nothing else changes, not even `updatedAt`. 404 for an unknown task, 400 for an unknown group. |
| `POST /api/tasks/{id}/complete` | Complete the task (see below), or 409 if it is already `Done` or `Cancelled`, or still has open subtasks |

Invalid requests get a 400 listing each problem by field. A `parentId` must point at an existing task that is not `Done`, and cannot create a loop. A `linkedTaskId` must point at an existing task other than the task itself. Every id in `groupIds` must be an existing group.

## Subtasks and finishing a parent

A parent cannot be completed until every subtask is `Done` or `Cancelled`; otherwise `complete` returns 409 and names the open ones. A `Cancelled` subtask was dropped on purpose, so it does not block. `Backlog`, `ToDo` and `InProgress` subtasks do. This applies to repeating parents too.

## Done is final

A `Done` task cannot be edited or reopened, so the record of what was finished stays true. If it turns out the work was not really finished, create a new task and point `linkedTaskId` at the original:

1. Task 1 "Fix the leak" is completed.
2. The leak is still there. Create task 2 with `"linkedTaskId": 1`.
3. `GET /api/tasks?linkedTaskId=1` lists the follow-ups of task 1.

The link lives on the new task and points back, so the `Done` task is never touched. A task that other tasks link to cannot be deleted until they are.

## Groups

A group is a project or a general direction: `TaskTracker`, `coding`, `home`. A task can be in several groups at once, and groups nest through `parentId`, so `TaskTracker` can sit inside `coding`.

| Field | Notes |
|---|---|
| `id` | Assigned by the server |
| `name` | Required, up to 100 characters. Unique among the groups with the same parent, ignoring case (409 otherwise); the same name is fine under different parents |
| `description` | Optional, up to 500 characters |
| `color` | Optional, `#rrggbb` (stored in lower case), for a UI |
| `archived` | `false` by default. Hides a group you are done with without deleting it; its tasks stay in it |
| `parentId` | Nests the group inside another. Must exist, cannot be the group itself or one of its own subgroups |
| `taskCount` | Maintained by the server: tasks directly in this group (not those only in a subgroup) |

| | |
|---|---|
| `GET /api/groups` | Every group as a flat list ordered by name (build the tree from `parentId`). `archived=false` hides archived groups, `archived=true` shows only them. |
| `GET /api/groups/{id}` | One group, or 404 |
| `POST /api/groups` | Create (201 with a `Location` header) |
| `PUT /api/groups/{id}` | Replace every editable field. Anything left out is cleared (`archived` goes back to `false`). |
| `DELETE /api/groups/{id}` | 204, or 409 while the group has subgroups or tasks. Archive it instead if you only want it out of the way. |

How tasks and groups fit together:

- A task is put in groups with `groupIds` on create and `PUT`, like any other field: a `PUT` that leaves it out takes the task out of all groups. Duplicates are merged and an unknown id is a 400 on `GroupIds`.
- **Nesting counts.** A task in `TaskTracker` is also in `coding`. `GET /api/tasks?groupId=<coding>` returns tasks in `coding` or in any group below it, at any depth, and `total` counts the same tasks. `groupIds` on a task only lists where it was put, so list just the most specific group.
- Several `groupId` values must all match: `groupId=1&groupId=2` returns tasks in both (each one counting its subgroups).
- **Subtasks do not inherit** their parent's groups. Put each in the groups it belongs to.
- **Done tasks can change groups.** A `Done` task cannot be edited (409), but which groups it is filed under is organisation, not the finished work, so `PUT /api/tasks/{id}/groups` works on any task and leaves `updatedAt` alone.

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

- Rules of a day or longer compare whole days, so a late task jumps to the next day after today. Rules shorter than a day compare exact times: a late task jumps to the next slot after now. A task left alone for just under two years on an every-minute rule can no longer be caught up and returns 409. That cap, and a time limit per request, are configurable (see "Deployment / security").
- The next date keeps the time of day, and `dueDate` and `scheduledDate` move together, so the gap between them stays the same.
- `COUNT` is the number of occurrences left, including the current one. The stored rule is rewritten after each completion (`COUNT=3` becomes `COUNT=2`), and skipped occurrences use up the count too.
- When the series runs out (`COUNT` used up or `UNTIL` passed), completing the task makes it `Done`.
- Completing a recurring task also resets its subtasks, at any depth: `Done` and `InProgress` go back to `ToDo`, while `Cancelled` and `Backlog` stay as they are.
- There is no undo for a recurring completion, because the old dates are gone.

## Deployment / security

Out of the box the API is meant for one person on their own machine: open to anyone who can reach it, no cross-origin access, no rate limit. Everything below is opt-in through configuration, so local development and the tests are unchanged. Settings go in `appsettings.json`/`appsettings.Production.json` or, better for anything secret, in environment variables (`Section__Key`, with a double underscore).

| Setting | Default | What it does |
|---|---|---|
| `Auth:ApiKeys` | none (API open) | API keys accepted in the `X-Api-Key` header |
| `Cors:AllowedOrigins` | none (no cross-origin) | Browser origins allowed to call the API |
| `AllowedHosts` | `localhost` (`*` in Development) | Host names the server answers to |
| `RateLimiting:Enabled` | `false` | Per-client request limit |
| `Recurrence:MaxOccurrencesScanned` | `1000000` | Most occurrences one `complete` may scan |
| `Recurrence:ScanTimeBudgetMs` | `10000` | Longest one `complete` may spend scanning (`0` = no limit) |
| `Time:ZoneId` | server's local zone | Time zone that decides what "today" is |

Always put the API behind HTTPS, either terminated by a reverse proxy or by Kestrel. The code lives in [`TaskTracker.Api/Hardening`](TaskTracker.Api/Hardening); `Program.cs` only calls `AddApiHardening()` and `UseApiHardening()`.

### API key

Set one or more keys and every request must send one:

```powershell
$env:Auth__ApiKeys = "a-long-random-key"                 # one key
$env:Auth__ApiKeys = "current-key,next-key"              # several, comma-separated (handy to rotate keys)
# or, in appsettings: "Auth": { "ApiKeys": [ "key-1", "key-2" ] }
```

```powershell
curl -H "X-Api-Key: a-long-random-key" http://localhost:5167/api/tasks
```

- Generate a key with, for example, `[Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))`. Keep real keys out of the repository: use environment variables, user-secrets (`dotnet user-secrets set "Auth:ApiKeys:0" "..."`) or your host's secret store. Never put one in a committed `appsettings*.json`.
- A missing or wrong key gets `401` (`application/problem+json`). Keys are compared in constant time and held only as hashes.
- With no key configured the API stays open and logs a warning at startup, so it is hard to expose one by accident without noticing.
- It is an authentication handler plus a fallback authorization policy, so a new endpoint is protected by default. `/health` and `/openapi` stay reachable without a key. Swagger UI (Development only) is served without one too, and when keys are configured the OpenAPI document declares an `ApiKey` security scheme, so the **Authorize** button in Swagger UI sends the header for you.
- An API key identifies a deployment or client, not a person. It is not per-user authentication.

### CORS and hosts

- `Cors:AllowedOrigins` is a list of origins such as `https://app.example.com` (`Cors__AllowedOrigins=https://app.example.com,https://admin.example.com`). Empty means no cross-origin call is allowed. `*` allows every origin and is logged as a warning. Preflight requests are answered before authentication, since a browser sends no key with them.
- `AllowedHosts` is `localhost` in `appsettings.json` and `*` only in `appsettings.Development.json`. In production set it to the host name clients use (`AllowedHosts=api.example.com`, several separated by `;`), or requests get `400 Invalid Host`. A `*` outside Development is logged as a warning.

### Rate limiting

Off by default. Turn it on with a limit per client (remote IP address) and window:

```
RateLimiting__Enabled=true
RateLimiting__PermitLimit=600        # requests per client per window (default 600)
RateLimiting__WindowSeconds=60       # window length (default 60)
RateLimiting__Mode=Fixed             # or Sliding
RateLimiting__SegmentsPerWindow=6    # Sliding only
RateLimiting__QueueLimit=0           # requests allowed to wait for the next window (default: reject at once)
```

A rejected request gets `429` as `application/problem+json` with a `Retry-After` header. The limiter runs before authentication, so guessing API keys is throttled too. Behind a reverse proxy the remote address is the proxy's unless you honour its forwarded headers: set `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true` (and make sure only your proxy can reach the app), or every client shares one limit.

### Recurrence limits

Finding the next date of a repeating task means stepping through its occurrences, which is cheap for normal rules but expensive for an every-minute rule left alone for a long time. Two limits keep one `complete` request from running away:

- `Recurrence:MaxOccurrencesScanned` (default 1,000,000, enough for the documented every-minute task left for just under two years).
- `Recurrence:ScanTimeBudgetMs` (default 10,000), and the scan also stops when the client disconnects.

A task that hits a limit gets `409` and is left untouched. On an exposed API, lower them to what you want to allow (for example `Recurrence__MaxOccurrencesScanned=50000`, about five weeks of every-minute catch-up, and `Recurrence__ScanTimeBudgetMs=2000`).

### Time zone

The server decides what "today" is for recurrence, overdue checks and timestamps. By default that is the machine's local zone, so a container running in UTC shifts those dates from what you expect. Pin it:

```
Time__ZoneId=Europe/Brussels
```

Either an IANA id (`Europe/Brussels`) or a Windows id (`Romance Standard Time`) works, and daylight saving follows the zone. An unknown id stops the app at startup. Slim Linux images need the `tzdata` package (and ICU, so not `InvariantGlobalization`) for zones to be found. Stored dates are still wall-clock values with no offset, so changing the zone of a database that already holds tasks reinterprets them: pick the zone once and keep it.
