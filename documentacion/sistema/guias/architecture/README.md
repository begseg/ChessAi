# Arquitectura objetivo — Fase 02

Estado: **diseño trazable en curso; no es aceptación de paridad ni autorización de cutover**.

Este directorio es la referencia arquitectónica vigente para las fases 3–9. Se basa en la inspección del código actual, las migraciones EF y la evidencia de Fase 01; no traduce automáticamente XML, workflows, SQL, sesiones, secretos ni decisiones de legacy.

## Documentos

| Artefacto | Propósito | Estado |
| --- | --- | --- |
| `ADR-001-plataforma-y-api.md` | Monolito modular, .NET, React y contratos HTTP | decidido |
| `ADR-002-identidad-y-autorizacion.md` | Sesiones, roles, autorización y separación Backoffice | decidido con dependencias externas |
| `ADR-003-realtime-y-trabajo-en-segundo-plano.md` | SignalR, outbox, workers y escalamiento | decidido con backplane pendiente |
| `ADR-004-ef-sql-y-datos.md` | EF, SQL Server, propiedad, concurrencia e importación | decidido |
| `ADR-005-media-aula-y-proveedores.md` | Medios, Jitsi, grabaciones y pagos | parcialmente bloqueado por proveedor |
| `ADR-006-anticorrupcion-legacy.md` | Puertos, DTO y disposición de contratos legacy | decidido; contratos ambiguos pendientes |
| `ADR-007-observabilidad-despliegue-y-recuperacion.md` | Telemetría, artefacto, backup/restore y rollback | decidido con gates de ambiente |
| `MAPA_MODULOS_Y_PROPIEDAD.md` | Límites, agregados, APIs, permisos y dependencias | auditado |
| `MATRIZ_CONTRATOS_Y_REFACTORIZACION.md` | Contratos legacy/moderno y refactors priorizados | auditado |

## Límites de evidencia

- Las referencias a legacy son sólo a inventarios y observaciones de solo lectura de Fase 01.
- `decidido` significa una decisión técnica para el sistema nuevo; no significa equivalencia ni aprobación funcional.
- `pendiente` o `bloqueado` identifica el dueño y la evidencia externa necesaria. No se cierra por inferencia.
- Los porcentajes de `MIGRACION_ESTADO.json` no cambian por estos documentos.
