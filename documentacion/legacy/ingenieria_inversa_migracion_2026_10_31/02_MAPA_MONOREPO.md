# 02 · Mapa del repositorio y frontera de migración

Fecha: **2026-10-31, America/Lima**. Fuente local: `D:/EVOLVER/chess.desa.evolverapps.com`. Git interno XMLModelProvider: `c2d5bae8146a9f50c85939d706c209e7983e35fd`, con cambios pendientes conservados. Este documento forma parte de la ingeniería inversa solicitada en monoproceso.md.

**Convenciones:** observado = fuente textual o metadato del binario local; propuesta = diseño de migración aún no implementado; pendiente = no comprobable con esta evidencia. Alta confianza en declaraciones directas; media en interpretación de relaciones; baja en comportamiento externo no validado. Las estimaciones no sustituyen una aceptación funcional. No se ejecutaron operaciones de negocio ni despliegues.

## Índice global reutilizado

El índice físico completo continúa en [00_INVENTARIO_MONOREPO.md](../00_INVENTARIO_MONOREPO.md) y [09_COBERTURA_INVENTARIO.md](../09_COBERTURA_INVENTARIO.md). No se duplica ni reconstruye: misma raíz, 7332 archivos y 1202 carpetas. Esta fase añade responsabilidad y destino de migración a ese índice. **Todas las carpetas están contabilizadas**; analizar un log/media por su papel de almacenamiento no implica leer datos personales como código.

## Detección de organización

Nx, Turbo, Lerna, Yarn/npm/PNPM Workspaces y Rush no detectados; único package.json operativo bajo Custom/Stockfish corresponde al vendor chessboardjs. No solución .NET ni pipeline de compilación integral encontrado. Git inicia en XMLModelProvider, mientras Core, Scripts, Environments y bin están fuera. Referencias: [Custom/Stockfish/package.json:3](<D:/EVOLVER/chess.desa.evolverapps.com/Custom/Stockfish/package.json:3>), [Global.asax:1](<D:/EVOLVER/chess.desa.evolverapps.com/Global.asax:1>) y 05_MAPA_DESPLIEGUE de fase anterior.

## Carpetas principales: inventario de responsabilidad

