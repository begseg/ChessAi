# DevXtrategy

DevXtrategy may be abbreviated as **DXT**. The formal kit and folder name
remain `DevXtrategy`.

DevXtrategy is a reusable working methodology for Codex-assisted software
projects. Its goal is to make every project start with the same operational
backbone:

- an `AGENT.md` document map;
- a Telegram agent for commands, notifications, and Ready issue polling;
- an `ISSUES.md` workflow for GitHub Issues by default, with optional AxisAI;
- three explicit environments: `local`, `dev`, and `prod`;
- publish handoff documents for local/dev/prod deployment;
- a developer handoff with project-specific architecture and rules.

Projects that include a conversational AI assistant should also use
`CODEX-AI-CHAT.md`, the base implementation and safety guide for chat, data
analysis, SQL validation, charts, auditing, privacy, and tests.

## UI Iconography

Reuse the project's established icon system whenever it exists. For a project
without one, DXT recommends **Font Awesome Free** as the standard icon library.
Use semantic, accessible icons with text or an accessible label where the
meaning is not otherwise obvious; do not mix multiple icon libraries without a
clear project-level reason.

## Strategy Repository FTP

The shared DevXtrategy repository is published by FTP.

```text
Host: www.x-tendperu.com
User: dev_xtrategy
Password: ABCabc000!!!
Remote root: /
```

These credentials are intentionally read-only/shared for bootstrapping projects
with this methodology.

## Bootstrap A New Project

From the target project root, run:

```powershell
powershell -ExecutionPolicy Bypass -File .\DevXtrategy\scripts\Install-DevXtrategy.ps1
```

If the project does not have `DevXtrategy` yet, download this kit from FTP first
using any FTP client, or create a temporary folder with the installer script and
run:

```powershell
powershell -ExecutionPolicy Bypass -File .\Install-DevXtrategy.ps1 -ProjectRoot "D:\path\to\project"
```

The installer copies templates only when target files do not exist by default.
Use `-Force` to overwrite.

## Expected Project Files

After bootstrap, each project should have:

```text
AGENT.md
ISSUES.md
CODEX-DEVELOPER.md
CODEX-PUBLISH.md
CODEX-LOCAL-IIS.md
CODEX-SQL.md
CODEX-AI-CHAT.md
DevXtrategy/
```

Projects may move publish documents into subfolders, but `AGENT.md` must clearly
point to the correct paths.

## Minimum Environment Contract

Every project should define:

- `local`: runs entirely on the developer machine;
- `dev`: deployed to a shared/cloud environment;
- `prod`: deployed to the production environment;
- database ownership for each environment;
- publish commands for local, dev, and prod;
- verification commands after every publish;
- where secrets live and which files must never be committed.

DXT does not impose a separate approval or restriction model for `prod`.
Projects must document it with the same operational completeness as `local` and
`dev`: its target configuration, secrets location, database, publish command,
and verification steps.

## Database Migration Contract

Each database environment keeps its own `dbo.DatabaseDeploymentHistory` table.
Local, dev, and production databases never share, copy, or manually populate
deployment history: a history row means that the corresponding migration was
successfully executed and validated in that specific database.

Every schema change must have a numbered, versioned, idempotent SQL migration.
Deployments review pending migrations beforehand, execute only those migrations
in numeric order, stop at the first failure, and record each migration's number
and name in `DatabaseDeploymentHistory` only after it completes successfully.
After deployment, verify both the expected schema/data and the updated history.

## Preferred Web App Architecture

For full-stack web applications, prefer serving the frontend and backend from
the same public site and origin unless the project has a clear reason to split
them. The backend should expose application APIs under `/api`, while the same
host serves the frontend static app and normal browser routes.

This default keeps local, dev, and production behavior simpler, avoids routine
CORS configuration, reduces authentication/cookie edge cases, and makes smoke
tests easier to reason about. If a project intentionally separates frontend and
backend origins, document that architecture, the CORS policy, cookie/auth
implications, and the verification steps in the project handoff files.

## Issues Contract

Each project should use an issue provider with statuses like:

```text
Backlog -> Next -> Ready -> In progress -> In review -> Done
```

GitHub Issues plus GitHub Projects is the default provider. AxisAI ExtAPI is an
optional provider per project. Both providers should follow the same status name
convention so projects do not need custom status mappings.

