# 01 · Aplicaciones detectadas

Fecha: **2026-10-31 (America/Lima)**. Fuente: `D:/EVOLVER/chess.desa.evolverapps.com`. Destino: `D:/EVOLVER/ChessAI`. Inspección estática del árbol de trabajo, incluidos cambios sin commit. Git: `XMLModelProvider`, rama `master`, HEAD `c2d5bae8146a9f50c85939d706c209e7983e35fd`.

Las rutas enlazadas son absolutas. **Alta** = declaración/presencia comprobada; **media** = relación inferida de referencias estáticas; **baja** = intención o consumo no verificable. Criticidad = estimación técnica por papel estructural, no impacto de negocio validado. No se analizaron reglas de negocio, no se ejecutaron aplicaciones/builds, no se consultaron bases ni servidores remotos y no se diseñó migración.

## Criterio de aplicación

Se identificaron **dos unidades ejecutables con punto de entrada comprobable**: el host ASP.NET/Evolver y un laboratorio HTTP Python. FrontOffice, BackOffice, PageTemplates y Templex son superficies/componentes del mismo host, no aplicaciones desplegables independientes demostradas. Evidencia: [Global.asax:1](<D:/EVOLVER/chess.desa.evolverapps.com/Global.asax:1>), [XMLModelProvider/PythonChessAnalysisTest/app.py:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/PythonChessAnalysisTest/app.py:1>), [XMLModelProvider/PythonChessAnalysisTest/run.ps1:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/PythonChessAnalysisTest/run.ps1:1>). Confianza alta.

## A1 · ChessFace sobre host Evolver

- **Ruta:** [.](<D:/EVOLVER/chess.desa.evolverapps.com/.>).
- **Framework/tecnología:** ASP.NET Web Forms/System.Web, VB en páginas y ensamble Evolver; Web API, OWIN, SignalR declarados. [Global.asax:1](<D:/EVOLVER/chess.desa.evolverapps.com/Global.asax:1>), [Web.config:51](<D:/EVOLVER/chess.desa.evolverapps.com/Web.config:51>), [packages.config:11](<D:/EVOLVER/chess.desa.evolverapps.com/packages.config:11>).
- **Entradas:** Global.asax → Evolver.Application.Global_asax; Core/Main.aspx (shell); Core/Login/Login.aspx; DataForms/widget/WidgetPage.aspx; rutas de plantillas registradas en EvolverConfig. [Core/Main.aspx:1](<D:/EVOLVER/chess.desa.evolverapps.com/Core/Main.aspx:1>), [XMLModelProvider/EvolverConfig.xml:100](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:100>). El código de arranque completo se distribuye en DLL; no se localizó Global.asax.vb.
- **Configuración:** Web.config, XMLModelProvider/EvolverConfig.xml, Environments.xml y Environments/Chess.xml.
- **Variables:** parámetros appSettings y Evolver listados sin valores sensibles en 06. No se detectó un .env/workspace de front. Api.env declara Chess: [XMLModelProvider/Templates/PageTemplates/Chess/Common/Api.js:3](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/Common/Api.js:3>).
- **Dependencias internas/shared:** Core/DataForms/Widgets/UserControls, bin/Evolver.*, modelos de Environments, plantillas de XMLModelProvider, Scripts, Themes y Templex. Las referencias de archivo están en 03 y los catálogos en 07.
- **Dependencias externas:** 41 paquetes NuGet declarados; librerías cliente distribuidas, servicios externos y motores WebAssembly, detallados en 02/03.
- **Criticidad estimada:** alta por alojar las rutas y el modelo completos. **Confianza:** alta en estructura; media en resolución interna del runtime.
- **Tamaño del árbol físico:** 7332 archivos; 631203 líneas físicas contadas; 2004.06 MiB. Véase 08: incluye logs, datos y copias; no se confunde con código propio. El conjunto técnico/textual operativo tiene 631203 líneas físicas contadas y 3222 archivos de todas las extensiones.
- **Versiones:** Web.config declara 4.5, PageTemplates/Web.config declara 4.8; no se afirmó una única versión efectiva de .NET.

## A2 · PythonChessAnalysisTest