| Ruta | Tipo | Propósito observado | Criticidad estimada | Evidencia / destino |
| --- | --- | --- | --- | --- |
| [.tools](<D:/EVOLVER/chess.desa.evolverapps.com/.tools>) | Utilidad | Herramientas de análisis y diagnósticos; no publicación del portal | Baja | Índice físico anterior; destinos por componente en 09/13/14 |
| [.vs](<D:/EVOLVER/chess.desa.evolverapps.com/.vs>) | Configuración | Perfil de IDE/IIS Express; configuración distinta de tasks.json | Media | Índice físico anterior; destinos por componente en 09/13/14 |
| [.vscode](<D:/EVOLVER/chess.desa.evolverapps.com/.vscode>) | Configuración | Arranque local del host | Media | Índice físico anterior; destinos por componente en 09/13/14 |
| [App_Data](<D:/EVOLVER/chess.desa.evolverapps.com/App_Data>) | Infraestructura | Directorio de almacenamiento ASP.NET, vacío | Media | Índice físico anterior; destinos por componente en 09/13/14 |
| [App_GlobalResources](<D:/EVOLVER/chess.desa.evolverapps.com/App_GlobalResources>) | Shared | Recursos globales Web Forms | Media | Índice físico anterior; destinos por componente en 09/13/14 |
| [App_Start](<D:/EVOLVER/chess.desa.evolverapps.com/App_Start>) | Infraestructura | Registro Swagger/Web API | Alta | Índice físico anterior; destinos por componente en 09/13/14 |
| [App_Themes](<D:/EVOLVER/chess.desa.evolverapps.com/App_Themes>) | Shared | Skins de controles Web Forms | Media | Índice físico anterior; destinos por componente en 09/13/14 |
| [Backups](<D:/EVOLVER/chess.desa.evolverapps.com/Backups>) | Utilidad | Copias históricas, no fuente efectiva por existencia | Baja | Índice físico anterior; destinos por componente en 09/13/14 |
| [bin](<D:/EVOLVER/chess.desa.evolverapps.com/bin>) | Librería | Runtime Evolver y bibliotecas distribuidas; productores de APIs | Alta | Índice físico anterior; destinos por componente en 09/13/14 |
| [chessBk](<D:/EVOLVER/chess.desa.evolverapps.com/chessBk>) | Utilidad | Copia física; no app independiente demostrada | Baja | Índice físico anterior; destinos por componente en 09/13/14 |
| [Config](<D:/EVOLVER/chess.desa.evolverapps.com/Config>) | Aplicación | Administración de metadatos, seguridad, sincronización | Alta | Índice físico anterior; destinos por componente en 09/13/14 |
| [Core](<D:/EVOLVER/chess.desa.evolverapps.com/Core>) | Aplicación | Shell backoffice, login y selección de entorno | Alta | Índice físico anterior; destinos por componente en 09/13/14 |
| [Custom](<D:/EVOLVER/chess.desa.evolverapps.com/Custom>) | Integración | Motores/tableros y muestras distribuidas | Media | Índice físico anterior; destinos por componente en 09/13/14 |
| [DataForms](<D:/EVOLVER/chess.desa.evolverapps.com/DataForms>) | Aplicación | CRUD, filtros y WidgetPage para acceso a datos | Alta | Índice físico anterior; destinos por componente en 09/13/14 |
| [Dialogs](<D:/EVOLVER/chess.desa.evolverapps.com/Dialogs>) | Shared | Diálogos genéricos de sistema | Media | Índice físico anterior; destinos por componente en 09/13/14 |
| [docs](<D:/EVOLVER/chess.desa.evolverapps.com/docs>) | Configuración | Contexto documental; contrastado con código | Baja | Índice físico anterior; destinos por componente en 09/13/14 |
| [Environments](<D:/EVOLVER/chess.desa.evolverapps.com/Environments>) | Dominio | Entidades, navegación, workflows y estado de Chess | Alta | Índice físico anterior; destinos por componente en 09/13/14 |
| [Files](<D:/EVOLVER/chess.desa.evolverapps.com/Files>) | Infraestructura | Media persistida, incluidos WebM; no examinar registros como código | Alta | Índice físico anterior; destinos por componente en 09/13/14 |
| [fonts](<D:/EVOLVER/chess.desa.evolverapps.com/fonts>) | Shared | Fuentes visuales | Baja | Índice físico anterior; destinos por componente en 09/13/14 |
| [Fragments](<D:/EVOLVER/chess.desa.evolverapps.com/Fragments>) | Shared | Fragmentos UI | Baja | Índice físico anterior; destinos por componente en 09/13/14 |
| [Handlers](<D:/EVOLVER/chess.desa.evolverapps.com/Handlers>) | Integración | HTTP: cargas/fotos/temas | Alta | Índice físico anterior; destinos por componente en 09/13/14 |
| [Images](<D:/EVOLVER/chess.desa.evolverapps.com/Images>) | Shared | Recursos visuales | Baja | Índice físico anterior; destinos por componente en 09/13/14 |
| [InnerModels](<D:/EVOLVER/chess.desa.evolverapps.com/InnerModels>) | Dominio | Metamodelo que describe Environment/Table/Column | Alta | Índice físico anterior; destinos por componente en 09/13/14 |
| [Install](<D:/EVOLVER/chess.desa.evolverapps.com/Install>) | Scripts | Artefactos de instalación de plataforma | Alta | Índice físico anterior; destinos por componente en 09/13/14 |
| [Logs](<D:/EVOLVER/chess.desa.evolverapps.com/Logs>) | Infraestructura | Registro de ejecución; contenido personal no volcado | Media | Índice físico anterior; destinos por componente en 09/13/14 |
| [Reports](<D:/EVOLVER/chess.desa.evolverapps.com/Reports>) | Shared | Definiciones de informes RDLC | Media | Índice físico anterior; destinos por componente en 09/13/14 |
| [Scripts](<D:/EVOLVER/chess.desa.evolverapps.com/Scripts>) | Shared | Sistema JS, servicios y bibliotecas de terceros | Alta | Índice físico anterior; destinos por componente en 09/13/14 |
| [Service References](<D:/EVOLVER/chess.desa.evolverapps.com/Service References>) | Integración | Contratos SOAP/WCF | Media | Índice físico anterior; destinos por componente en 09/13/14 |
| [SqlServerTypes](<D:/EVOLVER/chess.desa.evolverapps.com/SqlServerTypes>) | Librería | Dependencias nativas de SQL Server | Media | Índice físico anterior; destinos por componente en 09/13/14 |
| [Styles](<D:/EVOLVER/chess.desa.evolverapps.com/Styles>) | Shared | CSS de sistema | Media | Índice físico anterior; destinos por componente en 09/13/14 |
| [Test](<D:/EVOLVER/chess.desa.evolverapps.com/Test>) | Utilidad | Operaciones de diagnóstico/administración; no ejecutadas | Alta | Índice físico anterior; destinos por componente en 09/13/14 |
| [UserControls](<D:/EVOLVER/chess.desa.evolverapps.com/UserControls>) | Shared | Controles Web Forms reutilizados | Alta | Índice físico anterior; destinos por componente en 09/13/14 |
| [Utilities](<D:/EVOLVER/chess.desa.evolverapps.com/Utilities>) | Utilidad | Páginas auxiliares | Media | Índice físico anterior; destinos por componente en 09/13/14 |
| [Version](<D:/EVOLVER/chess.desa.evolverapps.com/Version>) | Scripts | Contenedor externo de versionado, vacío | Baja | Índice físico anterior; destinos por componente en 09/13/14 |
| [Widgets](<D:/EVOLVER/chess.desa.evolverapps.com/Widgets>) | Shared | Controles de widgets del host | Alta | Índice físico anterior; destinos por componente en 09/13/14 |
| [WS](<D:/EVOLVER/chess.desa.evolverapps.com/WS>) | Integración | Endpoints ASMX | Alta | Índice físico anterior; destinos por componente en 09/13/14 |
| [XML](<D:/EVOLVER/chess.desa.evolverapps.com/XML>) | Shared | Transformación de menú XSLT | Media | Índice físico anterior; destinos por componente en 09/13/14 |
| [XMLModelProvider](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider>) | Dominio | Repositorio de extensiones ChessFace; no contiene todo Evolver | Alta | Índice físico anterior; destinos por componente en 09/13/14 |

