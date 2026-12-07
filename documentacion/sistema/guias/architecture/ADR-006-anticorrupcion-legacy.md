# ADR-006 — Capa anticorrupción para legacy

Estado: **decidido; contratos individuales pendientes** — 2026-11-05.

## Contexto

Legacy usa XML, workflows, procedimientos, handlers y modelos con discrepancias. Fase 01 inventarió contratos, pero no confirma consumidores, permisos ni comportamiento runtime de familias críticas. El nuevo sistema ya tiene staging local para XML y DTOs propios; legacy es estrictamente solo lectura.

## Decisión

Toda interoperabilidad o importación futura usa puertos Application, DTOs versionados y adaptadores Infrastructure. Los mapeos declaran origen, destino, transformación, hash, calidad, cuarentena, lote y reversa. Los contratos se clasifican `preservar`, `reemplazar` o `retirar` sólo tras dueño, consumidor, fixture y decisión formal. Los nombres legacy no se convierten en API pública ni en nombres de tablas nuevos por defecto.

Queda prohibido ejecutar workflows/expresiones/SP legacy, copiar JavaScript/SQL/secretos/cookies o conectar el runtime nuevo a la base legacy. Las contradicciones permanecen como dependencias, no como supuestos técnicos.

## Alternativas rechazadas

- Adaptador genérico capaz de ejecutar cualquier workflow o SQL.
- Lectura/escritura directa de tablas legacy desde la API nueva.
- Mapeo automático XML→EF por nombre de campo.
- Resolver workflows duplicados por orden de archivo o ID.

## Consecuencias

Los adaptadores son un borde reemplazable y testeable con extractos saneados. Una importación se ejecuta únicamente contra `chess_local`, es idempotente y deja evidencia de conciliación/reversa. Las 22 contradicciones no se “cierran” con este ADR.

## Dependencias

`F2-P0-DATA-OWNERSHIP` y `F2-P0-TYPED-REPLACEMENTS` requieren decisión de DBA/Producto/QA/Seguridad/Arquitectura por familia. `CON-004`, `CON-006`, `CON-011`, `CON-012` y `CON-022` conservan sus dueños de Fase 01.

## Evidencia

`evidence/MAPA_DESTINO_CONTRATOS_LEGACY_20261104.json`; `evidence/INVENTARIO_CONTRATOS_DINAMICOS_FASE_01_20261104.json`; `server/Chess.Domain/Legacy`; `server/Chess.Infrastructure/Persistence/LegacyXmlStagingService.cs`; `server/Chess.Infrastructure/Persistence/LegacyDataImportService.cs`.
