# TaskTracker

A small task-tracking API. A task is anything someone intends to get done, so it works for code, errands or life admin alike. Tasks can nest (subtasks), carry tags, belong to groups (projects or areas, which nest too), aim at milestones (a release, an event day, a deadline), repeat on a schedule, remind you ahead of time, track progress towards a measure, and say who they are for.

Built with ASP.NET Core (.NET 9), EF Core and SQL Server (SQL Express).

> **Want the simple version?** The [`simple-API`](https://github.com/BeetleBeast/TaskTracker/tree/simple-API) branch (also tagged [`v0.0.3-simple`](https://github.com/BeetleBeast/TaskTracker/releases/tag/v0.0.3-simple)) is the API as it was before ETags and `If-Match`, `PATCH`, the extra list filters and sorting, API-key auth/CORS/rate limiting and the service-layer refactor. It is a frozen snapshot: it does not receive the changes made on `master`.

## Running it

On a machine that is already set up:

```powershell
dotnet run --project TaskTracker.Api
```

### Setting up another machine

You need git, the .NET 9 SDK, SQL Server (Express is enough) with `sqlcmd`, and for the web app Node.js 22 (22.12 or newer) or 24. Run the commands from the repository folder.

**1. Find your SQL Server's name.** Look in Windows Services: "SQL Server (SQLEXPRESS)" means the server is `.\SQLEXPRESS`, "SQL Server (MSSQLSERVER)" means it is `.`. The commands below use `.\SQLEXPRESS`.

**2. Set up the database.** A new one:

```powershell
sqlcmd -S .\SQLEXPRESS -E -b -i TaskTracker.Api\Data\schema.sql
```

One that already exists, from an older version or copied from another machine: `schema.sql` doesn't upgrade it. Back it up, then run all the upgrade scripts in this order:

```powershell
sqlcmd -S .\SQLEXPRESS -E -b -i TaskTracker.Api\Data\upgrade-to-v0.1.0.sql
sqlcmd -S .\SQLEXPRESS -E -b -i TaskTracker.Api\Data\upgrade-to-v0.2.0.sql
sqlcmd -S .\SQLEXPRESS -E -b -i TaskTracker.Api\Data\upgrade-to-v0.3.0.sql
sqlcmd -S .\SQLEXPRESS -E -b -i TaskTracker.Api\Data\upgrade-to-v0.4.0.sql
sqlcmd -S .\SQLEXPRESS -E -b -i TaskTracker.Api\Data\upgrade-to-v0.5.0.sql
sqlcmd -S .\SQLEXPRESS -E -b -i TaskTracker.Api\Data\upgrade-to-v0.6.0.sql
sqlcmd -S .\SQLEXPRESS -E -b -i TaskTracker.Api\Data\upgrade-to-v0.7.0.sql
sqlcmd -S .\SQLEXPRESS -E -b -i TaskTracker.Api\Data\upgrade-to-v0.8.0.sql
```

Each only adds what is missing and leaves your data as it is, so running one the database already has is harmless. They work on any database from V0.0.4 on. If a newer `sqlcmd` refuses the server's certificate, add `-C`.

**3. Tell the API where the database is.** `TaskTracker.Api/appsettings.json` says `Server=.` (Windows authentication, database `TaskTracker`). If your server has another name, don't edit that file; keep your own connection string in .NET user secrets, which live outside the repository:

```powershell
dotnet user-secrets set "ConnectionStrings:TaskTracker" "Server=.\SQLEXPRESS;Database=TaskTracker;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True" --project TaskTracker.Api
```

- User secrets are read only in the Development environment, which is what `dotnet run` uses. A published app needs the environment variable `ConnectionStrings__TaskTracker` or its own settings file.
- That environment variable, when set, wins over user secrets. Setting it as a Windows user variable is not enough by itself: terminals (and editors) that were already open don't see it until they are restarted.

**4. Start the API** and open `http://localhost:5167/health`. It should say `Healthy`.

```powershell
dotnet run --project TaskTracker.Api
```

**5. Start the web app**, in a second terminal:

```powershell
cd TaskTracker.Web
npm install
npm run dev      # then open http://localhost:5173
```

Or run `npm run build` once and restart the API, which then serves the app itself at `http://localhost:5167`.

**6. Only for running the tests:** they don't read the connection string. With a server other than `.`, set `$env:TASKTRACKER_SQL_SERVER = '.\SQLEXPRESS'` before `dotnet test`.

**If something is wrong:**

| What you see | What to check |
|---|---|
| "TaskTracker can't reach its database" (or `/health` says `Unhealthy`) | SQL Server is running, the server name in the connection string, and that the database exists (step 2). Restart the API after changing the connection string. After starting SQL Server, the API can take up to a minute to notice. |
| "Can't reach the TaskTracker server" | The API is running (step 4). |
| Tasks fail to load and `/health` says `schema` is `Unhealthy` | The database is a version behind. The API's window says which tables or columns are missing and which upgrade script to run (step 2). |

### Running it in Docker, over HTTPS with Tailscale

[`docker-compose.yml`](docker-compose.yml) runs SQL Server, the API with the built web app, Caddy (the HTTPS front) and a Tailscale device named `tasks`. The app is then at `https://tasks.<your-tailnet>.ts.net` and at your own domain (see "Your own domain" below), reachable only by devices on your tailnet. No port is opened, and sign-in is off until you turn it on (see "Accounts in Docker").

You need Docker Desktop, Tailscale signed in on this PC, and an x86-64 machine (the SQL Server image has no ARM build).

**1. Allow certificates.** In the Tailscale admin console, DNS page: turn on MagicDNS, then HTTPS certificates. The name `tasks.<your-tailnet>.ts.net` is then listed in public certificate logs.

**2. Write the settings, sign in and start.**

```powershell
.\scripts\new-env.ps1                 # writes .env: database password, host name, time zone
# Add the CUSTOM_HOST and ACME_DNS_* lines to .env now (see "Your own domain"); compose refuses to start without them.
docker compose up -d --build app      # the database and the app, not Tailscale yet
docker compose run --rm --no-deps --entrypoint sh tailscale -c 'tailscaled --tun=userspace-networking --statedir=/var/lib/tailscale >/tmp/tailscaled.log 2>&1 & sleep 3; tailscale up --hostname=tasks --accept-dns=false'
docker compose up -d                  # once the command above says Success
```

The third command shows a sign-in link and waits until you have used it. (The `tailscale` service itself only waits 60 seconds before it restarts with a new link.) Instead of the link you can create a one-time auth key in the console, add `TS_AUTHKEY=...` to `.env` and run only `docker compose up -d --build`. Starting the SQL Server container accepts Microsoft's licence for the Express edition.

**3. Check it.** `docker compose exec tailscale tailscale status` must show `tasks`. Then open `https://tasks.<your-tailnet>.ts.net/health`. The first time takes up to a minute while the certificate is issued.

If it shows `tasks-1`, another device has the name. Remove that one in the console, run `docker compose down`, then `docker volume rm tasktracker_tailscale-state`, and sign in again from step 2 (with a new auth key if you used one).

**4. In the console, choose "Disable key expiry" for `tasks`.** Otherwise it signs out after 180 days and the app disappears. A device that signs in anew needs this again.

**5. Bring your tasks over** (optional), from SQL Server on this PC. Stop a running `dotnet run` first.

```powershell
.\scripts\move-data-to-docker.ps1                          # from .\SQLEXPRESS, database TaskTracker
.\scripts\move-data-to-docker.ps1 -SourceServer .          # another server
```

It only reads the source, and refuses if the Docker database already has anything in it (`-Force` replaces it).

**6.** In Docker Desktop's settings, turn on "Start Docker Desktop when you sign in". The app is there only while this PC is on and Docker runs.

**After pulling a new version:** `docker compose up -d --build`. New upgrade scripts run by themselves at the start, so back up first.

**Take care:**

- `docker compose down -v` deletes every task. Without `-v` the data stays.
- The containers start again whenever Docker starts. To keep the app off, use `docker compose down`.
- After moving your tasks, `dotnet run` still uses the old database on this PC. The two drift apart: use the Docker one.
- Set up [backups](#backups). Without them the database volume is the only copy.
- Keep `.env`. The database keeps the password it was first started with.

### Accounts in Docker

With accounts on, everyone signs in and has a list of their own: tasks, groups, milestones and calendar feed. Nobody sees another account's unless a group is shared with them (see "Shared projects"), and two people can use the same names. `.env` takes two settings:

```
ACCOUNTS_ENABLED=true
API_KEYS=you@example.com=<a long random key>
```

`API_KEYS` is only for scripts. Each entry names the account the key works for (`email=key`, several separated by commas); with accounts on, a key without an email is refused. Leave it out if nothing uses a key.

**Switching on, the first time.** Everything you have becomes your account's, with no moment in which the app runs without an owner for new tasks:

```powershell
.\scripts\backup-db.ps1
docker compose up -d --build                 # the new version, accounts still off
# add ACCOUNTS_ENABLED=true (and API_KEYS) to .env
docker compose stop app
Read-Host -MaskInput 'Password (12 characters or more)' | docker compose run --rm -T app create-user you@example.com --own-existing
docker compose up -d
```

Then sign in on the web and on the phone.

**Switching back off** is meant for a problem while switching on, before anyone else has an account. With accounts off there is no sign-in: whoever reaches the server sees and changes every account's tasks together, and every calendar address shows all of them.

1. If others have accounts, first remove their access to the server: take away the share of the `tasks` device in the Tailscale admin console. That also stops their calendar subscription.
2. Set `ACCOUNTS_ENABLED=false`, empty `API_KEYS`, and `docker compose up -d`.
3. While off, leave other people's tasks and groups alone: whatever you link to them stays linked. Making or deleting a calendar address removes everyone's.

What you add while off has no owner. After switching on again, take it back with `docker compose run --rm -T app adopt-rows you@example.com`.

**Managing accounts.** Run these with `docker compose run --rm -T app <command>`; a password is read from standard input, as above. `help`, or a command that doesn't exist, prints this list.

| Command | What it does |
|---|---|
| `create-user <email>` | A new account with an empty list |
| `create-user <email> --own-existing` | A new account that gets everything that has no owner |
| `create-user <email> --username <name>` | A new account with its username already chosen (can be combined with `--own-existing`). Refused, with no account made, when the name is taken or not allowed |
| `adopt-rows <email>` | Gives an existing account everything that has no owner |
| `reset-password <email>` | A new password; the account is signed out everywhere |
| `disable-user <email>` | Browsers, phones, API keys and the calendar address stop at once; nothing is deleted. The people in projects it owns keep working in them |
| `enable-user <email>` | Lets it back in |
| `delete-user <email>` | Says what would be deleted; add `--yes` to delete the account with all its tasks, for good. Refused while it owns a project that others are in |
| `list-projects <email>` | The shared projects the account owns, with their ids and members |
| `hand-over <owner-email> <group-id> <new-owner-email>` | Gives a shared project to one of its members, also when the owner is disabled |

Anyone you invite also needs to reach the server: share the `tasks` device with them from the Tailscale admin console. They can change their own password under the account icon.

**Sign-up with approval.** Instead of making accounts yourself, you can let people ask for one. Name your own account in `.env` and `docker compose up -d`:

```
ADMIN_EMAIL=you@example.com
```

The sign-in screen then has **Create an account** (email, username, password). The account can do nothing until you approve it: the menu button at the top right shows how many are waiting, and **Waiting for approval** in its menu lists them with **Approve** and **Decline**. Declining deletes the request. Nothing is sent by email, so tell them yourself. At most 10 requests wait at once. `enable-user <email>` also approves a waiting account, and `delete-user <email> --yes` also declines it.

Only you can approve, and only signed in (browser or phone), not with an API key. With `ADMIN_EMAIL` empty, or naming no active account, there is no sign-up. People still need the `tasks` device shared with them in Tailscale to reach the screen. Someone on that screen can find out whether an email already has an account.

The keys that sign the session cookies are kept in the `app-keys` volume, so a rebuild signs nobody out.

### Shared projects

With accounts on, you can share a group with other people who have an account on your server. What is shared is the group, its subgroups, the tasks in them with their subtasks, their milestones, notes and links. Everything else stays yours.

**Sharing.** Everyone who shares needs a username (account icon → Username): 3 to 30 letters, digits, dot, dash or underscore. It is what others see; your email is never shown, and you still sign in with it. Then open the group, and under **People** type two or more letters of their username, pick them from the list and add them. You can also add people while creating a group, in the **People** box of the Add group form. That search is open to everyone who is signed in, so people with an account on your server can find each other's usernames; it never shows an email.

| | Owner | Co-owner | Member |
|---|---|---|---|
| Add, edit, move, complete, cancel tasks and subtasks; notes and links | yes | yes | yes |
| Move a task between the project's groups and milestones | yes | yes | yes |
| File a shared task in a private group of their own | yes | yes | yes |
| Delete a task | yes | yes | no |
| Create, edit, delete groups and milestones inside the project | yes | yes | no |
| Add or remove members | yes | yes | no |
| Add or remove co-owners | yes | no | no |
| Delete the project itself, or hand it over | yes | no | no |

A co-owner can rename and recolour the shared group itself, but not move or delete it.

**What stays private.** A shared task can depend on things of yours that are not shared: a blocker, a parent, a linked task, a milestone, another group. Others see that there is something and nothing about what ("a private task"), and saving the task leaves it in place. A milestone with private open tasks can only be reached by the project's owner.

**Filing.** You can put a shared task in a private group of your own, one that you share with nobody. Only you see that. Moving the task inside the project does not undo it.

**Rules.**

- A group cannot be shared while it is inside a shared project or has one inside it.
- A shared task stays in its project, and your own tasks cannot be moved into someone else's. To bring one over, add it anew in the project.
- Manual order places a task only next to tasks of the same owner.
- A copy of a shared task is made in the same project. Import always goes into your own list.

**Seeing changes.** A change shows on the other screens within a second or two: each open app keeps a connection on which the server says that something it can see changed, and the app reads again, but not while you are typing, dragging or have a window open (then as soon as you are done). Somebody who cannot see the change is told nothing. The apps also read again every minute while visible and when you come back to them, which is how changes made by the account commands show.

**Leaving and removing.** Anyone but the owner can leave from the group's window; the owner and co-owners can remove people. The project is gone for them at the next read, with what they filed its tasks under. A task still waiting on their phone for that project is not sent: it is listed for them to deal with.

**Handing over.** The owner can make a member the owner (**Make owner**), and stays on as co-owner. The group, its subgroups, tasks and milestones become the new owner's, and every connection to the old owner's other things is cut: other groups, blockers, links, parents and milestones outside the project. Nothing is deleted. It is refused while the new owner has a top-level group of the same name, or while one of its tasks is also in another shared project of yours.

### Backups

```powershell
.\scripts\backup-db.ps1              # one backup now, into S:\TaskTracker-backups (-Folder changes it)
.\scripts\backup-db.ps1 -Install     # schedule it
```

The schedule runs daily at 12:00 (`-At` changes it) and 5 minutes after you sign in; a run missed while the PC was off happens later. A backup is made only when something in the database changed since the last one. The newest 30 are kept (`-Keep`), and only files named `TaskTracker-auto-*` are ever removed. `-CopyTo <folder>` also keeps a second copy; if that disk is away, the backup is still made and gets copied next time. A failed run shows a Windows notification, and every run is noted in `backup.log` next to the backups.

The task runs this script from this folder, so run `-Install` again if you move the repository. To stop it: `Unregister-ScheduledTask 'TaskTracker backup'`.

**Restoring** replaces everything in the database with the backup:

```powershell
docker compose stop app
docker compose cp S:\TaskTracker-backups\TaskTracker-auto-<date>.bak db:/var/opt/mssql/data/restore.bak
docker compose exec -u 0 db chmod 644 /var/opt/mssql/data/restore.bak
docker compose exec db bash -c 'SQLCMDPASSWORD="$MSSQL_SA_PASSWORD" /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b -Q "RESTORE DATABASE TaskTracker FROM DISK = N''/var/opt/mssql/data/restore.bak'' WITH REPLACE, CHECKSUM"'
docker compose up -d
```

### Your own domain

The same app answers at `https://tasks.beetlebeast.eu`, still only for devices on your tailnet. Tailscale only issues certificates for `ts.net` names, so Caddy ([`deploy/Caddyfile`](deploy/Caddyfile), built with the acme-dns plugin in [`deploy/caddy/Dockerfile`](deploy/caddy/Dockerfile)) gets a Let's Encrypt certificate for the domain. The domain's DNS at Strato has no API, so the proof goes through [acme-dns](https://github.com/joohoi/acme-dns): one CNAME at Strato hands that single name to it.

**1. A record at Strato:** `tasks` → the `tasks` device's tailnet address (`docker compose exec tailscale tailscale ip -4`). Only devices on the tailnet can reach that address. It stays the same while the `tasks` device keeps its state volume.

**2. Register with acme-dns** (no account, nothing personal is sent):

```powershell
curl.exe -X POST https://auth.acme-dns.io/register
```

**3. CNAME at Strato:** `_acme-challenge.tasks` → the `fulldomain` from the answer. Check it over HTTPS, because a home resolver may intercept plain DNS lookups: `Invoke-RestMethod "https://cloudflare-dns.com/dns-query?name=_acme-challenge.tasks.beetlebeast.eu&type=CNAME" -Headers @{accept="application/dns-json"}`.

**4. Add to `.env`** (plain `KEY=value`, no quotes; `new-env.ps1` leaves an existing `.env` alone, so write these by hand):

```
CUSTOM_HOST=tasks.beetlebeast.eu
ACME_DNS_SERVER_URL=https://auth.acme-dns.io
ACME_DNS_USERNAME=<username from the answer>
ACME_DNS_PASSWORD=<password from the answer>
ACME_DNS_SUBDOMAIN=<subdomain from the answer>
```

**5. `docker compose up -d --build`.** The first start takes about 10 seconds to get the certificate (`docker compose logs caddy`). Then open `https://tasks.beetlebeast.eu/health` with Tailscale on; with Tailscale off it must not open.

How it fits: Tailscale passes every connection on port 443 of the tailnet to Caddy (`deploy/tailscale-serve.json`), Caddy ends the HTTPS for both names and forwards to the app. The app sees Caddy's address as the client address, not the device's, so the sign-in throttle and rate limit count all tailnet devices together. Caddy keeps its certificates in the `caddy-data` volume and renews them by itself; `docker compose down -v` deletes that too.

### Where things are

[`TaskTracker.Api/Data/schema.sql`](TaskTracker.Api/Data/schema.sql) is the whole database setup in one plain SQL file. You can also open it (and the upgrade scripts next to it) in SSMS or Azure Data Studio and run them there.

- API: `http://localhost:5167/api/tasks`, `http://localhost:5167/api/groups` and `http://localhost:5167/api/milestones`
- Health: `http://localhost:5167/health` and `http://localhost:5167/health/live` (see "Errors and health")
- Swagger UI (Development only): `http://localhost:5167/swagger`
- Ready-made requests: [`TaskTracker.Api/TaskTracker.Api.http`](TaskTracker.Api/TaskTracker.Api.http)

After changing the model, update `TaskTracker.Api/Data/schema.sql` to match. The tests build their databases from that file, so one that has drifted from the model fails them.

## Tests

```powershell
dotnet test
```

The unit tests need nothing else. The persistence and API tests talk to your local SQL Server (set `TASKTRACKER_SQL_SERVER` to use an instance other than the default `.`), each creating (from `TaskTracker.Api/Data/schema.sql`) and dropping its own throwaway database (`TaskTracker_Tests`, `TaskTracker_ApiTests_<guid>`). Your `TaskTracker` database is never touched.

The concurrency tests (`ConcurrencyApiTests`) make requests race for real: an EF interceptor (`SaveGate`) holds each one just before it saves until all of them have done their reads, then lets them go together.

## Web app

`TaskTracker.Web` is a Svelte app that the API serves from `TaskTracker.Api/wwwroot/` (generated, not committed). For now it is a first screen that proves the chain: sign in, keep the session cookie, and make a real API call ("TaskTracker: N tasks").

Developing: start the API (`dotnet run --project TaskTracker.Api`), then in `TaskTracker.Web` run `npm install` once and `npm run dev`. The dev server proxies `/api` and `/health` to the API on `http://localhost:5167`.

Building: `npm run build` in `TaskTracker.Web` writes the app into `TaskTracker.Api/wwwroot/`, and the API serves it at `/` the next time it starts. Run `npm test` and `npm run check` for the tests and type checks.

An existing database needs the account tables and the `OwnerId` columns first, which [`upgrade-to-v0.2.0.sql`](TaskTracker.Api/Data/upgrade-to-v0.2.0.sql) adds (see "Setting up another machine"). A new database from `schema.sql` already has them.

Accounts are off until you set `Auth:Accounts:Enabled=true`, and the API stays open as before. Create an account with the command below. It reads the password (at least 12 characters) from standard input, never from an argument:

```powershell
dotnet run --project TaskTracker.Api -- create-user you@example.com
dotnet run --project TaskTracker.Api -- create-user you@example.com --own-existing   # also give this account everything that has no owner yet
dotnet run --project TaskTracker.Api -- create-user you@example.com --username anna   # with the username chosen at once
```

The other account commands (`reset-password`, `disable-user`, `enable-user`, `delete-user`) are listed under "Accounts in Docker". Each account has a list of its own, and tasks, groups and milestones without an owner are seen by nobody while accounts are on; the log says at start how many there are. Five wrong passwords lock an account for 5 minutes.

Sign-in is `POST /api/account/login?useCookies=true` with `{ "email", "password" }`, and `POST /api/account/logout` signs out. `POST /api/account/manage/info` with `{ "oldPassword", "newPassword" }` changes the password, as "Change password" in the menu at the top right does. The session cookie is `tt_session` (`HttpOnly`, `Secure`, `SameSite=Strict`, 30 days, sliding), so use HTTPS: `dotnet run --project TaskTracker.Api --launch-profile https` serves `https://localhost:7025/`. A failed call is `401` `application/problem+json`, never a redirect. Only `login`, `logout`, `manage/info` and `device` exist under `/api/account`.

The phone app can't use that cookie, so it signs in with `POST /api/account/device` `{ "email", "password" }`, gets a token and sends it as `Authorization: Bearer <token>`; `DELETE /api/account/device` ends that one sign-in. Only the token's hash is stored. It stops working when unused for 90 days, or when the account's password changes or the account is disabled.

## The phone app

`TaskTracker.Phone` is an Android app (Capacitor) for the three things done on the phone: checking the week, updating progress and adding a task. It opens on the Week; Progress lists the open tasks with a target; All is the full web app. Adding works without the server: the task waits on the phone, is sent once the server answers, and is created only once however often that is retried (the `Idempotency-Key` header, see "Sending a task once"). The Week and Progress show the copy read last when the server can't be reached; changing progress needs the server. A long press on the app icon offers **Add task**. The round **+** on every screen starts on a new task; the switch at its top turns it into Add group or Add milestone, and those two need the server.

With accounts on, the app asks you to sign in once. A task still waiting to be sent belongs to the account that added it: it is not sent or shown while someone else is signed in, and signing out with tasks waiting asks first.

The screens are `TaskTracker.Web` built in phone mode (`npm run build:phone`, into `TaskTracker.Phone/www`); the code is under `TaskTracker.Web/src/phone/`.

**What you need:** Node 24 or later (the Capacitor CLI asks for it), JDK 21 and Android Studio (for the Android SDK; `ANDROID_HOME`, or its default `%LOCALAPPDATA%\Android\Sdk`).

**The signing key, once.** Android only installs an update signed with the same key as the app already on the phone. Make the key, and choose its password at the prompt:

```powershell
keytool -genkeypair -v -keystore TaskTracker.Phone\android\tasktracker-release.jks -alias tasktracker -keyalg RSA -keysize 4096 -validity 10000 -dname "CN=TaskTracker"
Set-Content TaskTracker.Phone\android\keystore.properties "storeFile=tasktracker-release.jks`nkeyAlias=tasktracker"
```

Both files are git-ignored, and the password is never written to a file: the build reads it from `TASKTRACKER_KEYSTORE_PASSWORD`. **Back up the `.jks` and its password somewhere other than this PC.** Without them a new APK can't be installed over the old one: the app has to be uninstalled first, which loses any task still waiting on the phone.

The app is left out of Android backups and phone-to-phone transfers, so its sign-in token never leaves the phone. On a new phone, sign in again, after any task still waiting on the old one has been sent.

**Building the APK:**

```powershell
$env:TASKTRACKER_KEYSTORE_PASSWORD = ConvertFrom-SecureString (Read-Host 'Keystore password' -AsSecureString) -AsPlainText
.\scripts\build-phone.ps1
```

[`scripts/build-phone.ps1`](scripts/build-phone.ps1) builds the screens for `https://<CUSTOM_HOST>` (from `.env`; `-ApiBase` picks another address), copies them into the Android project, builds the signed release, checks the signature and puts it in `phone-release/TaskTracker.apk`. The server offers that file at `/app-update/apk/TaskTracker.apk`, straight from the folder, so a new APK needs no rebuild of the containers.

**Installing it:** on the phone, with Tailscale on, open `https://tasks.beetlebeast.eu/app-update/apk/TaskTracker.apk` and allow the browser to install apps once. Installing a newer APK over it keeps the app's data.

**Updates:** every `docker compose up -d --build` also builds the phone screens and publishes them at `/app-update/` (`latest.json` and a zip). The app looks there when it starts and when it comes back to the front, downloads newer screens in the background, and uses them from the next start; About in the All tab's app menu shows both versions and can look right away. Only a change to the native side (plugins, Android settings) needs a new APK: raise `versionName` in `TaskTracker.Phone/android/app/build.gradle` and `MIN_NATIVE` in `TaskTracker.Web/scripts/pack-phone-bundle.mjs` together, and an app that is too old says it needs installing instead of loading screens it can't run.

## Language

The app is in English, Dutch (Nederlands) and French (Français), in the browser and on the phone. Pick one in the menu at the top right, or on the sign-in screen. The choice is kept on that device, like the theme; until one is made, the device's own language decides (anything but Dutch or French gives English). Changing it reloads the app, so an unsaved form is lost. What you type yourself (titles, notes, group and milestone names) is never translated, and the keyboard shortcuts are the same in every language.

**API clients** get error texts in the language of the `Accept-Language` header (`en`, `nl` or `fr`), and in English without one. Only the `detail` of a problem and its field messages change: titles, field names, status values and everything the API accepts or stores stay as documented here.

**What stays as it is:**

- The calendar that opens from a date field, a browser confirmation's buttons and its "please fill in this field" bubble follow the browser's or phone's language.
- The **Add task** shortcut on the phone's app icon follows the phone's language, and gets its Dutch and French texts with the next APK install, not with a screen update.
- Calendar event names ("Due: …"), the note left on a task moved from a reached milestone, the server's account commands and logs, and this README are in English. So are the messages the web framework writes itself when a request can't be read at all.

The screen texts are in `TaskTracker.Web/src/i18n/`, English being the source; the server's are in `TaskTracker.Api/Localization/`. A missing Dutch or French text fails `npm run check` or the API tests.

## The task

| Field | Notes |
|---|---|
| `id` | Assigned by the server |
| `title` | Required, up to 200 characters |
| `description` | Optional, up to 4000 characters |
| `status` | `Backlog`, `ToDo`, `InProgress`, `Waiting`, `InReview`, `Done`, `Cancelled` (see "Statuses") |
| `waitingOn` | Only while `Waiting`: who or what it waits on (a client, a reply, a delivery). Optional, up to 200 characters; leading and trailing spaces are removed and blank becomes `null` |
| `followUpDate` | Only while `Waiting`: when to chase it up. Optional, a wall-clock date like `dueDate` |
| `priority` | Optional, 1 to 10 |
| `tags` | Up to 20, each up to 50 characters; matched ignoring case |
| `links` | Web links, up to 20: `[{ "url": "https://...", "label": "Ticket", "thumbnailUrl": "https://.../preview.png" }]`. `url` is required; `url` and `thumbnailUrl` must be absolute `http` or `https` URLs of at most 2000 characters; `label` is optional, up to 200. Kept in the order sent. Replaced as a whole list, like `tags` (see "Links"). |
| `assignee` | Who the task is for, or who did it. Optional, free text, up to 100 characters; leading and trailing spaces are removed and blank becomes `null`. Filterable, and changeable on a `Done` task (see "Assignee") |
| `location` | Where it happens: a place name or address. Optional, up to 200 characters; leading and trailing spaces are removed and blank becomes `null` (see "Location") |
| `latitude`, `longitude` | The place's coordinates in decimal degrees (-90 to 90, -180 to 180), kept to 6 decimal places. Send both or neither |
| `subtaskCount`, `subtasksDone` | Read-only: how many direct subtasks the task has, and how many of them are `Done`. `Cancelled` subtasks are in neither |
| `reminders` | Up to 5 of `{ "minutesBefore": 60, "of": "Due" }`: a time before the due or scheduled date. Replaced as a whole list (see "Reminders") |
| `reminderTimes` | Read-only: the times the reminders fire, sorted, for the task's current dates |
| `progress` | Optional, a number from 0: how far along it is, in `progressUnit` (see "Progress") |
| `progressTarget` | Optional, a number above 0: the measure to reach |
| `progressUnit` | Optional, up to 20 characters, e.g. `pages`, `words` or `EUR`. Needs a `progress` or a `progressTarget` |
| `progressPercent` | Read-only: `progress` as a percentage of `progressTarget`, rounded to 1 decimal place. It can go over 100. `null` when either is missing |
| `groupIds` | Ids of the groups the task is in, up to 20 (see "Groups"). Returned sorted, and only the groups it was put in directly. |
| `parentId` | Makes this task a subtask of another |
| `rank` | Maintained by the server, read-only: the task's manual position among its siblings, the tasks with the same `parentId` (see "Order"). Lower comes first, ties go by `id`. Only the order means anything: the numbers have gaps and can be renumbered. Send it and it is ignored |
| `linkedTaskId` | Links back to an earlier task, e.g. a follow-up (see "A Done task is locked until reopened") |
| `milestoneId` | The milestone the task is aimed at (see "Milestones"). Must be an existing milestone; a `Reached` one is allowed, for history and imports |
| `blockedBy` | Ids of the tasks that block this one, up to 20 (see "Dependencies"). It can't be started or completed while any of them is open. Replaced as a whole list, like `tags`. Returned sorted. |
| `blocked` | Read-only: `true` while at least one task in `blockedBy` is open (neither `Done` nor `Cancelled`) |
| `blocking` | Read-only: ids of the tasks this one blocks, sorted (the other side of `blockedBy`) |
| `dueDate` | When it must be done |
| `scheduledDate` | When you plan to work on it (must not be after `dueDate`) |
| `recurrence` | Optional repeat rule (see below) |
| `repeatFrom` | `Schedule` (default) or `Completion` |
| `completionCount`, `updatedAt` | Maintained by the server |
| `createdAt`, `completedAt` | Set by the server, and correctable: both can be sent when creating a task (see "Creating a Done task") and changed later with `PUT /api/tasks/{id}/history`, also on a `Done` task. `completedAt` is when it was last completed; each completion and skip is also kept in the task's completion log (see "Completion log") |
| `version` | Maintained by the server: changes on every write to the task, group changes included. Same value as the `ETag` header (see "Concurrent changes") |

Enums are sent and returned by name (`"InProgress"`), never as numbers. Dates are wall-clock values: send them without a timezone offset (`2026-11-27T17:00:00`), and "Friday 17:00" stays 17:00.

## Endpoints

| | |
|---|---|
| `GET /api/tasks` | List. Returns `{ "items": [...], "total": n }`, where `total` is how many tasks match in all, ignoring `limit` and `offset`. Filters: `status` (repeatable), `tag` (repeatable: `tag=home&tag=urgent` needs both), `groupId` (repeatable, needs all; includes subgroups and subtasks, see "Groups"), `parentId`, `linkedTaskId`, `milestoneId`, `topLevel`, `dueFrom`, `dueTo`, `scheduledFrom`, `scheduledTo`, `followUpFrom`, `followUpTo` (all whole days, inclusive; tasks without that date never match, so the follow-up filters only find `Waiting` tasks), `minPriority`, `maxPriority` (1 to 10, inclusive; tasks without a priority never match), `overdue` (see below), `blocked` (`true`: tasks with an open blocker, `false`: tasks without one, see "Dependencies"), `remindFrom`, `remindTo` (wall-clock times, both ends inclusive, see "Reminders"), `assignee` (see "Assignee"), `search` (title or description), `searchIn` (`TitleAndDescription`, the default, or `Title`), `sort`, `order` (see below), `limit` (1 to 500, default 100), `offset`. Soonest due first; undated last, unless you sort. |
| `GET /api/tags` | The tags in use, as `[{ "tag": "home", "count": 3 }]`: most used first, then alphabetical. Counts tasks (each once), and by default every task, `Done` and `Cancelled` included; `status` (repeatable) and `groupId` (repeatable, needs all, includes subgroups and subtasks) narrow it exactly as on the task list. Tags are matched ignoring case, so `Home` and `home` are one tag, returned in lower case; pass the returned tag as `tag=` on the list to get those tasks. A tag no task has any more is not listed. |
| `GET /api/tasks/{id}` | One task (with an `ETag` header), or 404 |
| `POST /api/tasks` | Create (201 with `Location` and `ETag` headers). A new task can start in any status, `ToDo` by default; `Done` records finished work, with its own `completedAt` and `createdAt` (see "Creating a Done task"). Optional `Idempotency-Key` header (see "Sending a task once"). |
| `POST /api/tasks/import` | Create a whole tree of tasks, **all or nothing** (see "Import"): groups and milestones by name, notes, nested subtasks, dependencies by key. 201 with `{ "items": [...], "keys": {...}, "tasksCreated": n, "groupsCreated": n, "milestonesCreated": n }`; one 400 listing every problem by its path in the body. No `If-Match`. |
| `POST /api/tasks/{id}/copy` | Copy a task and its whole tree of subtasks as new tasks, **all or nothing**, with the dates moved to a new anchor (see "Templates (copying a task tree)"). Body (all optional): `{ "title": "...", "parentId": 3, "milestoneId": 4, "anchorDate": "...", "groupIds": [1], "includeSubtasks": true }`. 201 with the root's `Location` and `ETag` and `{ "root": {...}, "items": [...], "tasksCopied": n }`; 404 for an unknown task. No `If-Match`. |
| `PUT /api/tasks/{id}` | Replace every editable field. Anything left out is cleared. Cannot set `Done`, and a task that is `Done` cannot be updated until it is reopened (409). Optional `If-Match`. |
| `PATCH /api/tasks/{id}` | Change only the fields you send (a JSON merge patch, see "Changing part of a task"). Same rules as `PUT`. Optional `If-Match`. |
| `POST /api/tasks/{id}/start` | `Backlog`, `ToDo`, `Waiting` or `InReview` → `InProgress` (see "Status moves"); 409 while an open task blocks it (see "Dependencies"). Optional `If-Match`. |
| `POST /api/tasks/{id}/wait` | `Backlog`, `ToDo`, `InProgress` or `InReview` → `Waiting`. Optional body `{ "waitingOn": "...", "followUpDate": "..." }`; on a `Waiting` task it changes those two fields. Optional `If-Match`. |
| `POST /api/tasks/{id}/review` | `ToDo`, `InProgress` or `Waiting` → `InReview`. Optional `If-Match`. |
| `POST /api/tasks/{id}/cancel` | Any open status (`Backlog`, `ToDo`, `InProgress`, `Waiting`, `InReview`) → `Cancelled`. Optional `If-Match`. |
| `POST /api/tasks/{id}/reopen` | `Cancelled`, `Backlog` or `Done` → `ToDo`. Optional `If-Match`. |
| `DELETE /api/tasks/{id}` | 204, or 409 while the task has subtasks or other tasks link to it (`linkedTaskId`). Its group memberships and notes go with it, and so do its `blockedBy` entries. Being a blocker does **not** stop a delete: the tasks it blocked are no longer blocked by it. Optional `If-Match`. |
| `PUT /api/tasks/{id}/links` | Replace the task's links, **Done tasks included**. Body `{ "links": [...] }`; an empty list removes them all. Nothing else changes, not even `updatedAt` (only `version` moves on). 404 for an unknown task, 400 for an invalid link. Optional `If-Match`. |
| `PUT /api/tasks/{id}/groups` | Replace which groups the task is in, **Done tasks included**. Body `{ "groupIds": [1, 2] }`; an empty list clears them. Nothing else changes, not even `updatedAt` (only `version` moves on). 404 for an unknown task, 400 for an unknown group. Optional `If-Match`. |
| `PUT /api/tasks/{id}/milestone` | Set which milestone the task is aimed at, **Done tasks included**. Body `{ "milestoneId": 3 }`, or `{ "milestoneId": null }` to take it off its milestone. Nothing else changes, not even `updatedAt` (only `version` moves on). 404 for an unknown task, 400 for an unknown milestone. Optional `If-Match`. |
| `PUT /api/tasks/{id}/assignee` | Set who the task is for or who did it, **Done tasks included**. Body `{ "assignee": "Sam" }`, or `{ "assignee": null }` to clear it. Nothing else changes, not even `updatedAt` (only `version` moves on). 404 for an unknown task, 400 for text over 100 characters after trimming. Optional `If-Match`. |
| `POST /api/tasks/{id}/move` | Place the task among its siblings, **Done tasks included** (see "Order"). Body `{ "before": 7 }`, `{ "after": 7 }`, `{ "position": "first" }` or `{ "position": "last" }`: exactly one of them; `{}` or no body at all means last. Nothing else changes, not even `updatedAt` (only `version` moves on). 400 when the task named is not a sibling, is the task itself, or more than one place is given; 404 for an unknown task. Already in that place: 200, nothing changes. Optional `If-Match`. |
| `PUT /api/tasks/{id}/history` | Correct when the task was created and last completed, **Done tasks included** (see "Creating a Done task"). Body `{ "createdAt": "...", "completedAt": "..." }`, a merge patch: left out keeps, `null` clears `completedAt` (`createdAt` can't be cleared). Nothing else changes, not even `updatedAt` (only `version` moves on), and the completion log is not rewritten. 404 for an unknown task, 400 when the dates break the rules. Optional `If-Match`. |
| `PUT /api/tasks/{id}/blocked-by` | Replace which tasks block this one, **Done tasks included**. Body `{ "blockedBy": [2, 3] }`; an empty list removes them all. Nothing else changes, not even `updatedAt` (only `version` moves on). 404 for an unknown task, 400 on `BlockedBy` for an unknown task, the task itself, a loop or more than 20 ids (see "Dependencies"). Optional `If-Match`. |
| `POST /api/tasks/{id}/complete` | Complete the task (see below), from any open status, `Waiting` and `InReview` included; 409 if it is already `Done` or `Cancelled`, is blocked by an open task, or still has open subtasks. Optional body `{ "note": "..." }` for the completion log; no body works too. Optional `If-Match`. |
| `POST /api/tasks/{id}/skip` | Skip the current occurrence of a repeating task (see "Skipping an occurrence"): it moves on as `complete` would, but isn't counted. 409 for a one-off task. Same optional `{ "note": "..." }` body. Optional `If-Match`. |
| `POST /api/tasks/bulk/complete` | Complete several tasks at once, **all or nothing** (see "Bulk operations"). Body `{ "ids": [4, 5, 6], "note": "..." }`: 1 to 100 ids, duplicates merged, the optional `note` goes on every completion-log entry. Each task is completed exactly as `complete` would, and the response is `{ "items": [...] }`, in the order the ids were sent. 400 for a missing, empty or too long `ids` or an unknown id (all listed together); one 409 "Some tasks cannot be completed" listing every task that can't be, and why. No `If-Match`. |
| `GET /api/tasks/{id}/completions` | The task's completion log, newest first, as `{ "items": [...], "total": n }`; `limit` (1 to 500, default 100) and `offset` page through it. 404 for an unknown task (see "Completion log"). |
| `POST /api/tasks/{id}/notes` | Add a note to the task (see "Notes"): 201 with `Location`, 404 for an unknown task. Works on `Done` and `Cancelled` tasks. The task itself is not touched. |
| `GET /api/tasks/{id}/notes` | The task's notes, oldest first, as `{ "items": [...], "total": n }`; `limit` (1 to 500, default 100) and `offset` page through them. 404 for an unknown task. |
| `GET /api/tasks/{id}/notes/{noteId}` | One note, or 404 |
| `GET /api/tasks/{id}/calendar.ics` | The task's dates as a calendar file; 404 when it has neither date (see "Calendar") |
| `GET /api/calendar` | Whether the calendar feed is on: `{ "enabled": true, "createdAt": "..." }` |
| `POST /api/calendar/token` | Make a new feed address: `{ "token", "url", "createdAt" }`. Shown only here; the earlier one stops working |
| `DELETE /api/calendar/token` | Switch the feed off (204) |
| `GET /api/calendar/feed/{token}.ics` | The feed, with no key or sign-in; 404 for a wrong or replaced token. `dates=Both` (default), `Due` or `Scheduled` |
| `GET /api/account/username`, `PUT /api/account/username` | Read or choose your username (see "Shared projects"). These and the five below answer 404 with accounts off |
| `GET /api/groups/{id}/members` | Who is in the project the group belongs to |
| `GET /api/groups/{id}/members/candidates?search=` | Usernames that could be added: at least 2 characters, at most 8 |
| `PUT /api/groups/{id}/members` | Add a person by username, or change whether they are a co-owner |
| `DELETE /api/groups/{id}/members/{memberId}` | Remove a person, or leave |
| `POST /api/groups/{id}/owner` | Hand the project to a member |
| `GET /api/events` | Server-sent events: `data: changed` when something you can see changed, holding nothing else. A comment line every 25 seconds; ends after 10 minutes or when the account's sign-in does. Send `X-TaskTracker-Client` here and on writes, and a client is not told of its own |
| `GET /api/account/signup` | 204 when an account can be asked for, else 404 (see "Accounts in Docker") |
| `POST /api/account/signup` | Ask for an account: `{ email, username, password }`. 202 means waiting for approval, also for an email that already has one. 400, 409 (username taken, or 10 already waiting), 429 |
| `GET /api/account/requests` | Who is waiting. The admin only, signed in; 404 for other accounts |
| `POST /api/account/requests/{id}/approve` | Let a waiting account in |
| `DELETE /api/account/requests/{id}` | Decline it: the request is deleted |

`overdue=true` returns the tasks whose `dueDate` is before right now (the server's clock, time of day included: a task due at 09:00 is overdue from 09:01) and that are still open (any status but `Done` and `Cancelled`, so `Waiting` and `InReview` tasks count). `overdue=false` is the same as leaving it out. It combines with the other filters like any of them, so `overdue=true&minPriority=8` is the urgent backlog.

**Sorting.** `sort` is one of `DueDate` (the default), `ScheduledDate`, `Priority`, `CreatedAt`, `UpdatedAt`, `Title`, `Rank`, and `order` is `Asc` (the default) or `Desc`; both ignore case (`sort=dueDate&order=desc` works). Without either, the list is soonest due first with undated tasks last, exactly as it always was. Tasks that lack the field you sort by (no due date, scheduled date or priority) come last in both directions, so `sort=priority&order=desc` is "most important first, unprioritised at the end". Ties are broken by `id`, in the same direction as `order`, so paging through a sorted list never repeats or skips a task. `Rank` is the manual order among siblings (see "Order"): every task has one, so none comes last, and it is most useful with `parentId=` (one task's subtasks) or `topLevel=true` (the top-level tasks), which is one sibling list. Without either it sorts by rank across all the lists, which mixes them (every list counts from the same start), so the result is rarely meaningful. `order=desc` reverses it, ids included. An unknown `sort` or `order` (including an empty one) is a 400 listing the allowed values, and the OpenAPI document lists them as enums.

Invalid requests get a 400 listing each problem by field. A `parentId` must point at an existing task that is not `Done` (reopen it first), unless the subtask is `Cancelled` or itself `Done`, and cannot create a loop. `waitingOn` and `followUpDate` can only be set on a task that is (or with the same request becomes) `Waiting`: anything else is a 400 on that field, so a new task can have them only when it is created as `Waiting`. A `linkedTaskId` must point at an existing task other than the task itself. A `milestoneId` must point at an existing milestone. Every id in `groupIds` must be an existing group. Every id in `blockedBy` must be an existing task other than the task itself, and the dependencies cannot form a loop (see "Dependencies").

## Sending a task once

A client that can't tell whether its `POST /api/tasks` arrived (the connection dropped before the answer, as on a phone) can send it again safely with an `Idempotency-Key` header: a UUID the client makes once for that new task.

- The first request with a key creates the task as usual: `201`.
- Any later request with the same key creates nothing and answers `200` with the task the first one made, and its `ETag`, whatever its body says. Two requests racing with one key also make one task.
- A key that isn't a UUID is a `400` on `Idempotency-Key`. Without the header nothing changes: every request makes a task.
- The key is kept with the task for good and never appears in its JSON.

## Changing part of a task

`PUT` replaces the whole task, so moving a task along with it means sending every field again. `PATCH /api/tasks/{id}` changes only what you send. The body is a [JSON merge patch](https://www.rfc-editor.org/rfc/rfc7396) (`Content-Type: application/merge-patch+json`; plain `application/json` works too):

| In the body | What happens |
|---|---|
| field left out | keeps its current value |
| field sent as `null` | is cleared (`repeatFrom` goes back to `Schedule`) |
| field sent with a value | replaces the current value |

```http
PATCH /api/tasks/5
Content-Type: application/merge-patch+json

{ "status": "InProgress", "priority": null, "tags": ["urgent"] }
```

That moves task 5 to `InProgress`, clears its priority, makes `urgent` its only tag, and leaves every other field alone.

- `tags`, `links`, `reminders`, `groupIds` and `blockedBy` are replaced as whole lists, never merged item by item. Send the full new list, or `null` or `[]` to clear it. Leaving `links` out keeps the current links.
- `title` and `status` cannot be cleared: sending them as `null` is a 400.
- `waitingOn` and `followUpDate` belong to a `Waiting` task. Left out, they are kept while the task stays `Waiting` and cleared when the patch moves it to another status. Sent with a value, the result must be `Waiting` (400 otherwise), so `{ "status": "Waiting", "waitingOn": "Sam" }` works on any open task. `null` clears them on any task.
- Fields the server maintains (`id`, `completionCount`, the timestamps) are ignored, as with `PUT`. (`createdAt` and `completedAt` are corrected with `PUT /api/tasks/{id}/history`.)
- **The result must be a valid task.** The patch is laid over the task's current state, and the outcome goes through exactly the same checks as a `PUT`: no `Done` (use `complete`), `scheduledDate` not after `dueDate`, a recurring task needs a date, and `parentId`, `linkedTaskId`, `milestoneId`, `groupIds` and `blockedBy` must point at things that exist. A problem can come from a field you did not send: patching only `dueDate` to a day before the task's `scheduledDate` is a 400 on `ScheduledDate`. Nothing is saved unless the whole result is valid.
- A `Done` task cannot be patched at all (409), not even with an empty body, until it is reopened (`POST /api/tasks/{id}/reopen`). Use `PUT /api/tasks/{id}/groups` to change its groups, `PUT /api/tasks/{id}/links` to change its links, `PUT /api/tasks/{id}/milestone` to change its milestone, `PUT /api/tasks/{id}/blocked-by` to change what blocks it, `PUT /api/tasks/{id}/assignee` to change who it is for, `POST /api/tasks/{id}/move` to change its place among its siblings and `PUT /api/tasks/{id}/history` to correct when it was created and completed.
- Every successful patch sets `updatedAt`, even one that changes nothing, as `PUT` does.

## Statuses

| Status | Means | Open |
|---|---|---|
| `Backlog` | An idea, not committed to yet | yes |
| `ToDo` | Committed, not started | yes |
| `InProgress` | Being worked on | yes |
| `Waiting` | Blocked by someone or something outside: a client, a reply, a delivery. `waitingOn` and `followUpDate` say on whom and when to chase it up | yes |
| `InReview` | Done by you, being checked by someone else | yes |
| `Done` | Finished, through `complete` (or the last `skip`), or created as `Done` to record finished work. Locked until reopened | no |
| `Cancelled` | Dropped on purpose | no |

"Open" means everything but `Done` and `Cancelled`. Open subtasks block completing their parent, open tasks can be overdue, a recurring completion puts open subtasks (except `Backlog` ones) back to `ToDo`, and a `Done` task can't take open subtasks. `GET /api/tasks?status=Waiting` lists what you are waiting on, and `followUpTo=<today>` the waits that are due a nudge.

## Status moves

The everyday status changes also have their own endpoints. Each does exactly what `PATCH` with `{ "status": ... }` would do (the same checks, nothing else changes but `updatedAt`, and leaving `Waiting` clears the wait), and only from the statuses where the move makes sense, which `PATCH` and `PUT` follow too (see below the table):

| From | `start` | `wait` | `review` | `cancel` | `reopen` | `complete` / `skip` |
|---|---|---|---|---|---|---|
| `Backlog` | `InProgress` | `Waiting` | 409 | `Cancelled` | `ToDo` | yes |
| `ToDo` | `InProgress` | `Waiting` | `InReview` | `Cancelled` | already there | yes |
| `InProgress` | already there | `Waiting` | `InReview` | `Cancelled` | 409 | yes |
| `Waiting` | `InProgress` | already there (a body changes the wait) | `InReview` | `Cancelled` | 409 | yes |
| `InReview` | `InProgress` (changes asked for) | `Waiting` | already there | `Cancelled` | 409 | yes |
| `Done` | 409 (locked) | 409 (locked) | 409 (locked) | 409 (locked) | `ToDo` | 409 |
| `Cancelled` | 409 (reopen first) | 409 | 409 | already there | `ToDo` | 409 |

`complete` and `skip` aren't status moves of this kind (see "Recurrence"), but they work from every open status: `complete` makes the task `Done`, or `ToDo` at its next occurrence if it repeats, and `skip` only works on a repeating task.

"Already there" returns 200 without touching `updatedAt` or `version`, so a retry is harmless. A `Done` task is 409 on every move but `reopen` (see "A Done task is locked until reopened"). Reopening a `Cancelled` or `Done` subtask is 409 too while **any ancestor** is `Done` (its parent, its grandparent, and so on, even with a `Cancelled` task in between), because a `Done` task cannot take on open work: reopen the topmost `Done` task first. The same walk applies wherever a task is given a `parentId`. Cancelling or reopening a parent leaves its subtasks as they are. There is no endpoint for `Done`: that is `complete`.

**Blocked tasks** (see "Dependencies"): `start` is also 409 (title "Task is blocked", the detail lists the open blocker ids) while a task in the task's `blockedBy` list is open, and so is `complete`. `skip`, `wait`, `review`, `cancel` and `reopen` are never blocked: skipping isn't doing the work, and the others don't start it. That includes a `skip` of the last occurrence of a repeating task, which makes it `Done` (see "Skipping an occurrence") even while it is blocked.

**`PUT` and `PATCH` follow the same table.** Setting `status` through an edit is allowed only where the matching endpoint would allow it, and is refused with the same 409 otherwise: `{ "status": "InReview" }` on a `Backlog` task is 409 "Task cannot be sent for review", and `{ "status": "InProgress" }` on a `Cancelled` one is 409 "Task cannot be started" (reopen it first). The one loosening: an open task (`Backlog`, `ToDo`, `InProgress`, `Waiting`, `InReview`) may always be put back to `Backlog` or `ToDo` this way, since no endpoint does that. `Cancelled` to `ToDo` is what `reopen` does, so it works too; `Cancelled` to `Backlog` is 409. A refused status change saves nothing, not even the other fields in the same request.

### Waiting

`POST /api/tasks/{id}/wait` takes an optional body with the two wait fields:

```http
POST /api/tasks/5/wait
Content-Type: application/json

{ "waitingOn": "Sam's reply about the quote", "followUpDate": "2026-12-01T09:00:00" }
```

- The body works like a merge patch of those two fields: a field left out keeps its current value, `null` clears it, a value replaces it. A task that wasn't `Waiting` has no wait yet, so for it the two are the same. No body at all, an empty one and `{}` all leave the two fields as they are, so a task that wasn't `Waiting` becomes `Waiting` without a wait.
- **On a task that is already `Waiting`**, the body changes just those fields. That counts as a change, so `updatedAt` and `version` move on, and `If-Match` applies. If the fields come out as they already are (no body, `{}`, or the same values sent again) it is "already there": 200, nothing saved, so retrying the same request is harmless.
- `waitingOn` is up to 200 characters after trimming (400 on `WaitingOn` otherwise). `followUpDate` is a wall-clock time like `dueDate`.
- **Leaving `Waiting` by any route clears both fields**: `start`, `review`, `cancel`, `complete`, `skip`, a recurring parent resetting it, or a `PUT` or `PATCH` to another status. They describe that wait, and the next one will have its own.
- They can also be set or changed with `PUT` and `PATCH` while the task is `Waiting`, or in the same request that makes it `Waiting` (see "Changing part of a task"). On a task that isn't `Waiting` they are a 400.

`PATCH` stays the way to make any other move, e.g. `Cancelled` straight to `InProgress`.

## Errors and health

**Every error is a problem document** (RFC 7807, `Content-Type: application/problem+json`) with `status`, `title` and a `traceId`, whatever produced it:

| Status | When |
|---|---|
| 400 | Invalid request; `errors` lists each problem by field (see above) |
| 404, 409 | A missing task, group, milestone or note; a conflict (see the endpoints above) |
| 404, 405, 415 | An unknown route, a method the route does not allow, a body that is not JSON. These come from the framework itself, not a controller, but look the same. |
| 500 | An unhandled exception |

A 500 never says what went wrong: no message, no stack trace, no connection string, so nothing leaks to a client. Quote the `traceId` to find the matching entry (with the exception) in the server log. In the Development environment only, `detail` carries the exception and its stack trace.

**Health checks** need no login and are never cached:

| | |
|---|---|
| `GET /health/live` | 200 whenever the process is running. Checks nothing else, so a database outage does not make the process look dead (use it for a liveness probe). |
| `GET /health` | Also checks that SQL Server can be reached (`database`) and that it has every table and column the code expects (`schema`): 200 when both pass, 503 when not (use it for readiness and monitoring). A schema that is behind is also logged when the API starts, with the upgrade script to run. |

Both return only names, statuses and timings, never the reason a check failed (that is in the server log):

```json
{ "status": "Healthy", "totalDurationMs": 12, "checks": [ { "name": "database", "status": "Healthy", "durationMs": 11 }, { "name": "schema", "status": "Healthy", "durationMs": 9 } ] }
```

The error handling and health checks are set up in [`TaskTracker.Api/Infrastructure`](TaskTracker.Api/Infrastructure), and `Program.cs` only calls them.

## Subtasks and finishing a parent

A parent cannot be completed until every subtask is `Done` or `Cancelled`; otherwise `complete` returns 409 and names the open ones. A `Cancelled` subtask was dropped on purpose, so it does not block. Open ones (`Backlog`, `ToDo`, `InProgress`, `Waiting` and `InReview`) do. This applies to repeating parents too. Skipping an occurrence is the exception: open subtasks don't block a skip, unless it is the last occurrence and so makes the task `Done` (see "Skipping an occurrence"). Completing a batch of tasks together with `POST /api/tasks/bulk/complete` counts the subtasks completed in the same batch as done (see "Bulk operations").

## Order

Tasks have a manual order among their **siblings**: the tasks with the same `parentId`. All top-level tasks are one list, and every parent has its own list of subtasks. There is no per-group order: a task has one place, in its parent's list, and a group lists its tasks however you sort them. A task's `rank` says where it is; list one sibling list in order with `GET /api/tasks?parentId=5&sort=Rank` (or `topLevel=true&sort=Rank` for the top-level tasks).

- **New tasks go last** in their parent's list.
- **Changing `parentId`** (`PUT` or `PATCH`, to another task or back to none) puts the task last in its new parent's list, wherever it was. Changing anything else keeps its place, and so do the status moves.
- **Moving a parent** moves its subtasks with it: their order is relative to the parent, so nothing more is needed.
- **Moving a task:** `POST /api/tasks/{id}/move` takes exactly one of `{ "before": <siblingId> }`, `{ "after": <siblingId> }` or `{ "position": "first" | "last" }`; `{}` (or no body) means last. Clients never work out ranks. The task named must be a sibling (the same `parentId`), and not the task itself: otherwise it is a 400 on `Before` or `After`. Sending more than one of the three is a 400 too. A task that is already in that place comes back as 200 with nothing changed (no new `version`), so a retry is harmless; the `If-Match` check still applies first.

```http
POST /api/tasks/9/move
Content-Type: application/json

{ "before": 4 }
```

- **A move is organisation, not editing**, exactly like `PUT /api/tasks/{id}/milestone`: it works on `Done` and `Cancelled` tasks, leaves `updatedAt` alone, moves `version` on, and takes `If-Match` (412 for a stale ETag, 409 when it loses a race without one). It also works on the subtasks of a `Done` parent.
- **How ranks work.** `rank` is a 64-bit whole number, and neighbours start 1024 apart (a list is 1024, 2048, 3072, ...). Placing a task between two others takes the middle of their gap, so a move writes **only the moved task**. A task put first or last takes a whole gap beyond the end, so those never need more. Fractional ranks (or a dense 1, 2, 3 that every move rewrites) would each cost something: fractions run out of precision after enough moves into the same spot, and dense numbers rewrite half a list per move. A gap of 1024 lasts about ten moves into the same spot.
- **Renumbering.** When two neighbours have no whole number left between them (or two tasks hold equal ranks), the move **renumbers that one sibling list** in the same save: every task in it gets a fresh rank with full gaps. This is rare, and other lists are never touched. It writes every task in the list, so their `version`s move on too (an `If-Match` you hold for one of them goes stale), but not their `updatedAt`. Because ranks can change under you like this, don't store them: read the order, and say where to put a task with `before`, `after` or `position`.
- **Ties.** Equal ranks are ordered by `id`. Two requests that create tasks in the same list at the same moment may pick the same rank, and the order is then by id.
- **Racing.** A move that only writes the moved task conflicts only with another write to that same task (one wins, the other gets 409, or 412 with `If-Match`). Moves of different tasks in one list don't conflict, and the list always stays whole: every task once, in a clear order. A renumbering writes every task in its list, so it conflicts with any other write to one of them, including a move in that list that saved while it was being worked out; retry it.
- **Existing data.** The upgrade script numbers each sibling list in the order it had before, which was by `id`.

## A Done task is locked until reopened

A `Done` task cannot be edited or moved: `PUT`, `PATCH`, `start`, `wait`, `review` and `cancel` all return 409, and so do `complete` and `skip` (it is finished already; a bulk complete lists it as refused), so what was finished isn't changed by accident. To work on it again, reopen it:

```http
POST /api/tasks/1/reopen
```

- It goes back to `ToDo`, and from then on it is an ordinary open task: it can be edited, started, set to `Waiting`, sent for review, cancelled and completed again.
- Its history stays: `completedAt` (when it was last completed) and `completionCount` are left as they are, and so is its completion log (see "Completion log"). Completing it again adds to the count and the log.
- It moves `version` and `updatedAt` like any status move, and takes `If-Match` with the same rules (412 for a stale ETag, 409 when it loses a race without one).
- **Subtasks.** Reopening a `Done` parent leaves its subtasks as they are. Reopening a `Done` (or `Cancelled`) subtask is 409 while any ancestor is `Done`, because a `Done` task cannot take on open work: reopen the topmost `Done` ancestor first (a `Cancelled` parent in between does not help). For the same reason a `parentId` can't point at a `Done` task (or at a task with a `Done` ancestor), unless the new task is `Done` or `Cancelled` itself.
- **A repeating task** that is `Done` because its series ran out (`COUNT` used up or `UNTIL` passed) comes back as `ToDo` with its last dates and its rule as they were. The series has still run out, so completing it again simply finishes it once more (and counts it). To make it repeat again, change its `recurrence` after reopening it, e.g. raise its `COUNT` or move its `UNTIL`.

If the task was ticked too early, reopen it. If the work was finished but led to new work, a new task that links back is clearer than reopening the old one:

1. Task 1 "Fix the leak" is completed.
2. While fixing it you saw the pipe needs replacing within a year. Create task 2 "Replace the pipe" with `"linkedTaskId": 1`.
3. `GET /api/tasks?linkedTaskId=1` lists the follow-ups of task 1.

The link lives on the new task and points back, so the `Done` task is never touched. A task that other tasks link to cannot be deleted until they are.

A task can also be **created** `Done`, to record work that was finished before it was tracked here (see "Creating a Done task"). It is locked from the start, exactly like a task that was completed.

Some things may change on a `Done` task without reopening it, because they organise it rather than alter the finished work: its groups (`PUT /api/tasks/{id}/groups`), its web links (`PUT /api/tasks/{id}/links`), its milestone (`PUT /api/tasks/{id}/milestone`), what blocked it (`PUT /api/tasks/{id}/blocked-by`), who it is for or who did it (`PUT /api/tasks/{id}/assignee`), its place among its siblings (`POST /api/tasks/{id}/move`, see "Order") and when it was created and completed (`PUT /api/tasks/{id}/history`, see "Creating a Done task"). All seven leave `updatedAt` alone, and only `version` moves on. (Reaching a milestone moves its open tasks the same way, but never a `Done` one: see "Milestones".) Notes can also be added to a `Done` task (see "Notes"); they don't touch the task at all. And a `Done` task can be deleted like any other (refused only while it has subtasks or other tasks link to it). Its reminders and progress are part of the finished work, so they stay locked with the rest of it.

## Creating a Done task

Finished work can be recorded as it was, everywhere a task is created (`POST /api/tasks` and each task of an import): `status` can be any status, `Done` included.

```http
POST /api/tasks
Content-Type: application/json

{ "title": "Release v0.2", "status": "Done", "createdAt": "2025-02-01T10:00:00", "completedAt": "2025-03-01T17:30:00" }
```

- **`completedAt`** is optional and only allowed with `Done` (a 400 on `CompletedAt` otherwise). It is a wall-clock value like the other dates. Left out, it stays `null`: it is never set to "now", because an old changelog may have versions but no dates.
- **`completionCount`** is 1.
- **The completion log** gets one entry (not skipped, no note, the task's `dueDate` and `scheduledDate`) when `completedAt` is given, with that time. Without a date there is nothing to log (an entry's time can't be empty), so the log starts empty, as it does for tasks completed before V0.1.0 (see "Completion log").
- **`createdAt`** may be sent on any new task, in any status. Left out, it is now, or, for a `Done` task with a `completedAt`, that time (a task isn't completed before it exists). `updatedAt` is always now.
- **The dates** must not be in the future, and `createdAt` must not be after `completedAt` (400 on the field). They are wall-clock values with no time zone, so the server can't tell a date in the future from "just now" in a zone east of its own: it accepts up to **14 hours past its own clock** (UTC+14 is the largest offset in use; `TaskWorkflow.FutureTolerance`) and refuses only what is later. The same margin applies to `PUT /api/tasks/{id}/history` and to an imported note's `createdAt`.
- **A repeating task can't be created as `Done`** (400 on `Status`): its series hasn't run. Create it open and complete it, or leave out `recurrence`.
- **The usual `Done` rules apply.** It is locked from the start (see "A Done task is locked until reopened"). A `Done` task may go under a `Done` parent, but an open one may not (a `Done` task can't have open work), and in an import a `Done` task's subtasks, at every depth, must be `Done` or `Cancelled` too.
- **Blockers.** A `Done` task may be created blocked by an open task, as history: it was finished whatever its `blockedBy` says now, and it simply reads `blocked: true`, as a `Done` task does when a blocker is reopened. A task created `InProgress` is a 400 on `Status` while a task in its `blockedBy` is open, since starting it would be refused (409) the same way.
- The other statuses can be created too: `InProgress`, `InReview` and `Cancelled` start as they are, and `Waiting` takes `waitingOn` and `followUpDate` in the same request.

**Correcting the dates later.** `PUT /api/tasks/{id}/history` changes `createdAt` and `completedAt` of any task, `Done` ones included, since it corrects the record rather than the work:

```http
PUT /api/tasks/5/history
Content-Type: application/json

{ "completedAt": "2025-03-02T09:00:00" }
```

- The body is a merge patch of the two fields: a field left out keeps its value, `null` clears `completedAt`, a value replaces it. `createdAt` can't be cleared (400). An empty `{}` changes nothing but is still a write (its `version` moves on).
- `completedAt` can only get a value on a task that has been completed (`completionCount` above 0, or `Done`); 400 otherwise. Clearing it works on any task.
- The same rules as on create: neither date in the future (with the same 14 hours of margin), `createdAt` not after `completedAt`. A problem can come from the field you left out (a new `createdAt` after the `completedAt` it keeps).
- **A new `createdAt` can't be later than the earliest entry of the task's completion log** either (400 on `CreatedAt`): no completion or skip can be older than the task. It is one extra query, the oldest entry's time, and only made when the request sets `createdAt`, so correcting `completedAt` alone is never refused over an old `createdAt`. A task with an empty log has no such limit.
- Like `PUT /api/tasks/{id}/milestone`, it leaves `updatedAt` alone, moves `version` on and takes `If-Match` (412 for a stale ETag, 409 when it loses a race without one).
- **The completion log is history and is not rewritten.** Changing or clearing `completedAt` adds, moves or removes no entry, so the task's `completedAt` and its newest entry can differ after a correction.

## Import

`POST /api/tasks/import` creates a tree of tasks in one request, **all or nothing**: every task is created, or none is and nothing at all is saved (no task, group, milestone, note or log entry).

```http
POST /api/tasks/import
Content-Type: application/json

{
  "createMissing": true,
  "tasks": [
    {
      "title": "Release v0.2",
      "status": "Done",
      "completedAt": "2025-03-01T17:30:00",
      "groups": ["coding/TaskTracker"],
      "milestone": "coding/TaskTracker/v0.2",
      "notes": [ { "body": "Shipped on time.", "kind": "Log", "createdAt": "2025-03-01T18:00:00" } ],
      "subtasks": [
        { "title": "Fix the login bug", "status": "Done", "key": "login" },
        { "title": "Write release notes", "status": "Done", "blockedBy": ["login"] }
      ]
    }
  ]
}
```

- **Each task** has the fields of a create: `title`, `description`, `status` (any, `Done` included), `priority`, `tags`, `links`, `assignee`, `location`, `latitude`, `longitude`, `reminders`, `progress`, `progressTarget`, `progressUnit`, `dueDate`, `scheduledDate`, `recurrence`, `repeatFrom`, `waitingOn` and `followUpDate` (for a `Waiting` task), and `createdAt` and `completedAt` as in "Creating a Done task". Every task is checked exactly as `POST /api/tasks` checks one: it is the same code. In place of ids it has:
  - `groups`: up to 20 groups by name (see below), counted once resolved: two spellings of one group count once;
  - `milestone`: its milestone by name (see below);
  - `notes`: up to 100 notes, `{ "body", "kind", "createdAt" }`, added in the order sent. `body` and `kind` follow the rules of `POST /api/tasks/{id}/notes`; `createdAt` is optional (now when left out) and can't be in the future (up to 14 hours past the server's clock is allowed, as for a task's own dates). They are inserted in the order sent, so notes with the same `createdAt` (listed by id) keep that order;
  - `subtasks`: its subtasks, in order, each an import task like this one, up to 32 levels below a top-level task;
  - `key` and `blockedBy`: a name for the task inside the import (up to 100 characters, unique in the import, compared exactly, not stored) and the keys of the tasks of the import that block it (up to 20). A key must name another task of the import, and the keys can't form a loop. A task created `InProgress` can't be blocked by an open task of the import; a `Done` one can, as history.
- **There is no `parentId`, `groupIds`, `milestoneId`, `linkedTaskId` or blocker id**: the top-level tasks of an import are top-level tasks, subtasks get their parent from the nesting, and the rest is named. Use the single endpoints afterwards to link the new tasks to existing ones.
- **The `Done` rules** hold across the tree: a `Done` task can't have open subtasks at any depth (a 400 on the open subtask's `status`, naming the `Done` task above it), and a repeating task can't be `Done`.
- **Order.** Subtasks keep the order sent, through their `rank`. The top-level tasks go last in the top-level list, in the order sent, after every task that is already there.
- **Limits.** At least 1 and at most 1000 tasks in all, counting subtasks at every level (400 on `tasks` otherwise; the body is not checked task by task then).

**Groups by name.** Names are compared ignoring case, as the group names themselves are.

- A path (`"coding/TaskTracker"`) is followed from the top level down, one group per part. Spaces around the parts are ignored, and an empty part (`"coding//x"`, `"/coding"`) is a 400.
- A plain name (`"home"`) must match exactly one group, at any level of the tree: one that exists, **or one this import creates** along a path. A name that several groups have (`TaskTracker` under both `coding` and `work`) is a 400 that lists their paths: use the path.
- A name that matches nothing is a 400, unless **`createMissing`** is `true`. Then a missing plain name is created as a top-level group, and each missing part of a path is created under the part before it. Each missing group is created once, however many tasks name it, so `"garden"` and `"garden/beds"` share the new `garden`.
- **The outcome never depends on the order of the tasks or of the names.** It is worked out in two passes: first every path (including the group part of a milestone's `"Group/name"`) and the groups it creates, then the plain names, matched against the groups that exist **and** the ones the first pass created. So `"groups": ["coding/TaskTracker"]` in one task and `"milestone": "TaskTracker/v0.2"` in another mean one `TaskTracker` group, under `coding`, and not a second, top-level one. The same goes for `"kitchen"` next to `"home/kitchen"`: both are `home/kitchen`. The catch is that a plain name that an existing group and a group created by a path both have (`"project"` next to `"area/project"` when a `project` exists) is ambiguous, whatever the order. Use the path when it matters, as the example at the top does (`"coding/TaskTracker/v0.2"` stays unambiguous whatever else exists).
- **A name with a `/` in it.** Group and milestone names can't contain `/` any more (a 400 on `Name` on create and update, see "Groups" and "Milestones"), because an import reads it as a separator: `"Ops/2025/Q1"` would otherwise be group `Ops`, subgroup `2025`, milestone `Q1`, and never the milestone `2025/Q1` of group `Ops`. A group or milestone that already has one in its name (made before this rule) is **refused, not split**: when the whole text, trimmed and ignoring case, is exactly the name of an existing group (or, for a milestone, of an existing milestone, or the group part of `"Group/name"` is), it is a 400 that says it can't be named in an import, and no group is created from its parts. Rename it with `PUT` to a name without `/` (the only change a `PUT` will take for it), or file tasks under it afterwards with `PUT /api/tasks/{id}/groups` or `.../milestone`. Only a whole-name match is noticed: `"Ops/2025/Q1"` is still read as a path when no group or milestone is named exactly that.

**Milestones by name.** A plain name (`"v0.29.1"`) must match exactly one milestone, ignoring case, whatever group it is in. When milestones of several groups share the name it is a 400 listing them; put the group in front, `"TaskTracker/v0.29.1"`: the part before the last `/` is a group name or path, found as above (so it sees the groups this import creates too, and `"coding/TaskTracker/v0.29.1"` is the unambiguous spelling). (A milestone without a group that shares its name with one in a group can't be told apart this way: rename one.) With **`createMissing`**, a missing milestone is created as `Planned`: without a group for a plain name, or in the named group for `"Group/name"` (creating that group too if it is missing). Only the groups are matched against what the import creates: a plain milestone name matches the milestones that existed before it (or the one without a group of that name that it creates), never `"Group/name"` ones, so the outcome still doesn't depend on order. A milestone name with a `/` in it can't be named, as for groups above.

**Errors.** Every problem of every task is collected into **one 400**, each under the path of the offending field in the body, written as the JSON is: `tasks[2].subtasks[0].title`, `tasks[0].groups`, `tasks[1].notes[3].body`. A problem with the body as a whole is on `tasks`. Nothing is saved.

```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "tasks[1].subtasks[0].title": [ "The Title field is required." ],
    "tasks[2].groups": [ "Group 'TaskTracker' is ambiguous: it matches coding/TaskTracker, work/TaskTracker. Name it by its path." ],
    "tasks[3].blockedBy": [ "No task of this import has the key 'build'." ]
  }
}
```

**Response.** `201` with:

- `items`: every task created, as it is now (with `blockedBy`, `blocked` and `blocking` filled in), as a flat list: the top-level tasks first, in the order sent, then the subtasks of each top-level task in turn, depth first (a task, then its own subtasks). Build the tree from `parentId`.
- `keys`: the id each key was given, `{ "login": 41 }`.
- `tasksCreated`, `groupsCreated`, `milestonesCreated`: what the import added.

There is no `Location` or `ETag` header (it is not one resource): use each item's `version`.

**Saving and cost.** Every task is checked and staged in memory, like a bulk complete, and everything is saved in one save, with a fixed number of reads whatever the size: one for the groups (when any group or milestone is named), one for the milestones (when any milestone is named), one for the last top-level rank, and two for the response. The save itself is sent in batches of statements, so a larger import takes a few more commands, never one per task. No `If-Match`: nothing that exists is changed. If another request creates or deletes a group or milestone the import uses at the moment it saves, the save fails and nothing is saved: the names are looked up again and the answer is the 400 they give now, or, when they are all fine now (say the other request created the same missing group), 409 "Conflicting change": retry it.

## Templates (copying a task tree)

A template is **any ordinary task tree**: an event checklist, a release checklist reused for every release. There is no template flag; keep them in a group named e.g. `Templates` if you want to find them. `POST /api/tasks/{id}/copy` copies the task and, by default, its whole tree of subtasks as new tasks, **all or nothing** (one save), with the dates moved to a new anchor, such as the next release.

```http
POST /api/tasks/12/copy
Content-Type: application/json

{ "title": "Release v0.4 checklist", "milestoneId": 4, "groupIds": [1] }
```

All fields are optional, and the body can be left out altogether (a plain copy, last in the top-level list):

| Field | Notes |
|---|---|
| `title` | The title of the copy of the task itself (the subtasks keep theirs). Up to 200 characters, not blank |
| `parentId` | Puts the copy last under this task, which must be a valid parent for an open task, by the same rules as a create (a `Done` task, or one under a `Done` task, is a 400 on `ParentId`; so is an unknown id). Without it, the copy goes last in the top-level list. It may be one of the template's own subtasks |
| `milestoneId` | Aims **every** copied task at this milestone; it must exist (400 otherwise), a `Reached` one is allowed. Without it, each copy keeps the milestone of its template task. Also the new anchor of the dates, unless `anchorDate` is given |
| `anchorDate` | The date the dates move to (a wall-clock time like `dueDate`), see below. Takes precedence over the target date of `milestoneId` |
| `groupIds` | Replaces the groups the copy of the task itself is directly in (up to 20; `[]` puts it in none). Left out, it keeps them. Subtasks inherit groups as any subtask does, and keep the groups they are directly in |
| `includeSubtasks` | `true` (the default), or `false` to copy the task alone |

**Dates.** The template's *anchor* is the target date of its root task's milestone, if the root has a milestone with a target date; otherwise the root's `dueDate`, then its `scheduledDate`. The new anchor is `anchorDate`, else the target date of `milestoneId`. Every `dueDate` and `scheduledDate` in the tree moves by `new anchor - old anchor`, time of day included, so the gaps between them are kept ("2 weeks before the release" stays that). The date the anchor was taken from lands exactly on the new anchor: the root's own `dueDate` (or `scheduledDate`) when that was the anchor. When the anchor was the root's milestone target date, it is that target that lands on the new anchor, and the root's own `dueDate` keeps its distance from it (2 days before the release stays 2 days before the new one). With no new anchor (neither `anchorDate` nor `milestoneId`) the dates are copied as they are.

- A new anchor for a template that has dates but no anchor (its root has no milestone target, no `dueDate` and no `scheduledDate`) is a 400 on `AnchorDate` (or `MilestoneId`, when the milestone was the anchor). Give the root a date, or copy without an anchor.
- A `milestoneId` whose milestone has no target date, with no `anchorDate`, is a 400 on `MilestoneId` too, when the template has dates to move. With `anchorDate` it only says where the tasks are aimed.
- A template **without any date** has nothing to move, so it needs no anchor: it can be copied into any milestone, with or without a target date.
- A move that would put a date, or the `UNTIL` of a recurrence rule (below), outside the dates the API can store is a 400 on `AnchorDate`, reported once ("Moving the dates by 10000 days would take some of them, or the UNTIL of a recurrence, out of range."), not once per date.
- `followUpDate` belongs to a `Waiting` task, and a copy is never `Waiting`, so no follow-up date is carried.

**`UNTIL` moves with the dates.** When the dates move, the `UNTIL` in a task's recurrence rule moves by the same amount, so a series ends the same distance after its dates as it did (a copy due in 2027 does not end in 2026, which would finish it at its first completion). It keeps its format: `UNTIL=20261231T180000` and `UNTIL=20261231T180000Z` move by exactly the delta; a date-only `UNTIL=20261231` lasts to the end of that day, so the end of the day moves by the delta and the new `UNTIL` is the day that lands on. That is the delta itself when it is a whole number of days, and otherwise rounds so the date is never *before* the moved dates (the template's last occurrence, and the copy's matching one, stay in the series): for due `2026-12-01 18:00` and `UNTIL=20261201`, moved to `2027-01-01 09:00` (30 days 15 hours), the new `UNTIL` is `20270101`. `COUNT` is a number of occurrences, not a date, and is left as stored. With no new anchor the dates, and the `UNTIL`, are copied as they are. An `UNTIL` that would move out of range is the 400 above.

**What is copied, per task:** title, description, priority, tags, links, assignee, location and coordinates, reminders, `progressTarget` and `progressUnit` (its `progress` starts at 0, see "Progress"), the groups it is directly in, `recurrence` and `repeatFrom`, its place among its siblings (the same order), and the moved dates, plus `blockedBy` (see below). Recurring tasks are copied as open recurring tasks with their rule as stored (only its `UNTIL` moves, see above), so a template whose series has run out (`COUNT` used up) has a copy whose series has run out too.

**Not copied:** notes, the completion log, `completionCount`, `createdAt` and `completedAt` (the copies are created now, `updatedAt` too), the wait (`waitingOn`, `followUpDate`) and `linkedTaskId`. `linkedTaskId` says "this task follows up on that earlier one"; the copy is a new, independent piece of work that follows up on nothing, and keeping the link would also stop the earlier task from being deleted for no reason the copy's owner chose.

**Status of the copies.** `Backlog` stays `Backlog`. Every other status becomes `ToDo`: `Done`, `InProgress`, `Waiting` and `InReview` mean "a step done or begun in the template", and a copy is work still to do. A `Cancelled` **subtask is a dropped step: it is not copied, and neither is anything under it**. (The task you copy is always copied, whatever its status, so copying a `Cancelled` task gives a `ToDo` one.) A template that is `Done` may therefore be copied into open work.

**Dependencies.** A `blockedBy` link between two copied tasks is remapped: the copy is blocked by the copy of its blocker. A link to a task that is **not copied but is below the copied root**, at any depth, is **left out**: a dropped `Cancelled` step or anything under it (such as a `ToDo` subtask of a dropped step), or, with `includeSubtasks: false`, any subtask of the template. A template is kept open for reuse, so the copy would be blocked by those template tasks for good. (The root being blocked by its own subtask is the usual case: a "Release" blocked by its subtask "QA" is, without its subtasks, simply not blocked.) A link to a task outside the root's subtree (another task) is kept as it is, so the copy is blocked by that same task. Not covered: a blocker that is a *sibling* of the root outside the copied sub-checklist (the root is a subtask itself, and is blocked by a sibling of its own, or by a task under a sibling) is outside the subtree, so it is kept like any other outside task; when copying a part of a bigger tree, check what those siblings block.

**Limits.** At most 1000 tasks in the copy, counting the root and subtasks at every level and not counting the dropped ones (a 400 on `IncludeSubtasks`, with nothing created). A copy goes through the same checks as a create (title, dates, recurrence), so the problems of a stored task that no longer passes them are reported as `tasks[<id in the template>].<field>`, the root's too (`tasks[12].title`), never by the bare member name, which is for the problems of the request body (`Title`, `AnchorDate`...). A problem with no member of its own is reported as plain `tasks[<id>]`.

**Response.** `201` with the `Location` and `ETag` headers of the new root, and the body `{ "root": {...}, "items": [...], "tasksCopied": 5 }`: `root` is the copy of the task itself, `items` every copy as it is now (with `blockedBy`, `blocked` and `blocking` filled in), flat, the root first and then its subtasks depth first (a task, then its own subtasks, in order), `tasksCopied` the length of `items`. Build the tree from `parentId`. 404 for an unknown task. Any 400 saves nothing.

**Saving, cost and races.** The template is only read, never changed (its `version` stays), and there is no `If-Match`. It is read once: a query per level of subtasks, and a fixed number (the root, its groups and blockers, the milestones, the last rank, and two for the response) however many tasks, plus, only when a copied task is blocked by a task that is not copied, one query per level of its ancestors (ids only) to tell whether that task is below the root, then one save in batches of statements, so a bigger tree takes a few more commands, never one per task. If the template changes while the copy is made (a subtask added, a date edited), the copy is whatever was read; nothing is half-copied. If a group, milestone or parent the copy points at is deleted at the moment it saves, the save fails and nothing is saved: the checks are made again, so the answer is the 400 they give now, or, when they are all fine, 409 "Conflicting change": retry it.

## Links

Tasks and groups can carry web links (a ticket, a document, a repository): `links` is a list of `{ "url", "label", "thumbnailUrl" }`, at most 20, kept in order. They are stored in the row as a JSON array, the way `tags` are, and replaced as a whole list:

- On a task, `POST`, `PUT` and `PATCH` all accept `links`. A `PUT` that leaves it out clears the links; a `PATCH` that leaves it out keeps them, and `null` or `[]` clears them.
- `PUT /api/tasks/{id}/links` with `{ "links": [...] }` sets only the links, and also works on a `Done` task.
- On a group, `POST` and `PUT` accept `links` (a `PUT` that leaves it out clears them) and every group response returns them.
- `url` must be an absolute `http` or `https` URL (at most 2000 characters), `thumbnailUrl` follows the same rule when given, and `label` is up to 200 characters. Blank `label` and `thumbnailUrl` values are stored as `null`. A problem is a 400 on `Links`, saying which entry it is.

## Reminders

A reminder says when a task should be brought to someone's attention, before its date. The API stores reminders and works out their times; it sends nothing itself. A notifier (a script, a scheduled job, a phone app) asks the API what is due.

```json
{ "title": "Pay the rent", "dueDate": "2026-12-01T09:00:00", "reminders": [ { "minutesBefore": 1440 }, { "minutesBefore": 60, "of": "Due" } ] }
```

- Each reminder is `minutesBefore`: a whole number of minutes from 0 to 525600 (one year), counted back from a date. `of` says which date: `Due` (the task's `dueDate`, the default) or `Scheduled` (its `scheduledDate`).
- At most 5 reminders a task. Duplicates (the same minutes and the same date, a missing `of` counting as `Due`) are merged before the limit is counted. The list comes back sorted by `minutesBefore`, smallest first, then `Due` before `Scheduled`.
- The list is replaced as a whole, like `tags`: `POST`, `PUT` and `PATCH` take `reminders`. A `PUT` that leaves it out clears them, a `PATCH` that leaves it out keeps them, and `null` or `[]` clears them.
- **A reminder without a time.** A `Scheduled` reminder on a task with no `scheduledDate` (or a `Due` one with no `dueDate`) is still stored and returned. It has no time: it is left out of `reminderTimes`, and it never matches the filter below. It counts again once the task has that date.
- `reminderTimes` (read-only) are the times the reminders fire: each reminder's date minus its `minutesBefore`, for the task's current dates, sorted.
- **Recurring tasks.** The reminders are relative to the dates, so they follow a recurring task: when it is completed or skipped, its `reminderTimes` are the next occurrence's, with no change to the reminders themselves.
- **Finding what is due.** `GET /api/tasks?remindFrom=2026-12-01T08:00:00&remindTo=2026-12-01T09:00:00` returns the tasks with any reminder time in that range. Both ends are wall-clock times with no offset and both are inclusive; either can be left out. A time sent with `Z` or an offset (`+01:00`) is a 400, since it would otherwise be moved to the server's zone and shift the window. A notifier asks for the window since its last run. Done and Cancelled tasks are never reminded, so they never match. The matching is one SQL statement over the reminders stored with each task, so paging and `total` apply to it like any other filter. Reminders are JSON inside the task row and nothing indexes them, so each poll reads the reminders of every task: fine for a personal list, the first thing to revisit at a much larger size.
- **Done tasks.** A `Done` task's reminders are locked with the rest of it (`PUT` and `PATCH` are 409 until it is reopened). They are part of the finished work, not organisation, so there is no endpoint for them. Reopening the task makes them count again.

## Progress

Progress says how far a task has got towards a measure: 120 of 300 pages, 40 of 100 EUR. It is a number, an optional target and an optional unit.

```json
{ "title": "Thesis draft", "progress": 120, "progressTarget": 300, "progressUnit": "pages" }
```

- `progress`: a number of 0 or more, up to 4 decimal places. Optional. With no `progressTarget` it is a plain counter.
- `progressTarget`: a number above 0. Optional: the measure to reach.
- `progressUnit`: what they are counted in, e.g. `words`, `pages` or `EUR`: up to 20 characters after trimming, and blank is none. It needs a `progress` or a `progressTarget`, so a unit on its own is a 400 on `ProgressUnit`.
- `progressPercent` (read-only): `progress` as a percentage of `progressTarget`, rounded to 1 decimal place. It can go over 100 (450 of 300 is `150.0`). It is `null` when either value is missing.
- They can be set on create, with `PUT` and with `PATCH` (`null` clears a field). The rules above are checked on the result of a `PATCH`, so clearing the last measure a unit needs is a 400. On a `Done` task they are locked like the other fields.
- **Recurring tasks.** Each occurrence starts over. When a recurring task moves on (`complete`, `skip`, or a bulk complete), its `progress` goes back to 0 if it has a `progressTarget`. The target and the unit are kept. A task without a target keeps its counter, which keeps counting.
- **Copies.** A copy of a task (see "Templates") starts over too: its `progress` is 0, with the target and unit kept. A plain counter with neither a target nor a unit has no progress in its copy, and a copy with only a unit starts at 0, since a unit needs a value.

## Assignee

`assignee` says who a task is for, or who did it. It is free text of up to 100 characters after trimming, and blank means none.

```json
{ "title": "Send the quote", "assignee": "Sam" }
```

- **It is not tied to an account and grants nothing.** Nothing is limited to the assignee; the value is only a label.
- `GET /api/tasks?assignee=Sam` returns the tasks whose assignee is `Sam`. It is an exact match ignoring case, so `sam` finds the same tasks and `Sam Jr` does not. An empty `assignee=` is no restriction, as with every other filter, so there is no filter for unassigned tasks.
- `PUT /api/tasks/{id}/assignee` sets it on its own, **Done tasks included**. Who did a task is often only known after it was finished, so the assignee is organisation, not part of the finished work. The body is `{ "assignee": "Sam" }`, or `{ "assignee": null }` to clear it. It works exactly like `PUT /api/tasks/{id}/milestone`: `updatedAt` is left alone, `version` moves on, and `If-Match` applies.
- On create, `PUT`, `PATCH`, import and copy it behaves like the other fields: a `PUT` that leaves it out clears it, a `PATCH` that leaves it out keeps it, and `null` clears it.

## Location

A task can say where it happens: `location` is free text (a place name or an address), and `latitude` and `longitude` are optional coordinates that come together. Neither needs the other. The API only stores them: it looks nothing up and calls no map service.

```json
{ "title": "Collect the parcel", "location": "Korenmarkt 1, Gent", "latitude": 51.0545, "longitude": 3.7219 }
```

On create, `PUT`, `PATCH`, import and copy they behave like the other fields, and they are locked while the task is `Done`.

## Calendar

Tasks with a date can show up in Google Calendar, Outlook, Apple Calendar or any app that subscribes to a calendar address.

1. `POST /api/calendar/token` makes the address and returns it. It is shown only once, because only its hash is stored.
2. Give that address to the calendar app ("subscribe" or "from URL"). The app needs no key or sign-in.
3. `POST` again to replace it, or `DELETE /api/calendar/token` to switch the feed off.

- The feed has the open tasks (subtasks included) that have a due or scheduled date. A due date is the event `Due: <title>`, a scheduled date the event `<title>`; the description, location and coordinates go along.
- Times are wall-clock values without a time zone, like the tasks' own. A time of `00:00` or `23:59` makes an all-day event; any other time lasts 30 minutes.
- A repeating task shows its current occurrence only.
- With accounts on, each account has a feed of its own tasks, and switching one on or off leaves the others alone.
- **The address is a password.** Anyone who has it can read the dated tasks, and it is part of the request path, so a proxy that logs paths logs it.
- An online calendar can only read the feed if it can reach the server, and the name it uses must be in `AllowedHosts` (see "Deployment / security"). Calendar apps refresh subscriptions on their own schedule, sometimes hours apart.

`GET /api/tasks/{id}/calendar.ics` downloads one task as a file instead: a copy that later changes don't follow.

## Groups

A group is a project or a general direction: `TaskTracker`, `coding`, `home`. A task can be in several groups at once, and groups nest through `parentId`, so `TaskTracker` can sit inside `coding`.

| Field | Notes |
|---|---|
| `id` | Assigned by the server |
| `name` | Required, up to 100 characters, and it can't contain `/` (400 on `Name`, on create and on update): an import names groups by path (`coding/TaskTracker`), so a name with a `/` could never be told from one. A group that already has a `/` in its name from before this rule keeps working, but an import can't name it (it is refused, not split into groups), and a `PUT` for it has to rename it. Unique among the groups with the same parent, ignoring case (409 otherwise); the same name is fine under different parents |
| `description` | Optional, up to 500 characters |
| `color` | Optional, `#rrggbb` (stored in lower case), for a UI |
| `archived` | `false` by default. Hides a group you are done with without deleting it; its tasks stay in it |
| `links` | Web links, same shape and rules as on a task (up to 20; see "Links"). Replaced as a whole list, so a `PUT` that leaves it out clears them |
| `parentId` | Nests the group inside another. Must exist, cannot be the group itself or one of its own subgroups |
| `activeMilestoneId` | Maintained by the server: the group's `Active` milestone ("current dev", e.g. the release being worked on), or `null`. Read-only: it is set by activating a milestone (see "Milestones") |
| `lastReachedMilestoneId` | Maintained by the server: the group's milestone with the latest `reachedAt` ("current released"; a tie goes to the higher id), or `null` when none was reached. Read-only |
| `taskCount` | Maintained by the server: tasks directly in this group (not those only in a subgroup, or only as subtasks of a task in it) |
| `totalTaskCount` | Maintained by the server: tasks in this group or in any group below it, at any depth, each task counted once even if it is in several of them. Subtasks count too (see "Groups" below). Archived subgroups count, and so do `Done` tasks. It equals `total` from `GET /api/tasks?groupId=<this group>` with no other filter. |
| `version` | Maintained by the server: changes on every write to the group's own fields (not when tasks join or leave it). Same value as the `ETag` header |

| | |
|---|---|
| `GET /api/groups` | Every group as a flat list ordered by name (build the tree from `parentId`). `archived=false` hides archived groups, `archived=true` shows only them. Both counts, and the two milestone ids, are worked out for the whole list with a fixed number of queries, not one per group. |
| `GET /api/groups/{id}` | One group (with an `ETag` header), or 404 |
| `POST /api/groups` | Create (201 with `Location` and `ETag` headers) |
| `PUT /api/groups/{id}` | Replace every editable field. Anything left out is cleared (`archived` goes back to `false`). Optional `If-Match`. |
| `DELETE /api/groups/{id}` | 204, or 409 while the group has subgroups, milestones or tasks. Archive it instead if you only want it out of the way. Optional `If-Match`. |

How tasks and groups fit together:

- A task is put in groups with `groupIds` on create and `PUT`, like any other field: a `PUT` that leaves it out takes the task out of all groups. Duplicates are merged and an unknown id is a 400 on `GroupIds`.
- **Nesting counts.** A task in `TaskTracker` is also in `coding`. `GET /api/tasks?groupId=<coding>` returns tasks in `coding` or in any group below it, at any depth, and `total` counts the same tasks. `groupIds` on a task only lists where it was put, so list just the most specific group.
- Several `groupId` values must all match: `groupId=1&groupId=2` returns tasks in both (each one counting its subgroups, and the subtasks of the tasks in them).
- **Subtasks inherit their parent's groups.** A subtask is in every group its parent task is in, and in the groups above those, at any depth. It is found by those groups' `groupId` filters and counted in their `totalTaskCount`, just as a task in a subgroup is found by the groups above it. Nothing is stored for it: `groupIds` on the subtask still lists only the groups it was put in directly, and moving it to another parent, or changing the parent's groups, changes its membership at once.
- **Done tasks can change groups.** A `Done` task cannot be edited until it is reopened (409), but which groups it is filed under is organisation, not the finished work, so `PUT /api/tasks/{id}/groups` works on any task and leaves `updatedAt` alone. The same goes for its links (see "Links").

## Milestones

A milestone is a target that tasks are aimed at: a release (`v0.29.1`), an event day, a design delivery, a course deadline. It belongs to a group, which is the project it is for (a project is just a group), or to none. A task points at one with `milestoneId`.

| Field | Notes |
|---|---|
| `id` | Assigned by the server |
| `name` | Required, up to 100 characters, and it can't contain `/` (400 on `Name`, on create and on update): an import names a milestone as `name` or `Group/name`, so a name with a `/` could never be told from a group and a name. A milestone that already has a `/` in its name from before this rule keeps working, but an import can't name it (it is refused), and a `PUT` for it has to rename it. Unique within its group, ignoring case (409 otherwise); the same name is fine in different groups. Milestones without a group count as one group |
| `kind` | Optional free-text label, up to 50 characters: `release`, `event`, `delivery`, `deadline`, anything |
| `description` | Optional, up to 500 characters |
| `targetDate` | Optional, when the target is. A wall-clock value without a timezone offset, like a task's `dueDate` |
| `status` | `Planned` (the default), `Active` or `Reached`. At most one `Active` milestone per group (409 otherwise; milestones without a group count as one group). `Reached` is only ever set by `reach` |
| `reachedAt` | Maintained by the server: when it was reached (the server's clock, like `updatedAt`); `null` unless `Reached` |
| `groupId` | Optional: the group (project) it belongs to. Must exist (400 otherwise) |
| `version` | Maintained by the server: changes on every write to the milestone's own row (not when tasks are assigned to it). Same value as the `ETag` header |

| | |
|---|---|
| `GET /api/milestones` | List, sorted by `targetDate` (milestones without one last), then `id`. `groupId` keeps one group's milestones; `status` (repeatable) keeps those with one of the given statuses. Not paged. |
| `GET /api/milestones/{id}` | One milestone (with an `ETag` header), or 404 |
| `POST /api/milestones` | Create (201 with `Location` and `ETag` headers). `status` can be `Planned` or `Active`. |
| `PUT /api/milestones/{id}` | Replace every editable field. Anything left out is cleared (`status` goes back to `Planned`). Optional `If-Match`. |
| `POST /api/milestones/{id}/reach` | Reach it (see below). Optional body `{ "moveOpenTasksTo": 6 }`. Optional `If-Match`. |
| `DELETE /api/milestones/{id}` | 204, or 409 while any task (open, `Done` or `Cancelled`) points at it. Optional `If-Match`. |

**Status.** `PUT` may set `Planned` or `Active`; sending `Reached` is a 400, because a milestone is only reached by `POST .../reach`. The one exception is a milestone that is already `Reached`: sending `Reached` for it keeps it that way (and keeps `reachedAt`), so it can still be edited. A `Reached` milestone can go back to `Planned` or `Active` with a `PUT`, which clears `reachedAt`. A second `Active` milestone in a group is a 409: reach the current one, or set it back to `Planned`, first. The database enforces this too (a unique index), so two requests racing to activate cannot both win.

**Reaching a milestone.** `POST /api/milestones/{id}/reach` marks it `Reached`, sets `reachedAt` and moves its open work on, all in one save (everything or nothing):

- **Open tasks** are the tasks pointing at it that are not `Done` and not `Cancelled`, whatever other statuses exist. They move to `moveOpenTasksTo` from the optional body when given, otherwise to the *next* milestone: the same group, not `Reached`, not this one, not dated before this one's `targetDate` (when it has one; undated milestones always count), the earliest `targetDate` (none last), then the lowest id. So an old `Planned` milestone that was forgotten never takes the work. The next milestone's own status is not changed: nothing is activated for you.
- `Done` and `Cancelled` tasks stay on the milestone: it is the record of what it delivered (and what was dropped).
- If there are open tasks and no next milestone, it is a 409 telling you to pass `moveOpenTasksTo` or create a milestone first, and nothing changes. With no open tasks it is simply reached, next milestone or not.
- `moveOpenTasksTo` must be an existing milestone other than this one and not already `Reached` (400 on `MoveOpenTasksTo` otherwise). It may be in another group.
- Each moved task gets a note (`kind` `Log`, see "Notes"): `Moved from milestone 'v0.29.1' when it was reached.`
- **A moved task is organised, not edited**, exactly as `PUT /api/tasks/{id}/milestone` would: its `version` moves on (an `If-Match` you hold for it goes stale) and its `updatedAt` is left alone. The same rule as for a `Done` task's groups and links, see "A Done task is locked until reopened".
- It takes `If-Match` for the milestone. A task changed by someone else while the move is saved makes the whole request fail (409, or 412 with `If-Match`) and saves nothing: retry it.
- The milestone the tasks move to is written as well, so **its** `version` moves on too. That way a reach of that milestone (or a change to it) at the same moment can't leave open tasks on a `Reached` milestone: one of the two requests fails (409, or 412 with `If-Match`) and a retry sees the new state.
- A task put on this milestone (`PUT .../milestone`) while it is being reached may end up on the `Reached` milestone without a note. That is the same as putting it there just after the reach, which is allowed.
- Already `Reached`: 200 and nothing changes (no new `reachedAt`, no moves, no notes), so a retry is harmless, even with a body. Like any other `If-Match` check, a stale one is still a 412.

```http
POST /api/milestones/3/reach
Content-Type: application/json

{ "moveOpenTasksTo": 4 }
```

Assigning a task to a `Reached` milestone is allowed (`milestoneId` on create, `PUT`, `PATCH` and `PUT .../milestone`), for history and imports. `GET /api/tasks?milestoneId=3` lists the tasks aimed at milestone 3, whatever their status.

**On groups.** A group response carries two read-only fields for its project details: `activeMilestoneId` (the `Active` milestone: what is in development now) and `lastReachedMilestoneId` (the milestone reached last: what is released now). A group cannot be deleted while it has milestones.

## Dependencies

A task can wait for other tasks: `blockedBy` is the list of tasks that must be finished (or dropped) first. A blocker can be any task: a sibling, an unrelated task, a `Done` one.

- **Setting it.** `POST`, `PUT` and `PATCH` accept `blockedBy`, replaced as a whole list like `tags` and `groupIds`: at most 20 entries, duplicates merged, returned sorted. A `PUT` that leaves it out clears it, a `PATCH` that leaves it out keeps it, and `null` or `[]` clears it. `PUT /api/tasks/{id}/blocked-by` with `{ "blockedBy": [2, 3] }` sets only the list, and also works on a `Done` task, exactly like `PUT /api/tasks/{id}/milestone`: `updatedAt` stays, `version` moves on, `If-Match` is honoured.
- **Validation** (each a 400 on `BlockedBy`): every id must be an existing task; a task can't block itself; the dependencies can't form a loop, through any chain up to 1000 tasks long (if 3 is blocked by 2 and 2 by 1, then 1 can't be blocked by 3). A loop is found by walking the chain of tasks that depend on this one, a level at a time, never a query per task. Only blockers being added are checked: the ones a task already has are left alone, so a status move or an edit that doesn't change `blockedBy` never fails on it.
- **`blocked`** is `true` when at least one task in `blockedBy` is **open**: neither `Done` nor `Cancelled`. A `Cancelled` blocker was dropped and a `Done` one is finished, so both unblock. It is worked out whenever the task is read, never stored, so reopening a blocker blocks its dependents again. It says nothing about the task's own status: a `Done` task whose blocker was reopened later also reads `blocked: true`. `blocking` lists the other side: the tasks this one blocks. Both are computed for a whole list in a fixed number of queries.
- **Filter.** `GET /api/tasks?blocked=true` returns tasks with an open blocker, `blocked=false` those without (the same definition of open); it combines with the other filters, e.g. `blocked=true&status=ToDo`.
- **What a blocker stops.** While a task is blocked, `POST .../start` and `POST .../complete` are 409 (title "Task is blocked", the detail lists the open blocker ids), and so is a `PUT` or `PATCH` that moves it to `InProgress` (a patch that also empties or changes `blockedBy` is judged by the list the task ends up with; a task that is already `InProgress` can still be edited). `skip`, `wait`, `review`, `cancel` and `reopen` are not blocked.
- **Deleting.** Deleting a task also deletes its `blockedBy` entries and every entry naming it as a blocker, in the same save. Being a blocker does **not** stop a delete (unlike being a `linkedTaskId` target): the tasks it blocked are simply unblocked, and, since their lists changed only through the delete, their `version` is left alone.
- **Storage.** The `TaskDependencies` table (`TaskId`, `BlockedById`, both foreign keys to `Tasks`, primary key on both columns, an index on `BlockedById`). SQL Server forbids two cascade paths from one table, so both keys are `NO ACTION` and the API removes the rows itself.

**Races.** The blocked check and the save are two steps, so, like the other checks that look at other rows (see "When two requests race"), two requests can slip through together:

- `complete` or `start` of a task whose only blocker is `Done` can succeed in the moment between its check and its save, if another request reopens that blocker right then. The outcome is the same as the `complete` having come just before the `reopen`, which is allowed (reopening a blocker never touches the tasks it blocked). The blocker's row is deliberately not written by the check, so completing a task never moves a blocker's `version` or makes two dependents of one blocker conflict.
- Two requests that each add the other as a blocker (A blocked by B, B blocked by A) can both pass the loop check and both save, leaving a loop. Both then read `blocked` (so neither can be started or completed), but everything else keeps working on them, cancelling and other edits included, and the loop is undone by editing `blockedBy` of either one, which works whatever its status.
- A task deleted while another request makes it a blocker cannot leave a dangling row: the foreign key refuses it, and the loser gets the 400 ("Task N does not exist") or, after a deadlock, a 409 to retry.

## Notes

A note is a short piece of text on a task: feedback you got, a decision and why it was made, or a plain log of what happened. Notes are **append-only**: you can add and read them, but not edit or delete one (there is no `PUT`, `PATCH` or `DELETE` on a note; those return 405). They go when their task is deleted.

| Field | Notes |
|---|---|
| `id` | Assigned by the server |
| `taskId` | The task the note is on |
| `body` | Required, up to 4000 characters, not empty or only spaces (400 otherwise). Leading and trailing spaces are removed |
| `kind` | Optional: `Feedback`, `Decision` or `Log` (any letter case is accepted; returned as written here). `null` when left out. Anything else is a 400 |
| `createdAt` | Maintained by the server, from the same clock and time zone as the task's own times |

```http
POST /api/tasks/5/notes
Content-Type: application/json

{ "body": "Sam prefers option B: cheaper and quicker to roll back.", "kind": "decision" }
```

- Notes can be added to a task in **any** status, `Done` and `Cancelled` included: a `Done` task is locked against edits, but you can still record how it went.
- Adding a note changes **nothing** about the task: its `version` (`ETag`) and `updatedAt` stay as they were, so an `If-Match` you hold stays valid, and `If-Match` is not used on notes. Notes live in their own table (`TaskNotes`), so the task row is never written.
- A note's `id` is only valid under its own task: `GET /api/tasks/2/notes/{id of a note on task 1}` is a 404.

## Completion log

Every successful `complete` and `skip` adds one entry to the task's completion log, saved together with the change to the task (both or neither). One-off and repeating tasks alike, so a repeating task's log shows which occurrences were done and which were skipped.

| Field | Notes |
|---|---|
| `id` | Assigned by the server |
| `taskId` | The task the entry is for |
| `completedAt` | When it was completed or skipped: the server's clock, the same reading as the task's `updatedAt` (and `completedAt`, for a completion) |
| `skipped` | `true` for a skip, `false` for a completion |
| `note` | The optional note sent with it, or `null` |
| `dueDate`, `scheduledDate` | The task's dates at that moment, before it moved on: the occurrence that was done or skipped. `null` when it had none |

`complete` and `skip` take an optional body for the note:

```http
POST /api/tasks/5/complete
Content-Type: application/json

{ "note": "Took longer than planned: the filter was clogged." }
```

- The body can be left out entirely (or be empty, or `{}`), and `complete` works exactly as it always has.
- `note` is up to 4000 characters. Leading and trailing spaces are removed first, so they don't count; blank text is stored as `null`. A longer note is a 400 on `Note`, and nothing is saved.
- `GET /api/tasks/{id}/completions` lists the entries newest first (ties by `id`), as `{ "items": [...], "total": n }`, with `limit` (1 to 500, default 100) and `offset`. 404 for an unknown task.
- The log never changes the task by itself: the task's `version` and `updatedAt` move exactly as `complete` and `skip` move them, and reading the log changes nothing. Entries are not edited or deleted on their own; they go when their task is deleted, and reopening a `Done` task keeps them.
- **Older tasks.** Tasks completed before V0.1.0 keep their `completionCount` and `completedAt`, but their log starts empty, since that history was never kept. So `completionCount` and the number of entries need not agree: don't work one out from the other. (Skips aren't counted in `completionCount` either.)
- **Tasks created as `Done`** (see "Creating a Done task") get one entry when their `completedAt` is given, at that time, and none without one.
- **The log is history.** Correcting a task's `completedAt` with `PUT /api/tasks/{id}/history` doesn't add, move or remove an entry.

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

A recurring task is **reset in place**: completing it moves its dates to the next occurrence and puts it back to `ToDo`, instead of creating a new task. The task itself only keeps `completionCount` and the last `completedAt`; which occurrences were done or skipped, and when, is in its completion log (see "Completion log").

`repeatFrom` decides what the next date is counted from:

- **`Schedule`**: the calendar. "Every Monday" stays on Mondays whether or not you finished on time. Completing early doesn't drift the schedule, and completing late jumps to the next future occurrence rather than replaying missed ones.
- **`Completion`**: when you actually did it. "7 days after I last did it" counts from today. Rules shorter than a day count from the minute you completed it.

Other details:

- Rules of a day or longer compare whole days, so a late task jumps to the next day after today. Rules shorter than a day compare exact times: a late task jumps to the next slot after now. A task left alone for just under two years on an every-minute rule can no longer be caught up and returns 409. That cap, and a time limit per request, are configurable (see "Deployment / security").
- The next date keeps the time of day, and `dueDate` and `scheduledDate` move together, so the gap between them stays the same.
- `COUNT` is the number of occurrences left, including the current one. The stored rule is rewritten after each completion (`COUNT=3` becomes `COUNT=2`), and missed occurrences (jumped over by a late completion) and skipped ones use up the count too.
- When the series runs out (`COUNT` used up or `UNTIL` passed), completing the task makes it `Done`. Reopening it then brings it back with its last dates and rule, so completing it again just finishes it (see "A Done task is locked until reopened").
- Completing a recurring task also resets its subtasks, at any depth: `Done`, `InProgress`, `Waiting` and `InReview` go back to `ToDo` (a `Waiting` one loses its `waitingOn` and `followUpDate`), while `Cancelled` and `Backlog` stay as they are.
- There is no undo for a recurring completion: the task is not moved back. The completion log keeps the dates of the occurrence that was completed.
- A recurring task's reminders follow its dates, since they are counted back from them (see "Reminders"). Its progress starts again at 0 with each occurrence when it has a `progressTarget` (see "Progress").

### Skipping an occurrence

`POST /api/tasks/{id}/skip` is for an occurrence you are not going to do (you were away, it wasn't needed this week). It moves the task on **as `complete` does**, from any open status: back to `ToDo` (without a wait), subtasks reset, and a `COUNT` goes down by one. The differences:

- **Where the next date is counted from.** With `repeatFrom: Schedule`, exactly as `complete`. With `repeatFrom: Completion`, a skip before the occurrence is due counts from that occurrence, not from now, so the task always moves past the one you skipped (a daily task due tomorrow, skipped today, is next due the day after tomorrow). A skip after it was due counts from now, like a completion.
- It is not counted: `completionCount` and `completedAt` stay as they are (`updatedAt` and `version` do move). The log entry has `"skipped": true`.
- Open subtasks don't block it, since that occurrence isn't being done; they are reset for the next one as usual.
- Only a repeating task can be skipped. A one-off task has no next occurrence, so it is 409 (complete or cancel it instead), as is a `Done` or `Cancelled` task.
- **The last occurrence.** When the skip uses up the series (`COUNT` reaches its end or the next date is past `UNTIL`), the task becomes `Done`, as `complete` would make it. Its `completedAt` stays at its last real completion (or `null` if it never had one), and a `Done` task cannot have open work, so for this skip open subtasks do block it (409, naming them), as they block `complete`.
- It takes `If-Match` and the same optional `{ "note": "..." }` body as `complete`, and races the same way (see "When two requests race").

## Bulk operations

`POST /api/tasks/bulk/complete` completes several tasks in one request, **all or nothing**: either every task in it is completed, or none is and nothing is saved.

```http
POST /api/tasks/bulk/complete
Content-Type: application/json

{ "ids": [4, 5, 6], "note": "Cleared out before the move." }
```

- **Request.** `ids` is required: between 1 and 100 task ids (a 400 on `Ids` otherwise), duplicates merged before they are counted. An id that is not a task is a 400 on `Ids` too, and all of them are listed together (`"Tasks 9, 12 do not exist."`). `note` follows the rules of the note of `complete` (see "Completion log"): trimmed, blank stored as no note, up to 4000 characters after trimming (a 400 on `Note`). Every problem of the request is reported in the same 400.
- **What each task gets.** Exactly what `POST /api/tasks/{id}/complete` gives it: any open status is fine (`Done` and `Cancelled` are refused); an open blocker or open subtask refuses it; a repeating task moves on to its next occurrence (and goes back to `ToDo`, with its subtasks reset); a one-off task becomes `Done`. Every task gets one completion-log entry with the note, and its `completionCount`, `completedAt` and `updatedAt` move as they do for `complete`. It is the same code, not a copy of it.
- **Order inside the batch.** A task's open subtasks and open blockers that are **in the same batch** don't stop it. The batch is worked through with children before parents and blockers before the tasks they block, whatever order the ids were sent in (of the tasks that can go next, the one sent first goes first). So a parent can be completed together with its whole checklist, a blocker together with what it blocks, and a task whose other subtask or blocker is outside the batch is still refused. Only a task the batch makes `Done` counts: a **repeating** subtask or blocker in the batch moves on to its next occurrence and is open again, so it still holds back its parent and the tasks it blocks, exactly as completing them one after the other would.
- **A repeating parent in the batch** resets its subtasks (at any depth, as in "Recurrence") **after** everything in the batch has been completed, since parents come after their children. A subtask that was completed in the same batch therefore comes back as `ToDo` in the response; its completion-log entry and `completionCount` stay.
- **Response.** `200` with `{ "items": [ ...tasks... ] }`: the tasks as they are after the change, one per distinct id, in the order their ids were sent (a repeated id counts at its first place), each with `blockedBy`, `blocked` and `blocking` filled in as for any other response. There is no `ETag` header (it is not one resource): use each item's `version`.
- **When something can't be completed:** one `409` titled "Some tasks cannot be completed" and nothing is saved, not even the tasks that could have been completed. `detail` says "Nothing was completed." and lists every refused task with its reason, and the `refused` field has the same by task id, in the order the ids were sent (it is not called `errors`, because its keys are task ids, not the field names a 400 uses):

```json
{
  "title": "Some tasks cannot be completed",
  "status": 409,
  "detail": "Nothing was completed. Task 7 is already Done. Task 9 is blocked by open tasks: 3. Task 12 has open subtasks: 13, 14.",
  "refused": {
    "7": [ "Task 7 is already Done." ],
    "9": [ "Task 9 is blocked by open tasks: 3." ],
    "12": [ "Task 12 has open subtasks: 13, 14." ]
  }
}
```

  A task is refused for being `Done` or `Cancelled`, for an open blocker or open subtask that is **not** completed by the batch (one that is itself refused counts as open, so the tasks that wait for it are listed too), or for a stored recurrence that can't be advanced. Tasks that wait for each other **in a loop** within the batch, through blockers and subtasks (a subtask blocked by its own parent, or two blockers left looping by a race, see "Dependencies"), can't be put in any order: they, and the tasks that wait for them, are refused as well, with a reason that says so.
- **Concurrency.** There is no `If-Match` (there is no single version to send). Every task in the batch is written, so each is saved against the version it was read with: if another request changes any of them between the read and the save (a completion, an edit, a move, a task its subtasks were reset by), the whole request fails with the usual 409 "Task was changed by another request" and nothing is saved, and a retry is safe (see "When two requests race"). A task completed by someone else in that moment is the same. A task deleted in that moment also fails the whole request: usually that same 409, or a 400 on `Ids` naming it, depending on which statement of the save notices first. Reading is cheap: a fixed number of queries whatever the number of tasks (one for the tasks, one for their open subtasks, one for blockers outside the batch, two for the response; a repeating parent adds one per level of subtasks, shared by all the parents in the batch), and one save.

## Concurrent changes

Two clients (or two clicks) can change the same thing at the same time. The API makes the outcome predictable: a write either goes through completely or saves nothing and says why. It never quietly overwrites a change it didn't see, and never fails with a 500 because another request got there first.

### Versions and ETags

Every task, group and milestone has a `version`, e.g. `00000000000007D1`. It is an opaque token (a SQL Server `rowversion`) that changes on every write. The single-item responses (`GET`, `POST`, `PUT`, `PATCH`, `start`, `wait`, `review`, `cancel`, `reopen`, `PUT .../groups`, `PUT .../links`, `PUT .../milestone`, `PUT .../blocked-by`, `PUT .../assignee`, `PUT .../history`, `move`, `complete`, `skip`) also carry it as a strong `ETag` header, in quotes: `ETag: "00000000000007D1"`. List responses have no per-item headers, so use each item's `version` field.

A task's version also moves on when only its groups, milestone, blockers, created and completed times or place in its list change (`PUT /api/tasks/{id}/groups`, `PUT /api/tasks/{id}/milestone`, `PUT /api/tasks/{id}/blocked-by`, `PUT /api/tasks/{id}/assignee`, `PUT /api/tasks/{id}/history`, its milestone being reached, `POST /api/tasks/{id}/move`, or its sibling list being renumbered, see "Order"), since `groupIds`, `milestoneId`, `blockedBy` and `rank` are part of the task. Another task's status changing (a blocker finishing) or a blocker being deleted does not move it: `blocked` is worked out from the blockers whenever the task is read. A group's version covers its own fields only, not `taskCount` or its milestone ids. A milestone's version covers its own fields only, not the tasks assigned to it, with one exception: a reach that moves tasks onto it moves its version on (see "Reaching a milestone").

### If-Match

`POST /api/tasks/bulk/complete`, `POST /api/tasks/import` and `POST /api/tasks/{id}/copy` take no `If-Match`: none is one resource (see "Bulk operations", "Import" and "Templates (copying a task tree)"). These accept an `If-Match` header: `PUT /api/tasks/{id}`, `PATCH /api/tasks/{id}`, `POST /api/tasks/{id}/start`, `wait`, `review`, `cancel` and `reopen`, `PUT /api/tasks/{id}/groups`, `PUT /api/tasks/{id}/links`, `PUT /api/tasks/{id}/milestone`, `PUT /api/tasks/{id}/blocked-by`, `PUT /api/tasks/{id}/assignee`, `PUT /api/tasks/{id}/history`, `POST /api/tasks/{id}/move`, `POST /api/tasks/{id}/complete` and `skip`, `DELETE /api/tasks/{id}`, `PUT /api/groups/{id}`, `DELETE /api/groups/{id}`, `PUT /api/milestones/{id}`, `POST /api/milestones/{id}/reach` and `DELETE /api/milestones/{id}`. Send back the ETag you read:

```http
PUT /api/tasks/1
If-Match: "00000000000007D1"
```

If the task or group has changed since, the answer is **412 Precondition Failed** (a ProblemDetails, title "Task has changed" / "Group has changed" / "Milestone has changed") and nothing is saved. Fetch it again, reapply your change and retry with the new ETag. That holds even when the other change lands in the moment between the API checking your ETag and saving, because the save itself checks the version.

`*` matches any current version. Several tags can be listed (`"a", "b"`). Weak tags (`W/"..."`) never match, as `If-Match` compares strongly. A bare token without quotes is accepted too.

**If-Match is optional.** Leave it out and the write applies to whatever the current version is, as before, so existing clients and the requests in `TaskTracker.Api.http` keep working unchanged. Making it mandatory (428 Precondition Required) would break every one of them for a benefit only some need: a quick "mark as done" doesn't need it, but a client that shows an edit form and saves it a minute later should send it, so it doesn't overwrite what someone else changed in between.

### When two requests race

- **Without If-Match**, a write that loses a race against another write to the same row (both read it, the other saved first) gets **409 Conflict** (title "Task was changed by another request") and saves nothing. It is a 409, not a 412, because the client asked for no precondition. Retrying is safe. Deleting something another request has just deleted is a 404.
- **With If-Match**, the same race is a 412, as above.
- **Completing twice at once** counts once. Of two simultaneous `complete` calls on a recurring task, one moves it to the next occurrence and bumps `completionCount`; the other gets 409 (or 412 with If-Match) and changes nothing, so the task never skips an extra occurrence and the completion log gets one entry. For a one-off task the second call gets 409, as a later one would (that one because the task is already Done). `skip` works the same way, also when it races a `complete`: only one of them moves the task on.
- **Bulk complete** writes every task in the batch, each against the version it was read with. If any of them is changed by another request first (including a plain `complete` of one of them), the batch gets 409 "Task was changed by another request" and **nothing** is saved, not even its other tasks; the other request's change stands. There is no 412, since there is no `If-Match`. Of two batches that share a task, one wins and the other fails whole.
- **Racing past a check.** Some checks look at other rows: a sibling group or milestone name being free, a group having no other `Active` milestone, a parent existing, a task, group or milestone having no children or tasks. Two requests can both pass the check and then collide in the database (the unique indexes on group and milestone names or on a group's `Active` milestone, a foreign key, or a deadlock between the two writes). The one that loses gets exactly the answer the check would have given it a moment later: 409 "Group name already used", 409 "Task has subtasks" / "Group has tasks" / "Milestone has tasks", or the 400 for a parent or group that no longer exists. Nothing is saved.

## Deployment / security

Out of the box the API is meant for one person on their own machine: open to anyone who can reach it, no cross-origin access, no rate limit. Everything below is opt-in through configuration, so local development and the tests are unchanged. Settings go in `appsettings.json`/`appsettings.Production.json` or, better for anything secret, in environment variables (`Section__Key`, with a double underscore).

| Setting | Default | What it does |
|---|---|---|
| `Auth:ApiKeys` | none (API open) | API keys accepted in the `X-Api-Key` header; with accounts on each entry is `email=key` |
| `Auth:Accounts:Enabled` | `false` | Turns on accounts, sign-in and a separate list per account (see "Web app") |
| `Auth:Accounts:AdminEmail` | none (no sign-up) | The account that approves people asking for one (see "Accounts in Docker") |
| `DataProtection:KeysPath` | the framework's default | Folder for the keys that sign session cookies; set it where the disk does not survive a rebuild |
| `Auth:LoginAttemptsPerMinute` | `5` | Sign-in attempts per client address per minute, while accounts are enabled |
| `Auth:SignUpAttemptsPerMinute` | `5` | Attempts to ask for an account per client address per minute |
| `Cors:AllowedOrigins` | none (no cross-origin) | Browser origins allowed to call the API |
| `AllowedHosts` | `localhost` (`*` in Development) | Host names the server answers to |
| `RateLimiting:Enabled` | `false` | Per-client request limit |
| `Recurrence:MaxOccurrencesScanned` | `1000000` | Most occurrences one `complete` or `skip` may scan |
| `Recurrence:ScanTimeBudgetMs` | `10000` | Longest one `complete` or `skip` may spend scanning (`0` = no limit) |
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
- With accounts off, an API key identifies a deployment or client, not a person. With accounts on it is written `email=key` and reads and writes that account's list; a key with no email, an unknown one or a disabled one gets `401`.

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

### Web app

- Set `Auth__Accounts__Enabled=true` and create the accounts with `create-user`.
- Set `AllowedHosts` to the host name people use, and `RateLimiting__Enabled=true`.
- Behind a reverse proxy set `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true` (and let only the proxy reach the app), so the sign-in throttle and the rate limit see each client's address.
- Persist the ASP.NET Core data-protection keys (`DataProtection__KeysPath` on a shared folder or volume). Without that, every rebuild of a container invalidates the session cookies.

### Recurrence limits

Finding the next date of a repeating task means stepping through its occurrences, which is cheap for normal rules but expensive for an every-minute rule left alone for a long time. Two limits keep one `complete` (or `skip`) request from running away:

- `Recurrence:MaxOccurrencesScanned` (default 1,000,000, enough for the documented every-minute task left for just under two years).
- `Recurrence:ScanTimeBudgetMs` (default 10,000), and the scan also stops when the client disconnects.

A task that hits a limit gets `409` and is left untouched. On an exposed API, lower them to what you want to allow (for example `Recurrence__MaxOccurrencesScanned=50000`, about five weeks of every-minute catch-up, and `Recurrence__ScanTimeBudgetMs=2000`).

### Time zone

The server decides what "today" is for recurrence, overdue checks and timestamps. By default that is the machine's local zone, so a container running in UTC shifts those dates from what you expect. Pin it:

```
Time__ZoneId=Europe/Brussels
```

Either an IANA id (`Europe/Brussels`) or a Windows id (`Romance Standard Time`) works, and daylight saving follows the zone. An unknown id stops the app at startup. Slim Linux images need the `tzdata` package (and ICU, so not `InvariantGlobalization`) for zones to be found. Stored dates are still wall-clock values with no offset, so changing the zone of a database that already holds tasks reinterprets them: pick the zone once and keep it.