## Capas internas de XMLModelProvider

| Ruta | Papel | Consumidores | Tratamiento propuesto |
| --- | --- | --- | --- |
| [XMLModelProvider/Templates/PageTemplates](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates>) | Definiciones XML + código de pantalla | WidgetPage / ruta wpage | DTO/config de pantalla y rutas React; conservar contracts legados durante transición |
| [XMLModelProvider/Templex/Packages/Chess](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess>) | Layouts, Common, Views, Scripts, Styles; compile Autodetect | Ruta t/Chess | Componentes React, TS y servicios adaptadores; eliminar dependencia del compilador solo tras paridad |
| [XMLModelProvider/Templex/Assemblies](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Assemblies>) | Artefactos compilados/hashes | Runtime Templex | Artefactos de build; no traducir DLL generado como componente independiente |
| [XMLModelProvider/Templates/Environments/Generic](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/Environments/Generic>) | Modelo genérico de usuarios/roles/permisos y catálogos | Modelo de entorno | Políticas/Identity/configuración explícita; no copiar contraseñas existentes al JSON |
| [XMLModelProvider/Workflows](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Workflows>) | Workflows adicionales | Resolución por provider | Identificar precedencia antes de portar |
| [XMLModelProvider/Version](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version>) | SP, workflow espejo, data fixes | Publicación manual/procesos de despliegue | Scripts de compatibilidad con versionado; no ejecutar data fixes automáticamente |
| [XMLModelProvider/Themes](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Themes>) | Esquemas y recursos visuales | ThemeBase/runtime | Tokens de diseño/componentes; Scheme3 es personalización vigente |
| [XMLModelProvider/Tasks](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Tasks>) | Declaración de tareas | Scheduler Evolver | Worker/control de concurrencia con validación de frecuencia |
| [XMLModelProvider/tests](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/tests>) | Pruebas JS/Node/PowerShell | Validación local | Reutilizar fixtures y agregar pruebas de contratos; sin afirmar ejecución en esta fase |
| [XMLModelProvider/PythonChessAnalysisTest](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/PythonChessAnalysisTest>) | Herramienta HTTP aislada | Prueba local independiente | Mantener aislamiento como oráculo; no asumir dependencia productiva |
| [XMLModelProvider/Resources](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Resources>) | Cadenas localizadas | UI/runtime | Recursos/i18n; preservar claves |
| [XMLModelProvider/docs](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs>) | Historia y decisiones | Equipo/agentes | Conservar evidencias; documento histórico no reemplaza código |
| [XMLModelProvider/backup](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/backup>) | Copias/diagnósticos | No ejecución activa demostrada | Archivo histórico, no inclusión automática en nuevo build |

