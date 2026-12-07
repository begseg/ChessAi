# 10 · Diagramas de arquitectura, datos y flujos

Fecha: **2026-10-31, America/Lima**. Fuente local: `D:/EVOLVER/chess.desa.evolverapps.com`. Git interno XMLModelProvider: `c2d5bae8146a9f50c85939d706c209e7983e35fd`, con cambios pendientes conservados. Este documento forma parte de la ingeniería inversa solicitada en monoproceso.md.

**Convenciones:** observado = fuente textual o metadato del binario local; propuesta = diseño de migración aún no implementado; pendiente = no comprobable con esta evidencia. Alta confianza en declaraciones directas; media en interpretación de relaciones; baja en comportamiento externo no validado. Las estimaciones no sustituyen una aceptación funcional. No se ejecutaron operaciones de negocio ni despliegues.

## Mapa global actual

```mermaid
graph TD
  User[Usuario] --> Browser[Navegador]
  Browser --> Host[ASP.NET Evolver]
  Host --> Back[Core y DataForms]
  Host --> Front[PageTemplates y Templex]
  Front --> JS[Servicios JS / tablero / RTC]
  JS --> API[Controllers API y ASMX]
  JS --> Hub[SignalR 2]
  JS --> Worker[Stockfish Worker WASM]
  API --> WF[Workflows]
  API --> Model[XMLProvider y modelo]
  WF --> DB[(Proveedor SQL / SP)]
  Model --> DB
  Host --> Media[Archivos WebM y recursos]
  Lab[HTTP Python local] --> UCI[Stockfish nativo]
```

Evidencia: [Global.asax:1](<D:/EVOLVER/chess.desa.evolverapps.com/Global.asax:1>), [XMLModelProvider/Templates/PageTemplates/LMSCourse.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse.xml:2>), [XMLModelProvider/Templex/Packages/Chess/Layouts/Main/Main.Template.html:7](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Layouts/Main/Main.Template.html:7>), bin/Evolver.Application.dll clases documentadas en 06, bin/Evolver.ModelLoaders.dll en 05. Alta para relaciones declaradas; no diagrama de infraestructura remota comprobada.

## FL-01 · Login y sincronización front/back

- **Origen:** ChessLogin/basicLogin o flujo compartido de autenticación.
- **Destino:** Sesión API y WebForms; frontend autenticado.
- **Servicios:** Auth.login → Api.apiCall → Auth.syncAdminSession; formulario oculto del host.
- **Reglas/condiciones:** Esperar sincronización antes de anunciar usuario; no tratar cualquier sesión previa como éxito; fallback 401/403 existente documentado.
- **Archivos y evidencia:** [XMLModelProvider/Templates/PageTemplates/Chess/Common/Auth.js:651](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/Common/Auth.js:651>); [XMLModelProvider/Templates/PageTemplates/Chess/Common/Auth.js:840](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/Common/Auth.js:840>).
- **Confianza:** alta para referencias y secuencia explícita; media cuando el orden depende de modo o implementación del proveedor. Validación estática, no prueba end-to-end.

```mermaid
sequenceDiagram
  participant U as Usuario
  participant F as FrontOffice Auth
  participant A as API login
  participant B as BackOffice
  U->>F: login(usuario, clave)
  F->>A: POST auth/login
  A-->>F: Resultado / token
  F->>B: consultar sesión y sincronizar mediante iframe
  alt sincronización confirmada por lógica actual
    B-->>F: resultado true
    F-->>F: publicar user-changed
    F-->>U: devolver token al llamador
  else falla sincronización
    F-->>U: error; no anunciar éxito
  end
```

## FL-02 · Restauración y notificaciones de sesión