- **Ruta:** [XMLModelProvider/PythonChessAnalysisTest](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/PythonChessAnalysisTest>).
- **Framework/tecnología:** Python 3, http.server.ThreadingHTTPServer, python-chess y Stockfish nativo mediante UCI. [XMLModelProvider/PythonChessAnalysisTest/app.py:6](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/PythonChessAnalysisTest/app.py:6>), [XMLModelProvider/PythonChessAnalysisTest/requirements.txt:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/PythonChessAnalysisTest/requirements.txt:1>).
- **Entrada/configuración:** app.py; run.ps1 con puerto predeterminado 8765; setup.ps1 crea .runtime/venv y descarga el motor. [XMLModelProvider/PythonChessAnalysisTest/run.ps1:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/PythonChessAnalysisTest/run.ps1:1>), [XMLModelProvider/PythonChessAnalysisTest/setup.ps1:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/PythonChessAnalysisTest/setup.ps1:1>).
- **Variable de entorno:** STOCKFISH_PATH, consumida en app.py:19.
- **Dependencias internas:** static/ y .runtime; no se detectó consumo de las bibliotecas del portal.
- **Externas:** python-chess==1.999 y motor Stockfish 18 descargable según setup.ps1. No se ejecutó ni instaló.
- **Shared:** biblioteca estándar de Python; no prueba de librería compartida con el host.
- **Criticidad estimada:** baja/media: README lo identifica como laboratorio local. **Confianza:** alta por código y README.
- **Tamaño:** 8 archivos; 590 líneas físicas contadas; 0.02 MiB.

## Superficies del host, no aplicaciones independientes

| Superficie | Evidencia | Composición | Confianza |
| --- | --- | --- | --- |
| BackOffice | [Core/Main.aspx:1](<D:/EVOLVER/chess.desa.evolverapps.com/Core/Main.aspx:1>); [DataForms/Browse/Browse.aspx:120](<D:/EVOLVER/chess.desa.evolverapps.com/DataForms/Browse/Browse.aspx:120>) | Shell + formularios genéricos; contenido en iframe | Alta |
| PageTemplates | [XMLModelProvider/Templates/PageTemplates/LMSCourse.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse.xml:2>) | 27 definiciones Template; XML incluye HTML/scripts/estilos | Alta |
| Templex Chess | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:2>) | 25 componentes catalogados, VB + HTML + JS/CSS, compilación Autodetect | Alta |
| Servicios HTTP | [WS/CustomWS.asmx:1](<D:/EVOLVER/chess.desa.evolverapps.com/WS/CustomWS.asmx:1>) | 7 archivos .asmx/.ashx encontrados fuera de respaldo; no equivale al total de rutas API | Alta presencia |

## Inventario de PageTemplates

