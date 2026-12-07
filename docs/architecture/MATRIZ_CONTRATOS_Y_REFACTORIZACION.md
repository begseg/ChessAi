# Matriz de contratos, puertos y refactorización priorizada

Estado: **preparación técnica; no confirma contratos legacy ni cambia porcentajes** — 2026-11-05.

| Familia | Estado observable actual | Puerto/DTO objetivo | Disposición | Bloqueo / evidencia necesaria |
| --- | --- | --- | --- | --- |
| Identidad legacy | sesión/formato no interoperable; señal social insegura | `IIdentityStore`, `ITokenService`, DTO Auth V1 | reemplazar | `CON-005/013/016`, decisión Seguridad/Legal/Producto |
| Handlers directos | consumidor/permiso no probado | Controllers tipados por caso | pendiente | `CON-012`, captura y dueño |
| XML/modelos | staging y revisión local existen | `ILegacyXmlStagingService`, contrato de lote | reemplazar por mapeador explícito | `CON-002/003/011`, extracto y DBA |
| Workflows/SP | no ejecutar; algunos IDs divergentes | casos de uso Application | reemplazar/retirar por familia | `CON-004/006/022`, consumidor/precedencia |
| Juego/reloj/Elo | agregado/commands modernos | `GameService`, stores y DTO game | comparar, no asumir paridad | `CON-007/020`, reglas/fixture |
| Torneos | agregado/operación modernos | `ITournament*Service`, DTO tournament | comparar, no asumir paridad | `CON-019`, matriz de reglas |
| Realtime legacy | hub global no probado | puertos publisher + envelopes V1 | reemplazar con autorización | `CON-018`, contrato/fixture |
| Aula/Jitsi | URL autorizada local; proveedor no probado | `IClassroom*`, adaptador Jitsi | reemplazar proveedor | `CON-017`, JWT/ACL/retención |
| Pagos | referencia/revisión manual | `IPaymentProvider` futuro, ledger/webhook DTO | pendiente proveedor | `CON-010`, sandbox firmado |
| PGN/análisis | reglas locales, normalización no decidida | `IChessRulesEngine`, análisis por puerto | pendiente decisión | `CON-001/009` |

## Lista priorizada

1. **ARCH-001 (P0, hecho):** autorización de unión de `ClassroomHub` y `BattleRushHub` extraída a `IRealtimeResourceAccessService`; 11 pruebas realtime cubren permitido, denegado, rol revocado y recuperación.
2. **ARCH-002 (P0, hecho):** consulta de audiencia pública de `SignalRGamePublisher` extraída al mismo puerto; se conserva la visibilidad por torneo.
3. **ARCH-003 (P0):** publicar matriz de permisos por acción/recurso/rol y conectarla con integración negativa; requiere aprobación externa para equivalencia legacy.
4. **ARCH-004 (P0):** separar Media filesystem local detrás de puerto y agregar metadatos/retención/escaneo aprobados antes de producción.
5. **ARCH-005 (P0):** definir contratos de proveedor Payment/Jitsi sólo después de responsables, sandbox/ACL y secretos gestionados.
6. **ARCH-006 (P1):** convertir módulos de `ChessDbContext` monolítico a configuraciones por módulo sin migración de comportamiento; no mover tablas sin prueba EF.
7. **ARCH-007 (P1):** habilitar backplane/telemetría distribuida sólo con ambiente y prueba multiinstancia.

Los puntos 1–2 se implementaron como refactor interno y conservan las pruebas realtime existentes. Los puntos 3–7 dependen de las aprobaciones o ambientes indicados.
