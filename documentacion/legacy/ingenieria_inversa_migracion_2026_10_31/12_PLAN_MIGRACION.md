# 12 · Plan de migración

Fecha: **2026-10-31**. Estado: **PROPUESTA de diseño; migración no ejecutada**. Requisito: [monoproceso.md:161](<D:/EVOLVER/ChessAI/monoproceso.md:161>). Arquitectura en [14_ARQUITECTURA_OBJETIVO.md](14_ARQUITECTURA_OBJETIVO.md); fichas estimadas y evidencias en [13_BACKLOG_MIGRACION.md](13_BACKLOG_MIGRACION.md).

## Base verificada y límites

Se reutilizan los once informes de fase 1, especialmente 01_APLICACIONES_DETECTADAS, 02_LIBRERIAS_DETECTADAS, 03_MAPA_DEPENDENCIAS, 07_INVENTARIO_XMLMODELPROVIDER y 10_INCERTIDUMBRES_DETECTADAS. También se consultaron el mapa, reglas de trabajo, documentos de dominio, playbook y roadmap actuales. No se reconstruye el inventario.

La verificación confirmó **7.332 archivos y 1.202 carpetas**, sin diferencias de rutas/tamaños/mtime, HEAD **c2d5bae8146a9f50c85939d706c209e7983e35fd** y estado Git iguales al baseline. La enumeración al 100% y lectura reportada de **1.816 textos** no son cobertura semántica al 100%. La inspección local confirmó HEAD y cambios preexistentes en LMSCourse, Templex, documentación y tests, que se preservaron.

El host ASP.NET/System.Web/Evolver contiene PageTemplates y Templex; el laboratorio Python tiene entrada propia. No se infieren microservicios de cada superficie. Fuente: [inventario 01:9](<D:/EVOLVER/ChessAI/01_APLICACIONES_DETECTADAS.md:9>), [Global.asax:1](<D:/EVOLVER/chess.desa.evolverapps.com/Global.asax:1>). Confianza alta sobre presencia/entrada.

La descompilación selectiva de Auth/Form/WorkflowControllers y Session se documenta en el informe 06, conservando DLL/hash/clase/método. No implica análisis exhaustivo de binarios. Informes 06/07/08 completan contratos, modelos y reglas. No se consultaron esquema ni datos de bases, no se ejecutaron build, pruebas funcionales o despliegues. **Este diseño no declara reconstrucción completa ni migración ejecutable lista.**

## Decisiones obligatorias antes de implementar

**Stack solicitado:** React, Vite, React Router, Axios y TypeScript; se propone Redux Toolkit para dominio y Context para dependencias/tema. ASP.NET Core **8** permanece baseline, con Controllers, Services, Repositories, DTOs, EF Core, AutoMapper, Swagger y JWT. Fuente: [monoproceso.md:165](<D:/EVOLVER/ChessAI/monoproceso.md:165>).

