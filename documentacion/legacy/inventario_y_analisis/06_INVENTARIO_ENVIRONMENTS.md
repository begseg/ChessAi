# 06 · Inventario de environments y configuración

Fecha: **2026-10-31 (America/Lima)**. Fuente: `D:/EVOLVER/chess.desa.evolverapps.com`. Destino: `D:/EVOLVER/ChessAI`. Inspección estática del árbol de trabajo, incluidos cambios sin commit. Git: `XMLModelProvider`, rama `master`, HEAD `c2d5bae8146a9f50c85939d706c209e7983e35fd`.

Las rutas enlazadas son absolutas. **Alta** = declaración/presencia comprobada; **media** = relación inferida de referencias estáticas; **baja** = intención o consumo no verificable. Criticidad = estimación técnica por papel estructural, no impacto de negocio validado. No se analizaron reglas de negocio, no se ejecutaron aplicaciones/builds, no se consultaron bases ni servidores remotos y no se diseñó migración.

## Entornos lógicos vs despliegues

El catálogo registra **un entorno de aplicación, Chess** ([XMLModelProvider/Environments.xml:3](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Environments.xml:3>)), consumido por Core/EnvSel/EnvSel.aspx:108. Generic es una plantilla de entorno y __MODEL__ un metamodelo, no dos despliegues adicionales. El nombre del directorio local incluye desa, pero no demuestra conexión/igualdad con desarrollo ni producción. No se consultaron servidores remotos.

| Archivo | Papel / consumidor | Evidencia | Confianza |
| --- | --- | --- | --- |
| Web.config | Host ASP.NET: appSettings, compilación, sesión, conexiones | [Web.config:51](<D:/EVOLVER/chess.desa.evolverapps.com/Web.config:51>) | Alta |
| XMLModelProvider/EvolverConfig.xml | Configuración del runtime, temas, rutas y mensajería | [XMLModelProvider/EvolverConfig.xml:7](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:7>) | Alta declaración |
| XMLModelProvider/Environments.xml | Catálogo leído por selector de entornos | [Core/EnvSel/EnvSel.aspx:108](<D:/EVOLVER/chess.desa.evolverapps.com/Core/EnvSel/EnvSel.aspx:108>) | Alta |
| Environments/Chess.xml | Descriptor de modelo de entorno Chess | [Environments/Chess.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess.xml:2>) | Alta |
| cs.config | Declaraciones de conexión; consumo adicional no demostrado | No configSource en Web.config principal; archivo presente | Media |
| Web.cs.dev.Debug.config / Release.config | Transformaciones; aplicación no demostrada | [Web.cs.dev.Release.config:18](<D:/EVOLVER/chess.desa.evolverapps.com/Web.cs.dev.Release.config:18>) | Alta presencia/media uso |
| .vscode/tasks.json / .vs/.../applicationhost.config | Hosting local con valores divergentes | 05_MAPA_DESPLIEGUE.md | Alta |
| PythonChessAnalysisTest/run.ps1 | Parámetro Port; app.py consume STOCKFISH_PATH | [XMLModelProvider/PythonChessAnalysisTest/app.py:19](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/PythonChessAnalysisTest/app.py:19>) | Alta |

## Variables/parámetros identificados, sin valores

Se listan los nombres, no contraseñas, tokens, client secrets, correos, cadenas de conexión ni valores privados. El consumidor por archivo es el indicado en la tabla anterior; el consumo de cada parámetro dentro de DLL no se inspeccionó.

