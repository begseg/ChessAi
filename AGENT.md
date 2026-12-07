# Chess Modern document map

## Non-negotiable boundary

- Legacy files: `D:\EVOLVER\chess.desa.evolverapps.com` — read-only.
- Legacy databases: read-only queries only.
- New local database: `chess_local` on the local SQL Server instance — writable through versioned EF migrations.
- Never copy credentials from legacy configuration into source control.

## Read before work

1. `MIGRACION_MAESTRA.md` — complete functional scope and definition of done.
2. `MIGRACION_ESTADO.json` — machine-readable progress.
3. `ISSUES.md` — workflow and current work.
4. `CODEX-DEVELOPER.md` — architecture and local commands.
5. `CODEX-SQL.md` — database rules.
6. `CODEX-PUBLISH.md` — build, verification and handoff.
7. `CODEX-LOCAL-IIS.md` — local environment contract.
8. `BITACORA_DESARROLLO.md` — registro vivo de cambios implementados y su evidencia.

The reverse-engineering documents under `02_INGENIERIA_INVERSA_Y_MIGRACION_2026-10-31` are evidence, not executable specifications. Preserve approved frontoffice visual behavior while replacing unsafe implementation patterns.

## Architecture

- `apps/chess-web`: React frontoffice and role-gated backoffice.
- `server/Chess.Api`: HTTP API, authentication, authorization and hubs.
- `server/Chess.Application`: use cases and ports.
- `server/Chess.Domain`: aggregates and invariants.
- `server/Chess.Infrastructure`: EF Core, SQL Server, security and integrations.
- `server/Chess.Contracts`: versioned transport contracts.
- `tests`: domain and integration verification.

Every change must include tests proportional to risk, must update `BITACORA_DESARROLLO.md` in the same change, and must update migration tracking only when objective evidence exists.