## Registro de páginas actual y equivalente propuesto

Las rutas indicadas como familia requieren el resolver del host; no se inventa un controller por nombre. El destino React es propuesta, no ruta ya existente.

| Definición / evidencia | Familia de entrada actual | Destino propuesto | Complejidad / riesgo |
| --- | --- | --- | --- |
| [XMLModelProvider/Templates/PageTemplates/Chess/ChessHeader/ChessHeader.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/ChessHeader/ChessHeader.xml:2>) | wpage/ChessHeader/{itemId} | ChessHeaderPage + servicio DTO de dominio | Media / Media |
| [XMLModelProvider/Templates/PageTemplates/ChessAcademia.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessAcademia.xml:2>) | wpage/ChessAcademia/{itemId} | ChessAcademiaPage + servicio DTO de dominio | Media / Media |
| [XMLModelProvider/Templates/PageTemplates/ChessBattle.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessBattle.xml:2>) | wpage/ChessBattle/{itemId} | ChessBattlePage + servicio DTO de dominio | Alta / Alta |
| [XMLModelProvider/Templates/PageTemplates/ChessBoardEloTest.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessBoardEloTest.xml:2>) | wpage/ChessBoardEloTest/{itemId} | ChessBoardEloTestPage + servicio DTO de dominio | Media / Media |
| [XMLModelProvider/Templates/PageTemplates/ChessBoardEloTestExterno.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessBoardEloTestExterno.xml:2>) | wpage/ChessBoardEloTestExterno/{itemId} | ChessBoardEloTestExternoPage + servicio DTO de dominio | Media / Media |
| [XMLModelProvider/Templates/PageTemplates/ChessBoardTest.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessBoardTest.xml:2>) | wpage/ChessBoardTest/{itemId} | ChessBoardTestPage + servicio DTO de dominio | Media / Media |
| [XMLModelProvider/Templates/PageTemplates/ChessCreateTournament.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessCreateTournament.xml:2>) | wpage/ChessCreateTournament/{itemId} | ChessCreateTournamentPage + servicio DTO de dominio | Alta / Alta |
| [XMLModelProvider/Templates/PageTemplates/ChessGrupo.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessGrupo.xml:2>) | wpage/ChessGrupo/{itemId} | ChessGrupoPage + servicio DTO de dominio | Media / Media |
| [XMLModelProvider/Templates/PageTemplates/ChessInfoTournament.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessInfoTournament.xml:2>) | wpage/ChessInfoTournament/{itemId} | ChessInfoTournamentPage + servicio DTO de dominio | Alta / Alta |
| [XMLModelProvider/Templates/PageTemplates/ChessInicio.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessInicio.xml:2>) | wpage/ChessInicio/{itemId} | ChessInicioPage + servicio DTO de dominio | Media / Media |
| [XMLModelProvider/Templates/PageTemplates/ChessJugar.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessJugar.xml:2>) | wpage/ChessJugar/{itemId} | ChessJugarPage + servicio DTO de dominio | Media / Media |
| [XMLModelProvider/Templates/PageTemplates/ChessLandingLearn.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessLandingLearn.xml:2>) | wpage/ChessLandingLearn/{itemId} | ChessLandingLearnPage + servicio DTO de dominio | Media / Media |
| [XMLModelProvider/Templates/PageTemplates/ChessLandingPlay.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessLandingPlay.xml:2>) | wpage/ChessLandingPlay/{itemId} | ChessLandingPlayPage + servicio DTO de dominio | Media / Media |
| [XMLModelProvider/Templates/PageTemplates/ChessLandingTrain.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessLandingTrain.xml:2>) | wpage/ChessLandingTrain/{itemId} | ChessLandingTrainPage + servicio DTO de dominio | Media / Media |
| [XMLModelProvider/Templates/PageTemplates/ChessListTournament.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessListTournament.xml:2>) | wpage/ChessListTournament/{itemId} | ChessListTournamentPage + servicio DTO de dominio | Alta / Alta |
| [XMLModelProvider/Templates/PageTemplates/ChessLogin.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessLogin.xml:2>) | wpage/ChessLogin/{itemId} | ChessLoginPage + servicio DTO de dominio | Alta / Alta |
| [XMLModelProvider/Templates/PageTemplates/ChessMisAcademias.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessMisAcademias.xml:2>) | wpage/ChessMisAcademias/{itemId} | ChessMisAcademiasPage + servicio DTO de dominio | Media / Media |
| [XMLModelProvider/Templates/PageTemplates/ChessPaymentApprov.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessPaymentApprov.xml:2>) | wpage/ChessPaymentApprov/{itemId} | ChessPaymentApprovPage + servicio DTO de dominio | Alta / Alta |
| [XMLModelProvider/Templates/PageTemplates/ChessPaymentRef.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessPaymentRef.xml:2>) | wpage/ChessPaymentRef/{itemId} | ChessPaymentRefPage + servicio DTO de dominio | Alta / Alta |
| [XMLModelProvider/Templates/PageTemplates/ChessPayments.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessPayments.xml:2>) | wpage/ChessPayments/{itemId} | ChessPaymentsPage + servicio DTO de dominio | Alta / Alta |
| [XMLModelProvider/Templates/PageTemplates/ChessPaymentTest.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessPaymentTest.xml:2>) | wpage/ChessPaymentTest/{itemId} | ChessPaymentTestPage + servicio DTO de dominio | Alta / Alta |
| [XMLModelProvider/Templates/PageTemplates/ChessProfile.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessProfile.xml:2>) | wpage/ChessProfile/{itemId} | ChessProfilePage + servicio DTO de dominio | Media / Media |
| [XMLModelProvider/Templates/PageTemplates/ChessRegister.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessRegister.xml:2>) | wpage/ChessRegister/{itemId} | ChessRegisterPage + servicio DTO de dominio | Alta / Alta |
| [XMLModelProvider/Templates/PageTemplates/ChessSubscriptions.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessSubscriptions.xml:2>) | wpage/ChessSubscriptions/{itemId} | ChessSubscriptionsPage + servicio DTO de dominio | Media / Media |
| [XMLModelProvider/Templates/PageTemplates/LMSActivity.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSActivity.xml:2>) | WidgetPage.aspx?tmpl=LMSActivity | LMSActivityPage + servicio DTO de dominio | Alta / Alta |
| [XMLModelProvider/Templates/PageTemplates/LMSCourse.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse.xml:2>) | WidgetPage.aspx?tmpl=LMSCourse | LMSCoursePage + servicio DTO de dominio | Alta / Alta |
| [XMLModelProvider/Templates/PageTemplates/LMSPage.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSPage.xml:2>) | WidgetPage.aspx?tmpl=LMSPage | LMSPagePage + servicio DTO de dominio | Alta / Alta |

