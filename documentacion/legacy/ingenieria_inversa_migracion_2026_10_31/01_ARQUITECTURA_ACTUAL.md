# 01 · Arquitectura actual y puntos de reconstrucción

Fecha: **2026-10-31, America/Lima**. Fuente local: `D:/EVOLVER/chess.desa.evolverapps.com`. Git interno XMLModelProvider: `c2d5bae8146a9f50c85939d706c209e7983e35fd`, con cambios pendientes conservados. Este documento forma parte de la ingeniería inversa solicitada en monoproceso.md.

**Convenciones:** observado = fuente textual o metadato del binario local; propuesta = diseño de migración aún no implementado; pendiente = no comprobable con esta evidencia. Alta confianza en declaraciones directas; media en interpretación de relaciones; baja en comportamiento externo no validado. Las estimaciones no sustituyen una aceptación funcional. No se ejecutaron operaciones de negocio ni despliegues.

## Índice de esta fase

- [01_ARQUITECTURA_ACTUAL.md](01_ARQUITECTURA_ACTUAL.md)
- [02_MAPA_MONOREPO.md](02_MAPA_MONOREPO.md)
- [03_MAPA_FUNCIONAL.md](03_MAPA_FUNCIONAL.md)
- [04_ANALISIS_ENVIRONMENTS.md](04_ANALISIS_ENVIRONMENTS.md)
- [05_ANALISIS_XMLMODELPROVIDER.md](05_ANALISIS_XMLMODELPROVIDER.md)
- [06_APIS_DETECTADAS.md](06_APIS_DETECTADAS.md)
- [07_MODELO_DATOS.md](07_MODELO_DATOS.md)
- [08_REGLAS_NEGOCIO.md](08_REGLAS_NEGOCIO.md)
- [09_DEPENDENCIAS.md](09_DEPENDENCIAS.md)
- [10_DIAGRAMAS.md](10_DIAGRAMAS.md)
- [11_CODIGO_MUERTO.md](11_CODIGO_MUERTO.md)
- [12_PLAN_MIGRACION.md](12_PLAN_MIGRACION.md)
- [13_BACKLOG_MIGRACION.md](13_BACKLOG_MIGRACION.md)
- [14_ARQUITECTURA_OBJETIVO.md](14_ARQUITECTURA_OBJETIVO.md)
- [15_VALIDACION_FINAL.md](15_VALIDACION_FINAL.md)
- [REQUERIMIENTOS_MIGRACION.json](REQUERIMIENTOS_MIGRACION.json)

## Validación previa del inventario

Se leyeron los once informes de la fase anterior. Se compararon los 7332 archivos y 1202 directorios con el disco: **0 altas, 0 bajas y 0 cambios de tamaño/fecha**, mismo HEAD y mismo estado Git. No se reconstruyó el inventario; se reutilizó su índice y se amplió el análisis. El cotejo previo no disponía de hashes: esta fase registra SHA-256 del texto analizado para futuras comparaciones. La comprobación por tamaño/fecha no demuestra identidad criptográfica con una instantánea pasada.

La fase anterior distinguió 2 unidades ejecutables, 27 PageTemplates, 25 componentes Templex, 81 entidades Chess y 21 etiquetas de módulo. Continúan siendo la base; documentos 05/07 detallan los modelos adicionales Generic y __MODEL__. Evidencia: [inventario anterior](../00_INVENTARIO_MONOREPO.md), [métricas anteriores](../08_METRICAS_REPOSITORIO.md), [validación actual](15_VALIDACION_FINAL.md).

## Arquitectura de la distribución local

Un host ASP.NET clásico ejecuta la plataforma Evolver y sirve tanto BackOffice como FrontOffice. Global.asax enlaza con Evolver.Application.Global_asax; Web.config configura OWIN y bibliotecas de la plataforma. El modelo es declarativo: XML alimenta formularios y consultas; los workflows combinan SXP, SP y otras actividades. La personalización cliente mezcla PageTemplates/widgets con vistas Templex HTML/VB/JS. **No es una aplicación React existente ni un workspace de paquetes**.

Evidencia alta: [Global.asax:1](<D:/EVOLVER/chess.desa.evolverapps.com/Global.asax:1>), [Web.config:51](<D:/EVOLVER/chess.desa.evolverapps.com/Web.config:51>), [XMLModelProvider/Templates/PageTemplates/LMSCourse.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse.xml:2>), [XMLModelProvider/Templex/Packages/Chess/Chess.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:2>), [Environments/Chess/Workflows/Reusable/ObtenerDetallePartida.xml:7](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Workflows/Reusable/ObtenerDetallePartida.xml:7>).

