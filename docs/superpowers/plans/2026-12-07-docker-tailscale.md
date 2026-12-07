# Docker and Tailscale HTTPS Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Run TaskTracker in Docker Compose and open it at `https://tasks.<tailnet>.ts.net` from the owner's own devices.

**Architecture:** Four services: `db` (SQL Server), `db-init` (one-shot schema setup), `app` (the API serving the built web app, plain HTTP inside the compose network) and `tailscale` (terminates HTTPS and proxies to `app`). No service publishes a port. No application code changes.

**Tech Stack:** Docker Compose, .NET 9, Node 22, SQL Server 2025, Tailscale Serve, PowerShell 7.

**Spec:** `%DESIGN_FILES_ROOT%\All Notes\01 - Projects\TaskTracker\API\Versions\V0.4.0\README.md`

## Global Constraints

- **No commits, pushes or PRs.** Leave all changes uncommitted for the owner to review.
- Work on branch `feat/docker-tailscale`, created from `master` (`Development` is behind; leave it alone).
- The Tailscale device is named `tasks`.
- The `.\SQLEXPRESS` database is only read and backed up (`COPY_ONLY`), never changed.
- No service has a `ports:` entry. The app trusts forwarded headers, so only `tailscale` may reach it.
- Accounts and API keys stay off.
- Secrets live only in `.env` (already in `.gitignore`).
- Code changes end with `$env:GRAPHIFY_NO_BACKUP=1; graphify update .`
- Tasks 1–3 need only a running Docker engine. Task 4 needs the owner.

## Review Focus

1. A device called `tasks` already exists in the tailnet: Tailscale names the new one `tasks-1` and the app answers 400. Expected: noticed before data is moved (Task 4, step 3).
2. Tailscale device keys expire after 180 days by default and the app silently disappears. Expected: expiry switched off for `tasks` (Task 4, step 3).
3. The data move is run again after tasks were added in Docker. Expected: it refuses and changes nothing (Task 3, step 4).
4. The PC or Docker restarts. Expected: the app comes back by itself with its data (Task 4, step 6).
5. The `.env` script is run again after the database volume exists. Expected: `.env` is not overwritten, since SQL Server keeps the first password (Task 2, step 3).

---

### Task 1: The app image

**Files:**
- Create: `Dockerfile`, `.dockerignore`

**Interfaces:**
- Produces: an image that listens on port `8080`, runs `TaskTracker.Api.dll` in the Production environment, and serves the web app at `/`.

- [ ] **Step 1: Get Docker running.** `docker desktop start` (or ask the owner), then `docker version`. Expected: a Server section.
- [ ] **Step 2: Create the branch.** `git switch -c feat/docker-tailscale`
- [ ] **Step 3: Write `Dockerfile`** at the repo root, three stages:
  - `node:22-slim`: `npm ci` from `TaskTracker.Web/package*.json`, then `npm run build`. Vite writes to `../TaskTracker.Api/wwwroot`, so keep that folder layout in the stage.
  - `mcr.microsoft.com/dotnet/sdk:9.0`: restore (with the root `nuget.config`), copy the built `wwwroot` into `TaskTracker.Api/`, then `dotnet publish -c Release`.
  - `mcr.microsoft.com/dotnet/aspnet:9.0`: copy the publish output, `USER $APP_UID`, `ENTRYPOINT ["dotnet", "TaskTracker.Api.dll"]`.
- [ ] **Step 4: Write `.dockerignore`:** `**/bin`, `**/obj`, `**/node_modules`, `**/*.user`, `**/appsettings.Development.json`, `TaskTracker.Api/wwwroot`, `TaskTracker.Tests`, `.git`, `.env`, `graphify-out`, `docs`.
- [ ] **Step 5: Build and check.**

