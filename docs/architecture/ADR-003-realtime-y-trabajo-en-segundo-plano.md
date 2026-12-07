# ADR-003 — Tiempo real, outbox y procesos en segundo plano

Estado: **decidido con escalamiento pendiente** — 2026-11-05.

## Contexto

El sistema usa SignalR para notificaciones, partidas, Battle Rush, aula y espectadores de torneo. Los hubs actuales verifican actor/recurso en varios flujos y el outbox de notificaciones usa lease, `rowversion` y reintento. Hay workers para reloj, expiración de entrenamiento/arena, retención de grabaciones y despacho. Fase 01 no prueba equivalencia con el hub global legacy (`CON-018`).

## Decisión

Los hubs son transporte, nunca autoridad de negocio. Cada `Join*` se valida mediante un caso de uso de autorización de recurso antes de agregar un grupo; cada evento lleva nombre versionado, identificador de deduplicación/revisión, ocurrencia y payload DTO. El estado durable se persiste antes de emitir; las notificaciones usan outbox reclamable e idempotente. Los clientes se reconectan y recuperan por API el snapshot/elementos perdidos, no por confianza en la entrega SignalR.

Los workers procesan lotes pequeños, transacciones/concurrencia explícitas y logs/métricas. Para más de una instancia, los hubs requieren un backplane aprobado y el outbox/leases continúan siendo la protección contra doble procesamiento.

## Alternativas rechazadas

- Hub global sin pertenencia por recurso.
- Confiar en SignalR como cola durable o en orden de red.
- Ejecutar reglas de juego/aula en el cliente.
- Escalar a múltiples nodos sin backplane, prueba de recuperación y despliegue coordinado.

## Consecuencias

Los hubs `ClassroomHub` y `BattleRushHub`, y el publicador `SignalRGamePublisher`, delegan desde este corte en `IRealtimeResourceAccessService`; no referencian `ChessDbContext` ni EF. El servicio conserva validación de sesión, pertenencia de aula/Battle y audiencia pública de torneo. El hub público de espectadores conserva visibilidad pública sólo si el servicio de torneo lo valida.

## Dependencias

`F2-P0-REALTIME-AUTHORIZATION` requiere contrato y fixture/capturas autorizadas. Infraestructura debe aprobar backplane, límites, retención, monitoreo y prueba multiinstancia antes de liberar escala horizontal.

## Evidencia

`server/Chess.Api/Program.cs`; `server/Chess.Api/Hubs/*.cs`; `server/Chess.Infrastructure/Persistence/NotificationOutboxDeliveryService.cs`; `scripts/run-*-realtime-smoke.ps1`; `evidence/AUDITORIA_SIGNALR_ESTATICA_FASE_01_20261104.md`.