## Capas, responsabilidades y límites

| Capa actual | Responsabilidad observada | Entrada / consumidor | Evidencia y confianza |
| --- | --- | --- | --- |
| ASP.NET System.Web / OWIN | Ciclo de aplicación, rutas Web API y SignalR | Global.asax; Web.config; navegador | [Global.asax:1](<D:/EVOLVER/chess.desa.evolverapps.com/Global.asax:1>); bin/Evolver.Application.dll: WebApiConfig.Register / OwinStartup.Configuration; alta binario local |
| BackOffice Evolver | Página principal y formularios generados según contexto de sesión | /admin → shell; FrameContent; Browse/Edit | [Core/Main.aspx:1](<D:/EVOLVER/chess.desa.evolverapps.com/Core/Main.aspx:1>); [DataForms/Browse/Browse.aspx:120](<D:/EVOLVER/chess.desa.evolverapps.com/DataForms/Browse/Browse.aspx:120>); alta |
| PageTemplates | XML compone widget, librerías, HTML y propiedades de instancia | /wpage/<template>/<item> y WidgetPage?tmpl=... | [XMLModelProvider/Templates/PageTemplates/ChessBattle.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessBattle.xml:2>); [XMLModelProvider/Templates/PageTemplates/LMSCourse.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse.xml:2>); alta declaración |
| Templex | Plantillas con layout/componentes, código VB y cliente JS | /t/Chess/Views.<vista>/<item> | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:2>); [XMLModelProvider/Templex/Packages/Chess/Views/GameViewer/GameViewer.Template.html:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/GameViewer/GameViewer.Template.html:1>); alta |
| Adaptadores cliente | Api/ServiceBase traducen formularios/workflows al formato Values/Row | Token en cabecera; retorno ReturnValue | [XMLModelProvider/Templates/PageTemplates/svc/ServiceBase.js:27](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/svc/ServiceBase.js:27>); [XMLModelProvider/Templates/PageTemplates/svc/ServiceBase.js:152](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/svc/ServiceBase.js:152>); alta |
| Servidor de API genérica | Controllers procesan formularios/workflows y contexto de autenticación | api/{controller}/{id} más atributos de ruta | bin/Evolver.Application.dll, WebApiConfig.Register, FormController, WorkflowController; 06 para métodos y contratos; alta inspección local |
| Modelo y loader XML | Transforma metadatos en objetos Environment/Table/Column | Environments.xml y archivos por entorno | bin/Evolver.ModelLoaders.dll: XMLLoader.LoadEnvironment, XMLProvider, XMLStorer.UpdateTableFile; 05; alta inspección local |
| Workflow y SQL | Actividades encadenadas y procedimientos | Version/Wfs es espejo, Reusable es candidato operativo | [Environments/Chess/Workflows/Reusable/ObtenerDetallePartida.xml:17](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Workflows/Reusable/ObtenerDetallePartida.xml:17>); alta referencia; despliegue SQL no verificado |
| RTC y grabación | Notificación SignalR, chat y WebM por fragments | RTCService, GlobalHub, Recorder | [XMLModelProvider/Templates/PageTemplates/Chess/Common/RTCService.js:196](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/Common/RTCService.js:196>); [XMLModelProvider/Templates/PageTemplates/LMSCourse/common.js:910](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/common.js:910>); alta cliente |
| Motor de ajedrez | Tablero JS y evaluación en workers WASM; laboratorio nativo aparte | ChessEngine, Board, Analysis | 09_DEPENDENCIAS.md; alta declaraciones; no prueba dinámica en esta fase |

## Aplicación A1 · ChessFace / Evolver