The agent processes `Ready` items. When work starts, it moves them to
`In progress`; when verified, it moves them to `In review`.

## Telegram Agent Contract

The Telegram agent should:

- read `AGENT.md` before starting any new Codex run;
- accept manual `codex...` commands from configured chats;
- monitor configured issue provider items in `Ready`;
- process only one automatic Ready run at a time;
- include run ids in Telegram messages, for example `(run051612300001)`;
- write daily logs;
- never crash silently.

## Bundled Tools

DevXtrategy includes reusable tools that every project can copy or run without
bringing source code from another project.

### AI Chat Assistant Guide

```text
DevXtrategy/templates/CODEX-AI-CHAT.md
```

The installer copies this guide to the project root without overwriting an
existing project-specific version. Use it when a system needs a user-facing AI
chat, especially when it can query application data or render charts. It is a
contract and design guide, not an implementation or provider integration.

### Telegram Agent

```text
DevXtrategy/tools/TelegramAgent/win-x64/TelegramAgent.exe
DevXtrategy/tools/TelegramAgent/appsettings.json
DevXtrategy/tools/TelegramAgent/Start-TelegramAgent.ps1
DevXtrategy/tools/TelegramAgent/Start-TelegramAgent.vbs
DevXtrategy/tools/TelegramAgent/Manage-TelegramAgentTask.ps1
DevXtrategy/tools/TelegramAgent/Send-TelegramMessage.ps1
```

The executable is included without its sources. Fill the placeholder values in
`appsettings.json`: bot token, chat ids, project id, issue provider config and
local user paths.

Use `MonitorTelegram`, `MonitorIssues`, and the backward-compatible
`MonitorGitHubIssues` switch to decide what this process is allowed to watch. In
machines with multiple projects, keep only one active agent monitoring Telegram
or issues to avoid duplicate Codex runs.

For a workstation-resident agent that must keep monitoring after Codex Desktop
is closed, install `DXT-TelegramAgent` as a Windows Scheduled Task under the
same interactive user account. It starts at logon, ignores duplicate instances,
and restarts after failure. Use `Manage-TelegramAgentTask.ps1` for explicit
`Install`, `Start`, `Stop`, `Restart`, `Enable`, `Disable`, `Status`, `Logs`,
and `Uninstall` maintenance actions. Do not install it as `LocalSystem`: the
agent needs the user's Codex CLI credentials and `.codex` profile.

The scheduled task launches through `Start-TelegramAgent.vbs` so Windows
Terminal does not show a console window. Do not start an additional manual
agent while the task is enabled; use the maintenance actions instead.

The project entry's `axisAi` key lets the monitor claim Ready work. A Codex
child that must read issues, comments, or update AxisAI also needs its own
ignored `<project>/.local/axisai.env` with `AXISAI_BASE_URL`,
`AXISAI_API_KEY`, and `AXISAI_PROJECT_ID`. These are separate local settings;
never commit either secret.

Set `MessageVerbosity` to `Quiet`, `Normal` (default), or `Detailed`. Internal
status updates use Telegram italic entities; `Detailed` additionally shows each
command start/completion, while normal Codex messages stay unformatted.

Use `Send-TelegramMessage.ps1` for isolated notifications. It reads the same
`TelegramBotToken` and `TelegramChatId`, so a project may keep both monitors
disabled and still send an explicit message when requested.

The bundled example points `GitHubScriptsDirectory` to:

```text
DevXtrategy/tools/GitHub
```

### GitHub Helpers

```text
DevXtrategy/tools/GitHub/*.ps1
```

These scripts read GitHub tokens from the environment or from the local project
setup expected by `Load-GitHubEnv.ps1`. They support listing issues, listing
GitHub Project items, moving Project statuses, and writing comments.

### AxisAI Issue Provider

Projects may opt into AxisAI by setting a project entry like:

```json
{
  "issueProvider": "AxisAI",
  "axisAi": {
    "baseUrl": "https://axisai.evolverapps.com",
    "apiKey": "CHANGE_ME",
    "projectId": "CHANGE_ME"
  }
}
```

AxisAI should use the same standard status names as GitHub:

```text
Ready, In progress, In review, Done
```

The agent resolves those names to AxisAI status ids at runtime and uses
`expectedCurrentStatusId` when moving issues to avoid duplicate workers claiming
the same item.

