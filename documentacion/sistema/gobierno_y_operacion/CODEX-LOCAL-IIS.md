# Local environment

- Environment: `Local` / `Development`.
- API: ASP.NET Core on `http://localhost:5080`.
- UI development: Vite on `http://localhost:5173` with proxy to the API.
- Database: `chess_local` on the local SQL Server instance.
- Secrets: .NET user-secrets and ignored local files only.

IIS is not required for inner-loop development. An IIS handoff will be added once the single-site publish artifact and web.config are verified.
