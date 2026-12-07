# Mapa de módulos, propiedad y dependencias permitidas

Estado: **auditado sobre código actual; destino técnico decidido, paridad pendiente** — 2026-11-05.

| Módulo | Agregados / datos propietarios | Regla de límite | API pública objetivo | Permisos principales | Eventos / dependencias permitidas |
| --- | --- | --- | --- | --- | --- |
| Identity | Usuario, roles, preferencias, refresh, reset | Sólo identidad nueva; revocación por familia/versión | registro, sesión, perfil propio, administración de roles | propio; Administrador para roles | emite invalidación; no conoce Academia/Pagos |
| Profile/Social | Perfil, avatar, amistades | Relación bidireccional/consentida; avatar no concede acceso | perfil/autorización social | propio/relación aceptada | usa Identity; no altera sesiones |
| Chess Core | reglas, FEN, PGN, movimientos | Estado legal y FEN son autoritativos en servidor | validar/jugar/replay | participante/espectador autorizado | usado por Games, Studies, Training |
| Games/Challenges | partida, desafío, cola, reloj, revancha | `expectedPly`, comando idempotente y reloj servidor | crear/aceptar/mover/rendirse | participante; admin operativo | usa Chess Core, Rating, Realtime puerto |
| Tournaments | torneo, participante, ronda, pairing | Pairing/liquidación una vez y visibilidad por torneo | catálogo/registro/operación/spectate | público/participante/operador | usa Games/Rating; publica eventos |
| Studies | estudio, capítulo, variación, guest | Dueño controla variaciones/guest; importación se valida | CRUD propio/compartir/importar | dueño/guest | usa Chess Core; motor por puerto |
| Training | puzzles, intentos, Rush/Battle | Respuesta, score y terminal se validan en servidor | intento/sesión/ranking | jugador/admin contenido | usa Chess Core, Realtime puerto |
| Academy | academia, curso, oferta, matrícula, asistencia | Cadena padre→hijo Academia→Curso→Oferta→Matrícula | administración y catálogo | owner/admin/teacher/student por recurso | produce acceso a Classroom/Payments |
| Classroom | sesión, chat, tablero, tarea, rúbrica, grabación | Aula abierta y matrícula/rol antes de unión o acción | aula/docencia/aprendizaje | docente/matriculado/owner/admin | usa Academy para admisión; Media/Jitsi por puerto |
| Payments | referencia, intento, ledger, webhook, reembolso | Idempotencia, firma y conciliación antes de activar acceso | intención, estado, conciliación | alumno/revisor/finanzas | depende de Academy por referencia, proveedor por puerto |
| Media | metadato, blob, retención | Archivo no autoriza; descarga exige propietario/recurso | subida/descarga/retención | dueño/recurso autorizado | no decide matrícula/rol; Classroom/Academy lo invocan |
| Admin | consulta operativa, auditoría, catálogos | Orquesta; no se adueña de agregados ajenos | backoffice y auditoría | Administrator/AcademyOwner según recurso | orquesta servicios; no es dueño de todos los datos |
| Operation | outbox, jobs, métricas, migración | Jobs idempotentes, acotados y observables | interno/health operativo | infraestructura | usa puertos; nunca APIs legacy |

## Reglas de dependencia

```text
React -> Contracts HTTP/SignalR -> API -> Application -> Domain
                                      \-> Infrastructure (implementaciones/EF/proveedores)
```

- Domain no referencia Application, Infrastructure, API ni React.
- Application usa Domain, Contracts y puertos; no `DbContext`, HTTP, filesystem ni proveedor.
- Infrastructure implementa puertos Application y contiene EF/proveedores.
- API compone Infrastructure, pero Controllers/Hubs deben depender de Application/Contracts, no de tablas directamente.
- Un módulo no escribe agregados de otro: solicita un caso de uso o publica evento/outbox.
- Están prohibidos los accesos de módulo a tablas legacy, ejecución genérica de workflow/SQL, autorización sólo de cliente, y que Payments, Media o Admin decidan pertenencia de Aula/Academia fuera del caso de uso propietario.

## Desviaciones detectadas

No hay ciclo de referencias de proyectos: Domain/Contracts no dependen de capas superiores, Application depende de Domain/Contracts, Infrastructure de Domain/Application y API de Application/Infrastructure/Contracts. El acceso indebido desde los hubs `ClassroomHub`/`BattleRushHub` y desde `SignalRGamePublisher` fue extraído a `IRealtimeResourceAccessService` y se verifica estáticamente. Los workers/filtros que usan `ChessDbContext` siguen siendo adaptadores operativos explícitos; toda ampliación debe preservar sus límites de lote, concurrencia, métricas y pruebas.
