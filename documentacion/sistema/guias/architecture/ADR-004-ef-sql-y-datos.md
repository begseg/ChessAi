# ADR-004 — EF Core, SQL Server y propiedad de datos

Estado: **decidido** — 2026-11-05.

## Contexto

`ChessDbContext` usa esquemas por dominio (`identity`, `game`, `notification`, `audit`, `migration` y otros), configuraciones EF, claves GUID, índices, FKs, `rowversion` en agregados críticos y migraciones EF versionadas. El legado contiene relaciones XML/SQL ambiguas, relaciones sin destino y workflows duplicados (`CON-002`, `CON-003`, `CON-006`, `CON-011`, `CON-022`).

## Decisión

SQL Server es la autoridad transaccional de `chess_local`. Todo cambio se entrega como migración EF revisada, aditiva/expand-contract, con nota de rollback o roll-forward, prueba de actualización y verificación del modelo. Nunca `EnsureCreated` ni migración automática en producción. Cada tabla tiene dueño de módulo; FKs sólo representan relaciones aprobadas. Agregados críticos usan `rowversion`, índices de acceso, límites de unicidad e idempotencia/transaction scope cuando hay dinero, rating, reloj, inscripción o outbox.

Se prohíben procedimientos, triggers y SQL dinámico nuevos. Se permite SQL EF parametrizado, excepcionalmente, para compare-and-swap verificable del outbox; el caso queda limitado, probado y documentado. No se crea FK ni importador para `ACATurno`, `CUREspecialidad` ni otra referencia ambigua.

## Alternativas rechazadas

- Replicar esquema legacy, SP y triggers por compatibilidad nominal.
- Una tabla genérica de catálogo para dominios padre/hijo.
- Importar directo desde la base legacy o ejecutar DDL contra ella.
- Compensar concurrencia sólo desde React.

## Consecuencias

Los importadores futuros leen extractos aprobados, pasan por staging/cuarentena, generan lote, hash, mapeo versionado, conciliación y reversa local. Las tablas de migración no son propiedad de negocio ni autorización para importar. Retención y eliminación segura se modelan por dominio y se auditan.

## Dependencias

DBA/Producto deben aprobar precedencia XML/esquema, destino de dependencias y extractos anonimizado (`F2-P0-DATA-OWNERSHIP`). Finanzas/DBA deben aprobar conciliación de pagos. No hay modificación legacy.

## Evidencia

`CODEX-SQL.md`; `server/Chess.Infrastructure/Persistence/ChessDbContext.cs`; `server/Chess.Infrastructure/Persistence/Migrations`; `server/Chess.Infrastructure/Persistence/NotificationOutboxDeliveryService.cs`; `tools/Chess.LocalMigrator`; `evidence/MAPA_RELACIONES_LEGACY_FASE_01_20261104.md`.