- **Origen:** Carga inicial/focus/visibility o notificación de otra pestaña.
- **Destino:** Estado frontend actualizado y posible recarga de raíz.
- **Servicios:** GetSessionInfo / GetFrontSession, Auth.restoreFrontSessionFromBackOffice, Main.js.
- **Reglas/condiciones:** Restauración compartida por promesa en documento; escribir estado antes de notificar; Main actual ignora user-changed/restored.
- **Archivos y evidencia:** [XMLModelProvider/Templates/PageTemplates/Chess/Common/Auth.js:219](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/Common/Auth.js:219>); [XMLModelProvider/Templates/PageTemplates/Chess/Common/Auth.js:446](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/Common/Auth.js:446>); [Scripts/Pages/Main.js:13](<D:/EVOLVER/chess.desa.evolverapps.com/Scripts/Pages/Main.js:13>).
- **Confianza:** alta para referencias y secuencia explícita; media cuando el orden depende de modo o implementación del proveedor. Validación estática, no prueba end-to-end.

```mermaid
sequenceDiagram
  participant F as FrontOffice
  participant S as Sesión de servidor
  participant Tabs as Otras pestañas
  participant M as Main.js actual
  F->>S: consultar y restaurar contexto
  S-->>F: sesión y datos del usuario
  F->>F: escribir almacenamiento
  F->>Tabs: front-session-restored
  F->>F: reloadApplicationRoot
  Tabs->>M: aviso de cambio
  Note over M: receptor actual solo atiende closed/expired
  Note over F,M: mecanismo propuesto por Evolver aún no implementado aquí
```

## FL-03 · Navegación a BackOffice y anidación

- **Origen:** Mis academias → goAcademiaBO.
- **Destino:** /admin → Main; ventana actual o FrameContent.
- **Servicios:** CUtils.getBackOfficeUrl, BackOfficeRedirect.goNow.
- **Reglas/condiciones:** window.location.assign navega contexto actual; guardia de top no implementada en esa vista.
- **Archivos y evidencia:** [XMLModelProvider/Templates/PageTemplates/Chess/ChessMisAcademias/ChessMisAcademias.js:70](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/ChessMisAcademias/ChessMisAcademias.js:70>); [XMLModelProvider/Templex/Packages/Chess/Views/BackOfficeRedirect/BackOfficeRedirect.Client.js:36](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/BackOfficeRedirect/BackOfficeRedirect.Client.js:36>).
- **Confianza:** alta para referencias y secuencia explícita; media cuando el orden depende de modo o implementación del proveedor. Validación estática, no prueba end-to-end.

```mermaid
flowchart TD
  A[Mis academias] --> B[BackOfficeRedirect]
  B --> C{Contexto actual}
  C -->|Ventana principal| D[BackOffice único]
  C -->|FrameContent| E[Otro BackOffice dentro del contenedor]
  E --> F[Dos estructuras visuales]
  G[Operación de navegación raíz propuesta] -. futura integración .-> D
```

## FL-04 · Consulta y mantenimiento genérico de entidad

- **Origen:** Página y servicio derivado de ServiceBase.
- **Destino:** FormController / modelo y proveedor de datos.
- **Servicios:** sel/selByFilters/ins/upd; Token; Api.dataTableToObjs.
- **Reglas/condiciones:** Selección vacía de postById produce error; Values/Row tienen formas distintas; UI no acredita permiso servidor.
- **Archivos y evidencia:** [XMLModelProvider/Templates/PageTemplates/svc/ServiceBase.js:27](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/svc/ServiceBase.js:27>); [XMLModelProvider/Templates/PageTemplates/svc/ServiceBase.js:66](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/svc/ServiceBase.js:66>); [DataForms/Browse/Browse.aspx:120](<D:/EVOLVER/chess.desa.evolverapps.com/DataForms/Browse/Browse.aspx:120>).
- **Confianza:** alta para referencias y secuencia explícita; media cuando el orden depende de modo o implementación del proveedor. Validación estática, no prueba end-to-end.

