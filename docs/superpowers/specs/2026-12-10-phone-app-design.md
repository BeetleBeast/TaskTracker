# Phone app (Android, Capacitor): design

Date: 2026-12-10. Status: approved 2026-12-10. Design notes: Phone V0.0.1 (with the mockup), Web V0.0.19, API V0.5.0.

## Why

TaskTracker is used on the desktop. On the phone you want three quick things:

1. **Update progress** on a task (pages read, money spent, and so on).
2. **Add a task** the moment you think of it, also when you are out.
3. **Check what is planned**: this week, and what is overdue.

The web app can do all three, but it is built for a big screen, and its installable version (PWA) is not meant to be the way onto the phone. The phone app is the main way onto the phone; the PWA stays but is no longer advertised.

The server is the desktop PC (Docker, reached over Tailscale). It is often off or out of reach when you are out, so adding a task has to work without it.

## Goals

- An Android app that opens straight onto the week, with progress and adding one tap away.
- Adding a task works with no server: it waits on the phone and is sent when the server answers again.
- New screens reach the phone without reinstalling: the app updates its screens from your own server.
- The full web app (Board, Map, Dashboard, task editing) is still reachable inside the app for everything else.
- The PWA install prompt disappears from the web app.

## Not in this version (non-goals)

- iOS (needs a Mac and a paid Apple account).
- The Play Store. The app is installed from an APK file.
- Reminders that fire while the app is closed (local notifications). A natural next phone version; see "Left open".
- Sharing text or links from other apps into TaskTracker ("Share to TaskTracker").
- Offline editing of existing tasks, or offline progress updates. Only adding works offline (decided).
- Sign-in. Sign-in stays off; only your tailnet devices can reach the server (as today).
- A cloud update service (Capgo cloud, Ionic Appflow). Nothing runs in the cloud.

## Anti-goals (a failure even if it works)

- A task typed while offline is lost, or silently sent twice.
- The app opens on a blank or broken screen when the PC is off.
- An update leaves the app unable to start.
- Using the phone feels like using the desktop site squeezed small.

## Constraints

- One UI codebase: the phone screens are Svelte code in `TaskTracker.Web`, like everything else (Shared/Architecture: "no UI code of its own beyond native bridges").
- The server is reachable only over Tailscale, at `https://tasks.beetlebeast.eu` (and the `ts.net` name). The phone needs Tailscale on to reach it.
- The API changes as little as possible: CORS configuration, a client key on new tasks (see "The outbox"), and serving the update files. Its contract is the OpenAPI document.
- Builds happen on the Windows PC. The APK needs the Android SDK and a JDK there.
- The user's real tasks are in the Docker database: no test may run against it, never `docker compose down -v`.

## Approaches considered (how the app gets its screens)

| Approach | Trade-off |
|---|---|
| 1. Screens packed into the app | Always opens, offline adding is reliable. Every web change needs a rebuilt APK and a reinstall. |
| 2. Screens loaded from the site each time | Updates with every Docker deploy. Offline it depends on a browser cache that may be gone: a blank screen just when you want to add something. Capacitor advises against it outside development. |
| **3. Packed in, plus updates over the air from your own server** (chosen by the user) | Opens offline like 1, updates without reinstalling like 2. One more moving part: an update channel on the server and a plugin in the app. |

Offline behaviour was chosen separately: **only adding works offline** (C), over "read-only offline" (A) and "everything offline with sync" (B).

## Design

### Parts

```
TaskTracker.Web  ── vite build (web) ─────────> wwwroot/          (site, PWA, as today)
                 └─ vite build --mode phone ──> phone bundle ──┬─> TaskTracker.Phone (packed into the APK)
                                                               └─> /app/app-update/<version>.zip + latest.json (in the image, outside wwwroot)
TaskTracker.Phone ── Capacitor Android project, the updater plugin, Preferences plugin, the "Add task" shortcut
```

- **Why outside `wwwroot`:** the web build empties `wwwroot` (`emptyOutDir`), and the service-worker plugin precaches every file in it, so browsers would download the zip and APK. The API serves `/app-update/*` from its own folder with its own static-files mapping, which also maps `.apk` to `application/vnd.android.package-archive` (ASP.NET Core has no mapping for it). The APK lives in a git-ignored host folder mounted read-only into that folder.

- **`TaskTracker.Phone/`** (new): the Capacitor project (`capacitor.config.ts`, `android/`, its own `package.json`). It has no UI code. `webDir` is the phone build.
- **Phone build mode** of the web app (`vite build --mode phone`): the same app with
  - the API base URL set to `https://<CUSTOM_HOST>` instead of same-origin. In Docker, `CUSTOM_HOST` reaches the build as a build argument (`build.args` in `docker-compose.yml`, `ARG` in the Dockerfile); compose only passes it at run time today. Locally, for the APK, from an env file or the same variable;
  - no service worker registration, no PWA manifest;
  - the phone screens as the start view.
  It is detected at build time (`import.meta.env.MODE === 'phone'`), not by sniffing the browser.