## Registro de componentes Templex y sustitución

| Registro | Clase de componente | Destino React propuesto | Evidencia |
| --- | --- | --- | --- |
| Layouts.Main | Layouts | LayoutsMainComponent | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:5](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:5>) |
| Common.Header | Common | CommonHeaderComponent | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:6](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:6>) |
| Common.Footer | Common | CommonFooterComponent | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:7](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:7>) |
| Views.Test | Views | ViewsTestPage | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:8](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:8>) |
| Views.Puzzles | Views | ViewsPuzzlesPage | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:9](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:9>) |
| Common.PuzzleSidebar | Common | CommonPuzzleSidebarComponent | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:10](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:10>) |
| Views.Profile | Views | ViewsProfilePage | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:11](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:11>) |
| Views.Friends | Views | ViewsFriendsPage | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:12](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:12>) |
| Views.GamesManagement | Views | ViewsGamesManagementPage | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:13](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:13>) |
| Views.GameViewer | Views | ViewsGameViewerPage | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:14](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:14>) |
| Views.Training | Views | ViewsTrainingPage | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:15](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:15>) |
| Common.StandardButton | Common | CommonStandardButtonComponent | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:16](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:16>) |
| Common.ViewHeader | Common | CommonViewHeaderComponent | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:17](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:17>) |
| Common.StandardHeader | Common | CommonStandardHeaderComponent | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:18](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:18>) |
| Common.DataTable | Common | CommonDataTableComponent | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:19](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:19>) |
| Common.XTFilteredTable | Common | CommonXTFilteredTableComponent | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:20](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:20>) |
| Views.TrainingTopics | Views | ViewsTrainingTopicsPage | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:21](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:21>) |
| Views.LessonDetail | Views | ViewsLessonDetailPage | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:22](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:22>) |
| Views.Lessons | Views | ViewsLessonsPage | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:23](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:23>) |
| Views.Analysis | Views | ViewsAnalysisPage | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:24](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:24>) |
| Views.StudiesDashboard | Views | ViewsStudiesDashboardPage | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:25](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:25>) |
| Views.StudyDetail | Views | ViewsStudyDetailPage | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:26](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:26>) |
| Views.BoardStudentsExercise | Views | ViewsBoardStudentsExercisePage | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:27](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:27>) |
| Views.BackOfficeRedirect | Views | ViewsBackOfficeRedirectPage | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:28](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:28>) |
| Views.Chat | Views | ViewsChatPage | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:29](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:29>) |

