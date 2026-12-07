# 14 · Arquitectura objetivo

Fecha: **2026-10-31**. Estado: **PROPUESTA**, no implementación existente. Baseline solicitado: React/Vite/Router/Axios/TypeScript y ASP.NET Core 8/Controllers/Services/Repositories/DTOs/EF Core/AutoMapper/Swagger/JWT. Fuente: [monoproceso.md:165](<D:/EVOLVER/ChessAI/monoproceso.md:165>). Plan/gates en [12](12_PLAN_MIGRACION.md), matriz con prioridad, complejidad, riesgo, esfuerzo, dependencias y aceptación en [13](13_BACKLOG_MIGRACION.md). Cada bloque objetivo remite a IDs MIG: no representa trabajo adicional sin estimar.

## Evidencia actual y criterio de diseño

El recorrido observado es PageTemplate/Templex → servicio JS → API/workflow → SP/formulario → entidad. SQL y snapshots del servidor son referencia de partida; las preferencias persistentes se confirman en base, con excepciones locales de temas integrados. Fuente: [01-project-map.md:54](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/01-project-map.md:54>), [04-chessbattle.md:35](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/04-chessbattle.md:35>). Los scripts inspeccionados demuestran declaraciones y validaciones locales, no el esquema instalado ni ejecución productiva.

Se propone **monolito modular**, un API y un frontend por release; worker de outbox en el mismo despliegue inicial o proceso separado si operaciones lo requiere. SQL mantiene la autoridad transaccional. Legacy sigue detrás de adaptadores durante transición. No convertir cada entidad XML en un servicio ni duplicar reglas SQL en React.