- **API configuration:** `Cors__AllowedOrigins__0=https://localhost` in `docker-compose.yml`, the origin the Capacitor Android WebView uses (Capacitor 6+ default). That covers the API calls. Static files are served before CORS runs, so `latest.json` gets no CORS headers: the app reads it with native HTTP (`CapacitorHttp.get`, called directly, without patching `fetch` globally), and the plugin downloads the zip natively. Sign-in being off, no cookies cross origins.

### Screens

Transient use: open, do one thing, close. Obvious controls, large targets (48 dp), the last choices remembered.

**Bottom bar, three tabs:** Week (start), Progress, All.

**Week** (the start screen)
- Header: "Today, Thu 10 Dec" and a status line: nothing when connected; "Offline · showing 14:32" when the server is out of reach; "2 tasks not sent yet" when the outbox is not empty (tap: the outbox list).
- An Overdue section (red), then Today, then the rest of this week day by day, each a short list of tasks (title, group marks, a thin progress bar if the task has a target). Days with nothing show one muted line, not an empty box.
- "No date" at the end, collapsed, with its count.
- Pull down to refresh. Swipe left or right, or the arrows in the header, to go a week on (online only, as on the desktop Dashboard).
- Tap a task: the existing task view (TaskView), full screen.
- Uses the same queries as the Dashboard week (`weekQueries`, `arrangeWeek`, `loadUndated`).

**Progress**
- The open tasks that have a `progressTarget`, soonest due first, then the rest by title. Each row: title, "120 of 300 pages", a bar.
- Tap a row: the **progress sheet** (below).

**Progress sheet** (bottom sheet, also opened from the bar on a Week row)
- Big number in the middle, `−` and `+` on each side (step 1; holding repeats and speeds up), the target and unit under it, and "Type a number" to type an exact value.
- "Save" sends `PATCH /api/tasks/{id}` with `progress` and `If-Match`. The sheet closes, the row's bar moves, the app's usual toast "Saved" with Undo.
- Needs the server: offline the sheet opens read-only with "Needs the server. Try again when you're connected."
- A changed-elsewhere answer (412/409) reloads the task and says "Changed on another device: now 130. Your 140 was not saved." with a "Use 140" button.