```powershell
docker build -t tasktracker:check .
docker run -d --rm --name tt-check -p 127.0.0.1:5181:8080 tasktracker:check
curl.exe -s -o NUL -w "%{http_code}`n" http://localhost:5181/health/live   # 200
curl.exe -s http://localhost:5181/ | Select-String "<title>"               # the web app's page
curl.exe -s -o NUL -w "%{http_code}`n" http://localhost:5181/sw.js         # 200
docker stop tt-check
```

If `npm ci` fails on a missing Linux binary, stop and report it; do not delete `package-lock.json`.

---

### Task 2: The compose stack

**Files:**
- Create: `docker-compose.yml`, `deploy/db-init.sh`, `deploy/tailscale-serve.json`, `scripts/new-env.ps1`, `.gitattributes`

**Interfaces:**
- Consumes: the `Dockerfile` from Task 1.
- Produces: compose project `tasktracker` with services `db`, `db-init`, `app`, `tailscale`; volumes `db-data`, `tailscale-state`; `.env` keys `MSSQL_SA_PASSWORD`, `APP_HOST`, `TIME_ZONE`, and optional `TS_AUTHKEY`.

- [ ] **Step 1: Write `docker-compose.yml`** with `name: tasktracker`:

| Service | Image | Settings |
|---|---|---|
| `db` | `mcr.microsoft.com/mssql/server:2025-latest` | `ACCEPT_EULA=Y`, `MSSQL_PID=Express`, `MSSQL_SA_PASSWORD`; volume `db-data:/var/opt/mssql`; healthcheck runs `SELECT 1` with `/opt/mssql-tools18/bin/sqlcmd -C -b`; `restart: unless-stopped` |
| `db-init` | same as `db` | `entrypoint: ["/bin/bash", "/deploy/db-init.sh"]`; `SQLCMDPASSWORD`; read-only mounts `./deploy:/deploy` and `./TaskTracker.Api/Data:/sql`; depends on `db` healthy; no restart |
| `app` | `build: .` | environment below; depends on `db-init` completed successfully; `restart: unless-stopped` |
| `tailscale` | `tailscale/tailscale:stable` | `hostname: tasks`, `TS_HOSTNAME=tasks`, `TS_STATE_DIR=/var/lib/tailscale`, `TS_SERVE_CONFIG=/config/tailscale-serve.json`, `TS_AUTHKEY=${TS_AUTHKEY:-}`; volume `tailscale-state:/var/lib/tailscale`; read-only mount `./deploy:/config`; `restart: unless-stopped` |

`app` environment:

```yaml
ConnectionStrings__TaskTracker: "Server=db;Database=TaskTracker;User Id=sa;Password=${MSSQL_SA_PASSWORD};TrustServerCertificate=True;MultipleActiveResultSets=True"
AllowedHosts: "${APP_HOST};localhost"
ASPNETCORE_FORWARDEDHEADERS_ENABLED: "true"
Time__ZoneId: "${TIME_ZONE}"
TZ: "${TIME_ZONE}"
```

- [ ] **Step 2: Write the two `deploy/` files and `.gitattributes`.**
  - `db-init.sh` (`set -euo pipefail`, `sqlcmd -S db -U sa -C -b -I`): if `OBJECT_ID(N'TaskTracker.dbo.Tasks')` is null, run `/sql/schema.sql`; otherwise run every `/sql/upgrade-to-v*.sql` in version order (`sort -V`). The upgrade scripts only add what is missing.
  - `.gitattributes`: `*.sh text eol=lf` (this machine has `core.autocrlf=true`).
  - `tailscale-serve.json`:

```json
{
  "TCP": { "443": { "HTTPS": true } },
  "Web": {
    "${TS_CERT_DOMAIN}:443": { "Handlers": { "/": { "Proxy": "http://app:8080" } } }
  }
}
```

- [ ] **Step 3: Write `scripts/new-env.ps1`.** If `.env` exists, print that it was left alone and exit 0. Otherwise write:
  - `MSSQL_SA_PASSWORD`: 32 random characters from letters and digits only, at least one upper, one lower and one digit (`;` and `$` would break the connection string or compose).
  - `APP_HOST`: `tasks.` + `MagicDNSSuffix` from `tailscale status --json`.
  - `TIME_ZONE`: the IANA id of `(Get-TimeZone).Id`, via `[TimeZoneInfo]::TryConvertWindowsIdToIanaId`.

  Check: run it twice. The second run leaves the file's hash unchanged, and `git status` does not list `.env`.
- [ ] **Step 4: Bring up everything but Tailscale.**

```powershell
docker compose up -d --build app
docker compose logs db-init        # schema applied, exit code 0
docker compose run --rm --no-deps --entrypoint wget tailscale -qO- --header "Host: localhost" http://app:8080/health      # Healthy
docker compose run --rm --no-deps --entrypoint wget tailscale -qO- --header "Host: localhost" http://app:8080/api/tasks   # an empty list
```

- [ ] **Step 5: Check the second start.** `docker compose run --rm db-init` takes the upgrade path and exits 0.
- [ ] **Step 6: Check the config.** `docker compose config` shows no `ports:` anywhere.

---

### Task 3: Moving the data, and the docs

**Files:**
- Create: `scripts/move-data-to-docker.ps1`
- Modify: `README.md` (new section "Running it in Docker", after "Setting up another machine")

**Interfaces:**
- Consumes: the services and `.env` from Task 2.
- Produces: `move-data-to-docker.ps1 [-SourceServer '.\SQLEXPRESS'] [-SourceDatabase 'TaskTracker'] [-Force]`

- [ ] **Step 1: Write the script.** In order, stopping at the first failure:
  1. Start `db` and `db-init`. If the Docker `Tasks` table has any row and `-Force` is absent, stop with a message and a non-zero exit.
  2. `BACKUP DATABASE ... WITH COPY_ONLY, INIT` to `C:\Users\Public\TaskTracker-move.bak` (the SQL service account can write there).
  3. Read the logical file names from the source's `sys.database_files`.
  4. Stop `app`, `docker compose cp` the file into `db`, and `RESTORE DATABASE [TaskTracker] ... WITH REPLACE, MOVE` both files into `/var/opt/mssql/data/`.
  5. Run `db-init` again (upgrades an older source), then start `app`.
  6. Print `Tasks`, `Groups` and `Milestones` counts from both sides and fail if they differ.
  7. In a `finally`: delete the backup file on both sides, and start `app` if it was stopped.
- [ ] **Step 2: Make a throwaway source.** Apply `schema.sql` to `.\SQLEXPRESS` with the database name replaced by `TaskTracker_movetest`, and insert one group.
- [ ] **Step 3: Move it.** `.\scripts\move-data-to-docker.ps1 -SourceDatabase TaskTracker_movetest`. Expected: `Groups 1 = 1`, exit 0, no `.bak` left.
- [ ] **Step 4: Check the refusal.** Insert one task into the Docker database, run the same command again. Expected: non-zero exit, and the task is still there.
- [ ] **Step 5: Clean up.** Drop `TaskTracker_movetest` and run `docker compose down -v`. This is safe only now, before the real data is moved and before Tailscale is signed in.
- [ ] **Step 6: Write the README section:** the commands from Task 4 in order, what the owner does in the Tailscale console, and these warnings: `docker compose down -v` deletes all tasks; after the move, `dotnet run` still uses the old `.\SQLEXPRESS` database; there are no backups yet; the SQL Server image needs an x86-64 machine.

---

### Task 4: Go live (with the owner)

**Interfaces:**
- Consumes: everything above.

- [ ] **Step 1 (owner):** In the Tailscale admin console, DNS page: MagicDNS on, then enable HTTPS certificates.
- [ ] **Step 2 (owner):** Run `.\scripts\new-env.ps1`, then `docker compose up -d --build`. Open the link from `docker compose logs tailscale` and sign in. (The link changes if the container restarts; use the newest. If it keeps expiring, put a one-time auth key in `.env` as `TS_AUTHKEY`.)
- [ ] **Step 3: Check the name and HTTPS.** `docker compose exec tailscale tailscale status` shows `tasks`, not `tasks-1`. Then:

```powershell
$h = (Select-String '^APP_HOST=(.+)$' .env).Matches.Groups[1].Value
curl.exe -sS -i "https://$h/health"   # 200, Healthy, and a Strict-Transport-Security header
```

The header shows the app saw the request as HTTPS. The first request can take a minute while the certificate is issued. Once the name is right, the owner chooses "Disable key expiry" for `tasks` in the console.
- [ ] **Step 4: Move the real data.** Stop any local API on port 5167, then run `.\scripts\move-data-to-docker.ps1`. Expected: matching counts.
- [ ] **Step 5 (owner):** Open the address on the desktop, the laptop and the Android phone (Tailscale on). Install the app from the phone's browser menu and open one task.
- [ ] **Step 6: Check a restart.** Turn on "Start Docker Desktop when you sign in", restart Docker Desktop, and repeat step 3. The tasks are still there.
- [ ] **Step 7:** Add a "Status" section to the V0.4.0 design note: what was checked, what was not, and the date.