```mermaid
sequenceDiagram
  participant V as Vista
  participant C as ServiceBase
  participant API as FormController
  participant M as Modelo y proveedor
  V->>C: sel / filtros / ins / upd
  C->>API: POST forms/... + Token + Values o Row
  API->>M: resolver operación según contexto
  M-->>API: datos o error
  API-->>C: ReturnValue
  C-->>V: objetos adaptados / excepción
```

## FL-05 · Workflow, SXP y procedimiento

- **Origen:** Templex GameViewer o servicio de dominio.
- **Destino:** Modelo/SQL y respuesta de workflow.
- **Servicios:** ChessUtils.executeWf / ServiceBase.executeWf / WorkflowController / Reusable.
- **Reglas/condiciones:** AllowedInvokers, parámetros y salidas del XML; distinguir Default y Output.
- **Archivos y evidencia:** [XMLModelProvider/Templex/Packages/Chess/Views/GameViewer/GameViewer.Client.js:343](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/GameViewer/GameViewer.Client.js:343>); [XMLModelProvider/Templates/PageTemplates/svc/ServiceBase.js:152](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/svc/ServiceBase.js:152>); [Environments/Chess/Workflows/Reusable/ObtenerDetallePartida.xml:17](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Workflows/Reusable/ObtenerDetallePartida.xml:17>).
- **Confianza:** alta para referencias y secuencia explícita; media cuando el orden depende de modo o implementación del proveedor. Validación estática, no prueba end-to-end.

```mermaid
flowchart LR
  V[Vista] --> C[executeWf nombre y Values]
  C --> API[api/wf/id/exec]
  API --> W[Workflow XML]
  W --> SXP[Actividad SXP]
  W --> SP[StoredProcedureName]
  SXP --> O[Salidas declaradas]
  SP --> O
  O --> R[ReturnValue Default / Output]
  R --> V
```

## FL-06 · Tablero, persistencia y RTC

- **Origen:** Interacción/estado restaurado en ChessBattle o tablero de aula.
- **Destino:** Estado visual, servidor y participantes.
- **Servicios:** Board, Piece, Player, servicios de partida, RTCService.
- **Reglas/condiciones:** Legalidad/turno/variante y restauración requieren conservar contrato; rutas de aula no se equiparan a partidas competitivas.
- **Archivos y evidencia:** [XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Board.js:3](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Board.js:3>); [XMLModelProvider/Templates/PageTemplates/Chess/Common/RTCService.js:196](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/Common/RTCService.js:196>); [XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Messages.js:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Messages.js:1>).
- **Confianza:** alta para referencias y secuencia explícita; media cuando el orden depende de modo o implementación del proveedor. Validación estática, no prueba end-to-end.

```mermaid
flowchart TD
  I[Interacción o snapshot] --> B[Board / Piece / Player]
  B --> V[Validación y estado del modo]
  V --> P[Persistencia mediante servicios cuando aplica]
  V --> R[Mensajes RTC del modo]
  R --> H[GlobalHub / transporte]
  H --> O[Otros participantes]
  O --> B
  P --> S[Snapshot del servidor]
  S --> B
  N[Orden exacto y autoridad varían por modo] -. detalle en 03 y 08 .-> V
```

## FL-07 · Inicio/finalización de clase y captura WebM

- **Origen:** Docente pulsa Sesión → Iniciar / Finalizar.
- **Destino:** Sesión backend, grabación local y subida de fragmentos.
- **Servicios:** safe_LMS_StartSession/EndSession; Recorder.Start/Stop/Upload; Common.SendMessge.
- **Reglas/condiciones:** IsTrainer y flags impiden doble operación; SessionId fijado antes de captura; finally limpia flags; captura distinta de ejercicio PGN.
- **Archivos y evidencia:** [XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:9118](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:9118>); [XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:9172](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:9172>); [XMLModelProvider/Templates/PageTemplates/LMSCourse/common.js:949](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/common.js:949>).
- **Confianza:** alta para referencias y secuencia explícita; media cuando el orden depende de modo o implementación del proveedor. Validación estática, no prueba end-to-end.

