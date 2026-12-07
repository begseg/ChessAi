# 10 · Incertidumbres detectadas

Fecha: **2026-10-31 (America/Lima)**. Fuente: `D:/EVOLVER/chess.desa.evolverapps.com`. Destino: `D:/EVOLVER/ChessAI`. Inspección estática del árbol de trabajo, incluidos cambios sin commit. Git: `XMLModelProvider`, rama `master`, HEAD `c2d5bae8146a9f50c85939d706c209e7983e35fd`.

Las rutas enlazadas son absolutas. **Alta** = declaración/presencia comprobada; **media** = relación inferida de referencias estáticas; **baja** = intención o consumo no verificable. Criticidad = estimación técnica por papel estructural, no impacto de negocio validado. No se analizaron reglas de negocio, no se ejecutaron aplicaciones/builds, no se consultaron bases ni servidores remotos y no se diseñó migración.

Este documento registra límites del inventario y evidencia contradictoria. No es backlog, diagnóstico funcional ni propuesta de arquitectura objetivo.

| Elemento | Motivo | Posibles interpretaciones | Evidencia | Confianza |
| --- | --- | --- | --- | --- |
| Fuentes completas de Evolver | Global.asax.vb y proyectos no presentes | Distribución compilada; fuentes en repositorio externo | [Global.asax:1](<D:/EVOLVER/chess.desa.evolverapps.com/Global.asax:1>) | Alta ausencia local; baja implementación interna |
| Runtime .NET efectivo | 4.5 en Web.config y 4.8 en subconfig; targets mixtos | Distintas capas/versiones de distribución | [Web.config:74](<D:/EVOLVER/chess.desa.evolverapps.com/Web.config:74>); [XMLModelProvider/Templates/PageTemplates/Web.config:12](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Web.config:12>) | Alta discrepancia |
| Versiones NuGet vs DLL | Manifiesto no es archivo lock ni verifica binario desplegado | Dependencias actualizadas manualmente o distribución distinta | [packages.config:27](<D:/EVOLVER/chess.desa.evolverapps.com/packages.config:27>); [bin/Newtonsoft.Json.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Newtonsoft.Json.dll>) | Media |
| Base de datos y SP reales | No se consultó base | Scripts versionados pueden diferir de lo desplegado | [XMLModelProvider/Version/SPs](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs>) | Alta límite |
| Build integral | Sin .sln/.csproj/.vbproj ni pipeline detectado | Build de Evolver externo; composición de archivos local | Catálogo 09 | Alta ausencia local |
| Manifiesto npm bajo Stockfish | Nombre chessboardjs y scripts cuya fuente no está distribuida | Vendor copiado, no proyecto reproducible de Stockfish | [Custom/Stockfish/package.json:3](<D:/EVOLVER/chess.desa.evolverapps.com/Custom/Stockfish/package.json:3>) | Alta |
| cs.config | No configSource directo en Web.config | Carga desde DLL/configuración distinta o archivo auxiliar | [cs.config](<D:/EVOLVER/chess.desa.evolverapps.com/cs.config>) | Media |
| Hosting efectivo | tasks 8085; .vs 8080/ruta distinta | Configuración histórica o perfiles independientes | [.vscode/tasks.json:5](<D:/EVOLVER/chess.desa.evolverapps.com/.vscode/tasks.json:5>); [.vs/chess.desa.evolverapps.com/config/applicationhost.config:156](<D:/EVOLVER/chess.desa.evolverapps.com/.vs/chess.desa.evolverapps.com/config/applicationhost.config:156>) | Alta discrepancia |
| Producción y desarrollo | Solo disco local auditado | Documentación de ambientes no equivale a homologación | 06_INVENTARIO_ENVIRONMENTS.md | Alta límite |
| Catálogo de módulos | Modules vacío; ModuleName en entidades | Agrupación del modelo, no proyectos | [Environments/Chess.xml:18](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess.xml:18>) | Alta |
| Referencias de entidad no resueltas | ACATurno y CUREspecialidad no encontrados | Modelo ausente, desactualizado o resuelto externamente | [Environments/Chess/Tables/ALUCurso.xml:109](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Tables/ALUCurso.xml:109>) | Alta referencia; baja resolución |
| IDs duplicados de workflows | Mismo Id en varios documentos Reusable | Copias/errores de identificación; precedencia desconocida | [Environments/Chess/Workflows/Reusable/ObtenerGanadoresTorneo.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Workflows/Reusable/ObtenerGanadoresTorneo.xml:2>) | Alta |
| Table dentro de Workflows | CHTMensaje.xml tiene raíz Table | Archivo fuera de ubicación habitual o copia | [Environments/Chess/Workflows/Reusable/CHTMensaje.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Workflows/Reusable/CHTMensaje.xml:2>) | Alta |
| Espejos de workflows | ObtenerDetallePartida difiere entre Environments y Version/Wfs | Versiones distintas; equivalencia no evaluada | [XMLModelProvider/Version/Wfs/ObtenerDetallePartida.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/Wfs/ObtenerDetallePartida.xml:2>) | Alta diferencia de archivo |
| Dependencias dinámicas | Rutas, globals, SQL/reflection y generación | El grafo estático no contiene todas las aristas de ejecución | [XMLModelProvider/Templex/Packages/Chess/Scripts/General.js:596](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Scripts/General.js:596>) | Alta límite |
| Ciclos JS | Referencias mutuas a globals con guardas/contexto | Acoplamiento, no necesariamente recursión o defecto | 04_DEPENDENCIAS_CICLICAS.md | Alta Api/Auth; media resto |
| Referencias no resueltas por extractor | Bases de URL distintas y comentarios/documentación de terceros | No todas son archivos faltantes | 03_MAPA_DEPENDENCIAS.md | Baja sobre fallo real |
| Servicios remotos declarados | No se probó disponibilidad/uso | Configurados, históricos o activos | [XMLModelProvider/EvolverConfig.xml:23](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:23>) | Alta declaración; baja uso |
| XMLModelProvider Templates/Synch | Pantalla de sistema menciona directorio no presente | Parte de distribución opcional o ubicación alternativa | [Config/Synch/EnvRepository.aspx:1333](<D:/EVOLVER/chess.desa.evolverapps.com/Config/Synch/EnvRepository.aspx:1333>) | Media |
| Documentación histórica | agent.md menciona otra ruta/HEAD | Documentación de otra instantánea | [XMLModelProvider/agent.md:3](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/agent.md:3>) | Alta |
| Copias y recursos versionados | Sufijos V8/V18/_V_ y backups | No asumir carga de cada archivo existente | Catálogo 09 | Alta presencia; baja uso |
| Cobertura semántica de librerías/aplicaciones | No se conoce universo fuera de distribución | Porcentajes globales N/D | 09_COBERTURA_INVENTARIO.md | Alta límite |

