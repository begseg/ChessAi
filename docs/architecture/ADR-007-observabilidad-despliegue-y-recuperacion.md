# ADR-007 — Observabilidad, despliegue y recuperación

Estado: **decidido con gates de ambiente pendientes** — 2026-11-05.

## Contexto

La API dispone de correlation ID, logs estructurados, métricas de solicitud/outbox, health live/ready, artefacto local verificable y pruebas de smoke. No hay ambiente de despliegue, secret store, backup/restore aceptado, alertas ni rollback aprobado. Legacy no es destino de publicación.

## Decisión

El despliegue objetivo es un artefacto único ASP.NET Core con SPA estática, API `/api/v1` y hubs `/hubs`. Configuración y secretos salen de código/artefacto; los logs no incluyen secretos, tokens, contraseñas ni datos sensibles innecesarios. Todo incidente se correlaciona por ID. Health readiness comprueba dependencias esenciales sin revelar configuración. Los runbooks definen migración EF explícita, smoke, backup previo, rollback de aplicación y estrategia roll-forward de esquema.

Antes de cualquier piloto se deben instrumentar métricas de disponibilidad, latencia, errores, worker/outbox, conexiones realtime, saturación y negocio crítico; configurar alertas, retención y responsable de incidente. Backup/restore y carga se prueban en ambiente permitido.

## Alternativas rechazadas

- Publicar desde un host de desarrollo sin artefacto/manifiesto.
- Aplicar migraciones automáticas durante arranque productivo.
- Considerar `/health` o build local como autorización de release.
- Retirar legacy al desplegar la SPA nueva.

## Consecuencias

Los smokes locales son evidencia técnica local, no aceptación de negocio ni paridad. El despliegue queda bloqueado por ambiente y responsables explícitos, mientras el desarrollo local sigue independiente.

## Dependencias

Infraestructura/DBA/Seguridad/QA/Producto deben aprobar objetivo, secret store, monitoreo, backup/restore, ventanas, rollback, piloto y cutover. `Grupo 20` permanece en 0% hasta esas evidencias.

## Evidencia

`CODEX-PUBLISH.md`; `CODEX-LOCAL-IIS.md`; `scripts/Publish-LocalArtifact.ps1`; `scripts/Test-LocalArtifact.ps1`; `scripts/test-local-operational-preflight.ps1`; `server/Chess.Api/Infrastructure/RequestLoggingMiddleware.cs`; `server/Chess.Api/Infrastructure/RequestMetrics.cs`.