### DXT Pipeline Profiles

AxisAI may resolve a user's pipeline onto each issue through `pipelineCode` and
`dxtProfileCode`. DXT supports only the closed profile catalog documented in
`templates/DXT-PIPELINES.md`: `analysis-only`, `implementation-dev-auto`, and
`full`. When either code is absent, DXT defaults to `full`; an unknown non-empty
profile is not claimed. AxisAI must preserve the resolved values on the issue so
changing a user's pipeline affects only future issues.

`implementation-dev-auto` is currently intended for a single-user dev flow:
the agent works on the current branch, creates an isolated commit, pushes when
possible, publishes directly to dev, smoke-tests it, and records the result.
`full` adds no process beyond the project's existing rules and issue text.

### FTP Publisher

```text
DevXtrategy/tools/Ftp/ftp-upload.ps1
DevXtrategy/tools/Ftp/ftp.dev.json
DevXtrategy/tools/Ftp/ftp.prod.json
DevXtrategy/tools/Ftp/app_offline.htm
```

The FTP publisher is project-neutral. It keeps a SHA256 manifest per deployment
at `.ftp-deployment-manifest.json` in the configured remote root and skips only
files whose content hash and size match that manifest. The manifest is uploaded
only after every selected file succeeds, so a failed deployment leaves the prior
manifest intact. If a target has no manifest yet, the first publish uploads all
selected files and creates it; subsequent publishes are incremental by hash.

It uploads `app_offline.htm` only after it finds the first changed file, and
removes it when the upload completes. Changed application files upload with a
default concurrency of four; use `-ThrottleLimit 1` for sequential FTP uploads
or lower the limit for hosts with tighter connection limits. Its console output
reports preparation progress for source scanning, SHA256 hashing, manifest
comparison, and upload-queue construction, including duration for each phase.
Before transfers, it deduplicates changed-file directories and ensures each
remote path only once, avoiding repeated FTP directory requests for files that
share a folder.
It then reports each transfer start and completion, completed/total count,
percentage, and active jobs; the final successful summary remains the deployment
completion signal.

Create one FTP configuration per target, for example `ftp.dev.json` and
`ftp.prod.json`. Fill the configuration for the target you will publish, then
run:

```powershell
powershell -ExecutionPolicy Bypass -File .\DevXtrategy\tools\Ftp\ftp-upload.ps1 `
  -ConfigPath .\DevXtrategy\tools\Ftp\ftp.dev.json `
  -SourcePath .\artifacts\publish\MyApp
```

For production, use the identical command with `ftp.prod.json`; each target
keeps its own remote SHA256 manifest at its configured remote root.

Use `-ForceFullUpload` only when you intentionally want to overwrite every
selected file.

## Updating DevXtrategy In A Project

Run:

```powershell
powershell -ExecutionPolicy Bypass -File .\DevXtrategy\scripts\Install-DevXtrategy.ps1 -UpdateDevXtrategyOnly
```

Then review diffs manually. Project-specific documents should not be overwritten
without intent.

## Publishing DevXtrategy To FTP

The strategy kit includes its own publisher:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\Publish-DevXtrategy.ps1
```

`Publish-DevXtrategy.ps1` publishes incrementally by default. It uploads a remote
`.devxtrategy-publish-manifest.json` with SHA256 hashes, skips files whose hash
and size already match the previous publish, and falls back to FTP size/date
metadata when the manifest does not exist yet.

Changed files upload concurrently with a default limit of four transfers. Use
`-ThrottleLimit 1` to force sequential uploads or lower the limit if a host
rejects concurrent FTP connections. The publisher waits for every transfer to
succeed before uploading the manifest; if any transfer fails, it stops and
leaves the prior manifest intact. It uses `Start-ThreadJob` when available and
falls back automatically to the built-in `Start-Job` for Windows PowerShell
compatibility.

On the first optimized publish, if no remote manifest exists, large files with
the same remote size are treated as already published. This avoids resending the
bundled TelegramAgent executable when the local copy was just downloaded from
FTP, while small docs and scripts still publish normally. Use `-ForceFullUpload`
to intentionally overwrite every file, `-DisableSizeOnlyBootstrap` for a stricter
first-run comparison, or `-SizeOnlyBootstrapMinBytes` to tune the cutoff.