**G2-runtime:** Microsoft confirma fin de soporte de .NET 8 el **2026-11-10**, diez días después de este corte. La misma página identifica .NET 10 como LTS soportada hasta noviembre de 2028. Registrar decisión explícita del propietario sobre una LTS soportada y compatibilidad **antes de implementación**. No retargetear silenciosamente ni presentar .NET 10 como aprobado. Hasta resolverlo pueden avanzar diseño y caracterización. Fuente oficial verificada: [Microsoft .NET Blog, página exacta](https://devblogs.microsoft.com/dotnet/dotnet-8-9-end-of-support/).

**G2-licencias:** conservar AutoMapper; fijar versión compatible y resolver licencia aplicable. La documentación incluye requisitos de licencia desde la guía 15 y su configuración. No asumir gratuidad, no seleccionar versión antigua solo para eludir el gate, ni emitir juicio legal, cotizar o activar. Fuentes: [AutoMapper](https://docs.automapper.io/en/latest/index.html), [Licensing](https://docs.automapper.io/en/latest/License-configuration.html).

**G6-RTC:** Core SignalR es incompatible con clientes/servidores ASP.NET SignalR. Migrar ambos extremos o crear puente explícito probado; no sustituir solo el paquete cliente. Fuente: [Microsoft Learn](https://learn.microsoft.com/en-us/aspnet/core/signalr/version-differences?view=aspnetcore-10.0). Implementación observada: [RTCService.sendMessage:69](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/Common/RTCService.js:69>), [packages.config:11](<D:/EVOLVER/chess.desa.evolverapps.com/packages.config:11>).

## Principios de transición propuestos

1. **Un escritor por agregado.** Partida, desafío, inscripción, pago y sesión tienen propietario explícito. Conservar inicialmente SP autoritativos; EF no recalcula/escribe resultados en paralelo. Scripts transaccionales: [FinalizarPartidaConElo:36](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_FinalizarPartidaConElo.sql:36>), [RegistrarMovimientoPartida:49](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_RegistrarMovimientoPartida.sql:49>). Alta confianza en archivos; despliegue pendiente.
2. **Compatibilidad en el borde.** Traducir token/env, envelopes, DataTable, aliases, enums y null/0; no propagar convenciones Evolver al dominio. Evidencia: [Api.apiCall:29](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/Common/Api.js:29>), [ServiceBase.postById:27](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/svc/ServiceBase.js:27>).
3. **Modos separados.** Normal/bot/torneo no equivalen a Classroom/Analysis/Puzzle/Review. El aula no usa cierre/reloj de partida; análisis no altera bot. Fuente: [04-chessbattle.md:5](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/04-chessbattle.md:5>), [06-analysis-and-stockfish.md:5](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/06-analysis-and-stockfish.md:5>).
4. **Preservar legalidad.** Secuencia/turno persistidos no prueban validación ajedrecística completa en servidor. El SP recibe inicio/destino/pieza/PGN; caracterizar motor de reglas y variantes separadamente. Fuente: [RegistrarMovimientoPartida:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_RegistrarMovimientoPartida.sql:1>), [playbook:69](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/10-test-playbook.md:69>).
5. **Shadow solo de lecturas puras.** No duplicar llamadas de movimiento/pago/asistencia/inicialización ni un workflow con efectos aunque su nombre diga Obtener.
6. **Sala completa por versión.** Fijar protocolo/propietario al crear partida o sesión. No cambiar una sala activa por balanceo HTTP. Jitsi/grabación tienen ciclo separado del RTC.

## Roadmap de nueve fases

Orden solicitado en [monoproceso.md:638](<D:/EVOLVER/ChessAI/monoproceso.md:638>). Cada alcance es **PROPUESTO**; las fichas MIG incluyen fuentes y criterios. Fases 3–5 extraen/caracterizan componentes y servicios; no requieren activación productiva previa a la composición de fase 6. Las pruebas acompañan cada fase; fase 8 consolida aceptación.

| Fase / alcance | Ítems / días-persona | Entrada y gate de salida | Responsable propuesto / reversión |
| --- | --- | --- | --- |
| 1 Inventario | MIG-001–003 / 16–34 | Inventario previo → G1: procedencia, corpus, contratos críticos o bloqueo explícito por capacidad, contradicciones registradas | Arquitectura/QA/negocio; revisar baseline documental sin tocar aplicación |
| 2 Arquitectura objetivo | MIG-004–007 / 21–42 | G1 → G2: runtime/licencia, autoridad, seguridad, topología y coexistencia aceptados | Arquitectura/seguridad/propietario; corregir ADR antes de implementar |
| 3 Shared Libraries | MIG-008–012 / 60–107 | G2 → G3: reglas/replay por variante, workers, preferencias y transporte equivalentes | Frontend/QA; conservar adaptador legacy y desactivar componente nuevo |
| 4 XML | MIG-013–016 / 42–81 | G2 y contratos G3 → G4: familias XML, copias/precedencia y diccionario de 81 entidades; SQL efectivo resuelto para corte | Backend/DBA/Evolver; exports originales y esquema solo aditivo |
| 5 Servicios | MIG-017–024 / 112–206 | G3/G4 → G5: partidas/reloj/Elo/aula/pagos/social/media con autorización e idempotencia | Backend/dominio/QA; volver a delegación legacy conservando escritor único |
| 6 Backend ASP.NET Core | MIG-025–030 / 86–158 | G2-runtime/licencia y G5 → G6: Controllers/Swagger/JWT/repositorios, atomicidad outbox y RTC probados | Backend/DevOps; restaurar rutas compatibles sin down migration destructiva |
| 7 Frontend React | MIG-031–039 / 150–270 | G3/G5/G6 por capacidad → G7: sesión, UX, tablero, aula, entrenamiento, torneos, pagos y admin aceptados o continuidad legacy explícita | Frontend/producto; revertir altas nuevas y drenar salas |
| 8 Testing | MIG-040–044 / 64–122 | G7 en ensayo → G8: contratos/variantes/concurrencia/seguridad/RTC móvil/recuperación; SLO y RTO/RPO medidos | QA/seguridad/operaciones/negocio; fallo crítico impide release |
| 9 Go Live | MIG-045–048 / 28–55 | G8 → G9a preflight, G9b piloto, G9c expansión, G9d retiro con paridad completa | Propietario publica/operaciones observa; rollback por ruta o roll-forward según compatibilidad |

**48 ítems, 579–1.075 días-persona.** Equipo supuesto de seis FTE; distribución y exclusiones en 13. No es plazo calendario. Precedencias concretas están en el backlog; trabajo independiente puede anticiparse sin saltar gates. P1 sigue siendo obligatorio para completar alcance.

~~~mermaid
flowchart LR
  F1["1 Inventario reutilizado"] --> F2["2 ADR y gates"]
  F2 --> F3["3 Shared"]
  F2 --> F4["4 XML"]
  F3 --> F5["5 Servicios"]
  F4 --> F5
  F5 --> F6["6 Backend"]
  F6 --> F7["7 React"]
  F7 --> F8["8 Aceptación"]
  F8 --> F9["9 Piloto y retiro"]
~~~

## XML, SQL y esquemas

No se encontró XSD original: [inventario XML:415](<D:/EVOLVER/ChessAI/07_INVENTARIO_XMLMODELPROVIDER.md:415>). Se proponen esquemas por familia y validación semántica, sin afirmar que sean los contratos originales. XML bien formado no demuestra validez de expresiones, SP, parámetros, referencias o permisos. Importar sin ejecutar expresiones; preservar CDATA/orden/origen y poner extensiones desconocidas en cuarentena.

Environments/Chess está fuera de Git; Version/Wfs y Version/SPs son espejos, no prueba de despliegue. Identificar workflow por ruta/Id/hash/consumidor, entradas/salidas y precedencia. RequireAuthentication=False no prueba anonimato efectivo ni justifica copiar permisos al API nuevo. Fuente: [RegistrarMovimientoPartida.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Workflows/Reusable/RegistrarMovimientoPartida.xml:2>).

**G4 exige inspección posterior autorizada de metadatos**, no realizada aquí: tipos/nulabilidad/PK/FK/índices/SP/triggers/permisos por ambiente. Revisar epoch BIGINT y VariacionElo divergente; entidad virtual/expresión no se transforma automáticamente en tabla. Resolver ACATurno/CUREspecialidad o bloquear su capacidad. Fuentes: [incertidumbres:9](<D:/EVOLVER/ChessAI/10_INCERTIDUMBRES_DETECTADAS.md:9>), [versionado:182](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/03-database-and-versioning.md:182>).

La primera transición conserva base y SP mediante repositorios/ACL. Si se decide otra base, añadir ADR y reestimar carga/deltas/watermark, claves estables, único escritor y reconciliación; no presuponer replicación bidireccional. Cambios nuevos de esquema se especifican con tabla, tipo, nulabilidad, default, clave y propietario antes de autorizarlos; no ejecutar migraciones EF al arranque.

## Coexistencia y compatibilidad

| Superficie | Primer tramo propuesto | Condición de corte / retorno |
| --- | --- | --- |
| Lecturas/perfil/catálogos | React/API adapta legacy o SQL autorizado | DTO/errores/permisos equivalentes; reenrutar páginas e invalidar caché por usuario |
| Administración | Backoffice por capacidad | CRUD/lookup/reporte/permisos aceptados; mantener sesión legacy independiente |
| Partida/desafío/torneo | Nuevos agregados con SP único | Todos los participantes compatibles; detener altas y drenar activas, no recrear partida |
| Classroom | Cohorte por curso/sesión completa | Matrícula/asistencia/roles/assignmentId probados con docente y dos alumnos; retorno para próxima sesión |
| Pagos/suscripciones | Receptor único e inbox compartido | Conciliar IdPago, proveedor y saldo; preservar deduplicador y operaciones en vuelo |
| RTC | Old/old, new/new; puente opcional probado | Contrato bidireccional/auth/supresión de ecos; mantener hub viejo para salas viejas |
| Media/grabación | Adaptadores de Jitsi y almacenamiento | Permisos móviles/carga/recuperación/limpieza; conservar capturas en vuelo al revertir UI |

Los tokens Evolver y cookie BackOffice no son JWT intercambiables. Un puente autentica en servidor y mantiene scopes mínimos. Classroom no reemplaza la sesión global por renovar su token. Fuente: [Auth.getBackOfficeSessionInfo:82](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/Common/Auth.js:82>), [ServiceBase.getToken:8](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/svc/ServiceBase.js:8>).

## Runbook de go-live y rollback propuesto

1. **Preparar:** release manager congela manifiesto; DBA confirma precondiciones aditivas; QA adjunta G8; operaciones ensaya restauración en destino aislado. Propietario acuerda ventana, SLO, RTO/RPO. No inventar umbrales actuales.
2. **Preflight:** hashes/versiones JS/WASM/API/XML/SP/configuración, secretos/certificados, runtime soportado, licencia y permisos. Una incógnita crítica bloquea su capacidad.
3. **Activar:** lecturas/perfil, después nuevas partidas, aula por sesión, pagos con receptor único. Cohortes sugeridas 5%, 25%, 50%, 100% son propuestas ajustables; nunca repartir una sala.
4. **Observar:** errores HTTP/negocio, divergencia snapshot/revision, reloj, cierres duplicados, saldo, lag outbox, recuperación RTC/media/workers. Ventana aprobada que cubra flujo completo; consola limpia no basta.
5. **Detener expansión:** tolerancia cero a acceso indebido, pérdida de escritura confirmada, doble acreditación/Elo o corrupción. Latencia/disponibilidad contra SLO G8. Responsable de incidente suspende altas.
6. **Revertir tráfico:** mantener ownerEpoch/escritor; drenar salas; altas a legacy solo si entiende las escrituras nuevas. Conservar inbox/outbox, claves idempotentes y revocaciones.
7. **Preservar datos:** no down migration destructiva ni backup encima de transacciones posteriores. Si legacy no entiende nueva semántica, declarar punto sin retorno y roll-forward/reconciliación aprobada. Restaurar backup aislado para comparar/recuperar.
8. **Reconciliar:** IDs/conteos, plies, estado/turno/reloj, ratings por modalidad, inscripciones/saldo y pagos externos. DBA/negocio aceptan diferencias justificadas antes de reabrir.
9. **Retirar:** ventana acordada sin consumidores, incluidas rutas dinámicas/reportes; todas las capacidades aceptadas; exports/runbooks archivados. Capacidad aún legacy impide declarar retirada total.

Publicación actual manual y cambios de datos por ambiente sujetos a autorización específica: [reglas:3](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/02-working-rules.md:3>), [versionado:10](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/03-database-and-versioning.md:10>). Este runbook es diseño futuro, no autorización ni ejecución actual.

## Riesgos y aceptación

| Riesgo / evidencia | Tratamiento propuesto | Gate |
| --- | --- | --- |
| Runtime cerrado / inventario 10 | Descompilación selectiva y fixtures; bloquear contrato crítico desconocido | G1/G4 |
| Copias XML y SQL divergentes / inventarios 07/10 | Matriz por ambiente y firmas, nunca DDL ciego | G4 |
| Jugada versus timeout / RegistrarMovimiento y ResolverFinal | Caracterizar frontera, decisión explícita y pruebas; no inventar regla | G5/G8 |
| Identidades y token genérico / Auth, ServiceBase, LMS | JWT y autorización por recurso, pruebas negativas | G2/G6 |
| SignalR incompatible / Microsoft Learn | Migrar sala y ambos extremos o puente probado | G6 |
| Corrección local pendiente / roadmap 11 | Publicación conjunta y cuentas/dispositivos independientes | G7/G8 |
| Legalidad y variantes / playbook | Corpus diferencial; motor separado de representación y análisis | G3/G8 |
| Doble pago/Elo / SP transaccionales | Inbox/outbox y claves de negocio con propietario único | G5/G6 |
| Soporte/licencia / fuentes oficiales | ADR antes de implementar | G2 |
| Administración/media incompletas / superficie dinámica y LMS | Mantener continuidad legacy y reestimar | G7/G9 |

## SUPOSICIONES DETECTADAS

| Suposición | Motivo / evidencia | Impacto |
| --- | --- | --- |
| Monolito modular inicial | Un host principal; inventario 01:9 | No separar procesos sin necesidad de escala demostrada |
| SP se conserva como autoridad inicial | FinalizarPartidaConElo:36; mapa 01:66 | Requiere homologación SQL real, no certifica producción |
| Seis FTE y apoyo DBA/negocio | monoproceso no asigna equipo | Reestimar al asignarlo |
| Classroom baseline MultiPV 3 | ChessEngine.js:37/52 frente a playbook:260 | MIG-003 resuelve contradicción, no cambiar a 1 por lectura parcial |
| Selector ejercicios requiere conciliación | Playbook:277 por nombre; roadmap:435 por InternalId | Confirmar código/aceptación antes de fijar expectativa |
| JWT/ownerEpoch/outbox/XSD son nuevos | JWT solicitado; riesgos de estado y ausencia XSD | Son propuestas con gates, no capacidades detectadas |
| LTS soportada pendiente | .NET 8 requerido termina soporte el 2026-11-10 | Decisión expresa; .NET 10 no aprobado implícitamente |

## Estado de cierre

48 unidades trazables con prioridad, complejidad, riesgo, rangos, dependencias, fuentes/líneas, aceptación, propuesta e incertidumbres. Los gates agrupan esas unidades, no añaden tareas ocultas. La integración API/modelos/reglas puede ajustar contratos y rangos.

Completado: diseño documental y backlog. Pendiente para ejecutar: soporte/licencia, contratos críticos restantes, esquema efectivo autorizado y aceptación/pruebas integradas/publicadas. No se afirma cobertura semántica total ni readiness ejecutable.