## Qué queda demostrado y qué no

La presencia y clasificación técnica de las 1202 carpetas y 7332 archivos está documentada. Las relaciones literales y metadatos tienen fuentes concretas en 03/07. No se afirma conocer el runtime cerrado de Evolver, los objetos efectivos de base de datos ni la infraestructura remota. No se deduce responsabilidad funcional de un nombre de tabla o carpeta.

## Incertidumbres adicionales de bibliotecas

| Elemento | Motivo / interpretación | Evidencia / confianza |
| --- | --- | --- |
| ChessBoard | El alias vendor Chessboard.js y window.ChessBoard de Templex pueden colisionar si se cargan juntos; coexistencia no demostrada | [Custom/Stockfish/js/chessboard-1.0.0.js:1812](<D:/EVOLVER/chess.desa.evolverapps.com/Custom/Stockfish/js/chessboard-1.0.0.js:1812>); [XMLModelProvider/Templex/Packages/Chess/Scripts/BoardComponent.js:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Scripts/BoardComponent.js:2>); media riesgo |
| Scripts/codeMirror/Common | Otra familia Api/Auth/Storage/RTCService/ChessEngine; no se detectó inclusión activa desde el portal | [Scripts/codeMirror/Common/Api.js:1](<D:/EVOLVER/chess.desa.evolverapps.com/Scripts/codeMirror/Common/Api.js:1>); alta presencia/baja uso |
| Stockfish 18 completo | Existe stockfish-18-single.js, no se encontró WASM homónimo; no demuestra fallo del perfil Lite | [XMLModelProvider/Templates/PageTemplates/Chess/Common/Stockfish/stockfish-18-single.js:8](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/Common/Stockfish/stockfish-18-single.js:8>); alta presencia |
| jQuery | packages.config declara 1.6.4 pero Scripts/jquery.js identifica 3.6.0; la biblioteca simbólica se resuelve en Evolver | [packages.config:7](<D:/EVOLVER/chess.desa.evolverapps.com/packages.config:7>); [Scripts/jquery.js:1](<D:/EVOLVER/chess.desa.evolverapps.com/Scripts/jquery.js:1>); alta diferencia |
