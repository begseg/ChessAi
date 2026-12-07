# Developer handoff

## Stack

- .NET 10 LTS, ASP.NET Core Controllers, EF Core 10 and SQL Server.
- React 19, Vite, TypeScript, React Router, Redux Toolkit and Axios.
- Explicit mapping at security/domain boundaries; no generic repository or public EF entities.

## Local commands

```powershell
dotnet tool restore
dotnet restore ChessModern.sln
dotnet build ChessModern.sln
dotnet test ChessModern.sln
npm ci --prefix apps/chess-web
npm run build --prefix apps/chess-web
npm run test:e2e --prefix apps/chess-web
pwsh -File scripts/smoke-public-shell-e2e.ps1
pwsh -File scripts/smoke-admin-academy-e2e.ps1
node scripts/smoke-realtime-game.cjs
pwsh -File scripts/run-realtime-game-smoke.ps1
node scripts/smoke-matchmaking.cjs
node scripts/smoke-clock-dispatcher.cjs
node scripts/smoke-auth-rate-limit.cjs
node scripts/smoke-auth-account-rate-limit.cjs
node scripts/smoke-classroom-realtime.cjs
pwsh -File scripts/run-classroom-realtime-smoke.ps1
pwsh -File scripts/run-arena-realtime-smoke.ps1
```

The consolidated commands are `scripts/build-local.ps1` and `scripts/test.ps1`. The frontend build writes generated assets to `server/Chess.Api/wwwroot` (ignored by Git), so ASP.NET Core can serve the SPA and deep links from one origin.

`npm run test:e2e --prefix apps/chess-web` runs the Playwright smoke against a ready local API at `http://127.0.0.1:5080` by default. It opens the approved public landing, navigates to registration, validates the direct SPA deep link, then creates randomly named disposable accounts in `chess_local` to verify refresh-cookie restoration and the browser flow desafío→aceptación→partida. It uses installed Chrome by default; set `CHESS_E2E_BASE_URL` only to a loopback host and `CHESS_E2E_BROWSER_CHANNEL` if the local browser channel differs. It never makes a legacy request or prints the generated identity/password.

`scripts/smoke-public-shell-e2e.ps1` is the standard safe runner: it requires a ready loopback API, passes only that local base URL and browser channel to Playwright, and never starts, stops or reconfigures the API. Use `-ApiBaseUrl` only with `localhost`, `127.0.0.1` or `::1` and `-BrowserChannel` when Chrome is installed under another supported Playwright channel.

`scripts/smoke-admin-academy-e2e.ps1` starts a temporary loopback Kestrel instance with a random development-only bootstrap Administrator and creates disposable students. It checks Academy creation/grid/detail, Course, free Offering, active Enrollment, scheduled then open Classroom, configured HTTPS Jitsi URL, student attendance and the private Academy link revealed after that attendance; a second scenario checks public paid Offering, student reference submission, administrative observation, corrected resubmission, approval and activated access. It accepts `-Port`, `-BrowserChannel`, optional `-Grep` to execute a named Playwright scenario, and optional `-ApiAssemblyPath` for a separately compiled local API DLL when the user-visible host locks the normal build output. That path must be an existing local `.dll`; the runner rejects an occupied port, never prints credentials, and stops only its own host while leaving its disposable records solely in `chess_local`.

`scripts/smoke-realtime-game.cjs` is an explicit local-only smoke test. With the API already running on `localhost:5080`, it creates a game between two disposable local accounts and opens their two authenticated SignalR clients plus a third non-participant. It requires the two participants to receive the same `game.updated` v1 event after `e2-e4` and requires the third client to be rejected. When supplied with disposable bootstrap-admin credentials, it also creates a public Swiss tournament, registers the two players, starts its round and requires two anonymous spectator clients to receive the tournament game event. `scripts/run-realtime-game-smoke.ps1` is the standard runner for that complete path: by default it starts an isolated Kestrel instance on `127.0.0.1:5081`, with a one-process bootstrap administrator, and stops only that process on exit. It never stops an already-running API on `localhost:5080`; use `-Port` to select a free local port. Both scripts reject non-local URLs and never print credentials or tokens; disposable audit records remain only in `chess_local`.

`scripts/smoke-matchmaking.cjs` is also explicit and local-only. It registers two disposable local players, places them in the same quick-game queue and requires the first queued player and the later player to receive the same persisted game; it also retries a join and requires that it return that same game. It rejects non-local URLs and never prints passwords or tokens.

`scripts/smoke-clock-dispatcher.cjs` is a local-only, longer smoke test for the server clock. It creates a `1+0` game, joins the participant's private SignalR room and does not read the game while waiting. It requires the hosted worker to publish the persisted timeout result within 75 seconds. It rejects non-local URLs and never prints passwords or tokens.

`scripts/smoke-auth-rate-limit.cjs` is a local-only negative smoke test. It makes twelve failed login attempts against a random unregistered address and requires a `429`; it creates no account and prints neither the address nor a password/token. Wait one minute before other authentication smokes because the limit is partitioned by local IP.