```mermaid
sequenceDiagram
  participant D as Docente
  participant C as LMSCourse
  participant S as WidgetPage / SP
  participant R as Recorder
  participant U as Upload
  D->>C: Iniciar
  C->>C: validar rol y flags; startPending
  C->>S: safe_LMS_StartSession
  S-->>C: sesid
  C->>C: fijar SessionId y notificar ses_start
  C->>R: Start tras aviso y permiso
  R->>U: fragmentos por cola secuencial
  C->>C: finally liberar inicio / recuperar UI
  D->>C: Finalizar
  C->>S: safe_LMS_EndSession
  S-->>C: resultado
  C->>R: Stop y drenaje de cola
  C->>C: limpiar transmisión, ejercicio y SessionId
  R-->>C: recorded / uploaded / captureError
  C->>C: finally liberar finalización / recuperar UI
```

## FL-08 · Chat de aula y bootstrap de tablero

- **Origen:** Alumno entra / participante envía mensaje / actividad cambia.
- **Destino:** Chat de participantes y tablero embebido preparado.
- **Servicios:** ClassroomChatSync, Common, RTCService, LMSCourse/ChessBattle.
- **Reglas/condiciones:** Eventos avisan de novedades; consultas obtienen mensajes; evitar duplicados y respetar cursor; readiness explícito y recuperación según código.
- **Archivos y evidencia:** [XMLModelProvider/Templates/PageTemplates/LMSCourse/ChatSync.js:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/ChatSync.js:2>); [XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:8781](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:8781>); [XMLModelProvider/Templates/PageTemplates/LMSCourse/common.js:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/common.js:1>).
- **Confianza:** alta para referencias y secuencia explícita; media cuando el orden depende de modo o implementación del proveedor. Validación estática, no prueba end-to-end.

```mermaid
flowchart LR
  U[Entrada o mensaje] --> C[Common / persistencia]
  C --> N[Aviso RTC]
  N --> Q[Consulta de novedades]
  Q --> D[Cursor y deduplicación]
  D --> UI[Chat / presencia]
  A[Selección de actividad] --> I[Iframe ChessBattle]
  I --> R[Señal de tablero listo]
  R --> L[LMSCourse aplica estado]
  F[Sondeo y recuperación] -. respaldo .-> Q
```

## FL-09 · Carga, serialización y persistencia de modelo XML

- **Origen:** Catálogo de entorno o edición de metadatos.
- **Destino:** Objetos Environment/Table/Column y archivos XML.
- **Servicios:** XMLLoader, XMLProvider, XMLStorer y clases Model.
- **Reglas/condiciones:** LoadEnvironment valida Id de tabla; ToXML/FromXML y defaults; validación XML bien formado no equivale a contrato.
- **Archivos y evidencia:** [XMLModelProvider/Environments.xml:3](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Environments.xml:3>); [Environments/Chess/Tables/ACAAcademia.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Tables/ACAAcademia.xml:2>); [bin/Evolver.ModelLoaders.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.ModelLoaders.dll>).
- **Confianza:** alta para referencias y secuencia explícita; media cuando el orden depende de modo o implementación del proveedor. Validación estática, no prueba end-to-end.

```mermaid
flowchart LR
  Catalog[Environments.xml] --> Loader[XMLLoader]
  Folder[Entorno / Tables] --> Loader
  Loader --> Objects[Environment / Table / Column]
  Provider[XMLProvider] --> Objects
  Objects --> UI[Formularios y metadata]
  Objects --> XML[ToXML]
  XML --> Storer[XMLStorer.UpdateTableFile]
  Storer --> Folder
```

## FL-10 · Tarea programada de estado

