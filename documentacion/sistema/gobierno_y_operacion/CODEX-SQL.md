# SQL Server contract

`chess_local` is the writable database for the local environment. Its connection string is stored with .NET user-secrets under `ConnectionStrings:ChessDatabase`.

Rules:

1. Schema changes are generated as reviewed EF Core migrations; never call `Database.EnsureCreated`.
2. The application applies migrations only through explicit tooling or the local bootstrap command, never automatically in production.
3. Migrations are additive/expand-contract by default and must have a tested rollback or roll-forward note.
4. Legacy databases are read-only and cannot be migration targets.
5. Financial, rating and game-finalization writes require transactions and idempotency.
6. SQL is parameterized. No client-controlled table, column or procedure name is executed.

Commands:

```powershell
dotnet tool run dotnet-ef migrations add <Name> --project server/Chess.Infrastructure --startup-project server/Chess.Api --output-dir Persistence/Migrations
dotnet tool run dotnet-ef database update --project server/Chess.Infrastructure --startup-project server/Chess.Api
```
