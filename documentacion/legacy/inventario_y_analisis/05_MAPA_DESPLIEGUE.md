# 05 · Build y mapa de despliegue

Fecha: **2026-10-31 (America/Lima)**. Fuente: `D:/EVOLVER/chess.desa.evolverapps.com`. Destino: `D:/EVOLVER/ChessAI`. Inspección estática del árbol de trabajo, incluidos cambios sin commit. Git: `XMLModelProvider`, rama `master`, HEAD `c2d5bae8146a9f50c85939d706c209e7983e35fd`.

Las rutas enlazadas son absolutas. **Alta** = declaración/presencia comprobada; **media** = relación inferida de referencias estáticas; **baja** = intención o consumo no verificable. Criticidad = estimación técnica por papel estructural, no impacto de negocio validado. No se analizaron reglas de negocio, no se ejecutaron aplicaciones/builds, no se consultaron bases ni servidores remotos y no se diseñó migración.

## Build principal

Esta raíz tiene la forma de una distribución web de Evolver: Global.asax hereda de Evolver.Application.Global_asax y bin contiene los ensamblados. No se encontró solución .sln, proyecto .csproj/.vbproj ni fuente Global.asax.vb en el recorrido. **No se puede reconstruir el binario completo de Evolver con lo encontrado**. Evidencia: [Global.asax:1](<D:/EVOLVER/chess.desa.evolverapps.com/Global.asax:1>), inventario 09 y [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>). Confianza alta en presencia/ausencia local, desconocida en repositorios externos.

## Sub-builds y comandos declarados (no ejecutados)

| Área | Comando / mecanismo | Artefacto | Evidencia / confianza |
| --- | --- | --- | --- |
| Host local | iisexpress.exe /path:<raíz> /port:8085 /clr:v4.0 /systray:true | Proceso de hosting, no compilación del producto | [.vscode/tasks.json:5](<D:/EVOLVER/chess.desa.evolverapps.com/.vscode/tasks.json:5>); alta |
| Templex | CompileTrigger="Autodetect" | DLL/PDB bajo Templex/Assemblies | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:2>); alta declaración/media mecanismo interno |
| LESS → CSS | compilerconfig.json declara 20 pares entrada/salida; no comando CLI principal | CSS bajo PageTemplates | [XMLModelProvider/Templates/PageTemplates/compilerconfig.json:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/compilerconfig.json:1>); alta |
| Biblioteca ChessboardJS | npm run build → standard lib/chessboard.js && node scripts/build.js | dist según package.json; fuentes referidas no presentes en esa carpeta | [Custom/Stockfish/package.json:24](<D:/EVOLVER/chess.desa.evolverapps.com/Custom/Stockfish/package.json:24>); alta declaración, no reproducibilidad comprobada |
| Laboratorio Python | setup.ps1; run.ps1 [-Port 8765] | .runtime/venv y motor Stockfish; proceso HTTP | [XMLModelProvider/PythonChessAnalysisTest/setup.ps1:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/PythonChessAnalysisTest/setup.ps1:1>); [XMLModelProvider/PythonChessAnalysisTest/run.ps1:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/PythonChessAnalysisTest/run.ps1:1>); alta |
| Pruebas | Scripts Node .cjs/.js y PowerShell en tests | Evidencia de prueba; no artefacto de publicación integral | [XMLModelProvider/tests](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/tests>); alta presencia |

## Dependencias de compilación

- Runtime ASP.NET y ensamblados Evolver para interpretar/compilar plantillas; código del compilador no inspeccionado.
- Web.config declara targetFramework 4.5 ([Web.config:74](<D:/EVOLVER/chess.desa.evolverapps.com/Web.config:74>)), PageTemplates/Web.config 4.8 ([XMLModelProvider/Templates/PageTemplates/Web.config:12](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Web.config:12>)); packages.config mezcla net45/net461/net48. Versión efectiva de runtime pendiente.
- El manifiesto ChessboardJS declara herramientas npm; no hay lockfile de raíz ni garantía de que scripts/lib estén disponibles.
- El laboratorio requiere Python 3, python-chess, descarga de Stockfish y Windows para el artefacto ZIP configurado. No se instalaron.

## Pipelines y destinos

| Tecnología | Resultado en esta raíz | Evidencia / confianza |
| --- | --- | --- |
| IIS / IIS Express | Configuración explícita local; no verificación de servidor productivo | [.vscode/tasks.json:5](<D:/EVOLVER/chess.desa.evolverapps.com/.vscode/tasks.json:5>); [Web.config:1](<D:/EVOLVER/chess.desa.evolverapps.com/Web.config:1>); alta |
| Azure | Git usa Azure Repos según configuración; eso no demuestra hosting Azure | Metadatos Git inspeccionados sin publicar URL/credenciales; media |
| Docker / Kubernetes | Sin Dockerfile, compose o manifiesto de despliegue identificado | Catálogo físico 09; alta ausencia local |
| AWS / GCP / Cloud Foundry | No se identificaron manifiestos específicos | Catálogo 09; no excluye servicios externos |
| GitHub Actions / GitLab CI / Azure Pipelines / Jenkins | Sin configuración de pipeline identificada | Catálogo 09; alta ausencia local |
| Publicación manual | Documentada; no ejecutada ni contrastada con servidor remoto | [XMLModelProvider/docs/agent-context/02-working-rules.md:7](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/02-working-rules.md:7>); alta documental |

## Mapa de despliegue observado/inferido

```mermaid
graph TD
  Git[Git XMLModelProvider] --> XMP[Metadatos y código ChessFace]
  Distribution[Distribución Evolver externa al repo] --> Host[IIS / IIS Express]
  XMP --> Host
  Config[Web.config / Environments / bin fuera de Git] --> Host
  Host --> Disk[Files / Logs / estado local]
  Host -. conexión configurada; servidor no auditado .-> DB[(Base de datos)]
  Host -. referencias cliente .-> Third[Servicios externos]
  PY[run.ps1] --> Lab[HTTP Python local puerto 8765]
```

La tarea VS Code apunta a 8085; la configuración de .vs apunta a 8080 y otra ruta física ([.vs/chess.desa.evolverapps.com/config/applicationhost.config:156](<D:/EVOLVER/chess.desa.evolverapps.com/.vs/chess.desa.evolverapps.com/config/applicationhost.config:156>)). Son configuraciones divergentes, no prueba de dos despliegues activos.

Copiar solo XMLModelProvider no incluye Main.js, los workflows externos, Web.config ni bin. No se propone ni ejecuta publicación en esta fase.