- **Origen:** Tasks.xml, tarea habilitada.
- **Destino:** Workflow ActualizarEstadosTorneos.
- **Servicios:** Scheduler Evolver → paso Workflow con PK.
- **Reglas/condiciones:** Declarado Daily con RepeatEvery 00:01:00; ejecución efectiva no probada; no asumir timezone/idempotencia.
- **Archivos y evidencia:** [XMLModelProvider/Tasks/Tasks.xml:7](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Tasks/Tasks.xml:7>); [XMLModelProvider/Tasks/Tasks.xml:20](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Tasks/Tasks.xml:20>).
- **Confianza:** alta para referencias y secuencia explícita; media cuando el orden depende de modo o implementación del proveedor. Validación estática, no prueba end-to-end.

```mermaid
flowchart TD
  T[Tasks.xml Enabled True] --> R[Trigger Daily / repetir 1 minuto]
  R --> W[Workflow ActualizarEstadosTorneos PK 1]
  W --> D[Operaciones declaradas en workflow]
  U[Scheduler activo y zona horaria no comprobados] -. límite .-> R
```

## FL-11 · Sincronización de entornos y publicación

- **Origen:** Pantallas Config/Synch y operadores.
- **Destino:** Repositorio/entorno o artefactos externos.
- **Servicios:** RepositorySyncController / SyncController; configuración externa.
- **Reglas/condiciones:** No es sincronización Git automática; autenticación y contratos exactos en 06; no ejecución en esta fase.
- **Archivos y evidencia:** [Config/Synch/EnvSynch.aspx:1](<D:/EVOLVER/chess.desa.evolverapps.com/Config/Synch/EnvSynch.aspx:1>); [Config/Synch/EnvRepository.aspx:1333](<D:/EVOLVER/chess.desa.evolverapps.com/Config/Synch/EnvRepository.aspx:1333>); [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>).
- **Confianza:** alta para referencias y secuencia explícita; media cuando el orden depende de modo o implementación del proveedor. Validación estática, no prueba end-to-end.

```mermaid
flowchart LR
  UI[Config/Synch] --> C[Controllers de sincronización]
  C --> E[Entorno / repositorio configurado]
  E --> A[Archivos o metadata]
  Git[Git XMLModelProvider] -. publicación separada .-> A
  Unknown[Destino real no verificado] -. límite .-> E
```

## Diagrama de datos

El ER reconstruido por entidad y relaciones está en [07_MODELO_DATOS.md](07_MODELO_DATOS.md), junto con la evidencia de cardinalidad y sus límites. No se inventan relaciones por semejanza de nombres.

## Mapa objetivo (propuesta, no implementación actual)

```mermaid
graph TD
  React[React TypeScript / Router] --> Client[Axios / adaptadores DTO]
  Client --> Api[ASP.NET Core Controllers]
  Api --> Auth[JWT / políticas de recurso]
  Api --> App[Application Services]
  App --> Domain[Reglas y contratos de dominio]
  App --> Repo[Repositories / EF Core]
  App --> Adapters[Adaptadores XML / SP legados]
  Repo --> DB[(Persistencia)]
  Adapters --> Legacy[Evolver durante coexistencia]
  App --> RT[Hub Core / eventos]
  RT --> React
  React --> Worker[Worker del tablero / análisis]
  React --> Capture[Captura y cola de fragmentos]
  Capture --> Storage[Servicio de grabación]
```

Fundamento: dependencias actuales de 01/09 y objetivo solicitado. Fronteras concretas, autenticación y coexistencia en 14. No se seleccionó infraestructura cloud ni se ejecutó la migración.

## SUPOSICIONES DETECTADAS

- Diagramas son abstracciones de los archivos citados: no contienen todos los callbacks y rutas de error; el catálogo de reglas/contratos amplía el detalle. Impacto: no usarlos como sustituto de pruebas de paridad.
- El servidor SQL/externo se representa por contrato, no por infraestructura auditada. Impacto: estados efectivos, concurrencia y permisos deben validarse antes del corte.
- Las correcciones de sesión propuestas por Evolver se distinguen del Main.js actual; no se documentan como implementadas. Impacto: integrar solo tras entrega del contrato definitivo.