**Add** (floating `+` button on Week and Progress; also the app icon's long-press shortcut "Add task")
- Bottom sheet, keyboard open at once on the title.
- Under the title, chips: day (Today, Tomorrow, a date picker; none by default; it sets `scheduledDate`, a plan, the same as dragging a task onto a day on the Dashboard, so a passed day never turns it red as overdue), groups (from the last loaded groups), priority (none, normal, high). The last used groups are remembered.
- "Add" adds and closes; "Add another" keeps the sheet open. Both work offline.
- Online: `POST /api/tasks`, toast "Added". Offline (or the request fails): the task goes into the **outbox**, toast "Saved on the phone. It will be sent when the server is back."

**All**
- The existing web app (Dashboard, Board, Map, menus) as it is on a narrow screen today. Needs the server.

### The outbox (offline adding)

- Stored with `@capacitor/preferences` (survives app restarts and updates, not cleared under storage pressure like WebView storage can be).
- Each entry: a client key (a random UUID made when it is queued), the task fields, when it was queued, attempts, last error.
- Every add from the phone, online or not, goes through the same path with a client key, so there is one way of sending.
- Sent oldest first: when the app opens, when it comes back to the foreground, after any request succeeds, on pull to refresh, and every 60 seconds while open and not empty.
- **No duplicates, through a small API change:** `POST /api/tasks` accepts an optional `Idempotency-Key` header (a UUID).
  - The key is stored on the task (a nullable `ClientKey` column with a unique index on non-null values; in `schema.sql` and a new upgrade script).
  - A second `POST` with a key that already exists creates nothing and answers `200` with the existing task (and its `ETag`), whatever the body says.
  - Two racing requests with one key: the unique index decides, and the loser answers `200` with the winner's task.
  - Without the header nothing changes, so the web app and older clients are unaffected. The key is not part of the task's JSON.
  - Why not a lookup by title and time: the phone's clock and the server's wall-clock `createdAt` (time zone `Time:ZoneId`) can differ, and two queued tasks with the same title would match one server copy, so a task could be lost or sent twice.
- A 400 (for example, a group deleted meanwhile) is not retried: the entry stays in the outbox marked "Needs a look", and tapping it opens the add sheet filled in to fix and send again, or delete.
- The outbox list (from the Week status line) shows each entry with its state, and lets you delete one.
- Week shows outbox tasks in their day, marked "not sent yet", so what you just added is there.

### Offline reading

- The bundled app has no service worker. The Week and Progress screens keep their last loaded result (Preferences or localStorage), and show it with "Offline · showing <time>" when the server is out of reach. Week offline shows this week only, as on the desktop.
- The All tab shows the existing connection message offline.

### Updates over the air

- Plugin: **`@capgo/capacitor-updater`** in self-hosted, manual mode (`autoUpdate: false`), no Capgo account, and its statistics reporting switched off (`statsUrl: ""`) so nothing goes to Capgo's servers.
- **Version:** the build time in UTC, `yyyyMMdd.HHmm` (for example `20261210.1432`), stamped into the phone bundle at build. It can be ordered, unlike a content hash. The phone build makes it itself; the web build's service-worker hash is not used.
- **Server side:** the Docker build makes the phone bundle, zips it and places `<version>.zip` and `latest.json` in the image's `app-update` folder (see "Parts"). `latest.json`: `{ "version", "url", "checksum", "minNative" }`. `checksum` is in the format the chosen plugin version verifies (SHA-256 in current versions). `minNative` is the lowest native shell version that can run it.
- **Phone side:** on start the app calls `notifyAppReady()` first (so the plugin knows this bundle starts; a bundle that never does is rolled back to the last working one by the plugin). Then, if the server answers, it reads `latest.json`; if its version is **newer** than the running bundle's and `minNative` is met, it downloads the zip in the background and applies it the next time the app goes to the background or starts (`next`). No prompt. An APK built from newer code than the server's image keeps its own screens.
- If `minNative` is higher than the installed shell: a banner "A new version of the app needs installing" with a link to the APK (below).
- `About` (in the All tab's app menu) shows the shell version, the screens' version and "Check for updates".

### Installing the app

- `npm run android` in `TaskTracker.Phone` (or a script in `scripts/`) builds a release APK, signed with a keystore kept **outside the repository**. Losing that keystore means uninstalling and reinstalling the app (the outbox is lost then). The README says where to back it up.
- The APK is put where the server offers it for download (`/app-update/apk/TaskTracker.apk`), so the phone downloads it over Tailscale. Android asks once to allow installing from the browser.
- App id `eu.beetlebeast.tasktracker`, name "TaskTracker", the existing icon (adaptive icon from the maskable one).
- **The long-press shortcut "Add task"** is native work in this shell version: a static `shortcuts.xml` and an intent the app reads at start (or when resumed) to open the Add sheet. Neither Capacitor core nor the two plugins provide it. Adding it later would mean an APK reinstall, so it is built now.

### The hidden PWA

- Remove the "Install" section from the app menu (`AppPopover.svelte`) and the `beforeinstallprompt` handling (`state/install.svelte.ts`), with their tests.
- Keep the manifest and the service worker: the site still works offline read-only and can still be installed from the browser's own menu. Chrome's own install icon in the address bar stays; hiding it would mean dropping the manifest and offline use.

## Versions

Per component, as the design folder's rules ask (names to confirm):
- **Phone V0.0.1**: the Capacitor shell, install, updates, the "Add task" shortcut. Needs Web V0.0.19 and API V0.5.0.
- **Web V0.0.19**: phone build mode, the phone screens, the outbox, hiding the install section.
- **API V0.5.0**: the `Idempotency-Key` on `POST /api/tasks` (a schema change, so `upgrade-to-v0.5.0.sql`); Docker builds the phone bundle and serves `/app-update/*` and the APK; CORS for `https://localhost`.

## Calls made without asking (check these)

- The day chip sets `scheduledDate`, not `dueDate`.
- An API change for duplicate-free sending (`Idempotency-Key`), instead of keeping the API untouched.
- Update versions are build times and only move forward.
- The update files and APK are served by the API from a folder outside `wwwroot`.
- Android 10 as the lowest version; app id `eu.beetlebeast.tasktracker`.
- Rows on Week and Progress show the status glyph the web cards use; completing a task is in the task view, as on the web.

## Left to the builder

- Capacitor and plugin versions; Android min SDK (aim: Android 10).
- How the phone build mode is wired in `vite.config.ts`, and how the phone screens are organised in `src/`.
- The exact bottom-sheet and chip components, reusing the app's tokens and existing components where they fit (ProgressBar, GroupMark, TaskView, Toast).
- Whether the zip and APK are built in the Dockerfile or by a script, and how the APK reaches `wwwroot` (a mounted folder is fine).
- Tests: unit tests for the outbox (queue, order, the duplicate check, 400 handling) and the update check; the rest by hand on the phone.

## Left open (later phone versions)

- Reminders as local notifications while the app is closed (`@capacitor/local-notifications`, scheduled from `reminderTimes`). A native plugin, so one APK reinstall when added.
- "Share to TaskTracker" from other apps.
- iOS.