| Archivo / línea | Nombre | Consumidor / confianza |
| --- | --- | --- |
| [Web.config:27](<D:/EVOLVER/chess.desa.evolverapps.com/Web.config:27>) | ChartImageHandler | Host/configuración; alta declaración/media uso individual |
| [Web.config:28](<D:/EVOLVER/chess.desa.evolverapps.com/Web.config:28>) | AjaxFileUploadHandler | Host/configuración; alta declaración/media uso individual |
| [Web.config:51](<D:/EVOLVER/chess.desa.evolverapps.com/Web.config:51>) | owin:appStartup | Host/configuración; alta declaración/media uso individual |
| [Web.config:52](<D:/EVOLVER/chess.desa.evolverapps.com/Web.config:52>) | IdApp | Host/configuración; alta declaración/media uso individual |
| [Web.config:53](<D:/EVOLVER/chess.desa.evolverapps.com/Web.config:53>) | TipoApp | Host/configuración; alta declaración/media uso individual |
| [Web.config:54](<D:/EVOLVER/chess.desa.evolverapps.com/Web.config:54>) | LoginPath | Host/configuración; alta declaración/media uso individual |
| [Web.config:55](<D:/EVOLVER/chess.desa.evolverapps.com/Web.config:55>) | DomainSecure | Host/configuración; alta declaración/media uso individual |
| [Web.config:56](<D:/EVOLVER/chess.desa.evolverapps.com/Web.config:56>) | owin:AutomaticAppStartup | Host/configuración; alta declaración/media uso individual |
| [Web.config:57](<D:/EVOLVER/chess.desa.evolverapps.com/Web.config:57>) | evolver:EnvironmentId | Host/configuración; alta declaración/media uso individual |
| [Web.config:58](<D:/EVOLVER/chess.desa.evolverapps.com/Web.config:58>) | evolver:EnvironmentId | Host/configuración; alta declaración/media uso individual |
| [Web.config:59](<D:/EVOLVER/chess.desa.evolverapps.com/Web.config:59>) | ChartImageHandler | Host/configuración; alta declaración/media uso individual |
| [Web.config:67](<D:/EVOLVER/chess.desa.evolverapps.com/Web.config:67>) | HttpGet | Host/configuración; alta declaración/media uso individual |
| [Web.config:68](<D:/EVOLVER/chess.desa.evolverapps.com/Web.config:68>) | HttpPost | Host/configuración; alta declaración/media uso individual |
| [Web.config:101](<D:/EVOLVER/chess.desa.evolverapps.com/Web.config:101>) | Evolver.Core.My.MySettings.CnString | Host/configuración; alta declaración/media uso individual |
| [Web.config:102](<D:/EVOLVER/chess.desa.evolverapps.com/Web.config:102>) | Evolver.Tasks.My.MySettings.CnString | Host/configuración; alta declaración/media uso individual |
| [Web.config:106](<D:/EVOLVER/chess.desa.evolverapps.com/Web.config:106>) | TasksReloadInterval | Host/configuración; alta declaración/media uso individual |
| [Web.config:109](<D:/EVOLVER/chess.desa.evolverapps.com/Web.config:109>) | TasksInterval | Host/configuración; alta declaración/media uso individual |
| [Web.config:114](<D:/EVOLVER/chess.desa.evolverapps.com/Web.config:114>) | LogFile | Host/configuración; alta declaración/media uso individual |
| [Web.config:119](<D:/EVOLVER/chess.desa.evolverapps.com/Web.config:119>) | LibreOfficeEXE | Host/configuración; alta declaración/media uso individual |
| [Web.config:124](<D:/EVOLVER/chess.desa.evolverapps.com/Web.config:124>) | TestSetting | Host/configuración; alta declaración/media uso individual |
| [Web.config:129](<D:/EVOLVER/chess.desa.evolverapps.com/Web.config:129>) | nsUrl | Host/configuración; alta declaración/media uso individual |
| [Web.config:132](<D:/EVOLVER/chess.desa.evolverapps.com/Web.config:132>) | nsAccount | Host/configuración; alta declaración/media uso individual |
| [Web.config:135](<D:/EVOLVER/chess.desa.evolverapps.com/Web.config:135>) | nsConsumerKey | Host/configuración; alta declaración/media uso individual |
| [Web.config:138](<D:/EVOLVER/chess.desa.evolverapps.com/Web.config:138>) | nsConsumerSecret | Host/configuración; alta declaración/media uso individual |
| [Web.config:141](<D:/EVOLVER/chess.desa.evolverapps.com/Web.config:141>) | nsTokenId | Host/configuración; alta declaración/media uso individual |
| [Web.config:144](<D:/EVOLVER/chess.desa.evolverapps.com/Web.config:144>) | nsTokenSecret | Host/configuración; alta declaración/media uso individual |
| [cs.config:2](<D:/EVOLVER/chess.desa.evolverapps.com/cs.config:2>) | Evolver.Core.My.MySettings.CnString | Host/configuración; alta declaración/media uso individual |
| [cs.config:3](<D:/EVOLVER/chess.desa.evolverapps.com/cs.config:3>) | Evolver.Tasks.My.MySettings.CnString | Host/configuración; alta declaración/media uso individual |
| [cs.config:4](<D:/EVOLVER/chess.desa.evolverapps.com/cs.config:4>) | prjTXP3MT.My.MySettings.BDTXP2ConnectionString | Host/configuración; alta declaración/media uso individual |
| [cs.config:5](<D:/EVOLVER/chess.desa.evolverapps.com/cs.config:5>) | Evolver.Application.My.MySettings.CnString | Host/configuración; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:26](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:26>) | DefaultCredentials | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:27](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:27>) | EnableSSL | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:28](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:28>) | FromAddress | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:29](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:29>) | FromAlias | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:30](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:30>) | Host | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:31](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:31>) | Password | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:32](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:32>) | Port | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:33](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:33>) | UserName | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:38](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:38>) | defaultcredentials | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:39](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:39>) | enablessl | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:40](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:40>) | fromaddress | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:41](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:41>) | fromalias | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:42](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:42>) | host | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:43](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:43>) | password | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:44](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:44>) | port | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:45](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:45>) | username | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:50](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:50>) | fromaddress | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:51](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:51>) | fromalias | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:52](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:52>) | host | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:53](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:53>) | defaultcredentials | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:54](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:54>) | port | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:55](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:55>) | enablessl | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:56](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:56>) | username | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:57](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:57>) | password | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:62](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:62>) | defaultcredentials | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:63](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:63>) | enablessl | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:64](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:64>) | fromaddress | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:65](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:65>) | fromalias | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:66](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:66>) | host | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:67](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:67>) | password | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:68](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:68>) | port | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:69](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:69>) | username | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:77](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:77>) | key | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:82](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:82>) | sessionmode | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:83](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:83>) | regkey | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:84](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:84>) | nombreempresa | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:85](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:85>) | urllogo | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:86](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:86>) | globaltheme | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:87](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:87>) | forceenvlist | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:88](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:88>) | sessiontimeout | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:89](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:89>) | localversion | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:90](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:90>) | sec.pwd.minlen | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:91](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:91>) | sec.pwd.specchars | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:92](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:92>) | sec.pwd.numbers | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:93](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:93>) | sec.pwd.caps | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:94](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:94>) | sec.pwd.expiracytime | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:95](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:95>) | bundling | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:96](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:96>) | globalscheme | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:97](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:97>) | rooturl | Runtime Evolver; alta declaración/media uso individual |
| [XMLModelProvider/EvolverConfig.xml:98](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:98>) | ErrorLogoutUrl | Runtime Evolver; alta declaración/media uso individual |
| [Environments/Chess.xml:20](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess.xml:20>) | SaveOptions | Host/configuración; alta declaración/media uso individual |
| [Environments/Chess.xml:21](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess.xml:21>) | ActionPosition | Host/configuración; alta declaración/media uso individual |
| [Environments/Chess.xml:22](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess.xml:22>) | MaxVisibleActions | Host/configuración; alta declaración/media uso individual |
| [Environments/Chess.xml:23](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess.xml:23>) | DefaultPage | Host/configuración; alta declaración/media uso individual |
| [Environments/Chess.xml:24](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess.xml:24>) | menustyle | Host/configuración; alta declaración/media uso individual |
| [Environments/Chess.xml:25](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess.xml:25>) | ignorepermissions | Host/configuración; alta declaración/media uso individual |
| [Web.cs.dev.Debug.config:12](<D:/EVOLVER/chess.desa.evolverapps.com/Web.cs.dev.Debug.config:12>) | MyDB | Host/configuración; alta declaración/media uso individual |
| [Web.cs.dev.Release.config:12](<D:/EVOLVER/chess.desa.evolverapps.com/Web.cs.dev.Release.config:12>) | MyDB | Host/configuración; alta declaración/media uso individual |

