# Publish handoff

## Local

Build and test both stacks, apply reviewed migrations to `chess_local`, start the API, then smoke-test `/health/ready`, `/openapi/v1.json` and the SPA.

Create and verify a deployable local artifact in a new empty directory before any target handoff. Its manifest is an integrity record, not a deployment approval:

```powershell
$artifactPath = Join-Path $env:TEMP ("ChessFace-artifact-" + [Guid]::NewGuid().ToString('N'))
pwsh -File scripts/Publish-LocalArtifact.ps1 -OutputPath $artifactPath
pwsh -File scripts/Test-LocalArtifact.ps1 -ArtifactPath $artifactPath
```

The verifier rejects a missing SPA/API file, changed/missing hash, malformed manifest and published `ConnectionStrings`. The bundle is local-only and does not deploy, migrate, restart a host, access legacy or grant a release authorization.

Run the reproducible local preflight after the host is running:

```powershell
.\scripts\test-local-operational-preflight.ps1
```

It writes a JSON report to the OS temporary directory. The report records only runtime versions, artifact fingerprints, safe key presence and endpoint state; it never emits connection-string values or accesses legacy. A nonzero exit means a required local gate failed. It is not a publish authorization and deliberately reports deployment-only gates separately.

## DEV

`dev` is the shared deployment environment at `https://chessai.desa.evolverapps.com`; `local` remains the developer-machine environment. DEV is published from an already validated artifact through the DXT FTP publisher:

```powershell
$env:CHESSAI_DEV_DB_CONNECTION = '<secret supplied by the environment>'
$env:CHESSAI_DEV_GOOGLE_CLIENT_ID = '<optional Google OAuth client id>'
$env:CHESSAI_DEV_GOOGLE_CLIENT_SECRET = '<optional Google OAuth client secret>'
$env:CHESSAI_DEV_FTP_CONFIG = (Resolve-Path .\.local\ftp.dev.json)
pwsh -File .\scripts\Publish-DevWithDxt.ps1 -ArtifactPath <validated-artifact-directory>
```

When Google sign-in is enabled, set both OAuth variables before running
`New-DevDeploymentArtifact.ps1`. The artifact builder injects them into IIS
environment variables only; neither secret is written to tracked source or the
FTP configuration. The callback path remains the application default:
`/api/v1/auth/google/callback`.

The FTP configuration is local-only and ignored. DXT stores `.ftp-deployment-manifest.json` in the target root, uploads only changed SHA-256 files, activates `app_offline.htm` during a changed transfer, verifies `GET /health/ready`, then records the successful release in `dbo.DatabaseDeploymentHistory`.

## Production

Production is not configured yet. A target is valid only after documenting URL, database owner, secret store, publish command, migration command, verification, monitoring and rollback.

Production requires explicit human approval even though base DXT does not mandate it. Never publish from the legacy directory.

Before a target becomes valid, execute and attach the local preflight report plus the approved backup/restore evidence. Certificate, secret-store, database-owner, licensing, monitoring, rollback and owner approvals remain explicit release gates.

## Artifact

The intended artifact is a single ASP.NET Core site: static React files at `/` and APIs under `/api/v1`; hubs live under `/hubs`. This avoids routine CORS and cookie ambiguity.