**Condiciones de plataforma:** .NET 8 sigue siendo el baseline solicitado; su soporte termina **2026-11-10**. Antes de implementar, aprobar explícitamente una LTS soportada y sus dependencias; .NET 10 es candidata documentada, no sustitución ya autorizada. [Microsoft .NET Blog](https://devblogs.microsoft.com/dotnet/dotnet-8-9-end-of-support/). AutoMapper se conserva y exige gate de versión/licencia; no presumir gratuidad ni activar/comprar. [AutoMapper](https://docs.automapper.io/en/latest/index.html), [Licensing](https://docs.automapper.io/en/latest/License-configuration.html). MIG-004.

~~~mermaid
flowchart TB
  UI["React / Router / Redux / Axios"] --> EDGE["Proxy y selección de cohorte"]
  EDGE --> API["ASP.NET Core Controllers + JWT"]
  API --> APP["Services / DTOs / políticas"]
  APP --> DOM["Dominio por modo"]
  APP --> REP["Repositorios por agregado"]
  APP --> ACL["Capa anticorrupción legacy"]
  REP --> SQL[("SQL autoritativo / SP / EF")]
  ACL --> LEG["Evolver / workflows / formas"]
  LEG --> SQL
  SQL --> OUT["Outbox dispatcher"]
  OUT --> HUB["Core GameHub / ClassroomHub"]
  HUB --> UI
  UI --> ENG["Workers Stockfish por perfil"]
  UI --> MEDIA["Jitsi / captura"]
  APP --> PAY["Adaptador pagos / inbox"]
  APP --> REC["Grabaciones / almacenamiento"]
  BR["Puente RTC opcional y probado"] -.-> HUB
  BR -.-> LH["Hub SignalR legacy"]
~~~

MIG-005/006/025/026/028/029/030. Flechas de diagrama muestran diseño propuesto. Los permisos y el escritor único determinan qué camino está activo por agregado; no implican dos escritores sobre la misma partida.

## Estructura concreta propuesta

No se crean carpetas de aplicación en esta entrega. Nombres de clases/archivos siguientes son destino propuesto.

~~~text
apps/
  chess-web/
    index.html
    vite.config.ts
    src/
      app/
        main.tsx
        router.tsx
        store.ts
        providers/AppProviders.tsx
        layouts/PublicLayout.tsx
        layouts/AuthenticatedLayout.tsx
        layouts/ClassroomLayout.tsx
      components/
        Board/BoardViewport.tsx
        Board/PieceLayer.tsx
        Board/AnnotationLayer.tsx
        Board/ClockPanel.tsx
        MoveTree/MoveTree.tsx
        Evaluation/EvaluationPanel.tsx
        Feedback/ErrorBoundary.tsx
      routes/
        HomePage.tsx
        LoginPage.tsx
        LobbyPage.tsx
        GamePage.tsx
        GameViewerPage.tsx
        AnalysisPage.tsx
        StudyDetailPage.tsx
        TrainingPage.tsx
        PuzzlePage.tsx
        RushPage.tsx
        BattleRushPage.tsx
        TournamentPage.tsx
        ProfilePage.tsx
        AcademyPage.tsx
        CoursePage.tsx
        ClassroomPage.tsx
        PaymentsPage.tsx
        SubscriptionsPage.tsx
        AdminPage.tsx
      features/
        auth/             # authApi, sessionSlice, useSession
        games/            # gameApi, gameSlice, useGameSnapshot
        challenges/       # challengeApi, challengeSlice
        tournaments/      # tournamentApi, standingsSlice
        classroom/        # sessionSlice, assignmentSlice, teacher/student toolbar
        studies/          # studyApi, studySlice
        training/         # trainingApi, trainingSlice
        preferences/      # preferencesApi, preferencesSlice
        payments/         # paymentApi, billingSlice
        social/           # chatApi, chatSlice
      infrastructure/
        http/axiosClient.ts
        http/problemDetails.ts
        legacy/LegacyEnvelopeAdapter.ts
        realtime/GameRealtimeClient.ts
        realtime/ClassroomRealtimeClient.ts
        media/JitsiAdapter.ts
        media/RecordingClient.ts
        workers/EngineWorkerAdapter.ts
        storage/PreferenceCache.ts
      contracts/          # DTO TypeScript desde OpenAPI y contratos RTC versionados
      styles/             # tokens y estilos scoped por modo
packages/
  chess-core/              # legalidad, variantes, turnos y movimientos canónicos
  chess-state/             # FEN/PGN, árbol, replay, snapshots
  ui/                     # componentes de presentación sin acceso a datos
server/
  Chess.Api/
    Controllers/          # Auth, Games, Challenges, Tournaments, Classroom...
    Hubs/                 # GameHub, ClassroomHub
    Authorization/        # resource policies, session revocation filter
    Middleware/           # errors, correlation, request limits
    Configuration/        # options validadas por ambiente
    Program.cs
  Chess.Contracts/
    V1/                   # DTO requests/responses; nunca entidades EF
    Realtime/             # event envelopes / versiones
  Chess.Application/
    Services/             # casos de uso y transacciones
    Ports/                # repositorios, reloj, media, pagos, legacy
    Mapping/              # perfiles AutoMapper de proyección
    Validation/           # DTO/domain-boundary validators
  Chess.Domain/
    Games/ Ratings/ Tournaments/ Classroom/ Studies/ Billing/ Identity/
  Chess.Infrastructure/
    Persistence/
      ChessDbContext.cs
      Configurations/
      Repositories/
      StoredProcedures/
    Legacy/
      LegacyGateway.cs
      LegacyIdentityBridge.cs
      WorkflowContractRegistry.cs
      LegacyRealtimeGateway.cs
    Identity/             # signing keys, refresh sessions, revocations
    Payments/             # provider client / signature verifier
    Media/                # storage / recording metadata
    Messaging/            # outbox, inbox, dispatcher, retry policy
  Chess.Tests/             # dominio, contratos e integración autorizada
contracts/
  legacy/                 # fixtures, correspondencias y errores
  xml/                    # esquemas propuestos y reglas semánticas
  realtime/               # JSON schema/eventos/versionado
ops/
  deployment/             # manifiestos, compatibilidad y rollback
  database/               # propuestas/revisiones aditivas, no autoejecución
~~~

MIG-008–016/025–039. Las dependencias de compilación propuestas son Api→Application/Contracts, Application→Domain/Contracts/Ports, Infrastructure→Application/Domain y composición de Infrastructure en Api. Domain no referencia EF, HTTP, AutoMapper ni XML. Los repositorios no filtran IQueryable a Controllers. No se introduce repositorio genérico CRUD que permita saltar reglas de agregados.

## Rutas y propiedad del estado React

| Ruta propuesta | Componente / estado | Origen actual / evidencia | Backlog |
| --- | --- | --- | --- |
| / y /login | HomePage/LoginPage; sesión en memoria | ChessInicio.xml:2; Auth.js:82 | MIG-031 |
| /play y /games/:gameId | LobbyPage/GamePage; challenges y gameSlice por ID | ChessBattle/ChessBattle.js:1; RTCService.js:69 | MIG-032 |
| /games/:gameId/replay | GameViewerPage; árbol local de lectura | Templex/Views/GameViewer/GameViewer.Client.js:1 | MIG-033 |
| /analysis y /studies/:studyId | AnalysisPage/StudyDetailPage; árbol y selección separados | Templex/Views/Analysis/Analysis.Client.js:1; ESTCapitulo_Guardar.xml:2 | MIG-033 |
| /training, /puzzles, /rush, /battle-rush | Páginas por modo; configuración por tema | playbook:136; roadmap:576 | MIG-036 |
| /tournaments y /tournaments/:id | Listado/detalle/editor; standings por revisión | ChessInfoTournament.xml:2 | MIG-038 |
| /profile y /academies/:id | Perfil/academia; datos confirmados y preferencias | ChessProfile.xml:2; ChessAcademia.xml:2 | MIG-037 |
| /courses/:offerId y /classrooms/:sessionId | CoursePage/ClassroomPage; sesión/asignación por ámbito | LMSCourse/common.js:488; 07-classroom.md:32 | MIG-034/035 |
| /payments y /subscriptions | Billing; estado servidor | ChessPayments.xml:2; ChessSubscriptions.xml:2 | MIG-039 |
| /admin/* | AdminPage o continuidad legacy por capacidad | Core/Main.aspx:1; XTPermisos.xml:2 | MIG-016/039 |

Las fuentes abreviadas se resuelven en el registro y fichas de 13. React Router valida forma de parámetros y retorno al mismo origen; guardas son UX, la API vuelve a autorizar. Mantener tabla explícita URL legacy→ruta nueva con parámetros, retorno del aula y enlaces externos. Un 404 de recurso y una denegación de acceso no deben filtrar datos privados.

Redux Toolkit conserva datos normalizados y revisiones por agregado; Context inyecta clientes/configuración/tema sin duplicar dominio. Estado efímero de hover/arrastre/modal pertenece al componente. Workers, conexión RTC y Jitsi viven en servicios con lifecycle/ref, no como objetos serializados en Redux. Una vista desmontada libera listeners/timers/workers y peticiones Axios cancelables.

**Autoridad:** gameSlice es proyección de SQL; reloj mostrado se calcula desde serverNow/epoch y no decide ganador. Classroom mantiene proyección del estado docente vigente con revision y permisos de servidor; no se reutiliza gameSlice. Una propuesta de persistencia durable del aula requiere schema/ADR, no se presenta como comportamiento existente. Tree/PGN de Analysis nunca actualiza una partida por defecto.

Preferencias de base se guardan, releen y luego cachean. Classic/Classic2/Classic3 siguen locales por usuario/origen con referencias vacías; no se prometen entre dispositivos. Tema forzado de ciego/fantasma no pisa preferencia. Marcador del docente sigue aislado por docente/curso/sesión; cambiarlo a durable es decisión independiente. Fuente: [04-chessbattle.md:43](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/04-chessbattle.md:43>), [roadmap:411](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/11-current-roadmap.md:411>).

## DTOs, servicios y repositorios

Todos los endpoints y DTOs siguientes son **PROPUESTOS**, no rutas detectadas. OpenAPI/Swagger versiona requests, responses, errores y auth. El API no publica directamente entidades ni nombres físicos de esquema. Tipos definitivos de IDs se fijan contra metadatos; propuesta de representación JSON decimal-string para IDs/long evita pérdida si exceden safe integer. Epoch ms actual cabe en number pero debe validarse rango. Dinero usa decimal de servidor y representación decimal-string + moneda, no double.

| API propuesta | DTO principal | Service → Repository/adapter | Invariante / origen |
| --- | --- | --- | --- |
| POST /api/v1/auth/login, /refresh, /logout | LoginRequest, SessionDto | AuthService → RefreshSessionRepository/IdentityBridge | Separar token legacy de JWT; Auth.js:82 |
| GET /api/v1/games/{id} | GameSnapshotDto | MatchQueryService → MatchRepository | Estado/turno/reloj/historial autoritativo; ObtenerDetallePartida.xml |
| POST /api/v1/games/{id}/moves | MoveRequest → MoveAcceptedDto | MatchService → StoredProcedureMatchRepository | expectedPly, duplicado y turno; RegistrarMovimientoPartida.sql:79 |
| POST /api/v1/games/{id}/finish | FinishRequest → GameResultDto | MatchFinalizationService → MatchRepository | Cierre/Elo una vez; FinalizarPartidaConElo.sql:36 |
| POST /api/v1/challenges/{id}/accept | AcceptChallengeRequest → GameCreatedDto | ChallengeService → ChallengeRepository | Toma atómica y disponibilidad; SP_TomarDesafio.sql:1 |
| GET /api/v1/tournaments/{id}/live | TournamentSnapshotDto | TournamentService → TournamentRepository | Ratings por ritmo, puestos y final tardío; SP_PostProcesarPartidaTorneo.sql |
| POST /api/v1/classrooms/{id}/join | JoinSessionRequest → ClassroomAccessDto | ClassroomAccessService → EnrollmentRepository | Mapping identidades, asistencia/saldo; safe_LMS_JoinSession.sql |
| POST /api/v1/classrooms/{id}/assignments | AssignExerciseRequest → AssignmentDto | ClassroomSessionService → ClassroomRepository | assignmentId/deadline/roles; LMSCourse/common.js:488 |
| GET/PUT /api/v1/studies/{id} | StudyDto, UpdateChapterRequest | StudyService → StudyRepository | Propietario/invitado/público; ESTEstudio_ValidarPropietario.xml |
| POST /api/v1/payments/webhooks/{provider} | ProviderWebhookEnvelope | PaymentService → Inbox/PaymentRepository | IdPago, firma/consulta proveedor; ConfirmarPagoYAsignarSesiones.sql:45 |
| POST /api/v1/recordings | CreateRecordingRequest → RecordingUploadDto | RecordingService → RecordingRepository/StorageAdapter | Docente/sesión y recuperación; LMSCourse/script.js |
| GET/PATCH /api/v1/me/preferences | PreferencesDto/UpdatePreferencesRequest | ProfileService → ProfileRepository | Allowlist de campos, relectura de base; 04-chessbattle.md:35 |

MoveRequest propone commandId, expectedPly, baseRevision, from/to, promoción o drop cuando aplique. Actor, color autorizado, tiempo, rating y ganador **se derivan en servidor**; no son campos de confianza del comando. El adapter legacy convierte a Pk/Inicio/Destino/Pieza/Pgn/MoverColor/ExpectedPly solo tras validar contexto. El servidor decide cómo producir/cotejar PGN con el motor caracterizado; no se afirma que el SP actual valide toda la legalidad.

GameSnapshotDto propone gameId, mode, variant, initialFen/currentFen, moveSeq, revision, players, sideToMove, whiteMs/blackMs, lastMoveEpochMs, serverNowMs y result. FEN/PGN/replay son coherentes con un mismo snapshot. No exponer PGN completo a un rol que por regla de ciego/fantasma deba recibir representación oculta.

AssignmentDto propone assignmentId, sessionId, exerciseId, startsAtEpochMs, deadlineEpochMs, revision y retorno de actividad; identidad/roles proceden de sesión. Enrollment/Access distingue monto cero explícito de NULL. DTOs de resultado conservan AlreadyProcessed/Duplicated como semántica normalizada, no como doble éxito con nuevo efecto.

HTTP nuevo: 400 formato; 401 sesión ausente/expirada; 403 permisos; 404 recurso no visible cuando evite enumeración; 409 versión/estado/idempotency-key con payload distinto; 422 regla de negocio validada. ProblemDetails incluye code/correlationId y extensiones permitidas. La capa legacy traduce el envelope sin perder códigos como TIEMPO_AUN_VIGENTE; errores de negocio históricos con HTTP 200 no se confunden con éxito. MIG-012/025.

## EF Core, AutoMapper y SQL

EF Core usa configuración explícita por entidad física, tipos/nulabilidad y esquema autorizado. Entidades virtuales/proyecciones sin clave requieren mapping de consulta aprobado; no inventar PK ni guardar expresiones. Global filters pueden ayudar con academia, pero no sustituyen política de recurso ni protegen SQL crudo automáticamente.

Repositorios por agregado encapsulan SQL parametrizado/SP; se prohíbe interpolar nombres suministrados por cliente. Consultas devuelven proyecciones; comandos mantienen frontera transaccional. Mientras el SP cierre/Elo sea autoridad, EF no hace una segunda actualización. No cargar datos antes del lock para luego decidir sobre estado obsoleto. Versionado/rowversion nuevo es propuesta, no columna existente asumida. MIG-006/015/017–020/026.

**AutoMapper permitido:** proyecciones simples de catálogos/perfil/lecturas, con Profiles en Application/Mapping, campos explícitos, configuración validada y consulta acotada. **Mapping manual obligatorio propuesto:** identidades, roles, ownership, dinero/moneda, saldos, clocks/epoch, enums de variante/estado, XML, null/0/empty, comandos y cambios sensibles. No ReverseMap automático de DTO público a entidad protegida. No meter consulta de base, cálculo Elo ni conversión cultural de dinero en resolvers. MIG-004/026.

La ausencia de esquema efectivo bloquea generar migraciones ejecutables. Se conserva la autoridad SQL hasta homologación. Delta futuro se especifica con precondiciones y compatibilidad de lectura/escritura; no Database.Migrate automático en producción.

## Capa anticorrupción y XML

LegacyGateway y WorkflowContractRegistry permiten solo operaciones conocidas; cada entrada contiene consumidor, ruta/Id, parámetros, tipos, resultado, error, autorización y efecto. LegacyEnvelopeAdapter traduce Success/Messages/ReturnValue/DataTable y aliases sin convertir todos los nombres indiscriminadamente; variantes PascalCase/lowercase se aceptan solo donde el contrato lo exige. Normalización de null/0/cadena es por campo, no global.

No exponer /executeSql, /executeWorkflow libre o formulario genérico al frontend nuevo. La compatibilidad conserva comportamiento de negocio, no constituye aceptación de todos los permisos heredados. Un servicio de cuenta técnica no suplanta al usuario sin política de recurso y registro verificable. Las rutas de upload/servidor/administración identificadas por análisis API requieren allowlist y límites antes de habilitar equivalentes.

Se proponen XSD por Table/Workflow/Template/Environment y reglas semánticas externas: ID/ruta únicos según precedencia, referencias, firmas SP, outputs, expresiones y origen de valores. XML bien formado no basta; no existe XSD original localizado. Fuente: [inventario 07:415](<D:/EVOLVER/ChessAI/07_INVENTARIO_XMLMODELPROVIDER.md:415>). Importación sin DTD ni entidades externas, límites de tamaño/profundidad, preservación de CDATA, metadata y nodos desconocidos en cuarentena. No compilar/evaluar scripts de una plantilla importada.

Artefacto de contrato propone schemaVersion, sourceHash, sourcePath y status (observado/propuesto/no resuelto). Environments y Version se comparan, no se elige ganador por timestamp; el despliegue efectivo define qué hay que preservar tras verificación. MIG-013–016.

## JWT, refresh, roles y aislamiento

La sesión actual incluye token API y sincronización BackOffice; el aula dispone de selección especial de token genérico. Fuentes: [Auth.getBackOfficeSessionInfo:82](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/Common/Auth.js:82>), [ServiceBase.getToken:8](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/svc/ServiceBase.js:8>). El diseño nuevo no trata ese token como JWT.

Propuesta: access JWT corto en memoria, refresh opaco en cookie HttpOnly/Secure con SameSite ajustado al origen, comprobación Origin/antiforgery en endpoints de cookie y allowlist CORS. Guardar solo hash del refresh con familyId, sessionId, expiración, replacedBy/revokedAt; rotación atómica de un solo uso y detección de replay revoca familia. Duraciones se acuerdan en G2 y no se inventan como requisito existente.

JWT valida firma/algoritmo permitido, issuer, audience, exp/nbf y key id; rotación de claves con ventana acotada. Claims mínimos: sub canónico, sid, jti y versión de sesión/permisos; roles de alto nivel no sustituyen membership actual. Revocación de logout/bloqueo/retiro de rol se verifica en API/RTC mediante registro de sesión y caché acotada con invalidación. Propuesta de SLA máximo de 60 s para revocación ordinaria, a ratificar en G2; operaciones críticas consultan estado actual. JWT corto por sí solo no cumple revocación inmediata.

Refresh single-flight en Axios evita carreras entre peticiones; coordinación entre pestañas con señal de sesión, nunca credenciales en BroadcastChannel/localStorage. Una segunda respuesta vieja no sustituye el refresh rotado. 403 no dispara login genérico. Logout revoca sesión/familia, limpia memoria/caché del usuario y cierra grupos RTC; la continuidad legacy necesita un cierre explícito separado, no asumir cookie compartida.

| Política propuesta | Validación servidor |
| --- | --- |
| Jugador | Miembro de partida, color/turno autorizado, estado activo; identidad no viene de senderId |
| Espectador | Lectura autorizada; nunca movimiento/cierre/edición |
| Docente | Dueño/asignado a oferta y sesión; puede transmitir, editar y anotar |
| Alumno | Matrícula aprobada, acceso/saldo según oferta, asistencia y sesión activa; color asignado para mover |
| Admin | Permiso por operación/recurso/ambiente; ser docente no implica administrar academia ajena |
| Estudio | Propietario, invitado con permiso o público, según lectura/escritura |
| Webhook | Autenticación/validación del proveedor, idempotencia y asociación de negocio; sin JWT de usuario supuesto |

Mapping explícito XTUsuarios.InternalId→USUUsuario.InternalId→ACAAlumno; no comparar IDs de ámbitos distintos. Nueva principal debe evitar colisión entre ambientes. No atribuir multitenancy completo existente: aislamiento por academia/curso/sesión es política propuesta respaldada por relaciones/requisitos, pendiente matriz completa. Social login verifica servidor issuer/audience/nonce/subject y vínculo externo; no fusiona cuentas solo por email. Hasher/migración de contraseñas heredados quedan pendientes de análisis; rehash oportunista o reset se decide, nunca copiar secretos al navegador. MIG-007/020/027/043.

## Concurrencia, reloj y outbox

Comando nuevo se autentica, identifica ámbito, valida clave idempotente y toma control transaccional del agregado. expectedPly/revision detecta estado obsoleto. Clave repetida con mismo payload devuelve resultado previo; mismo ID con payload distinto produce conflicto. La pareja agregado/commandId debe ser única en almacenamiento aprobado; no se asume índice existente.

SQL observa reloj servidor UTC y epoch; UI interpola para mostrar. El incremento solo se aplica al movimiento confirmado por autoridad. Timeout no se decide por RTC ni reloj del navegador; TIEMPO_AUN_VIGENTE devuelve snapshot/frontera y reintento acotado. La carrera movimiento/timeout requiere prueba y decisión de frontera; no se inventa regla de latencia. Snapshot tardío de partida cerrada se rechaza. Fuentes: [ResolverFinalPorTiempo:57](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_ResolverFinalPorTiempo.sql:57>), [ActualizarSnapshotPartida:29](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_ActualizarSnapshotPartida.sql:29>).

**Outbox propuesto:** OutboxMessage(eventId UUID, aggregateType/id, aggregateVersion bigint, eventType, schemaVersion, payload, occurredAt UTC, publishedAt nullable, attempts, nextAttemptAt, leaseUntil). InboxCommand guarda scope/key, payloadHash, status y resultado mínimo. RefreshSession y OwnershipLease son también tablas nuevas propuestas, no modelos detectados. DDL, defaults, índices y retención necesitan gate de esquema; no crear aquí.

Cambio de estado y outbox deben confirmar en la **misma transacción SQL**. Un SP con transacción propia o runtime legacy puede impedir que el wrapper garantice esa atomicidad: comprobar contrato; si no puede agregarse outbox atómicamente mediante cambio autorizado, bloquear garantía/corte o diseñar reconciliación durable específica. Escribir outbox después de un HTTP exitoso no elimina ventana de pérdida.

Dispatcher obtiene lease, publica con reintentos/backoff y marca envío. Publicación puede repetirse si cae antes de marcar; consumidor deduplica eventId y aplica aggregateVersion. Garantía propuesta: entrega al menos una vez y efecto idempotente, no exactly-once de red. Mantener cola de errores/replay autorizado, lag/edad de evento y reconciliación. No mantener una transacción SQL abierta mientras se llama Jitsi/Mercado Pago.

Pago usa inbox y clave de negocio IdPago tanto en payment como en subscription_authorized_payment; comprobar estado/importe/moneda con proveedor y asociación cob_/ins_. Operación externa y DB no forman una transacción distribuida implícita; usar intents/reconciliación, compensación solo con regla aprobada. Fuente: [ConfirmarPagoYAsignarSesiones:45](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_ConfirmarPagoYAsignarSesiones.sql:45>), [versionado:85](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/03-database-and-versioning.md:85>). MIG-017–022/029.

## RTC, Classroom y media

Core SignalR no habla con cliente legacy: [Microsoft Learn](https://learn.microsoft.com/en-us/aspnet/core/signalr/version-differences?view=aspnetcore-10.0). Opción predeterminada propuesta: old/old y new/new por sala. Puente solo si necesario y probado; conecta ambos protocolos con identidad de servicio limitada, mapea eventos a esquema canónico, conserva IDs y suprime eco/origen. No usa broadcast global ni confía en receivers enviados por navegador.

Envelope nuevo: schemaVersion, eventId, contextType, contextId, aggregateVersion/revision, correlationId, occurredAt y payload. Identidad del emisor y destinatarios se resuelven servidor; messageType allowlist. GameHub publica estados confirmados; ClassroomHub transporta estado del docente autorizado, revisiones y ACK. Una conexión solo entra a grupos autorizados; rejoin revalida permisos y obtiene snapshot, no reproduce ciegamente una cola vieja.

Classroom requiere moveId único por envío (repetir enroque es nueva acción), FEN base/nodo padre, revisión monotónica y ACK después de aplicar/validar. Estado inválido o rama ausente solicita snapshot con throttling; no se acepta solo porque llegó. Alumno sin color no mueve; anotaciones son exclusivas docente, premove es permiso separado. Durante caída RTC se pausan confirmaciones locales; nueva revisión no se sobreescribe con controles antiguos. assignmentId separa ejercicios y deadlines absolutos evitan ventajas por carga tardía. Fuente: [roadmap:539](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/11-current-roadmap.md:539>), [playbook:200](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/10-test-playbook.md:200>).

Media no viaja por GameHub ni concede autorización de tablero. JitsiAdapter maneja entrada/salida y videoConferenceJoined; micrófono/permiso y reintento tienen estado propio, cancelado al finalizar transmisión. RecordingService controla docente/sesión, formato/límite, almacenamiento, checksum y recuperación de carga; su endpoint exacto se cierra con análisis API. Retención/acceso a grabaciones se acuerdan; no atribuir almacenamiento nuevo al sistema actual.

En despliegue multidispositivo, probar PC/Android/iPhone con entrada antes/después de transmisión y permiso denegado/permitido. Error de Jitsi, worker o captura no significa fallo de SignalR. No registrar tokens, SDP ni payloads personales completos. MIG-021/024/028/034/035/042.

## Despliegue y operación

Propuesta inicial: proxy del mismo origen sirve SPA estática y /api/v1, /hubs/game, /hubs/classroom; /legacy conserva host existente. El proxy selecciona cohorte/propietario sin cambiar una sala activa. Ambientes DEV/QA/STAGE/PROD son propuesta de separación, no cuatro despliegues actuales demostrados. Cada ambiente tiene catálogo/configuración/secrets propios y etiqueta de identidad independiente.

Vite expone solo configuración pública; secretos SQL, JWT, pagos, licencia y almacenamiento viven en servidor/gestor de secretos. Configuración tipada validada al iniciar; no copiar conexiones locales a Markdown/JS. Swagger con auth y acceso administrativo controlado fuera de desarrollo; no exponer operaciones peligrosas por conveniencia.

Build futuro reproducible con lockfiles, versiones fijadas, SBOM y checks; no se ejecutó ninguno aquí. Release manifiesta hashes de JS/WASM/API/XML/SP, política de caché, compatibilidad de schema/eventos y revisión de cohortes. Vite puede emitir nombres con hash; para recursos legacy respetar prohibición de query manual ?v=x. Service worker/offline de comandos no se introduce sin decisión adicional.

Health liveness comprueba proceso; readiness comprueba dependencias necesarias sin operaciones mutantes. Logs usan correlationId/eventId/aggregateId opaco, estados/códigos; métricas de HTTP/negocio, lag outbox, duplicados, discordancia de snapshot, RTC reconexión, reloj, media y worker. Trazas sin credenciales ni datos de usuario completos.

Escalado horizontal es gate posterior: estado de ownership/idempotencia/revocación no vive solo en memoria; RTC exige estrategia de scale-out compatible, sesiones/rejoin y pruebas de proxy. No se presupone Redis o servicio administrado existente. Mantener disponibilidad de SP y contratos durante ventana N/N-1; rollback de rutas sin borrar escrituras. Publicación actual manual según [reglas:3](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/02-working-rules.md:3>). MIG-030/044–048.

## Registro de evidencia y confianza

| Evidencia | Símbolo / ubicación | Qué demuestra / límite |
| --- | --- | --- |
| Global.asax:1 | Directiva hereda Evolver.Application.Global_asax | Entrada del host; no startup completo |
| Common/Api.js:29 | Api.apiCall | Envelope y recuperación token cliente; no autorización efectiva servidor |
| svc/ServiceBase.js:8,27 | getToken, postById | Token por contexto y rutas forms; alcance servidor pendiente |
| Common/Auth.js:82 | getBackOfficeSessionInfo | Consulta/sincronía sesión BackOffice; JWT nuevo no existente |
| Common/RTCService.js:69 | sendMessage | Hub legacy sendTextMessage; no compatibilidad Core |
| Common/ChessEngine.js:37,69 | analysisView, analysisPage | Perfiles distintos; Classroom multipv 3 frente a documento contradictorio |
| Environments/Chess/Tables/PARPartida.xml:17,81 | Table Implementation; Column Implementation | Física versus expresión; no DDL activo |
| Environments/Chess/Workflows/Reusable/RegistrarMovimientoPartida.xml:2,9 | Workflow; Activity StoredProcedure | Invocación/contrato XML; no anonimato efectivo demostrado |
| Version/SPs/SP_RegistrarMovimientoPartida.sql:37,79 | RegistrarMovimientoPartida | Transacción/ExpectedPly; no motor completo de legalidad probado |
| Version/SPs/SP_FinalizarPartidaConElo.sql:36,221 | FinalizarPartidaConElo | Bloqueos/commit de script; versión instalada no consultada |
| Version/SPs/SP_ResolverFinalPorTiempo.sql:57 | ResolverFinalPorTiempo | Epoch servidor y cálculo de tiempo en script |
| Version/SPs/SP_ActualizarSnapshotPartida.sql:29 | ActualizarSnapshotPartida | Actualización transaccional condicionada |
| Version/SPs/SP_ConfirmarPagoYAsignarSesiones.sql:45 | ConfirmarPagoYAsignarSesiones | Clave IdPago/bloqueo de script; proveedor real no probado |
| LMSCourse/common.js:488 | Manejo de assignmentId | Identidad de ejercicio y separación local |
| docs/agent-context/10-test-playbook.md:200 | Escenarios Classroom | Criterio de aceptación, no prueba ejecutada |
| docs/agent-context/11-current-roadmap.md:539 | Correcciones RTC locales | Estado documentado pendiente de publicación |

Rutas Common y ChessBoard bajo XMLModelProvider/Templates/PageTemplates/Chess; svc y LMSCourse bajo XMLModelProvider/Templates/PageTemplates; Version y docs bajo XMLModelProvider. Las rutas completas/líneas se incluyen en fichas de 13 y JSON. Confianza alta en declaraciones inspeccionadas; media en correspondencia de ejecución; estado productivo/esquema físico no verificado.

## SUPOSICIONES DETECTADAS

| Propuesta / supuesto | Motivo y evidencia | Impacto y gate |
| --- | --- | --- |
| Monolito modular y SQL compartido transitorio | Host único y SP transaccionales; inventario 01 y scripts | Evita doble autoridad; revisar escala en MIG-030 |
| Redux Toolkit con Context auxiliar | Muchas proyecciones de sesión/partida; monoproceso permite Context o Redux | Decisión de diseño, no librería actual |
| DTOs y rutas /api/v1 | Transporte actual acoplado a forms/workflows | MIG-005/025 valida contrato con consumidores |
| Identidad canónica/JWT/refresh/roles de recurso | Múltiples IDs/tokens; Auth/ServiceBase/07-classroom | MIG-007/027 y pruebas de revocación; no asumir hasher |
| Nuevos XSD, outbox/inbox y ownership | Ausencia XSD y riesgo de duplicados/pérdida entre commit y evento | DDL y atomicidad requieren aprobación técnica antes de activar |
| Autoridad docente persistible | Classroom replica estado docente, sin partida ordinaria | Persistencia durable nueva requiere decisión; no sobrescribir comportamiento local |
| LTS soportada y licencia AutoMapper resueltas | Fin de soporte próximo y documentación oficial | MIG-004 bloquea implementación, sin cambio silencioso |
| Todos los módulos podrán retirar legacy | Surface dinámica y binarios no exhaustivos | Hipótesis no confirmada; conservar capacidad legacy hasta aceptación |

## Condiciones de suficiencia

Arquitectura concreta y trazable para planificar implementación; no especificación ejecutable completa. Antes de retirar legacy deben cerrarse esquema/SP activos, contratos dinámicos críticos, matriz de permisos, media/almacenamiento, administración/reportes, diferencias documentales y pruebas por variante/dispositivo. Evidencia de lectura y descompilación selectiva no prueba cobertura semántica total. Ningún archivo de aplicación, base o build fue modificado/ejecutado en esta entrega.