## Variables del sistema operativo detectadas

| Variable | Fuente / consumidor | Confianza |
| --- | --- | --- |
| STOCKFISH_PATH | [XMLModelProvider/PythonChessAnalysisTest/app.py:19](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/PythonChessAnalysisTest/app.py:19>) | Alta referencia literal |

## Estados y recursos asociados al entorno

| Directorio | Archivos | Papel / evidencia |
| --- | --- | --- |
| [Environments/Chess/Custom](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Custom>) | 453 | Modelo o estado local; no se copió contenido de registros |
| [Environments/Chess/Menu](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Menu>) | 1 | Modelo o estado local; no se copió contenido de registros |
| [Environments/Chess/Preferences](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Preferences>) | 0 | Modelo o estado local; no se copió contenido de registros |
| [Environments/Chess/Resources](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Resources>) | 7 | Modelo o estado local; no se copió contenido de registros |
| [Environments/Chess/Statistics](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Statistics>) | 2 | Modelo o estado local; no se copió contenido de registros |
| [Environments/Chess/Tables](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Tables>) | 81 | Modelo o estado local; no se copió contenido de registros |
| [Environments/Chess/Workflows](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Workflows>) | 146 | Modelo o estado local; no se copió contenido de registros |

No se encontró un esquema de variables .env con workspace frontend. La configuración efectiva puede combinar Web.config, EvolverConfig, metadatos de entorno y base de datos; se documenta la presencia, no se inventa precedencia de carga.

## Configuración de integración declarada en JavaScript

Estos son parámetros de aplicación, no variables del sistema operativo. Solo se documentan nombres y ubicaciones, sin sus valores.

| Parámetro | Fuente | Consumidor / confianza |
| --- | --- | --- |
| client_id | [XMLModelProvider/Templates/PageTemplates/Chess/ChessStyles/ChessGlobal.js:619](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/ChessStyles/ChessGlobal.js:619>) | Inicialización Google; alta declaración, credencial activa no auditada |
