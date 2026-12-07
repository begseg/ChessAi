# Chess Modern

Modern reconstruction of the ChessFace frontoffice and backoffice using React and ASP.NET Core. The legacy system is a read-only functional and visual reference.

Start with `AGENT.md`, `CODEX-DEVELOPER.md` and `MIGRACION_MAESTRA.md`.

Local verification:

```powershell
.\scripts\build-local.ps1
.\scripts\test.ps1
dotnet run --project server\Chess.Api
```

After the frontend build, ASP.NET Core serves both the API and React SPA at `http://localhost:5080`.

Implemented local vertical slices include identity/session rotation, initial backoffice queries, the accessible React practice board, stateless chess validation and authenticated persisted games with optimistic concurrency and idempotent move commands. The authoritative remaining scope and percentages live in `MIGRACION_MAESTRA.md`.