- **Objetivo observado:** alojar las pantallas y operaciones declaradas por el modelo Chess (juego, formación y administración), con límites de comportamiento documentados en 03/08.
- **Tecnología/framework:** ASP.NET Web Forms/System.Web; páginas VB, Web API 2, OWIN, SignalR 2, JavaScript/jQuery, Templex y XML. Las versiones 4.5/4.8 de configuración difieren: no asumir una única versión efectiva.
- **Punto de entrada:** [Global.asax:1](<D:/EVOLVER/chess.desa.evolverapps.com/Global.asax:1>); root redirige a ChessLandingPlay ([XMLModelProvider/EvolverConfig.xml:101](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:101>)). El detalle del binario y las rutas está en 06.
- **Dependencias/librerías:** 41 paquetes .NET declarados; 138 DLL bajo bin, scripts vendor y propias Api/Auth/Storage/RTCService/Board/ChessEngine/ServiceBase. Listado y estrategias en 09; no confundir número de DLL con número de paquetes.
- **APIs:** formularios, workflows, login, endpoints ASMX/WidgetPage, SignalR, carga de media y proveedores descritos en 06. El cliente no es la única prueba del contrato: se inspeccionaron selectivamente productores en DLL.
- **Variables:** catálogo y consumo en 04; configuración del host y del modelo fuera del repositorio Git. Valores sensibles redactados.
- **Flujos:** FL-01 a FL-11 de 10; variantes/reglas concretas en 03/08.
- **Complejidad/riesgo de migración:** alta/alta (estimación). Motivo: SQL y workflows con estado, Web Forms generado, identidad compartida, RTC, media y reglas del tablero; referencias previas de esta sección. Impacto: no reemplazar pantallas sin contratos y paridad de servidor.
- **Archivos principales:** [Core/Main.aspx](<D:/EVOLVER/chess.desa.evolverapps.com/Core/Main.aspx>), [Scripts/Pages/Main.js](<D:/EVOLVER/chess.desa.evolverapps.com/Scripts/Pages/Main.js>), [XMLModelProvider/Templates/PageTemplates/Chess/Common/Auth.js](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/Common/Auth.js>), [XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Board.js](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Board.js>), [XMLModelProvider/Templates/PageTemplates/Chess/ChessBattle/ChessBattle.js](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/ChessBattle/ChessBattle.js>), [XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js>), [XMLModelProvider/Templex/Packages/Chess/Chess.xml](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml>), [Environments/Chess.xml](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess.xml>).

## Aplicación A2 · Laboratorio PythonChessAnalysisTest

- **Objetivo:** prueba local aislada de validación de posiciones y análisis UCI, según README y app.py; no sustituye API productiva.
- **Tecnología/framework:** Python 3, ThreadingHTTPServer, python-chess==1.999 y Stockfish nativo.
- **Entrada:** app.py/main; run.ps1 usa puerto 8765; setup.ps1 crea entorno y descarga motor. [XMLModelProvider/PythonChessAnalysisTest/app.py:278](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/PythonChessAnalysisTest/app.py:278>), [XMLModelProvider/PythonChessAnalysisTest/run.ps1:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/PythonChessAnalysisTest/run.ps1:1>).
- **APIs:** POST /api/move, /api/analyze, /api/load-fen; validación genera 400, errores no previstos 500, ruta desconocida 404 ([XMLModelProvider/PythonChessAnalysisTest/app.py:250](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/PythonChessAnalysisTest/app.py:250>)).
- **Variables:** STOCKFISH_PATH; host/port por argumentos.
- **Librerías compartidas:** ninguna del portal demostrada; reutiliza biblioteca estándar Python y motor externo.
- **Complejidad/riesgo:** media/media si se usa como oráculo de pruebas; alta si se pretendiera convertirlo en servicio de producción sin autenticación/aislamiento. Esto último es una inferencia de propósito/arquitectura, no una autorización para publicarlo.
- **Archivos/flujos:** README, app.py, static/app.js, setup.ps1, run.ps1; HTML → fetch → RequestHandler → python-chess/engine. Propuesta: conservar como herramienta de contraste separada durante la migración.

## Frontend actual → React (propuesta)