| Plantilla / evidencia | Ruta de implementación | Dependencias literales salientes | Confianza |
| --- | --- | --- | --- |
| [XMLModelProvider/Templates/PageTemplates/Chess/ChessHeader/ChessHeader.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/ChessHeader/ChessHeader.xml:2>) | XMLModelProvider/Templates/PageTemplates/Chess/ChessHeader | 38 | Alta |
| [XMLModelProvider/Templates/PageTemplates/ChessAcademia.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessAcademia.xml:2>) | XMLModelProvider/Templates/PageTemplates | 11 | Alta |
| [XMLModelProvider/Templates/PageTemplates/ChessBattle.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessBattle.xml:2>) | XMLModelProvider/Templates/PageTemplates | 44 | Alta |
| [XMLModelProvider/Templates/PageTemplates/ChessBoardEloTest.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessBoardEloTest.xml:2>) | XMLModelProvider/Templates/PageTemplates | 6 | Alta |
| [XMLModelProvider/Templates/PageTemplates/ChessBoardEloTestExterno.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessBoardEloTestExterno.xml:2>) | XMLModelProvider/Templates/PageTemplates | 7 | Alta |
| [XMLModelProvider/Templates/PageTemplates/ChessBoardTest.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessBoardTest.xml:2>) | XMLModelProvider/Templates/PageTemplates | 30 | Alta |
| [XMLModelProvider/Templates/PageTemplates/ChessCreateTournament.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessCreateTournament.xml:2>) | XMLModelProvider/Templates/PageTemplates | 27 | Alta |
| [XMLModelProvider/Templates/PageTemplates/ChessGrupo.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessGrupo.xml:2>) | XMLModelProvider/Templates/PageTemplates | 12 | Alta |
| [XMLModelProvider/Templates/PageTemplates/ChessInfoTournament.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessInfoTournament.xml:2>) | XMLModelProvider/Templates/PageTemplates | 24 | Alta |
| [XMLModelProvider/Templates/PageTemplates/ChessInicio.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessInicio.xml:2>) | XMLModelProvider/Templates/PageTemplates | 16 | Alta |
| [XMLModelProvider/Templates/PageTemplates/ChessJugar.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessJugar.xml:2>) | XMLModelProvider/Templates/PageTemplates | 18 | Alta |
| [XMLModelProvider/Templates/PageTemplates/ChessLandingLearn.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessLandingLearn.xml:2>) | XMLModelProvider/Templates/PageTemplates | 5 | Alta |
| [XMLModelProvider/Templates/PageTemplates/ChessLandingPlay.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessLandingPlay.xml:2>) | XMLModelProvider/Templates/PageTemplates | 11 | Alta |
| [XMLModelProvider/Templates/PageTemplates/ChessLandingTrain.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessLandingTrain.xml:2>) | XMLModelProvider/Templates/PageTemplates | 5 | Alta |
| [XMLModelProvider/Templates/PageTemplates/ChessListTournament.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessListTournament.xml:2>) | XMLModelProvider/Templates/PageTemplates | 15 | Alta |
| [XMLModelProvider/Templates/PageTemplates/ChessLogin.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessLogin.xml:2>) | XMLModelProvider/Templates/PageTemplates | 14 | Alta |
| [XMLModelProvider/Templates/PageTemplates/ChessMisAcademias.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessMisAcademias.xml:2>) | XMLModelProvider/Templates/PageTemplates | 12 | Alta |
| [XMLModelProvider/Templates/PageTemplates/ChessPaymentApprov.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessPaymentApprov.xml:2>) | XMLModelProvider/Templates/PageTemplates | 13 | Alta |
| [XMLModelProvider/Templates/PageTemplates/ChessPaymentRef.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessPaymentRef.xml:2>) | XMLModelProvider/Templates/PageTemplates | 13 | Alta |
| [XMLModelProvider/Templates/PageTemplates/ChessPayments.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessPayments.xml:2>) | XMLModelProvider/Templates/PageTemplates | 14 | Alta |
| [XMLModelProvider/Templates/PageTemplates/ChessPaymentTest.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessPaymentTest.xml:2>) | XMLModelProvider/Templates/PageTemplates | 10 | Alta |
| [XMLModelProvider/Templates/PageTemplates/ChessProfile.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessProfile.xml:2>) | XMLModelProvider/Templates/PageTemplates | 13 | Alta |
| [XMLModelProvider/Templates/PageTemplates/ChessRegister.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessRegister.xml:2>) | XMLModelProvider/Templates/PageTemplates | 13 | Alta |
| [XMLModelProvider/Templates/PageTemplates/ChessSubscriptions.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessSubscriptions.xml:2>) | XMLModelProvider/Templates/PageTemplates | 13 | Alta |
| [XMLModelProvider/Templates/PageTemplates/LMSActivity.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSActivity.xml:2>) | XMLModelProvider/Templates/PageTemplates | 4 | Alta |
| [XMLModelProvider/Templates/PageTemplates/LMSCourse.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse.xml:2>) | XMLModelProvider/Templates/PageTemplates | 18 | Alta |
| [XMLModelProvider/Templates/PageTemplates/LMSPage.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSPage.xml:2>) | XMLModelProvider/Templates/PageTemplates | 7 | Alta |

## Inventario de componentes Templex