## Reglas de resolución / build / despliegue

- Host: páginas y tipos Inherits/Codebehind → ensamblados de bin; Global.asax y App_Start. Confianza alta para vínculo declarativo.
- PageTemplate: Library Url puede ser relativa al directorio PageTemplates; módulos JQuery/JQueryUI se resuelven por Evolver, no por npm. [XMLModelProvider/Templates/PageTemplates/LMSCourse.xml:5](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse.xml:5>).
- Templex: [[config:layout]], [[templex:...]] y [[file:script/style]]; hash/CompileTrigger Autodetect en Chess.xml. [XMLModelProvider/Templex/Packages/Chess/Views/GameViewer/GameViewer.Template.html:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/GameViewer/GameViewer.Template.html:1>), [XMLModelProvider/Templex/Packages/Chess/Chess.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:2>).
- Modelo: catálogo Environment y carga de Tables por provider; salida de XMLStorer, detallada en 05. No XSD formal hallado.
- SQL/workflow: nombres referenciados no garantizan objeto desplegado. La precedencia de espejos y el comportamiento del proveedor se documentan en 05/07.
- Build: ejecución IIS Express no compila la solución de Evolver. LESS produce CSS según compilerconfig; Python setup instala su entorno. No se ejecutó ninguno.
- Despliegue: documentación indica publicación manual; no hay pipeline integral localizado. Hay partes imprescindibles fuera de Git.

## SUPOSICIONES DETECTADAS

La criticidad se estima por dependencia técnica (host/estado = alta; activos visuales = menor), no por SLA validado. Los nombres de carpetas no bastan para identificar funcionalidades: 03/08 usan métodos/workflows concretos. El análisis no acredita que las mismas versiones existan en desarrollo o producción. Impacto: los gates de 12 deben verificar artefactos y datos antes del corte.