| Elemento actual | Evidencia | Equivalente propuesto | Invariantes a conservar |
| --- | --- | --- | --- |
| Layouts/Main + Common.Header/Footer | [XMLModelProvider/Templex/Packages/Chess/Layouts/Main/Main.Template.html:27](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Layouts/Main/Main.Template.html:27>) | AppLayout + Outlet + Header/Footer | Identidad/menú según servidor; no recrear backoffice dentro de iframe |
| PageTemplate XML / Templex View | [XMLModelProvider/Templates/PageTemplates/ChessBattle.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessBattle.xml:2>); [XMLModelProvider/Templex/Packages/Chess/Views/Analysis/Analysis.Client.js:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/Analysis/Analysis.Client.js:1>) | Rutas React y componentes por función | URL/identificador, permisos, carga y eventos; no copia literal de jQuery |
| Auth.checkLogin / reconcileBackOfficeSession | [XMLModelProvider/Templates/PageTemplates/Chess/Common/Auth.js:381](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/Common/Auth.js:381>) | AuthProvider + router guard + sesión consultada al backend | Guard del cliente no sustituye autorización |
| Api.apiCall / ServiceBase | [XMLModelProvider/Templates/PageTemplates/svc/ServiceBase.js:27](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/svc/ServiceBase.js:27>) | Instancia Axios + adaptadores DTO + política de error | Token/credenciales no pasan por variables públicas de Vite |
| Globals/localStorage/variables estáticas | [XMLModelProvider/Templates/PageTemplates/Chess/Common/Storage.js:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/Common/Storage.js:1>) | Estado por usuario/sesión y hooks de ciclo de vida | Borrar/reconciliar cachés al cambiar usuario; datos de servidor autoritativos |
| Board / Piece / Square / ChessEngine | [XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Board.js:3](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Board.js:3>) | Engine adapter + Canvas/DOM component + hooks Worker | Turno/FEN/PGN, ramas, variantes, destrucción de listeners/workers |
| LMSCourse/Common/Recorder | [XMLModelProvider/Templates/PageTemplates/LMSCourse/common.js:910](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/common.js:910>) | ClassroomController hooks + MediaCapture service | Separar captura WebM del registro de ejercicio PGN; estados de bloqueo distintos |
| Temas Scheme3 y LESS | [XMLModelProvider/Themes/flatbase/schemes/Scheme3.xml:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Themes/flatbase/schemes/Scheme3.xml:1>) | Tokens visuales y CSS por componente | Medidas, scroll, responsive y accesibilidad verificables; no asumir equivalencia de CSS |

## Backend actual → ASP.NET Core (propuesta)

| Actual | Destino propuesto | Condición de equivalencia |
| --- | --- | --- |
| WebApiConfig / FormController | Controllers y DTOs por recurso; adaptador transitorio de contratos | Contratos/paginación/errores/parámetros completos en 06; no exponer SXP libre al cliente nuevo |
| Workflows XML y actividades SXP/SP | Application Services / handlers transaccionales | Preservar validaciones, orden, efectos y errores de 05/08; SP puente hasta demostrar paridad |
| XMLProvider/Loader/Storer | Importador validado + modelo de configuración y EF mappings | Conservar ids/valores/expresiones desconocidas; no ejecutar arbitrariamente código del XML |
| SessionContext/roles/permisos | JWT Authentication + políticas por operación/recurso | Identidad servidor, revocación y alcance del usuario; restricciones UI no son controles de seguridad |
| SignalR 2 GlobalHub | Hub ASP.NET Core + cliente correspondiente | No compatible directamente con cliente SignalR 2; puente/coexistencia explícitos |
| MediaRecorder / UploadHandler | Servicio de fragmentos ordenados e idempotentes + almacenamiento | ID de sesión fijo, secuencia/checksum, cierre y errores; comportamiento nuevo propuesto |
| Tasks.xml / Workflow periódico | Worker hospedado o scheduler controlado | Horario, exclusión de ejecuciones y efectos idempotentes antes de reemplazo |

La incompatibilidad de SignalR clásico y ASP.NET Core está documentada por [Microsoft](https://learn.microsoft.com/en-us/aspnet/core/signalr/version-differences?view=aspnetcore-10.0). La arquitectura objetivo y las decisiones pendientes están en 14, no se implementaron.

## SUPOSICIONES DETECTADAS

1. **Un host con dos superficies, no dos aplicaciones independientes:** motivo: mismas rutas/contexto y distribución; evidencia Global.asax/Core/PageTemplates; impacto: mantener coherencia de identidad al separar el frontend. Confianza alta estructural.
2. **Espejos versionados no certifican producción:** motivo: fuentes fuera de Git y diferencias entre copias; evidencia 05/07 y archivos Version/Wfs; impacto: solicitar validación de contrato efectivo antes de reescritura. Confianza alta en límite, baja sobre estado remoto.
3. **La inspección de DLL reduce incertidumbre, no equivale al código fuente original:** motivo: decompilación selectiva puede contener tipos desconocidos; evidencia binarios locales, clase/método documentados en 05/06; impacto: revisar contratos en ejecución y obtener esquema/versiones antes de certificar equivalencia.