| Identificador | Declaración | Ruta de componente | Confianza |
| --- | --- | --- | --- |
| Layouts.Main | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:5](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:5>) | [XMLModelProvider/Templex/Packages/Chess/Layouts/Main](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Layouts/Main>) | Alta registro |
| Common.Header | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:6](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:6>) | [XMLModelProvider/Templex/Packages/Chess/Common/Header](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Common/Header>) | Alta registro |
| Common.Footer | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:7](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:7>) | [XMLModelProvider/Templex/Packages/Chess/Common/Footer](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Common/Footer>) | Alta registro |
| Views.Test | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:8](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:8>) | [XMLModelProvider/Templex/Packages/Chess/Views/Test](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/Test>) | Alta registro |
| Views.Puzzles | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:9](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:9>) | [XMLModelProvider/Templex/Packages/Chess/Views/Puzzles](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/Puzzles>) | Alta registro |
| Common.PuzzleSidebar | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:10](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:10>) | [XMLModelProvider/Templex/Packages/Chess/Common/PuzzleSidebar](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Common/PuzzleSidebar>) | Alta registro |
| Views.Profile | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:11](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:11>) | [XMLModelProvider/Templex/Packages/Chess/Views/Profile](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/Profile>) | Alta registro |
| Views.Friends | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:12](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:12>) | [XMLModelProvider/Templex/Packages/Chess/Views/Friends](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/Friends>) | Alta registro |
| Views.GamesManagement | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:13](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:13>) | [XMLModelProvider/Templex/Packages/Chess/Views/GamesManagement](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/GamesManagement>) | Alta registro |
| Views.GameViewer | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:14](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:14>) | [XMLModelProvider/Templex/Packages/Chess/Views/GameViewer](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/GameViewer>) | Alta registro |
| Views.Training | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:15](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:15>) | [XMLModelProvider/Templex/Packages/Chess/Views/Training](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/Training>) | Alta registro |
| Common.StandardButton | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:16](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:16>) | [XMLModelProvider/Templex/Packages/Chess/Common/StandardButton](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Common/StandardButton>) | Alta registro |
| Common.ViewHeader | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:17](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:17>) | [XMLModelProvider/Templex/Packages/Chess/Common/ViewHeader](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Common/ViewHeader>) | Alta registro |
| Common.StandardHeader | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:18](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:18>) | [XMLModelProvider/Templex/Packages/Chess/Common/StandardHeader](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Common/StandardHeader>) | Alta registro |
| Common.DataTable | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:19](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:19>) | [XMLModelProvider/Templex/Packages/Chess/Common/DataTable](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Common/DataTable>) | Alta registro |
| Common.XTFilteredTable | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:20](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:20>) | [XMLModelProvider/Templex/Packages/Chess/Common/XTFilteredTable](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Common/XTFilteredTable>) | Alta registro |
| Views.TrainingTopics | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:21](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:21>) | [XMLModelProvider/Templex/Packages/Chess/Views/TrainingTopics](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/TrainingTopics>) | Alta registro |
| Views.LessonDetail | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:22](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:22>) | [XMLModelProvider/Templex/Packages/Chess/Views/LessonDetail](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/LessonDetail>) | Alta registro |
| Views.Lessons | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:23](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:23>) | [XMLModelProvider/Templex/Packages/Chess/Views/Lessons](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/Lessons>) | Alta registro |
| Views.Analysis | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:24](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:24>) | [XMLModelProvider/Templex/Packages/Chess/Views/Analysis](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/Analysis>) | Alta registro |
| Views.StudiesDashboard | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:25](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:25>) | [XMLModelProvider/Templex/Packages/Chess/Views/StudiesDashboard](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/StudiesDashboard>) | Alta registro |
| Views.StudyDetail | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:26](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:26>) | [XMLModelProvider/Templex/Packages/Chess/Views/StudyDetail](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/StudyDetail>) | Alta registro |
| Views.BoardStudentsExercise | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:27](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:27>) | [XMLModelProvider/Templex/Packages/Chess/Views/BoardStudentsExercise](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/BoardStudentsExercise>) | Alta registro |
| Views.BackOfficeRedirect | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:28](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:28>) | [XMLModelProvider/Templex/Packages/Chess/Views/BackOfficeRedirect](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/BackOfficeRedirect>) | Alta registro |
| Views.Chat | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:29](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:29>) | [XMLModelProvider/Templex/Packages/Chess/Views/Chat](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/Chat>) | Alta registro |

## Endpoints físicos distribuidos

| Ruta | Tipo | Declaración | Confianza |
| --- | --- | --- | --- |
| [Core/Login/TemplexLogin.ashx:1](<D:/EVOLVER/chess.desa.evolverapps.com/Core/Login/TemplexLogin.ashx:1>) | .ashx | Language="VB" Class="Evolver.Application.TemplexLogin" | Alta presencia; ejecución no probada |
| [Handlers/FUHandler.ashx:1](<D:/EVOLVER/chess.desa.evolverapps.com/Handlers/FUHandler.ashx:1>) | .ashx | Language="VB" CodeBehind="FUHandler.ashx.vb" Class="Evolver.Application.FUHandler" | Alta presencia; ejecución no probada |
| [Handlers/GetProfilePhoto.ashx:1](<D:/EVOLVER/chess.desa.evolverapps.com/Handlers/GetProfilePhoto.ashx:1>) | .ashx | Language="VB" Class="GetProfilePhoto" | Alta presencia; ejecución no probada |
| [Handlers/SaveProfilePhoto.ashx:1](<D:/EVOLVER/chess.desa.evolverapps.com/Handlers/SaveProfilePhoto.ashx:1>) | .ashx | Language="VB" Class="SaveProfilePhoto" | Alta presencia; ejecución no probada |
| [Handlers/ThemeBase.ashx:1](<D:/EVOLVER/chess.desa.evolverapps.com/Handlers/ThemeBase.ashx:1>) | .ashx | Language="VB" CodeBehind="ThemeBase.ashx.vb" Class="Evolver.Application.ThemeBase" | Alta presencia; ejecución no probada |
| [WS/CustomWS.asmx:1](<D:/EVOLVER/chess.desa.evolverapps.com/WS/CustomWS.asmx:1>) | .asmx | Language="vb" CodeBehind="CustomWS.asmx.vb" Class="Evolver.Application.CustomWS" | Alta presencia; ejecución no probada |
| [WS/MessageService.asmx:1](<D:/EVOLVER/chess.desa.evolverapps.com/WS/MessageService.asmx:1>) | .asmx | Language="vb" CodeBehind="MessageService.asmx.vb" Class="Evolver.Application.MessageService" | Alta presencia; ejecución no probada |