`scripts/smoke-auth-account-rate-limit.cjs` is a local-only negative smoke test for the account quota. It sends five failed logins to one random unregistered identity using a normalized-email variant, requires the sixth to return `429`, and requires a different random identity to remain `401`. It creates no account and prints no email or password. Wait one minute after any login-rate smoke because the endpoint also has an IP quota.

`scripts/smoke-classroom-realtime.cjs` is a local-only Kestrel smoke test for the private classroom chat and shared annotations. It requires disposable local `CHESS_SMOKE_ADMIN_EMAIL` and `CHESS_SMOKE_ADMIN_PASSWORD` values, creates isolated academy/course/offering/session data plus three disposable accounts through protected APIs, and connects teacher, enrolled student and outsider over SignalR long polling. It requires the two authorized clients to receive the same persisted chat and annotation snapshots and the outsider to be rejected; it then disconnects the student, requires the authorized API to recover the missed message and annotation snapshot, reconnects the student and requires the next message and annotation delivery to both clients. It does not print account identifiers, credentials or tokens; its ephemeral records remain as local test audit data. `scripts/run-classroom-realtime-smoke.ps1` is the standard local runner: by default it starts isolated Kestrel on `127.0.0.1:5082`, generates a one-process bootstrap admin compatibly with Windows PowerShell and PowerShell modern, runs the Node smoke, clears its parent-process secrets and stops only that isolated host. It never stops an API already listening on `localhost:5080`; use `-Port` to select a free local port. The disposable account remains in `chess_local` as audit data.

`scripts/run-notification-realtime-smoke.ps1` runs the notification outbox/recovery smoke against a ready local API, `http://localhost:5080` by default. It validates private delivery, exclusion of a third account, durable recovery while disconnected and delivery after rejoin; it neither stops nor starts a host. Use `-ApiBaseUrl` only with another local loopback host. This intentionally keeps the SignalR clients colocated with the dispatcher that claims the durable outbox entry; distributed delivery requires an approved backplane and remains a separate release gate.

`scripts/run-arena-realtime-smoke.ps1` runs against the ready local API (`http://localhost:5080` by default), never starts or stops it, and creates only disposable `chess_local` accounts and Arena data. It verifies the full recipient-only Arena notification path: initial delivery to the waiting player, exclusion of an unrelated connection, durable recovery of an event missed while disconnected, and a new delivery after that player reconnects. Set disposable local `CHESS_SMOKE_ADMIN_EMAIL` and `CHESS_SMOKE_ADMIN_PASSWORD` in the calling environment; they must identify an Administrator on that same host. Like the generic notification smoke, it deliberately uses the active host because separate processes cannot deliver SignalR events to each other without an approved backplane.

`scripts/smoke-operational-metrics.ps1` builds the API into isolated output, starts it on `127.0.0.1:5084` by default with a one-process bootstrap administrator, and proves the protected operational metrics snapshot contains bounded route templates instead of a probe query value. It stops only its temporary host and leaves the main local API untouched.

`tools/Chess.LocalMigrator` is an explicit, isolated EF migration runner for the writable `chess_local` database. It requires its connection only through the temporary `CHESS_LOCAL_MIGRATOR_CONNECTION` environment variable, refuses any other catalog, reports pending migrations and model-target differences by default, and applies only when invoked with `--apply` after rejecting a mismatched target model; it never starts, stops or rewrites the API host.

`scripts/Publish-LocalArtifact.ps1` creates a single-site local publish bundle only in an empty output directory. It writes `artifact-manifest.json` with the SHA-256 and size of every published file plus the source EF migration identifiers; it never reads user-secrets, calls legacy or authorizes deployment. `scripts/Test-LocalArtifact.ps1` validates that manifest, requires `Chess.Api.dll` and the packaged SPA, and rejects published configuration containing connection strings. Example:

```powershell
$artifactPath = Join-Path $env:TEMP ("ChessFace-artifact-" + [Guid]::NewGuid().ToString('N'))
pwsh -File scripts/Publish-LocalArtifact.ps1 -OutputPath $artifactPath
pwsh -File scripts/Test-LocalArtifact.ps1 -ArtifactPath $artifactPath
```

Run the API and UI in separate terminals:

```powershell
dotnet run --project server/Chess.Api
npm run dev --prefix apps/chess-web
```

The Vite dev server proxies `/api`, `/hubs` and `/health` to the API. Production serves the compiled SPA and API from one origin.

## Design rules

- Domain time, identity, permissions, money, ratings and game outcome are server-authoritative.
- React route guards improve UX but never replace API authorization.
- No controller returns an EF entity or `IQueryable`.
- Every write accepts or derives an idempotency/concurrency boundary where duplication is material.
- Persisted moves use `expectedPly`, `rowversion` and a client-generated `commandId`; legal state always derives from the server's current FEN.
- The legacy is consulted only as read-only evidence.
- Every code, configuration, asset, dependency, test or documentation change must add a dated entry to `BITACORA_DESARROLLO.md` with scope, implementation, verification and pending work. It must not contain secrets.
