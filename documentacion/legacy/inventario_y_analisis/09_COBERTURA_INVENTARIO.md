# 09 · Cobertura del inventario

Fecha: **2026-10-31 (America/Lima)**. Fuente: `D:/EVOLVER/chess.desa.evolverapps.com`. Destino: `D:/EVOLVER/ChessAI`. Inspección estática del árbol de trabajo, incluidos cambios sin commit. Git: `XMLModelProvider`, rama `master`, HEAD `c2d5bae8146a9f50c85939d706c209e7983e35fd`.

Las rutas enlazadas son absolutas. **Alta** = declaración/presencia comprobada; **media** = relación inferida de referencias estáticas; **baja** = intención o consumo no verificable. Criticidad = estimación técnica por papel estructural, no impacto de negocio validado. No se analizaron reglas de negocio, no se ejecutaron aplicaciones/builds, no se consultaron bases ni servidores remotos y no se diseñó migración.

## Cobertura medida

La cobertura física es completa respecto de la raíz inspeccionada, **no de los repositorios o servicios externos**. El catálogo siguiente contiene una fila por archivo y el informe 00 una por carpeta.

| Indicador | Numerador / denominador | Resultado | Límite |
| --- | --- | --- | --- |
| Carpetas inventariadas y clasificadas | 1202 / 1202 | 100% | Clasificación técnica heredada donde no hay evidencia individual |
| Archivos inventariados | 7332 / 7332 | 100% | Rutas y metadatos; no lectura de contenido binario/personal |
| Archivos con lectura textual | 1816 / 7332 | 24.77% | Subconjunto elegible; no confundir con cobertura física |
| Dependencias identificadas | Denominador real desconocido | N/D | Grafos estáticos 03; DLL/DB/dinámicas no resueltas |
| Aplicaciones identificadas | 2 documentadas / total real no demostrable | N/D global | 100% de los dos candidatos ejecutables confirmados fueron documentados |
| Librerías identificadas | Catálogos 02 / total transitivo desconocido | N/D global | 100% de paquetes declarados detectados listados; DLL no descompiladas |
| Errores de acceso | 0 | 0 observados | Instantánea local, no auditoría de permisos remotos |

## Metodología y exclusiones del contenido

No se omitió la enumeración de .git, .tools, Backups, backup, chessBk, Files o Logs. Se catalogan sus rutas, tamaños y clase. Se excluyeron del análisis de contenido para evitar confundir copias/datos/herramientas con código activo y no trasladar información privada. Solo se leen textos elegibles hasta 8 MB; binarios, archivos de datos y logs no aportan LOC. No hubo enlaces seguidos fuera de la raíz.

Las referencias en 03 se resolvieron por existencia de archivo o reglas explícitas de PageTemplate; los casos dinámicos se declaran inciertos. No se usa «100% de dependencias» sin denominador verificable.

## Catálogo exhaustivo de archivos

Cada fila corresponde a una ruta relativa a **D:/EVOLVER/chess.desa.evolverapps.com**. La columna Git indica presencia en el índice, no sincronización con remoto. «—» en líneas significa no leído como texto elegible. Tamaño = bytes en la instantánea. Confianza alta en existencia/metadatos.

| Ruta exacta relativa | Clase | Bytes | Líneas físicas | Git |
| --- | --- | --- | --- | --- |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/.nupkg.metadata` | Binario/herramienta/generado | 130 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/.signature.p7s` | Binario/herramienta/generado | 12926 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/ilspycmd.9.1.0.7988.nupkg` | Binario/herramienta/generado | 4183395 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/ilspycmd.9.1.0.7988.nupkg.sha512` | Binario/herramienta/generado | 88 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/ilspycmd.nupkg` | Binario/herramienta/generado | 4183395 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/ilspycmd.nuspec` | Binario/herramienta/generado | 870 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/ILSpyCmdNuGetPackageIcon.png` | Binario/herramienta/generado | 2454 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/README.md` | Binario/herramienta/generado | 12066 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/DotnetToolSettings.xml` | Binario/herramienta/generado | 192 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/ICSharpCode.Decompiler.dll` | Binario/herramienta/generado | 2558464 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/ICSharpCode.Decompiler.xml` | Binario/herramienta/generado | 962113 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/ICSharpCode.ILSpyX.dll` | Binario/herramienta/generado | 378368 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/ilspycmd.deps.json` | Binario/herramienta/generado | 40881 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/ilspycmd.dll` | Binario/herramienta/generado | 34816 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/ilspycmd.pdb` | Binario/herramienta/generado | 20704 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/ilspycmd.runtimeconfig.json` | Binario/herramienta/generado | 480 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/K4os.Compression.LZ4.dll` | Binario/herramienta/generado | 70656 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/McMaster.Extensions.CommandLineUtils.dll` | Binario/herramienta/generado | 152064 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/McMaster.Extensions.Hosting.CommandLine.dll` | Binario/herramienta/generado | 20992 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/Microsoft.Extensions.Configuration.Abstractions.dll` | Binario/herramienta/generado | 27936 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/Microsoft.Extensions.Configuration.Binder.dll` | Binario/herramienta/generado | 42784 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/Microsoft.Extensions.Configuration.CommandLine.dll` | Binario/herramienta/generado | 24736 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/Microsoft.Extensions.Configuration.dll` | Binario/herramienta/generado | 43800 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/Microsoft.Extensions.Configuration.EnvironmentVariables.dll` | Binario/herramienta/generado | 21280 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/Microsoft.Extensions.Configuration.FileExtensions.dll` | Binario/herramienta/generado | 27936 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/Microsoft.Extensions.Configuration.Json.dll` | Binario/herramienta/generado | 26920 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/Microsoft.Extensions.Configuration.UserSecrets.dll` | Binario/herramienta/generado | 25384 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/Microsoft.Extensions.DependencyInjection.Abstractions.dll` | Binario/herramienta/generado | 63768 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/Microsoft.Extensions.DependencyInjection.dll` | Binario/herramienta/generado | 92952 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/Microsoft.Extensions.Diagnostics.Abstractions.dll` | Binario/herramienta/generado | 30480 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/Microsoft.Extensions.Diagnostics.dll` | Binario/herramienta/generado | 35592 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/Microsoft.Extensions.FileProviders.Abstractions.dll` | Binario/herramienta/generado | 22176 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/Microsoft.Extensions.FileProviders.Physical.dll` | Binario/herramienta/generado | 44808 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/Microsoft.Extensions.FileSystemGlobbing.dll` | Binario/herramienta/generado | 45848 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/Microsoft.Extensions.Hosting.Abstractions.dll` | Binario/herramienta/generado | 51472 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/Microsoft.Extensions.Hosting.dll` | Binario/herramienta/generado | 72488 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/Microsoft.Extensions.Logging.Abstractions.dll` | Binario/herramienta/generado | 65320 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/Microsoft.Extensions.Logging.Configuration.dll` | Binario/herramienta/generado | 27912 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/Microsoft.Extensions.Logging.Console.dll` | Binario/herramienta/generado | 71464 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/Microsoft.Extensions.Logging.Debug.dll` | Binario/herramienta/generado | 20248 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/Microsoft.Extensions.Logging.dll` | Binario/herramienta/generado | 50976 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/Microsoft.Extensions.Logging.EventLog.dll` | Binario/herramienta/generado | 25760 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/Microsoft.Extensions.Logging.EventSource.dll` | Binario/herramienta/generado | 34568 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/Microsoft.Extensions.Options.ConfigurationExtensions.dll` | Binario/herramienta/generado | 22688 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/Microsoft.Extensions.Options.dll` | Binario/herramienta/generado | 64776 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/Microsoft.Extensions.Primitives.dll` | Binario/herramienta/generado | 43680 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/Mono.Cecil.dll` | Binario/herramienta/generado | 361472 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/Mono.Cecil.Mdb.dll` | Binario/herramienta/generado | 39936 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/Mono.Cecil.Pdb.dll` | Binario/herramienta/generado | 90112 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/Mono.Cecil.Rocks.dll` | Binario/herramienta/generado | 27136 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/Newtonsoft.Json.dll` | Binario/herramienta/generado | 712464 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/NuGet.Common.dll` | Binario/herramienta/generado | 109640 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/NuGet.Configuration.dll` | Binario/herramienta/generado | 175664 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/NuGet.Frameworks.dll` | Binario/herramienta/generado | 124448 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/NuGet.Packaging.dll` | Binario/herramienta/generado | 705568 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/NuGet.Protocol.dll` | Binario/herramienta/generado | 791096 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/NuGet.Versioning.dll` | Binario/herramienta/generado | 64568 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/runtimes/win/lib/net6.0/System.Security.Cryptography.Pkcs.dll` | Binario/herramienta/generado | 292480 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/runtimes/win/lib/net8.0/System.Diagnostics.EventLog.dll` | Binario/herramienta/generado | 172704 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/runtimes/win/lib/net8.0/System.Diagnostics.EventLog.Messages.dll` | Binario/herramienta/generado | 801080 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/runtimes/win/lib/netstandard2.0/System.Security.Cryptography.ProtectedData.dll` | Binario/herramienta/generado | 31688 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/System.Collections.Immutable.dll` | Binario/herramienta/generado | 251192 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/System.Composition.AttributedModel.dll` | Binario/herramienta/generado | 20232 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/System.Diagnostics.EventLog.dll` | Binario/herramienta/generado | 51992 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/System.Reflection.Metadata.dll` | Binario/herramienta/generado | 501032 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/System.Security.Cryptography.Pkcs.dll` | Binario/herramienta/generado | 250488 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/ilspycmd/9.1.0.7988/tools/net8.0/any/System.Security.Cryptography.ProtectedData.dll` | Binario/herramienta/generado | 24880 | — | No |
| `.tools/.store/ilspycmd/9.1.0.7988/project.assets.json` | Binario/herramienta/generado | 4506 | — | No |
| `.tools/add_chess_erd_image_to_docx.py` | Binario/herramienta/generado | 13643 | — | No |
| `.tools/add_chess_table_erd_diagrams_to_docx.py` | Binario/herramienta/generado | 26210 | — | No |
| `.tools/classroom_prod_review_20261013/Templates/PageTemplates/Chess/ChessBoard/Board.js` | Binario/herramienta/generado | 382664 | — | No |
| `.tools/classroom_prod_review_20261013/Templates/PageTemplates/Chess/Common/RTCService.js` | Binario/herramienta/generado | 13934 | — | No |
| `.tools/classroom_prod_review_20261013/Templates/PageTemplates/LMSCourse.xml` | Binario/herramienta/generado | 30031 | — | No |
| `.tools/classroom_prod_review_20261013/Templates/PageTemplates/LMSCourse/script.js` | Binario/herramienta/generado | 371024 | — | No |
| `.tools/compare_chess_sp_trigger_envs.ps1` | Binario/herramienta/generado | 15352 | — | No |
| `.tools/compare_folder_inventory.py` | Binario/herramienta/generado | 2826 | — | No |
| `.tools/compare_production_ftp.py` | Binario/herramienta/generado | 5116 | — | No |
| `.tools/format_chess_model_docx.py` | Binario/herramienta/generado | 12683 | — | No |
| `.tools/front_session_review_20261014/Evolver.Application.dll` | Binario/herramienta/generado | 1678336 | — | No |
| `.tools/front_session_review_20261014/Evolver.Tools.dll` | Binario/herramienta/generado | 205824 | — | No |
| `.tools/ftp_audit_20260820_143908/ACAAcademia.remote.xml` | Respaldo/diagnóstico histórico | 26576 | — | No |
| `.tools/ftp_audit_20260820_143908/ACACurso.remote.xml` | Respaldo/diagnóstico histórico | 10620 | — | No |
| `.tools/ftp_audit_20260820_143908/ACACursoOfertado.remote.xml` | Respaldo/diagnóstico histórico | 21488 | — | No |
| `.tools/ftp_audit_20260820_143908/ACACursoOfertadoView.remote.xml` | Respaldo/diagnóstico histórico | 15025 | — | No |
| `.tools/ftp_audit_20260820_143908/ACAInscripcion.remote.xml` | Respaldo/diagnóstico histórico | 15824 | — | No |
| `.tools/ftp_audit_20260820_143908/ChessGrupo.remote.xml` | Respaldo/diagnóstico histórico | 8484 | — | No |
| `.tools/ftp_audit_20260820_143908/cs.remote.config` | Respaldo/diagnóstico histórico | 797 | — | No |
| `.tools/ftp_audit_20260820_143908/CURCurso.remote.xml` | Respaldo/diagnóstico histórico | 8389 | — | No |
| `.tools/ftp_audit_20260820_143908/Errors_20260820.remote.txt` | Respaldo/diagnóstico histórico | 12334 | — | No |
| `.tools/ftp_audit_20260820_143908/Log2026_08_20.remote.log` | Respaldo/diagnóstico histórico | 6672 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/ACAAcademia.xml` | Respaldo/diagnóstico histórico | 26576 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/ACAAlumno.xml` | Respaldo/diagnóstico histórico | 16686 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/ACACurso.xml` | Respaldo/diagnóstico histórico | 10620 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/ACACursoOfertado.xml` | Respaldo/diagnóstico histórico | 21488 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/ACACursoOfertadoView.xml` | Respaldo/diagnóstico histórico | 15025 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/ACAInscripcion.xml` | Respaldo/diagnóstico histórico | 15824 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/ADMContacto.xml` | Respaldo/diagnóstico histórico | 7318 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/ALEAlerta.xml` | Respaldo/diagnóstico histórico | 4524 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/ALUActividad.xml` | Respaldo/diagnóstico histórico | 11702 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/ALUAlumno.xml` | Respaldo/diagnóstico histórico | 15531 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/Alualumnoview.xml` | Respaldo/diagnóstico histórico | 18292 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/ALUCurso.xml` | Respaldo/diagnóstico histórico | 18788 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/ALUHoja.xml` | Respaldo/diagnóstico histórico | 13105 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/Aluhojaview.xml` | Respaldo/diagnóstico histórico | 12770 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/ALURespuesta.xml` | Respaldo/diagnóstico histórico | 4393 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/Alurespuestaview.xml` | Respaldo/diagnóstico histórico | 7802 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/ALUSesion.xml` | Respaldo/diagnóstico histórico | 8686 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/ALUValidacion.xml` | Respaldo/diagnóstico histórico | 5375 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/BOTBot.xml` | Respaldo/diagnóstico histórico | 15426 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/BOTCategoria.xml` | Respaldo/diagnóstico histórico | 6612 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/BTLBatalla.xml` | Respaldo/diagnóstico histórico | 21537 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/BTLConfiguracion.xml` | Respaldo/diagnóstico histórico | 7576 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/CabTipo.xml` | Respaldo/diagnóstico histórico | 7561 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/CHTMensaje.xml` | Respaldo/diagnóstico histórico | 8511 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/CTACobranza.xml` | Respaldo/diagnóstico histórico | 12688 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/CURActividad.xml` | Respaldo/diagnóstico histórico | 14165 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/CURCategoria.xml` | Respaldo/diagnóstico histórico | 7310 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/CURCurso.xml` | Respaldo/diagnóstico histórico | 8389 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/CURCursoAbierto.xml` | Respaldo/diagnóstico histórico | 7688 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/CURHoja.xml` | Respaldo/diagnóstico histórico | 19077 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/CURIdioma.xml` | Respaldo/diagnóstico histórico | 5086 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/CURMensaje.xml` | Respaldo/diagnóstico histórico | 5645 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/CURModulo.xml` | Respaldo/diagnóstico histórico | 10061 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/CUROpcion.xml` | Respaldo/diagnóstico histórico | 6683 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/CURParticipante.xml` | Respaldo/diagnóstico histórico | 6924 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/CURSesion.xml` | Respaldo/diagnóstico histórico | 14724 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/CURTipoActividad.xml` | Respaldo/diagnóstico histórico | 5532 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/DetTipo.xml` | Respaldo/diagnóstico histórico | 8819 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/Dual.xml` | Respaldo/diagnóstico histórico | 2081 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/EJEEjercicio.xml` | Respaldo/diagnóstico histórico | 16282 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/EJETema.xml` | Respaldo/diagnóstico histórico | 8711 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/ESTCapitulo.xml` | Respaldo/diagnóstico histórico | 6810 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/ESTEstudio.xml` | Respaldo/diagnóstico histórico | 6500 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/EVOError.xml` | Respaldo/diagnóstico histórico | 12095 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/FENPosicion.xml` | Respaldo/diagnóstico histórico | 5687 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/FORMensaje.xml` | Respaldo/diagnóstico histórico | 8791 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/GENAnuncio.xml` | Respaldo/diagnóstico histórico | 9163 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/GENPieza.xml` | Respaldo/diagnóstico histórico | 5253 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/GENTransmision.xml` | Respaldo/diagnóstico histórico | 6833 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/JUGTipoPartida.xml` | Respaldo/diagnóstico histórico | 9497 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/LECCategoria.xml` | Respaldo/diagnóstico histórico | 10019 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/LECLeccion.xml` | Respaldo/diagnóstico histórico | 12774 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/Pais.xml` | Respaldo/diagnóstico histórico | 6428 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/PARDesafio.xml` | Respaldo/diagnóstico histórico | 7325 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/PARJugador.xml` | Respaldo/diagnóstico histórico | 10744 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/PARModalidad.xml` | Respaldo/diagnóstico histórico | 8150 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/PARMovimiento.xml` | Respaldo/diagnóstico histórico | 6795 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/PARParametro.xml` | Respaldo/diagnóstico histórico | 7045 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/PARPartida.xml` | Respaldo/diagnóstico histórico | 20884 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/PARRitmo.xml` | Respaldo/diagnóstico histórico | 6331 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/PARTipo.xml` | Respaldo/diagnóstico histórico | 5139 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/PARVariante.xml` | Respaldo/diagnóstico histórico | 6133 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/TABBorde.xml` | Respaldo/diagnóstico histórico | 7441 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/TABColeccion.xml` | Respaldo/diagnóstico histórico | 9930 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/TABPieza.xml` | Respaldo/diagnóstico histórico | 5172 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/TABTablero.xml` | Respaldo/diagnóstico histórico | 9138 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/TABVariante.xml` | Respaldo/diagnóstico histórico | 8011 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/TORJugador.xml` | Respaldo/diagnóstico histórico | 16134 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/TORTorneo.xml` | Respaldo/diagnóstico histórico | 45269 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/TRBTrabajador.xml` | Respaldo/diagnóstico histórico | 16728 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/USUAmigo.xml` | Respaldo/diagnóstico histórico | 3392 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/USUEjercicio.xml` | Respaldo/diagnóstico histórico | 6234 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/USULeccion.xml` | Respaldo/diagnóstico histórico | 4879 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/USUUsuario.xml` | Respaldo/diagnóstico histórico | 41745 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/XTAccesos.xml` | Respaldo/diagnóstico histórico | 4380 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/XTPermisos.xml` | Respaldo/diagnóstico histórico | 9720 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/XTRoles.xml` | Respaldo/diagnóstico histórico | 6446 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/XTUsuarioRol.xml` | Respaldo/diagnóstico histórico | 3986 | — | No |
| `.tools/ftp_audit_20260820_143908/tables/XTUsuarios.xml` | Respaldo/diagnóstico histórico | 13904 | — | No |
| `.tools/ftp_audit_20260820_143908/Web.remote.config` | Respaldo/diagnóstico histórico | 13703 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ActualizarConfBatalla.xml` | Respaldo/diagnóstico histórico | 1309 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ActualizarContacto.xml` | Respaldo/diagnóstico histórico | 1366 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ActualizarEstadosTorneos.xml` | Respaldo/diagnóstico histórico | 3365 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ActualizarFiltroDificultad.xml` | Respaldo/diagnóstico histórico | 965 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ActualizarJugador.xml` | Respaldo/diagnóstico histórico | 1053 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/actualizarPago.xml` | Respaldo/diagnóstico histórico | 3452 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ActualizarPartida.xml` | Respaldo/diagnóstico histórico | 5133 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ActualizarPerfil.xml` | Respaldo/diagnóstico histórico | 1120 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ActualizarPuestosFinalesTorneo.xml` | Respaldo/diagnóstico histórico | 931 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ActualizarPuestosTorneo.xml` | Respaldo/diagnóstico histórico | 638 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ActualizarRatingTipoPartida.xml` | Respaldo/diagnóstico histórico | 1375 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ActualizarSnapshotPartida.xml` | Respaldo/diagnóstico histórico | 3154 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ActualizarTorJugadorLobby.xml` | Respaldo/diagnóstico histórico | 1070 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ActualizarTorJugadorPuntaje.xml` | Respaldo/diagnóstico histórico | 2003 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ActualizarTorJugadorPuntajebk.xml` | Respaldo/diagnóstico histórico | 1410 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ActualizarUsuarioBot.xml` | Respaldo/diagnóstico histórico | 919 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ActualizarUsuarioDesviacion.xml` | Respaldo/diagnóstico histórico | 970 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ActualizarUsuarioElo.xml` | Respaldo/diagnóstico histórico | 935 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/AgregarAmigo.xml` | Respaldo/diagnóstico histórico | 2812 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/AprobarCobranza.xml` | Respaldo/diagnóstico histórico | 2865 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/AvanzarSiguienteEjercicio.xml` | Respaldo/diagnóstico histórico | 3293 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/BuscarPartidas.xml` | Respaldo/diagnóstico histórico | 1785 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/BuscarRivalAleatorio.xml` | Respaldo/diagnóstico histórico | 1365 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/BuscarUsuarios.xml` | Respaldo/diagnóstico histórico | 1260 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/CancelarDesafio.xml` | Respaldo/diagnóstico histórico | 890 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/CancelarMisDesafios.xml` | Respaldo/diagnóstico histórico | 917 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/CancelarSuscripcion.xml` | Respaldo/diagnóstico histórico | 4451 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/CargarAcademias.xml` | Respaldo/diagnóstico histórico | 1142 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/CargarMisAcademia.xml` | Respaldo/diagnóstico histórico | 963 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/CHTMensaje.xml` | Respaldo/diagnóstico histórico | 7675 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ConsultarInscripcionGrupo.xml` | Respaldo/diagnóstico histórico | 2860 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ConsultarSuscripcion.xml` | Respaldo/diagnóstico histórico | 6309 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ContarTotalEjercicios.xml` | Respaldo/diagnóstico histórico | 1370 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/CrearBatalla.xml` | Respaldo/diagnóstico histórico | 1852 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/CrearCobranza.xml` | Respaldo/diagnóstico histórico | 1693 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/CrearDesafio.xml` | Respaldo/diagnóstico histórico | 1211 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/CrearPartidaTorneo.xml` | Respaldo/diagnóstico histórico | 1236 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/EliminarAmigo.xml` | Respaldo/diagnóstico histórico | 1064 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/EliminarData.xml` | Respaldo/diagnóstico histórico | 988 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/EliminarDataTransaccional.xml` | Respaldo/diagnóstico histórico | 1224 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/EliminarEjercicio.xml` | Respaldo/diagnóstico histórico | 2118 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/Elo.xml` | Respaldo/diagnóstico histórico | 885 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/EloTipoPartida.xml` | Respaldo/diagnóstico histórico | 1339 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/EmparejarTorneoSuizo.xml` | Respaldo/diagnóstico histórico | 687 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/EnviarMensaje.xml` | Respaldo/diagnóstico histórico | 1268 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ESTCapitulo_ActualizarContenido.xml` | Respaldo/diagnóstico histórico | 1001 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ESTCapitulo_ActualizarNombre.xml` | Respaldo/diagnóstico histórico | 828 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ESTCapitulo_Guardar.xml` | Respaldo/diagnóstico histórico | 1305 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ESTCapitulo_Obtener.xml` | Respaldo/diagnóstico histórico | 1057 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ESTEstudio_Guardar.xml` | Respaldo/diagnóstico histórico | 1305 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ESTEstudio_Obtener.xml` | Respaldo/diagnóstico histórico | 1205 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ESTEstudio_ObtenerPublicos.xml` | Respaldo/diagnóstico histórico | 1094 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/FinalizarBatalla.xml` | Respaldo/diagnóstico histórico | 6521 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/FinalizarPartida.xml` | Respaldo/diagnóstico histórico | 1867 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/FinalizarPartidaConElo.xml` | Respaldo/diagnóstico histórico | 2475 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/generarPago.xml` | Respaldo/diagnóstico histórico | 3441 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/generarPagobk.xml` | Respaldo/diagnóstico histórico | 2219 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/GenerarSuscripcion.xml` | Respaldo/diagnóstico histórico | 4722 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/guardarEjercicioClassroom.xml` | Respaldo/diagnóstico histórico | 3509 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/GuardarSuscripcionGenerada.xml` | Respaldo/diagnóstico histórico | 1080 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/InicializarSnapshotPartida.xml` | Respaldo/diagnóstico histórico | 1025 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/InitUsuarioPuzzle.xml` | Respaldo/diagnóstico histórico | 4728 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/InscribirGrupo.xml` | Respaldo/diagnóstico histórico | 3637 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/InsertarUsuario.xml` | Respaldo/diagnóstico histórico | 1400 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ListarDesafiosDisponibles.xml` | Respaldo/diagnóstico histórico | 1081 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ListarMisDesafios.xml` | Respaldo/diagnóstico histórico | 812 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/MarcarChatLeido.xml` | Respaldo/diagnóstico histórico | 990 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ObtenerAlumnosSesionClassroom.xml` | Respaldo/diagnóstico histórico | 1261 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ObtenerAmigos.xml` | Respaldo/diagnóstico histórico | 1105 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ObtenerCategorias.xml` | Respaldo/diagnóstico histórico | 940 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ObtenerConfiguracionBattleRushActiva.xml` | Respaldo/diagnóstico histórico | 923 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ObtenerConfiguracionMercadoPago.xml` | Respaldo/diagnóstico histórico | 997 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ObtenerContextoEloPartida.xml` | Respaldo/diagnóstico histórico | 915 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ObtenerConversaciones.xml` | Respaldo/diagnóstico histórico | 1221 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ObtenerDashboardPerfil.xml` | Respaldo/diagnóstico histórico | 5474 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ObtenerDetalleEjercicio.xml` | Respaldo/diagnóstico histórico | 1117 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ObtenerDetallePartida.xml` | Respaldo/diagnóstico histórico | 4779 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ObtenerDetalleTipo.xml` | Respaldo/diagnóstico histórico | 898 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ObtenerEjercicioActual.xml` | Respaldo/diagnóstico histórico | 5246 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ObtenerEjercicioClassroom.xml` | Respaldo/diagnóstico histórico | 972 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ObtenerEjerciciosBatalla.xml` | Respaldo/diagnóstico histórico | 1191 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ObtenerEjerciciosClassroomPorTema.xml` | Respaldo/diagnóstico histórico | 1540 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ObtenerEjerciciosPuzzleSesion.xml` | Respaldo/diagnóstico histórico | 2547 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ObtenerEstadisticasTorneo.xml` | Respaldo/diagnóstico histórico | 3089 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ObtenerGanadoresTorneo.xml` | Respaldo/diagnóstico histórico | 783 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/obtenerInfoCobranza.xml` | Respaldo/diagnóstico histórico | 929 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ObtenerLeccionDetalle.xml` | Respaldo/diagnóstico histórico | 1128 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ObtenerLecciones.xml` | Respaldo/diagnóstico histórico | 1141 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ObtenerMensajesChat.xml` | Respaldo/diagnóstico histórico | 1231 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ObtenerPaises.xml` | Respaldo/diagnóstico histórico | 807 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ObtenerPartidasEnVivoTorneo.xml` | Respaldo/diagnóstico histórico | 1014 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ObtenerRatingsJugadorTipoPartida.xml` | Respaldo/diagnóstico histórico | 855 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ObtenerRatingTipoPartida.xml` | Respaldo/diagnóstico histórico | 10564 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ObtenerRecordBattleRush.xml` | Respaldo/diagnóstico histórico | 2449 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ObtenerRecordRushBattleRetador.xml` | Respaldo/diagnóstico histórico | 1257 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ObtenerRecordRushBattleRival.xml` | Respaldo/diagnóstico histórico | 1243 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ObtenerRecordRushIndividual.xml` | Respaldo/diagnóstico histórico | 1239 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ObtenerTemas.xml` | Respaldo/diagnóstico histórico | 893 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ObtenerTemasConEjercicios.xml` | Respaldo/diagnóstico histórico | 1030 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ObtenerTopEloBlitz.xml` | Respaldo/diagnóstico histórico | 1007 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ObtenerTopVictorias.xml` | Respaldo/diagnóstico histórico | 931 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ObtenerUltimoColorPartidaRapida.xml` | Respaldo/diagnóstico histórico | 929 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ObtenerUrlCursoGrupo.xml` | Respaldo/diagnóstico histórico | 1306 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ObtenerUsuario.xml` | Respaldo/diagnóstico histórico | 1656 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ObtenerUsuarioChat.xml` | Respaldo/diagnóstico histórico | 1002 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ObtenerUsuariosBot.xml` | Respaldo/diagnóstico histórico | 819 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/PostProcesarPartidaTorneo.xml` | Respaldo/diagnóstico histórico | 702 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/RegistrarEjercicioUsuario.xml` | Respaldo/diagnóstico histórico | 2080 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/RegistrarMovimientoPartida.xml` | Respaldo/diagnóstico histórico | 1424 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/RegistrarRushIndividual.xml` | Respaldo/diagnóstico histórico | 1972 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/RegistrarUsuario.xml` | Respaldo/diagnóstico histórico | 7229 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/RegistrarUsuarioFB.xml` | Respaldo/diagnóstico histórico | 3774 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/SalirAcademia.xml` | Respaldo/diagnóstico histórico | 1415 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/SalirTorneoJugador.xml` | Respaldo/diagnóstico histórico | 946 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/TestDB.xml` | Respaldo/diagnóstico histórico | 821 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/TomarDesafio.xml` | Respaldo/diagnóstico histórico | 881 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/TomarDesafioAutomatico.xml` | Respaldo/diagnóstico histórico | 999 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/UnirAcademia.xml` | Respaldo/diagnóstico histórico | 1890 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/UnirseTorneoJugador.xml` | Respaldo/diagnóstico histórico | 952 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/ValidarDisponibilidadJugadorPartida.xml` | Respaldo/diagnóstico histórico | 1063 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/VerificarAmistad.xml` | Respaldo/diagnóstico histórico | 2285 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/VerificarMasEjercicios.xml` | Respaldo/diagnóstico histórico | 2390 | — | No |
| `.tools/ftp_audit_20260820_143908/workflows_reusable/WFJson1.xml` | Respaldo/diagnóstico histórico | 8484 | — | No |
| `.tools/ftp_audit_20260820_143908/xmlmodel_workflows_chess/ObtenerConfiguracionMercadoPago.xml` | Respaldo/diagnóstico histórico | 993 | — | No |
| `.tools/ftp_audit_20260820_143908/xmlmodel_workflows_chess/WFJson1.xml` | Respaldo/diagnóstico histórico | 8478 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/Environments/Chess/Tables/ACAAcademia.xml.diff` | Binario/herramienta/generado | 645 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/Environments/Chess/Tables/ACACursoOfertado.xml.diff` | Binario/herramienta/generado | 1800 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/Environments/Chess/Tables/CTACobranza.xml.diff` | Binario/herramienta/generado | 384 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/Environments/Chess/Tables/CURActividad.xml.diff` | Binario/herramienta/generado | 1656 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/Environments/Chess/Tables/CURCursoAbierto.xml.diff` | Binario/herramienta/generado | 839 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/Environments/Chess/Tables/CURIdioma.xml.diff` | Binario/herramienta/generado | 827 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/Environments/Chess/Tables/ESTCapitulo.xml.diff` | Binario/herramienta/generado | 381 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/Environments/Chess/Tables/ESTEstudio.xml.diff` | Binario/herramienta/generado | 358 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/Environments/Chess/Tables/ESTEstudioInvitado.xml.diff` | Binario/herramienta/generado | 5667 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/Environments/Chess/Tables/LECLeccion.xml.diff` | Binario/herramienta/generado | 991 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/Environments/Chess/Tables/Pais.xml.diff` | Binario/herramienta/generado | 1963 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/Environments/Chess/Tables/TORTorneo.xml.diff` | Binario/herramienta/generado | 358 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/Environments/Chess/Tables/USUUsuario.xml.diff` | Binario/herramienta/generado | 1457 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/Environments/Chess/Workflows/Reusable/ObtenerEjerciciosBatalla.xml.diff` | Binario/herramienta/generado | 3199 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/Environments/Chess/Workflows/Reusable/RegistrarEjercicioUsuario.xml.diff` | Binario/herramienta/generado | 2613 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/EvolverConfig.xml.diff` | Binario/herramienta/generado | 1316 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/DynamicReports/Basic.rdlc.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/DynamicReports/Default.rdlc.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/Environments/Generic/Generic.xml.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/Environments/Generic/Menu/MenuStruct.xml.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/Environments/Generic/Resources/DataExporter/Templates.xml.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/Environments/Generic/Resources/Messages/Messages.xml.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/Environments/Generic/Resources/Messages/Segments/Fin.txt.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/Environments/Generic/Resources/Messages/Segments/Inicio.txt.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/Environments/Generic/Resources/Messages/Segments/Styles.txt.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/Environments/Generic/Tables/CabTipo.xml.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/Environments/Generic/Tables/DetTipo.xml.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/Environments/Generic/Tables/EVOError.xml.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/Environments/Generic/Tables/XTAccesos.xml.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/Environments/Generic/Tables/XTPermisos.xml.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/Environments/Generic/Tables/XTRoles.xml.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/Environments/Generic/Tables/XTUsuarioRol.xml.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/Environments/Generic/Tables/XTUsuarios.xml.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/PageTemplates/Chess/ChessBattle/ChessBattle.js.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Board.css.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Board.js.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Board.less.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/BoardConfig.js.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Global.js.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Square.js.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/PageTemplates/Chess/ChessGrupo/ChessGrupo.css.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/PageTemplates/Chess/ChessGrupo/ChessGrupo.less.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/PageTemplates/Chess/ChessInfoTournament/ChessInfoTournament.css.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/PageTemplates/Chess/ChessInfoTournament/ChessInfoTournament.js.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/PageTemplates/Chess/ChessInicio/ChessInicio.css.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/PageTemplates/Chess/ChessInicio/ChessInicio.less.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/PageTemplates/Chess/ChessLogin/ChessLogin.js.diff` | Binario/herramienta/generado | 1195 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/PageTemplates/Chess/ChessMisAcademias/ChessMisAcademias.js.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/PageTemplates/Chess/ChessPaymentApprov/ChessPaymentApprov.js.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/PageTemplates/Chess/ChessPayments/ChessPayments.css.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/PageTemplates/Chess/ChessPayments/ChessPayments.js.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/PageTemplates/Chess/ChessPaymentTest/ChessPaymentTest.js.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/PageTemplates/Chess/ChessStyles/ChessGlobal.js.diff` | Binario/herramienta/generado | 17134 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/PageTemplates/Chess/Common/Api.js.diff` | Binario/herramienta/generado | 2924 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/PageTemplates/Chess/Common/Auth.js.diff` | Binario/herramienta/generado | 41401 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/PageTemplates/Chess/Common/ChessEngine.js.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/PageTemplates/Chess/Common/ChessOfferConditions.js.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/PageTemplates/Chess/Common/RTCService.js.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/PageTemplates/Chess/Common/Stockfish/stockfish-18-single.js.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/PageTemplates/ChessGrupo.xml.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/PageTemplates/ChessInicio.xml.diff` | Binario/herramienta/generado | 618 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/PageTemplates/ChessJugar.xml.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/PageTemplates/ChessLandingPlay.xml.diff` | Binario/herramienta/generado | 965 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/PageTemplates/ChessPayments.xml.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/PageTemplates/ChessPaymentTest.xml.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/PageTemplates/ChessSubscriptions.xml.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/PageTemplates/LMSCourse.xml.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/PageTemplates/LMSCourse/common.js.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/PageTemplates/LMSCourse/styles.css.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/PageTemplates/LMSCourse/styles.less.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/PageTemplates/svc/ServiceBase.js.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/PageTemplates/svc/services/PARDesafioService.js.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/PageTemplates/svc/services/TABBordeService.js.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/PageTemplates/svc/services/TABColeccionService.js.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templates/PageTemplates/svc/services/TABTableroService.js.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templex/Packages/Chess/Chess.xml.diff` | Binario/herramienta/generado | 5878 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templex/Packages/Chess/Scripts/BoardComponent.js.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templex/Packages/Chess/Views/BoardStudentsExercise/BoardStudentsExercise.Client.js.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templex/Packages/Chess/Views/BoardStudentsExercise/BoardStudentsExercise.Styles.css.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templex/Packages/Chess/Views/BoardStudentsExercise/BoardStudentsExercise.Template.html.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templex/Packages/Chess/Views/Friends/Friends.Client.js.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templex/Packages/Chess/Views/GameViewer/GameViewer.Client.js.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templex/Packages/Chess/Views/Profile/Profile.Client.js.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templex/Packages/Chess/Views/Profile/Profile.Template.html.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templex/Packages/Chess/Views/Puzzles/Puzzles.Client.js.diff` | Binario/herramienta/generado | 1222 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templex/Packages/Chess/Views/Puzzles/Puzzles.Template.html.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templex/Packages/Chess/Views/Training/Training.Client.js.diff` | Binario/herramienta/generado | 1150 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templex/Packages/Chess/Views/Training/Training.Styles.css.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templex/Packages/Chess/Views/Training/Training.Styles.less.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Templex/Packages/Chess/Views/TrainingTopics/TrainingTopics.Client.js.diff` | Binario/herramienta/generado | 1603 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Themes/flatbase/schemes/Default.xml.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Themes/flatbase/schemes/Hurpay2.xml.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Themes/flatbase/schemes/Scheme3.xml.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Themes/flatbase/Styles/BrowseStyles.css.diff` | Binario/herramienta/generado | 341 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Themes/flatbase/Styles/BrowseStyles.less.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Themes/flatbase/Styles/components.css.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Themes/flatbase/Styles/EditStyles.css.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Themes/flatbase/Styles/EditStyles.less.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Themes/flatbase/Styles/EnvSelStyles.css.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Themes/flatbase/Styles/LoginStyles.css.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Themes/flatbase/Styles/LoginStyles.less.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Themes/flatbase/Styles/MainStyles.css.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Themes/flatbase/Styles/MainStyles.less.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Themes/flatbase/Styles/Styles.css.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Themes/flatbase/Styles/Styles.less.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Themes/flatbase/Styles/variables.css.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Workflows/Chess/ObtenerConfiguracionMercadoPago.xml.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/diffs/XMLModelProvider/Workflows/Chess/WFJson1.xml.diff` | Binario/herramienta/generado | 0 | — | No |
| `.tools/ftp_compare_20261006_111501/inventory.json` | Binario/herramienta/generado | 289175 | — | No |
| `.tools/ftp_compare_20261006_111501/report.json` | Binario/herramienta/generado | 513605 | — | No |
| `.tools/ftp_compare_20261006_111501/resumen.txt` | Binario/herramienta/generado | 102309 | — | No |
| `.tools/ftp_compare_20261014_233525/carpetas.txt` | Binario/herramienta/generado | 3655989 | — | No |
| `.tools/ftp_compare_20261014_233525/content-check.json` | Binario/herramienta/generado | 255 | — | No |
| `.tools/ftp_compare_20261014_233525/folder-report.json` | Binario/herramienta/generado | 7551456 | — | No |
| `.tools/ftp_compare_20261014_233525/remote-inventory.json` | Binario/herramienta/generado | 5110493 | — | No |
| `.tools/generate_chess_xml_model_doc.ps1` | Binario/herramienta/generado | 31379 | — | No |
| `.tools/ilspycmd.exe` | Binario/herramienta/generado | 156672 | — | No |
| `.tools/publish_study_detail.py` | Binario/herramienta/generado | 3587 | — | No |
| `.tools/ThemeBase-test.css` | Binario/herramienta/generado | 18402 | — | No |
| `.tools/update_development_sps_from_production_snapshot.ps1` | Binario/herramienta/generado | 6534 | — | No |
| `.user.ini` | Distribución activa/configuración/documentación | 273 | — | No |
| `.vs/chess.desa.evolverapps.com/config/applicationhost.config` | Binario/herramienta/generado | 85548 | — | No |
| `.vs/chess.desa.evolverapps.com/CopilotIndices/17.14.1577.30250/CodeChunks.db` | Binario/herramienta/generado | 5095424 | — | No |
| `.vs/chess.desa.evolverapps.com/CopilotIndices/17.14.1577.30250/SemanticSymbols.db` | Binario/herramienta/generado | 1277952 | — | No |
| `.vs/chess.desa.evolverapps.com/FileContentIndex/1eee0554-90e3-4b71-b1cc-1f7b19edfd58.vsidx` | Binario/herramienta/generado | 2180106 | — | No |
| `.vs/chess.desa.evolverapps.com/FileContentIndex/28df5e86-eba6-4732-9f09-e3a270622a6f.vsidx` | Binario/herramienta/generado | 4900336 | — | No |
| `.vs/chess.desa.evolverapps.com/FileContentIndex/3a191502-7870-4d78-a01e-31392e2f977d.vsidx` | Binario/herramienta/generado | 3506389 | — | No |
| `.vs/chess.desa.evolverapps.com/FileContentIndex/a3615575-05d7-46bd-bb8d-596167656b86.vsidx` | Binario/herramienta/generado | 3996480 | — | No |
| `.vs/chess.desa.evolverapps.com/v17/.wsuo` | Binario/herramienta/generado | 25600 | — | No |
| `.vs/chess.desa.evolverapps.com/v17/DocumentLayout.backup.json` | Binario/herramienta/generado | 4295 | — | No |
| `.vs/chess.desa.evolverapps.com/v17/DocumentLayout.json` | Binario/herramienta/generado | 4259 | — | No |
| `.vs/chess.desa.evolverapps.com/v17/workspaceFileList.bin` | Binario/herramienta/generado | 738629 | — | No |
| `.vs/slnx.sqlite` | Binario/herramienta/generado | 892928 | — | No |
| `.vs/VSWorkspaceState.json` | Binario/herramienta/generado | 169 | — | No |
| `.vscode/tasks.json` | Distribución activa/configuración/documentación | 720 | 35 | No |
| `App_GlobalResources/MessageResource.resx` | Distribución activa/configuración/documentación | 7470 | 156 | No |
| `App_GlobalResources/WebResource.resx` | Distribución activa/configuración/documentación | 6092 | 129 | No |
| `App_Start/SwaggerConfig.cs` | Distribución activa/configuración/documentación | 17440 | 255 | No |
| `App_Themes/DefaultTheme/CheckBox.skin` | Distribución activa/configuración/documentación | 56 | 1 | No |
| `App_Themes/DefaultTheme/DropDownList.skin` | Distribución activa/configuración/documentación | 629 | 16 | No |
| `App_Themes/DefaultTheme/FileUpload.skin` | Distribución activa/configuración/documentación | 52 | 1 | No |
| `App_Themes/DefaultTheme/GridView.skin` | Distribución activa/configuración/documentación | 524 | 6 | No |
| `App_Themes/DefaultTheme/Label.skin` | Distribución activa/configuración/documentación | 58 | 1 | No |
| `App_Themes/DefaultTheme/RadioButton.skin` | Distribución activa/configuración/documentación | 61 | 1 | No |
| `App_Themes/DefaultTheme/Textbox.skin` | Distribución activa/configuración/documentación | 615 | 16 | No |
| `App_Themes/DefaultTheme/Validator.skin` | Distribución activa/configuración/documentación | 870 | 24 | No |
| `App_Themes/DefaultTheme/XTNumericField.skin` | Distribución activa/configuración/documentación | 182 | 2 | No |
| `App_Themes/DefaultTheme/XTWebDateField.skin` | Distribución activa/configuración/documentación | 192 | 2 | No |
| `Backups/ajax-session-header-20260930/Auth.js` | Respaldo/diagnóstico histórico | 47381 | — | No |
| `Backups/back-to-front-session-probe-20260929/Auth.js` | Respaldo/diagnóstico histórico | 43181 | — | No |
| `Backups/chessglobal-before-classroom-auth-20260928/ChessGlobal.js` | Respaldo/diagnóstico histórico | 131295 | — | No |
| `Backups/classroom-auth-final-guard-20260928/Auth.js` | Respaldo/diagnóstico histórico | 18121 | — | No |
| `Backups/classroom-auth-guard-20261001/ChessGlobal.js` | Respaldo/diagnóstico histórico | 134424 | — | No |
| `Backups/classroom-auth-reapply-20260929/Auth.js` | Respaldo/diagnóstico histórico | 17366 | — | No |
| `Backups/classroom-auth-reapply-20260929/ChessGlobal.js` | Respaldo/diagnóstico histórico | 131756 | — | No |
| `Backups/classroom-auth-reapply-20260929/LMSCourse.script.js` | Respaldo/diagnóstico histórico | 347884 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/fonts/fa-regular-400 old.woff` | Respaldo/diagnóstico histórico | 14672 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/fonts/fa-regular-400.woff` | Respaldo/diagnóstico histórico | 18112 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/fonts/fa-solid-900 old.woff` | Respaldo/diagnóstico histórico | 55484 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/fonts/fa-solid-900.woff` | Respaldo/diagnóstico histórico | 104004 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/fonts/fontawesome-webfont.woff` | Respaldo/diagnóstico histórico | 98024 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/fonts/glyphicons-halflings-regular.woff` | Respaldo/diagnóstico histórico | 23424 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/fonts/LexendDeca-VariableFont_wght.ttf` | Respaldo/diagnóstico histórico | 174048 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/images/backg.jpg` | Respaldo/diagnóstico histórico | 306917 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/images/BackG/AppIcon.png` | Respaldo/diagnóstico histórico | 6354 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/images/BackG/BackG2.jpg` | Respaldo/diagnóstico histórico | 87556 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/images/BackG/Fondo.jpg` | Respaldo/diagnóstico histórico | 435136 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/images/BackG/ItemBG.jpg` | Respaldo/diagnóstico histórico | 14361 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/images/BackG/Logo.png` | Respaldo/diagnóstico histórico | 19023 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/images/BackG/LogoSmall.png` | Respaldo/diagnóstico histórico | 5026 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/images/Login/avatar.jpg` | Respaldo/diagnóstico histórico | 404142 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/images/Login/BoxTitle.png` | Respaldo/diagnóstico histórico | 14591 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/images/Login/EvolverLogo.png` | Respaldo/diagnóstico histórico | 61014 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/images/Login/EvolverLogoSmall old.png` | Respaldo/diagnóstico histórico | 12750 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/images/Login/EvolverLogoSmall.png` | Respaldo/diagnóstico histórico | 32132 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/images/Login/login_pic.jpg` | Respaldo/diagnóstico histórico | 177033 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/images/Login/LoginBGGrad.jpg` | Respaldo/diagnóstico histórico | 902 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/images/Login/LoginBGGrad.png` | Respaldo/diagnóstico histórico | 315 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/images/Login/LoginBox.png` | Respaldo/diagnóstico histórico | 33791 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/images/Login/logoIP - Copy.png` | Respaldo/diagnóstico histórico | 32132 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/images/Login/vert_line.jpg` | Respaldo/diagnóstico histórico | 878 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/Resources/Strings/Labels.xml` | Respaldo/diagnóstico histórico | 456 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/schemes/Default.xml` | Respaldo/diagnóstico histórico | 23892 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/schemes/Hurpay2.xml` | Respaldo/diagnóstico histórico | 23429 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/schemes/Scheme2.xml` | Respaldo/diagnóstico histórico | 17952 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/schemes/Scheme3.xml` | Respaldo/diagnóstico histórico | 21669 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/Styles/BrowseStyles.css` | Respaldo/diagnóstico histórico | 32508 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/Styles/BrowseStyles.css.map` | Respaldo/diagnóstico histórico | 4843 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/Styles/BrowseStyles.less` | Respaldo/diagnóstico histórico | 33258 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/Styles/BrowseStyles.min.css` | Respaldo/diagnóstico histórico | 12827 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/Styles/BrowseStylesx.css` | Respaldo/diagnóstico histórico | 6041 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/Styles/components.css` | Respaldo/diagnóstico histórico | 554 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/Styles/components.css.map` | Respaldo/diagnóstico histórico | 78 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/Styles/components.less` | Respaldo/diagnóstico histórico | 2607 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/Styles/components.min.css` | Respaldo/diagnóstico histórico | 270 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/Styles/EditStyles.css` | Respaldo/diagnóstico histórico | 24840 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/Styles/EditStyles.css.map` | Respaldo/diagnóstico histórico | 5019 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/Styles/EditStyles.less` | Respaldo/diagnóstico histórico | 25856 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/Styles/EditStyles.min.css` | Respaldo/diagnóstico histórico | 16122 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/Styles/EnvSelStyles.css` | Respaldo/diagnóstico histórico | 11474 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/Styles/LoginStyles.css` | Respaldo/diagnóstico histórico | 8510 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/Styles/LoginStyles.css.map` | Respaldo/diagnóstico histórico | 2575 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/Styles/LoginStyles.less` | Respaldo/diagnóstico histórico | 6635 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/Styles/LoginStyles.min.css` | Respaldo/diagnóstico histórico | 4126 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/Styles/MainStyles.css` | Respaldo/diagnóstico histórico | 40226 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/Styles/MainStyles.css.map` | Respaldo/diagnóstico histórico | 11603 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/Styles/MainStyles.less` | Respaldo/diagnóstico histórico | 49014 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/Styles/MainStyles.min.css` | Respaldo/diagnóstico histórico | 30768 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/Styles/PassChangeStyles.css` | Respaldo/diagnóstico histórico | 9379 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/Styles/Styles.css` | Respaldo/diagnóstico histórico | 26824 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/Styles/Styles.css.map` | Respaldo/diagnóstico histórico | 3270 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/Styles/Styles.less` | Respaldo/diagnóstico histórico | 30608 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/Styles/Styles.min.css` | Respaldo/diagnóstico histórico | 21060 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/Styles/variables.css` | Respaldo/diagnóstico histórico | 242 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/Styles/variables.css.map` | Respaldo/diagnóstico histórico | 77 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/Styles/variables.less` | Respaldo/diagnóstico histórico | 1673 | — | No |
| `Backups/flatbase-before-clean-sync-20260922-152845/flatbase/Styles/variables.min.css` | Respaldo/diagnóstico histórico | 3 | — | No |
| `Backups/front-back-session-browser-diagnostics-20260929/Auth.js` | Respaldo/diagnóstico histórico | 35328 | — | No |
| `Backups/front-back-session-browser-diagnostics-20260929/Main.js` | Respaldo/diagnóstico histórico | 72756 | — | No |
| `Backups/front-back-session-core-main-confirmation-20260929/Auth.js` | Respaldo/diagnóstico histórico | 42838 | — | No |
| `Backups/front-back-session-core-main-prefix-20260929/Auth.js` | Respaldo/diagnóstico histórico | 43195 | — | No |
| `Backups/front-back-session-core-main-trailing-slash-20260929/Auth.js` | Respaldo/diagnóstico histórico | 43151 | — | No |
| `Backups/front-back-session-explicit-login-route-20260929/Auth.js` | Respaldo/diagnóstico histórico | 41021 | — | No |
| `Backups/front-back-session-iframe-initial-load-20260929/Auth.js` | Respaldo/diagnóstico histórico | 40350 | — | No |
| `Backups/front-back-session-mainw-confirmation-20260929/Auth.js` | Respaldo/diagnóstico histórico | 43193 | — | No |
| `Backups/front-back-session-reset-unknown-back-20260929/Auth.js` | Respaldo/diagnóstico histórico | 41065 | — | No |
| `Backups/front-back-session-switch-20260929/Auth.js` | Respaldo/diagnóstico histórico | 33613 | — | No |
| `Backups/front-back-session-switch-await-20260929/Auth.js` | Respaldo/diagnóstico histórico | 35531 | — | No |
| `Backups/front-back-session-sync-20260929/Api.js` | Respaldo/diagnóstico histórico | 5283 | — | No |
| `Backups/front-back-session-sync-20260929/Auth.js` | Respaldo/diagnóstico histórico | 17366 | — | No |
| `Backups/front-back-session-sync-20260929/ChessGlobal.js` | Respaldo/diagnóstico histórico | 131756 | — | No |
| `Backups/front-back-session-sync-20260929/Main.js` | Respaldo/diagnóstico histórico | 71825 | — | No |
| `Backups/front-back-session-unauthenticated-back-20260929/Auth.js` | Respaldo/diagnóstico histórico | 39804 | — | No |
| `Backups/front-back-session-visible-browser-diagnostics-20260929/Auth.js` | Respaldo/diagnóstico histórico | 40213 | — | No |
| `Backups/front-back-session-visible-browser-diagnostics-20260929/Main.js` | Respaldo/diagnóstico histórico | 72938 | — | No |
| `Backups/front-back-session-webforms-confirmation-20260929/Auth.js` | Respaldo/diagnóstico histórico | 41722 | — | No |
| `Backups/front-login-bootstrap-20260930/ChessLogin.js` | Respaldo/diagnóstico histórico | 9378 | — | No |
| `Backups/front-login-preflight-fallback-20261001/Auth.js` | Respaldo/diagnóstico histórico | 48710 | — | No |
| `Backups/front-logout-before-back-decouple-20260928/Auth.js` | Respaldo/diagnóstico histórico | 17366 | — | No |
| `Backups/front-logout-before-back-decouple-20260928/ChessGlobal.js` | Respaldo/diagnóstico histórico | 132071 | — | No |
| `Backups/front-logout-classroom-token-20260928/Auth.js` | Respaldo/diagnóstico histórico | 17585 | — | No |
| `Backups/front-logout-classroom-token-20260928/ChessGlobal.js` | Respaldo/diagnóstico histórico | 132207 | — | No |
| `Backups/front-logout-scoped-storage-20260928/Auth.js` | Respaldo/diagnóstico histórico | 19469 | — | No |
| `Backups/front-logout-scoped-storage-20260928/ChessGlobal.js` | Respaldo/diagnóstico histórico | 132636 | — | No |
| `Backups/front-logout-wait-backoffice-20261001/Auth.js` | Respaldo/diagnóstico histórico | 49844 | — | No |
| `Backups/front-public-bootstrap-20260930/Auth.js` | Respaldo/diagnóstico histórico | 45174 | — | No |
| `Backups/front-public-bootstrap-20260930/ChessGlobal.js` | Respaldo/diagnóstico histórico | 133949 | — | No |
| `Backups/front-public-bootstrap-20260930/ChessLandingPlay.xml` | Respaldo/diagnóstico histórico | 18613 | — | No |
| `Backups/front-public-bootstrap-20260930/ChessLogin.js` | Respaldo/diagnóstico histórico | 10968 | — | No |
| `Backups/front-session-response-diagnostics-20261001/Auth.js` | Respaldo/diagnóstico histórico | 47715 | — | No |
| `Backups/front-session-restore-20260929/Api.js` | Respaldo/diagnóstico histórico | 5614 | — | No |
| `Backups/front-session-restore-20260929/Auth.js` | Respaldo/diagnóstico histórico | 28481 | — | No |
| `Backups/front-session-restore-20260929/ChessGlobal.js` | Respaldo/diagnóstico histórico | 133949 | — | No |
| `Backups/front-session-unavailable-diagnostics-20260930/Auth.js` | Respaldo/diagnóstico histórico | 47661 | — | No |
| `Backups/git-state-before-fetch-20261001-103350/branch.txt` | Respaldo/diagnóstico histórico | 8 | — | No |
| `Backups/git-state-before-fetch-20261001-103350/git-status-branch.txt` | Respaldo/diagnóstico histórico | 1372 | — | No |
| `Backups/git-state-before-fetch-20261001-103350/git-status-short.txt` | Respaldo/diagnóstico histórico | 1331 | — | No |
| `Backups/git-state-before-fetch-20261001-103350/HEAD.txt` | Respaldo/diagnóstico histórico | 42 | — | No |
| `Backups/git-state-before-fetch-20261001-103350/incoming-commits.tsv` | Respaldo/diagnóstico histórico | 173900 | — | No |
| `Backups/git-state-before-fetch-20261001-103350/incoming-directory-stat.txt` | Respaldo/diagnóstico histórico | 550 | — | No |
| `Backups/git-state-before-fetch-20261001-103350/incoming-files-name-status.txt` | Respaldo/diagnóstico histórico | 1402 | — | No |
| `Backups/git-state-before-fetch-20261001-103350/incoming-files-stat.txt` | Respaldo/diagnóstico histórico | 1597 | — | No |
| `Backups/git-state-before-fetch-20261001-103350/origin-master-after-fetch.txt` | Respaldo/diagnóstico histórico | 42 | — | No |
| `Backups/git-state-before-fetch-20261001-103350/post-fetch-working-tree-status.txt` | Respaldo/diagnóstico histórico | 1331 | — | No |
| `Backups/git-state-before-fetch-20261001-103350/remotes.txt` | Respaldo/diagnóstico histórico | 221 | — | No |
| `Backups/git-state-before-fetch-20261001-103350/untracked-files.txt` | Respaldo/diagnóstico histórico | 230 | — | No |
| `Backups/git-state-before-fetch-20261001-103350/untracked/Templex/Assemblies/.locks/185c8aa9125366341fd7cb588b3ee38e746fc8a5344e6537f389876402686f79.lock` | Respaldo/diagnóstico histórico | 0 | — | No |
| `Backups/git-state-before-fetch-20261001-103350/untracked/Templex/Packages/Chess/Scripts/chess-rules._V_NC102725.js` | Respaldo/diagnóstico histórico | 36113 | — | No |
| `Backups/git-state-before-fetch-20261001-103350/untracked/Themes/flatbase/schemes/Hurpay2.xml` | Respaldo/diagnóstico histórico | 23429 | — | No |
| `Backups/git-state-before-fetch-20261001-103350/untracked/Themes/flatbase/schemes/Scheme3.xml` | Respaldo/diagnóstico histórico | 21669 | — | No |
| `Backups/git-state-before-fetch-20261001-103350/working-tree-against-HEAD.patch` | Respaldo/diagnóstico histórico | 402070 | — | No |
| `Backups/lmscourse-login-monitor-20260928/script.js` | Respaldo/diagnóstico histórico | 350258 | — | No |
| `Backups/lmscourse-nodeframe-login-recovery-20260928/script.js` | Respaldo/diagnóstico histórico | 347884 | — | No |
| `Backups/session-finished-response-20261001/Auth.js` | Respaldo/diagnóstico histórico | 49062 | — | No |
| `Backups/session-result-enum-compatibility-20261001/Auth.js` | Respaldo/diagnóstico histórico | 48224 | — | No |
| `Backups/social-password-before-change-20261002-115127/Environments_Chess_Workflows_Reusable_RegistrarUsuario.xml` | Respaldo/diagnóstico histórico | 7229 | — | No |
| `Backups/social-password-before-change-20261002-115127/Environments_Chess_Workflows_Reusable_RegistrarUsuarioFB.xml` | Respaldo/diagnóstico histórico | 3774 | — | No |
| `Backups/social-password-before-change-20261002-115127/XMLModelProvider_Templates_PageTemplates_Chess_ChessStyles_ChessGlobal.js` | Respaldo/diagnóstico histórico | 134958 | — | No |
| `Backups/social-password-before-change-20261002-115127/XMLModelProvider_Templates_PageTemplates_Chess_Workflows_Reusable_RegistrarUsuario.xml` | Respaldo/diagnóstico histórico | 7588 | — | No |
| `Backups/social-password-before-change-20261002-115127/XMLModelProvider_Templates_PageTemplates_Chess_Workflows_Reusable_RegistrarUsuarioFB.xml` | Respaldo/diagnóstico histórico | 3822 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/EvolverConfig.xml` | Respaldo/diagnóstico histórico | 4521 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/fonts/fa-regular-400 old.woff` | Respaldo/diagnóstico histórico | 14672 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/fonts/fa-regular-400.woff` | Respaldo/diagnóstico histórico | 18112 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/fonts/fa-solid-900 old.woff` | Respaldo/diagnóstico histórico | 55484 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/fonts/fa-solid-900.woff` | Respaldo/diagnóstico histórico | 104004 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/fonts/fontawesome-webfont.woff` | Respaldo/diagnóstico histórico | 98024 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/fonts/glyphicons-halflings-regular.woff` | Respaldo/diagnóstico histórico | 23424 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/fonts/LexendDeca-VariableFont_wght.ttf` | Respaldo/diagnóstico histórico | 174048 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/images/backg.jpg` | Respaldo/diagnóstico histórico | 306917 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/images/BackG/AppIcon.png` | Respaldo/diagnóstico histórico | 6354 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/images/BackG/BackG2.jpg` | Respaldo/diagnóstico histórico | 87556 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/images/BackG/Fondo.jpg` | Respaldo/diagnóstico histórico | 435136 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/images/BackG/ItemBG.jpg` | Respaldo/diagnóstico histórico | 14361 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/images/BackG/Logo.png` | Respaldo/diagnóstico histórico | 19023 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/images/BackG/LogoSmall.png` | Respaldo/diagnóstico histórico | 5026 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/images/Login/avatar.jpg` | Respaldo/diagnóstico histórico | 404142 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/images/Login/BoxTitle.png` | Respaldo/diagnóstico histórico | 14591 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/images/Login/EvolverLogo.png` | Respaldo/diagnóstico histórico | 61014 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/images/Login/EvolverLogoSmall old.png` | Respaldo/diagnóstico histórico | 12750 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/images/Login/EvolverLogoSmall.png` | Respaldo/diagnóstico histórico | 32132 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/images/Login/login_pic.jpg` | Respaldo/diagnóstico histórico | 177033 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/images/Login/LoginBGGrad.jpg` | Respaldo/diagnóstico histórico | 902 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/images/Login/LoginBGGrad.png` | Respaldo/diagnóstico histórico | 315 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/images/Login/LoginBox.png` | Respaldo/diagnóstico histórico | 33791 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/images/Login/logoIP - Copy.png` | Respaldo/diagnóstico histórico | 32132 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/images/Login/vert_line.jpg` | Respaldo/diagnóstico histórico | 878 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/Resources/Strings/Labels.xml` | Respaldo/diagnóstico histórico | 456 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/schemes/Default.xml` | Respaldo/diagnóstico histórico | 23892 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/schemes/Hurpay2.xml` | Respaldo/diagnóstico histórico | 23429 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/schemes/Scheme2.xml` | Respaldo/diagnóstico histórico | 17952 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/schemes/Scheme3.xml` | Respaldo/diagnóstico histórico | 21669 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/Styles/BrowseStyles.css` | Respaldo/diagnóstico histórico | 32508 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/Styles/BrowseStyles.css.map` | Respaldo/diagnóstico histórico | 4843 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/Styles/BrowseStyles.less` | Respaldo/diagnóstico histórico | 33258 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/Styles/BrowseStyles.min.css` | Respaldo/diagnóstico histórico | 12827 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/Styles/BrowseStylesx.css` | Respaldo/diagnóstico histórico | 6041 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/Styles/components.css` | Respaldo/diagnóstico histórico | 554 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/Styles/components.css.map` | Respaldo/diagnóstico histórico | 78 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/Styles/components.less` | Respaldo/diagnóstico histórico | 2607 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/Styles/components.min.css` | Respaldo/diagnóstico histórico | 270 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/Styles/EditStyles.css` | Respaldo/diagnóstico histórico | 24840 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/Styles/EditStyles.css.map` | Respaldo/diagnóstico histórico | 5019 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/Styles/EditStyles.less` | Respaldo/diagnóstico histórico | 25856 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/Styles/EditStyles.min.css` | Respaldo/diagnóstico histórico | 16122 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/Styles/EnvSelStyles.css` | Respaldo/diagnóstico histórico | 11474 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/Styles/LoginStyles.css` | Respaldo/diagnóstico histórico | 8510 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/Styles/LoginStyles.css.map` | Respaldo/diagnóstico histórico | 2575 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/Styles/LoginStyles.less` | Respaldo/diagnóstico histórico | 6635 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/Styles/LoginStyles.min.css` | Respaldo/diagnóstico histórico | 4126 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/Styles/MainStyles.css` | Respaldo/diagnóstico histórico | 40226 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/Styles/MainStyles.css.map` | Respaldo/diagnóstico histórico | 11603 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/Styles/MainStyles.less` | Respaldo/diagnóstico histórico | 49014 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/Styles/MainStyles.min.css` | Respaldo/diagnóstico histórico | 30768 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/Styles/PassChangeStyles.css` | Respaldo/diagnóstico histórico | 9379 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/Styles/Styles.css` | Respaldo/diagnóstico histórico | 26824 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/Styles/Styles.css.map` | Respaldo/diagnóstico histórico | 3270 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/Styles/Styles.less` | Respaldo/diagnóstico histórico | 30608 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/Styles/Styles.min.css` | Respaldo/diagnóstico histórico | 21060 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/Styles/variables.css` | Respaldo/diagnóstico histórico | 242 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/Styles/variables.css.map` | Respaldo/diagnóstico histórico | 77 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/Styles/variables.less` | Respaldo/diagnóstico histórico | 1673 | — | No |
| `Backups/XMLModelProvider-before-portal-widget-20260922-111847/Themes/flatbase/Styles/variables.min.css` | Respaldo/diagnóstico histórico | 3 | — | No |
| `Backups/xtusuarioexterno-before-schema-20261004-080727/schema-and-security-data-before.txt` | Respaldo/diagnóstico histórico | 1684 | — | No |
| `Backups/xtusuarioexterno-before-schema-20261004-080727/XTUsuarioRol.xml` | Respaldo/diagnóstico histórico | 4321 | — | No |
| `Backups/xtusuarioexterno-before-schema-20261004-080727/XTUsuarios.xml` | Respaldo/diagnóstico histórico | 13570 | — | No |
| `bin/AjaxControlToolkit.dll` | Binario/herramienta/generado | 6543872 | — | No |
| `bin/Antlr3.Runtime.dll` | Binario/herramienta/generado | 102912 | — | No |
| `bin/Antlr3.Runtime.pdb` | Binario/herramienta/generado | 431616 | — | No |
| `bin/Assets/Chess/Logo/logo-icon.png` | Binario/herramienta/generado | 42626 | — | No |
| `bin/Assets/Chess/puzzle_tutor.png` | Binario/herramienta/generado | 490321 | — | No |
| `bin/BouncyCastle.Crypto.dll` | Binario/herramienta/generado | 3316968 | — | No |
| `bin/cs.config` | Binario/herramienta/generado | 919 | — | No |
| `bin/de/PdfiumViewer.resources.dll` | Binario/herramienta/generado | 5120 | — | No |
| `bin/de/PdfSharp.resources.dll` | Binario/herramienta/generado | 5120 | — | No |
| `bin/DocumentFormat.OpenXml.dll` | Binario/herramienta/generado | 5664632 | — | No |
| `bin/EntityFramework.dll` | Binario/herramienta/generado | 4991352 | — | No |
| `bin/EntityFramework.SqlServer.dll` | Binario/herramienta/generado | 591752 | — | No |
| `bin/EPPlus.dll` | Binario/herramienta/generado | 1298432 | — | No |
| `bin/Evolver.Application.dll` | Binario/herramienta/generado | 1678336 | — | No |
| `bin/Evolver.Application.pdb` | Binario/herramienta/generado | 1883648 | — | No |
| `bin/Evolver.Application.xml` | Binario/herramienta/generado | 404555 | — | No |
| `bin/Evolver.CLI.dll` | Binario/herramienta/generado | 12800 | — | No |
| `bin/Evolver.CLI.dll.config` | Binario/herramienta/generado | 701 | — | No |
| `bin/Evolver.CLI.pdb` | Binario/herramienta/generado | 56832 | — | No |
| `bin/Evolver.Core.dll` | Binario/herramienta/generado | 58880 | — | No |
| `bin/Evolver.Core.dll.config` | Binario/herramienta/generado | 4462 | — | No |
| `bin/Evolver.Core.pdb` | Binario/herramienta/generado | 140800 | — | No |
| `bin/Evolver.Data.dll` | Binario/herramienta/generado | 12288 | — | No |
| `bin/Evolver.Data.dll.config` | Binario/herramienta/generado | 790 | — | No |
| `bin/Evolver.Data.pdb` | Binario/herramienta/generado | 30208 | — | No |
| `bin/Evolver.DataExporter.dll` | Binario/herramienta/generado | 25600 | — | No |
| `bin/Evolver.DataExporter.dll.config` | Binario/herramienta/generado | 790 | — | No |
| `bin/Evolver.DataExporter.pdb` | Binario/herramienta/generado | 50688 | — | No |
| `bin/Evolver.DataImporter.dll` | Binario/herramienta/generado | 32256 | — | No |
| `bin/Evolver.DataImporter.dll.config` | Binario/herramienta/generado | 790 | — | No |
| `bin/Evolver.DataImporter.pdb` | Binario/herramienta/generado | 50688 | — | No |
| `bin/Evolver.External.ERWin.dll` | Binario/herramienta/generado | 16384 | — | No |
| `bin/Evolver.External.ERWin.dll.config` | Binario/herramienta/generado | 790 | — | No |
| `bin/Evolver.External.ERWin.pdb` | Binario/herramienta/generado | 34304 | — | No |
| `bin/Evolver.External.TXP.dll` | Binario/herramienta/generado | 44032 | — | No |
| `bin/Evolver.External.TXP.dll.config` | Binario/herramienta/generado | 790 | — | No |
| `bin/Evolver.External.TXP.pdb` | Binario/herramienta/generado | 77312 | — | No |
| `bin/Evolver.Interfaces.dll` | Binario/herramienta/generado | 9216 | — | No |
| `bin/Evolver.Interfaces.pdb` | Binario/herramienta/generado | 28160 | — | No |
| `bin/Evolver.Messaging.dll` | Binario/herramienta/generado | 58368 | — | No |
| `bin/Evolver.Messaging.dll.config` | Binario/herramienta/generado | 3904 | — | No |
| `bin/Evolver.Messaging.pdb` | Binario/herramienta/generado | 108032 | — | No |
| `bin/Evolver.MetaSQL.dll` | Binario/herramienta/generado | 108032 | — | No |
| `bin/Evolver.MetaSQL.pdb` | Binario/herramienta/generado | 265728 | — | No |
| `bin/Evolver.Model.dll` | Binario/herramienta/generado | 544768 | — | No |
| `bin/Evolver.Model.dll.config` | Binario/herramienta/generado | 790 | — | No |
| `bin/Evolver.Model.pdb` | Binario/herramienta/generado | 945664 | — | No |
| `bin/Evolver.ModelLoaders.dll` | Binario/herramienta/generado | 63488 | — | No |
| `bin/Evolver.ModelLoaders.dll.config` | Binario/herramienta/generado | 790 | — | No |
| `bin/Evolver.ModelLoaders.pdb` | Binario/herramienta/generado | 97792 | — | No |
| `bin/Evolver.Providers.Evolver.dll` | Binario/herramienta/generado | 23552 | — | No |
| `bin/Evolver.Providers.Evolver.dll.config` | Binario/herramienta/generado | 2141 | — | No |
| `bin/Evolver.Providers.Evolver.pdb` | Binario/herramienta/generado | 75264 | — | No |
| `bin/Evolver.Providers.MySQL.dll` | Binario/herramienta/generado | 12800 | — | No |
| `bin/Evolver.Providers.MySQL.dll.config` | Binario/herramienta/generado | 1028 | — | No |
| `bin/Evolver.Providers.MySQL.pdb` | Binario/herramienta/generado | 34304 | — | No |
| `bin/Evolver.Providers.Oracle.dll` | Binario/herramienta/generado | 31744 | — | No |
| `bin/Evolver.Providers.Oracle.dll.config` | Binario/herramienta/generado | 6604 | — | No |
| `bin/Evolver.Providers.Oracle.pdb` | Binario/herramienta/generado | 46592 | — | No |
| `bin/Evolver.Providers.PostgreSQL.dll` | Binario/herramienta/generado | 9216 | — | No |
| `bin/Evolver.Providers.PostgreSQL.dll.config` | Binario/herramienta/generado | 790 | — | No |
| `bin/Evolver.Providers.PostgreSQL.pdb` | Binario/herramienta/generado | 30208 | — | No |
| `bin/Evolver.Providers.SQLServer.dll` | Binario/herramienta/generado | 54784 | — | No |
| `bin/Evolver.Providers.SQLServer.dll.config` | Binario/herramienta/generado | 6470 | — | No |
| `bin/Evolver.Providers.SQLServer.pdb` | Binario/herramienta/generado | 71168 | — | No |
| `bin/Evolver.Reports.dll` | Binario/herramienta/generado | 54272 | — | No |
| `bin/Evolver.Reports.dll.config` | Binario/herramienta/generado | 790 | — | No |
| `bin/Evolver.Reports.pdb` | Binario/herramienta/generado | 79360 | — | No |
| `bin/Evolver.SCM.dll` | Binario/herramienta/generado | 31232 | — | No |
| `bin/Evolver.SCM.dll.config` | Binario/herramienta/generado | 2645 | — | No |
| `bin/Evolver.SCM.pdb` | Binario/herramienta/generado | 83456 | — | No |
| `bin/Evolver.Synch.dll` | Binario/herramienta/generado | 95744 | — | No |
| `bin/Evolver.Synch.dll.config` | Binario/herramienta/generado | 790 | — | No |
| `bin/Evolver.Synch.pdb` | Binario/herramienta/generado | 206336 | — | No |
| `bin/Evolver.Tasks.dll` | Binario/herramienta/generado | 38400 | — | No |
| `bin/Evolver.Tasks.dll.config` | Binario/herramienta/generado | 3589 | — | No |
| `bin/Evolver.Tasks.pdb` | Binario/herramienta/generado | 83456 | — | No |
| `bin/Evolver.Tools.AI.dll` | Binario/herramienta/generado | 19968 | — | No |
| `bin/Evolver.Tools.AI.dll.config` | Binario/herramienta/generado | 701 | — | No |
| `bin/Evolver.Tools.AI.pdb` | Binario/herramienta/generado | 56832 | — | No |
| `bin/Evolver.Tools.CLIBase.dll` | Binario/herramienta/generado | 16384 | — | No |
| `bin/Evolver.Tools.CLIBase.dll.config` | Binario/herramienta/generado | 701 | — | No |
| `bin/Evolver.Tools.CLIBase.pdb` | Binario/herramienta/generado | 58880 | — | No |
| `bin/Evolver.Tools.dll` | Binario/herramienta/generado | 205824 | — | No |
| `bin/Evolver.Tools.dll.config` | Binario/herramienta/generado | 2780 | — | No |
| `bin/Evolver.Tools.ExternalAuth.dll` | Binario/herramienta/generado | 14336 | — | No |
| `bin/Evolver.Tools.ExternalAuth.pdb` | Binario/herramienta/generado | 50688 | — | No |
| `bin/Evolver.Tools.JS.dll` | Binario/herramienta/generado | 11776 | — | No |
| `bin/Evolver.Tools.JS.dll.config` | Binario/herramienta/generado | 701 | — | No |
| `bin/Evolver.Tools.JS.pdb` | Binario/herramienta/generado | 42496 | — | No |
| `bin/Evolver.Tools.Maps.dll` | Binario/herramienta/generado | 14336 | — | No |
| `bin/Evolver.Tools.Maps.dll.config` | Binario/herramienta/generado | 3126 | — | No |
| `bin/Evolver.Tools.Maps.pdb` | Binario/herramienta/generado | 42496 | — | No |
| `bin/Evolver.Tools.Media.dll` | Binario/herramienta/generado | 19968 | — | No |
| `bin/Evolver.Tools.Media.dll.config` | Binario/herramienta/generado | 701 | — | No |
| `bin/Evolver.Tools.Media.pdb` | Binario/herramienta/generado | 60928 | — | No |
| `bin/Evolver.Tools.pdb` | Binario/herramienta/generado | 501248 | — | No |
| `bin/Evolver.Tools.PDF.dll` | Binario/herramienta/generado | 18432 | — | No |
| `bin/Evolver.Tools.PDF.dll.config` | Binario/herramienta/generado | 3683 | — | No |
| `bin/Evolver.Tools.PDF.pdb` | Binario/herramienta/generado | 36352 | — | No |
| `bin/Evolver.Tools.Telegram.dll` | Binario/herramienta/generado | 10240 | — | No |
| `bin/Evolver.Tools.Telegram.dll.config` | Binario/herramienta/generado | 1222 | — | No |
| `bin/Evolver.Tools.Telegram.pdb` | Binario/herramienta/generado | 38400 | — | No |
| `bin/Evolver.Tools.Templex.dll` | Binario/herramienta/generado | 45056 | — | No |
| `bin/Evolver.Tools.Templex.dll.config` | Binario/herramienta/generado | 701 | — | No |
| `bin/Evolver.Tools.Templex.pdb` | Binario/herramienta/generado | 99840 | — | No |
| `bin/Evolver.WebServices.Consuming.dll` | Binario/herramienta/generado | 24576 | — | No |
| `bin/Evolver.WebServices.Consuming.dll.config` | Binario/herramienta/generado | 790 | — | No |
| `bin/Evolver.WebServices.Consuming.pdb` | Binario/herramienta/generado | 48640 | — | No |
| `bin/Evolver.Workflows.dll` | Binario/herramienta/generado | 203776 | — | No |
| `bin/Evolver.Workflows.dll.config` | Binario/herramienta/generado | 2004 | — | No |
| `bin/Evolver.Workflows.pdb` | Binario/herramienta/generado | 396800 | — | No |
| `bin/Evolver.Workflows.xml` | Binario/herramienta/generado | 247 | — | No |
| `bin/ExcelDataReader.DataSet.dll` | Binario/herramienta/generado | 9728 | — | No |
| `bin/ExcelDataReader.DataSet.pdb` | Binario/herramienta/generado | 2640 | — | No |
| `bin/ExcelDataReader.dll` | Binario/herramienta/generado | 161792 | — | No |
| `bin/ExcelDataReader.pdb` | Binario/herramienta/generado | 64976 | — | No |
| `bin/Files/Downloads/Dummy.txt` | Binario/herramienta/generado | 3 | — | No |
| `bin/Files/SQLite/SQLiteDB.sqlite` | Binario/herramienta/generado | 4096 | — | No |
| `bin/Files/Temp/AjaxCharts/Dummy.txt` | Binario/herramienta/generado | 3 | — | No |
| `bin/Files/Temp/Dummy.txt` | Binario/herramienta/generado | 3 | — | No |
| `bin/Files/Temp/Images/Dummy.txt` | Binario/herramienta/generado | 3 | — | No |
| `bin/Files/Uploads/Dummy.txt` | Binario/herramienta/generado | 3 | — | No |
| `bin/Files/Video/Dummy.txt` | Binario/herramienta/generado | 3 | — | No |
| `bin/FluentFTP.dll` | Binario/herramienta/generado | 448512 | — | No |
| `bin/FromHeaderAttribute.dll` | Binario/herramienta/generado | 6144 | — | No |
| `bin/Google.Apis.Auth.dll` | Binario/herramienta/generado | 138752 | — | No |
| `bin/Google.Apis.Auth.pdb` | Binario/herramienta/generado | 37988 | — | No |
| `bin/Google.Apis.Core.dll` | Binario/herramienta/generado | 73728 | — | No |
| `bin/Google.Apis.Core.pdb` | Binario/herramienta/generado | 23304 | — | No |
| `bin/Google.Apis.dll` | Binario/herramienta/generado | 79360 | — | No |
| `bin/Google.Apis.pdb` | Binario/herramienta/generado | 21180 | — | No |
| `bin/Google.Protobuf.dll` | Binario/herramienta/generado | 402264 | — | No |
| `bin/Google.Protobuf.pdb` | Binario/herramienta/generado | 159460 | — | No |
| `bin/HtmlRenderer.dll` | Binario/herramienta/generado | 223744 | — | No |
| `bin/HtmlRenderer.WinForms.dll` | Binario/herramienta/generado | 59904 | — | No |
| `bin/ICSharpCode.SharpZipLib.dll` | Binario/herramienta/generado | 198656 | — | No |
| `bin/ICSharpCode.SharpZipLib.pdb` | Binario/herramienta/generado | 96840 | — | No |
| `bin/Jurassic.dll` | Binario/herramienta/generado | 520192 | — | No |
| `bin/K4os.Compression.LZ4.dll` | Binario/herramienta/generado | 60416 | — | No |
| `bin/K4os.Compression.LZ4.Streams.dll` | Binario/herramienta/generado | 33280 | — | No |
| `bin/K4os.Hash.xxHash.dll` | Binario/herramienta/generado | 12288 | — | No |
| `bin/Logs/Errors/Dummy.txt` | Binario/herramienta/generado | 3 | — | No |
| `bin/Logs/SQLLogs/Dummy.txt` | Binario/herramienta/generado | 3 | — | No |
| `bin/Logs/TaskManager/Dummy.txt` | Binario/herramienta/generado | 3 | — | No |
| `bin/Magick.Native-Q8-arm64.dll` | Binario/herramienta/generado | 22195192 | — | No |
| `bin/Magick.Native-Q8-x64.dll` | Binario/herramienta/generado | 24803832 | — | No |
| `bin/Magick.Native-Q8-x86.dll` | Binario/herramienta/generado | 21177848 | — | No |
| `bin/Magick.NET-Q8-AnyCPU.dll` | Binario/herramienta/generado | 836088 | — | No |
| `bin/Magick.NET.Core.dll` | Binario/herramienta/generado | 1528824 | — | No |
| `bin/Microsoft.AspNet.Identity.Core.dll` | Binario/herramienta/generado | 171672 | — | No |
| `bin/Microsoft.AspNet.SignalR.Core.dll` | Binario/herramienta/generado | 353840 | — | No |
| `bin/Microsoft.AspNet.SignalR.Core.pdb` | Binario/herramienta/generado | 113732 | — | No |
| `bin/Microsoft.AspNet.SignalR.SystemWeb.dll` | Binario/herramienta/generado | 23088 | — | No |
| `bin/Microsoft.AspNet.SignalR.SystemWeb.pdb` | Binario/herramienta/generado | 1092 | — | No |
| `bin/Microsoft.Bcl.AsyncInterfaces.dll` | Binario/herramienta/generado | 22144 | — | No |
| `bin/Microsoft.Owin.dll` | Binario/herramienta/generado | 101272 | — | No |
| `bin/Microsoft.Owin.Host.SystemWeb.dll` | Binario/herramienta/generado | 136600 | — | No |
| `bin/Microsoft.Owin.Security.Cookies.dll` | Binario/herramienta/generado | 36520 | — | No |
| `bin/Microsoft.Owin.Security.dll` | Binario/herramienta/generado | 54184 | — | No |
| `bin/Microsoft.ReportViewer.Common.dll` | Binario/herramienta/generado | 8740512 | — | No |
| `bin/Microsoft.ReportViewer.DataVisualization.dll` | Binario/herramienta/generado | 5422752 | — | No |
| `bin/Microsoft.ReportViewer.ProcessingObjectModel.dll` | Binario/herramienta/generado | 126624 | — | No |
| `bin/Microsoft.ReportViewer.WebForms.dll` | Binario/herramienta/generado | 1866680 | — | No |
| `bin/Microsoft.SqlServer.Types.dll` | Binario/herramienta/generado | 384112 | — | No |
| `bin/Microsoft.Web.Infrastructure.dll` | Binario/herramienta/generado | 45416 | — | No |
| `bin/MySql.Data.dll` | Binario/herramienta/generado | 1439744 | — | No |
| `bin/Newtonsoft.Json.dll` | Binario/herramienta/generado | 711952 | — | No |
| `bin/nl/PdfiumViewer.resources.dll` | Binario/herramienta/generado | 5120 | — | No |
| `bin/Npgsql.dll` | Binario/herramienta/generado | 482304 | — | No |
| `bin/OpenXmlPowerTools.dll` | Binario/herramienta/generado | 1370112 | — | No |
| `bin/Oracle.DataAccess.dll` | Binario/herramienta/generado | 1429504 | — | No |
| `bin/Oracle.ManagedDataAccess.dll` | Binario/herramienta/generado | 4416512 | — | No |
| `bin/Otp.NET.dll` | Binario/herramienta/generado | 13824 | — | No |
| `bin/Owin.dll` | Binario/herramienta/generado | 4608 | — | No |
| `bin/pdfium_x64.dll` | Binario/herramienta/generado | 4336128 | — | No |
| `bin/pdfium_x86.dll` | Binario/herramienta/generado | 4044288 | — | No |
| `bin/PdfiumViewer.dll` | Binario/herramienta/generado | 123904 | — | No |
| `bin/PdfSharp.dll` | Binario/herramienta/generado | 535040 | — | No |
| `bin/prjMethodologyModel.dll` | Binario/herramienta/generado | 204800 | — | No |
| `bin/prjTXP3CommonControls.dll` | Binario/herramienta/generado | 43008 | — | No |
| `bin/prjTXP3CommonData.dll` | Binario/herramienta/generado | 23552 | — | No |
| `bin/prjTXP3CommonTools.dll` | Binario/herramienta/generado | 117760 | — | No |
| `bin/prjTXP3ComplexTypes.dll` | Binario/herramienta/generado | 24576 | — | No |
| `bin/prjTXP3GenerationCore.dll` | Binario/herramienta/generado | 41984 | — | No |
| `bin/prjTXP3IDEModel.dll` | Binario/herramienta/generado | 437760 | — | No |
| `bin/prjTXP3MethodologyBase.dll` | Binario/herramienta/generado | 57856 | — | No |
| `bin/prjTXP3ModelManagerBase.dll` | Binario/herramienta/generado | 24064 | — | No |
| `bin/prjTXP3ModelManagerBase.pdb` | Binario/herramienta/generado | 36352 | — | No |
| `bin/prjTXP3ModelStorage.dll` | Binario/herramienta/generado | 37376 | — | No |
| `bin/prjTXP3ModelStorage.pdb` | Binario/herramienta/generado | 62976 | — | No |
| `bin/prjTXP3MT.dll` | Binario/herramienta/generado | 512000 | — | No |
| `bin/prjTXP3MT.pdb` | Binario/herramienta/generado | 1363456 | — | No |
| `bin/prjTXP3OracleDSI.dll` | Binario/herramienta/generado | 52224 | — | No |
| `bin/prjTXP3OracleDSI.dll.config` | Binario/herramienta/generado | 790 | — | No |
| `bin/prjTXP3OracleDSI.pdb` | Binario/herramienta/generado | 81408 | — | No |
| `bin/prjTXP3SQLServerDSI.dll` | Binario/herramienta/generado | 59904 | — | No |
| `bin/prjTXP3SQLServerDSI.dll.config` | Binario/herramienta/generado | 3099 | — | No |
| `bin/prjTXP3SQLServerDSI.pdb` | Binario/herramienta/generado | 81408 | — | No |
| `bin/prjTXPDSInteraction.dll` | Binario/herramienta/generado | 111616 | — | No |
| `bin/prjTXPDSInteraction.dll.config` | Binario/herramienta/generado | 2042 | — | No |
| `bin/prjTXPDSInteraction.pdb` | Binario/herramienta/generado | 294400 | — | No |
| `bin/prjXCO.dll` | Binario/herramienta/generado | 33792 | — | No |
| `bin/prjXCO.pdb` | Binario/herramienta/generado | 91648 | — | No |
| `bin/prjXTItemList.dll` | Binario/herramienta/generado | 35328 | — | No |
| `bin/prjXTWebDateField.dll` | Binario/herramienta/generado | 43520 | — | No |
| `bin/Reports/Files/Dummy.txt` | Binario/herramienta/generado | 3 | — | No |
| `bin/Reports/Persisted/Dummy.txt` | Binario/herramienta/generado | 3 | — | No |
| `bin/RestSharp.dll` | Binario/herramienta/generado | 190464 | — | No |
| `bin/slnXTWebNumericField.dll` | Binario/herramienta/generado | 25600 | — | No |
| `bin/Swagger.Net.dll` | Binario/herramienta/generado | 4776448 | — | No |
| `bin/Swashbuckle.Core.dll` | Binario/herramienta/generado | 4129280 | — | No |
| `bin/Swashbuckle.Examples.dll` | Binario/herramienta/generado | 18432 | — | No |
| `bin/System.Buffers.dll` | Binario/herramienta/generado | 20856 | — | No |
| `bin/System.ComponentModel.Annotations.dll` | Binario/herramienta/generado | 43152 | — | No |
| `bin/System.Data.SQLite.dll` | Binario/herramienta/generado | 402336 | — | No |
| `bin/System.Data.SQLite.EF6.dll` | Binario/herramienta/generado | 203680 | — | No |
| `bin/System.Data.SQLite.Linq.dll` | Binario/herramienta/generado | 203680 | — | No |
| `bin/System.Management.Automation.dll` | Binario/herramienta/generado | 7154176 | — | No |
| `bin/System.Memory.dll` | Binario/herramienta/generado | 141184 | — | No |
| `bin/System.Net.Http.Formatting.dll` | Binario/herramienta/generado | 178808 | — | No |
| `bin/System.Numerics.Vectors.dll` | Binario/herramienta/generado | 115856 | — | No |
| `bin/System.Runtime.CompilerServices.Unsafe.dll` | Binario/herramienta/generado | 18024 | — | No |
| `bin/System.Text.Encodings.Web.dll` | Binario/herramienta/generado | 76904 | — | No |
| `bin/System.Text.Json.dll` | Binario/herramienta/generado | 514192 | — | No |
| `bin/System.Threading.Tasks.Extensions.dll` | Binario/herramienta/generado | 25984 | — | No |
| `bin/System.ValueTuple.dll` | Binario/herramienta/generado | 78992 | — | No |
| `bin/System.Web.Http.dll` | Binario/herramienta/generado | 455096 | — | No |
| `bin/System.Web.Http.WebHost.dll` | Binario/herramienta/generado | 79288 | — | No |
| `bin/System.Web.Optimization.dll` | Binario/herramienta/generado | 70864 | — | No |
| `bin/Telegram.Bot.dll` | Binario/herramienta/generado | 387584 | — | No |
| `bin/Telegram.Bot.pdb` | Binario/herramienta/generado | 174208 | — | No |
| `bin/Test/Charts.aspx` | Binario/herramienta/generado | 2104 | — | No |
| `bin/Test/FE.aspx` | Binario/herramienta/generado | 4581 | — | No |
| `bin/Test/Folder.aspx` | Binario/herramienta/generado | 2049 | — | No |
| `bin/Test/GenRDLC.aspx` | Binario/herramienta/generado | 703 | — | No |
| `bin/Test/Images/backg.jpg` | Binario/herramienta/generado | 66995 | — | No |
| `bin/Test/Images/fint.jpg` | Binario/herramienta/generado | 19161 | — | No |
| `bin/Test/Images/panel1.jpg` | Binario/herramienta/generado | 9176 | — | No |
| `bin/Test/Images/panel2.jpg` | Binario/herramienta/generado | 28159 | — | No |
| `bin/Test/JQTest.aspx` | Binario/herramienta/generado | 9787 | — | No |
| `bin/Test/LoginTest.aspx` | Binario/herramienta/generado | 5115 | — | No |
| `bin/Test/Mail.aspx` | Binario/herramienta/generado | 2093 | — | No |
| `bin/Test/MDLoader.aspx` | Binario/herramienta/generado | 1560 | — | No |
| `bin/Test/SandBox.aspx` | Binario/herramienta/generado | 4392 | — | No |
| `bin/Test/Signal.aspx` | Binario/herramienta/generado | 1400 | — | No |
| `bin/Test/SMS.aspx` | Binario/herramienta/generado | 739 | — | No |
| `bin/Test/SVG/Landscape1b.svg` | Binario/herramienta/generado | 33262 | — | No |
| `bin/Test/SVG/svg test.html` | Binario/herramienta/generado | 6735 | — | No |
| `bin/Test/SVG/SVGTest.aspx` | Binario/herramienta/generado | 2435 | — | No |
| `bin/Test/SXP/SXP/SXP.aspx` | Binario/herramienta/generado | 2977 | — | No |
| `bin/Test/SXP/SXP/SXP.css` | Binario/herramienta/generado | 1049 | — | No |
| `bin/Test/SXP/SXP/SXP.css.map` | Binario/herramienta/generado | 572 | — | No |
| `bin/Test/SXP/SXP/SXP.less` | Binario/herramienta/generado | 1308 | — | No |
| `bin/Test/SXP/SXP/SXP.min.css` | Binario/herramienta/generado | 773 | — | No |
| `bin/Test/Test.aspx` | Binario/herramienta/generado | 6697 | — | No |
| `bin/Test/Text.aspx` | Binario/herramienta/generado | 1666 | — | No |
| `bin/TXP3MySQLDSI.dll` | Binario/herramienta/generado | 16384 | — | No |
| `bin/TXP3MySQLDSI.dll.config` | Binario/herramienta/generado | 2730 | — | No |
| `bin/TXP3MySQLDSI.pdb` | Binario/herramienta/generado | 52736 | — | No |
| `bin/TXP3SQLiteDSI.dll` | Binario/herramienta/generado | 8704 | — | No |
| `bin/TXP3SQLiteDSI.dll.config` | Binario/herramienta/generado | 701 | — | No |
| `bin/TXP3SQLiteDSI.pdb` | Binario/herramienta/generado | 38400 | — | No |
| `bin/Ubiety.Dns.Core.dll` | Binario/herramienta/generado | 55808 | — | No |
| `bin/WebActivatorEx.dll` | Binario/herramienta/generado | 10752 | — | No |
| `bin/WebGrease.dll` | Binario/herramienta/generado | 1276568 | — | No |
| `bin/x64/SQLite.Interop.dll` | Binario/herramienta/generado | 1784736 | — | No |
| `bin/x86/SQLite.Interop.dll` | Binario/herramienta/generado | 1392544 | — | No |
| `bin/XMLModelProvider/Templates/DynamicReports/Basic.rdlc` | Binario/herramienta/generado | 235424 | — | No |
| `bin/XMLModelProvider/Templates/DynamicReports/Default old.rdlc` | Binario/herramienta/generado | 241587 | — | No |
| `bin/XMLModelProvider/Templates/DynamicReports/Default.rdlc` | Binario/herramienta/generado | 235426 | — | No |
| `bin/XMLModelProvider/Templates/Environments/Generic/Workflows/Reusable/Dummy.txt` | Binario/herramienta/generado | 0 | — | No |
| `bin/ZstdNet.dll` | Binario/herramienta/generado | 28672 | — | No |
| `chessBk/Assets/candidate.png` | Respaldo/diagnóstico histórico | 10445 | — | No |
| `chessBk/Assets/candidate2.png` | Respaldo/diagnóstico histórico | 24773 | — | No |
| `chessBk/Assets/cross2.png` | Respaldo/diagnóstico histórico | 11293 | — | No |
| `chessBk/Assets/cross3.png` | Respaldo/diagnóstico histórico | 24180 | — | No |
| `chessBk/bk spanglish/Casilla.js` | Respaldo/diagnóstico histórico | 1718 | — | No |
| `chessBk/bk spanglish/Componente - copia (2).js` | Respaldo/diagnóstico histórico | 5612 | — | No |
| `chessBk/bk spanglish/Componente - copia.js` | Respaldo/diagnóstico histórico | 4687 | — | No |
| `chessBk/bk spanglish/Componente.js` | Respaldo/diagnóstico histórico | 5912 | — | No |
| `chessBk/bk spanglish/Juego.htm` | Respaldo/diagnóstico histórico | 3639 | — | No |
| `chessBk/bk spanglish/Jugador.js` | Respaldo/diagnóstico histórico | 3621 | — | No |
| `chessBk/bk spanglish/pieces/Bishop-black.png` | Respaldo/diagnóstico histórico | 7533 | — | No |
| `chessBk/bk spanglish/pieces/Bishop-white.png` | Respaldo/diagnóstico histórico | 8286 | — | No |
| `chessBk/bk spanglish/pieces/Bishop-white2.png` | Respaldo/diagnóstico histórico | 8004 | — | No |
| `chessBk/bk spanglish/pieces/King-black.png` | Respaldo/diagnóstico histórico | 7969 | — | No |
| `chessBk/bk spanglish/pieces/King-white.png` | Respaldo/diagnóstico histórico | 9807 | — | No |
| `chessBk/bk spanglish/pieces/King-white2.png` | Respaldo/diagnóstico histórico | 8633 | — | No |
| `chessBk/bk spanglish/pieces/Knight-black.png` | Respaldo/diagnóstico histórico | 7561 | — | No |
| `chessBk/bk spanglish/pieces/Knight-white.png` | Respaldo/diagnóstico histórico | 7217 | — | No |
| `chessBk/bk spanglish/pieces/Knight-white2.png` | Respaldo/diagnóstico histórico | 8305 | — | No |
| `chessBk/bk spanglish/pieces/Pawn-black.png` | Respaldo/diagnóstico histórico | 5181 | — | No |
| `chessBk/bk spanglish/pieces/Pawn-white.png` | Respaldo/diagnóstico histórico | 5653 | — | No |
| `chessBk/bk spanglish/pieces/Pawn-white2.png` | Respaldo/diagnóstico histórico | 5667 | — | No |
| `chessBk/bk spanglish/pieces/Queen-black.png` | Respaldo/diagnóstico histórico | 9161 | — | No |
| `chessBk/bk spanglish/pieces/Queen-white.png` | Respaldo/diagnóstico histórico | 9837 | — | No |
| `chessBk/bk spanglish/pieces/Rook-black.png` | Respaldo/diagnóstico histórico | 6933 | — | No |
| `chessBk/bk spanglish/pieces/Rook-white.png` | Respaldo/diagnóstico histórico | 7964 | — | No |
| `chessBk/bk spanglish/pieces/Rook-white2.png` | Respaldo/diagnóstico histórico | 7782 | — | No |
| `chessBk/bk spanglish/pieces2/horse.png` | Respaldo/diagnóstico histórico | 7217 | — | No |
| `chessBk/bk spanglish/Pieza.js` | Respaldo/diagnóstico histórico | 1825 | — | No |
| `chessBk/bk spanglish/piezas/Alfil-blanco.png` | Respaldo/diagnóstico histórico | 8004 | — | No |
| `chessBk/bk spanglish/piezas/Alfil-negro.png` | Respaldo/diagnóstico histórico | 7533 | — | No |
| `chessBk/bk spanglish/piezas/Caballo-blanco.png` | Respaldo/diagnóstico histórico | 8305 | — | No |
| `chessBk/bk spanglish/piezas/Caballo-negro.png` | Respaldo/diagnóstico histórico | 7561 | — | No |
| `chessBk/bk spanglish/piezas/Peon-blanco.png` | Respaldo/diagnóstico histórico | 5667 | — | No |
| `chessBk/bk spanglish/piezas/Peon-negro.png` | Respaldo/diagnóstico histórico | 5181 | — | No |
| `chessBk/bk spanglish/piezas/Reina-blanco.png` | Respaldo/diagnóstico histórico | 10615 | — | No |
| `chessBk/bk spanglish/piezas/Reina-negro.png` | Respaldo/diagnóstico histórico | 9161 | — | No |
| `chessBk/bk spanglish/piezas/Rey-blanco.png` | Respaldo/diagnóstico histórico | 8633 | — | No |
| `chessBk/bk spanglish/piezas/Rey-negro.png` | Respaldo/diagnóstico histórico | 7969 | — | No |
| `chessBk/bk spanglish/piezas/Torre-blanco.png` | Respaldo/diagnóstico histórico | 7782 | — | No |
| `chessBk/bk spanglish/piezas/Torre-negro.png` | Respaldo/diagnóstico histórico | 6933 | — | No |
| `chessBk/Board.js` | Respaldo/diagnóstico histórico | 11239 | — | No |
| `chessBk/BoardThemes/Grass/Bg/GrassBoard.webp` | Respaldo/diagnóstico histórico | 187084 | — | No |
| `chessBk/BoardThemes/Sand/Bg/SandBoard.jpg` | Respaldo/diagnóstico histórico | 459056 | — | No |
| `chessBk/BoardThemes/Snow/Bg/snow1.jpg` | Respaldo/diagnóstico histórico | 60310 | — | No |
| `chessBk/BorderThemes/Desert/bg/desert1.png` | Respaldo/diagnóstico histórico | 2373581 | — | No |
| `chessBk/BorderThemes/Forest/bg/forest1.png` | Respaldo/diagnóstico histórico | 2760712 | — | No |
| `chessBk/BorderThemes/Ice/bg/ice1.png` | Respaldo/diagnóstico histórico | 2511213 | — | No |
| `chessBk/BorderThemes/Mountains/Bg/BorderMountains.png` | Respaldo/diagnóstico histórico | 6452562 | — | No |
| `chessBk/Game - copia.htm` | Respaldo/diagnóstico histórico | 7811 | — | No |
| `chessBk/Game.htm` | Respaldo/diagnóstico histórico | 9439 | — | No |
| `chessBk/Global.js` | Respaldo/diagnóstico histórico | 1928 | — | No |
| `chessBk/Piece.js` | Respaldo/diagnóstico histórico | 9692 | — | No |
| `chessBk/PieceThemes/Classic/black/Bishop/Bishop.png` | Respaldo/diagnóstico histórico | 7533 | — | No |
| `chessBk/PieceThemes/Classic/black/King/King.png` | Respaldo/diagnóstico histórico | 7969 | — | No |
| `chessBk/PieceThemes/Classic/black/Knight/Knight.png` | Respaldo/diagnóstico histórico | 7561 | — | No |
| `chessBk/PieceThemes/Classic/black/Pawn/Pawn.png` | Respaldo/diagnóstico histórico | 5181 | — | No |
| `chessBk/PieceThemes/Classic/black/Queen/Queen.png` | Respaldo/diagnóstico histórico | 9161 | — | No |
| `chessBk/PieceThemes/Classic/black/Rook/Rook.png` | Respaldo/diagnóstico histórico | 6933 | — | No |
| `chessBk/PieceThemes/Classic/white/Bishop/Bishop.png` | Respaldo/diagnóstico histórico | 8004 | — | No |
| `chessBk/PieceThemes/Classic/white/King/King.png` | Respaldo/diagnóstico histórico | 8633 | — | No |
| `chessBk/PieceThemes/Classic/white/Knight/Knight.png` | Respaldo/diagnóstico histórico | 8305 | — | No |
| `chessBk/PieceThemes/Classic/white/Pawn/Pawn.png` | Respaldo/diagnóstico histórico | 5667 | — | No |
| `chessBk/PieceThemes/Classic/white/Queen/Queen.png` | Respaldo/diagnóstico histórico | 10615 | — | No |
| `chessBk/PieceThemes/Classic/white/Rook/Rook.png` | Respaldo/diagnóstico histórico | 7782 | — | No |
| `chessBk/PieceThemes/Cristal/black/Bishop/Bishop.png` | Respaldo/diagnóstico histórico | 120286 | — | No |
| `chessBk/PieceThemes/Cristal/black/King/king.png` | Respaldo/diagnóstico histórico | 135928 | — | No |
| `chessBk/PieceThemes/Cristal/black/Knight/Knight.png` | Respaldo/diagnóstico histórico | 151361 | — | No |
| `chessBk/PieceThemes/Cristal/black/Pawn/Pawn.png` | Respaldo/diagnóstico histórico | 149666 | — | No |
| `chessBk/PieceThemes/Cristal/black/Queen/Queen.png` | Respaldo/diagnóstico histórico | 149774 | — | No |
| `chessBk/PieceThemes/Cristal/black/Rook/Rook.png` | Respaldo/diagnóstico histórico | 130400 | — | No |
| `chessBk/PieceThemes/Cristal/white/Bishop/Bishop.png` | Respaldo/diagnóstico histórico | 120286 | — | No |
| `chessBk/PieceThemes/Cristal/white/King/king.png` | Respaldo/diagnóstico histórico | 135928 | — | No |
| `chessBk/PieceThemes/Cristal/white/Knight/Knight.png` | Respaldo/diagnóstico histórico | 151361 | — | No |
| `chessBk/PieceThemes/Cristal/white/Pawn/Pawn.png` | Respaldo/diagnóstico histórico | 149666 | — | No |
| `chessBk/PieceThemes/Cristal/white/Queen/Queen.png` | Respaldo/diagnóstico histórico | 149774 | — | No |
| `chessBk/PieceThemes/Cristal/white/Rook/Rook.png` | Respaldo/diagnóstico histórico | 130400 | — | No |
| `chessBk/PieceThemes/Marble/black/Bishop/Bishop.png` | Respaldo/diagnóstico histórico | 127470 | — | No |
| `chessBk/PieceThemes/Marble/black/King/King.png` | Respaldo/diagnóstico histórico | 148945 | — | No |
| `chessBk/PieceThemes/Marble/black/Knight/Knight.png` | Respaldo/diagnóstico histórico | 148012 | — | No |
| `chessBk/PieceThemes/Marble/black/Pawn/Pawn.png` | Respaldo/diagnóstico histórico | 109995 | — | No |
| `chessBk/PieceThemes/Marble/black/Queen/Queen.png` | Respaldo/diagnóstico histórico | 147968 | — | No |
| `chessBk/PieceThemes/Marble/black/Rook/rook.png` | Respaldo/diagnóstico histórico | 135698 | — | No |
| `chessBk/PieceThemes/Marble/white/Bishop/Bishop.png` | Respaldo/diagnóstico histórico | 127470 | — | No |
| `chessBk/PieceThemes/Marble/white/King/King.png` | Respaldo/diagnóstico histórico | 148945 | — | No |
| `chessBk/PieceThemes/Marble/white/Knight/Knight.png` | Respaldo/diagnóstico histórico | 148012 | — | No |
| `chessBk/PieceThemes/Marble/white/Pawn/Pawn.png` | Respaldo/diagnóstico histórico | 109995 | — | No |
| `chessBk/PieceThemes/Marble/white/Queen/Queen.png` | Respaldo/diagnóstico histórico | 147968 | — | No |
| `chessBk/PieceThemes/Marble/white/Rook/rook.png` | Respaldo/diagnóstico histórico | 135698 | — | No |
| `chessBk/PieceThemes/Realistic/black/Bishop/Bishop.png` | Respaldo/diagnóstico histórico | 8286 | — | No |
| `chessBk/PieceThemes/Realistic/black/King/King.png` | Respaldo/diagnóstico histórico | 9807 | — | No |
| `chessBk/PieceThemes/Realistic/black/Knight/Knight.png` | Respaldo/diagnóstico histórico | 7217 | — | No |
| `chessBk/PieceThemes/Realistic/black/Pawn/Pawn.png` | Respaldo/diagnóstico histórico | 5653 | — | No |
| `chessBk/PieceThemes/Realistic/black/Queen/Queen.png` | Respaldo/diagnóstico histórico | 9837 | — | No |
| `chessBk/PieceThemes/Realistic/black/Rook/Rook.png` | Respaldo/diagnóstico histórico | 7964 | — | No |
| `chessBk/PieceThemes/Realistic/white/Bishop/Bishop.png` | Respaldo/diagnóstico histórico | 8286 | — | No |
| `chessBk/PieceThemes/Realistic/white/King/King.png` | Respaldo/diagnóstico histórico | 9807 | — | No |
| `chessBk/PieceThemes/Realistic/white/Knight/Knight.png` | Respaldo/diagnóstico histórico | 7217 | — | No |
| `chessBk/PieceThemes/Realistic/white/Pawn/Pawn.png` | Respaldo/diagnóstico histórico | 5653 | — | No |
| `chessBk/PieceThemes/Realistic/white/Queen/Queen.png` | Respaldo/diagnóstico histórico | 9837 | — | No |
| `chessBk/PieceThemes/Realistic/white/Rook/Rook.png` | Respaldo/diagnóstico histórico | 7964 | — | No |
| `chessBk/PieceThemes/Wood/black/Bishop/Bishop.png` | Respaldo/diagnóstico histórico | 96491 | — | No |
| `chessBk/PieceThemes/Wood/black/King/King.png` | Respaldo/diagnóstico histórico | 104626 | — | No |
| `chessBk/PieceThemes/Wood/black/Knight/Knight.png` | Respaldo/diagnóstico histórico | 121307 | — | No |
| `chessBk/PieceThemes/Wood/black/Pawn/Pawn.png` | Respaldo/diagnóstico histórico | 90221 | — | No |
| `chessBk/PieceThemes/Wood/black/Queen/Queen.png` | Respaldo/diagnóstico histórico | 97586 | — | No |
| `chessBk/PieceThemes/Wood/black/Rook/Rook.png` | Respaldo/diagnóstico histórico | 101983 | — | No |
| `chessBk/PieceThemes/Wood/white/Bishop/Bishop.png` | Respaldo/diagnóstico histórico | 96491 | — | No |
| `chessBk/PieceThemes/Wood/white/King/King.png` | Respaldo/diagnóstico histórico | 104626 | — | No |
| `chessBk/PieceThemes/Wood/white/Knight/Knight.png` | Respaldo/diagnóstico histórico | 121307 | — | No |
| `chessBk/PieceThemes/Wood/white/Pawn/Pawn.png` | Respaldo/diagnóstico histórico | 90221 | — | No |
| `chessBk/PieceThemes/Wood/white/Queen/Queen.png` | Respaldo/diagnóstico histórico | 97586 | — | No |
| `chessBk/PieceThemes/Wood/white/Rook/Rook.png` | Respaldo/diagnóstico histórico | 101983 | — | No |
| `chessBk/Player.js` | Respaldo/diagnóstico histórico | 9476 | — | No |
| `chessBk/Square.js` | Respaldo/diagnóstico histórico | 3435 | — | No |
| `chessBk/Utils.js` | Respaldo/diagnóstico histórico | 563 | — | No |
| `Config/Model/Browse/BrowActionFields.aspx` | Distribución activa/configuración/documentación | 5595 | 104 | No |
| `Config/Model/Browse/BrowActionMessages.aspx` | Distribución activa/configuración/documentación | 5341 | 101 | No |
| `Config/Model/Browse/BrowActions.aspx` | Distribución activa/configuración/documentación | 6871 | 123 | No |
| `Config/Model/Browse/BrowColumns.aspx` | Distribución activa/configuración/documentación | 12752 | 210 | No |
| `Config/Model/Browse/BrowColValues.aspx` | Distribución activa/configuración/documentación | 6778 | 122 | No |
| `Config/Model/Browse/BrowFieldStates.aspx` | Distribución activa/configuración/documentación | 5208 | 100 | No |
| `Config/Model/Browse/BrowFilterViews.aspx` | Distribución activa/configuración/documentación | 5511 | 104 | No |
| `Config/Model/Browse/BrowFormRules.aspx` | Distribución activa/configuración/documentación | 5248 | 100 | No |
| `Config/Model/Browse/BrowLinks.aspx` | Distribución activa/configuración/documentación | 7439 | 133 | No |
| `Config/Model/Browse/BrowSearchFields.aspx` | Distribución activa/configuración/documentación | 6036 | 110 | No |
| `Config/Model/Browse/BrowSections.aspx` | Distribución activa/configuración/documentación | 15664 | 274 | No |
| `Config/Model/Browse/BrowTables.aspx` | Distribución activa/configuración/documentación | 14440 | 240 | No |
| `Config/Model/Design/ManageStates.aspx` | Distribución activa/configuración/documentación | 9869 | 251 | No |
| `Config/Model/Edit/EditAction.aspx` | Distribución activa/configuración/documentación | 17331 | 276 | No |
| `Config/Model/Edit/EditActionField.aspx` | Distribución activa/configuración/documentación | 10160 | 165 | No |
| `Config/Model/Edit/EditActionMessage.aspx` | Distribución activa/configuración/documentación | 8044 | 136 | No |
| `Config/Model/Edit/EditColumn.aspx` | Distribución activa/configuración/documentación | 48816 | 740 | No |
| `Config/Model/Edit/EditColValue.aspx` | Distribución activa/configuración/documentación | 5239 | 95 | No |
| `Config/Model/Edit/EditEnv.aspx` | Distribución activa/configuración/documentación | 9809 | 157 | No |
| `Config/Model/Edit/EditFieldState.aspx` | Distribución activa/configuración/documentación | 5096 | 87 | No |
| `Config/Model/Edit/EditFilterView.aspx` | Distribución activa/configuración/documentación | 7604 | 123 | No |
| `Config/Model/Edit/EditFormRule.aspx` | Distribución activa/configuración/documentación | 5423 | 91 | No |
| `Config/Model/Edit/EditLayout.aspx` | Distribución activa/configuración/documentación | 32047 | 867 | No |
| `Config/Model/Edit/EditLink.aspx` | Distribución activa/configuración/documentación | 15356 | 248 | No |
| `Config/Model/Edit/EditSearchField.aspx` | Distribución activa/configuración/documentación | 9759 | 161 | No |
| `Config/Model/Edit/EditTable.aspx` | Distribución activa/configuración/documentación | 46069 | 718 | No |
| `Config/Model2/Base/BrowseBase.Master` | Distribución activa/configuración/documentación | 556 | 20 | No |
| `Config/Model2/Base/Environment.master` | Distribución activa/configuración/documentación | 4937 | 79 | No |
| `Config/Model2/Base/TopLevel.Master` | Distribución activa/configuración/documentación | 1230 | 32 | No |
| `Config/Model2/Test/Test.aspx` | Distribución activa/configuración/documentación | 313 | 4 | No |
| `Config/Model2/Workflow/WorkflowEditor.aspx` | Distribución activa/configuración/documentación | 31575 | 758 | No |
| `Config/Security/AccessConfig.aspx` | Distribución activa/configuración/documentación | 3118 | 66 | No |
| `Config/Security/AccessConfig2.aspx` | Distribución activa/configuración/documentación | 13612 | 318 | No |
| `Config/Security/AccessConfig2.css` | Distribución activa/configuración/documentación | 4553 | 229 | No |
| `Config/Security/AccessConfig2.less` | Distribución activa/configuración/documentación | 5556 | 293 | No |
| `Config/Security/AccessConfig2.min.css` | Distribución activa/configuración/documentación | 3745 | 1 | No |
| `Config/Security/EnvironmentParameters.aspx` | Distribución activa/configuración/documentación | 8706 | 280 | No |
| `Config/Security/McpTokens.aspx` | Distribución activa/configuración/documentación | 5293 | 88 | No |
| `Config/Synch/EnvRepository.aspx` | Distribución activa/configuración/documentación | 60203 | 1563 | No |
| `Config/Synch/EnvSynch.aspx` | Distribución activa/configuración/documentación | 1596 | 37 | No |
| `Core/Blank.aspx` | Distribución activa/configuración/documentación | 450 | 16 | No |
| `Core/EnvSel/EnvSel.aspx` | Distribución activa/configuración/documentación | 9792 | 179 | No |
| `Core/ErrorPage.aspx` | Distribución activa/configuración/documentación | 4891 | 93 | No |
| `Core/File.aspx` | Distribución activa/configuración/documentación | 529 | 19 | No |
| `Core/Login/Login.aspx` | Distribución activa/configuración/documentación | 5061 | 90 | No |
| `Core/Login/PassChange.aspx` | Distribución activa/configuración/documentación | 3559 | 80 | No |
| `Core/Login/TemplexLogin.ashx` | Distribución activa/configuración/documentación | 73 | 1 | No |
| `Core/Main.aspx` | Distribución activa/configuración/documentación | 14719 | 213 | No |
| `Core/SessionFinished.aspx` | Distribución activa/configuración/documentación | 3640 | 98 | No |
| `Core/StartPage.aspx` | Distribución activa/configuración/documentación | 351 | 16 | No |
| `Core/XWF.aspx` | Distribución activa/configuración/documentación | 649 | 21 | No |
| `cs.config` | Distribución activa/configuración/documentación | 797 | 6 | No |
| `Custom/Ejercicios/ej-classroom-20260505-160309.txt` | Distribución activa/configuración/documentación | 155 | 9 | No |
| `Custom/Ejercicios/ej-classroom-20260505-163625.txt` | Distribución activa/configuración/documentación | 155 | 9 | No |
| `Custom/Ejercicios/ej-classroom-20260505-163649.txt` | Distribución activa/configuración/documentación | 155 | 9 | No |
| `Custom/Ejercicios/ej-classroom-20260511-125606.txt` | Distribución activa/configuración/documentación | 149 | 9 | No |
| `Custom/Ejercicios/ej-classroom-20260511-131642.txt` | Distribución activa/configuración/documentación | 137 | 9 | No |
| `Custom/Ejercicios/ej-classroom-20260511-131736.txt` | Distribución activa/configuración/documentación | 137 | 9 | No |
| `Custom/Ejercicios/ej-classroom-20260511-132346.txt` | Distribución activa/configuración/documentación | 146 | 9 | No |
| `Custom/Ejercicios/ej-classroom-20260511-132745.txt` | Distribución activa/configuración/documentación | 137 | 9 | No |
| `Custom/Ejercicios/ej-classroom-20260511-133009.txt` | Distribución activa/configuración/documentación | 137 | 9 | No |
| `Custom/Ejercicios/ej-classroom-20260511-133200.txt` | Distribución activa/configuración/documentación | 137 | 9 | No |
| `Custom/Ejercicios/ej-classroom-20260511-133445.txt` | Distribución activa/configuración/documentación | 137 | 9 | No |
| `Custom/Ejercicios/ej-classroom-20260511-133627.txt` | Distribución activa/configuración/documentación | 137 | 9 | No |
| `Custom/Ejercicios/ej-classroom-20260511-133825.txt` | Distribución activa/configuración/documentación | 137 | 9 | No |
| `Custom/Ejercicios/ej-classroom-20260511-134153.txt` | Distribución activa/configuración/documentación | 137 | 9 | No |
| `Custom/Ejercicios/ej-classroom-20260511-134338.txt` | Distribución activa/configuración/documentación | 137 | 9 | No |
| `Custom/Ejercicios/ej-classroom-20260511-134755.txt` | Distribución activa/configuración/documentación | 137 | 9 | No |
| `Custom/Ejercicios/ej-classroom-20260511-135029.txt` | Distribución activa/configuración/documentación | 137 | 9 | No |
| `Custom/Ejercicios/ej-classroom-20260511-141958.txt` | Distribución activa/configuración/documentación | 155 | 9 | No |
| `Custom/Ejercicios/ej-classroom-20260511-142012.txt` | Distribución activa/configuración/documentación | 155 | 9 | No |
| `Custom/Ejercicios/ej-classroom-20260511-142034.txt` | Distribución activa/configuración/documentación | 155 | 9 | No |
| `Custom/Ejercicios/ej-classroom-20260511-142141.txt` | Distribución activa/configuración/documentación | 140 | 9 | No |
| `Custom/Ejercicios/ej-classroom-20260511-142603.txt` | Distribución activa/configuración/documentación | 155 | 9 | No |
| `Custom/Ejercicios/ej-classroom-20260511-143055.txt` | Distribución activa/configuración/documentación | 155 | 9 | No |
| `Custom/Ejercicios/ej-classroom-20260511-143840.txt` | Distribución activa/configuración/documentación | 155 | 9 | No |
| `Custom/Ejercicios/ej-classroom-20260513-235412.txt` | Distribución activa/configuración/documentación | 155 | 9 | No |
| `Custom/Ejercicios/ej-classroom-20260513-235926.txt` | Distribución activa/configuración/documentación | 155 | 9 | No |
| `Custom/Ejercicios/ej-classroom-20260514-000433.txt` | Distribución activa/configuración/documentación | 155 | 9 | No |
| `Custom/Ejercicios/ej-classroom-20260514-155206.txt` | Distribución activa/configuración/documentación | 155 | 9 | No |
| `Custom/Ejercicios/ej-classroom-20260514-155238.txt` | Distribución activa/configuración/documentación | 155 | 9 | No |
| `Custom/Ejercicios/ej-classroom-20260514-155323.txt` | Distribución activa/configuración/documentación | 155 | 9 | No |
| `Custom/Ejercicios/ej-classroom-20260514-155529.txt` | Distribución activa/configuración/documentación | 155 | 9 | No |
| `Custom/Ejercicios/ej-classroom-20260514-155629.txt` | Distribución activa/configuración/documentación | 155 | 9 | No |
| `Custom/Ejercicios/ej-classroom-20260514-155800.txt` | Distribución activa/configuración/documentación | 155 | 9 | No |
| `Custom/Ejercicios/ej-classroom-20260514-160105.txt` | Distribución activa/configuración/documentación | 155 | 9 | No |
| `Custom/Ejercicios/ej-classroom-20260514-160913.txt` | Distribución activa/configuración/documentación | 155 | 9 | No |
| `Custom/Ejercicios/ej-classroom-20260515-144910.txt` | Distribución activa/configuración/documentación | 149 | 9 | No |
| `Custom/Ejercicios/ej-classroom-20260515-145516.txt` | Distribución activa/configuración/documentación | 241 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260515-145745.txt` | Distribución activa/configuración/documentación | 238 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260515-154645.txt` | Distribución activa/configuración/documentación | 238 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260515-160310.txt` | Distribución activa/configuración/documentación | 238 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260515-160503.txt` | Distribución activa/configuración/documentación | 238 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260515-160653.txt` | Distribución activa/configuración/documentación | 238 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260515-160820.txt` | Distribución activa/configuración/documentación | 238 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260515-160843.txt` | Distribución activa/configuración/documentación | 238 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260515-160908.txt` | Distribución activa/configuración/documentación | 238 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260515-161101.txt` | Distribución activa/configuración/documentación | 238 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260515-161352.txt` | Distribución activa/configuración/documentación | 238 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260515-233835.txt` | Distribución activa/configuración/documentación | 238 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260515-235117.txt` | Distribución activa/configuración/documentación | 238 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260515-235321.txt` | Distribución activa/configuración/documentación | 238 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260516-000724.txt` | Distribución activa/configuración/documentación | 238 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260516-002430.txt` | Distribución activa/configuración/documentación | 238 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260518-123749.txt` | Distribución activa/configuración/documentación | 238 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260518-123943.txt` | Distribución activa/configuración/documentación | 238 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260518-124112.txt` | Distribución activa/configuración/documentación | 238 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260518-125609.txt` | Distribución activa/configuración/documentación | 238 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260518-131506.txt` | Distribución activa/configuración/documentación | 238 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260518-132511.txt` | Distribución activa/configuración/documentación | 238 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260518-133421.txt` | Distribución activa/configuración/documentación | 238 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260518-135506.txt` | Distribución activa/configuración/documentación | 238 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260518-140650.txt` | Distribución activa/configuración/documentación | 238 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260518-140815.txt` | Distribución activa/configuración/documentación | 238 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260518-141011.txt` | Distribución activa/configuración/documentación | 238 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260518-141107.txt` | Distribución activa/configuración/documentación | 238 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260518-155417.txt` | Distribución activa/configuración/documentación | 238 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260519-075746.txt` | Distribución activa/configuración/documentación | 238 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260519-080855.txt` | Distribución activa/configuración/documentación | 218 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260519-081045.txt` | Distribución activa/configuración/documentación | 218 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260519-081235.txt` | Distribución activa/configuración/documentación | 238 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260519-082303.txt` | Distribución activa/configuración/documentación | 238 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260519-101722.txt` | Distribución activa/configuración/documentación | 227 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260519-101845.txt` | Distribución activa/configuración/documentación | 227 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260519-104552.txt` | Distribución activa/configuración/documentación | 227 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260519-104846.txt` | Distribución activa/configuración/documentación | 238 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260519-162031.txt` | Distribución activa/configuración/documentación | 238 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260519-162222.txt` | Distribución activa/configuración/documentación | 205 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260525-155603.txt` | Distribución activa/configuración/documentación | 218 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260525-155640.txt` | Distribución activa/configuración/documentación | 227 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260525-155726.txt` | Distribución activa/configuración/documentación | 218 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260525-162038.txt` | Distribución activa/configuración/documentación | 227 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260525-162101.txt` | Distribución activa/configuración/documentación | 218 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260525-162704.txt` | Distribución activa/configuración/documentación | 218 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260527-081644.txt` | Distribución activa/configuración/documentación | 228 | 11 | No |
| `Custom/Ejercicios/ej-classroom-20260527-081909.txt` | Distribución activa/configuración/documentación | 218 | 11 | No |
| `Custom/Stockfish/CHANGELOG.md` | Distribución activa/configuración/documentación | 1064 | 32 | No |
| `Custom/Stockfish/chess.min.js` | Distribución activa/configuración/documentación | 15552 | 6 | No |
| `Custom/Stockfish/css/chessboard-1.0.0.css` | Distribución activa/configuración/documentación | 978 | 54 | No |
| `Custom/Stockfish/css/chessboard-1.0.0.min.css` | Distribución activa/configuración/documentación | 718 | 2 | No |
| `Custom/Stockfish/img/chesspieces/wikipedia/bB.png` | Distribución activa/configuración/documentación | 1405 | — | No |
| `Custom/Stockfish/img/chesspieces/wikipedia/bK.png` | Distribución activa/configuración/documentación | 3009 | — | No |
| `Custom/Stockfish/img/chesspieces/wikipedia/bN.png` | Distribución activa/configuración/documentación | 1875 | — | No |
| `Custom/Stockfish/img/chesspieces/wikipedia/bP.png` | Distribución activa/configuración/documentación | 777 | — | No |
| `Custom/Stockfish/img/chesspieces/wikipedia/bQ.png` | Distribución activa/configuración/documentación | 2648 | — | No |
| `Custom/Stockfish/img/chesspieces/wikipedia/bR.png` | Distribución activa/configuración/documentación | 748 | — | No |
| `Custom/Stockfish/img/chesspieces/wikipedia/wB.png` | Distribución activa/configuración/documentación | 2374 | — | No |
| `Custom/Stockfish/img/chesspieces/wikipedia/wK.png` | Distribución activa/configuración/documentación | 2823 | — | No |
| `Custom/Stockfish/img/chesspieces/wikipedia/wN.png` | Distribución activa/configuración/documentación | 2388 | — | No |
| `Custom/Stockfish/img/chesspieces/wikipedia/wP.png` | Distribución activa/configuración/documentación | 1571 | — | No |
| `Custom/Stockfish/img/chesspieces/wikipedia/wQ.png` | Distribución activa/configuración/documentación | 3812 | — | No |
| `Custom/Stockfish/img/chesspieces/wikipedia/wR.png` | Distribución activa/configuración/documentación | 1097 | — | No |
| `Custom/Stockfish/js/chessboard-1.0.0.js` | Distribución activa/configuración/documentación | 53836 | 1817 | No |
| `Custom/Stockfish/js/chessboard-1.0.0.min.js` | Distribución activa/configuración/documentación | 14470 | 2 | No |
| `Custom/Stockfish/LICENSE.md` | Distribución activa/configuración/documentación | 1052 | 20 | No |
| `Custom/Stockfish/package.json` | Distribución activa/configuración/documentación | 774 | 29 | No |
| `Custom/Stockfish/README.md` | Distribución activa/configuración/documentación | 2605 | 82 | No |
| `Custom/Stockfish/stockfish.js` | Distribución activa/configuración/documentación | 1579948 | 48 | No |
| `Custom/Stockfish/stockfish.min._V_NC152403.js` | Distribución activa/configuración/documentación | 1591223 | 1 | No |
| `Custom/Stockfish/stockfish.min._V_NC161458.js` | Distribución activa/configuración/documentación | 1591223 | 1 | No |
| `Custom/Stockfish/stockfish.min.js` | Distribución activa/configuración/documentación | 1591223 | 1 | No |
| `Custom/Stockfish/stockfish.wasm` | Distribución activa/configuración/documentación | 558861 | — | No |
| `Custom/Stockfish/stockfish.wasm.js` | Distribución activa/configuración/documentación | 96597 | 16 | No |
| `Custom/Stockfish/stockfish.wasm.min.js` | Distribución activa/configuración/documentación | 95455 | 1 | No |
| `Custom/Stockfish/testStockfish.html` | Distribución activa/configuración/documentación | 1313 | 41 | No |
| `Custom/Stockfish/testStockfish2.html` | Distribución activa/configuración/documentación | 1138 | 36 | No |
| `Custom/Stockfish/testStockfish3.html` | Distribución activa/configuración/documentación | 4073 | 118 | No |
| `Custom/Stockfish/testStockfish4.html` | Distribución activa/configuración/documentación | 6276 | 171 | No |
| `Custom/Test/2026-03-31 23-01-41_DataMP.json` | Distribución activa/configuración/documentación | 229 | 1 | No |
| `Custom/Test/2026-03-31 23-01-41_NormalizarEvento.json` | Distribución activa/configuración/documentación | 63 | 1 | No |
| `Custom/Test/2026-03-31 23-01-42_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 1583 | 1 | No |
| `Custom/Test/2026-03-31 23-01-45_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-03-31 23-01-45_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-03-31 23-01-45_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-03-31 23-03-16_DataMP.json` | Distribución activa/configuración/documentación | 221 | 1 | No |
| `Custom/Test/2026-03-31 23-03-16_DebugPreInsert.json` | Distribución activa/configuración/documentación | 1664 | 1 | No |
| `Custom/Test/2026-03-31 23-03-16_NormalizarAlumnoInscripcion.json` | Distribución activa/configuración/documentación | 71 | 1 | No |
| `Custom/Test/2026-03-31 23-03-16_NormalizarCobranzaSuscripcionExistente.json` | Distribución activa/configuración/documentación | 64 | 1 | No |
| `Custom/Test/2026-03-31 23-03-16_NormalizarEvento.json` | Distribución activa/configuración/documentación | 41 | 1 | No |
| `Custom/Test/2026-03-31 23-03-16_NormalizarInscripcionPagoSuscripcion.json` | Distribución activa/configuración/documentación | 217 | 1 | No |
| `Custom/Test/2026-03-31 23-03-16_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 950 | 1 | No |
| `Custom/Test/2026-03-31 23-03-31_DataMP.json` | Distribución activa/configuración/documentación | 221 | 1 | No |
| `Custom/Test/2026-03-31 23-03-31_DebugPreInsert.json` | Distribución activa/configuración/documentación | 1666 | 1 | No |
| `Custom/Test/2026-03-31 23-03-31_NormalizarAlumnoInscripcion.json` | Distribución activa/configuración/documentación | 71 | 1 | No |
| `Custom/Test/2026-03-31 23-03-31_NormalizarCobranzaSuscripcionExistente.json` | Distribución activa/configuración/documentación | 66 | 1 | No |
| `Custom/Test/2026-03-31 23-03-31_NormalizarEvento.json` | Distribución activa/configuración/documentación | 41 | 1 | No |
| `Custom/Test/2026-03-31 23-03-31_NormalizarInscripcionPagoSuscripcion.json` | Distribución activa/configuración/documentación | 217 | 1 | No |
| `Custom/Test/2026-03-31 23-03-31_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 950 | 1 | No |
| `Custom/Test/2026-04-01 09-16-38_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-04-01 09-16-38_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-04-01 09-16-38_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-04-01 09-16-52_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-04-01 09-16-52_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-04-01 09-16-52_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-04-01 09-18-34_DataMP.json` | Distribución activa/configuración/documentación | 221 | 1 | No |
| `Custom/Test/2026-04-01 09-18-34_DebugPreInsert.json` | Distribución activa/configuración/documentación | 1664 | 1 | No |
| `Custom/Test/2026-04-01 09-18-34_NormalizarAlumnoInscripcion.json` | Distribución activa/configuración/documentación | 71 | 1 | No |
| `Custom/Test/2026-04-01 09-18-34_NormalizarCobranzaSuscripcionExistente.json` | Distribución activa/configuración/documentación | 66 | 1 | No |
| `Custom/Test/2026-04-01 09-18-34_NormalizarEvento.json` | Distribución activa/configuración/documentación | 41 | 1 | No |
| `Custom/Test/2026-04-01 09-18-34_NormalizarInscripcionPagoSuscripcion.json` | Distribución activa/configuración/documentación | 217 | 1 | No |
| `Custom/Test/2026-04-01 09-18-34_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 948 | 1 | No |
| `Custom/Test/2026-04-01 09-18-46_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-04-01 09-18-46_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-04-01 09-18-46_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-04-01 23-20-18_DataMP.json` | Distribución activa/configuración/documentación | 221 | 1 | No |
| `Custom/Test/2026-04-01 23-20-18_NormalizarEvento.json` | Distribución activa/configuración/documentación | 41 | 1 | No |
| `Custom/Test/2026-04-01 23-20-19_DebugPreInsert.json` | Distribución activa/configuración/documentación | 1664 | 1 | No |
| `Custom/Test/2026-04-01 23-20-19_NormalizarAlumnoInscripcion.json` | Distribución activa/configuración/documentación | 71 | 1 | No |
| `Custom/Test/2026-04-01 23-20-19_NormalizarCobranzaSuscripcionExistente.json` | Distribución activa/configuración/documentación | 64 | 1 | No |
| `Custom/Test/2026-04-01 23-20-19_NormalizarInscripcionPagoSuscripcion.json` | Distribución activa/configuración/documentación | 217 | 1 | No |
| `Custom/Test/2026-04-01 23-20-19_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 950 | 1 | No |
| `Custom/Test/2026-04-01 23-22-25_DataMP.json` | Distribución activa/configuración/documentación | 229 | 1 | No |
| `Custom/Test/2026-04-01 23-22-26_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-04-01 23-22-26_NormalizarEvento.json` | Distribución activa/configuración/documentación | 63 | 1 | No |
| `Custom/Test/2026-04-01 23-22-26_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 1583 | 1 | No |
| `Custom/Test/2026-04-02 23-01-37_DataMP.json` | Distribución activa/configuración/documentación | 229 | 1 | No |
| `Custom/Test/2026-04-02 23-01-37_NormalizarEvento.json` | Distribución activa/configuración/documentación | 63 | 1 | No |
| `Custom/Test/2026-04-02 23-01-38_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-04-02 23-01-38_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 1583 | 1 | No |
| `Custom/Test/2026-04-02 23-01-39_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-04-02 23-01-39_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-04-02 23-03-10_DataMP.json` | Distribución activa/configuración/documentación | 221 | 1 | No |
| `Custom/Test/2026-04-02 23-03-10_DebugPreInsert.json` | Distribución activa/configuración/documentación | 1664 | 1 | No |
| `Custom/Test/2026-04-02 23-03-10_NormalizarAlumnoInscripcion.json` | Distribución activa/configuración/documentación | 71 | 1 | No |
| `Custom/Test/2026-04-02 23-03-10_NormalizarCobranzaSuscripcionExistente.json` | Distribución activa/configuración/documentación | 64 | 1 | No |
| `Custom/Test/2026-04-02 23-03-10_NormalizarEvento.json` | Distribución activa/configuración/documentación | 41 | 1 | No |
| `Custom/Test/2026-04-02 23-03-10_NormalizarInscripcionPagoSuscripcion.json` | Distribución activa/configuración/documentación | 217 | 1 | No |
| `Custom/Test/2026-04-02 23-03-10_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 950 | 1 | No |
| `Custom/Test/2026-04-02 23-03-19_DataMP.json` | Distribución activa/configuración/documentación | 221 | 1 | No |
| `Custom/Test/2026-04-02 23-03-19_DebugPreInsert.json` | Distribución activa/configuración/documentación | 1666 | 1 | No |
| `Custom/Test/2026-04-02 23-03-19_NormalizarAlumnoInscripcion.json` | Distribución activa/configuración/documentación | 71 | 1 | No |
| `Custom/Test/2026-04-02 23-03-19_NormalizarCobranzaSuscripcionExistente.json` | Distribución activa/configuración/documentación | 66 | 1 | No |
| `Custom/Test/2026-04-02 23-03-19_NormalizarEvento.json` | Distribución activa/configuración/documentación | 41 | 1 | No |
| `Custom/Test/2026-04-02 23-03-19_NormalizarInscripcionPagoSuscripcion.json` | Distribución activa/configuración/documentación | 217 | 1 | No |
| `Custom/Test/2026-04-02 23-03-19_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 950 | 1 | No |
| `Custom/Test/2026-04-03 23-01-40_DataMP.json` | Distribución activa/configuración/documentación | 229 | 1 | No |
| `Custom/Test/2026-04-03 23-01-40_NormalizarEvento.json` | Distribución activa/configuración/documentación | 63 | 1 | No |
| `Custom/Test/2026-04-03 23-01-41_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 1583 | 1 | No |
| `Custom/Test/2026-04-03 23-01-43_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-04-03 23-01-43_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-04-03 23-01-43_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-04-03 23-03-06_DataMP.json` | Distribución activa/configuración/documentación | 221 | 1 | No |
| `Custom/Test/2026-04-03 23-03-06_DebugPreInsert.json` | Distribución activa/configuración/documentación | 1664 | 1 | No |
| `Custom/Test/2026-04-03 23-03-06_NormalizarAlumnoInscripcion.json` | Distribución activa/configuración/documentación | 71 | 1 | No |
| `Custom/Test/2026-04-03 23-03-06_NormalizarCobranzaSuscripcionExistente.json` | Distribución activa/configuración/documentación | 64 | 1 | No |
| `Custom/Test/2026-04-03 23-03-06_NormalizarEvento.json` | Distribución activa/configuración/documentación | 41 | 1 | No |
| `Custom/Test/2026-04-03 23-03-06_NormalizarInscripcionPagoSuscripcion.json` | Distribución activa/configuración/documentación | 217 | 1 | No |
| `Custom/Test/2026-04-03 23-03-06_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 950 | 1 | No |
| `Custom/Test/2026-04-03 23-03-21_DataMP.json` | Distribución activa/configuración/documentación | 221 | 1 | No |
| `Custom/Test/2026-04-03 23-03-21_DebugPreInsert.json` | Distribución activa/configuración/documentación | 1666 | 1 | No |
| `Custom/Test/2026-04-03 23-03-21_NormalizarAlumnoInscripcion.json` | Distribución activa/configuración/documentación | 71 | 1 | No |
| `Custom/Test/2026-04-03 23-03-21_NormalizarCobranzaSuscripcionExistente.json` | Distribución activa/configuración/documentación | 66 | 1 | No |
| `Custom/Test/2026-04-03 23-03-21_NormalizarEvento.json` | Distribución activa/configuración/documentación | 41 | 1 | No |
| `Custom/Test/2026-04-03 23-03-21_NormalizarInscripcionPagoSuscripcion.json` | Distribución activa/configuración/documentación | 217 | 1 | No |
| `Custom/Test/2026-04-03 23-03-21_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 950 | 1 | No |
| `Custom/Test/2026-04-03 23-20-36_DataMP.json` | Distribución activa/configuración/documentación | 229 | 1 | No |
| `Custom/Test/2026-04-03 23-20-36_NormalizarEvento.json` | Distribución activa/configuración/documentación | 63 | 1 | No |
| `Custom/Test/2026-04-03 23-20-36_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 1462 | 1 | No |
| `Custom/Test/2026-04-03 23-20-53_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-04-03 23-20-53_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-04-03 23-20-53_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-04-03 23-21-06_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-04-03 23-21-06_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-04-03 23-21-06_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-04-03 23-21-09_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-04-03 23-21-09_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-04-03 23-21-09_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-04-03 23-21-18_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-04-03 23-21-18_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-04-03 23-21-18_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-04-03 23-21-28_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-04-03 23-21-28_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-04-03 23-21-28_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-04-03 23-22-41_DataMP.json` | Distribución activa/configuración/documentación | 221 | 1 | No |
| `Custom/Test/2026-04-03 23-22-41_DebugPreInsert.json` | Distribución activa/configuración/documentación | 1664 | 1 | No |
| `Custom/Test/2026-04-03 23-22-41_NormalizarAlumnoInscripcion.json` | Distribución activa/configuración/documentación | 71 | 1 | No |
| `Custom/Test/2026-04-03 23-22-41_NormalizarCobranzaSuscripcionExistente.json` | Distribución activa/configuración/documentación | 66 | 1 | No |
| `Custom/Test/2026-04-03 23-22-41_NormalizarEvento.json` | Distribución activa/configuración/documentación | 41 | 1 | No |
| `Custom/Test/2026-04-03 23-22-41_NormalizarInscripcionPagoSuscripcion.json` | Distribución activa/configuración/documentación | 217 | 1 | No |
| `Custom/Test/2026-04-03 23-22-41_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 948 | 1 | No |
| `Custom/Test/2026-04-03 23-22-45_DataMP.json` | Distribución activa/configuración/documentación | 221 | 1 | No |
| `Custom/Test/2026-04-03 23-22-45_DebugPreInsert.json` | Distribución activa/configuración/documentación | 1664 | 1 | No |
| `Custom/Test/2026-04-03 23-22-45_NormalizarAlumnoInscripcion.json` | Distribución activa/configuración/documentación | 71 | 1 | No |
| `Custom/Test/2026-04-03 23-22-45_NormalizarCobranzaSuscripcionExistente.json` | Distribución activa/configuración/documentación | 66 | 1 | No |
| `Custom/Test/2026-04-03 23-22-45_NormalizarEvento.json` | Distribución activa/configuración/documentación | 41 | 1 | No |
| `Custom/Test/2026-04-03 23-22-45_NormalizarInscripcionPagoSuscripcion.json` | Distribución activa/configuración/documentación | 217 | 1 | No |
| `Custom/Test/2026-04-03 23-22-45_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 948 | 1 | No |
| `Custom/Test/2026-04-03 23-22-56_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-04-03 23-22-56_DebugPreInsert.json` | Distribución activa/configuración/documentación | 1664 | 1 | No |
| `Custom/Test/2026-04-03 23-22-56_NormalizarAlumnoInscripcion.json` | Distribución activa/configuración/documentación | 71 | 1 | No |
| `Custom/Test/2026-04-03 23-22-56_NormalizarCobranzaSuscripcionExistente.json` | Distribución activa/configuración/documentación | 66 | 1 | No |
| `Custom/Test/2026-04-03 23-22-56_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-04-03 23-22-56_NormalizarInscripcionPagoSuscripcion.json` | Distribución activa/configuración/documentación | 217 | 1 | No |
| `Custom/Test/2026-04-03 23-22-56_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-04-03 23-23-15_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-04-03 23-23-15_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-04-03 23-23-15_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-04-03 23-23-22_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-04-03 23-23-22_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-04-03 23-23-22_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-05-20 08-37-46_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-05-20 08-37-46_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-05-20 08-37-46_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-05-20 08-38-20_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-05-20 08-38-20_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-05-20 08-38-20_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-05-20 08-38-27_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-05-20 08-38-27_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-05-20 08-38-27_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-05-20 08-39-49_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-05-20 08-39-49_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-05-20 08-39-49_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-05-20 08-45-37_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-05-20 08-45-37_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-05-20 08-45-37_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-05-20 08-46-14_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-05-20 08-46-14_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-05-20 08-46-14_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-05-20 08-46-53_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-05-20 08-46-53_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-05-20 08-46-53_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-05-20 08-47-19_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-05-20 08-47-19_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-05-20 08-47-19_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-05-20 08-47-27_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-05-20 08-47-27_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-05-20 08-47-27_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-05-20 08-47-29_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-05-20 08-47-29_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-05-20 08-47-29_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-05-20 08-47-37_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-05-20 08-47-37_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-05-20 08-47-37_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-05-20 08-47-40_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-05-20 08-47-40_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-05-20 08-47-40_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-05-20 08-47-47_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-05-20 08-47-47_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-05-20 08-47-47_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-05-20 08-48-14_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-05-20 08-48-14_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-05-20 08-48-14_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-05-20 08-48-19_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-05-20 08-48-19_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-05-20 08-48-19_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-05-20 08-48-29_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-05-20 08-48-29_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-05-20 08-48-29_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-05-20 08-48-41_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-05-20 08-48-41_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-05-20 08-48-41_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-05-20 08-48-57_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-05-20 08-48-57_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-05-20 08-48-57_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-05-20 08-49-50_DataMP.json` | Distribución activa/configuración/documentación | 229 | 1 | No |
| `Custom/Test/2026-05-20 08-49-50_NormalizarEvento.json` | Distribución activa/configuración/documentación | 63 | 1 | No |
| `Custom/Test/2026-05-20 08-49-50_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 1474 | 1 | No |
| `Custom/Test/2026-05-20 08-50-15_DataMP.json` | Distribución activa/configuración/documentación | 229 | 1 | No |
| `Custom/Test/2026-05-20 08-50-15_NormalizarEvento.json` | Distribución activa/configuración/documentación | 63 | 1 | No |
| `Custom/Test/2026-05-20 08-50-16_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 1474 | 1 | No |
| `Custom/Test/2026-05-20 08-50-19_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-05-20 08-50-19_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-05-20 08-50-19_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-05-20 08-50-22_DataMP.json` | Distribución activa/configuración/documentación | 229 | 1 | No |
| `Custom/Test/2026-05-20 08-50-22_NormalizarEvento.json` | Distribución activa/configuración/documentación | 63 | 1 | No |
| `Custom/Test/2026-05-20 08-50-22_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 1484 | 1 | No |
| `Custom/Test/2026-05-20 08-50-36_DataMP.json` | Distribución activa/configuración/documentación | 229 | 1 | No |
| `Custom/Test/2026-05-20 08-50-36_NormalizarEvento.json` | Distribución activa/configuración/documentación | 63 | 1 | No |
| `Custom/Test/2026-05-20 08-50-37_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 1511 | 1 | No |
| `Custom/Test/2026-05-20 08-51-25_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-05-20 08-51-25_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-05-20 08-51-25_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-05-20 08-51-32_DataMP.json` | Distribución activa/configuración/documentación | 229 | 1 | No |
| `Custom/Test/2026-05-20 08-51-32_NormalizarEvento.json` | Distribución activa/configuración/documentación | 63 | 1 | No |
| `Custom/Test/2026-05-20 08-51-32_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 1389 | 1 | No |
| `Custom/Test/2026-05-20 08-51-35_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-05-20 08-51-35_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-05-20 08-51-35_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-05-20 08-51-51_DataMP.json` | Distribución activa/configuración/documentación | 221 | 1 | No |
| `Custom/Test/2026-05-20 08-51-51_DebugPreInsert.json` | Distribución activa/configuración/documentación | 1662 | 1 | No |
| `Custom/Test/2026-05-20 08-51-51_NormalizarAlumnoInscripcion.json` | Distribución activa/configuración/documentación | 71 | 1 | No |
| `Custom/Test/2026-05-20 08-51-51_NormalizarCobranzaSuscripcionExistente.json` | Distribución activa/configuración/documentación | 64 | 1 | No |
| `Custom/Test/2026-05-20 08-51-51_NormalizarEvento.json` | Distribución activa/configuración/documentación | 41 | 1 | No |
| `Custom/Test/2026-05-20 08-51-51_NormalizarInscripcionPagoSuscripcion.json` | Distribución activa/configuración/documentación | 217 | 1 | No |
| `Custom/Test/2026-05-20 08-51-51_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 948 | 1 | No |
| `Custom/Test/2026-05-20 08-52-21_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-05-20 08-52-21_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-05-20 08-52-21_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-05-20 09-03-40_DataMP.json` | Distribución activa/configuración/documentación | 229 | 1 | No |
| `Custom/Test/2026-05-20 09-03-40_NormalizarEvento.json` | Distribución activa/configuración/documentación | 63 | 1 | No |
| `Custom/Test/2026-05-20 09-03-41_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 1474 | 1 | No |
| `Custom/Test/2026-05-20 09-04-23_DataMP.json` | Distribución activa/configuración/documentación | 229 | 1 | No |
| `Custom/Test/2026-05-20 09-04-23_NormalizarEvento.json` | Distribución activa/configuración/documentación | 63 | 1 | No |
| `Custom/Test/2026-05-20 09-04-23_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 1474 | 1 | No |
| `Custom/Test/2026-05-20 09-04-26_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-05-20 09-04-26_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-05-20 09-04-26_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-05-20 09-04-33_DataMP.json` | Distribución activa/configuración/documentación | 229 | 1 | No |
| `Custom/Test/2026-05-20 09-04-33_NormalizarEvento.json` | Distribución activa/configuración/documentación | 63 | 1 | No |
| `Custom/Test/2026-05-20 09-04-33_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 1484 | 1 | No |
| `Custom/Test/2026-05-20 09-05-27_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-05-20 09-05-27_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-05-20 09-05-27_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-05-20 09-05-32_DataMP.json` | Distribución activa/configuración/documentación | 229 | 1 | No |
| `Custom/Test/2026-05-20 09-05-32_NormalizarEvento.json` | Distribución activa/configuración/documentación | 63 | 1 | No |
| `Custom/Test/2026-05-20 09-05-33_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 1362 | 1 | No |
| `Custom/Test/2026-05-20 09-05-40_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-05-20 09-05-40_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-05-20 09-05-40_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-05-20 09-06-27_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-05-20 09-06-27_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-05-20 09-06-27_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-05-20 09-12-33_DataMP.json` | Distribución activa/configuración/documentación | 221 | 1 | No |
| `Custom/Test/2026-05-20 09-12-33_DebugPreInsert.json` | Distribución activa/configuración/documentación | 1662 | 1 | No |
| `Custom/Test/2026-05-20 09-12-33_NormalizarAlumnoInscripcion.json` | Distribución activa/configuración/documentación | 71 | 1 | No |
| `Custom/Test/2026-05-20 09-12-33_NormalizarCobranzaSuscripcionExistente.json` | Distribución activa/configuración/documentación | 64 | 1 | No |
| `Custom/Test/2026-05-20 09-12-33_NormalizarEvento.json` | Distribución activa/configuración/documentación | 41 | 1 | No |
| `Custom/Test/2026-05-20 09-12-33_NormalizarInscripcionPagoSuscripcion.json` | Distribución activa/configuración/documentación | 217 | 1 | No |
| `Custom/Test/2026-05-20 09-12-33_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 948 | 1 | No |
| `Custom/Test/2026-05-20 09-15-03_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-05-20 09-15-03_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-05-20 09-15-03_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-05-20 09-16-50_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-05-20 09-16-50_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-05-20 09-16-50_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-05-20 09-17-01_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-05-20 09-17-01_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-05-20 09-17-01_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-05-20 09-17-06_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-05-20 09-17-06_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-05-20 09-17-06_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-05-20 09-21-23_DataMP.json` | Distribución activa/configuración/documentación | 229 | 1 | No |
| `Custom/Test/2026-05-20 09-21-23_NormalizarEvento.json` | Distribución activa/configuración/documentación | 63 | 1 | No |
| `Custom/Test/2026-05-20 09-21-23_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 1474 | 1 | No |
| `Custom/Test/2026-05-20 09-22-14_DataMP.json` | Distribución activa/configuración/documentación | 229 | 1 | No |
| `Custom/Test/2026-05-20 09-22-14_NormalizarEvento.json` | Distribución activa/configuración/documentación | 63 | 1 | No |
| `Custom/Test/2026-05-20 09-22-14_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 1474 | 1 | No |
| `Custom/Test/2026-05-20 09-22-17_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-05-20 09-22-17_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-05-20 09-22-17_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-05-20 09-22-18_DataMP.json` | Distribución activa/configuración/documentación | 229 | 1 | No |
| `Custom/Test/2026-05-20 09-22-18_NormalizarEvento.json` | Distribución activa/configuración/documentación | 63 | 1 | No |
| `Custom/Test/2026-05-20 09-22-19_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 1484 | 1 | No |
| `Custom/Test/2026-05-20 09-22-20_DataMP.json` | Distribución activa/configuración/documentación | 229 | 1 | No |
| `Custom/Test/2026-05-20 09-22-20_NormalizarEvento.json` | Distribución activa/configuración/documentación | 63 | 1 | No |
| `Custom/Test/2026-05-20 09-22-21_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 1511 | 1 | No |
| `Custom/Test/2026-05-20 09-23-49_DataMP.json` | Distribución activa/configuración/documentación | 221 | 1 | No |
| `Custom/Test/2026-05-20 09-23-49_DebugPreInsert.json` | Distribución activa/configuración/documentación | 1664 | 1 | No |
| `Custom/Test/2026-05-20 09-23-49_NormalizarAlumnoInscripcion.json` | Distribución activa/configuración/documentación | 71 | 1 | No |
| `Custom/Test/2026-05-20 09-23-49_NormalizarCobranzaSuscripcionExistente.json` | Distribución activa/configuración/documentación | 64 | 1 | No |
| `Custom/Test/2026-05-20 09-23-49_NormalizarEvento.json` | Distribución activa/configuración/documentación | 41 | 1 | No |
| `Custom/Test/2026-05-20 09-23-49_NormalizarInscripcionPagoSuscripcion.json` | Distribución activa/configuración/documentación | 217 | 1 | No |
| `Custom/Test/2026-05-20 09-23-49_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 950 | 1 | No |
| `Custom/Test/2026-05-20 09-23-52_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-05-20 09-23-52_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-05-20 09-23-52_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-05-20 09-23-55_DataMP.json` | Distribución activa/configuración/documentación | 221 | 1 | No |
| `Custom/Test/2026-05-20 09-23-55_DebugPreInsert.json` | Distribución activa/configuración/documentación | 1664 | 1 | No |
| `Custom/Test/2026-05-20 09-23-55_NormalizarAlumnoInscripcion.json` | Distribución activa/configuración/documentación | 71 | 1 | No |
| `Custom/Test/2026-05-20 09-23-55_NormalizarCobranzaSuscripcionExistente.json` | Distribución activa/configuración/documentación | 66 | 1 | No |
| `Custom/Test/2026-05-20 09-23-55_NormalizarEvento.json` | Distribución activa/configuración/documentación | 41 | 1 | No |
| `Custom/Test/2026-05-20 09-23-55_NormalizarInscripcionPagoSuscripcion.json` | Distribución activa/configuración/documentación | 217 | 1 | No |
| `Custom/Test/2026-05-20 09-23-55_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 948 | 1 | No |
| `Custom/Test/2026-05-20 09-24-05_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-05-20 09-24-05_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-05-20 09-24-05_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-05-20 09-24-21_DataMP.json` | Distribución activa/configuración/documentación | 193 | 1 | No |
| `Custom/Test/2026-05-20 09-24-21_NormalizarEvento.json` | Distribución activa/configuración/documentación | 31 | 1 | No |
| `Custom/Test/2026-05-20 09-24-21_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 262 | 1 | No |
| `Custom/Test/2026-05-20 09-24-24_DataMP.json` | Distribución activa/configuración/documentación | 229 | 1 | No |
| `Custom/Test/2026-05-20 09-24-24_NormalizarEvento.json` | Distribución activa/configuración/documentación | 63 | 1 | No |
| `Custom/Test/2026-05-20 09-24-24_ProcesarWebhookMP.json` | Distribución activa/configuración/documentación | 1420 | 1 | No |
| `DataForms.zip` | Distribución activa/configuración/documentación | 33404394 | — | No |
| `DataForms/Browse/Browse.aspx` | Distribución activa/configuración/documentación | 11003 | 170 | No |
| `DataForms/Browse/BrowTree.aspx` | Distribución activa/configuración/documentación | 2321 | 46 | No |
| `DataForms/Browse/Shared.aspx` | Distribución activa/configuración/documentación | 1045 | 24 | No |
| `DataForms/Calendar/Calendar.aspx` | Distribución activa/configuración/documentación | 951 | 18 | No |
| `DataForms/Edit/Edit.aspx` | Distribución activa/configuración/documentación | 19436 | 278 | No |
| `DataForms/Report/Report.aspx` | Distribución activa/configuración/documentación | 3350 | 60 | No |
| `DataForms/Templex/TemplexPage.aspx` | Distribución activa/configuración/documentación | 1153 | 34 | No |
| `DataForms/Widget/WidgetPage.aspx` | Distribución activa/configuración/documentación | 784 | 19 | No |
| `Default.aspx` | Distribución activa/configuración/documentación | 461 | 16 | No |
| `Dialogs/Formula/Formula.css` | Distribución activa/configuración/documentación | 5428 | 205 | No |
| `Dialogs/Formula/Formula.css.map` | Distribución activa/configuración/documentación | 2234 | — | No |
| `Dialogs/Formula/Formula.less` | Distribución activa/configuración/documentación | 6222 | 247 | No |
| `Dialogs/Formula/Formula.min.css` | Distribución activa/configuración/documentación | 4187 | 1 | No |
| `Dialogs/Formula/FormulaEditor.ascx` | Distribución activa/configuración/documentación | 3532 | 63 | No |
| `Dialogs/Formula/FormulaLogic.aspx` | Distribución activa/configuración/documentación | 357 | 16 | No |
| `Dialogs/SXPPath/SXPExpression.ascx` | Distribución activa/configuración/documentación | 656 | 9 | No |
| `Dialogs/SXPPath/SXPPath.ascx` | Distribución activa/configuración/documentación | 1339 | 22 | No |
| `Dialogs/SXPPath/SXPPath.css` | Distribución activa/configuración/documentación | 3808 | 159 | No |
| `Dialogs/SXPPath/SXPPathLogic.aspx` | Distribución activa/configuración/documentación | 357 | 16 | No |
| `docs/modelo-datos-chess-erd-academia-cursos.png` | Distribución activa/configuración/documentación | 366891 | — | No |
| `docs/modelo-datos-chess-erd-alumno-lms.png` | Distribución activa/configuración/documentación | 344060 | — | No |
| `docs/modelo-datos-chess-erd-comunicacion-operacion.png` | Distribución activa/configuración/documentación | 263647 | — | No |
| `docs/modelo-datos-chess-erd-contact-sheet.png` | Distribución activa/configuración/documentación | 568043 | — | No |
| `docs/modelo-datos-chess-erd-partidas-torneos.png` | Distribución activa/configuración/documentación | 266999 | — | No |
| `docs/modelo-datos-chess-erd-tablero-contenido.png` | Distribución activa/configuración/documentación | 162626 | — | No |
| `docs/modelo-datos-chess-erd-usuarios-seguridad.png` | Distribución activa/configuración/documentación | 288323 | — | No |
| `docs/modelo-datos-chess-erd.png` | Distribución activa/configuración/documentación | 402619 | — | No |
| `docs/modelo-datos-chess-formateado-gdocs.docx` | Distribución activa/configuración/documentación | 1640309 | — | No |
| `docs/modelo-datos-chess-formateado.docx` | Distribución activa/configuración/documentación | 131231 | — | No |
| `docs/modelo-datos-chess.md` | Distribución activa/configuración/documentación | 129992 | 2256 | No |
| `Environments/Chess.xml` | Distribución activa/configuración/documentación | 1192 | 34 | No |
| `Environments/Chess/Custom/Fonts/Exo-400.ttf` | Distribución activa/configuración/documentación | 58408 | — | No |
| `Environments/Chess/Custom/Fonts/Exo-500.ttf` | Distribución activa/configuración/documentación | 58428 | — | No |
| `Environments/Chess/Custom/Fonts/Exo-600.ttf` | Distribución activa/configuración/documentación | 58440 | — | No |
| `Environments/Chess/Custom/Fonts/Exo-700.ttf` | Distribución activa/configuración/documentación | 58316 | — | No |
| `Environments/Chess/Custom/Fonts/Exo-800.ttf` | Distribución activa/configuración/documentación | 58352 | — | No |
| `Environments/Chess/Custom/Fonts/Exo-900.ttf` | Distribución activa/configuración/documentación | 58204 | — | No |
| `Environments/Chess/Custom/Fonts/Montserrat-600.ttf` | Distribución activa/configuración/documentación | 180584 | — | No |
| `Environments/Chess/Custom/Fonts/Montserrat-700.ttf` | Distribución activa/configuración/documentación | 181028 | — | No |
| `Environments/Chess/Custom/Fonts/Montserrat-800.ttf` | Distribución activa/configuración/documentación | 183604 | — | No |
| `Environments/Chess/Custom/Fonts/Montserrat-900.ttf` | Distribución activa/configuración/documentación | 183180 | — | No |
| `Environments/Chess/Custom/Fonts/NunitoSans-400.ttf` | Distribución activa/configuración/documentación | 106700 | — | No |
| `Environments/Chess/Custom/Fonts/NunitoSans-500.ttf` | Distribución activa/configuración/documentación | 106800 | — | No |
| `Environments/Chess/Custom/Fonts/NunitoSans-600.ttf` | Distribución activa/configuración/documentación | 106832 | — | No |
| `Environments/Chess/Custom/Fonts/NunitoSans-700.ttf` | Distribución activa/configuración/documentación | 106792 | — | No |
| `Environments/Chess/Custom/Fonts/NunitoSans-800.ttf` | Distribución activa/configuración/documentación | 106804 | — | No |
| `Environments/Chess/Custom/Fonts/NunitoSans-900.ttf` | Distribución activa/configuración/documentación | 106784 | — | No |
| `Environments/Chess/Custom/Fonts/Orbitron-600.ttf` | Distribución activa/configuración/documentación | 17796 | — | No |
| `Environments/Chess/Custom/Fonts/Orbitron-700.ttf` | Distribución activa/configuración/documentación | 17708 | — | No |
| `Environments/Chess/Custom/Fonts/Orbitron-800.ttf` | Distribución activa/configuración/documentación | 17768 | — | No |
| `Environments/Chess/Custom/Fonts/Orbitron-900.ttf` | Distribución activa/configuración/documentación | 16884 | — | No |
| `Environments/Chess/Custom/Fonts/Orbitron-VariableFont_wght.ttf` | Distribución activa/configuración/documentación | 38012 | — | No |
| `Environments/Chess/Custom/Img/analysis.svg` | Distribución activa/configuración/documentación | 2539 | — | No |
| `Environments/Chess/Custom/Img/Chess Face.png` | Distribución activa/configuración/documentación | 182593 | — | No |
| `Environments/Chess/Custom/Img/ChessAcademia-Curso-Ataques-Dobles.png` | Distribución activa/configuración/documentación | 38466 | — | No |
| `Environments/Chess/Custom/Img/ChessAcademia-Curso-Finales-Peones.png` | Distribución activa/configuración/documentación | 37948 | — | No |
| `Environments/Chess/Custom/Img/ChessAcademia-Curso-Fundamentos.png` | Distribución activa/configuración/documentación | 37587 | — | No |
| `Environments/Chess/Custom/Img/ChessAcademia-Curso-Laboratorio-Tactico.png` | Distribución activa/configuración/documentación | 35847 | — | No |
| `Environments/Chess/Custom/Img/ChessAcademia-Curso-Plan-Torneo.png` | Distribución activa/configuración/documentación | 34918 | — | No |
| `Environments/Chess/Custom/Img/ChessAcademia-Curso-Preparacion-Torneos.png` | Distribución activa/configuración/documentación | 35747 | — | No |
| `Environments/Chess/Custom/Img/ChessAcademia-Curso-Repertorio-Blancas.png` | Distribución activa/configuración/documentación | 39969 | — | No |
| `Environments/Chess/Custom/Img/ChessAcademia-Curso-Ruta-Integral.png` | Distribución activa/configuración/documentación | 52704 | — | No |
| `Environments/Chess/Custom/Img/ChessAcademia-Curso-Tactica-Aplicada.png` | Distribución activa/configuración/documentación | 36588 | — | No |
| `Environments/Chess/Custom/Img/ChessAcademia-Curso-Torres-Activas.png` | Distribución activa/configuración/documentación | 35383 | — | No |
| `Environments/Chess/Custom/Img/Chessface_original.png` | Distribución activa/configuración/documentación | 182593 | — | No |
| `Environments/Chess/Custom/Img/chessface-logo-transparent.png` | Distribución activa/configuración/documentación | 2836 | — | No |
| `Environments/Chess/Custom/Img/chessLogo.jpg` | Distribución activa/configuración/documentación | 33151 | — | No |
| `Environments/Chess/Custom/Img/chessLogo.png` | Distribución activa/configuración/documentación | 74915 | — | No |
| `Environments/Chess/Custom/Img/Estudia.jpg` | Distribución activa/configuración/documentación | 261188 | — | No |
| `Environments/Chess/Custom/Img/hero-chess-realistic.jpeg` | Distribución activa/configuración/documentación | 190093 | — | No |
| `Environments/Chess/Custom/Img/hero-chess-realistic.png` | Distribución activa/configuración/documentación | 1822803 | — | No |
| `Environments/Chess/Custom/Img/img1.jpg` | Distribución activa/configuración/documentación | 5783 | — | No |
| `Environments/Chess/Custom/Img/img10.jpg` | Distribución activa/configuración/documentación | 16936 | — | No |
| `Environments/Chess/Custom/Img/img11.jpg` | Distribución activa/configuración/documentación | 12143 | — | No |
| `Environments/Chess/Custom/Img/img12.jpg` | Distribución activa/configuración/documentación | 13182 | — | No |
| `Environments/Chess/Custom/Img/img13.jpg` | Distribución activa/configuración/documentación | 13045 | — | No |
| `Environments/Chess/Custom/Img/img14.jpg` | Distribución activa/configuración/documentación | 11123 | — | No |
| `Environments/Chess/Custom/Img/img15.jpg` | Distribución activa/configuración/documentación | 9532 | — | No |
| `Environments/Chess/Custom/Img/img16.jpg` | Distribución activa/configuración/documentación | 8745 | — | No |
| `Environments/Chess/Custom/Img/img18.jpg` | Distribución activa/configuración/documentación | 15127 | — | No |
| `Environments/Chess/Custom/Img/img19.jpg` | Distribución activa/configuración/documentación | 10201 | — | No |
| `Environments/Chess/Custom/Img/img2.jpg` | Distribución activa/configuración/documentación | 5814 | — | No |
| `Environments/Chess/Custom/Img/img21.jpg` | Distribución activa/configuración/documentación | 8979 | — | No |
| `Environments/Chess/Custom/Img/img22.jpg` | Distribución activa/configuración/documentación | 8888 | — | No |
| `Environments/Chess/Custom/Img/img24.jpg` | Distribución activa/configuración/documentación | 9184 | — | No |
| `Environments/Chess/Custom/Img/img4.jpg` | Distribución activa/configuración/documentación | 6255 | — | No |
| `Environments/Chess/Custom/Img/img6.jpg` | Distribución activa/configuración/documentación | 14144 | — | No |
| `Environments/Chess/Custom/Img/img7.jpg` | Distribución activa/configuración/documentación | 4236 | — | No |
| `Environments/Chess/Custom/Img/img9.jpg` | Distribución activa/configuración/documentación | 13505 | — | No |
| `Environments/Chess/Custom/Img/ImgLandingPage.PNG` | Distribución activa/configuración/documentación | 243266 | — | No |
| `Environments/Chess/Custom/Img/Inicio-Academia-Tactica.png` | Distribución activa/configuración/documentación | 128199 | — | No |
| `Environments/Chess/Custom/Img/Inicio-Arena-Nocturna.png` | Distribución activa/configuración/documentación | 123726 | — | No |
| `Environments/Chess/Custom/Img/Inicio-Club-Blitz.png` | Distribución activa/configuración/documentación | 127028 | — | No |
| `Environments/Chess/Custom/Img/Inicio-Estrategia.png` | Distribución activa/configuración/documentación | 126895 | — | No |
| `Environments/Chess/Custom/Img/Inicio-Reto-Calculo.png` | Distribución activa/configuración/documentación | 128589 | — | No |
| `Environments/Chess/Custom/Img/Inicio-Video-Analisis.png` | Distribución activa/configuración/documentación | 146906 | — | No |
| `Environments/Chess/Custom/Img/Inicio-Video-Blitz.png` | Distribución activa/configuración/documentación | 141993 | — | No |
| `Environments/Chess/Custom/Img/Inicio-Video-Finales.png` | Distribución activa/configuración/documentación | 145953 | — | No |
| `Environments/Chess/Custom/Img/Jugar Partida.jpg` | Distribución activa/configuración/documentación | 269417 | — | No |
| `Environments/Chess/Custom/Img/Jugar Torneo.jpg` | Distribución activa/configuración/documentación | 216393 | — | No |
| `Environments/Chess/Custom/Img/Jugar.jpg` | Distribución activa/configuración/documentación | 257785 | — | No |
| `Environments/Chess/Custom/Img/lessons.svg` | Distribución activa/configuración/documentación | 1158 | — | No |
| `Environments/Chess/Custom/Img/logos.PNG` | Distribución activa/configuración/documentación | 14459 | — | No |
| `Environments/Chess/Custom/Img/MisAcademias-Aperturas-Modernas.png` | Distribución activa/configuración/documentación | 45515 | — | No |
| `Environments/Chess/Custom/Img/MisAcademias-Club-Tactico.png` | Distribución activa/configuración/documentación | 40857 | — | No |
| `Environments/Chess/Custom/Img/MisAcademias-Competidores-Torneo.png` | Distribución activa/configuración/documentación | 36740 | — | No |
| `Environments/Chess/Custom/Img/MisAcademias-Elite-ChessFace.png` | Distribución activa/configuración/documentación | 59312 | — | No |
| `Environments/Chess/Custom/Img/MisAcademias-Finales-Practicos.png` | Distribución activa/configuración/documentación | 36303 | — | No |
| `Environments/Chess/Custom/Img/MisAcademias-Laboratorio-Tacticas.png` | Distribución activa/configuración/documentación | 37671 | — | No |
| `Environments/Chess/Custom/Img/MisAcademias-Principiantes.png` | Distribución activa/configuración/documentación | 58694 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Acero Pulido/Bishop.png` | Distribución activa/configuración/documentación | 31683 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Acero Pulido/King.png` | Distribución activa/configuración/documentación | 34385 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Acero Pulido/Knight.png` | Distribución activa/configuración/documentación | 32313 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Acero Pulido/Pawn.png` | Distribución activa/configuración/documentación | 22713 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Acero Pulido/Piezas de acero pulido 1 transp.png` | Distribución activa/configuración/documentación | 153602 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Acero Pulido/Piezas de acero pulido 1.png` | Distribución activa/configuración/documentación | 748483 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Acero Pulido/Piezas de acero pulido 2 transp.png` | Distribución activa/configuración/documentación | 138746 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Acero Pulido/Piezas de acero pulido 2.png` | Distribución activa/configuración/documentación | 767010 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Acero Pulido/Queen.png` | Distribución activa/configuración/documentación | 34552 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Acero Pulido/Rook.png` | Distribución activa/configuración/documentación | 35446 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Alabastro/Bishop.png` | Distribución activa/configuración/documentación | 21166 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Alabastro/King.png` | Distribución activa/configuración/documentación | 19540 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Alabastro/Knight.png` | Distribución activa/configuración/documentación | 26433 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Alabastro/Pawn.png` | Distribución activa/configuración/documentación | 16036 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Alabastro/Piezas de alabastro 1 transp.png` | Distribución activa/configuración/documentación | 206605 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Alabastro/Piezas de alabastro 1.png` | Distribución activa/configuración/documentación | 637291 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Alabastro/Piezas de alabastro 2 transp.png` | Distribución activa/configuración/documentación | 198084 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Alabastro/Piezas de alabastro 2.png` | Distribución activa/configuración/documentación | 599130 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Alabastro/Queen.png` | Distribución activa/configuración/documentación | 20761 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Alabastro/Rook.png` | Distribución activa/configuración/documentación | 24965 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Ámbar/Bishop.png` | Distribución activa/configuración/documentación | 33189 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Ámbar/King.png` | Distribución activa/configuración/documentación | 39879 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Ámbar/Knight.png` | Distribución activa/configuración/documentación | 41987 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Ámbar/Pawn.png` | Distribución activa/configuración/documentación | 32119 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Ámbar/Piezas de ámbar 1 transp.png` | Distribución activa/configuración/documentación | 177817 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Ámbar/Piezas de ámbar 1.png` | Distribución activa/configuración/documentación | 842789 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Ámbar/Piezas de ámbar 2 transp.png` | Distribución activa/configuración/documentación | 165172 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Ámbar/Piezas de ámbar 2.png` | Distribución activa/configuración/documentación | 605169 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Ámbar/Queen.png` | Distribución activa/configuración/documentación | 35902 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Ámbar/Rook.png` | Distribución activa/configuración/documentación | 40046 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cerámica esmaltada/Bishop.png` | Distribución activa/configuración/documentación | 27483 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cerámica esmaltada/Cerámica esmaltada transp.png` | Distribución activa/configuración/documentación | 134274 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cerámica esmaltada/Cerámica esmaltada.png` | Distribución activa/configuración/documentación | 897108 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cerámica esmaltada/King.png` | Distribución activa/configuración/documentación | 39079 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cerámica esmaltada/Knight.png` | Distribución activa/configuración/documentación | 39385 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cerámica esmaltada/Pawn.png` | Distribución activa/configuración/documentación | 24260 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cerámica esmaltada/Queen.png` | Distribución activa/configuración/documentación | 31021 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cerámica esmaltada/Rook.png` | Distribución activa/configuración/documentación | 25897 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cobre antiguo/Bishop.png` | Distribución activa/configuración/documentación | 35268 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cobre antiguo/King.png` | Distribución activa/configuración/documentación | 41349 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cobre antiguo/Knight.png` | Distribución activa/configuración/documentación | 45863 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cobre antiguo/Pawn.png` | Distribución activa/configuración/documentación | 23800 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cobre antiguo/Piezas de cobre antiguo 1 transp.png` | Distribución activa/configuración/documentación | 216145 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cobre antiguo/Piezas de cobre antiguo 1.png` | Distribución activa/configuración/documentación | 628794 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cobre antiguo/Piezas de cobre antiguo 2 transp.png` | Distribución activa/configuración/documentación | 190368 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cobre antiguo/Piezas de cobre antiguo 2.png` | Distribución activa/configuración/documentación | 599117 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cobre antiguo/Piezas de cobre antiguo 3 transp.png` | Distribución activa/configuración/documentación | 202266 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cobre antiguo/Piezas de cobre antiguo 3.png` | Distribución activa/configuración/documentación | 1190759 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cobre antiguo/Queen.png` | Distribución activa/configuración/documentación | 39228 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cobre antiguo/Rook.png` | Distribución activa/configuración/documentación | 30829 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cristal ahumado/Bishop.png` | Distribución activa/configuración/documentación | 15877 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cristal ahumado/King.png` | Distribución activa/configuración/documentación | 26194 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cristal ahumado/Knight.png` | Distribución activa/configuración/documentación | 18695 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cristal ahumado/Pawn.png` | Distribución activa/configuración/documentación | 10944 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cristal ahumado/Piezas de cristal ahumado transp.png` | Distribución activa/configuración/documentación | 201163 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cristal ahumado/Piezas de cristal ahumado.png` | Distribución activa/configuración/documentación | 768805 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cristal ahumado/Queen.png` | Distribución activa/configuración/documentación | 22252 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cristal ahumado/Rook.png` | Distribución activa/configuración/documentación | 14829 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cristal de roca/Bishop.png` | Distribución activa/configuración/documentación | 30414 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cristal de roca/Cristal de roca 1 transp.png` | Distribución activa/configuración/documentación | 147630 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cristal de roca/Cristal de roca 1.png` | Distribución activa/configuración/documentación | 558509 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cristal de roca/Cristal de roca 2 transp.png` | Distribución activa/configuración/documentación | 177305 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cristal de roca/Cristal de roca 2.png` | Distribución activa/configuración/documentación | 654380 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cristal de roca/King.png` | Distribución activa/configuración/documentación | 32896 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cristal de roca/Knight.png` | Distribución activa/configuración/documentación | 38008 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cristal de roca/Pawn.png` | Distribución activa/configuración/documentación | 24504 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cristal de roca/Queen.png` | Distribución activa/configuración/documentación | 30710 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cristal de roca/Rook.png` | Distribución activa/configuración/documentación | 29258 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cristal/Bishop.png` | Distribución activa/configuración/documentación | 120286 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cristal/Cristal 1 transp.png` | Distribución activa/configuración/documentación | 938407 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cristal/Cristal 1.png` | Distribución activa/configuración/documentación | 758043 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cristal/Cristal 2 transp.png` | Distribución activa/configuración/documentación | 954941 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cristal/Cristal 2.png` | Distribución activa/configuración/documentación | 778624 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cristal/Cristal 3 transp.png` | Distribución activa/configuración/documentación | 1298240 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cristal/Cristal 3.png` | Distribución activa/configuración/documentación | 1075172 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cristal/Cristal 4 transp.png` | Distribución activa/configuración/documentación | 892962 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cristal/Cristal 4.png` | Distribución activa/configuración/documentación | 711848 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cristal/king.png` | Distribución activa/configuración/documentación | 135928 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cristal/Knight.png` | Distribución activa/configuración/documentación | 151361 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cristal/Pawn.png` | Distribución activa/configuración/documentación | 149666 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cristal/Queen.png` | Distribución activa/configuración/documentación | 149774 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cristal/Rook.png` | Distribución activa/configuración/documentación | 130400 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cuarzo/Bishop.png` | Distribución activa/configuración/documentación | 17611 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cuarzo/King.png` | Distribución activa/configuración/documentación | 25852 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cuarzo/Knight.png` | Distribución activa/configuración/documentación | 15872 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cuarzo/Pawn.png` | Distribución activa/configuración/documentación | 13440 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cuarzo/Piezas de cuarzo 1 transp.png` | Distribución activa/configuración/documentación | 117852 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cuarzo/Piezas de cuarzo 1.png` | Distribución activa/configuración/documentación | 895577 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cuarzo/Piezas de cuarzo 2 transp.png` | Distribución activa/configuración/documentación | 121026 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cuarzo/Piezas de cuarzo 2.png` | Distribución activa/configuración/documentación | 813815 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cuarzo/Piezas de cuarzo 3 transp.png` | Distribución activa/configuración/documentación | 92887 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cuarzo/Piezas de cuarzo 3.png` | Distribución activa/configuración/documentación | 787848 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cuarzo/Queen.png` | Distribución activa/configuración/documentación | 22414 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cuarzo/Rook.png` | Distribución activa/configuración/documentación | 18210 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cuero tallado/Bishop.png` | Distribución activa/configuración/documentación | 20083 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cuero tallado/King.png` | Distribución activa/configuración/documentación | 23594 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cuero tallado/Knight.png` | Distribución activa/configuración/documentación | 21211 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cuero tallado/Pawn.png` | Distribución activa/configuración/documentación | 16431 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cuero tallado/Piezas de cuero tallado transp.png` | Distribución activa/configuración/documentación | 261428 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cuero tallado/Piezas de cuero tallado.png` | Distribución activa/configuración/documentación | 1381462 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cuero tallado/Queen.png` | Distribución activa/configuración/documentación | 18814 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Cuero tallado/Rook.png` | Distribución activa/configuración/documentación | 18658 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Ebano/Bishop.png` | Distribución activa/configuración/documentación | 27002 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Ebano/King.png` | Distribución activa/configuración/documentación | 26763 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Ebano/Knight.png` | Distribución activa/configuración/documentación | 30084 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Ebano/Pawn.png` | Distribución activa/configuración/documentación | 23280 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Ebano/Piezas de ebano 1 transp.png` | Distribución activa/configuración/documentación | 164586 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Ebano/Piezas de ebano 1.png` | Distribución activa/configuración/documentación | 482664 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Ebano/Queen.png` | Distribución activa/configuración/documentación | 26241 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Ebano/Rook.png` | Distribución activa/configuración/documentación | 23736 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Electricidad/Bishop.png` | Distribución activa/configuración/documentación | 28682 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Electricidad/King.png` | Distribución activa/configuración/documentación | 36759 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Electricidad/Knight.png` | Distribución activa/configuración/documentación | 55706 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Electricidad/Pawn.png` | Distribución activa/configuración/documentación | 28313 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Electricidad/Piezas de Electricidad 1 transp.png` | Distribución activa/configuración/documentación | 235948 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Electricidad/Piezas de Electricidad 1.png` | Distribución activa/configuración/documentación | 957323 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Electricidad/Piezas de Electricidad 2.png` | Distribución activa/configuración/documentación | 1069517 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Electricidad/Piezas de Electricidad 3 transp.png` | Distribución activa/configuración/documentación | 178820 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Electricidad/Piezas de Electricidad 3.png` | Distribución activa/configuración/documentación | 765806 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Electricidad/Queen.png` | Distribución activa/configuración/documentación | 40788 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Electricidad/Rook.png` | Distribución activa/configuración/documentación | 33877 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Esmeralda/Bishop.png` | Distribución activa/configuración/documentación | 26023 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Esmeralda/King.png` | Distribución activa/configuración/documentación | 32753 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Esmeralda/Knight.png` | Distribución activa/configuración/documentación | 29297 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Esmeralda/Pawn.png` | Distribución activa/configuración/documentación | 23071 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Esmeralda/Piezas esmeralda 1 transp.png` | Distribución activa/configuración/documentación | 252396 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Esmeralda/Piezas esmeralda 1.png` | Distribución activa/configuración/documentación | 841230 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Esmeralda/Queen.png` | Distribución activa/configuración/documentación | 32896 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Esmeralda/Rook.png` | Distribución activa/configuración/documentación | 34339 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Fuego/Bishop.png` | Distribución activa/configuración/documentación | 27901 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Fuego/King.png` | Distribución activa/configuración/documentación | 29345 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Fuego/Knight.png` | Distribución activa/configuración/documentación | 44462 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Fuego/Pawn.png` | Distribución activa/configuración/documentación | 18988 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Fuego/Piezas de fuego 2 transp.png` | Distribución activa/configuración/documentación | 187117 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Fuego/Piezas de fuego 2.png` | Distribución activa/configuración/documentación | 1181835 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Fuego/Piezas de fuego 3 transp.png` | Distribución activa/configuración/documentación | 151708 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Fuego/Piezas de fuego 3.png` | Distribución activa/configuración/documentación | 872223 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Fuego/Piezas de fuego1 transp.png` | Distribución activa/configuración/documentación | 209508 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Fuego/Piezas de fuego1.png` | Distribución activa/configuración/documentación | 1082192 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Fuego/Queen.png` | Distribución activa/configuración/documentación | 26641 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Fuego/Rook.png` | Distribución activa/configuración/documentación | 30323 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Gatos de agua/Bishop.png` | Distribución activa/configuración/documentación | 47315 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Gatos de agua/King.png` | Distribución activa/configuración/documentación | 55624 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Gatos de agua/Knight.png` | Distribución activa/configuración/documentación | 48684 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Gatos de agua/Pawn.png` | Distribución activa/configuración/documentación | 51943 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Gatos de agua/Piezas de gatos de agua 1 transp.png` | Distribución activa/configuración/documentación | 288705 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Gatos de agua/Piezas de gatos de agua 1.png` | Distribución activa/configuración/documentación | 1099471 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Gatos de agua/Piezas de gatos de agua 2 transp.png` | Distribución activa/configuración/documentación | 285564 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Gatos de agua/Piezas de gatos de agua 2.png` | Distribución activa/configuración/documentación | 1055412 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Gatos de agua/Piezas de gatos de agua 3 transp.png` | Distribución activa/configuración/documentación | 299430 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Gatos de agua/Piezas de gatos de agua 3.png` | Distribución activa/configuración/documentación | 1108133 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Gatos de agua/Piezas de gatos de agua 4 transp.png` | Distribución activa/configuración/documentación | 285082 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Gatos de agua/Piezas de gatos de agua 4.png` | Distribución activa/configuración/documentación | 1104723 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Gatos de agua/Queen.png` | Distribución activa/configuración/documentación | 47302 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Gatos de agua/Rook.png` | Distribución activa/configuración/documentación | 53815 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Granito Pulido/Bishop.png` | Distribución activa/configuración/documentación | 48520 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Granito Pulido/King.png` | Distribución activa/configuración/documentación | 43939 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Granito Pulido/Knight.png` | Distribución activa/configuración/documentación | 51964 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Granito Pulido/Pawn.png` | Distribución activa/configuración/documentación | 45377 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Granito Pulido/Piezas de granito pulido 1 transp.png` | Distribución activa/configuración/documentación | 276135 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Granito Pulido/Piezas de granito pulido 1.png` | Distribución activa/configuración/documentación | 1649128 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Granito Pulido/Piezas de granito pulido 2 transp.png` | Distribución activa/configuración/documentación | 265246 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Granito Pulido/Piezas de granito pulido 2.png` | Distribución activa/configuración/documentación | 1590897 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Granito Pulido/Piezas de granito pulido 3 transp.png` | Distribución activa/configuración/documentación | 257827 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Granito Pulido/Piezas de granito pulido 3.png` | Distribución activa/configuración/documentación | 1520532 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Granito Pulido/Piezas de granito pulido 4 transp.png` | Distribución activa/configuración/documentación | 255977 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Granito Pulido/Piezas de granito pulido 4.png` | Distribución activa/configuración/documentación | 1566100 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Granito Pulido/Queen.png` | Distribución activa/configuración/documentación | 49174 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Granito Pulido/Rook.png` | Distribución activa/configuración/documentación | 54727 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Hueso/Bishop.png` | Distribución activa/configuración/documentación | 33937 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Hueso/King.png` | Distribución activa/configuración/documentación | 37419 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Hueso/Knight.png` | Distribución activa/configuración/documentación | 35939 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Hueso/Pawn.png` | Distribución activa/configuración/documentación | 27580 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Hueso/Piezas de hueso transp.png` | Distribución activa/configuración/documentación | 169914 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Hueso/Piezas de hueso.png` | Distribución activa/configuración/documentación | 455782 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Hueso/Queen.png` | Distribución activa/configuración/documentación | 35312 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Hueso/Rook.png` | Distribución activa/configuración/documentación | 33127 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Jade/Bishop.png` | Distribución activa/configuración/documentación | 30208 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Jade/King.png` | Distribución activa/configuración/documentación | 34374 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Jade/Knight.png` | Distribución activa/configuración/documentación | 32828 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Jade/Pawn.png` | Distribución activa/configuración/documentación | 31316 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Jade/Piezas de Jade 1 transp.png` | Distribución activa/configuración/documentación | 297180 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Jade/Piezas de Jade 1.png` | Distribución activa/configuración/documentación | 1001883 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Jade/Piezas de Jade 2 transp.png` | Distribución activa/configuración/documentación | 284903 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Jade/Piezas de Jade 2.png` | Distribución activa/configuración/documentación | 1024543 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Jade/Queen.png` | Distribución activa/configuración/documentación | 36391 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Jade/Rook.png` | Distribución activa/configuración/documentación | 37417 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Lava solidificada/Bishop.png` | Distribución activa/configuración/documentación | 36574 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Lava solidificada/King.png` | Distribución activa/configuración/documentación | 37659 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Lava solidificada/Knigt.png` | Distribución activa/configuración/documentación | 38862 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Lava solidificada/Lava solidificada 1 transp.png` | Distribución activa/configuración/documentación | 268559 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Lava solidificada/Lava solidificada 1.png` | Distribución activa/configuración/documentación | 1599949 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Lava solidificada/Lava solidificada 2 transp.png` | Distribución activa/configuración/documentación | 270949 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Lava solidificada/Lava solidificada 2.png` | Distribución activa/configuración/documentación | 1482716 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Lava solidificada/Lava solidificada 3 transp.png` | Distribución activa/configuración/documentación | 260442 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Lava solidificada/Lava solidificada 3.png` | Distribución activa/configuración/documentación | 1606346 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Lava solidificada/Pawn.png` | Distribución activa/configuración/documentación | 29859 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Lava solidificada/Queen.png` | Distribución activa/configuración/documentación | 36788 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Lava solidificada/Rook.png` | Distribución activa/configuración/documentación | 33184 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Lego/Bishop.png` | Distribución activa/configuración/documentación | 12006 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Lego/King.png` | Distribución activa/configuración/documentación | 14842 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Lego/Knight.png` | Distribución activa/configuración/documentación | 16058 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Lego/Pawn.png` | Distribución activa/configuración/documentación | 11491 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Lego/Piezas de lego transp.png` | Distribución activa/configuración/documentación | 121326 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Lego/piezas de lego.png` | Distribución activa/configuración/documentación | 660874 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Lego/Queen.png` | Distribución activa/configuración/documentación | 14015 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Lego/Rook.png` | Distribución activa/configuración/documentación | 14034 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Madera/Bishop.png` | Distribución activa/configuración/documentación | 96491 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Madera/King.png` | Distribución activa/configuración/documentación | 104626 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Madera/Knight.png` | Distribución activa/configuración/documentación | 121307 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Madera/Pawn.png` | Distribución activa/configuración/documentación | 90221 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Madera/piezas madera 1 transp.png` | Distribución activa/configuración/documentación | 621112 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Madera/piezas madera 1.png` | Distribución activa/configuración/documentación | 640611 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Madera/Queen.png` | Distribución activa/configuración/documentación | 97586 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Madera/Rook.png` | Distribución activa/configuración/documentación | 101983 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Marfil/Bishop.png` | Distribución activa/configuración/documentación | 28548 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Marfil/King.png` | Distribución activa/configuración/documentación | 34882 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Marfil/Knight.png` | Distribución activa/configuración/documentación | 39753 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Marfil/Pawn.png` | Distribución activa/configuración/documentación | 25316 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Marfil/Piezas marfil 1 transp.png` | Distribución activa/configuración/documentación | 184505 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Marfil/Piezas marfil 1.png` | Distribución activa/configuración/documentación | 1406528 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Marfil/Piezas marfil 2 transp.png` | Distribución activa/configuración/documentación | 172795 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Marfil/Piezas marfil 2.png` | Distribución activa/configuración/documentación | 1322828 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Marfil/Piezas marfil 3 transp.png` | Distribución activa/configuración/documentación | 173517 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Marfil/Piezas marfil 3.png` | Distribución activa/configuración/documentación | 1377926 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Marfil/Queen.png` | Distribución activa/configuración/documentación | 32783 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Marfil/Rook.png` | Distribución activa/configuración/documentación | 37289 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Marmol/Bishop.png` | Distribución activa/configuración/documentación | 127470 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Marmol/King.png` | Distribución activa/configuración/documentación | 148945 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Marmol/Knight.png` | Distribución activa/configuración/documentación | 148012 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Marmol/Pawn.png` | Distribución activa/configuración/documentación | 109995 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Marmol/piezas marmol 2.png` | Distribución activa/configuración/documentación | 648600 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Marmol/piezas marmol transp 2 transp.png` | Distribución activa/configuración/documentación | 788387 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Marmol/piezas marmol transp 2.png` | Distribución activa/configuración/documentación | 788212 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Marmol/piezas marmol transp.png` | Distribución activa/configuración/documentación | 988798 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Marmol/piezas marmol.png` | Distribución activa/configuración/documentación | 644711 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Marmol/Queen.png` | Distribución activa/configuración/documentación | 147968 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Marmol/Rey y reina.png` | Distribución activa/configuración/documentación | 858282 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Marmol/rook.png` | Distribución activa/configuración/documentación | 135698 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Mercurio/Bishop.png` | Distribución activa/configuración/documentación | 61301 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Mercurio/imageedit_16_7093524325.png` | Distribución activa/configuración/documentación | 452799 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Mercurio/King.png` | Distribución activa/configuración/documentación | 82240 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Mercurio/knight.png` | Distribución activa/configuración/documentación | 64232 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Mercurio/Pawn.png` | Distribución activa/configuración/documentación | 34610 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Mercurio/Piezas Mercurio 1 transp.png` | Distribución activa/configuración/documentación | 363553 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Mercurio/piezas Mercurio 1.1.png` | Distribución activa/configuración/documentación | 377480 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Mercurio/Piezas Mercurio 1.png` | Distribución activa/configuración/documentación | 546281 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Mercurio/Piezas Mercurio 2 transp.png` | Distribución activa/configuración/documentación | 331885 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Mercurio/piezas Mercurio 2.png` | Distribución activa/configuración/documentación | 481691 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Mercurio/Queen.png` | Distribución activa/configuración/documentación | 75281 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Mercurio/Rook.png` | Distribución activa/configuración/documentación | 62812 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Mounstruos de obsidiana/Bishop.png` | Distribución activa/configuración/documentación | 28137 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Mounstruos de obsidiana/King.png` | Distribución activa/configuración/documentación | 37740 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Mounstruos de obsidiana/Knight.png` | Distribución activa/configuración/documentación | 37180 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Mounstruos de obsidiana/Pawn.png` | Distribución activa/configuración/documentación | 24546 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Mounstruos de obsidiana/Piezas de mounstruos de obsidiana transp.png` | Distribución activa/configuración/documentación | 201553 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Mounstruos de obsidiana/Piezas de mounstruos de obsidiana.png` | Distribución activa/configuración/documentación | 1083172 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Mounstruos de obsidiana/Queen.png` | Distribución activa/configuración/documentación | 32415 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Mounstruos de obsidiana/Rook.png` | Distribución activa/configuración/documentación | 30222 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Nube/Bishop.png` | Distribución activa/configuración/documentación | 10134 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Nube/King.png` | Distribución activa/configuración/documentación | 12659 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Nube/Knight.png` | Distribución activa/configuración/documentación | 28171 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Nube/Pawn.png` | Distribución activa/configuración/documentación | 13834 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Nube/Piezas de nube 1 transp.png` | Distribución activa/configuración/documentación | 87275 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Nube/Piezas de nube 2.png` | Distribución activa/configuración/documentación | 628343 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Nube/Piezas de nube 3 transp.png` | Distribución activa/configuración/documentación | 206445 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Nube/Piezas de nube 3.png` | Distribución activa/configuración/documentación | 761410 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Nube/Piezas de nube.png` | Distribución activa/configuración/documentación | 744578 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Nube/Queen.png` | Distribución activa/configuración/documentación | 11880 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Nube/Rook.png` | Distribución activa/configuración/documentación | 10523 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Ónice blanco/Bishop.png` | Distribución activa/configuración/documentación | 15632 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Ónice blanco/King.png` | Distribución activa/configuración/documentación | 18911 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Ónice blanco/Knight.png` | Distribución activa/configuración/documentación | 16739 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Ónice blanco/Pawn.png` | Distribución activa/configuración/documentación | 12356 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Ónice blanco/Piezas de ónice blanco transp.png` | Distribución activa/configuración/documentación | 142573 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Ónice blanco/Piezas de ónice blanco.png` | Distribución activa/configuración/documentación | 659711 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Ónice blanco/Queen.png` | Distribución activa/configuración/documentación | 16805 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Ónice blanco/Rook.png` | Distribución activa/configuración/documentación | 15088 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Oro Negro/Bishop.png` | Distribución activa/configuración/documentación | 20112 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Oro Negro/King.png` | Distribución activa/configuración/documentación | 25915 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Oro Negro/Knight.png` | Distribución activa/configuración/documentación | 21154 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Oro Negro/Pawn.png` | Distribución activa/configuración/documentación | 19419 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Oro Negro/Piezas de Oro Negro 2.png` | Distribución activa/configuración/documentación | 1001239 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Oro Negro/Piezas de Oro Negro transp 2.png` | Distribución activa/configuración/documentación | 214667 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Oro Negro/Piezas de Oro Negro transp.png` | Distribución activa/configuración/documentación | 232471 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Oro Negro/Piezas de Oro Negro.png` | Distribución activa/configuración/documentación | 887121 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Oro Negro/Queen.png` | Distribución activa/configuración/documentación | 27590 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Oro Negro/Rook.png` | Distribución activa/configuración/documentación | 24502 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Oro rosado/Bishop.png` | Distribución activa/configuración/documentación | 25986 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Oro rosado/King.png` | Distribución activa/configuración/documentación | 27146 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Oro rosado/Knight.png` | Distribución activa/configuración/documentación | 37998 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Oro rosado/Pawn.png` | Distribución activa/configuración/documentación | 25573 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Oro rosado/Piezas de oro rosado 1 transp.png` | Distribución activa/configuración/documentación | 160753 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Oro rosado/Piezas de oro rosado 1.png` | Distribución activa/configuración/documentación | 433605 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Oro rosado/Piezas de oro rosado 2 transp.png` | Distribución activa/configuración/documentación | 202322 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Oro rosado/Piezas de oro rosado 2.png` | Distribución activa/configuración/documentación | 568773 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Oro rosado/Queen.png` | Distribución activa/configuración/documentación | 27139 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Oro rosado/Rook.png` | Distribución activa/configuración/documentación | 28249 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Oro/Bishop.png` | Distribución activa/configuración/documentación | 19126 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Oro/King.png` | Distribución activa/configuración/documentación | 24076 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Oro/Knight.png` | Distribución activa/configuración/documentación | 18723 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Oro/Pawn.png` | Distribución activa/configuración/documentación | 11536 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Oro/Piezas de Oro transp.png` | Distribución activa/configuración/documentación | 118038 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Oro/Piezas de Oro.png` | Distribución activa/configuración/documentación | 417750 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Oro/Queen.png` | Distribución activa/configuración/documentación | 24507 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Oro/Rook.png` | Distribución activa/configuración/documentación | 18921 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Perros de oro blanco/Bishop.png` | Distribución activa/configuración/documentación | 43836 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Perros de oro blanco/King.png` | Distribución activa/configuración/documentación | 45419 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Perros de oro blanco/Knight.png` | Distribución activa/configuración/documentación | 37369 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Perros de oro blanco/Pawn.png` | Distribución activa/configuración/documentación | 30415 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Perros de oro blanco/Piezas con forma de perro 3.png` | Distribución activa/configuración/documentación | 1115244 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Perros de oro blanco/Piezas con forma de perros de oro blanco 1 transp.png` | Distribución activa/configuración/documentación | 203918 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Perros de oro blanco/Piezas con forma de perros de oro blanco 1.png` | Distribución activa/configuración/documentación | 994269 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Perros de oro blanco/Piezas con forma de perros de oro blanco 2 transp.png` | Distribución activa/configuración/documentación | 200618 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Perros de oro blanco/Piezas con forma de perros de oro blanco 2.png` | Distribución activa/configuración/documentación | 1130250 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Perros de oro blanco/Piezas con forma de perros de oro blanco 3 transp.png` | Distribución activa/configuración/documentación | 178533 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Perros de oro blanco/Queen.png` | Distribución activa/configuración/documentación | 44901 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Perros de oro blanco/Rook.png` | Distribución activa/configuración/documentación | 37966 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Piedra de rosas (rodonita)/Bishop.png` | Distribución activa/configuración/documentación | 41306 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Piedra de rosas (rodonita)/King.png` | Distribución activa/configuración/documentación | 46288 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Piedra de rosas (rodonita)/Knight.png` | Distribución activa/configuración/documentación | 50556 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Piedra de rosas (rodonita)/Pawn.png` | Distribución activa/configuración/documentación | 39220 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Piedra de rosas (rodonita)/Piezas de piedra de rosas (rodonita) 1 transp.png` | Distribución activa/configuración/documentación | 237869 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Piedra de rosas (rodonita)/Piezas de piedra de rosas (rodonita) 1.png` | Distribución activa/configuración/documentación | 1318588 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Piedra de rosas (rodonita)/Piezas de piedra de rosas (rodonita) 2 transp.png` | Distribución activa/configuración/documentación | 226750 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Piedra de rosas (rodonita)/Piezas de piedra de rosas (rodonita) 2.png` | Distribución activa/configuración/documentación | 1245425 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Piedra de rosas (rodonita)/Piezas de piedra de rosas (rodonita) 3 transp.png` | Distribución activa/configuración/documentación | 237212 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Piedra de rosas (rodonita)/Piezas de piedra de rosas (rodonita) 3.png` | Distribución activa/configuración/documentación | 1158491 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Piedra de rosas (rodonita)/Queen.png` | Distribución activa/configuración/documentación | 43763 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Piedra de rosas (rodonita)/Rook.png` | Distribución activa/configuración/documentación | 47919 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Piedra Volcánica/Bishop.png` | Distribución activa/configuración/documentación | 23169 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Piedra Volcánica/King.png` | Distribución activa/configuración/documentación | 26507 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Piedra Volcánica/Knight.png` | Distribución activa/configuración/documentación | 29325 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Piedra Volcánica/Pawn.png` | Distribución activa/configuración/documentación | 16975 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Piedra Volcánica/Piezas de piedra volcánica 1 transp.png` | Distribución activa/configuración/documentación | 233062 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Piedra Volcánica/Piezas de piedra volcánica 1.png` | Distribución activa/configuración/documentación | 1129926 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Piedra Volcánica/Piezas de piedra volcánica 2 transp.png` | Distribución activa/configuración/documentación | 249900 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Piedra Volcánica/Piezas de piedra volcánica 2.png` | Distribución activa/configuración/documentación | 1355821 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Piedra Volcánica/Queen.png` | Distribución activa/configuración/documentación | 24925 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Piedra Volcánica/Rook.png` | Distribución activa/configuración/documentación | 26728 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Plata maciza/Bishop.png` | Distribución activa/configuración/documentación | 15124 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Plata maciza/Hnight.png` | Distribución activa/configuración/documentación | 14959 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Plata maciza/King.png` | Distribución activa/configuración/documentación | 20272 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Plata maciza/Pawn.png` | Distribución activa/configuración/documentación | 11753 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Plata maciza/Piezas de plata maciza 1 transp.png` | Distribución activa/configuración/documentación | 115087 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Plata maciza/Piezas de plata maciza 1.png` | Distribución activa/configuración/documentación | 895723 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Plata maciza/Piezas de plata maciza 2 transp.png` | Distribución activa/configuración/documentación | 78627 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Plata maciza/Piezas de plata maciza 2.png` | Distribución activa/configuración/documentación | 707883 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Plata maciza/Queen.png` | Distribución activa/configuración/documentación | 16375 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Plata maciza/Rook.png` | Distribución activa/configuración/documentación | 15663 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Resina traslúcida con incrustaciones/Bishop.png` | Distribución activa/configuración/documentación | 26815 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Resina traslúcida con incrustaciones/King.png` | Distribución activa/configuración/documentación | 31780 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Resina traslúcida con incrustaciones/Knight.png` | Distribución activa/configuración/documentación | 29190 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Resina traslúcida con incrustaciones/Pawn.png` | Distribución activa/configuración/documentación | 28573 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Resina traslúcida con incrustaciones/Piezas de Resina traslúcida con incrustaciones transp.png` | Distribución activa/configuración/documentación | 138186 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Resina traslúcida con incrustaciones/Piezas de Resina traslúcida con incrustaciones.png` | Distribución activa/configuración/documentación | 1000356 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Resina traslúcida con incrustaciones/Queen.png` | Distribución activa/configuración/documentación | 31383 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Resina traslúcida con incrustaciones/Rook.png` | Distribución activa/configuración/documentación | 29903 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Sillar/Bishop.png` | Distribución activa/configuración/documentación | 38338 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Sillar/King.png` | Distribución activa/configuración/documentación | 42069 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Sillar/Knight.png` | Distribución activa/configuración/documentación | 36109 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Sillar/Pawn.png` | Distribución activa/configuración/documentación | 31624 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Sillar/Piezas de Sillar 1 transp.png` | Distribución activa/configuración/documentación | 210170 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Sillar/Piezas de Sillar 1.png` | Distribución activa/configuración/documentación | 764729 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Sillar/Piezas de Sillar 2 transp.png` | Distribución activa/configuración/documentación | 223007 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Sillar/Piezas de Sillar 2.png` | Distribución activa/configuración/documentación | 753423 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Sillar/Queen.png` | Distribución activa/configuración/documentación | 46965 | — | No |
| `Environments/Chess/Custom/Img/Piezas/Sillar/Rook.png` | Distribución activa/configuración/documentación | 36283 | — | No |
| `Environments/Chess/Custom/Img/ProfilePictures/122.jpg` | Distribución activa/configuración/documentación | 5550 | — | No |
| `Environments/Chess/Custom/Img/ProfilePictures/25.jpg` | Distribución activa/configuración/documentación | 6985 | — | No |
| `Environments/Chess/Custom/Img/ProfilePictures/34.jpg` | Distribución activa/configuración/documentación | 50859 | — | No |
| `Environments/Chess/Custom/Img/Puzzle.jpg` | Distribución activa/configuración/documentación | 263956 | — | No |
| `Environments/Chess/Custom/Img/puzzles.svg` | Distribución activa/configuración/documentación | 2170 | — | No |
| `Environments/Chess/Custom/Img/tablero.jpeg` | Distribución activa/configuración/documentación | 18950 | — | No |
| `Environments/Chess/Menu/MenuStruct.xml` | Distribución activa/configuración/documentación | 4815 | 109 | No |
| `Environments/Chess/Resources/Content/Text/ACACursoOfertadoView/ClientScript.txt` | Distribución activa/configuración/documentación | 680 | 13 | No |
| `Environments/Chess/Resources/Content/Text/PARModalidad/ClientScript.txt` | Distribución activa/configuración/documentación | 271 | 9 | No |
| `Environments/Chess/Resources/DataExporter/Templates.xml` | Distribución activa/configuración/documentación | 69 | 3 | No |
| `Environments/Chess/Resources/Messages/Messages.xml` | Distribución activa/configuración/documentación | 422 | 16 | No |
| `Environments/Chess/Resources/Messages/Segments/Fin.txt` | Distribución activa/configuración/documentación | 282 | 10 | No |
| `Environments/Chess/Resources/Messages/Segments/Inicio.txt` | Distribución activa/configuración/documentación | 350 | 17 | No |
| `Environments/Chess/Resources/Messages/Segments/Styles.txt` | Distribución activa/configuración/documentación | 1047 | 43 | No |
| `Environments/Chess/Statistics/LookupLoadProfile.xml` | Datos/logs/estado | 2272 | — | No |
| `Environments/Chess/Statistics/LookupLoadProfile.xml.lock` | Datos/logs/estado | 0 | — | No |
| `Environments/Chess/Tables/ACAAcademia.xml` | Distribución activa/configuración/documentación | 26778 | 650 | No |
| `Environments/Chess/Tables/ACAAlumno.xml` | Distribución activa/configuración/documentación | 16703 | 434 | No |
| `Environments/Chess/Tables/ACACurso.xml` | Distribución activa/configuración/documentación | 10641 | 275 | No |
| `Environments/Chess/Tables/ACACursoOfertado.xml` | Distribución activa/configuración/documentación | 21488 | 559 | No |
| `Environments/Chess/Tables/ACACursoOfertadoView.xml` | Distribución activa/configuración/documentación | 15055 | 400 | No |
| `Environments/Chess/Tables/ACAInscripcion.xml` | Distribución activa/configuración/documentación | 17087 | 424 | No |
| `Environments/Chess/Tables/ADMContacto.xml` | Distribución activa/configuración/documentación | 7318 | 206 | No |
| `Environments/Chess/Tables/ALEAlerta.xml` | Distribución activa/configuración/documentación | 4524 | 135 | No |
| `Environments/Chess/Tables/ALUActividad.xml` | Distribución activa/configuración/documentación | 11702 | 306 | No |
| `Environments/Chess/Tables/ALUAlumno.xml` | Distribución activa/configuración/documentación | 15531 | 456 | No |
| `Environments/Chess/Tables/Alualumnoview.xml` | Distribución activa/configuración/documentación | 18292 | 488 | No |
| `Environments/Chess/Tables/ALUCurso.xml` | Distribución activa/configuración/documentación | 18788 | 487 | No |
| `Environments/Chess/Tables/ALUHoja.xml` | Distribución activa/configuración/documentación | 13105 | 346 | No |
| `Environments/Chess/Tables/Aluhojaview.xml` | Distribución activa/configuración/documentación | 12770 | 347 | No |
| `Environments/Chess/Tables/ALURespuesta.xml` | Distribución activa/configuración/documentación | 4393 | 124 | No |
| `Environments/Chess/Tables/Alurespuestaview.xml` | Distribución activa/configuración/documentación | 7802 | 219 | No |
| `Environments/Chess/Tables/ALUSesion.xml` | Distribución activa/configuración/documentación | 8686 | 237 | No |
| `Environments/Chess/Tables/ALUValidacion.xml` | Distribución activa/configuración/documentación | 5375 | 151 | No |
| `Environments/Chess/Tables/BOTBot.xml` | Distribución activa/configuración/documentación | 15426 | 416 | No |
| `Environments/Chess/Tables/BOTCategoria.xml` | Distribución activa/configuración/documentación | 6612 | 182 | No |
| `Environments/Chess/Tables/BTLBatalla.xml` | Distribución activa/configuración/documentación | 21562 | 571 | No |
| `Environments/Chess/Tables/BTLConfiguracion.xml` | Distribución activa/configuración/documentación | 7576 | 207 | No |
| `Environments/Chess/Tables/CabTipo.xml` | Distribución activa/configuración/documentación | 7561 | 198 | No |
| `Environments/Chess/Tables/CHTMensaje.xml` | Distribución activa/configuración/documentación | 8501 | 246 | No |
| `Environments/Chess/Tables/CTACobranza.xml` | Distribución activa/configuración/documentación | 12720 | 350 | No |
| `Environments/Chess/Tables/CURActividad.xml` | Distribución activa/configuración/documentación | 14165 | 332 | No |
| `Environments/Chess/Tables/CURCategoria.xml` | Distribución activa/configuración/documentación | 7310 | 190 | No |
| `Environments/Chess/Tables/CURCurso.xml` | Distribución activa/configuración/documentación | 8389 | 237 | No |
| `Environments/Chess/Tables/CURCursoAbierto.xml` | Distribución activa/configuración/documentación | 7688 | 221 | No |
| `Environments/Chess/Tables/CURHoja.xml` | Distribución activa/configuración/documentación | 19077 | 488 | No |
| `Environments/Chess/Tables/CURIdioma.xml` | Distribución activa/configuración/documentación | 5086 | 148 | No |
| `Environments/Chess/Tables/CURMensaje.xml` | Distribución activa/configuración/documentación | 5645 | 160 | No |
| `Environments/Chess/Tables/CURModulo.xml` | Distribución activa/configuración/documentación | 10061 | 258 | No |
| `Environments/Chess/Tables/CUROpcion.xml` | Distribución activa/configuración/documentación | 6683 | 179 | No |
| `Environments/Chess/Tables/CURParticipante.xml` | Distribución activa/configuración/documentación | 6924 | 192 | No |
| `Environments/Chess/Tables/CURSesion.xml` | Distribución activa/configuración/documentación | 14724 | 371 | No |
| `Environments/Chess/Tables/CURTipoActividad.xml` | Distribución activa/configuración/documentación | 5532 | 156 | No |
| `Environments/Chess/Tables/DetTipo.xml` | Distribución activa/configuración/documentación | 8819 | 236 | No |
| `Environments/Chess/Tables/Dual.xml` | Distribución activa/configuración/documentación | 2081 | 77 | No |
| `Environments/Chess/Tables/EJEEjercicio.xml` | Distribución activa/configuración/documentación | 16305 | 416 | No |
| `Environments/Chess/Tables/EJETema.xml` | Distribución activa/configuración/documentación | 8711 | 228 | No |
| `Environments/Chess/Tables/ESTCapitulo.xml` | Distribución activa/configuración/documentación | 6810 | 203 | No |
| `Environments/Chess/Tables/ESTEstudio.xml` | Distribución activa/configuración/documentación | 8831 | 219 | No |
| `Environments/Chess/Tables/ESTEstudioInvitado.xml` | Distribución activa/configuración/documentación | 4395 | 146 | No |
| `Environments/Chess/Tables/EVOError.xml` | Distribución activa/configuración/documentación | 12095 | 328 | No |
| `Environments/Chess/Tables/FENPosicion.xml` | Distribución activa/configuración/documentación | 5687 | 158 | No |
| `Environments/Chess/Tables/FORMensaje.xml` | Distribución activa/configuración/documentación | 8791 | 238 | No |
| `Environments/Chess/Tables/GENAnuncio.xml` | Distribución activa/configuración/documentación | 9163 | 244 | No |
| `Environments/Chess/Tables/GENPieza.xml` | Distribución activa/configuración/documentación | 5253 | 142 | No |
| `Environments/Chess/Tables/GENTransmision.xml` | Distribución activa/configuración/documentación | 6833 | 191 | No |
| `Environments/Chess/Tables/JUGTipoPartida.xml` | Distribución activa/configuración/documentación | 9497 | 269 | No |
| `Environments/Chess/Tables/LECCategoria.xml` | Distribución activa/configuración/documentación | 10019 | 262 | No |
| `Environments/Chess/Tables/LECLeccion.xml` | Distribución activa/configuración/documentación | 13411 | 349 | No |
| `Environments/Chess/Tables/Pais.xml` | Distribución activa/configuración/documentación | 6428 | 169 | No |
| `Environments/Chess/Tables/PARDesafio.xml` | Distribución activa/configuración/documentación | 7315 | 213 | No |
| `Environments/Chess/Tables/PARJugador.xml` | Distribución activa/configuración/documentación | 10820 | 294 | No |
| `Environments/Chess/Tables/PARModalidad.xml` | Distribución activa/configuración/documentación | 8150 | 198 | No |
| `Environments/Chess/Tables/PARMovimiento.xml` | Distribución activa/configuración/documentación | 6795 | 201 | No |
| `Environments/Chess/Tables/PARParametro.xml` | Distribución activa/configuración/documentación | 7045 | 237 | No |
| `Environments/Chess/Tables/PARPartida.xml` | Distribución activa/configuración/documentación | 20977 | 551 | No |
| `Environments/Chess/Tables/PARRitmo.xml` | Distribución activa/configuración/documentación | 6331 | 164 | No |
| `Environments/Chess/Tables/PARTipo.xml` | Distribución activa/configuración/documentación | 5139 | 146 | No |
| `Environments/Chess/Tables/PARVariante.xml` | Distribución activa/configuración/documentación | 6133 | 160 | No |
| `Environments/Chess/Tables/TABBorde.xml` | Distribución activa/configuración/documentación | 7878 | 212 | No |
| `Environments/Chess/Tables/TABColeccion.xml` | Distribución activa/configuración/documentación | 10397 | 259 | No |
| `Environments/Chess/Tables/TABPieza.xml` | Distribución activa/configuración/documentación | 5171 | 147 | No |
| `Environments/Chess/Tables/TABTablero.xml` | Distribución activa/configuración/documentación | 9575 | 258 | No |
| `Environments/Chess/Tables/TABVariante.xml` | Distribución activa/configuración/documentación | 8010 | 228 | No |
| `Environments/Chess/Tables/TORJugador.xml` | Distribución activa/configuración/documentación | 16134 | 451 | No |
| `Environments/Chess/Tables/TORTorneo.xml` | Distribución activa/configuración/documentación | 47141 | 1186 | No |
| `Environments/Chess/Tables/TRBTrabajador.xml` | Distribución activa/configuración/documentación | 16728 | 487 | No |
| `Environments/Chess/Tables/USUAmigo.xml` | Distribución activa/configuración/documentación | 3392 | 103 | No |
| `Environments/Chess/Tables/USUEjercicio.xml` | Distribución activa/configuración/documentación | 6234 | 177 | No |
| `Environments/Chess/Tables/USULeccion.xml` | Distribución activa/configuración/documentación | 4962 | 148 | No |
| `Environments/Chess/Tables/USUUsuario.xml` | Distribución activa/configuración/documentación | 42009 | 1022 | No |
| `Environments/Chess/Tables/XTAccesos.xml` | Distribución activa/configuración/documentación | 4380 | 124 | No |
| `Environments/Chess/Tables/XTPermisos.xml` | Distribución activa/configuración/documentación | 9720 | 243 | No |
| `Environments/Chess/Tables/XTRoles.xml` | Distribución activa/configuración/documentación | 6446 | 166 | No |
| `Environments/Chess/Tables/XTUsuarioExterno.xml` | Distribución activa/configuración/documentación | 4553 | 136 | No |
| `Environments/Chess/Tables/XTUsuarioRol.xml` | Distribución activa/configuración/documentación | 4321 | 121 | No |
| `Environments/Chess/Tables/XTUsuarios.xml` | Distribución activa/configuración/documentación | 13830 | 367 | No |
| `Environments/Chess/Workflows/Reusable/ActualizarConfBatalla.xml` | Distribución activa/configuración/documentación | 1309 | 29 | No |
| `Environments/Chess/Workflows/Reusable/ActualizarContacto.xml` | Distribución activa/configuración/documentación | 1366 | 29 | No |
| `Environments/Chess/Workflows/Reusable/ActualizarEstadosTorneos.xml` | Distribución activa/configuración/documentación | 3365 | 70 | No |
| `Environments/Chess/Workflows/Reusable/ActualizarFiltroDificultad.xml` | Distribución activa/configuración/documentación | 965 | 18 | No |
| `Environments/Chess/Workflows/Reusable/ActualizarJugador.xml` | Distribución activa/configuración/documentación | 1053 | 19 | No |
| `Environments/Chess/Workflows/Reusable/actualizarPago.xml` | Distribución activa/configuración/documentación | 3452 | 40 | No |
| `Environments/Chess/Workflows/Reusable/ActualizarPARModalidad.xml` | Distribución activa/configuración/documentación | 1149 | 20 | No |
| `Environments/Chess/Workflows/Reusable/ActualizarPartida.xml` | Distribución activa/configuración/documentación | 5133 | 87 | No |
| `Environments/Chess/Workflows/Reusable/ActualizarPerfil.xml` | Distribución activa/configuración/documentación | 1120 | 20 | No |
| `Environments/Chess/Workflows/Reusable/ActualizarPuestosFinalesTorneo.xml` | Distribución activa/configuración/documentación | 931 | 17 | No |
| `Environments/Chess/Workflows/Reusable/ActualizarPuestosTorneo.xml` | Distribución activa/configuración/documentación | 638 | 14 | No |
| `Environments/Chess/Workflows/Reusable/ActualizarRatingTipoPartida.xml` | Distribución activa/configuración/documentación | 1375 | 22 | No |
| `Environments/Chess/Workflows/Reusable/ActualizarSnapshotPartida.xml` | Distribución activa/configuración/documentación | 1098 | 20 | No |
| `Environments/Chess/Workflows/Reusable/ActualizarTorJugadorLobby.xml` | Distribución activa/configuración/documentación | 1070 | 19 | No |
| `Environments/Chess/Workflows/Reusable/ActualizarTorJugadorPuntaje.xml` | Distribución activa/configuración/documentación | 2003 | 31 | No |
| `Environments/Chess/Workflows/Reusable/ActualizarTorJugadorPuntajebk.xml` | Distribución activa/configuración/documentación | 1410 | 22 | No |
| `Environments/Chess/Workflows/Reusable/ActualizarUsuarioBot.xml` | Distribución activa/configuración/documentación | 919 | 19 | No |
| `Environments/Chess/Workflows/Reusable/ActualizarUsuarioDesviacion.xml` | Distribución activa/configuración/documentación | 970 | 18 | No |
| `Environments/Chess/Workflows/Reusable/ActualizarUsuarioElo.xml` | Distribución activa/configuración/documentación | 935 | 18 | No |
| `Environments/Chess/Workflows/Reusable/AgregarAmigo.xml` | Distribución activa/configuración/documentación | 2812 | 43 | No |
| `Environments/Chess/Workflows/Reusable/AprobarCobranza.xml` | Distribución activa/configuración/documentación | 2865 | 46 | No |
| `Environments/Chess/Workflows/Reusable/AvanzarSiguienteEjercicio.xml` | Distribución activa/configuración/documentación | 3293 | 46 | No |
| `Environments/Chess/Workflows/Reusable/BuscarPartidas.xml` | Distribución activa/configuración/documentación | 1785 | 25 | No |
| `Environments/Chess/Workflows/Reusable/BuscarRivalAleatorio.xml` | Distribución activa/configuración/documentación | 1365 | 22 | No |
| `Environments/Chess/Workflows/Reusable/BuscarUsuarios.xml` | Distribución activa/configuración/documentación | 1260 | 21 | No |
| `Environments/Chess/Workflows/Reusable/CancelarDesafio.xml` | Distribución activa/configuración/documentación | 890 | 18 | No |
| `Environments/Chess/Workflows/Reusable/CancelarMisDesafios.xml` | Distribución activa/configuración/documentación | 917 | 18 | No |
| `Environments/Chess/Workflows/Reusable/CancelarSuscripcion.xml` | Distribución activa/configuración/documentación | 4451 | 65 | No |
| `Environments/Chess/Workflows/Reusable/CargarAcademias.xml` | Distribución activa/configuración/documentación | 1142 | 25 | No |
| `Environments/Chess/Workflows/Reusable/CargarMisAcademia.xml` | Distribución activa/configuración/documentación | 963 | 20 | No |
| `Environments/Chess/Workflows/Reusable/CHTMensaje.xml` | Distribución activa/configuración/documentación | 7675 | 242 | No |
| `Environments/Chess/Workflows/Reusable/ConsultarInscripcionGrupo.xml` | Distribución activa/configuración/documentación | 2860 | 62 | No |
| `Environments/Chess/Workflows/Reusable/ConsultarSuscripcion.xml` | Distribución activa/configuración/documentación | 6309 | 92 | No |
| `Environments/Chess/Workflows/Reusable/ContarTotalEjercicios.xml` | Distribución activa/configuración/documentación | 1370 | 21 | No |
| `Environments/Chess/Workflows/Reusable/CrearBatalla.xml` | Distribución activa/configuración/documentación | 1852 | 27 | No |
| `Environments/Chess/Workflows/Reusable/CrearCobranza.xml` | Distribución activa/configuración/documentación | 1693 | 35 | No |
| `Environments/Chess/Workflows/Reusable/CrearDesafio.xml` | Distribución activa/configuración/documentación | 1211 | 22 | No |
| `Environments/Chess/Workflows/Reusable/CrearPartidaTorneo.xml` | Distribución activa/configuración/documentación | 1236 | 21 | No |
| `Environments/Chess/Workflows/Reusable/EliminarAmigo.xml` | Distribución activa/configuración/documentación | 1064 | 21 | No |
| `Environments/Chess/Workflows/Reusable/EliminarData.xml` | Distribución activa/configuración/documentación | 988 | 25 | No |
| `Environments/Chess/Workflows/Reusable/EliminarDataTransaccional.xml` | Distribución activa/configuración/documentación | 1224 | 25 | No |
| `Environments/Chess/Workflows/Reusable/EliminarEjercicio.xml` | Distribución activa/configuración/documentación | 2118 | 40 | No |
| `Environments/Chess/Workflows/Reusable/Elo.xml` | Distribución activa/configuración/documentación | 885 | 19 | No |
| `Environments/Chess/Workflows/Reusable/EloTipoPartida.xml` | Distribución activa/configuración/documentación | 1339 | 23 | No |
| `Environments/Chess/Workflows/Reusable/EmparejarTorneoSuizo.xml` | Distribución activa/configuración/documentación | 687 | 14 | No |
| `Environments/Chess/Workflows/Reusable/EnviarMensaje.xml` | Distribución activa/configuración/documentación | 1268 | 21 | No |
| `Environments/Chess/Workflows/Reusable/ESTCapitulo_ActualizarContenido.xml` | Distribución activa/configuración/documentación | 3808 | 57 | No |
| `Environments/Chess/Workflows/Reusable/ESTCapitulo_ActualizarNombre.xml` | Distribución activa/configuración/documentación | 3452 | 53 | No |
| `Environments/Chess/Workflows/Reusable/ESTCapitulo_Guardar.xml` | Distribución activa/configuración/documentación | 4049 | 53 | No |
| `Environments/Chess/Workflows/Reusable/ESTCapitulo_Obtener.xml` | Distribución activa/configuración/documentación | 1836 | 29 | No |
| `Environments/Chess/Workflows/Reusable/ESTCapitulo_ObtenerInvitado.xml` | Distribución activa/configuración/documentación | 1723 | 19 | No |
| `Environments/Chess/Workflows/Reusable/ESTEstudio_Guardar.xml` | Distribución activa/configuración/documentación | 1305 | 23 | No |
| `Environments/Chess/Workflows/Reusable/ESTEstudio_Inactivar.xml` | Distribución activa/configuración/documentación | 2598 | 39 | No |
| `Environments/Chess/Workflows/Reusable/ESTEstudio_Obtener.xml` | Distribución activa/configuración/documentación | 1261 | 21 | No |
| `Environments/Chess/Workflows/Reusable/ESTEstudio_ObtenerDetalle.xml` | Distribución activa/configuración/documentación | 1279 | 21 | No |
| `Environments/Chess/Workflows/Reusable/ESTEstudio_ObtenerDetalleInvitado.xml` | Distribución activa/configuración/documentación | 1345 | 15 | No |
| `Environments/Chess/Workflows/Reusable/ESTEstudio_ObtenerPublicos.xml` | Distribución activa/configuración/documentación | 1152 | 20 | No |
| `Environments/Chess/Workflows/Reusable/ESTEstudio_ValidarPropietario.xml` | Distribución activa/configuración/documentación | 1221 | 21 | No |
| `Environments/Chess/Workflows/Reusable/ESTEstudioInvitado_Agregar.xml` | Distribución activa/configuración/documentación | 4882 | 65 | No |
| `Environments/Chess/Workflows/Reusable/ESTEstudioInvitado_Inactivar.xml` | Distribución activa/configuración/documentación | 2707 | 39 | No |
| `Environments/Chess/Workflows/Reusable/ESTEstudioInvitado_Obtener.xml` | Distribución activa/configuración/documentación | 1978 | 29 | No |
| `Environments/Chess/Workflows/Reusable/ESTEstudioInvitado_ObtenerCompartidos.xml` | Distribución activa/configuración/documentación | 1409 | 20 | No |
| `Environments/Chess/Workflows/Reusable/FinalizarBatalla.xml` | Distribución activa/configuración/documentación | 6521 | 94 | No |
| `Environments/Chess/Workflows/Reusable/FinalizarPartida.xml` | Distribución activa/configuración/documentación | 1867 | 35 | No |
| `Environments/Chess/Workflows/Reusable/FinalizarPartidaConElo.xml` | Distribución activa/configuración/documentación | 2556 | 37 | No |
| `Environments/Chess/Workflows/Reusable/generarPago.xml` | Distribución activa/configuración/documentación | 3441 | 40 | No |
| `Environments/Chess/Workflows/Reusable/generarPagobk.xml` | Distribución activa/configuración/documentación | 2219 | 30 | No |
| `Environments/Chess/Workflows/Reusable/GenerarSuscripcion.xml` | Distribución activa/configuración/documentación | 4722 | 45 | No |
| `Environments/Chess/Workflows/Reusable/guardarEjercicioClassroom.xml` | Distribución activa/configuración/documentación | 3509 | 69 | No |
| `Environments/Chess/Workflows/Reusable/GuardarSuscripcionGenerada.xml` | Distribución activa/configuración/documentación | 1080 | 19 | No |
| `Environments/Chess/Workflows/Reusable/InicializarSnapshotPartida.xml` | Distribución activa/configuración/documentación | 1025 | 18 | No |
| `Environments/Chess/Workflows/Reusable/InitUsuarioPuzzle.xml` | Distribución activa/configuración/documentación | 4728 | 55 | No |
| `Environments/Chess/Workflows/Reusable/InscribirGrupo.xml` | Distribución activa/configuración/documentación | 3637 | 64 | No |
| `Environments/Chess/Workflows/Reusable/InsertarUsuario.xml` | Distribución activa/configuración/documentación | 1400 | 28 | No |
| `Environments/Chess/Workflows/Reusable/InsertarUsuarioBot.xml` | Distribución activa/configuración/documentación | 1347 | 28 | No |
| `Environments/Chess/Workflows/Reusable/ListarDesafiosDisponibles.xml` | Distribución activa/configuración/documentación | 1081 | 20 | No |
| `Environments/Chess/Workflows/Reusable/ListarMisDesafios.xml` | Distribución activa/configuración/documentación | 812 | 17 | No |
| `Environments/Chess/Workflows/Reusable/MarcarChatLeido.xml` | Distribución activa/configuración/documentación | 990 | 19 | No |
| `Environments/Chess/Workflows/Reusable/ObtenerAlumnosSesionClassroom.xml` | Distribución activa/configuración/documentación | 1261 | 20 | No |
| `Environments/Chess/Workflows/Reusable/ObtenerAmigos.xml` | Distribución activa/configuración/documentación | 1105 | 20 | No |
| `Environments/Chess/Workflows/Reusable/ObtenerBordesDisponibles.xml` | Distribución activa/configuración/documentación | 888 | 17 | No |
| `Environments/Chess/Workflows/Reusable/ObtenerCategorias.xml` | Distribución activa/configuración/documentación | 940 | 17 | No |
| `Environments/Chess/Workflows/Reusable/ObtenerColeccionesDisponibles.xml` | Distribución activa/configuración/documentación | 906 | 17 | No |
| `Environments/Chess/Workflows/Reusable/ObtenerConfiguracionBattleRushActiva.xml` | Distribución activa/configuración/documentación | 923 | 17 | No |
| `Environments/Chess/Workflows/Reusable/ObtenerConfiguracionMercadoPago.xml` | Distribución activa/configuración/documentación | 997 | 19 | No |
| `Environments/Chess/Workflows/Reusable/ObtenerContextoEloPartida.xml` | Distribución activa/configuración/documentación | 915 | 18 | No |
| `Environments/Chess/Workflows/Reusable/ObtenerConversaciones.xml` | Distribución activa/configuración/documentación | 1221 | 20 | No |
| `Environments/Chess/Workflows/Reusable/ObtenerDashboardPerfil.xml` | Distribución activa/configuración/documentación | 5485 | 83 | No |
| `Environments/Chess/Workflows/Reusable/ObtenerDetalleEjercicio.xml` | Distribución activa/configuración/documentación | 1117 | 20 | No |
| `Environments/Chess/Workflows/Reusable/ObtenerDetallePartida.xml` | Distribución activa/configuración/documentación | 4779 | 80 | No |
| `Environments/Chess/Workflows/Reusable/ObtenerDetalleTipo.xml` | Distribución activa/configuración/documentación | 898 | 20 | No |
| `Environments/Chess/Workflows/Reusable/ObtenerEjercicioActual.xml` | Distribución activa/configuración/documentación | 5246 | 67 | No |
| `Environments/Chess/Workflows/Reusable/ObtenerEjercicioClassroom.xml` | Distribución activa/configuración/documentación | 972 | 20 | No |
| `Environments/Chess/Workflows/Reusable/ObtenerEjerciciosBatalla.xml` | Distribución activa/configuración/documentación | 1099 | 21 | No |
| `Environments/Chess/Workflows/Reusable/ObtenerEjerciciosClassroomPorTema.xml` | Distribución activa/configuración/documentación | 1560 | 21 | No |
| `Environments/Chess/Workflows/Reusable/ObtenerEjerciciosPuzzleSesion.xml` | Distribución activa/configuración/documentación | 2547 | 23 | No |
| `Environments/Chess/Workflows/Reusable/ObtenerEstadisticasTorneo.xml` | Distribución activa/configuración/documentación | 3089 | 65 | No |
| `Environments/Chess/Workflows/Reusable/ObtenerEstadoEnVivoTorneo.xml` | Distribución activa/configuración/documentación | 791 | 17 | No |
| `Environments/Chess/Workflows/Reusable/ObtenerGanadoresTorneo.xml` | Distribución activa/configuración/documentación | 783 | 17 | No |
| `Environments/Chess/Workflows/Reusable/ObtenerHoraServidorBattleRush.xml` | Distribución activa/configuración/documentación | 623 | 13 | No |
| `Environments/Chess/Workflows/Reusable/obtenerInfoCobranza.xml` | Distribución activa/configuración/documentación | 929 | 20 | No |
| `Environments/Chess/Workflows/Reusable/ObtenerLeccionDetalle.xml` | Distribución activa/configuración/documentación | 1128 | 20 | No |
| `Environments/Chess/Workflows/Reusable/ObtenerLecciones.xml` | Distribución activa/configuración/documentación | 1141 | 20 | No |
| `Environments/Chess/Workflows/Reusable/ObtenerMensajesChat.xml` | Distribución activa/configuración/documentación | 1231 | 21 | No |
| `Environments/Chess/Workflows/Reusable/ObtenerPaises.xml` | Distribución activa/configuración/documentación | 807 | 17 | No |
| `Environments/Chess/Workflows/Reusable/ObtenerPartidasEnVivoTorneo.xml` | Distribución activa/configuración/documentación | 752 | 17 | No |
| `Environments/Chess/Workflows/Reusable/ObtenerRatingsJugadorTipoPartida.xml` | Distribución activa/configuración/documentación | 855 | 17 | No |
| `Environments/Chess/Workflows/Reusable/ObtenerRatingTipoPartida.xml` | Distribución activa/configuración/documentación | 10564 | 156 | No |
| `Environments/Chess/Workflows/Reusable/ObtenerRecordBattleRush.xml` | Distribución activa/configuración/documentación | 2449 | 79 | No |
| `Environments/Chess/Workflows/Reusable/ObtenerRecordRushBattleRetador.xml` | Distribución activa/configuración/documentación | 1257 | 20 | No |
| `Environments/Chess/Workflows/Reusable/ObtenerRecordRushBattleRival.xml` | Distribución activa/configuración/documentación | 1243 | 20 | No |
| `Environments/Chess/Workflows/Reusable/ObtenerRecordRushIndividual.xml` | Distribución activa/configuración/documentación | 1239 | 20 | No |
| `Environments/Chess/Workflows/Reusable/ObtenerTablerosDisponibles.xml` | Distribución activa/configuración/documentación | 930 | 17 | No |
| `Environments/Chess/Workflows/Reusable/ObtenerTemas.xml` | Distribución activa/configuración/documentación | 893 | 17 | No |
| `Environments/Chess/Workflows/Reusable/ObtenerTemasConEjercicios.xml` | Distribución activa/configuración/documentación | 1030 | 19 | No |
| `Environments/Chess/Workflows/Reusable/ObtenerTopEloBlitz.xml` | Distribución activa/configuración/documentación | 1007 | 17 | No |
| `Environments/Chess/Workflows/Reusable/ObtenerTopVictorias.xml` | Distribución activa/configuración/documentación | 931 | 17 | No |
| `Environments/Chess/Workflows/Reusable/ObtenerUltimoColorPartidaRapida.xml` | Distribución activa/configuración/documentación | 929 | 17 | No |
| `Environments/Chess/Workflows/Reusable/ObtenerUrlCursoGrupo.xml` | Distribución activa/configuración/documentación | 1306 | 23 | No |
| `Environments/Chess/Workflows/Reusable/ObtenerUsuario.xml` | Distribución activa/configuración/documentación | 1656 | 29 | No |
| `Environments/Chess/Workflows/Reusable/ObtenerUsuarioChat.xml` | Distribución activa/configuración/documentación | 1002 | 20 | No |
| `Environments/Chess/Workflows/Reusable/ObtenerUsuariosBot.xml` | Distribución activa/configuración/documentación | 819 | 17 | No |
| `Environments/Chess/Workflows/Reusable/PostProcesarPartidaTorneo.xml` | Distribución activa/configuración/documentación | 859 | 18 | No |
| `Environments/Chess/Workflows/Reusable/RegistrarEjercicioUsuario.xml` | Distribución activa/configuración/documentación | 1042 | 20 | No |
| `Environments/Chess/Workflows/Reusable/RegistrarMovimientoPartida.xml` | Distribución activa/configuración/documentación | 1424 | 23 | No |
| `Environments/Chess/Workflows/Reusable/RegistrarRushIndividual.xml` | Distribución activa/configuración/documentación | 1972 | 26 | No |
| `Environments/Chess/Workflows/Reusable/RegistrarUsuario.xml` | Distribución activa/configuración/documentación | 7229 | 97 | No |
| `Environments/Chess/Workflows/Reusable/RegistrarUsuarioFB.xml` | Distribución activa/configuración/documentación | 3774 | 57 | No |
| `Environments/Chess/Workflows/Reusable/RegistrarUsuarioGoogle.xml` | Distribución activa/configuración/documentación | 10769 | 136 | No |
| `Environments/Chess/Workflows/Reusable/ResolverFinalPorTiempo.xml` | Distribución activa/configuración/documentación | 822 | 17 | No |
| `Environments/Chess/Workflows/Reusable/SalirAcademia.xml` | Distribución activa/configuración/documentación | 1415 | 34 | No |
| `Environments/Chess/Workflows/Reusable/SalirTorneoJugador.xml` | Distribución activa/configuración/documentación | 946 | 18 | No |
| `Environments/Chess/Workflows/Reusable/SP_USUUsuario_ActualizarPerfil.sql` | Distribución activa/configuración/documentación | 620 | 24 | No |
| `Environments/Chess/Workflows/Reusable/TestDB.xml` | Distribución activa/configuración/documentación | 821 | 17 | No |
| `Environments/Chess/Workflows/Reusable/TomarDesafio.xml` | Distribución activa/configuración/documentación | 881 | 18 | No |
| `Environments/Chess/Workflows/Reusable/TomarDesafioAutomatico.xml` | Distribución activa/configuración/documentación | 999 | 19 | No |
| `Environments/Chess/Workflows/Reusable/UnirAcademia.xml` | Distribución activa/configuración/documentación | 1890 | 42 | No |
| `Environments/Chess/Workflows/Reusable/UnirseTorneoJugador.xml` | Distribución activa/configuración/documentación | 952 | 18 | No |
| `Environments/Chess/Workflows/Reusable/ValidarDisponibilidadJugadorPartida.xml` | Distribución activa/configuración/documentación | 1063 | 18 | No |
| `Environments/Chess/Workflows/Reusable/ValidarFENInsert.xml` | Distribución activa/configuración/documentación | 11844 | 272 | No |
| `Environments/Chess/Workflows/Reusable/ValidarFENLeccionInsert.xml` | Distribución activa/configuración/documentación | 5367 | 130 | No |
| `Environments/Chess/Workflows/Reusable/ValidarFENLeccionUpdate.xml` | Distribución activa/configuración/documentación | 5367 | 130 | No |
| `Environments/Chess/Workflows/Reusable/ValidarFENUpdate.xml` | Distribución activa/configuración/documentación | 13478 | 307 | No |
| `Environments/Chess/Workflows/Reusable/VerificarAmistad.xml` | Distribución activa/configuración/documentación | 2285 | 39 | No |
| `Environments/Chess/Workflows/Reusable/VerificarMasEjercicios.xml` | Distribución activa/configuración/documentación | 2390 | 23 | No |
| `Environments/Chess/Workflows/Reusable/WFJson1.xml` | Distribución activa/configuración/documentación | 8484 | 58 | No |
| `ErrorPage.aspx` | Distribución activa/configuración/documentación | 3081 | 80 | No |
| `EVOLVERchessfacexml-tables-prod-checkACACursoOfertado.xml` | Distribución activa/configuración/documentación | 21490 | 559 | No |
| `EVOLVERchessfacexml-tables-prod-checkEJEEjercicio.xml` | Distribución activa/configuración/documentación | 16305 | 416 | No |
| `EVOLVERchessfacexml-tables-prod-checkPARJugador.xml` | Distribución activa/configuración/documentación | 10820 | 294 | No |
| `EVOLVERchessfacexml-tables-prod-checkPARParametro.xml` | Distribución activa/configuración/documentación | 7045 | 237 | No |
| `EVOLVERchessfacexml-tables-prod-checkPARPartida.xml` | Distribución activa/configuración/documentación | 20977 | 551 | No |
| `EVOLVERchessfacexml-tables-prod-checkPARRitmo.xml` | Distribución activa/configuración/documentación | 6331 | 164 | No |
| `EVOLVERchessfacexml-tables-prod-checkTORTorneo.xml` | Distribución activa/configuración/documentación | 47141 | 1186 | No |
| `EVOLVERchessfacexml-tables-prod-checkUSUUsuario.xml` | Distribución activa/configuración/documentación | 42013 | 1022 | No |
| `Files/Downloads/Dummy.txt` | Datos/logs/estado | 3 | — | No |
| `Files/Images/ACAAcademia_Banner_1.jpg` | Datos/logs/estado | 23076 | — | No |
| `Files/Images/ACAAcademia_Banner_1.png` | Datos/logs/estado | 0 | — | No |
| `Files/Images/ACAAcademia_Banner_12.png` | Datos/logs/estado | 2511213 | — | No |
| `Files/Images/ACAAcademia_Banner_13.jpg` | Datos/logs/estado | 7189 | — | No |
| `Files/Images/ACAAcademia_Banner_14.jpg` | Datos/logs/estado | 128909 | — | No |
| `Files/Images/ACAAcademia_Banner_14.png` | Datos/logs/estado | 195 | — | No |
| `Files/Images/ACAAcademia_Banner_20.jpg` | Datos/logs/estado | 4902 | — | No |
| `Files/Images/ACAAcademia_Banner_3.jpg` | Datos/logs/estado | 128909 | — | No |
| `Files/Images/ACAAcademia_Banner_31.jpg` | Datos/logs/estado | 134955 | — | No |
| `Files/Images/ACAAcademia_Imagen_1.jpg` | Datos/logs/estado | 35617 | — | No |
| `Files/Images/ACAAcademia_Imagen_1.png` | Datos/logs/estado | 44599 | — | No |
| `Files/Images/ACAAcademia_Imagen_12.png` | Datos/logs/estado | 624165 | — | No |
| `Files/Images/ACAAcademia_Imagen_13.jpg` | Datos/logs/estado | 4902 | — | No |
| `Files/Images/ACAAcademia_Imagen_13.png` | Datos/logs/estado | 0 | — | No |
| `Files/Images/ACAAcademia_Imagen_14.jpg` | Datos/logs/estado | 7189 | — | No |
| `Files/Images/ACAAcademia_Imagen_14.png` | Datos/logs/estado | 305 | — | No |
| `Files/Images/ACAAcademia_Imagen_19.png` | Datos/logs/estado | 256010 | — | No |
| `Files/Images/ACAAcademia_Imagen_2.jpg` | Datos/logs/estado | 135638 | — | No |
| `Files/Images/ACAAcademia_Imagen_20.jpg` | Datos/logs/estado | 4902 | — | No |
| `Files/Images/ACAAcademia_Imagen_28.png` | Datos/logs/estado | 19323 | — | No |
| `Files/Images/ACAAcademia_Imagen_3.jpg` | Datos/logs/estado | 5682 | — | No |
| `Files/Images/ACAAcademia_Imagen_3.png` | Datos/logs/estado | 0 | — | No |
| `Files/Images/ACAAcademia_Imagen_31.png` | Datos/logs/estado | 414748 | — | No |
| `Files/Images/ACAAlumno_Foto_63.png` | Datos/logs/estado | 44599 | — | No |
| `Files/Images/ACACurso_Banner_1.jpg` | Datos/logs/estado | 685879 | — | No |
| `Files/Images/ACACurso_Banner_21.jpg` | Datos/logs/estado | 5541 | — | No |
| `Files/Images/ACACurso_Imagen_1.jpg` | Datos/logs/estado | 263956 | — | No |
| `Files/Images/ACACurso_Imagen_1.png` | Datos/logs/estado | 0 | — | No |
| `Files/Images/ACACurso_Imagen_17.jpg` | Datos/logs/estado | 48996 | — | No |
| `Files/Images/ACACurso_Imagen_21.png` | Datos/logs/estado | 228294 | — | No |
| `Files/Images/ACACurso_Imagen_3.jpg` | Datos/logs/estado | 263956 | — | No |
| `Files/Images/ACACurso_Imagen_3.png` | Datos/logs/estado | 0 | — | No |
| `Files/Images/ACACurso_Imagen_4.jpg` | Datos/logs/estado | 257785 | — | No |
| `Files/Images/ACACurso_Imagen_5.jpg` | Datos/logs/estado | 47613 | — | No |
| `Files/Images/ACACurso_Imagen_6.jpg` | Datos/logs/estado | 261188 | — | No |
| `Files/Images/ACACurso_Imagen_7.png` | Datos/logs/estado | 246 | — | No |
| `Files/Images/BOTBot_Imagen_1.png` | Datos/logs/estado | 11293 | — | No |
| `Files/Images/BOTBot_Imagen_10.png` | Datos/logs/estado | 9807 | — | No |
| `Files/Images/BOTBot_Imagen_11.png` | Datos/logs/estado | 104626 | — | No |
| `Files/Images/BOTBot_Imagen_12.png` | Datos/logs/estado | 97586 | — | No |
| `Files/Images/BOTBot_Imagen_2.png` | Datos/logs/estado | 9161 | — | No |
| `Files/Images/BOTBot_Imagen_5.png` | Datos/logs/estado | 8633 | — | No |
| `Files/Images/BOTBot_Imagen_6.png` | Datos/logs/estado | 151361 | — | No |
| `Files/Images/BOTBot_Imagen_7.png` | Datos/logs/estado | 148945 | — | No |
| `Files/Images/BOTBot_Imagen_8.png` | Datos/logs/estado | 109995 | — | No |
| `Files/Images/BOTBot_Imagen_9.png` | Datos/logs/estado | 9837 | — | No |
| `Files/Images/BOTCategoria_Imagen_1.jpg` | Datos/logs/estado | 168467 | — | No |
| `Files/Images/BOTCategoria_Imagen_1.png` | Datos/logs/estado | 6452562 | — | No |
| `Files/Images/BOTCategoria_Imagen_2.jpg` | Datos/logs/estado | 36747 | — | No |
| `Files/Images/BOTCategoria_Imagen_2.png` | Datos/logs/estado | 2511213 | — | No |
| `Files/Images/BOTCategoria_Imagen_3.jpg` | Datos/logs/estado | 6495 | — | No |
| `Files/Images/BOTCategoria_Imagen_3.png` | Datos/logs/estado | 2760712 | — | No |
| `Files/Images/BOTCategoria_Imagen_4.jpg` | Datos/logs/estado | 5602 | — | No |
| `Files/Images/BOTCategoria_Imagen_4.png` | Datos/logs/estado | 2373581 | — | No |
| `Files/Images/CURHoja_Imagen_36.jpg` | Datos/logs/estado | 11065 | — | No |
| `Files/Images/CURHoja_Imagen_39.jpg` | Datos/logs/estado | 17437 | — | No |
| `Files/Images/CURHoja_Imagen_9.jpg` | Datos/logs/estado | 23076 | — | No |
| `Files/Images/EJETema_ImagenIcono_1.jpg` | Datos/logs/estado | 1042474 | — | No |
| `Files/Images/EJETema_ImagenIcono_1.png` | Datos/logs/estado | 10056 | — | No |
| `Files/Images/EJETema_ImagenIcono_12.png` | Datos/logs/estado | 664189 | — | No |
| `Files/Images/EJETema_ImagenIcono_2.png` | Datos/logs/estado | 5461 | — | No |
| `Files/Images/EJETema_ImagenIcono_3.png` | Datos/logs/estado | 8137 | — | No |
| `Files/Images/EJETema_ImagenIcono_4.png` | Datos/logs/estado | 8946 | — | No |
| `Files/Images/EJETema_ImagenIcono_5.png` | Datos/logs/estado | 8671 | — | No |
| `Files/Images/EJETema_ImagenIcono_6.png` | Datos/logs/estado | 10037 | — | No |
| `Files/Images/EJETema_ImagenIcono_7.png` | Datos/logs/estado | 20123 | — | No |
| `Files/Images/EJETema_ImagenIcono_8.jpeg` | Datos/logs/estado | 130496 | — | No |
| `Files/Images/GENAnuncio_Imagen_1.jpeg` | Datos/logs/estado | 18950 | — | No |
| `Files/Images/GENAnuncio_Imagen_1.jpg` | Datos/logs/estado | 446534 | — | No |
| `Files/Images/GENAnuncio_Imagen_10.jpg` | Datos/logs/estado | 1715744 | — | No |
| `Files/Images/GENAnuncio_Imagen_2.jpeg` | Datos/logs/estado | 18950 | — | No |
| `Files/Images/GENAnuncio_Imagen_2.jpg` | Datos/logs/estado | 47613 | — | No |
| `Files/Images/GENAnuncio_Imagen_3.jpeg` | Datos/logs/estado | 27455 | — | No |
| `Files/Images/GENAnuncio_Imagen_3.jpg` | Datos/logs/estado | 41347 | — | No |
| `Files/Images/GENAnuncio_Imagen_4.jpg` | Datos/logs/estado | 128909 | — | No |
| `Files/Images/GENAnuncio_Imagen_5.jpg` | Datos/logs/estado | 128909 | — | No |
| `Files/Images/GENAnuncio_Imagen_6.jpg` | Datos/logs/estado | 384836 | — | No |
| `Files/Images/GENAnuncio_Imagen_7.jpg` | Datos/logs/estado | 81569 | — | No |
| `Files/Images/GENAnuncio_Imagen_8.jpg` | Datos/logs/estado | 6892404 | — | No |
| `Files/Images/GENAnuncio_Imagen_9.jpeg` | Datos/logs/estado | 46366 | — | No |
| `Files/Images/GENTransmision_Imagen_1.jpg` | Datos/logs/estado | 7189 | — | No |
| `Files/Images/GENTransmision_Imagen_3.JPG` | Datos/logs/estado | 102943 | — | No |
| `Files/Images/GENTransmision_Imagen_4.JPG` | Datos/logs/estado | 357909 | — | No |
| `Files/Images/GENTransmision_Imagen_5.jpg` | Datos/logs/estado | 4902 | — | No |
| `Files/Images/GENTransmision_Imagen_7.jpg` | Datos/logs/estado | 81569 | — | No |
| `Files/Images/LECCategoria_ImagenIcono_1.png` | Datos/logs/estado | 2931 | — | No |
| `Files/Images/LECCategoria_ImagenIcono_2.png` | Datos/logs/estado | 17855 | — | No |
| `Files/Images/LECCategoria_ImagenIcono_3.png` | Datos/logs/estado | 20123 | — | No |
| `Files/Images/LECCategoria_ImagenIcono_4.png` | Datos/logs/estado | 20123 | — | No |
| `Files/Images/LECCategoria_ImagenIcono_6.png` | Datos/logs/estado | 27462 | — | No |
| `Files/Images/LECLeccion_ImagenIcono_1.png` | Datos/logs/estado | 2931 | — | No |
| `Files/Images/LECLeccion_ImagenIcono_2.png` | Datos/logs/estado | 10037 | — | No |
| `Files/Images/LECLeccion_ImagenIcono_3.png` | Datos/logs/estado | 13713 | — | No |
| `Files/Images/LECLeccion_ImagenIcono_4.png` | Datos/logs/estado | 20123 | — | No |
| `Files/Images/LECLeccion_ImagenIcono_5.png` | Datos/logs/estado | 17855 | — | No |
| `Files/Images/LECLeccion_ImagenIcono_6.png` | Datos/logs/estado | 8671 | — | No |
| `Files/Images/LECLeccion_ImagenIcono_7.png` | Datos/logs/estado | 664189 | — | No |
| `Files/Images/LECLeccion_ImagenPieza_1.png` | Datos/logs/estado | 20123 | — | No |
| `Files/Images/LECLeccion_ImagenPieza_2.png` | Datos/logs/estado | 13713 | — | No |
| `Files/Images/LECLeccion_ImagenPieza_4.gif` | Datos/logs/estado | 49301 | — | No |
| `Files/Images/LECLeccion_ImagenPieza_6.png` | Datos/logs/estado | 20123 | — | No |
| `Files/Images/LECLeccion_ImagenPieza_7.gif` | Datos/logs/estado | 177251 | — | No |
| `Files/Images/Pais_Bandera_1.jpeg` | Datos/logs/estado | 6157 | — | No |
| `Files/Images/Pais_Bandera_1.png` | Datos/logs/estado | 51189 | — | No |
| `Files/Images/TABBorde_Imagen_1.png` | Datos/logs/estado | 6452562 | — | No |
| `Files/Images/TABBorde_Imagen_10.png` | Datos/logs/estado | 2369823 | — | No |
| `Files/Images/TABBorde_Imagen_11.png` | Datos/logs/estado | 2196963 | — | No |
| `Files/Images/TABBorde_Imagen_12.png` | Datos/logs/estado | 2526847 | — | No |
| `Files/Images/TABBorde_Imagen_13.png` | Datos/logs/estado | 2324441 | — | No |
| `Files/Images/TABBorde_Imagen_14.png` | Datos/logs/estado | 2122047 | — | No |
| `Files/Images/TABBorde_Imagen_15.png` | Datos/logs/estado | 2644133 | — | No |
| `Files/Images/TABBorde_Imagen_16.png` | Datos/logs/estado | 2403810 | — | No |
| `Files/Images/TABBorde_Imagen_17.png` | Datos/logs/estado | 2541035 | — | No |
| `Files/Images/TABBorde_Imagen_18.png` | Datos/logs/estado | 2272058 | — | No |
| `Files/Images/TABBorde_Imagen_19.png` | Datos/logs/estado | 2689089 | — | No |
| `Files/Images/TABBorde_Imagen_2.png` | Datos/logs/estado | 2373581 | — | No |
| `Files/Images/TABBorde_Imagen_20.png` | Datos/logs/estado | 1919544 | — | No |
| `Files/Images/TABBorde_Imagen_21.png` | Datos/logs/estado | 2077004 | — | No |
| `Files/Images/TABBorde_Imagen_22.png` | Datos/logs/estado | 1781788 | — | No |
| `Files/Images/TABBorde_Imagen_23.png` | Datos/logs/estado | 2148003 | — | No |
| `Files/Images/TABBorde_Imagen_24.png` | Datos/logs/estado | 2277822 | — | No |
| `Files/Images/TABBorde_Imagen_25.png` | Datos/logs/estado | 2740507 | — | No |
| `Files/Images/TABBorde_Imagen_26.png` | Datos/logs/estado | 2336083 | — | No |
| `Files/Images/TABBorde_Imagen_27.png` | Datos/logs/estado | 2274766 | — | No |
| `Files/Images/TABBorde_Imagen_28.png` | Datos/logs/estado | 2368149 | — | No |
| `Files/Images/TABBorde_Imagen_29.png` | Datos/logs/estado | 2368149 | — | No |
| `Files/Images/TABBorde_Imagen_3.jpg` | Datos/logs/estado | 22650 | — | No |
| `Files/Images/TABBorde_Imagen_3.png` | Datos/logs/estado | 2511213 | — | No |
| `Files/Images/TABBorde_Imagen_30.png` | Datos/logs/estado | 2026895 | — | No |
| `Files/Images/TABBorde_Imagen_31.png` | Datos/logs/estado | 1785920 | — | No |
| `Files/Images/TABBorde_Imagen_32.png` | Datos/logs/estado | 2287914 | — | No |
| `Files/Images/TABBorde_Imagen_33.png` | Datos/logs/estado | 2122240 | — | No |
| `Files/Images/TABBorde_Imagen_34.png` | Datos/logs/estado | 2029762 | — | No |
| `Files/Images/TABBorde_Imagen_35.png` | Datos/logs/estado | 1983015 | — | No |
| `Files/Images/TABBorde_Imagen_36.png` | Datos/logs/estado | 2327465 | — | No |
| `Files/Images/TABBorde_Imagen_37.png` | Datos/logs/estado | 2441834 | — | No |
| `Files/Images/TABBorde_Imagen_38.png` | Datos/logs/estado | 1908596 | — | No |
| `Files/Images/TABBorde_Imagen_39.png` | Datos/logs/estado | 1970704 | — | No |
| `Files/Images/TABBorde_Imagen_4.png` | Datos/logs/estado | 2448842 | — | No |
| `Files/Images/TABBorde_Imagen_40.png` | Datos/logs/estado | 2057176 | — | No |
| `Files/Images/TABBorde_Imagen_41.png` | Datos/logs/estado | 2643480 | — | No |
| `Files/Images/TABBorde_Imagen_42.png` | Datos/logs/estado | 2008753 | — | No |
| `Files/Images/TABBorde_Imagen_43.png` | Datos/logs/estado | 2676248 | — | No |
| `Files/Images/TABBorde_Imagen_44.png` | Datos/logs/estado | 2684468 | — | No |
| `Files/Images/TABBorde_Imagen_45.png` | Datos/logs/estado | 2337011 | — | No |
| `Files/Images/TABBorde_Imagen_46.png` | Datos/logs/estado | 2511427 | — | No |
| `Files/Images/TABBorde_Imagen_47.png` | Datos/logs/estado | 2092844 | — | No |
| `Files/Images/TABBorde_Imagen_48.png` | Datos/logs/estado | 2007397 | — | No |
| `Files/Images/TABBorde_Imagen_49.png` | Datos/logs/estado | 2229562 | — | No |
| `Files/Images/TABBorde_Imagen_5.png` | Datos/logs/estado | 1805732 | — | No |
| `Files/Images/TABBorde_Imagen_50.png` | Datos/logs/estado | 2353265 | — | No |
| `Files/Images/TABBorde_Imagen_51.png` | Datos/logs/estado | 1833420 | — | No |
| `Files/Images/TABBorde_Imagen_52.png` | Datos/logs/estado | 2132175 | — | No |
| `Files/Images/TABBorde_Imagen_53.png` | Datos/logs/estado | 1616338 | — | No |
| `Files/Images/TABBorde_Imagen_54.png` | Datos/logs/estado | 2182455 | — | No |
| `Files/Images/TABBorde_Imagen_55.png` | Datos/logs/estado | 1686807 | — | No |
| `Files/Images/TABBorde_Imagen_56.png` | Datos/logs/estado | 1509634 | — | No |
| `Files/Images/TABBorde_Imagen_57.png` | Datos/logs/estado | 1572721 | — | No |
| `Files/Images/TABBorde_Imagen_58.png` | Datos/logs/estado | 2053877 | — | No |
| `Files/Images/TABBorde_Imagen_59.png` | Datos/logs/estado | 1863733 | — | No |
| `Files/Images/TABBorde_Imagen_6.png` | Datos/logs/estado | 2102529 | — | No |
| `Files/Images/TABBorde_Imagen_60.png` | Datos/logs/estado | 1758782 | — | No |
| `Files/Images/TABBorde_Imagen_61.png` | Datos/logs/estado | 1926648 | — | No |
| `Files/Images/TABBorde_Imagen_62.png` | Datos/logs/estado | 1633265 | — | No |
| `Files/Images/TABBorde_Imagen_63.png` | Datos/logs/estado | 1924987 | — | No |
| `Files/Images/TABBorde_Imagen_64.png` | Datos/logs/estado | 2142801 | — | No |
| `Files/Images/TABBorde_Imagen_65.png` | Datos/logs/estado | 1784519 | — | No |
| `Files/Images/TABBorde_Imagen_66.png` | Datos/logs/estado | 1765314 | — | No |
| `Files/Images/TABBorde_Imagen_67.png` | Datos/logs/estado | 2159426 | — | No |
| `Files/Images/TABBorde_Imagen_68.png` | Datos/logs/estado | 1731783 | — | No |
| `Files/Images/TABBorde_Imagen_69.png` | Datos/logs/estado | 1690692 | — | No |
| `Files/Images/TABBorde_Imagen_7.png` | Datos/logs/estado | 2355754 | — | No |
| `Files/Images/TABBorde_Imagen_70.png` | Datos/logs/estado | 2213114 | — | No |
| `Files/Images/TABBorde_Imagen_71.png` | Datos/logs/estado | 2153529 | — | No |
| `Files/Images/TABBorde_Imagen_72.png` | Datos/logs/estado | 1524857 | — | No |
| `Files/Images/TABBorde_Imagen_73.png` | Datos/logs/estado | 1943726 | — | No |
| `Files/Images/TABBorde_Imagen_74.png` | Datos/logs/estado | 1779865 | — | No |
| `Files/Images/TABBorde_Imagen_75.png` | Datos/logs/estado | 1202975 | — | No |
| `Files/Images/TABBorde_Imagen_76.png` | Datos/logs/estado | 1798669 | — | No |
| `Files/Images/TABBorde_Imagen_77.png` | Datos/logs/estado | 1983148 | — | No |
| `Files/Images/TABBorde_Imagen_78.png` | Datos/logs/estado | 1422189 | — | No |
| `Files/Images/TABBorde_Imagen_79.png` | Datos/logs/estado | 2133115 | — | No |
| `Files/Images/TABBorde_Imagen_8.png` | Datos/logs/estado | 2018077 | — | No |
| `Files/Images/TABBorde_Imagen_80.png` | Datos/logs/estado | 1745024 | — | No |
| `Files/Images/TABBorde_Imagen_81.png` | Datos/logs/estado | 1641117 | — | No |
| `Files/Images/TABBorde_Imagen_82.png` | Datos/logs/estado | 1133975 | — | No |
| `Files/Images/TABBorde_Imagen_83.png` | Datos/logs/estado | 1562257 | — | No |
| `Files/Images/TABBorde_Imagen_84.png` | Datos/logs/estado | 1226635 | — | No |
| `Files/Images/TABBorde_Imagen_85.png` | Datos/logs/estado | 1624959 | — | No |
| `Files/Images/TABBorde_Imagen_86.png` | Datos/logs/estado | 1960181 | — | No |
| `Files/Images/TABBorde_Imagen_87.png` | Datos/logs/estado | 1685874 | — | No |
| `Files/Images/TABBorde_Imagen_88.png` | Datos/logs/estado | 1604641 | — | No |
| `Files/Images/TABBorde_Imagen_89.png` | Datos/logs/estado | 2051371 | — | No |
| `Files/Images/TABBorde_Imagen_9.png` | Datos/logs/estado | 2674662 | — | No |
| `Files/Images/TABBorde_Imagen_90.png` | Datos/logs/estado | 1599943 | — | No |
| `Files/Images/TABPieza_Imagen_1.jpg` | Datos/logs/estado | 146246 | — | No |
| `Files/Images/TABPieza_Imagen_1.png` | Datos/logs/estado | 120852 | — | No |
| `Files/Images/TABPieza_Imagen_10.png` | Datos/logs/estado | 151361 | — | No |
| `Files/Images/TABPieza_Imagen_100.png` | Datos/logs/estado | 19463 | — | No |
| `Files/Images/TABPieza_Imagen_101.png` | Datos/logs/estado | 27590 | — | No |
| `Files/Images/TABPieza_Imagen_102.png` | Datos/logs/estado | 24502 | — | No |
| `Files/Images/TABPieza_Imagen_103.png` | Datos/logs/estado | 23169 | — | No |
| `Files/Images/TABPieza_Imagen_104.png` | Datos/logs/estado | 26507 | — | No |
| `Files/Images/TABPieza_Imagen_105.png` | Datos/logs/estado | 29325 | — | No |
| `Files/Images/TABPieza_Imagen_106.png` | Datos/logs/estado | 16975 | — | No |
| `Files/Images/TABPieza_Imagen_107.png` | Datos/logs/estado | 24925 | — | No |
| `Files/Images/TABPieza_Imagen_108.png` | Datos/logs/estado | 26728 | — | No |
| `Files/Images/TABPieza_Imagen_109.png` | Datos/logs/estado | 38338 | — | No |
| `Files/Images/TABPieza_Imagen_11.png` | Datos/logs/estado | 130251 | — | No |
| `Files/Images/TABPieza_Imagen_110.png` | Datos/logs/estado | 42069 | — | No |
| `Files/Images/TABPieza_Imagen_111.png` | Datos/logs/estado | 36060 | — | No |
| `Files/Images/TABPieza_Imagen_112.png` | Datos/logs/estado | 31421 | — | No |
| `Files/Images/TABPieza_Imagen_113.png` | Datos/logs/estado | 46965 | — | No |
| `Files/Images/TABPieza_Imagen_114.png` | Datos/logs/estado | 36283 | — | No |
| `Files/Images/TABPieza_Imagen_115.png` | Datos/logs/estado | 21166 | — | No |
| `Files/Images/TABPieza_Imagen_116.png` | Datos/logs/estado | 19540 | — | No |
| `Files/Images/TABPieza_Imagen_117.png` | Datos/logs/estado | 26433 | — | No |
| `Files/Images/TABPieza_Imagen_118.png` | Datos/logs/estado | 15907 | — | No |
| `Files/Images/TABPieza_Imagen_119.png` | Datos/logs/estado | 20761 | — | No |
| `Files/Images/TABPieza_Imagen_12.png` | Datos/logs/estado | 149774 | — | No |
| `Files/Images/TABPieza_Imagen_120.png` | Datos/logs/estado | 24965 | — | No |
| `Files/Images/TABPieza_Imagen_121.png` | Datos/logs/estado | 27483 | — | No |
| `Files/Images/TABPieza_Imagen_122.png` | Datos/logs/estado | 39079 | — | No |
| `Files/Images/TABPieza_Imagen_123.png` | Datos/logs/estado | 39385 | — | No |
| `Files/Images/TABPieza_Imagen_124.png` | Datos/logs/estado | 24260 | — | No |
| `Files/Images/TABPieza_Imagen_125.png` | Datos/logs/estado | 31021 | — | No |
| `Files/Images/TABPieza_Imagen_126.png` | Datos/logs/estado | 25897 | — | No |
| `Files/Images/TABPieza_Imagen_127.png` | Datos/logs/estado | 15877 | — | No |
| `Files/Images/TABPieza_Imagen_128.png` | Datos/logs/estado | 26194 | — | No |
| `Files/Images/TABPieza_Imagen_129.png` | Datos/logs/estado | 18695 | — | No |
| `Files/Images/TABPieza_Imagen_13.png` | Datos/logs/estado | 130400 | — | No |
| `Files/Images/TABPieza_Imagen_130.png` | Datos/logs/estado | 10944 | — | No |
| `Files/Images/TABPieza_Imagen_131.png` | Datos/logs/estado | 22252 | — | No |
| `Files/Images/TABPieza_Imagen_132.png` | Datos/logs/estado | 14829 | — | No |
| `Files/Images/TABPieza_Imagen_133.png` | Datos/logs/estado | 20083 | — | No |
| `Files/Images/TABPieza_Imagen_134.png` | Datos/logs/estado | 23594 | — | No |
| `Files/Images/TABPieza_Imagen_135.png` | Datos/logs/estado | 21211 | — | No |
| `Files/Images/TABPieza_Imagen_136.png` | Datos/logs/estado | 15946 | — | No |
| `Files/Images/TABPieza_Imagen_137.png` | Datos/logs/estado | 18814 | — | No |
| `Files/Images/TABPieza_Imagen_138.png` | Datos/logs/estado | 18658 | — | No |
| `Files/Images/TABPieza_Imagen_139.png` | Datos/logs/estado | 27002 | — | No |
| `Files/Images/TABPieza_Imagen_14.png` | Datos/logs/estado | 33189 | — | No |
| `Files/Images/TABPieza_Imagen_140.png` | Datos/logs/estado | 26763 | — | No |
| `Files/Images/TABPieza_Imagen_141.png` | Datos/logs/estado | 30084 | — | No |
| `Files/Images/TABPieza_Imagen_142.png` | Datos/logs/estado | 23226 | — | No |
| `Files/Images/TABPieza_Imagen_143.png` | Datos/logs/estado | 26241 | — | No |
| `Files/Images/TABPieza_Imagen_144.png` | Datos/logs/estado | 23736 | — | No |
| `Files/Images/TABPieza_Imagen_145.png` | Datos/logs/estado | 48520 | — | No |
| `Files/Images/TABPieza_Imagen_146.png` | Datos/logs/estado | 43939 | — | No |
| `Files/Images/TABPieza_Imagen_147.png` | Datos/logs/estado | 51964 | — | No |
| `Files/Images/TABPieza_Imagen_148.png` | Datos/logs/estado | 45377 | — | No |
| `Files/Images/TABPieza_Imagen_149.png` | Datos/logs/estado | 49174 | — | No |
| `Files/Images/TABPieza_Imagen_15.png` | Datos/logs/estado | 39879 | — | No |
| `Files/Images/TABPieza_Imagen_150.png` | Datos/logs/estado | 54727 | — | No |
| `Files/Images/TABPieza_Imagen_151.png` | Datos/logs/estado | 12006 | — | No |
| `Files/Images/TABPieza_Imagen_152.png` | Datos/logs/estado | 14842 | — | No |
| `Files/Images/TABPieza_Imagen_153.png` | Datos/logs/estado | 16058 | — | No |
| `Files/Images/TABPieza_Imagen_154.png` | Datos/logs/estado | 11491 | — | No |
| `Files/Images/TABPieza_Imagen_155.png` | Datos/logs/estado | 14015 | — | No |
| `Files/Images/TABPieza_Imagen_156.png` | Datos/logs/estado | 14034 | — | No |
| `Files/Images/TABPieza_Imagen_157.png` | Datos/logs/estado | 25986 | — | No |
| `Files/Images/TABPieza_Imagen_158.png` | Datos/logs/estado | 27146 | — | No |
| `Files/Images/TABPieza_Imagen_159.png` | Datos/logs/estado | 37998 | — | No |
| `Files/Images/TABPieza_Imagen_16.png` | Datos/logs/estado | 41987 | — | No |
| `Files/Images/TABPieza_Imagen_160.png` | Datos/logs/estado | 25547 | — | No |
| `Files/Images/TABPieza_Imagen_161.png` | Datos/logs/estado | 27139 | — | No |
| `Files/Images/TABPieza_Imagen_162.png` | Datos/logs/estado | 28249 | — | No |
| `Files/Images/TABPieza_Imagen_163.png` | Datos/logs/estado | 41306 | — | No |
| `Files/Images/TABPieza_Imagen_164.png` | Datos/logs/estado | 46288 | — | No |
| `Files/Images/TABPieza_Imagen_165.png` | Datos/logs/estado | 50556 | — | No |
| `Files/Images/TABPieza_Imagen_166.png` | Datos/logs/estado | 39220 | — | No |
| `Files/Images/TABPieza_Imagen_167.png` | Datos/logs/estado | 43763 | — | No |
| `Files/Images/TABPieza_Imagen_168.png` | Datos/logs/estado | 47919 | — | No |
| `Files/Images/TABPieza_Imagen_169.png` | Datos/logs/estado | 37461 | — | No |
| `Files/Images/TABPieza_Imagen_17.png` | Datos/logs/estado | 31042 | — | No |
| `Files/Images/TABPieza_Imagen_170.png` | Datos/logs/estado | 44372 | — | No |
| `Files/Images/TABPieza_Imagen_171.png` | Datos/logs/estado | 42307 | — | No |
| `Files/Images/TABPieza_Imagen_172.png` | Datos/logs/estado | 31201 | — | No |
| `Files/Images/TABPieza_Imagen_173.png` | Datos/logs/estado | 43715 | — | No |
| `Files/Images/TABPieza_Imagen_174.png` | Datos/logs/estado | 31459 | — | No |
| `Files/Images/TABPieza_Imagen_175.png` | Datos/logs/estado | 15124 | — | No |
| `Files/Images/TABPieza_Imagen_176.png` | Datos/logs/estado | 20272 | — | No |
| `Files/Images/TABPieza_Imagen_177.png` | Datos/logs/estado | 11753 | — | No |
| `Files/Images/TABPieza_Imagen_178.png` | Datos/logs/estado | 16375 | — | No |
| `Files/Images/TABPieza_Imagen_179.png` | Datos/logs/estado | 15663 | — | No |
| `Files/Images/TABPieza_Imagen_18.png` | Datos/logs/estado | 35902 | — | No |
| `Files/Images/TABPieza_Imagen_180.png` | Datos/logs/estado | 14959 | — | No |
| `Files/Images/TABPieza_Imagen_181.png` | Datos/logs/estado | 26815 | — | No |
| `Files/Images/TABPieza_Imagen_182.png` | Datos/logs/estado | 31780 | — | No |
| `Files/Images/TABPieza_Imagen_183.png` | Datos/logs/estado | 29190 | — | No |
| `Files/Images/TABPieza_Imagen_184.png` | Datos/logs/estado | 28573 | — | No |
| `Files/Images/TABPieza_Imagen_185.png` | Datos/logs/estado | 31383 | — | No |
| `Files/Images/TABPieza_Imagen_186.png` | Datos/logs/estado | 29903 | — | No |
| `Files/Images/TABPieza_Imagen_187.png` | Datos/logs/estado | 51189 | — | No |
| `Files/Images/TABPieza_Imagen_188.png` | Datos/logs/estado | 40413 | — | No |
| `Files/Images/TABPieza_Imagen_189.png` | Datos/logs/estado | 70452 | — | No |
| `Files/Images/TABPieza_Imagen_19.png` | Datos/logs/estado | 40046 | — | No |
| `Files/Images/TABPieza_Imagen_190.png` | Datos/logs/estado | 32109 | — | No |
| `Files/Images/TABPieza_Imagen_191.png` | Datos/logs/estado | 22976 | — | No |
| `Files/Images/TABPieza_Imagen_192.png` | Datos/logs/estado | 53449 | — | No |
| `Files/Images/TABPieza_Imagen_193.png` | Datos/logs/estado | 41643 | — | No |
| `Files/Images/TABPieza_Imagen_194.png` | Datos/logs/estado | 82147 | — | No |
| `Files/Images/TABPieza_Imagen_195.png` | Datos/logs/estado | 22485 | — | No |
| `Files/Images/TABPieza_Imagen_196.png` | Datos/logs/estado | 26362 | — | No |
| `Files/Images/TABPieza_Imagen_197.png` | Datos/logs/estado | 27665 | — | No |
| `Files/Images/TABPieza_Imagen_198.png` | Datos/logs/estado | 15577 | — | No |
| `Files/Images/TABPieza_Imagen_199.png` | Datos/logs/estado | 25254 | — | No |
| `Files/Images/TABPieza_Imagen_2.png` | Datos/logs/estado | 32313 | — | No |
| `Files/Images/TABPieza_Imagen_20.png` | Datos/logs/estado | 31683 | — | No |
| `Files/Images/TABPieza_Imagen_200.png` | Datos/logs/estado | 20209 | — | No |
| `Files/Images/TABPieza_Imagen_201.png` | Datos/logs/estado | 17334 | — | No |
| `Files/Images/TABPieza_Imagen_202.png` | Datos/logs/estado | 27982 | — | No |
| `Files/Images/TABPieza_Imagen_203.png` | Datos/logs/estado | 23717 | — | No |
| `Files/Images/TABPieza_Imagen_204.png` | Datos/logs/estado | 15740 | — | No |
| `Files/Images/TABPieza_Imagen_205.png` | Datos/logs/estado | 24084 | — | No |
| `Files/Images/TABPieza_Imagen_206.png` | Datos/logs/estado | 19658 | — | No |
| `Files/Images/TABPieza_Imagen_207.png` | Datos/logs/estado | 29336 | — | No |
| `Files/Images/TABPieza_Imagen_208.png` | Datos/logs/estado | 38823 | — | No |
| `Files/Images/TABPieza_Imagen_209.png` | Datos/logs/estado | 39112 | — | No |
| `Files/Images/TABPieza_Imagen_21.png` | Datos/logs/estado | 34385 | — | No |
| `Files/Images/TABPieza_Imagen_210.png` | Datos/logs/estado | 24221 | — | No |
| `Files/Images/TABPieza_Imagen_211.png` | Datos/logs/estado | 34687 | — | No |
| `Files/Images/TABPieza_Imagen_212.png` | Datos/logs/estado | 30858 | — | No |
| `Files/Images/TABPieza_Imagen_213.png` | Datos/logs/estado | 21293 | — | No |
| `Files/Images/TABPieza_Imagen_214.png` | Datos/logs/estado | 20705 | — | No |
| `Files/Images/TABPieza_Imagen_215.png` | Datos/logs/estado | 24129 | — | No |
| `Files/Images/TABPieza_Imagen_216.png` | Datos/logs/estado | 18029 | — | No |
| `Files/Images/TABPieza_Imagen_217.png` | Datos/logs/estado | 22835 | — | No |
| `Files/Images/TABPieza_Imagen_218.png` | Datos/logs/estado | 18821 | — | No |
| `Files/Images/TABPieza_Imagen_219.png` | Datos/logs/estado | 45821 | — | No |
| `Files/Images/TABPieza_Imagen_22.png` | Datos/logs/estado | 22363 | — | No |
| `Files/Images/TABPieza_Imagen_220.png` | Datos/logs/estado | 52805 | — | No |
| `Files/Images/TABPieza_Imagen_221.png` | Datos/logs/estado | 56662 | — | No |
| `Files/Images/TABPieza_Imagen_222.png` | Datos/logs/estado | 36682 | — | No |
| `Files/Images/TABPieza_Imagen_223.png` | Datos/logs/estado | 49713 | — | No |
| `Files/Images/TABPieza_Imagen_224.png` | Datos/logs/estado | 48609 | — | No |
| `Files/Images/TABPieza_Imagen_225.png` | Datos/logs/estado | 29802 | — | No |
| `Files/Images/TABPieza_Imagen_226.png` | Datos/logs/estado | 32725 | — | No |
| `Files/Images/TABPieza_Imagen_227.png` | Datos/logs/estado | 40130 | — | No |
| `Files/Images/TABPieza_Imagen_228.png` | Datos/logs/estado | 26270 | — | No |
| `Files/Images/TABPieza_Imagen_229.png` | Datos/logs/estado | 33275 | — | No |
| `Files/Images/TABPieza_Imagen_23.png` | Datos/logs/estado | 34552 | — | No |
| `Files/Images/TABPieza_Imagen_230.png` | Datos/logs/estado | 31672 | — | No |
| `Files/Images/TABPieza_Imagen_231.png` | Datos/logs/estado | 12586 | — | No |
| `Files/Images/TABPieza_Imagen_232.png` | Datos/logs/estado | 16858 | — | No |
| `Files/Images/TABPieza_Imagen_233.png` | Datos/logs/estado | 16576 | — | No |
| `Files/Images/TABPieza_Imagen_234.png` | Datos/logs/estado | 9285 | — | No |
| `Files/Images/TABPieza_Imagen_235.png` | Datos/logs/estado | 14177 | — | No |
| `Files/Images/TABPieza_Imagen_236.png` | Datos/logs/estado | 15255 | — | No |
| `Files/Images/TABPieza_Imagen_237.png` | Datos/logs/estado | 20384 | — | No |
| `Files/Images/TABPieza_Imagen_238.png` | Datos/logs/estado | 22492 | — | No |
| `Files/Images/TABPieza_Imagen_239.png` | Datos/logs/estado | 25107 | — | No |
| `Files/Images/TABPieza_Imagen_24.png` | Datos/logs/estado | 35446 | — | No |
| `Files/Images/TABPieza_Imagen_240.png` | Datos/logs/estado | 13468 | — | No |
| `Files/Images/TABPieza_Imagen_241.png` | Datos/logs/estado | 21663 | — | No |
| `Files/Images/TABPieza_Imagen_242.png` | Datos/logs/estado | 21699 | — | No |
| `Files/Images/TABPieza_Imagen_243.png` | Datos/logs/estado | 35763 | — | No |
| `Files/Images/TABPieza_Imagen_244.png` | Datos/logs/estado | 43284 | — | No |
| `Files/Images/TABPieza_Imagen_245.png` | Datos/logs/estado | 43642 | — | No |
| `Files/Images/TABPieza_Imagen_246.png` | Datos/logs/estado | 31052 | — | No |
| `Files/Images/TABPieza_Imagen_247.png` | Datos/logs/estado | 47519 | — | No |
| `Files/Images/TABPieza_Imagen_248.png` | Datos/logs/estado | 40619 | — | No |
| `Files/Images/TABPieza_Imagen_249.png` | Datos/logs/estado | 23632 | — | No |
| `Files/Images/TABPieza_Imagen_25.png` | Datos/logs/estado | 30414 | — | No |
| `Files/Images/TABPieza_Imagen_250.png` | Datos/logs/estado | 30643 | — | No |
| `Files/Images/TABPieza_Imagen_251.png` | Datos/logs/estado | 34572 | — | No |
| `Files/Images/TABPieza_Imagen_252.png` | Datos/logs/estado | 19741 | — | No |
| `Files/Images/TABPieza_Imagen_253.png` | Datos/logs/estado | 28803 | — | No |
| `Files/Images/TABPieza_Imagen_254.png` | Datos/logs/estado | 28478 | — | No |
| `Files/Images/TABPieza_Imagen_255.png` | Datos/logs/estado | 24628 | — | No |
| `Files/Images/TABPieza_Imagen_256.png` | Datos/logs/estado | 26668 | — | No |
| `Files/Images/TABPieza_Imagen_257.png` | Datos/logs/estado | 32264 | — | No |
| `Files/Images/TABPieza_Imagen_258.png` | Datos/logs/estado | 7520 | — | No |
| `Files/Images/TABPieza_Imagen_259.png` | Datos/logs/estado | 28330 | — | No |
| `Files/Images/TABPieza_Imagen_26.png` | Datos/logs/estado | 32896 | — | No |
| `Files/Images/TABPieza_Imagen_260.png` | Datos/logs/estado | 26319 | — | No |
| `Files/Images/TABPieza_Imagen_261.png` | Datos/logs/estado | 16934 | — | No |
| `Files/Images/TABPieza_Imagen_262.png` | Datos/logs/estado | 18727 | — | No |
| `Files/Images/TABPieza_Imagen_263.png` | Datos/logs/estado | 16913 | — | No |
| `Files/Images/TABPieza_Imagen_264.png` | Datos/logs/estado | 16303 | — | No |
| `Files/Images/TABPieza_Imagen_265.png` | Datos/logs/estado | 19704 | — | No |
| `Files/Images/TABPieza_Imagen_266.png` | Datos/logs/estado | 17989 | — | No |
| `Files/Images/TABPieza_Imagen_267.png` | Datos/logs/estado | 16934 | — | No |
| `Files/Images/TABPieza_Imagen_268.png` | Datos/logs/estado | 18727 | — | No |
| `Files/Images/TABPieza_Imagen_269.png` | Datos/logs/estado | 16913 | — | No |
| `Files/Images/TABPieza_Imagen_27.png` | Datos/logs/estado | 38008 | — | No |
| `Files/Images/TABPieza_Imagen_270.png` | Datos/logs/estado | 16303 | — | No |
| `Files/Images/TABPieza_Imagen_271.png` | Datos/logs/estado | 19704 | — | No |
| `Files/Images/TABPieza_Imagen_272.png` | Datos/logs/estado | 17989 | — | No |
| `Files/Images/TABPieza_Imagen_273.png` | Datos/logs/estado | 19006 | — | No |
| `Files/Images/TABPieza_Imagen_274.png` | Datos/logs/estado | 22580 | — | No |
| `Files/Images/TABPieza_Imagen_275.png` | Datos/logs/estado | 29776 | — | No |
| `Files/Images/TABPieza_Imagen_276.png` | Datos/logs/estado | 16402 | — | No |
| `Files/Images/TABPieza_Imagen_277.png` | Datos/logs/estado | 25338 | — | No |
| `Files/Images/TABPieza_Imagen_278.png` | Datos/logs/estado | 21739 | — | No |
| `Files/Images/TABPieza_Imagen_279.png` | Datos/logs/estado | 32255 | — | No |
| `Files/Images/TABPieza_Imagen_28.png` | Datos/logs/estado | 24468 | — | No |
| `Files/Images/TABPieza_Imagen_280.png` | Datos/logs/estado | 39597 | — | No |
| `Files/Images/TABPieza_Imagen_281.png` | Datos/logs/estado | 28284 | — | No |
| `Files/Images/TABPieza_Imagen_282.png` | Datos/logs/estado | 25091 | — | No |
| `Files/Images/TABPieza_Imagen_283.png` | Datos/logs/estado | 28761 | — | No |
| `Files/Images/TABPieza_Imagen_284.png` | Datos/logs/estado | 40651 | — | No |
| `Files/Images/TABPieza_Imagen_285.png` | Datos/logs/estado | 34389 | — | No |
| `Files/Images/TABPieza_Imagen_286.png` | Datos/logs/estado | 34736 | — | No |
| `Files/Images/TABPieza_Imagen_287.png` | Datos/logs/estado | 46404 | — | No |
| `Files/Images/TABPieza_Imagen_288.png` | Datos/logs/estado | 32653 | — | No |
| `Files/Images/TABPieza_Imagen_289.png` | Datos/logs/estado | 30504 | — | No |
| `Files/Images/TABPieza_Imagen_29.png` | Datos/logs/estado | 30710 | — | No |
| `Files/Images/TABPieza_Imagen_290.png` | Datos/logs/estado | 33323 | — | No |
| `Files/Images/TABPieza_Imagen_291.png` | Datos/logs/estado | 32804 | — | No |
| `Files/Images/TABPieza_Imagen_292.png` | Datos/logs/estado | 38011 | — | No |
| `Files/Images/TABPieza_Imagen_293.png` | Datos/logs/estado | 38535 | — | No |
| `Files/Images/TABPieza_Imagen_294.png` | Datos/logs/estado | 34189 | — | No |
| `Files/Images/TABPieza_Imagen_295.png` | Datos/logs/estado | 31061 | — | No |
| `Files/Images/TABPieza_Imagen_296.png` | Datos/logs/estado | 35772 | — | No |
| `Files/Images/TABPieza_Imagen_297.png` | Datos/logs/estado | 153 | — | No |
| `Files/Images/TABPieza_Imagen_298.png` | Datos/logs/estado | 153 | — | No |
| `Files/Images/TABPieza_Imagen_299.png` | Datos/logs/estado | 153 | — | No |
| `Files/Images/TABPieza_Imagen_3.png` | Datos/logs/estado | 96047 | — | No |
| `Files/Images/TABPieza_Imagen_30.png` | Datos/logs/estado | 29258 | — | No |
| `Files/Images/TABPieza_Imagen_300.png` | Datos/logs/estado | 153 | — | No |
| `Files/Images/TABPieza_Imagen_301.png` | Datos/logs/estado | 153 | — | No |
| `Files/Images/TABPieza_Imagen_302.png` | Datos/logs/estado | 153 | — | No |
| `Files/Images/TABPieza_Imagen_303.png` | Datos/logs/estado | 15900 | — | No |
| `Files/Images/TABPieza_Imagen_304.png` | Datos/logs/estado | 15900 | — | No |
| `Files/Images/TABPieza_Imagen_305.png` | Datos/logs/estado | 15900 | — | No |
| `Files/Images/TABPieza_Imagen_306.png` | Datos/logs/estado | 15900 | — | No |
| `Files/Images/TABPieza_Imagen_307.png` | Datos/logs/estado | 15900 | — | No |
| `Files/Images/TABPieza_Imagen_308.png` | Datos/logs/estado | 15900 | — | No |
| `Files/Images/TABPieza_Imagen_31.png` | Datos/logs/estado | 17611 | — | No |
| `Files/Images/TABPieza_Imagen_32.png` | Datos/logs/estado | 25852 | — | No |
| `Files/Images/TABPieza_Imagen_33.png` | Datos/logs/estado | 15872 | — | No |
| `Files/Images/TABPieza_Imagen_34.png` | Datos/logs/estado | 14764 | — | No |
| `Files/Images/TABPieza_Imagen_35.png` | Datos/logs/estado | 22414 | — | No |
| `Files/Images/TABPieza_Imagen_36.png` | Datos/logs/estado | 18210 | — | No |
| `Files/Images/TABPieza_Imagen_37.png` | Datos/logs/estado | 26023 | — | No |
| `Files/Images/TABPieza_Imagen_38.png` | Datos/logs/estado | 32753 | — | No |
| `Files/Images/TABPieza_Imagen_39.png` | Datos/logs/estado | 29297 | — | No |
| `Files/Images/TABPieza_Imagen_4.png` | Datos/logs/estado | 103272 | — | No |
| `Files/Images/TABPieza_Imagen_40.png` | Datos/logs/estado | 19269 | — | No |
| `Files/Images/TABPieza_Imagen_41.png` | Datos/logs/estado | 32896 | — | No |
| `Files/Images/TABPieza_Imagen_42.png` | Datos/logs/estado | 34339 | — | No |
| `Files/Images/TABPieza_Imagen_43.png` | Datos/logs/estado | 27901 | — | No |
| `Files/Images/TABPieza_Imagen_44.png` | Datos/logs/estado | 29345 | — | No |
| `Files/Images/TABPieza_Imagen_45.png` | Datos/logs/estado | 44462 | — | No |
| `Files/Images/TABPieza_Imagen_46.png` | Datos/logs/estado | 18988 | — | No |
| `Files/Images/TABPieza_Imagen_47.png` | Datos/logs/estado | 26641 | — | No |
| `Files/Images/TABPieza_Imagen_48.png` | Datos/logs/estado | 30323 | — | No |
| `Files/Images/TABPieza_Imagen_49.png` | Datos/logs/estado | 33937 | — | No |
| `Files/Images/TABPieza_Imagen_5.png` | Datos/logs/estado | 85135 | — | No |
| `Files/Images/TABPieza_Imagen_50.png` | Datos/logs/estado | 37419 | — | No |
| `Files/Images/TABPieza_Imagen_51.png` | Datos/logs/estado | 35939 | — | No |
| `Files/Images/TABPieza_Imagen_52.png` | Datos/logs/estado | 27502 | — | No |
| `Files/Images/TABPieza_Imagen_53.png` | Datos/logs/estado | 35312 | — | No |
| `Files/Images/TABPieza_Imagen_54.png` | Datos/logs/estado | 33127 | — | No |
| `Files/Images/TABPieza_Imagen_55.png` | Datos/logs/estado | 30208 | — | No |
| `Files/Images/TABPieza_Imagen_56.png` | Datos/logs/estado | 34374 | — | No |
| `Files/Images/TABPieza_Imagen_57.png` | Datos/logs/estado | 32828 | — | No |
| `Files/Images/TABPieza_Imagen_58.png` | Datos/logs/estado | 28484 | — | No |
| `Files/Images/TABPieza_Imagen_59.png` | Datos/logs/estado | 36391 | — | No |
| `Files/Images/TABPieza_Imagen_6.png` | Datos/logs/estado | 96291 | — | No |
| `Files/Images/TABPieza_Imagen_60.png` | Datos/logs/estado | 37417 | — | No |
| `Files/Images/TABPieza_Imagen_61.png` | Datos/logs/estado | 36574 | — | No |
| `Files/Images/TABPieza_Imagen_62.png` | Datos/logs/estado | 37659 | — | No |
| `Files/Images/TABPieza_Imagen_63.png` | Datos/logs/estado | 38862 | — | No |
| `Files/Images/TABPieza_Imagen_64.png` | Datos/logs/estado | 29750 | — | No |
| `Files/Images/TABPieza_Imagen_65.png` | Datos/logs/estado | 36788 | — | No |
| `Files/Images/TABPieza_Imagen_66.png` | Datos/logs/estado | 33184 | — | No |
| `Files/Images/TABPieza_Imagen_67.png` | Datos/logs/estado | 28548 | — | No |
| `Files/Images/TABPieza_Imagen_68.png` | Datos/logs/estado | 34882 | — | No |
| `Files/Images/TABPieza_Imagen_69.png` | Datos/logs/estado | 39753 | — | No |
| `Files/Images/TABPieza_Imagen_7.png` | Datos/logs/estado | 101666 | — | No |
| `Files/Images/TABPieza_Imagen_70.png` | Datos/logs/estado | 25191 | — | No |
| `Files/Images/TABPieza_Imagen_71.png` | Datos/logs/estado | 32783 | — | No |
| `Files/Images/TABPieza_Imagen_72.png` | Datos/logs/estado | 37289 | — | No |
| `Files/Images/TABPieza_Imagen_73.png` | Datos/logs/estado | 127470 | — | No |
| `Files/Images/TABPieza_Imagen_74.png` | Datos/logs/estado | 148945 | — | No |
| `Files/Images/TABPieza_Imagen_75.png` | Datos/logs/estado | 148012 | — | No |
| `Files/Images/TABPieza_Imagen_76.png` | Datos/logs/estado | 105318 | — | No |
| `Files/Images/TABPieza_Imagen_77.png` | Datos/logs/estado | 147968 | — | No |
| `Files/Images/TABPieza_Imagen_78.png` | Datos/logs/estado | 135698 | — | No |
| `Files/Images/TABPieza_Imagen_79.png` | Datos/logs/estado | 61301 | — | No |
| `Files/Images/TABPieza_Imagen_8.png` | Datos/logs/estado | 111103 | — | No |
| `Files/Images/TABPieza_Imagen_80.png` | Datos/logs/estado | 82240 | — | No |
| `Files/Images/TABPieza_Imagen_81.png` | Datos/logs/estado | 64232 | — | No |
| `Files/Images/TABPieza_Imagen_82.png` | Datos/logs/estado | 34610 | — | No |
| `Files/Images/TABPieza_Imagen_83.png` | Datos/logs/estado | 75281 | — | No |
| `Files/Images/TABPieza_Imagen_84.png` | Datos/logs/estado | 62812 | — | No |
| `Files/Images/TABPieza_Imagen_85.png` | Datos/logs/estado | 15632 | — | No |
| `Files/Images/TABPieza_Imagen_86.png` | Datos/logs/estado | 18911 | — | No |
| `Files/Images/TABPieza_Imagen_87.png` | Datos/logs/estado | 16739 | — | No |
| `Files/Images/TABPieza_Imagen_88.png` | Datos/logs/estado | 12111 | — | No |
| `Files/Images/TABPieza_Imagen_89.png` | Datos/logs/estado | 16805 | — | No |
| `Files/Images/TABPieza_Imagen_9.png` | Datos/logs/estado | 135928 | — | No |
| `Files/Images/TABPieza_Imagen_90.png` | Datos/logs/estado | 15088 | — | No |
| `Files/Images/TABPieza_Imagen_91.png` | Datos/logs/estado | 19126 | — | No |
| `Files/Images/TABPieza_Imagen_92.png` | Datos/logs/estado | 24076 | — | No |
| `Files/Images/TABPieza_Imagen_93.png` | Datos/logs/estado | 18678 | — | No |
| `Files/Images/TABPieza_Imagen_94.png` | Datos/logs/estado | 11536 | — | No |
| `Files/Images/TABPieza_Imagen_95.png` | Datos/logs/estado | 24507 | — | No |
| `Files/Images/TABPieza_Imagen_96.png` | Datos/logs/estado | 18921 | — | No |
| `Files/Images/TABPieza_Imagen_97.png` | Datos/logs/estado | 20112 | — | No |
| `Files/Images/TABPieza_Imagen_98.png` | Datos/logs/estado | 25915 | — | No |
| `Files/Images/TABPieza_Imagen_99.png` | Datos/logs/estado | 21077 | — | No |
| `Files/Images/TABTablero_ImagenFondo_1.jpg` | Datos/logs/estado | 459056 | — | No |
| `Files/Images/TABTablero_ImagenFondo_10.png` | Datos/logs/estado | 2429086 | — | No |
| `Files/Images/TABTablero_ImagenFondo_100.png` | Datos/logs/estado | 2064283 | — | No |
| `Files/Images/TABTablero_ImagenFondo_11.png` | Datos/logs/estado | 2534139 | — | No |
| `Files/Images/TABTablero_ImagenFondo_12.png` | Datos/logs/estado | 2077856 | — | No |
| `Files/Images/TABTablero_ImagenFondo_13.png` | Datos/logs/estado | 2393883 | — | No |
| `Files/Images/TABTablero_ImagenFondo_14.png` | Datos/logs/estado | 2190402 | — | No |
| `Files/Images/TABTablero_ImagenFondo_15.png` | Datos/logs/estado | 2334944 | — | No |
| `Files/Images/TABTablero_ImagenFondo_16.png` | Datos/logs/estado | 2544428 | — | No |
| `Files/Images/TABTablero_ImagenFondo_17.png` | Datos/logs/estado | 2714201 | — | No |
| `Files/Images/TABTablero_ImagenFondo_18.png` | Datos/logs/estado | 2064543 | — | No |
| `Files/Images/TABTablero_ImagenFondo_19.png` | Datos/logs/estado | 2844504 | — | No |
| `Files/Images/TABTablero_ImagenFondo_2.jpg` | Datos/logs/estado | 60310 | — | No |
| `Files/Images/TABTablero_ImagenFondo_20.png` | Datos/logs/estado | 2517594 | — | No |
| `Files/Images/TABTablero_ImagenFondo_21.png` | Datos/logs/estado | 2437541 | — | No |
| `Files/Images/TABTablero_ImagenFondo_22.png` | Datos/logs/estado | 2518643 | — | No |
| `Files/Images/TABTablero_ImagenFondo_23.png` | Datos/logs/estado | 2597421 | — | No |
| `Files/Images/TABTablero_ImagenFondo_24.png` | Datos/logs/estado | 2501763 | — | No |
| `Files/Images/TABTablero_ImagenFondo_25.png` | Datos/logs/estado | 2952511 | — | No |
| `Files/Images/TABTablero_ImagenFondo_26.png` | Datos/logs/estado | 2551132 | — | No |
| `Files/Images/TABTablero_ImagenFondo_27.png` | Datos/logs/estado | 2600608 | — | No |
| `Files/Images/TABTablero_ImagenFondo_28.png` | Datos/logs/estado | 2304973 | — | No |
| `Files/Images/TABTablero_ImagenFondo_29.png` | Datos/logs/estado | 2843453 | — | No |
| `Files/Images/TABTablero_ImagenFondo_3.png` | Datos/logs/estado | 2029771 | — | No |
| `Files/Images/TABTablero_ImagenFondo_30.png` | Datos/logs/estado | 2055178 | — | No |
| `Files/Images/TABTablero_ImagenFondo_31.png` | Datos/logs/estado | 2436332 | — | No |
| `Files/Images/TABTablero_ImagenFondo_32.png` | Datos/logs/estado | 1995826 | — | No |
| `Files/Images/TABTablero_ImagenFondo_33.png` | Datos/logs/estado | 2470523 | — | No |
| `Files/Images/TABTablero_ImagenFondo_34.png` | Datos/logs/estado | 2783629 | — | No |
| `Files/Images/TABTablero_ImagenFondo_35.png` | Datos/logs/estado | 2931750 | — | No |
| `Files/Images/TABTablero_ImagenFondo_36.png` | Datos/logs/estado | 2445994 | — | No |
| `Files/Images/TABTablero_ImagenFondo_37.png` | Datos/logs/estado | 2495280 | — | No |
| `Files/Images/TABTablero_ImagenFondo_38.png` | Datos/logs/estado | 2632598 | — | No |
| `Files/Images/TABTablero_ImagenFondo_39.png` | Datos/logs/estado | 1978939 | — | No |
| `Files/Images/TABTablero_ImagenFondo_4.png` | Datos/logs/estado | 1657838 | — | No |
| `Files/Images/TABTablero_ImagenFondo_40.png` | Datos/logs/estado | 2082844 | — | No |
| `Files/Images/TABTablero_ImagenFondo_41.png` | Datos/logs/estado | 2373695 | — | No |
| `Files/Images/TABTablero_ImagenFondo_42.png` | Datos/logs/estado | 2187562 | — | No |
| `Files/Images/TABTablero_ImagenFondo_43.png` | Datos/logs/estado | 2072893 | — | No |
| `Files/Images/TABTablero_ImagenFondo_44.png` | Datos/logs/estado | 2009483 | — | No |
| `Files/Images/TABTablero_ImagenFondo_45.png` | Datos/logs/estado | 2517077 | — | No |
| `Files/Images/TABTablero_ImagenFondo_46.png` | Datos/logs/estado | 2607521 | — | No |
| `Files/Images/TABTablero_ImagenFondo_47.png` | Datos/logs/estado | 2676076 | — | No |
| `Files/Images/TABTablero_ImagenFondo_48.png` | Datos/logs/estado | 2016542 | — | No |
| `Files/Images/TABTablero_ImagenFondo_49.png` | Datos/logs/estado | 2514407 | — | No |
| `Files/Images/TABTablero_ImagenFondo_5.png` | Datos/logs/estado | 1963059 | — | No |
| `Files/Images/TABTablero_ImagenFondo_50.png` | Datos/logs/estado | 1925234 | — | No |
| `Files/Images/TABTablero_ImagenFondo_51.png` | Datos/logs/estado | 2617343 | — | No |
| `Files/Images/TABTablero_ImagenFondo_52.png` | Datos/logs/estado | 2243269 | — | No |
| `Files/Images/TABTablero_ImagenFondo_53.png` | Datos/logs/estado | 2720014 | — | No |
| `Files/Images/TABTablero_ImagenFondo_54.png` | Datos/logs/estado | 2818603 | — | No |
| `Files/Images/TABTablero_ImagenFondo_55.png` | Datos/logs/estado | 2460806 | — | No |
| `Files/Images/TABTablero_ImagenFondo_56.png` | Datos/logs/estado | 2739978 | — | No |
| `Files/Images/TABTablero_ImagenFondo_57.png` | Datos/logs/estado | 2419646 | — | No |
| `Files/Images/TABTablero_ImagenFondo_58.png` | Datos/logs/estado | 2209530 | — | No |
| `Files/Images/TABTablero_ImagenFondo_59.png` | Datos/logs/estado | 2301673 | — | No |
| `Files/Images/TABTablero_ImagenFondo_6.png` | Datos/logs/estado | 2409375 | — | No |
| `Files/Images/TABTablero_ImagenFondo_60.png` | Datos/logs/estado | 2323344 | — | No |
| `Files/Images/TABTablero_ImagenFondo_61.png` | Datos/logs/estado | 1901762 | — | No |
| `Files/Images/TABTablero_ImagenFondo_62.png` | Datos/logs/estado | 2140286 | — | No |
| `Files/Images/TABTablero_ImagenFondo_63.png` | Datos/logs/estado | 1714668 | — | No |
| `Files/Images/TABTablero_ImagenFondo_64.png` | Datos/logs/estado | 2242754 | — | No |
| `Files/Images/TABTablero_ImagenFondo_65.png` | Datos/logs/estado | 2066408 | — | No |
| `Files/Images/TABTablero_ImagenFondo_66.png` | Datos/logs/estado | 1670887 | — | No |
| `Files/Images/TABTablero_ImagenFondo_67.png` | Datos/logs/estado | 2250220 | — | No |
| `Files/Images/TABTablero_ImagenFondo_68.png` | Datos/logs/estado | 2122767 | — | No |
| `Files/Images/TABTablero_ImagenFondo_69.png` | Datos/logs/estado | 1944280 | — | No |
| `Files/Images/TABTablero_ImagenFondo_7.png` | Datos/logs/estado | 2214072 | — | No |
| `Files/Images/TABTablero_ImagenFondo_70.png` | Datos/logs/estado | 1882726 | — | No |
| `Files/Images/TABTablero_ImagenFondo_71.png` | Datos/logs/estado | 2056578 | — | No |
| `Files/Images/TABTablero_ImagenFondo_72.png` | Datos/logs/estado | 2024274 | — | No |
| `Files/Images/TABTablero_ImagenFondo_73.png` | Datos/logs/estado | 2384318 | — | No |
| `Files/Images/TABTablero_ImagenFondo_74.png` | Datos/logs/estado | 2301509 | — | No |
| `Files/Images/TABTablero_ImagenFondo_75.png` | Datos/logs/estado | 2063482 | — | No |
| `Files/Images/TABTablero_ImagenFondo_76.png` | Datos/logs/estado | 1817987 | — | No |
| `Files/Images/TABTablero_ImagenFondo_77.png` | Datos/logs/estado | 2410624 | — | No |
| `Files/Images/TABTablero_ImagenFondo_78.png` | Datos/logs/estado | 2005781 | — | No |
| `Files/Images/TABTablero_ImagenFondo_79.png` | Datos/logs/estado | 1954355 | — | No |
| `Files/Images/TABTablero_ImagenFondo_8.png` | Datos/logs/estado | 2324195 | — | No |
| `Files/Images/TABTablero_ImagenFondo_80.png` | Datos/logs/estado | 2744668 | — | No |
| `Files/Images/TABTablero_ImagenFondo_81.png` | Datos/logs/estado | 2340655 | — | No |
| `Files/Images/TABTablero_ImagenFondo_82.png` | Datos/logs/estado | 2068287 | — | No |
| `Files/Images/TABTablero_ImagenFondo_83.png` | Datos/logs/estado | 2346018 | — | No |
| `Files/Images/TABTablero_ImagenFondo_84.png` | Datos/logs/estado | 1807741 | — | No |
| `Files/Images/TABTablero_ImagenFondo_85.png` | Datos/logs/estado | 1392678 | — | No |
| `Files/Images/TABTablero_ImagenFondo_86.png` | Datos/logs/estado | 2180368 | — | No |
| `Files/Images/TABTablero_ImagenFondo_87.png` | Datos/logs/estado | 2034245 | — | No |
| `Files/Images/TABTablero_ImagenFondo_88.png` | Datos/logs/estado | 1765594 | — | No |
| `Files/Images/TABTablero_ImagenFondo_89.png` | Datos/logs/estado | 2529995 | — | No |
| `Files/Images/TABTablero_ImagenFondo_9.png` | Datos/logs/estado | 2232128 | — | No |
| `Files/Images/TABTablero_ImagenFondo_90.png` | Datos/logs/estado | 1820540 | — | No |
| `Files/Images/TABTablero_ImagenFondo_91.png` | Datos/logs/estado | 1939961 | — | No |
| `Files/Images/TABTablero_ImagenFondo_92.png` | Datos/logs/estado | 1812195 | — | No |
| `Files/Images/TABTablero_ImagenFondo_93.png` | Datos/logs/estado | 1899419 | — | No |
| `Files/Images/TABTablero_ImagenFondo_94.png` | Datos/logs/estado | 1479805 | — | No |
| `Files/Images/TABTablero_ImagenFondo_95.png` | Datos/logs/estado | 1785048 | — | No |
| `Files/Images/TABTablero_ImagenFondo_96.png` | Datos/logs/estado | 2315094 | — | No |
| `Files/Images/TABTablero_ImagenFondo_97.png` | Datos/logs/estado | 2004267 | — | No |
| `Files/Images/TABTablero_ImagenFondo_98.png` | Datos/logs/estado | 2025056 | — | No |
| `Files/Images/TABTablero_ImagenFondo_99.png` | Datos/logs/estado | 2472393 | — | No |
| `Files/Images/USUUsuario_FotoPerfil_1.png` | Datos/logs/estado | 7217 | — | No |
| `Files/Images/USUUsuario_FotoPerfil_10.png` | Datos/logs/estado | 9837 | — | No |
| `Files/Images/USUUsuario_FotoPerfil_113.png` | Datos/logs/estado | 42084 | — | No |
| `Files/Images/USUUsuario_FotoPerfil_12.jpg` | Datos/logs/estado | 376486 | — | No |
| `Files/Images/USUUsuario_FotoPerfil_12.png` | Datos/logs/estado | 509 | — | No |
| `Files/Images/USUUsuario_FotoPerfil_2.png` | Datos/logs/estado | 9807 | — | No |
| `Files/Images/USUUsuario_FotoPerfil_26.png` | Datos/logs/estado | 7217 | — | No |
| `Files/Images/USUUsuario_FotoPerfil_30.png` | Datos/logs/estado | 0 | — | No |
| `Files/Images/USUUsuario_FotoPerfil_4.png` | Datos/logs/estado | 9807 | — | No |
| `Files/Images/USUUsuario_FotoPerfil_6.png` | Datos/logs/estado | 135698 | — | No |
| `Files/Images/USUUsuario_FotoPerfil_7.png` | Datos/logs/estado | 104626 | — | No |
| `Files/Images/USUUsuario_FotoPerfil_9.png` | Datos/logs/estado | 44599 | — | No |
| `Files/Images/USUUsuario_FotoPortada_1.jpg` | Datos/logs/estado | 376486 | — | No |
| `Files/Images/USUUsuario_FotoPortada_30.jpg` | Datos/logs/estado | 0 | — | No |
| `Files/Images/USUUsuario_FotoPortada_4.jpg` | Datos/logs/estado | 376486 | — | No |
| `Files/Images/USUUsuario_FotoPortada_6.png` | Datos/logs/estado | 2760712 | — | No |
| `Files/Images/USUUsuario_FotoPortada_7.png` | Datos/logs/estado | 2511213 | — | No |
| `Files/SQLite/SQLiteDB.sqlite` | Datos/logs/estado | 4096 | — | No |
| `Files/Streamed/ses_0.webm` | Datos/logs/estado | 2864419 | — | No |
| `Files/Streamed/ses_1.webm` | Datos/logs/estado | 19344574 | — | No |
| `Files/Streamed/ses_10.webm` | Datos/logs/estado | 51359293 | — | No |
| `Files/Streamed/ses_11.webm` | Datos/logs/estado | 459792 | — | No |
| `Files/Streamed/ses_12.webm` | Datos/logs/estado | 1209409 | — | No |
| `Files/Streamed/ses_2.webm` | Datos/logs/estado | 375699 | — | No |
| `Files/Streamed/ses_49.webm` | Datos/logs/estado | 3935335 | — | No |
| `Files/Streamed/ses_5.webm` | Datos/logs/estado | 27670746 | — | No |
| `Files/Streamed/ses_50.webm` | Datos/logs/estado | 3624528 | — | No |
| `Files/Streamed/ses_51.webm` | Datos/logs/estado | 1718683 | — | No |
| `Files/Streamed/ses_52.webm` | Datos/logs/estado | 29632224 | — | No |
| `Files/Streamed/ses_53.webm` | Datos/logs/estado | 27382793 | — | No |
| `Files/Streamed/ses_6.webm` | Datos/logs/estado | 28141509 | — | No |
| `Files/Streamed/ses_7.webm` | Datos/logs/estado | 58008084 | — | No |
| `Files/Streamed/ses_9.webm` | Datos/logs/estado | 1402844 | — | No |
| `Files/Temp/AjaxCharts/Dummy.txt` | Datos/logs/estado | 3 | — | No |
| `Files/Temp/AsyncUpload/FileUpload.gif` | Datos/logs/estado | 177251 | — | No |
| `Files/Temp/AsyncUpload/FileUpload.jpeg` | Datos/logs/estado | 27455 | — | No |
| `Files/Temp/AsyncUpload/FileUpload.jpg` | Datos/logs/estado | 21164 | — | No |
| `Files/Temp/AsyncUpload/FileUpload.pgn` | Datos/logs/estado | 136 | — | No |
| `Files/Temp/AsyncUpload/FileUpload.png` | Datos/logs/estado | 328368 | — | No |
| `Files/Temp/AsyncUpload/FileUpload10.jpg` | Datos/logs/estado | 128909 | — | No |
| `Files/Temp/AsyncUpload/FileUpload10.png` | Datos/logs/estado | 25191 | — | No |
| `Files/Temp/AsyncUpload/FileUpload11.jpg` | Datos/logs/estado | 4902 | — | No |
| `Files/Temp/AsyncUpload/FileUpload11.png` | Datos/logs/estado | 105023 | — | No |
| `Files/Temp/AsyncUpload/FileUpload12.JPG` | Datos/logs/estado | 7189 | — | No |
| `Files/Temp/AsyncUpload/FileUpload12.png` | Datos/logs/estado | 105318 | — | No |
| `Files/Temp/AsyncUpload/FileUpload13.JPG` | Datos/logs/estado | 4902 | — | No |
| `Files/Temp/AsyncUpload/FileUpload13.png` | Datos/logs/estado | 13819 | — | No |
| `Files/Temp/AsyncUpload/FileUpload14.jpg` | Datos/logs/estado | 7189 | — | No |
| `Files/Temp/AsyncUpload/FileUpload14.png` | Datos/logs/estado | 2190402 | — | No |
| `Files/Temp/AsyncUpload/FileUpload15.jpg` | Datos/logs/estado | 7189 | — | No |
| `Files/Temp/AsyncUpload/FileUpload15.png` | Datos/logs/estado | 2714201 | — | No |
| `Files/Temp/AsyncUpload/FileUpload16.jpg` | Datos/logs/estado | 4902 | — | No |
| `Files/Temp/AsyncUpload/FileUpload16.png` | Datos/logs/estado | 2055178 | — | No |
| `Files/Temp/AsyncUpload/FileUpload17.jpg` | Datos/logs/estado | 4902 | — | No |
| `Files/Temp/AsyncUpload/FileUpload17.png` | Datos/logs/estado | 2470523 | — | No |
| `Files/Temp/AsyncUpload/FileUpload18.jpg` | Datos/logs/estado | 7189 | — | No |
| `Files/Temp/AsyncUpload/FileUpload18.png` | Datos/logs/estado | 2783629 | — | No |
| `Files/Temp/AsyncUpload/FileUpload19.jpg` | Datos/logs/estado | 4902 | — | No |
| `Files/Temp/AsyncUpload/FileUpload19.png` | Datos/logs/estado | 2517077 | — | No |
| `Files/Temp/AsyncUpload/FileUpload2.jpeg` | Datos/logs/estado | 130496 | — | No |
| `Files/Temp/AsyncUpload/FileUpload2.jpg` | Datos/logs/estado | 21164 | — | No |
| `Files/Temp/AsyncUpload/FileUpload2.pgn` | Datos/logs/estado | 136 | — | No |
| `Files/Temp/AsyncUpload/FileUpload2.png` | Datos/logs/estado | 328368 | — | No |
| `Files/Temp/AsyncUpload/FileUpload20.jpg` | Datos/logs/estado | 7189 | — | No |
| `Files/Temp/AsyncUpload/FileUpload20.png` | Datos/logs/estado | 2518643 | — | No |
| `Files/Temp/AsyncUpload/FileUpload21.jpg` | Datos/logs/estado | 4902 | — | No |
| `Files/Temp/AsyncUpload/FileUpload21.png` | Datos/logs/estado | 1919544 | — | No |
| `Files/Temp/AsyncUpload/FileUpload22.jpg` | Datos/logs/estado | 7189 | — | No |
| `Files/Temp/AsyncUpload/FileUpload22.png` | Datos/logs/estado | 2077004 | — | No |
| `Files/Temp/AsyncUpload/FileUpload23.jpg` | Datos/logs/estado | 5682 | — | No |
| `Files/Temp/AsyncUpload/FileUpload23.png` | Datos/logs/estado | 2287914 | — | No |
| `Files/Temp/AsyncUpload/FileUpload24.jpg` | Datos/logs/estado | 128909 | — | No |
| `Files/Temp/AsyncUpload/FileUpload24.png` | Datos/logs/estado | 2142801 | — | No |
| `Files/Temp/AsyncUpload/FileUpload25.jpg` | Datos/logs/estado | 7189 | — | No |
| `Files/Temp/AsyncUpload/FileUpload25.png` | Datos/logs/estado | 1745024 | — | No |
| `Files/Temp/AsyncUpload/FileUpload26.jpg` | Datos/logs/estado | 128909 | — | No |
| `Files/Temp/AsyncUpload/FileUpload26.png` | Datos/logs/estado | 624165 | — | No |
| `Files/Temp/AsyncUpload/FileUpload27.jpg` | Datos/logs/estado | 4902 | — | No |
| `Files/Temp/AsyncUpload/FileUpload27.png` | Datos/logs/estado | 2511213 | — | No |
| `Files/Temp/AsyncUpload/FileUpload28.jpg` | Datos/logs/estado | 384836 | — | No |
| `Files/Temp/AsyncUpload/FileUpload28.png` | Datos/logs/estado | 44599 | — | No |
| `Files/Temp/AsyncUpload/FileUpload29.jpg` | Datos/logs/estado | 81569 | — | No |
| `Files/Temp/AsyncUpload/FileUpload29.png` | Datos/logs/estado | 305 | — | No |
| `Files/Temp/AsyncUpload/FileUpload3.jpeg` | Datos/logs/estado | 130496 | — | No |
| `Files/Temp/AsyncUpload/FileUpload3.jpg` | Datos/logs/estado | 328368 | — | No |
| `Files/Temp/AsyncUpload/FileUpload3.pgn` | Datos/logs/estado | 136 | — | No |
| `Files/Temp/AsyncUpload/FileUpload3.png` | Datos/logs/estado | 328368 | — | No |
| `Files/Temp/AsyncUpload/FileUpload30.jpg` | Datos/logs/estado | 81569 | — | No |
| `Files/Temp/AsyncUpload/FileUpload30.png` | Datos/logs/estado | 195 | — | No |
| `Files/Temp/AsyncUpload/FileUpload31.jpg` | Datos/logs/estado | 19360 | — | No |
| `Files/Temp/AsyncUpload/FileUpload31.png` | Datos/logs/estado | 246 | — | No |
| `Files/Temp/AsyncUpload/FileUpload32.jpg` | Datos/logs/estado | 6892404 | — | No |
| `Files/Temp/AsyncUpload/FileUpload32.png` | Datos/logs/estado | 2482295 | — | No |
| `Files/Temp/AsyncUpload/FileUpload33.jpg` | Datos/logs/estado | 23076 | — | No |
| `Files/Temp/AsyncUpload/FileUpload33.png` | Datos/logs/estado | 20123 | — | No |
| `Files/Temp/AsyncUpload/FileUpload34.jpg` | Datos/logs/estado | 1715744 | — | No |
| `Files/Temp/AsyncUpload/FileUpload34.PNG` | Datos/logs/estado | 20123 | — | No |
| `Files/Temp/AsyncUpload/FileUpload35.jpg` | Datos/logs/estado | 9025 | — | No |
| `Files/Temp/AsyncUpload/FileUpload35.PNG` | Datos/logs/estado | 20123 | — | No |
| `Files/Temp/AsyncUpload/FileUpload36.jpg` | Datos/logs/estado | 4902 | — | No |
| `Files/Temp/AsyncUpload/FileUpload36.png` | Datos/logs/estado | 8671 | — | No |
| `Files/Temp/AsyncUpload/FileUpload37.jpg` | Datos/logs/estado | 4902 | — | No |
| `Files/Temp/AsyncUpload/FileUpload37.png` | Datos/logs/estado | 20123 | — | No |
| `Files/Temp/AsyncUpload/FileUpload38.jpg` | Datos/logs/estado | 48996 | — | No |
| `Files/Temp/AsyncUpload/FileUpload38.png` | Datos/logs/estado | 45170 | — | No |
| `Files/Temp/AsyncUpload/FileUpload39.jpg` | Datos/logs/estado | 524311 | — | No |
| `Files/Temp/AsyncUpload/FileUpload39.png` | Datos/logs/estado | 256010 | — | No |
| `Files/Temp/AsyncUpload/FileUpload4.jpeg` | Datos/logs/estado | 46366 | — | No |
| `Files/Temp/AsyncUpload/FileUpload4.jpg` | Datos/logs/estado | 328368 | — | No |
| `Files/Temp/AsyncUpload/FileUpload4.pgn` | Datos/logs/estado | 3785 | — | No |
| `Files/Temp/AsyncUpload/FileUpload4.png` | Datos/logs/estado | 328368 | — | No |
| `Files/Temp/AsyncUpload/FileUpload40.jpg` | Datos/logs/estado | 524311 | — | No |
| `Files/Temp/AsyncUpload/FileUpload40.png` | Datos/logs/estado | 664189 | — | No |
| `Files/Temp/AsyncUpload/FileUpload41.jpg` | Datos/logs/estado | 524311 | — | No |
| `Files/Temp/AsyncUpload/FileUpload41.png` | Datos/logs/estado | 27462 | — | No |
| `Files/Temp/AsyncUpload/FileUpload42.jpg` | Datos/logs/estado | 524311 | — | No |
| `Files/Temp/AsyncUpload/FileUpload42.png` | Datos/logs/estado | 664189 | — | No |
| `Files/Temp/AsyncUpload/FileUpload43.jpg` | Datos/logs/estado | 524311 | — | No |
| `Files/Temp/AsyncUpload/FileUpload43.png` | Datos/logs/estado | 19323 | — | No |
| `Files/Temp/AsyncUpload/FileUpload44.jpg` | Datos/logs/estado | 524311 | — | No |
| `Files/Temp/AsyncUpload/FileUpload44.png` | Datos/logs/estado | 42084 | — | No |
| `Files/Temp/AsyncUpload/FileUpload45.jpg` | Datos/logs/estado | 524311 | — | No |
| `Files/Temp/AsyncUpload/FileUpload45.png` | Datos/logs/estado | 153 | — | No |
| `Files/Temp/AsyncUpload/FileUpload46.jpg` | Datos/logs/estado | 524311 | — | No |
| `Files/Temp/AsyncUpload/FileUpload46.png` | Datos/logs/estado | 153 | — | No |
| `Files/Temp/AsyncUpload/FileUpload47.jpg` | Datos/logs/estado | 524311 | — | No |
| `Files/Temp/AsyncUpload/FileUpload47.png` | Datos/logs/estado | 153 | — | No |
| `Files/Temp/AsyncUpload/FileUpload48.jpg` | Datos/logs/estado | 524311 | — | No |
| `Files/Temp/AsyncUpload/FileUpload48.png` | Datos/logs/estado | 153 | — | No |
| `Files/Temp/AsyncUpload/FileUpload49.jpg` | Datos/logs/estado | 524311 | — | No |
| `Files/Temp/AsyncUpload/FileUpload49.png` | Datos/logs/estado | 153 | — | No |
| `Files/Temp/AsyncUpload/FileUpload5.jpeg` | Datos/logs/estado | 99169 | — | No |
| `Files/Temp/AsyncUpload/FileUpload5.jpg` | Datos/logs/estado | 257785 | — | No |
| `Files/Temp/AsyncUpload/FileUpload5.png` | Datos/logs/estado | 2373581 | — | No |
| `Files/Temp/AsyncUpload/FileUpload50.jpg` | Datos/logs/estado | 524311 | — | No |
| `Files/Temp/AsyncUpload/FileUpload50.png` | Datos/logs/estado | 153 | — | No |
| `Files/Temp/AsyncUpload/FileUpload51.jpg` | Datos/logs/estado | 524311 | — | No |
| `Files/Temp/AsyncUpload/FileUpload51.png` | Datos/logs/estado | 15900 | — | No |
| `Files/Temp/AsyncUpload/FileUpload52.jpg` | Datos/logs/estado | 524311 | — | No |
| `Files/Temp/AsyncUpload/FileUpload52.png` | Datos/logs/estado | 15900 | — | No |
| `Files/Temp/AsyncUpload/FileUpload53.jpg` | Datos/logs/estado | 524311 | — | No |
| `Files/Temp/AsyncUpload/FileUpload53.png` | Datos/logs/estado | 15900 | — | No |
| `Files/Temp/AsyncUpload/FileUpload54.jpg` | Datos/logs/estado | 524311 | — | No |
| `Files/Temp/AsyncUpload/FileUpload54.png` | Datos/logs/estado | 15900 | — | No |
| `Files/Temp/AsyncUpload/FileUpload55.jpg` | Datos/logs/estado | 524311 | — | No |
| `Files/Temp/AsyncUpload/FileUpload55.png` | Datos/logs/estado | 15900 | — | No |
| `Files/Temp/AsyncUpload/FileUpload56.jpg` | Datos/logs/estado | 524311 | — | No |
| `Files/Temp/AsyncUpload/FileUpload56.png` | Datos/logs/estado | 15900 | — | No |
| `Files/Temp/AsyncUpload/FileUpload57.jpg` | Datos/logs/estado | 524311 | — | No |
| `Files/Temp/AsyncUpload/FileUpload57.png` | Datos/logs/estado | 414748 | — | No |
| `Files/Temp/AsyncUpload/FileUpload58.jpg` | Datos/logs/estado | 17437 | — | No |
| `Files/Temp/AsyncUpload/FileUpload58.png` | Datos/logs/estado | 228294 | — | No |
| `Files/Temp/AsyncUpload/FileUpload59.jpg` | Datos/logs/estado | 11065 | — | No |
| `Files/Temp/AsyncUpload/FileUpload6.jpg` | Datos/logs/estado | 1042474 | — | No |
| `Files/Temp/AsyncUpload/FileUpload6.png` | Datos/logs/estado | 18814 | — | No |
| `Files/Temp/AsyncUpload/FileUpload60.jpg` | Datos/logs/estado | 134955 | — | No |
| `Files/Temp/AsyncUpload/FileUpload61.jpg` | Datos/logs/estado | 5541 | — | No |
| `Files/Temp/AsyncUpload/FileUpload7.jpg` | Datos/logs/estado | 128909 | — | No |
| `Files/Temp/AsyncUpload/FileUpload7.png` | Datos/logs/estado | 12006 | — | No |
| `Files/Temp/AsyncUpload/FileUpload8.jpg` | Datos/logs/estado | 23076 | — | No |
| `Files/Temp/AsyncUpload/FileUpload8.png` | Datos/logs/estado | 29903 | — | No |
| `Files/Temp/AsyncUpload/FileUpload9.jpg` | Datos/logs/estado | 5682 | — | No |
| `Files/Temp/AsyncUpload/FileUpload9.png` | Datos/logs/estado | 51189 | — | No |
| `Files/Temp/Dummy.txt` | Datos/logs/estado | 3 | — | No |
| `Files/Temp/Images/Dummy.txt` | Datos/logs/estado | 3 | — | No |
| `Files/Temp/SyncRcvd/SyncFile.zip` | Datos/logs/estado | 3579 | — | No |
| `Files/Uploads/ALUHoja_Archivo_4` | Datos/logs/estado | 126466 | — | No |
| `Files/Uploads/CURHoja_Archivo_9` | Datos/logs/estado | 23076 | — | No |
| `Files/Uploads/Dummy.txt` | Datos/logs/estado | 3 | — | No |
| `Files/Uploads/EJEEjercicio_ArchivoPGN_1` | Datos/logs/estado | 126 | — | No |
| `Files/Uploads/EJEEjercicio_ArchivoPGN_10` | Datos/logs/estado | 148 | — | No |
| `Files/Uploads/EJEEjercicio_ArchivoPGN_2` | Datos/logs/estado | 201 | — | No |
| `Files/Uploads/EJEEjercicio_ArchivoPGN_3` | Datos/logs/estado | 132 | — | No |
| `Files/Uploads/EJEEjercicio_ArchivoPGN_4` | Datos/logs/estado | 136 | — | No |
| `Files/Uploads/EJEEjercicio_ArchivoPGN_5` | Datos/logs/estado | 126 | — | No |
| `Files/Uploads/EJEEjercicio_ArchivoPGN_6` | Datos/logs/estado | 136 | — | No |
| `Files/Uploads/EJEEjercicio_ArchivoPGN_7` | Datos/logs/estado | 136 | — | No |
| `Files/Uploads/EJEEjercicio_ArchivoPGN_8` | Datos/logs/estado | 229 | — | No |
| `Files/Uploads/EJEEjercicio_ArchivoPGN_9` | Datos/logs/estado | 117 | — | No |
| `Files/Uploads/LECCategoria_Sonido_1` | Datos/logs/estado | 731508 | — | No |
| `Files/Uploads/LECLeccion_ArchivoFEN_1` | Datos/logs/estado | 2327 | — | No |
| `Files/Uploads/LECLeccion_ArchivoFEN_2` | Datos/logs/estado | 37 | — | No |
| `Files/Uploads/LECLeccion_ArchivoFEN_3` | Datos/logs/estado | 35 | — | No |
| `Files/Uploads/LECLeccion_ArchivoFEN_4` | Datos/logs/estado | 390 | — | No |
| `Files/Uploads/LECLeccion_ArchivoFEN_5` | Datos/logs/estado | 390 | — | No |
| `Files/Uploads/LECLeccion_ArchivoFEN_6` | Datos/logs/estado | 2327 | — | No |
| `Files/Uploads/LECLeccion_ArchivoFEN_7` | Datos/logs/estado | 2327 | — | No |
| `Files/Video/Dummy.txt` | Datos/logs/estado | 3 | — | No |
| `fonts/Audiowide-Regular.ttf` | Distribución activa/configuración/documentación | 47676 | — | No |
| `fonts/BebasNeue-Regular.ttf` | Distribución activa/configuración/documentación | 57676 | — | No |
| `fonts/Exo-VariableFont_wght.ttf` | Distribución activa/configuración/documentación | 145512 | — | No |
| `fonts/fa-regular-400.woff` | Distribución activa/configuración/documentación | 18112 | — | No |
| `fonts/fa-solid-900 new.woff` | Distribución activa/configuración/documentación | 104004 | — | No |
| `fonts/fa-solid-900 old.woff` | Distribución activa/configuración/documentación | 95436 | — | No |
| `fonts/fa-solid-900.woff` | Distribución activa/configuración/documentación | 104004 | — | No |
| `fonts/fa-solid-900.woff2` | Distribución activa/configuración/documentación | 154228 | — | No |
| `fonts/fa6/Font Awesome 6 Free-Regular-400.otf` | Distribución activa/configuración/documentación | 189956 | — | No |
| `fonts/fa6/Font Awesome 6 Free-Solid-900.otf` | Distribución activa/configuración/documentación | 1023996 | — | No |
| `fonts/fa7/FontAwesome7Free-Regular.ttf` | Distribución activa/configuración/documentación | 50580 | — | No |
| `fonts/fa7/FontAwesome7Free-Solid.ttf` | Distribución activa/configuración/documentación | 330984 | — | No |
| `fonts/faLatest/icons.json` | Distribución activa/configuración/documentación | 378362 | 1 | No |
| `fonts/faLatest/LICENSE.txt` | Distribución activa/configuración/documentación | 7427 | 165 | No |
| `fonts/faLatest/regular.woff2` | Distribución activa/configuración/documentación | 18924 | — | No |
| `fonts/faLatest/solid.woff2` | Distribución activa/configuración/documentación | 114740 | — | No |
| `fonts/faLatest/VERSION.json` | Distribución activa/configuración/documentación | 328 | 12 | No |
| `fonts/Font Awesome 6 Free-Regular-400.otf` | Distribución activa/configuración/documentación | 189956 | — | No |
| `fonts/Font Awesome 6 Free-Solid-900.otf` | Distribución activa/configuración/documentación | 1023996 | — | No |
| `fonts/fontawesome-webfont.woff` | Distribución activa/configuración/documentación | 98024 | — | No |
| `fonts/glyphicons-halflings-regular.eot` | Distribución activa/configuración/documentación | 20127 | — | No |
| `fonts/glyphicons-halflings-regular.svg` | Distribución activa/configuración/documentación | 109025 | — | No |
| `fonts/glyphicons-halflings-regular.ttf` | Distribución activa/configuración/documentación | 45404 | — | No |
| `fonts/glyphicons-halflings-regular.woff` | Distribución activa/configuración/documentación | 23424 | — | No |
| `fonts/glyphicons-halflings-regular.woff2` | Distribución activa/configuración/documentación | 18028 | — | No |
| `fonts/Gotham-Bold.woff` | Distribución activa/configuración/documentación | 22328 | — | No |
| `fonts/Gotham-Book.woff` | Distribución activa/configuración/documentación | 31232 | — | No |
| `fonts/Gotham-Light.woff` | Distribución activa/configuración/documentación | 29996 | — | No |
| `fonts/Orbitron-VariableFont_wght.ttf` | Distribución activa/configuración/documentación | 38012 | — | No |
| `fonts/pro-fa-solid-900-5.14.0.woff` | Distribución activa/configuración/documentación | 15800 | — | No |
| `fonts/Roboto/roboto-v29-latin-100.woff2` | Distribución activa/configuración/documentación | 15712 | — | No |
| `fonts/Roboto/roboto-v29-latin-300.woff2` | Distribución activa/configuración/documentación | 15732 | — | No |
| `fonts/Roboto/roboto-v29-latin-500.woff2` | Distribución activa/configuración/documentación | 15920 | — | No |
| `fonts/Roboto/roboto-v29-latin-700.woff2` | Distribución activa/configuración/documentación | 15828 | — | No |
| `fonts/Roboto/roboto-v29-latin-900.woff2` | Distribución activa/configuración/documentación | 15724 | — | No |
| `fonts/Roboto/roboto-v29-latin-regular.woff2` | Distribución activa/configuración/documentación | 15688 | — | No |
| `Fragments/Lookup.html` | Distribución activa/configuración/documentación | 313 | 15 | No |
| `Global.asax` | Distribución activa/configuración/documentación | 108 | 1 | No |
| `Handlers/FUHandler.ashx` | Distribución activa/configuración/documentación | 105 | 1 | No |
| `Handlers/GetProfilePhoto.ashx` | Distribución activa/configuración/documentación | 1355 | 39 | No |
| `Handlers/SaveProfilePhoto.ashx` | Distribución activa/configuración/documentación | 1867 | 47 | No |
| `Handlers/ThemeBase.ashx` | Distribución activa/configuración/documentación | 105 | 1 | No |
| `Images/BackG/AppIcon.png` | Distribución activa/configuración/documentación | 6354 | — | No |
| `Images/BackG/BackG2.jpg` | Distribución activa/configuración/documentación | 87556 | — | No |
| `Images/BackG/ItemBG.jpg` | Distribución activa/configuración/documentación | 14361 | — | No |
| `Images/BackG/Logo.png` | Distribución activa/configuración/documentación | 19023 | — | No |
| `Images/BackG/LogoSmall.png` | Distribución activa/configuración/documentación | 5026 | — | No |
| `Images/BackG/Stars1.jpg` | Distribución activa/configuración/documentación | 267602 | — | No |
| `Images/Chequeos/Adjunto.png` | Distribución activa/configuración/documentación | 952 | — | No |
| `Images/Chequeos/Aprobado.png` | Distribución activa/configuración/documentación | 922 | — | No |
| `Images/Chequeos/Confirmado.png` | Distribución activa/configuración/documentación | 873 | — | No |
| `Images/Chequeos/Editar.jpg` | Distribución activa/configuración/documentación | 876 | — | No |
| `Images/Chequeos/Escalonado.png` | Distribución activa/configuración/documentación | 915 | — | No |
| `Images/Chequeos/Ficha.png` | Distribución activa/configuración/documentación | 893 | — | No |
| `Images/Chequeos/Fisico.png` | Distribución activa/configuración/documentación | 847 | — | No |
| `Images/Chequeos/Informe.png` | Distribución activa/configuración/documentación | 863 | — | No |
| `Images/Chequeos/Logo.png` | Distribución activa/configuración/documentación | 6250 | — | No |
| `Images/Chequeos/Masiva.png` | Distribución activa/configuración/documentación | 674 | — | No |
| `Images/Chequeos/Reevaluacion.png` | Distribución activa/configuración/documentación | 872 | — | No |
| `Images/Chequeos/Reprogramado.png` | Distribución activa/configuración/documentación | 782 | — | No |
| `Images/Diagram/gear_ok.png` | Distribución activa/configuración/documentación | 1854 | — | No |
| `Images/Diagram/gear.png` | Distribución activa/configuración/documentación | 1741 | — | No |
| `Images/Diagram/pin_green.png` | Distribución activa/configuración/documentación | 1082 | — | No |
| `Images/Diagram/pin_grey.png` | Distribución activa/configuración/documentación | 1036 | — | No |
| `Images/Elements/acceso.png` | Distribución activa/configuración/documentación | 889 | — | No |
| `Images/Elements/area.png` | Distribución activa/configuración/documentación | 898 | — | No |
| `Images/Elements/audit.png` | Distribución activa/configuración/documentación | 856 | — | No |
| `Images/Elements/centro_fis.png` | Distribución activa/configuración/documentación | 877 | — | No |
| `Images/Elements/chequeo_ocu.png` | Distribución activa/configuración/documentación | 765 | — | No |
| `Images/Elements/chequeo_pos.png` | Distribución activa/configuración/documentación | 776 | — | No |
| `Images/Elements/chequeo_pre.png` | Distribución activa/configuración/documentación | 772 | — | No |
| `Images/Elements/chequeo.png` | Distribución activa/configuración/documentación | 891 | — | No |
| `Images/Elements/clin.png` | Distribución activa/configuración/documentación | 882 | — | No |
| `Images/Elements/clinica.png` | Distribución activa/configuración/documentación | 882 | — | No |
| `Images/Elements/cron.png` | Distribución activa/configuración/documentación | 929 | — | No |
| `Images/Elements/download.png` | Distribución activa/configuración/documentación | 471 | — | No |
| `Images/Elements/examen.png` | Distribución activa/configuración/documentación | 917 | — | No |
| `Images/Elements/folder.png` | Distribución activa/configuración/documentación | 795 | — | No |
| `Images/Elements/grup.png` | Distribución activa/configuración/documentación | 954 | — | No |
| `Images/Elements/grupo.png` | Distribución activa/configuración/documentación | 954 | — | No |
| `Images/Elements/info.png` | Distribución activa/configuración/documentación | 875 | — | No |
| `Images/Elements/inicio.png` | Distribución activa/configuración/documentación | 883 | — | No |
| `Images/Elements/line.png` | Distribución activa/configuración/documentación | 922 | — | No |
| `Images/Elements/linea.png` | Distribución activa/configuración/documentación | 922 | — | No |
| `Images/Elements/misc_link.png` | Distribución activa/configuración/documentación | 594 | — | No |
| `Images/Elements/misc.png` | Distribución activa/configuración/documentación | 898 | — | No |
| `Images/Elements/perfil.png` | Distribución activa/configuración/documentación | 854 | — | No |
| `Images/Elements/peri.png` | Distribución activa/configuración/documentación | 929 | — | No |
| `Images/Elements/periodo_vis.png` | Distribución activa/configuración/documentación | 954 | — | No |
| `Images/Elements/periodo.png` | Distribución activa/configuración/documentación | 929 | — | No |
| `Images/Elements/report.png` | Distribución activa/configuración/documentación | 906 | — | No |
| `Images/Elements/sede.png` | Distribución activa/configuración/documentación | 877 | — | No |
| `Images/Elements/user.png` | Distribución activa/configuración/documentación | 828 | — | No |
| `Images/Elements/usuario.png` | Distribución activa/configuración/documentación | 787 | — | No |
| `Images/Elements4/chequeo.png` | Distribución activa/configuración/documentación | 3225 | — | No |
| `Images/Elements4/cron.png` | Distribución activa/configuración/documentación | 4123 | — | No |
| `Images/Elements4/env.png` | Distribución activa/configuración/documentación | 4982 | — | No |
| `Images/Elements4/user.png` | Distribución activa/configuración/documentación | 1695 | — | No |
| `Images/Examenes/ConProtocolo.png` | Distribución activa/configuración/documentación | 893 | — | No |
| `Images/Gradients/AccHeader - Copy.jpg` | Distribución activa/configuración/documentación | 640 | — | No |
| `Images/Gradients/AccHeader.jpg` | Distribución activa/configuración/documentación | 634 | — | No |
| `Images/Gradients/AccHeaderSel.jpg` | Distribución activa/configuración/documentación | 651 | — | No |
| `Images/Gradients/catalogos.png` | Distribución activa/configuración/documentación | 1726 | — | No |
| `Images/Gradients/configuracion.png` | Distribución activa/configuración/documentación | 1643 | — | No |
| `Images/Gradients/Content.jpg` | Distribución activa/configuración/documentación | 787 | — | No |
| `Images/Gradients/EditBackG.jpg` | Distribución activa/configuración/documentación | 805 | — | No |
| `Images/Gradients/EditToolbar.jpg` | Distribución activa/configuración/documentación | 632 | — | No |
| `Images/Gradients/GridHeader.jpg` | Distribución activa/configuración/documentación | 619 | — | No |
| `Images/Gradients/GridTBSep.png` | Distribución activa/configuración/documentación | 261 | — | No |
| `Images/Gradients/GridToolbar.jpg` | Distribución activa/configuración/documentación | 638 | — | No |
| `Images/Gradients/LinkGroup.jpg` | Distribución activa/configuración/documentación | 636 | — | No |
| `Images/Gradients/logo2.JPG` | Distribución activa/configuración/documentación | 19628 | — | No |
| `Images/Gradients/logoSmall.png` | Distribución activa/configuración/documentación | 6744 | — | No |
| `Images/Gradients/MainTitle - Copy.jpg` | Distribución activa/configuración/documentación | 649 | — | No |
| `Images/Gradients/MainTitle.jpg` | Distribución activa/configuración/documentación | 650 | — | No |
| `Images/Gradients/MainTitleRight - Copy.jpg` | Distribución activa/configuración/documentación | 1754 | — | No |
| `Images/Gradients/MainTitleRight.jpg` | Distribución activa/configuración/documentación | 3034 | — | No |
| `Images/Gradients/MainTitleRight.png` | Distribución activa/configuración/documentación | 8495 | — | No |
| `Images/Gradients/MainToolbar.jpg` | Distribución activa/configuración/documentación | 636 | — | No |
| `Images/Gradients/operaciones.png` | Distribución activa/configuración/documentación | 1717 | — | No |
| `Images/Gradients/reportes.png` | Distribución activa/configuración/documentación | 1594 | — | No |
| `Images/Gradients/required.png` | Distribución activa/configuración/documentación | 126 | — | No |
| `Images/Gradients/seguridad.png` | Distribución activa/configuración/documentación | 1457 | — | No |
| `Images/Gradients/Title2.jpg` | Distribución activa/configuración/documentación | 634 | — | No |
| `Images/Loading/EvolverLoading.gif` | Distribución activa/configuración/documentación | 13300 | — | No |
| `Images/Login/avatar.jpg` | Distribución activa/configuración/documentación | 404142 | — | No |
| `Images/Login/BoxTitle.png` | Distribución activa/configuración/documentación | 14591 | — | No |
| `Images/Login/EvolverLogo.png` | Distribución activa/configuración/documentación | 61014 | — | No |
| `Images/Login/EvolverLogoSmall old.png` | Distribución activa/configuración/documentación | 12750 | — | No |
| `Images/Login/EvolverLogoSmall.png` | Distribución activa/configuración/documentación | 32132 | — | No |
| `Images/Login/login_pic.jpg` | Distribución activa/configuración/documentación | 177033 | — | No |
| `Images/Login/LoginBGGrad.jpg` | Distribución activa/configuración/documentación | 902 | — | No |
| `Images/Login/LoginBGGrad.png` | Distribución activa/configuración/documentación | 315 | — | No |
| `Images/Login/LoginBox.png` | Distribución activa/configuración/documentación | 33791 | — | No |
| `Images/Login/logoIP - Copy.png` | Distribución activa/configuración/documentación | 32132 | — | No |
| `Images/Login/vert_line.jpg` | Distribución activa/configuración/documentación | 878 | — | No |
| `Images/Pager/GotoFirst.gif` | Distribución activa/configuración/documentación | 927 | — | No |
| `Images/Pager/GotoLast.gif` | Distribución activa/configuración/documentación | 931 | — | No |
| `Images/Pager/GotoNext.gif` | Distribución activa/configuración/documentación | 882 | — | No |
| `Images/Pager/GotoPrevious.gif` | Distribución activa/configuración/documentación | 883 | — | No |
| `Images/Pages/lock_ok.png` | Distribución activa/configuración/documentación | 1554 | — | No |
| `Images/seamless/crystals1.jpg` | Distribución activa/configuración/documentación | 88979 | — | No |
| `Images/seamless/cubes.jpg` | Distribución activa/configuración/documentación | 23516 | — | No |
| `Images/seamless/lake1.jpg` | Distribución activa/configuración/documentación | 36718 | — | No |
| `Images/seamless/landscape_4.png` | Distribución activa/configuración/documentación | 280273 | — | No |
| `Images/seamless/sky1.jpg` | Distribución activa/configuración/documentación | 16917 | — | No |
| `Images/Tabs/header_back.gif` | Distribución activa/configuración/documentación | 42 | — | No |
| `Images/Tabs/tab_back_active.gif` | Distribución activa/configuración/documentación | 52 | — | No |
| `Images/Tabs/tab_back.jpg` | Distribución activa/configuración/documentación | 632 | — | No |
| `Images/Toolbar/aceptar.png` | Distribución activa/configuración/documentación | 822 | — | No |
| `Images/Toolbar/anular.png` | Distribución activa/configuración/documentación | 914 | — | No |
| `Images/Toolbar/anular2.png` | Distribución activa/configuración/documentación | 757 | — | No |
| `Images/Toolbar/asistencia.png` | Distribución activa/configuración/documentación | 928 | — | No |
| `Images/Toolbar/buscar.png` | Distribución activa/configuración/documentación | 844 | — | No |
| `Images/Toolbar/cargar_result.png` | Distribución activa/configuración/documentación | 905 | — | No |
| `Images/Toolbar/cerrar.png` | Distribución activa/configuración/documentación | 892 | — | No |
| `Images/Toolbar/confirmado.png` | Distribución activa/configuración/documentación | 896 | — | No |
| `Images/Toolbar/conforme.png` | Distribución activa/configuración/documentación | 691 | — | No |
| `Images/Toolbar/default.png` | Distribución activa/configuración/documentación | 949 | — | No |
| `Images/Toolbar/dropdown.png` | Distribución activa/configuración/documentación | 170 | — | No |
| `Images/Toolbar/dude3.png` | Distribución activa/configuración/documentación | 787 | — | No |
| `Images/Toolbar/edit_layout.png` | Distribución activa/configuración/documentación | 700 | — | No |
| `Images/Toolbar/edit.png` | Distribución activa/configuración/documentación | 401 | — | No |
| `Images/Toolbar/enviar.png` | Distribución activa/configuración/documentación | 943 | — | No |
| `Images/Toolbar/excel.png` | Distribución activa/configuración/documentación | 464 | — | No |
| `Images/Toolbar/filtro.png` | Distribución activa/configuración/documentación | 938 | — | No |
| `Images/Toolbar/gears.png` | Distribución activa/configuración/documentación | 1643 | — | No |
| `Images/Toolbar/grabar_cerrar.png` | Distribución activa/configuración/documentación | 922 | — | No |
| `Images/Toolbar/grabar_nuevo.png` | Distribución activa/configuración/documentación | 815 | — | No |
| `Images/Toolbar/grabar.png` | Distribución activa/configuración/documentación | 876 | — | No |
| `Images/Toolbar/limpiar.png` | Distribución activa/configuración/documentación | 955 | — | No |
| `Images/Toolbar/nuevo.png` | Distribución activa/configuración/documentación | 702 | — | No |
| `Images/Toolbar/nuevo2.png` | Distribución activa/configuración/documentación | 729 | — | No |
| `Images/Toolbar/nuevo3.png` | Distribución activa/configuración/documentación | 753 | — | No |
| `Images/Toolbar/rechazar.png` | Distribución activa/configuración/documentación | 796 | — | No |
| `Images/Toolbar/reg_result.png` | Distribución activa/configuración/documentación | 894 | — | No |
| `Images/Toolbar/regdoc.png` | Distribución activa/configuración/documentación | 863 | — | No |
| `Images/Toolbar/reprogramar.png` | Distribución activa/configuración/documentación | 915 | — | No |
| `Images/Toolbar/revisado.png` | Distribución activa/configuración/documentación | 664 | — | No |
| `Images/Toolbar/solicitar.png` | Distribución activa/configuración/documentación | 961 | — | No |
| `Images/Toolbar/unir.png` | Distribución activa/configuración/documentación | 797 | — | No |
| `Images/Toolbar/upload.png` | Distribución activa/configuración/documentación | 956 | — | No |
| `Images/Toolbar/view_entity.png` | Distribución activa/configuración/documentación | 754 | — | No |
| `Images/Toolbar/wait.png` | Distribución activa/configuración/documentación | 965 | — | No |
| `InnerModels/Model.xml` | Distribución activa/configuración/documentación | 1305 | 32 | No |
| `InnerModels/Model/Menu/MenuStruct.xml` | Distribución activa/configuración/documentación | 2476 | 49 | No |
| `InnerModels/Model/Tables/CabTipo.xml` | Distribución activa/configuración/documentación | 6671 | 171 | No |
| `InnerModels/Model/Tables/Column.xml` | Distribución activa/configuración/documentación | 9275 | 252 | No |
| `InnerModels/Model/Tables/ColumnValue.xml` | Distribución activa/configuración/documentación | 7339 | 212 | No |
| `InnerModels/Model/Tables/DetTipo.xml` | Distribución activa/configuración/documentación | 9941 | 267 | No |
| `InnerModels/Model/Tables/Environment.xml` | Distribución activa/configuración/documentación | 6714 | 213 | No |
| `InnerModels/Model/Tables/Parameter.xml` | Distribución activa/configuración/documentación | 4289 | 134 | No |
| `InnerModels/Model/Tables/Table.xml` | Distribución activa/configuración/documentación | 6020 | 164 | No |
| `Install/Scripts/CreateXTUsuarioExterno.sql` | Distribución activa/configuración/documentación | 445 | 12 | No |
| `Install/Scripts/First.sql` | Distribución activa/configuración/documentación | 1622 | 50 | No |
| `Install/Scripts/FirstMySQL.sql` | Distribución activa/configuración/documentación | 919 | 35 | No |
| `login-preview.png` | Distribución activa/configuración/documentación | 25081 | — | No |
| `Logs/Errors/Dummy.txt` | Datos/logs/estado | 3 | — | No |
| `Logs/Errors/Errors_20240621.txt` | Datos/logs/estado | 660647 | — | No |
| `Logs/Errors/Errors_20240622.txt` | Datos/logs/estado | 123867 | — | No |
| `Logs/Errors/Errors_20240623.txt` | Datos/logs/estado | 53014 | — | No |
| `Logs/Errors/Errors_20240624.txt` | Datos/logs/estado | 37685 | — | No |
| `Logs/Errors/Errors_20240625.txt` | Datos/logs/estado | 47777 | — | No |
| `Logs/Errors/Errors_20240626.txt` | Datos/logs/estado | 79575 | — | No |
| `Logs/Errors/Errors_20240627.txt` | Datos/logs/estado | 94178 | — | No |
| `Logs/Errors/Errors_20240628.txt` | Datos/logs/estado | 74865 | — | No |
| `Logs/Errors/Errors_20240629.txt` | Datos/logs/estado | 7579 | — | No |
| `Logs/Errors/Errors_20240630.txt` | Datos/logs/estado | 7576 | — | No |
| `Logs/Errors/Errors_20240701.txt` | Datos/logs/estado | 45441 | — | No |
| `Logs/Errors/Errors_20240702.txt` | Datos/logs/estado | 15149 | — | No |
| `Logs/Errors/Errors_20240703.txt` | Datos/logs/estado | 15155 | — | No |
| `Logs/Errors/Errors_20240704.txt` | Datos/logs/estado | 45254 | — | No |
| `Logs/Errors/Errors_20240705.txt` | Datos/logs/estado | 15149 | — | No |
| `Logs/Errors/Errors_20240706.txt` | Datos/logs/estado | 60611 | — | No |
| `Logs/Errors/Errors_20240707.txt` | Datos/logs/estado | 45441 | — | No |
| `Logs/Errors/Errors_20240708.txt` | Datos/logs/estado | 30295 | — | No |
| `Logs/Errors/Errors_20240709.txt` | Datos/logs/estado | 7576 | — | No |
| `Logs/Errors/Errors_20240710.txt` | Datos/logs/estado | 53035 | — | No |
| `Logs/Errors/Errors_20240711.txt` | Datos/logs/estado | 47407 | — | No |
| `Logs/Errors/Errors_20240712.txt` | Datos/logs/estado | 48088 | — | No |
| `Logs/Errors/Errors_20240713.txt` | Datos/logs/estado | 37883 | — | No |
| `Logs/Errors/Errors_20240714.txt` | Datos/logs/estado | 22722 | — | No |
| `Logs/Errors/Errors_20240715.txt` | Datos/logs/estado | 37868 | — | No |
| `Logs/Errors/Errors_20240716.txt` | Datos/logs/estado | 7576 | — | No |
| `Logs/Errors/Errors_20240717.txt` | Datos/logs/estado | 22731 | — | No |
| `Logs/Errors/Errors_20240718.txt` | Datos/logs/estado | 15149 | — | No |
| `Logs/Errors/Errors_20240719.txt` | Datos/logs/estado | 91434 | — | No |
| `Logs/Errors/Errors_20240720.txt` | Datos/logs/estado | 10356 | — | No |
| `Logs/Errors/Errors_20240724.txt` | Datos/logs/estado | 10356 | — | No |
| `Logs/Errors/Errors_20240729.txt` | Datos/logs/estado | 21087 | — | No |
| `Logs/Errors/Errors_20240801.txt` | Datos/logs/estado | 29414 | — | No |
| `Logs/Errors/Errors_20240805.txt` | Datos/logs/estado | 13000 | — | No |
| `Logs/Errors/Errors_20240809.txt` | Datos/logs/estado | 23540 | — | No |
| `Logs/Errors/Errors_20240812.txt` | Datos/logs/estado | 18567 | — | No |
| `Logs/Errors/Errors_20240817.txt` | Datos/logs/estado | 9287 | — | No |
| `Logs/Errors/Errors_20240820.txt` | Datos/logs/estado | 9285 | — | No |
| `Logs/Errors/Errors_20240821.txt` | Datos/logs/estado | 21219 | — | No |
| `Logs/Errors/Errors_20240823.txt` | Datos/logs/estado | 9285 | — | No |
| `Logs/Errors/Errors_20240825.txt` | Datos/logs/estado | 14248 | — | No |
| `Logs/Errors/Errors_20240827.txt` | Datos/logs/estado | 9285 | — | No |
| `Logs/Errors/Errors_20240830.txt` | Datos/logs/estado | 11621 | — | No |
| `Logs/Errors/Errors_20240901.txt` | Datos/logs/estado | 9285 | — | No |
| `Logs/Errors/Errors_20240904.txt` | Datos/logs/estado | 2647 | — | No |
| `Logs/Errors/Errors_20240905.txt` | Datos/logs/estado | 18932 | — | No |
| `Logs/Errors/Errors_20240908.txt` | Datos/logs/estado | 9285 | — | No |
| `Logs/Errors/Errors_20240909.txt` | Datos/logs/estado | 9285 | — | No |
| `Logs/Errors/Errors_20240912.txt` | Datos/logs/estado | 7334 | — | No |
| `Logs/Errors/Errors_20240913.txt` | Datos/logs/estado | 4687 | — | No |
| `Logs/Errors/Errors_20240926.txt` | Datos/logs/estado | 2650 | — | No |
| `Logs/Errors/Errors_20240929.txt` | Datos/logs/estado | 9371 | — | No |
| `Logs/Errors/Errors_20241001.txt` | Datos/logs/estado | 4687 | — | No |
| `Logs/Errors/Errors_20241002.txt` | Datos/logs/estado | 4972 | — | No |
| `Logs/Errors/Errors_20241003.txt` | Datos/logs/estado | 4687 | — | No |
| `Logs/Errors/Errors_20241004.txt` | Datos/logs/estado | 4687 | — | No |
| `Logs/Errors/Errors_20241005.txt` | Datos/logs/estado | 4688 | — | No |
| `Logs/Errors/Errors_20241008.txt` | Datos/logs/estado | 4687 | — | No |
| `Logs/Errors/Errors_20241010.txt` | Datos/logs/estado | 9371 | — | No |
| `Logs/Errors/Errors_20241015.txt` | Datos/logs/estado | 4687 | — | No |
| `Logs/Errors/Errors_20241018.txt` | Datos/logs/estado | 9654 | — | No |
| `Logs/Errors/Errors_20241019.txt` | Datos/logs/estado | 19027 | — | No |
| `Logs/Errors/Errors_20241024.txt` | Datos/logs/estado | 2650 | — | No |
| `Logs/Errors/Errors_20241026.txt` | Datos/logs/estado | 4688 | — | No |
| `Logs/Errors/Errors_20241029.txt` | Datos/logs/estado | 50990 | — | No |
| `Logs/Errors/Errors_20241031.txt` | Datos/logs/estado | 10336 | — | No |
| `Logs/Errors/Errors_20241105.txt` | Datos/logs/estado | 5351 | — | No |
| `Logs/Errors/Errors_20241106.txt` | Datos/logs/estado | 1341 | — | No |
| `Logs/Errors/Errors_20241107.txt` | Datos/logs/estado | 5589 | — | No |
| `Logs/Errors/Errors_20241108.txt` | Datos/logs/estado | 1340 | — | No |
| `Logs/Errors/Errors_20241111.txt` | Datos/logs/estado | 2677 | — | No |
| `Logs/Errors/Errors_20241113.txt` | Datos/logs/estado | 1341 | — | No |
| `Logs/Errors/Errors_20241114.txt` | Datos/logs/estado | 9654 | — | No |
| `Logs/Errors/Errors_20241115.txt` | Datos/logs/estado | 14057 | — | No |
| `Logs/Errors/Errors_20241118.txt` | Datos/logs/estado | 1340 | — | No |
| `Logs/Errors/Errors_20241120.txt` | Datos/logs/estado | 6564 | — | No |
| `Logs/Errors/Errors_20241121.txt` | Datos/logs/estado | 9373 | — | No |
| `Logs/Errors/Errors_20241125.txt` | Datos/logs/estado | 1340 | — | No |
| `Logs/Errors/Errors_20241126.txt` | Datos/logs/estado | 311038 | — | No |
| `Logs/Errors/Errors_20241127.txt` | Datos/logs/estado | 308723 | — | No |
| `Logs/Errors/Errors_20241128.txt` | Datos/logs/estado | 369371 | — | No |
| `Logs/Errors/Errors_20241129.txt` | Datos/logs/estado | 138110 | — | No |
| `Logs/Errors/Errors_20241130.txt` | Datos/logs/estado | 1341 | — | No |
| `Logs/Errors/Errors_20241201.txt` | Datos/logs/estado | 5398 | — | No |
| `Logs/Errors/Errors_20241202.txt` | Datos/logs/estado | 22327 | — | No |
| `Logs/Errors/Errors_20241203.txt` | Datos/logs/estado | 22663 | — | No |
| `Logs/Errors/Errors_20241204.txt` | Datos/logs/estado | 11462 | — | No |
| `Logs/Errors/Errors_20241205.txt` | Datos/logs/estado | 4367 | — | No |
| `Logs/Errors/Errors_20241206.txt` | Datos/logs/estado | 22451 | — | No |
| `Logs/Errors/Errors_20241207.txt` | Datos/logs/estado | 15748 | — | No |
| `Logs/Errors/Errors_20241208.txt` | Datos/logs/estado | 17387 | — | No |
| `Logs/Errors/Errors_20241209.txt` | Datos/logs/estado | 28538 | — | No |
| `Logs/Errors/Errors_20241210.txt` | Datos/logs/estado | 7692 | — | No |
| `Logs/Errors/Errors_20241211.txt` | Datos/logs/estado | 14497 | — | No |
| `Logs/Errors/Errors_20241212.txt` | Datos/logs/estado | 2677 | — | No |
| `Logs/Errors/Errors_20241213.txt` | Datos/logs/estado | 2669 | — | No |
| `Logs/Errors/Errors_20241214.txt` | Datos/logs/estado | 1001 | — | No |
| `Logs/Errors/Errors_20241215.txt` | Datos/logs/estado | 1000 | — | No |
| `Logs/Errors/Errors_20241216.txt` | Datos/logs/estado | 5341 | — | No |
| `Logs/Errors/Errors_20241217.txt` | Datos/logs/estado | 14083 | — | No |
| `Logs/Errors/Errors_20241218.txt` | Datos/logs/estado | 26845 | — | No |
| `Logs/Errors/Errors_20241219.txt` | Datos/logs/estado | 9316 | — | No |
| `Logs/Errors/Errors_20241220.txt` | Datos/logs/estado | 3991 | — | No |
| `Logs/Errors/Errors_20241221.txt` | Datos/logs/estado | 3668 | — | No |
| `Logs/Errors/Errors_20241222.txt` | Datos/logs/estado | 1997 | — | No |
| `Logs/Errors/Errors_20241223.txt` | Datos/logs/estado | 18074 | — | No |
| `Logs/Errors/Errors_20241224.txt` | Datos/logs/estado | 8689 | — | No |
| `Logs/Errors/Errors_20241225.txt` | Datos/logs/estado | 1001 | — | No |
| `Logs/Errors/Errors_20241226.txt` | Datos/logs/estado | 15026 | — | No |
| `Logs/Errors/Errors_20241227.txt` | Datos/logs/estado | 5666 | — | No |
| `Logs/Errors/Errors_20241230.txt` | Datos/logs/estado | 8087 | — | No |
| `Logs/Errors/Errors_20241231.txt` | Datos/logs/estado | 32162 | — | No |
| `Logs/Errors/Errors_20250102.txt` | Datos/logs/estado | 10359 | — | No |
| `Logs/Errors/Errors_20250103.txt` | Datos/logs/estado | 9202 | — | No |
| `Logs/Errors/Errors_20250104.txt` | Datos/logs/estado | 15048 | — | No |
| `Logs/Errors/Errors_20250105.txt` | Datos/logs/estado | 9704 | — | No |
| `Logs/Errors/Errors_20250106.txt` | Datos/logs/estado | 851902 | — | No |
| `Logs/Errors/Errors_20250107.txt` | Datos/logs/estado | 434741 | — | No |
| `Logs/Errors/Errors_20250108.txt` | Datos/logs/estado | 387327 | — | No |
| `Logs/Errors/Errors_20250109.txt` | Datos/logs/estado | 195413 | — | No |
| `Logs/Errors/Errors_20250110.txt` | Datos/logs/estado | 477584 | — | No |
| `Logs/Errors/Errors_20250111.txt` | Datos/logs/estado | 16676 | — | No |
| `Logs/Errors/Errors_20250112.txt` | Datos/logs/estado | 51703 | — | No |
| `Logs/Errors/Errors_20250113.txt` | Datos/logs/estado | 185104 | — | No |
| `Logs/Errors/Errors_20250114.txt` | Datos/logs/estado | 27289 | — | No |
| `Logs/Errors/Errors_20250115.txt` | Datos/logs/estado | 194869 | — | No |
| `Logs/Errors/Errors_20250116.txt` | Datos/logs/estado | 310958 | — | No |
| `Logs/Errors/Errors_20250117.txt` | Datos/logs/estado | 271322 | — | No |
| `Logs/Errors/Errors_20250118.txt` | Datos/logs/estado | 8472 | — | No |
| `Logs/Errors/Errors_20250119.txt` | Datos/logs/estado | 204967 | — | No |
| `Logs/Errors/Errors_20250120.txt` | Datos/logs/estado | 406795 | — | No |
| `Logs/Errors/Errors_20250121.txt` | Datos/logs/estado | 132039 | — | No |
| `Logs/Errors/Errors_20250122.txt` | Datos/logs/estado | 105067 | — | No |
| `Logs/Errors/Errors_20250123.txt` | Datos/logs/estado | 204920 | — | No |
| `Logs/Errors/Errors_20250124.txt` | Datos/logs/estado | 25472 | — | No |
| `Logs/Errors/Errors_20250125.txt` | Datos/logs/estado | 15938 | — | No |
| `Logs/Errors/Errors_20250126.txt` | Datos/logs/estado | 53666 | — | No |
| `Logs/Errors/Errors_20250127.txt` | Datos/logs/estado | 286591 | — | No |
| `Logs/Errors/Errors_20250128.txt` | Datos/logs/estado | 23715 | — | No |
| `Logs/Errors/Errors_20250129.txt` | Datos/logs/estado | 3198 | — | No |
| `Logs/Errors/Errors_20250130.txt` | Datos/logs/estado | 21009 | — | No |
| `Logs/Errors/Errors_20250131.txt` | Datos/logs/estado | 7474 | — | No |
| `Logs/Errors/Errors_20250201.txt` | Datos/logs/estado | 14371 | — | No |
| `Logs/Errors/Errors_20250202.txt` | Datos/logs/estado | 14537 | — | No |
| `Logs/Errors/Errors_20250203.txt` | Datos/logs/estado | 24254 | — | No |
| `Logs/Errors/Errors_20250204.txt` | Datos/logs/estado | 41784 | — | No |
| `Logs/Errors/Errors_20250205.txt` | Datos/logs/estado | 21497 | — | No |
| `Logs/Errors/Errors_20250206.txt` | Datos/logs/estado | 50805 | — | No |
| `Logs/Errors/Errors_20250207.txt` | Datos/logs/estado | 909700 | — | No |
| `Logs/Errors/Errors_20250208.txt` | Datos/logs/estado | 7597 | — | No |
| `Logs/Errors/Errors_20250209.txt` | Datos/logs/estado | 51488 | — | No |
| `Logs/Errors/Errors_20250210.txt` | Datos/logs/estado | 358877 | — | No |
| `Logs/Errors/Errors_20250211.txt` | Datos/logs/estado | 9935 | — | No |
| `Logs/Errors/Errors_20250212.txt` | Datos/logs/estado | 74849 | — | No |
| `Logs/Errors/Errors_20250214.txt` | Datos/logs/estado | 54487 | — | No |
| `Logs/Errors/Errors_20250215.txt` | Datos/logs/estado | 55451 | — | No |
| `Logs/Errors/Errors_20250216.txt` | Datos/logs/estado | 323774 | — | No |
| `Logs/Errors/Errors_20250217.txt` | Datos/logs/estado | 107634 | — | No |
| `Logs/Errors/Errors_20250218.txt` | Datos/logs/estado | 160597 | — | No |
| `Logs/Errors/Errors_20250219.txt` | Datos/logs/estado | 92003 | — | No |
| `Logs/Errors/Errors_20250220.txt` | Datos/logs/estado | 159811 | — | No |
| `Logs/Errors/Errors_20250221.txt` | Datos/logs/estado | 14142 | — | No |
| `Logs/Errors/Errors_20250224.txt` | Datos/logs/estado | 4453 | — | No |
| `Logs/Errors/Errors_20250225.txt` | Datos/logs/estado | 20104 | — | No |
| `Logs/Errors/Errors_20250226.txt` | Datos/logs/estado | 384021 | — | No |
| `Logs/Errors/Errors_20250227.txt` | Datos/logs/estado | 220360 | — | No |
| `Logs/Errors/Errors_20250228.txt` | Datos/logs/estado | 211023 | — | No |
| `Logs/Errors/Errors_20250301.txt` | Datos/logs/estado | 1341 | — | No |
| `Logs/Errors/Errors_20250302.txt` | Datos/logs/estado | 16945 | — | No |
| `Logs/Errors/Errors_20250303.txt` | Datos/logs/estado | 13954 | — | No |
| `Logs/Errors/Errors_20250304.txt` | Datos/logs/estado | 60460 | — | No |
| `Logs/Errors/Errors_20250305.txt` | Datos/logs/estado | 118070 | — | No |
| `Logs/Errors/Errors_20250306.txt` | Datos/logs/estado | 137437 | — | No |
| `Logs/Errors/Errors_20250307.txt` | Datos/logs/estado | 3867 | — | No |
| `Logs/Errors/Errors_20250308.txt` | Datos/logs/estado | 9748 | — | No |
| `Logs/Errors/Errors_20250309.txt` | Datos/logs/estado | 13103 | — | No |
| `Logs/Errors/Errors_20250310.txt` | Datos/logs/estado | 1002 | — | No |
| `Logs/Errors/Errors_20250311.txt` | Datos/logs/estado | 18083 | — | No |
| `Logs/Errors/Errors_20250312.txt` | Datos/logs/estado | 6341 | — | No |
| `Logs/Errors/Errors_20250313.txt` | Datos/logs/estado | 2824 | — | No |
| `Logs/Errors/Errors_20250314.txt` | Datos/logs/estado | 20273 | — | No |
| `Logs/Errors/Errors_20250315.txt` | Datos/logs/estado | 19056 | — | No |
| `Logs/Errors/Errors_20250319.txt` | Datos/logs/estado | 7373 | — | No |
| `Logs/Errors/Errors_20250320.txt` | Datos/logs/estado | 1002 | — | No |
| `Logs/Errors/Errors_20250322.txt` | Datos/logs/estado | 26692 | — | No |
| `Logs/Errors/Errors_20250323.txt` | Datos/logs/estado | 33832 | — | No |
| `Logs/Errors/Errors_20250324.txt` | Datos/logs/estado | 134363 | — | No |
| `Logs/Errors/Errors_20250325.txt` | Datos/logs/estado | 19280 | — | No |
| `Logs/Errors/Errors_20250326.txt` | Datos/logs/estado | 5074 | — | No |
| `Logs/Errors/Errors_20250327.txt` | Datos/logs/estado | 3786895 | — | No |
| `Logs/Errors/Errors_20250328.txt` | Datos/logs/estado | 44125 | — | No |
| `Logs/Errors/Errors_20250329.txt` | Datos/logs/estado | 14955 | — | No |
| `Logs/Errors/Errors_20250331.txt` | Datos/logs/estado | 7400 | — | No |
| `Logs/Errors/Errors_20250401.txt` | Datos/logs/estado | 1990 | — | No |
| `Logs/Errors/Errors_20250402.txt` | Datos/logs/estado | 27997 | — | No |
| `Logs/Errors/Errors_20250403.txt` | Datos/logs/estado | 709730 | — | No |
| `Logs/Errors/Errors_20250406.txt` | Datos/logs/estado | 17832 | — | No |
| `Logs/Errors/Errors_20250408.txt` | Datos/logs/estado | 4239 | — | No |
| `Logs/Errors/Errors_20250409.txt` | Datos/logs/estado | 38864 | — | No |
| `Logs/Errors/Errors_20250410.txt` | Datos/logs/estado | 13571 | — | No |
| `Logs/Errors/Errors_20250411.txt` | Datos/logs/estado | 61328 | — | No |
| `Logs/Errors/Errors_20250412.txt` | Datos/logs/estado | 242646 | — | No |
| `Logs/Errors/Errors_20250413.txt` | Datos/logs/estado | 1340 | — | No |
| `Logs/Errors/Errors_20250414.txt` | Datos/logs/estado | 160291 | — | No |
| `Logs/Errors/Errors_20250415.txt` | Datos/logs/estado | 19637 | — | No |
| `Logs/Errors/Errors_20250416.txt` | Datos/logs/estado | 7074 | — | No |
| `Logs/Errors/Errors_20250417.txt` | Datos/logs/estado | 14871 | — | No |
| `Logs/Errors/Errors_20250418.txt` | Datos/logs/estado | 19151 | — | No |
| `Logs/Errors/Errors_20250420.txt` | Datos/logs/estado | 4822 | — | No |
| `Logs/Errors/Errors_20250421.txt` | Datos/logs/estado | 7948 | — | No |
| `Logs/Errors/Errors_20250422.txt` | Datos/logs/estado | 3395 | — | No |
| `Logs/Errors/Errors_20250423.txt` | Datos/logs/estado | 45602 | — | No |
| `Logs/Errors/Errors_20250427.txt` | Datos/logs/estado | 4687 | — | No |
| `Logs/Errors/Errors_20250428.txt` | Datos/logs/estado | 2902 | — | No |
| `Logs/Errors/Errors_20250429.txt` | Datos/logs/estado | 49950 | — | No |
| `Logs/Errors/Errors_20250430.txt` | Datos/logs/estado | 1003 | — | No |
| `Logs/Errors/Errors_20250503.txt` | Datos/logs/estado | 23161 | — | No |
| `Logs/Errors/Errors_20250504.txt` | Datos/logs/estado | 17365 | — | No |
| `Logs/Errors/Errors_20250505.txt` | Datos/logs/estado | 1340 | — | No |
| `Logs/Errors/Errors_20250506.txt` | Datos/logs/estado | 59012 | — | No |
| `Logs/Errors/Errors_20250507.txt` | Datos/logs/estado | 19494 | — | No |
| `Logs/Errors/Errors_20250508.txt` | Datos/logs/estado | 1340 | — | No |
| `Logs/Errors/Errors_20250512.txt` | Datos/logs/estado | 24175 | — | No |
| `Logs/Errors/Errors_20250513.txt` | Datos/logs/estado | 6307 | — | No |
| `Logs/Errors/Errors_20250515.txt` | Datos/logs/estado | 113875 | — | No |
| `Logs/Errors/Errors_20250516.txt` | Datos/logs/estado | 1340 | — | No |
| `Logs/Errors/Errors_20250518.txt` | Datos/logs/estado | 23159 | — | No |
| `Logs/Errors/Errors_20250519.txt` | Datos/logs/estado | 6075 | — | No |
| `Logs/Errors/Errors_20250521.txt` | Datos/logs/estado | 30136 | — | No |
| `Logs/Errors/Errors_20250522.txt` | Datos/logs/estado | 1858 | — | No |
| `Logs/Errors/Errors_20250525.txt` | Datos/logs/estado | 11047 | — | No |
| `Logs/Errors/Errors_20250526.txt` | Datos/logs/estado | 37558 | — | No |
| `Logs/Errors/Errors_20250527.txt` | Datos/logs/estado | 7828 | — | No |
| `Logs/Errors/Errors_20250528.txt` | Datos/logs/estado | 5164 | — | No |
| `Logs/Errors/Errors_20250530.txt` | Datos/logs/estado | 44483 | — | No |
| `Logs/Errors/Errors_20250601.txt` | Datos/logs/estado | 13114 | — | No |
| `Logs/Errors/Errors_20250602.txt` | Datos/logs/estado | 6075 | — | No |
| `Logs/Errors/Errors_20250603.txt` | Datos/logs/estado | 52460 | — | No |
| `Logs/Errors/Errors_20250604.txt` | Datos/logs/estado | 4504 | — | No |
| `Logs/Errors/Errors_20250611.txt` | Datos/logs/estado | 6495 | — | No |
| `Logs/Errors/Errors_20250612.txt` | Datos/logs/estado | 4394 | — | No |
| `Logs/Errors/Errors_20250613.txt` | Datos/logs/estado | 7995 | — | No |
| `Logs/Errors/Errors_20250616.txt` | Datos/logs/estado | 19622 | — | No |
| `Logs/Errors/Errors_20250618.txt` | Datos/logs/estado | 1341 | — | No |
| `Logs/Errors/Errors_20250624.txt` | Datos/logs/estado | 5768 | — | No |
| `Logs/Errors/Errors_20250625.txt` | Datos/logs/estado | 1341 | — | No |
| `Logs/Errors/Errors_20250626.txt` | Datos/logs/estado | 2677 | — | No |
| `Logs/Errors/Errors_20250627.txt` | Datos/logs/estado | 2677 | — | No |
| `Logs/Errors/Errors_20250702.txt` | Datos/logs/estado | 6586 | — | No |
| `Logs/Errors/Errors_20250703.txt` | Datos/logs/estado | 1340 | — | No |
| `Logs/Errors/Errors_20250704.txt` | Datos/logs/estado | 12150 | — | No |
| `Logs/Errors/Errors_20250709.txt` | Datos/logs/estado | 1341 | — | No |
| `Logs/Errors/Errors_20250710.txt` | Datos/logs/estado | 1340 | — | No |
| `Logs/Errors/Errors_20250711.txt` | Datos/logs/estado | 24336 | — | No |
| `Logs/Errors/Errors_20250714.txt` | Datos/logs/estado | 5007 | — | No |
| `Logs/Errors/Errors_20250715.txt` | Datos/logs/estado | 3338 | — | No |
| `Logs/Errors/Errors_20250716.txt` | Datos/logs/estado | 23325 | — | No |
| `Logs/Errors/Errors_20250717.txt` | Datos/logs/estado | 214896 | — | No |
| `Logs/Errors/Errors_20250721.txt` | Datos/logs/estado | 4395 | — | No |
| `Logs/Errors/Errors_20250722.txt` | Datos/logs/estado | 6672 | — | No |
| `Logs/Errors/Errors_20250803.txt` | Datos/logs/estado | 4752 | — | No |
| `Logs/Errors/Errors_20250804.txt` | Datos/logs/estado | 41420 | — | No |
| `Logs/Errors/Errors_20250806.txt` | Datos/logs/estado | 1003 | — | No |
| `Logs/Errors/Errors_20250808.txt` | Datos/logs/estado | 3046 | — | No |
| `Logs/Errors/Errors_20250809.txt` | Datos/logs/estado | 1003 | — | No |
| `Logs/Errors/Errors_20250810.txt` | Datos/logs/estado | 7005 | — | No |
| `Logs/Errors/Errors_20250811.txt` | Datos/logs/estado | 2448 | — | No |
| `Logs/Errors/Errors_20250812.txt` | Datos/logs/estado | 3630 | — | No |
| `Logs/Errors/Errors_20250819.txt` | Datos/logs/estado | 2339 | — | No |
| `Logs/Errors/Errors_20250822.txt` | Datos/logs/estado | 710 | — | No |
| `Logs/Errors/Errors_20250825.txt` | Datos/logs/estado | 1417 | — | No |
| `Logs/Errors/Errors_20250826.txt` | Datos/logs/estado | 710 | — | No |
| `Logs/Errors/Errors_20250831.txt` | Datos/logs/estado | 710 | — | No |
| `Logs/Errors/Errors_20250902.txt` | Datos/logs/estado | 1709 | — | No |
| `Logs/Errors/Errors_20250904.txt` | Datos/logs/estado | 1709 | — | No |
| `Logs/Errors/Errors_20250915.txt` | Datos/logs/estado | 187830 | — | No |
| `Logs/Errors/Errors_20250916.txt` | Datos/logs/estado | 688572 | — | No |
| `Logs/Errors/Errors_20250917.txt` | Datos/logs/estado | 213506 | — | No |
| `Logs/Errors/Errors_20250919.txt` | Datos/logs/estado | 293131 | — | No |
| `Logs/Errors/Errors_20250920.txt` | Datos/logs/estado | 80167 | — | No |
| `Logs/Errors/Errors_20250922.txt` | Datos/logs/estado | 1484 | — | No |
| `Logs/Errors/Errors_20250923.txt` | Datos/logs/estado | 9005 | — | No |
| `Logs/Errors/Errors_20250924.txt` | Datos/logs/estado | 9382 | — | No |
| `Logs/Errors/Errors_20250925.txt` | Datos/logs/estado | 2339 | — | No |
| `Logs/Errors/Errors_20250926.txt` | Datos/logs/estado | 17105 | — | No |
| `Logs/Errors/Errors_20250929.txt` | Datos/logs/estado | 10629 | — | No |
| `Logs/Errors/Errors_20251003.txt` | Datos/logs/estado | 10491 | — | No |
| `Logs/Errors/Errors_20251005.txt` | Datos/logs/estado | 7371 | — | No |
| `Logs/Errors/Errors_20251006.txt` | Datos/logs/estado | 7371 | — | No |
| `Logs/Errors/Errors_20251010.txt` | Datos/logs/estado | 1632 | — | No |
| `Logs/Errors/Errors_20251012.txt` | Datos/logs/estado | 504499 | — | No |
| `Logs/Errors/Errors_20251015.txt` | Datos/logs/estado | 2342 | — | No |
| `Logs/Errors/Errors_20251017.txt` | Datos/logs/estado | 7780 | — | No |
| `Logs/Errors/Errors_20251018.txt` | Datos/logs/estado | 2835 | — | No |
| `Logs/Errors/Errors_20251019.txt` | Datos/logs/estado | 33499 | — | No |
| `Logs/Errors/Errors_20251020.txt` | Datos/logs/estado | 6105 | — | No |
| `Logs/Errors/Errors_20251021.txt` | Datos/logs/estado | 5659 | — | No |
| `Logs/Errors/Errors_20251023.txt` | Datos/logs/estado | 10491 | — | No |
| `Logs/Errors/Errors_20251024.txt` | Datos/logs/estado | 20088 | — | No |
| `Logs/Errors/Errors_20251025.txt` | Datos/logs/estado | 1003 | — | No |
| `Logs/Errors/Errors_20251027.txt` | Datos/logs/estado | 7367 | — | No |
| `Logs/Errors/Errors_20251029.txt` | Datos/logs/estado | 2127 | — | No |
| `Logs/Errors/Errors_20251030.txt` | Datos/logs/estado | 11403 | — | No |
| `Logs/Errors/Errors_20251101.txt` | Datos/logs/estado | 56546 | — | No |
| `Logs/Errors/Errors_20251103.txt` | Datos/logs/estado | 24569 | — | No |
| `Logs/Errors/Errors_20251104.txt` | Datos/logs/estado | 1002 | — | No |
| `Logs/Errors/Errors_20251106.txt` | Datos/logs/estado | 2001 | — | No |
| `Logs/Errors/Errors_20251109.txt` | Datos/logs/estado | 1002 | — | No |
| `Logs/Errors/Errors_20251122.txt` | Datos/logs/estado | 711 | — | No |
| `Logs/Errors/Errors_20251204.txt` | Datos/logs/estado | 4675 | — | No |
| `Logs/Errors/Errors_20251214.txt` | Datos/logs/estado | 7371 | — | No |
| `Logs/Errors/Errors_20251216.txt` | Datos/logs/estado | 13109 | — | No |
| `Logs/Errors/Errors_20251221.txt` | Datos/logs/estado | 1002 | — | No |
| `Logs/Errors/Errors_20251223.txt` | Datos/logs/estado | 710 | — | No |
| `Logs/Errors/Errors_20260105.txt` | Datos/logs/estado | 6381 | — | No |
| `Logs/Errors/Errors_20260107.txt` | Datos/logs/estado | 142593 | — | No |
| `Logs/Errors/Errors_20260108.txt` | Datos/logs/estado | 120962 | — | No |
| `Logs/Errors/Errors_20260109.txt` | Datos/logs/estado | 2339 | — | No |
| `Logs/Errors/Errors_20260111.txt` | Datos/logs/estado | 22133 | — | No |
| `Logs/Errors/Errors_20260112.txt` | Datos/logs/estado | 710 | — | No |
| `Logs/Errors/Errors_20260114.txt` | Datos/logs/estado | 2127 | — | No |
| `Logs/Errors/Errors_20260115.txt` | Datos/logs/estado | 13950 | — | No |
| `Logs/Errors/Errors_20260116.txt` | Datos/logs/estado | 7649 | — | No |
| `Logs/Errors/Errors_20260121.txt` | Datos/logs/estado | 4251 | — | No |
| `Logs/Errors/Errors_20260123.txt` | Datos/logs/estado | 10721 | — | No |
| `Logs/Errors/Errors_20260126.txt` | Datos/logs/estado | 3753 | — | No |
| `Logs/Errors/Errors_20260127.txt` | Datos/logs/estado | 43844 | — | No |
| `Logs/Errors/Errors_20260128.txt` | Datos/logs/estado | 71997 | — | No |
| `Logs/Errors/Errors_20260129.txt` | Datos/logs/estado | 710 | — | No |
| `Logs/Errors/Errors_20260130.txt` | Datos/logs/estado | 4460 | — | No |
| `Logs/Errors/Errors_20260202.txt` | Datos/logs/estado | 3046 | — | No |
| `Logs/Errors/Errors_20260203.txt` | Datos/logs/estado | 4460 | — | No |
| `Logs/Errors/Errors_20260207.txt` | Datos/logs/estado | 6079 | — | No |
| `Logs/Errors/Errors_20260217.txt` | Datos/logs/estado | 1417 | — | No |
| `Logs/Errors/Errors_20260221.txt` | Datos/logs/estado | 3543 | — | No |
| `Logs/Errors/Errors_20260226.txt` | Datos/logs/estado | 26061 | — | No |
| `Logs/Errors/Errors_20260227.txt` | Datos/logs/estado | 30013 | — | No |
| `Logs/Errors/Errors_20260228.txt` | Datos/logs/estado | 26311 | — | No |
| `Logs/Errors/Errors_20260303.txt` | Datos/logs/estado | 4952 | — | No |
| `Logs/Errors/Errors_20260305.txt` | Datos/logs/estado | 15557 | — | No |
| `Logs/Errors/Errors_20260306.txt` | Datos/logs/estado | 50588 | — | No |
| `Logs/Errors/Errors_20260307.txt` | Datos/logs/estado | 5051 | — | No |
| `Logs/Errors/Errors_20260308.txt` | Datos/logs/estado | 16707 | — | No |
| `Logs/Errors/Errors_20260309.txt` | Datos/logs/estado | 439800 | — | No |
| `Logs/Errors/Errors_20260310.txt` | Datos/logs/estado | 29922 | — | No |
| `Logs/Errors/Errors_20260311.txt` | Datos/logs/estado | 20238 | — | No |
| `Logs/Errors/Errors_20260312.txt` | Datos/logs/estado | 12271 | — | No |
| `Logs/Errors/Errors_20260313.txt` | Datos/logs/estado | 73741 | — | No |
| `Logs/Errors/Errors_20260314.txt` | Datos/logs/estado | 14105 | — | No |
| `Logs/Errors/Errors_20260316.txt` | Datos/logs/estado | 62595 | — | No |
| `Logs/Errors/Errors_20260317.txt` | Datos/logs/estado | 90069 | — | No |
| `Logs/Errors/Errors_20260318.txt` | Datos/logs/estado | 196798 | — | No |
| `Logs/Errors/Errors_20260319.txt` | Datos/logs/estado | 5606 | — | No |
| `Logs/Errors/Errors_20260320.txt` | Datos/logs/estado | 14842 | — | No |
| `Logs/Errors/Errors_20260322.txt` | Datos/logs/estado | 88901 | — | No |
| `Logs/Errors/Errors_20260323.txt` | Datos/logs/estado | 32374 | — | No |
| `Logs/Errors/Errors_20260324.txt` | Datos/logs/estado | 159862 | — | No |
| `Logs/Errors/Errors_20260325.txt` | Datos/logs/estado | 346187 | — | No |
| `Logs/Errors/Errors_20260326.txt` | Datos/logs/estado | 1104293 | — | No |
| `Logs/Errors/Errors_20260327.txt` | Datos/logs/estado | 868830 | — | No |
| `Logs/Errors/Errors_20260328.txt` | Datos/logs/estado | 2963 | — | No |
| `Logs/Errors/Errors_20260329.txt` | Datos/logs/estado | 417484 | — | No |
| `Logs/Errors/Errors_20260330.txt` | Datos/logs/estado | 160164 | — | No |
| `Logs/Errors/Errors_20260331.txt` | Datos/logs/estado | 129113 | — | No |
| `Logs/Errors/Errors_20260401.txt` | Datos/logs/estado | 44073 | — | No |
| `Logs/Errors/Errors_20260402.txt` | Datos/logs/estado | 18427 | — | No |
| `Logs/Errors/Errors_20260403.txt` | Datos/logs/estado | 92811 | — | No |
| `Logs/Errors/Errors_20260405.txt` | Datos/logs/estado | 17619 | — | No |
| `Logs/Errors/Errors_20260406.txt` | Datos/logs/estado | 112539 | — | No |
| `Logs/Errors/Errors_20260407.txt` | Datos/logs/estado | 260440 | — | No |
| `Logs/Errors/Errors_20260408.txt` | Datos/logs/estado | 83038 | — | No |
| `Logs/Errors/Errors_20260409.txt` | Datos/logs/estado | 147691 | — | No |
| `Logs/Errors/Errors_20260410.txt` | Datos/logs/estado | 13351 | — | No |
| `Logs/Errors/Errors_20260412.txt` | Datos/logs/estado | 7655 | — | No |
| `Logs/Errors/Errors_20260413.txt` | Datos/logs/estado | 78645 | — | No |
| `Logs/Errors/Errors_20260414.txt` | Datos/logs/estado | 87339 | — | No |
| `Logs/Errors/Errors_20260415.txt` | Datos/logs/estado | 148824 | — | No |
| `Logs/Errors/Errors_20260416.txt` | Datos/logs/estado | 232190 | — | No |
| `Logs/Errors/Errors_20260417.txt` | Datos/logs/estado | 98736 | — | No |
| `Logs/Errors/Errors_20260418.txt` | Datos/logs/estado | 4133 | — | No |
| `Logs/Errors/Errors_20260419.txt` | Datos/logs/estado | 67848 | — | No |
| `Logs/Errors/Errors_20260420.txt` | Datos/logs/estado | 446614 | — | No |
| `Logs/Errors/Errors_20260421.txt` | Datos/logs/estado | 532059 | — | No |
| `Logs/Errors/Errors_20260422.txt` | Datos/logs/estado | 295548 | — | No |
| `Logs/Errors/Errors_20260423.txt` | Datos/logs/estado | 23300 | — | No |
| `Logs/Errors/Errors_20260424.txt` | Datos/logs/estado | 161658 | — | No |
| `Logs/Errors/Errors_20260425.txt` | Datos/logs/estado | 33745 | — | No |
| `Logs/Errors/Errors_20260426.txt` | Datos/logs/estado | 1481 | — | No |
| `Logs/Errors/Errors_20260427.txt` | Datos/logs/estado | 258064 | — | No |
| `Logs/Errors/Errors_20260428.txt` | Datos/logs/estado | 515256 | — | No |
| `Logs/Errors/Errors_20260429.txt` | Datos/logs/estado | 79007 | — | No |
| `Logs/Errors/Errors_20260430.txt` | Datos/logs/estado | 32432 | — | No |
| `Logs/Errors/Errors_20260501.txt` | Datos/logs/estado | 69479 | — | No |
| `Logs/Errors/Errors_20260503.txt` | Datos/logs/estado | 4722 | — | No |
| `Logs/Errors/Errors_20260504.txt` | Datos/logs/estado | 31300 | — | No |
| `Logs/Errors/Errors_20260505.txt` | Datos/logs/estado | 57656 | — | No |
| `Logs/Errors/Errors_20260506.txt` | Datos/logs/estado | 62854 | — | No |
| `Logs/Errors/Errors_20260507.txt` | Datos/logs/estado | 99804 | — | No |
| `Logs/Errors/Errors_20260508.txt` | Datos/logs/estado | 731758 | — | No |
| `Logs/Errors/Errors_20260509.txt` | Datos/logs/estado | 21423 | — | No |
| `Logs/Errors/Errors_20260510.txt` | Datos/logs/estado | 10209 | — | No |
| `Logs/Errors/Errors_20260511.txt` | Datos/logs/estado | 1366978 | — | No |
| `Logs/Errors/Errors_20260512.txt` | Datos/logs/estado | 944884 | — | No |
| `Logs/Errors/Errors_20260513.txt` | Datos/logs/estado | 262484 | — | No |
| `Logs/Errors/Errors_20260514.txt` | Datos/logs/estado | 164893 | — | No |
| `Logs/Errors/Errors_20260515.txt` | Datos/logs/estado | 229254 | — | No |
| `Logs/Errors/Errors_20260516.txt` | Datos/logs/estado | 44569 | — | No |
| `Logs/Errors/Errors_20260517.txt` | Datos/logs/estado | 3174 | — | No |
| `Logs/Errors/Errors_20260518.txt` | Datos/logs/estado | 439874 | — | No |
| `Logs/Errors/Errors_20260519.txt` | Datos/logs/estado | 569356 | — | No |
| `Logs/Errors/Errors_20260520.txt` | Datos/logs/estado | 831461 | — | No |
| `Logs/Errors/Errors_20260521.txt` | Datos/logs/estado | 908771 | — | No |
| `Logs/Errors/Errors_20260522.txt` | Datos/logs/estado | 327023 | — | No |
| `Logs/Errors/Errors_20260525.txt` | Datos/logs/estado | 1915400 | — | No |
| `Logs/Errors/Errors_20260526.txt` | Datos/logs/estado | 334183 | — | No |
| `Logs/Errors/Errors_20260527.txt` | Datos/logs/estado | 129003 | — | No |
| `Logs/Errors/Errors_20260528.txt` | Datos/logs/estado | 153844 | — | No |
| `Logs/Errors/Errors_20260529.txt` | Datos/logs/estado | 1314538 | — | No |
| `Logs/Errors/Errors_20260530.txt` | Datos/logs/estado | 418536 | — | No |
| `Logs/Errors/Errors_20260601.txt` | Datos/logs/estado | 580414 | — | No |
| `Logs/Errors/Errors_20260602.txt` | Datos/logs/estado | 1223116 | — | No |
| `Logs/Errors/Errors_20260603.txt` | Datos/logs/estado | 2211618 | — | No |
| `Logs/Errors/Errors_20260604.txt` | Datos/logs/estado | 222128 | — | No |
| `Logs/Errors/Errors_20260605.txt` | Datos/logs/estado | 334210 | — | No |
| `Logs/Errors/Errors_20260606.txt` | Datos/logs/estado | 16231 | — | No |
| `Logs/Errors/Errors_20260608.txt` | Datos/logs/estado | 2895 | — | No |
| `Logs/Errors/Errors_20260609.txt` | Datos/logs/estado | 17860 | — | No |
| `Logs/Errors/Errors_20260610.txt` | Datos/logs/estado | 20661 | — | No |
| `Logs/Errors/Errors_20260611.txt` | Datos/logs/estado | 265879 | — | No |
| `Logs/Errors/Errors_20260612.txt` | Datos/logs/estado | 66171 | — | No |
| `Logs/Errors/Errors_20260614.txt` | Datos/logs/estado | 5321 | — | No |
| `Logs/Errors/Errors_20260615.txt` | Datos/logs/estado | 972729 | — | No |
| `Logs/Errors/Errors_20260616.txt` | Datos/logs/estado | 1139172 | — | No |
| `Logs/Errors/Errors_20260617.txt` | Datos/logs/estado | 1042790 | — | No |
| `Logs/Errors/Errors_20260618.txt` | Datos/logs/estado | 72799 | — | No |
| `Logs/Errors/Errors_20260619.txt` | Datos/logs/estado | 570386 | — | No |
| `Logs/Errors/Errors_20260620.txt` | Datos/logs/estado | 555210 | — | No |
| `Logs/Errors/Errors_20260621.txt` | Datos/logs/estado | 256412 | — | No |
| `Logs/Errors/Errors_20260622.txt` | Datos/logs/estado | 124883 | — | No |
| `Logs/Errors/Errors_20260623.txt` | Datos/logs/estado | 160394 | — | No |
| `Logs/Errors/Errors_20260624.txt` | Datos/logs/estado | 154031 | — | No |
| `Logs/Errors/Errors_20260625.txt` | Datos/logs/estado | 93857 | — | No |
| `Logs/Errors/Errors_20260626.txt` | Datos/logs/estado | 10307 | — | No |
| `Logs/Errors/Errors_20260629.txt` | Datos/logs/estado | 16407 | — | No |
| `Logs/Errors/Errors_20260630.txt` | Datos/logs/estado | 75610 | — | No |
| `Logs/Errors/Errors_20260701.txt` | Datos/logs/estado | 10378 | — | No |
| `Logs/Errors/Errors_20260702.txt` | Datos/logs/estado | 10921 | — | No |
| `Logs/Errors/Errors_20260707.txt` | Datos/logs/estado | 386964 | — | No |
| `Logs/Errors/Errors_20260708.txt` | Datos/logs/estado | 124144 | — | No |
| `Logs/Errors/Errors_20260709.txt` | Datos/logs/estado | 26070 | — | No |
| `Logs/Errors/Errors_20260710.txt` | Datos/logs/estado | 13879 | — | No |
| `Logs/Errors/Errors_20260713.txt` | Datos/logs/estado | 5168 | — | No |
| `Logs/Errors/Errors_20260714.txt` | Datos/logs/estado | 10862 | — | No |
| `Logs/Errors/Errors_20260716.txt` | Datos/logs/estado | 19378 | — | No |
| `Logs/Errors/Errors_20260721.txt` | Datos/logs/estado | 49061 | — | No |
| `Logs/Errors/Errors_20260725.txt` | Datos/logs/estado | 33269 | — | No |
| `Logs/Errors/Errors_20260731.txt` | Datos/logs/estado | 1171732 | — | No |
| `Logs/Errors/Errors_20260811.txt` | Datos/logs/estado | 1261514 | — | No |
| `Logs/Errors/Errors_20260819.txt` | Datos/logs/estado | 3131 | — | No |
| `Logs/Errors/Errors_20260820.txt` | Datos/logs/estado | 2346 | — | No |
| `Logs/Errors/Errors_20260826.txt` | Datos/logs/estado | 5477 | — | No |
| `Logs/Errors/Errors_20260827.txt` | Datos/logs/estado | 3127 | — | No |
| `Logs/Errors/Errors_20260902.txt` | Datos/logs/estado | 988363 | — | No |
| `Logs/Errors/Errors_20260904.txt` | Datos/logs/estado | 2346 | — | No |
| `Logs/Errors/Errors_20260908.txt` | Datos/logs/estado | 11390 | — | No |
| `Logs/Errors/Errors_20260909.txt` | Datos/logs/estado | 7382 | — | No |
| `Logs/Errors/Errors_20260918.txt` | Datos/logs/estado | 49547 | — | No |
| `Logs/Errors/Errors_20260921.txt` | Datos/logs/estado | 19868 | — | No |
| `Logs/Errors/Errors_20260922.txt` | Datos/logs/estado | 154560 | — | No |
| `Logs/Errors/Errors_20260928.txt` | Datos/logs/estado | 125016 | — | No |
| `Logs/Errors/Errors_20260929.txt` | Datos/logs/estado | 117262 | — | No |
| `Logs/Errors/Errors_20260930.txt` | Datos/logs/estado | 11328 | — | No |
| `Logs/Errors/Errors_20261001.txt` | Datos/logs/estado | 146808 | — | No |
| `Logs/Errors/Errors_20261002.txt` | Datos/logs/estado | 24934 | — | No |
| `Logs/Errors/Errors_20261003.txt` | Datos/logs/estado | 18844 | — | No |
| `Logs/Errors/Errors_20261004.txt` | Datos/logs/estado | 89764 | — | No |
| `Logs/Errors/Errors_20261005.txt` | Datos/logs/estado | 141926 | — | No |
| `Logs/Errors/Errors_20261006.txt` | Datos/logs/estado | 21582 | — | No |
| `Logs/Errors/Errors_20261009.txt` | Datos/logs/estado | 373499 | — | No |
| `Logs/Errors/Errors_20261013.txt` | Datos/logs/estado | 15454 | — | No |
| `Logs/Errors/Errors_20261014.txt` | Datos/logs/estado | 102283 | — | No |
| `Logs/Errors/Errors_20261015.txt` | Datos/logs/estado | 72589 | — | No |
| `Logs/Errors/Errors_20261016.txt` | Datos/logs/estado | 11986 | — | No |
| `Logs/Errors/Errors_20261020.txt` | Datos/logs/estado | 2346 | — | No |
| `Logs/Errors/Errors_20261028.txt` | Datos/logs/estado | 20002 | — | No |
| `Logs/Errors/Errors_20261030.txt` | Datos/logs/estado | 128829 | — | No |
| `Logs/Logger/Log2024_12_11.log` | Datos/logs/estado | 1521 | — | No |
| `Logs/Logger/Log2024_12_25.log` | Datos/logs/estado | 519 | — | No |
| `Logs/Logger/Log2024_12_30.log` | Datos/logs/estado | 13513 | — | No |
| `Logs/Logger/Log2024_12_31.log` | Datos/logs/estado | 18419 | — | No |
| `Logs/Logger/Log2025_01_02.log` | Datos/logs/estado | 12462 | — | No |
| `Logs/Logger/Log2025_01_03.log` | Datos/logs/estado | 6731 | — | No |
| `Logs/Logger/Log2025_01_04.log` | Datos/logs/estado | 8917 | — | No |
| `Logs/Logger/Log2025_01_05.log` | Datos/logs/estado | 528 | — | No |
| `Logs/Logger/Log2025_01_06.log` | Datos/logs/estado | 53827 | — | No |
| `Logs/Logger/Log2025_01_07.log` | Datos/logs/estado | 20902 | — | No |
| `Logs/Logger/Log2025_01_08.log` | Datos/logs/estado | 23788 | — | No |
| `Logs/Logger/Log2025_01_09.log` | Datos/logs/estado | 22793 | — | No |
| `Logs/Logger/Log2025_01_10.log` | Datos/logs/estado | 25108 | — | No |
| `Logs/Logger/Log2025_01_13.log` | Datos/logs/estado | 11805 | — | No |
| `Logs/Logger/Log2025_01_14.log` | Datos/logs/estado | 526 | — | No |
| `Logs/Logger/Log2025_01_15.log` | Datos/logs/estado | 22045 | — | No |
| `Logs/Logger/Log2025_01_16.log` | Datos/logs/estado | 27235 | — | No |
| `Logs/Logger/Log2025_01_17.log` | Datos/logs/estado | 21122 | — | No |
| `Logs/Logger/Log2025_01_19.log` | Datos/logs/estado | 18100 | — | No |
| `Logs/Logger/Log2025_01_20.log` | Datos/logs/estado | 30746 | — | No |
| `Logs/Logger/Log2025_01_21.log` | Datos/logs/estado | 71861 | — | No |
| `Logs/Logger/Log2025_01_22.log` | Datos/logs/estado | 66895 | — | No |
| `Logs/Logger/Log2025_01_23.log` | Datos/logs/estado | 270899 | — | No |
| `Logs/Logger/Log2025_01_26.log` | Datos/logs/estado | 28399 | — | No |
| `Logs/Logger/Log2025_01_27.log` | Datos/logs/estado | 22295 | — | No |
| `Logs/Logger/Log2025_02_04.log` | Datos/logs/estado | 1011 | — | No |
| `Logs/Logger/Log2025_02_05.log` | Datos/logs/estado | 519 | — | No |
| `Logs/Logger/Log2025_02_06.log` | Datos/logs/estado | 512 | — | No |
| `Logs/Logger/Log2025_02_07.log` | Datos/logs/estado | 1996 | — | No |
| `Logs/Logger/Log2025_02_08.log` | Datos/logs/estado | 519 | — | No |
| `Logs/Logger/Log2025_02_09.log` | Datos/logs/estado | 2531 | — | No |
| `Logs/Logger/Log2025_02_10.log` | Datos/logs/estado | 8579 | — | No |
| `Logs/Logger/Log2025_02_12.log` | Datos/logs/estado | 4494 | — | No |
| `Logs/Logger/Log2025_02_15.log` | Datos/logs/estado | 1530 | — | No |
| `Logs/Logger/Log2025_02_16.log` | Datos/logs/estado | 11472 | — | No |
| `Logs/Logger/Log2025_02_17.log` | Datos/logs/estado | 1513 | — | No |
| `Logs/Logger/Log2025_02_18.log` | Datos/logs/estado | 2958 | — | No |
| `Logs/Logger/Log2025_02_19.log` | Datos/logs/estado | 519 | — | No |
| `Logs/Logger/Log2025_02_20.log` | Datos/logs/estado | 3514 | — | No |
| `Logs/Logger/Log2025_02_23.log` | Datos/logs/estado | 3602 | — | No |
| `Logs/Logger/Log2025_02_24.log` | Datos/logs/estado | 1639 | — | No |
| `Logs/Logger/Log2025_02_25.log` | Datos/logs/estado | 3505 | — | No |
| `Logs/Logger/Log2025_02_26.log` | Datos/logs/estado | 6210 | — | No |
| `Logs/Logger/Log2025_02_27.log` | Datos/logs/estado | 25264 | — | No |
| `Logs/Logger/Log2025_02_28.log` | Datos/logs/estado | 40832 | — | No |
| `Logs/Logger/Log2025_03_01.log` | Datos/logs/estado | 1021 | — | No |
| `Logs/Logger/Log2025_03_02.log` | Datos/logs/estado | 36982 | — | No |
| `Logs/Logger/Log2025_03_03.log` | Datos/logs/estado | 16202 | — | No |
| `Logs/Logger/Log2025_03_04.log` | Datos/logs/estado | 7527 | — | No |
| `Logs/Logger/Log2025_03_05.log` | Datos/logs/estado | 1988 | — | No |
| `Logs/Logger/Log2025_03_06.log` | Datos/logs/estado | 50185 | — | No |
| `Logs/Logger/Log2025_03_07.log` | Datos/logs/estado | 520 | — | No |
| `Logs/Logger/Log2025_03_11.log` | Datos/logs/estado | 518 | — | No |
| `Logs/Logger/Log2025_03_12.log` | Datos/logs/estado | 517 | — | No |
| `Logs/Logger/Log2025_03_20.log` | Datos/logs/estado | 517 | — | No |
| `Logs/Logger/Log2025_03_22.log` | Datos/logs/estado | 10456 | — | No |
| `Logs/Logger/Log2025_03_24.log` | Datos/logs/estado | 23285 | — | No |
| `Logs/Logger/Log2025_03_25.log` | Datos/logs/estado | 1482 | — | No |
| `Logs/Logger/Log2025_03_27.log` | Datos/logs/estado | 39135 | — | No |
| `Logs/Logger/Log2025_03_28.log` | Datos/logs/estado | 12191 | — | No |
| `Logs/Logger/Log2025_04_02.log` | Datos/logs/estado | 741 | — | No |
| `Logs/Logger/Log2025_04_03.log` | Datos/logs/estado | 7242 | — | No |
| `Logs/Logger/Log2025_04_11.log` | Datos/logs/estado | 1482 | — | No |
| `Logs/Logger/Log2025_04_14.log` | Datos/logs/estado | 33735 | — | No |
| `Logs/Logger/Log2025_04_15.log` | Datos/logs/estado | 743 | — | No |
| `Logs/Logger/Log2025_04_16.log` | Datos/logs/estado | 756 | — | No |
| `Logs/Logger/Log2025_04_21.log` | Datos/logs/estado | 1451 | — | No |
| `Logs/Logger/Log2025_04_29.log` | Datos/logs/estado | 37213 | — | No |
| `Logs/Logger/Log2025_04_30.log` | Datos/logs/estado | 6452 | — | No |
| `Logs/Logger/Log2025_05_06.log` | Datos/logs/estado | 12306 | — | No |
| `Logs/Logger/Log2025_06_12.log` | Datos/logs/estado | 1507 | — | No |
| `Logs/Logger/Log2025_06_16.log` | Datos/logs/estado | 2935 | — | No |
| `Logs/Logger/Log2025_06_24.log` | Datos/logs/estado | 751 | — | No |
| `Logs/Logger/Log2025_06_26.log` | Datos/logs/estado | 4392 | — | No |
| `Logs/Logger/Log2025_07_04.log` | Datos/logs/estado | 5017 | — | No |
| `Logs/Logger/Log2025_07_09.log` | Datos/logs/estado | 3756 | — | No |
| `Logs/Logger/Log2025_07_10.log` | Datos/logs/estado | 7130 | — | No |
| `Logs/Logger/Log2025_07_16.log` | Datos/logs/estado | 24914 | — | No |
| `Logs/Logger/Log2025_07_17.log` | Datos/logs/estado | 132239 | — | No |
| `Logs/Logger/Log2025_07_21.log` | Datos/logs/estado | 748 | — | No |
| `Logs/Logger/Log2025_08_03.log` | Datos/logs/estado | 2145 | — | No |
| `Logs/Logger/Log2025_08_06.log` | Datos/logs/estado | 1074 | — | No |
| `Logs/Logger/Log2025_08_10.log` | Datos/logs/estado | 1074 | — | No |
| `Logs/Logger/Log2025_08_12.log` | Datos/logs/estado | 2145 | — | No |
| `Logs/Logger/Log2025_09_15.log` | Datos/logs/estado | 10709 | — | No |
| `Logs/Logger/Log2025_09_16.log` | Datos/logs/estado | 1074 | — | No |
| `Logs/Logger/Log2025_09_17.log` | Datos/logs/estado | 19592 | — | No |
| `Logs/Logger/Log2025_09_19.log` | Datos/logs/estado | 4503 | — | No |
| `Logs/Logger/Log2025_09_20.log` | Datos/logs/estado | 87811 | — | No |
| `Logs/Logger/Log2025_09_23.log` | Datos/logs/estado | 1514 | — | No |
| `Logs/Logger/Log2025_10_03.log` | Datos/logs/estado | 1074 | — | No |
| `Logs/Logger/Log2025_10_06.log` | Datos/logs/estado | 1074 | — | No |
| `Logs/Logger/Log2025_11_01.log` | Datos/logs/estado | 6827 | — | No |
| `Logs/Logger/Log2026_01_07.log` | Datos/logs/estado | 35559 | — | No |
| `Logs/Logger/Log2026_01_08.log` | Datos/logs/estado | 23359 | — | No |
| `Logs/Logger/Log2026_01_14.log` | Datos/logs/estado | 4300 | — | No |
| `Logs/Logger/Log2026_01_16.log` | Datos/logs/estado | 1074 | — | No |
| `Logs/Logger/Log2026_01_21.log` | Datos/logs/estado | 3216 | — | No |
| `Logs/Logger/Log2026_01_23.log` | Datos/logs/estado | 2306 | — | No |
| `Logs/Logger/Log2026_01_27.log` | Datos/logs/estado | 3586 | — | No |
| `Logs/Logger/Log2026_01_28.log` | Datos/logs/estado | 5759 | — | No |
| `Logs/Logger/Log2026_01_30.log` | Datos/logs/estado | 1074 | — | No |
| `Logs/Logger/Log2026_02_03.log` | Datos/logs/estado | 3609 | — | No |
| `Logs/Logger/Log2026_02_27.log` | Datos/logs/estado | 8674 | — | No |
| `Logs/Logger/Log2026_02_28.log` | Datos/logs/estado | 8612 | — | No |
| `Logs/Logger/Log2026_03_06.log` | Datos/logs/estado | 3608 | — | No |
| `Logs/Logger/Log2026_03_07.log` | Datos/logs/estado | 751 | — | No |
| `Logs/Logger/Log2026_03_08.log` | Datos/logs/estado | 1074 | — | No |
| `Logs/Logger/Log2026_03_09.log` | Datos/logs/estado | 31782 | — | No |
| `Logs/Logger/Log2026_03_11.log` | Datos/logs/estado | 2109 | — | No |
| `Logs/Logger/Log2026_03_12.log` | Datos/logs/estado | 750 | — | No |
| `Logs/Logger/Log2026_03_13.log` | Datos/logs/estado | 11453 | — | No |
| `Logs/Logger/Log2026_03_16.log` | Datos/logs/estado | 71131 | — | No |
| `Logs/Logger/Log2026_03_17.log` | Datos/logs/estado | 30226 | — | No |
| `Logs/Logger/Log2026_03_18.log` | Datos/logs/estado | 88499 | — | No |
| `Logs/Logger/Log2026_03_23.log` | Datos/logs/estado | 7916 | — | No |
| `Logs/Logger/Log2026_03_24.log` | Datos/logs/estado | 7937 | — | No |
| `Logs/Logger/Log2026_03_25.log` | Datos/logs/estado | 94796 | — | No |
| `Logs/Logger/Log2026_03_26.log` | Datos/logs/estado | 117844 | — | No |
| `Logs/Logger/Log2026_03_27.log` | Datos/logs/estado | 34671 | — | No |
| `Logs/Logger/Log2026_03_29.log` | Datos/logs/estado | 1406763 | — | No |
| `Logs/Logger/Log2026_03_30.log` | Datos/logs/estado | 232022 | — | No |
| `Logs/Logger/Log2026_03_31.log` | Datos/logs/estado | 72787 | — | No |
| `Logs/Logger/Log2026_04_01.log` | Datos/logs/estado | 52136 | — | No |
| `Logs/Logger/Log2026_04_02.log` | Datos/logs/estado | 40884 | — | No |
| `Logs/Logger/Log2026_04_03.log` | Datos/logs/estado | 94495 | — | No |
| `Logs/Logger/Log2026_04_06.log` | Datos/logs/estado | 31498 | — | No |
| `Logs/Logger/Log2026_04_07.log` | Datos/logs/estado | 69873 | — | No |
| `Logs/Logger/Log2026_04_08.log` | Datos/logs/estado | 15074 | — | No |
| `Logs/Logger/Log2026_04_09.log` | Datos/logs/estado | 17130 | — | No |
| `Logs/Logger/Log2026_04_10.log` | Datos/logs/estado | 4928 | — | No |
| `Logs/Logger/Log2026_04_13.log` | Datos/logs/estado | 19587 | — | No |
| `Logs/Logger/Log2026_04_14.log` | Datos/logs/estado | 16868 | — | No |
| `Logs/Logger/Log2026_04_15.log` | Datos/logs/estado | 38187 | — | No |
| `Logs/Logger/Log2026_04_16.log` | Datos/logs/estado | 52162 | — | No |
| `Logs/Logger/Log2026_04_17.log` | Datos/logs/estado | 34824 | — | No |
| `Logs/Logger/Log2026_04_19.log` | Datos/logs/estado | 1285240 | — | No |
| `Logs/Logger/Log2026_04_20.log` | Datos/logs/estado | 268988 | — | No |
| `Logs/Logger/Log2026_04_21.log` | Datos/logs/estado | 224001 | — | No |
| `Logs/Logger/Log2026_04_22.log` | Datos/logs/estado | 53646 | — | No |
| `Logs/Logger/Log2026_04_23.log` | Datos/logs/estado | 13053 | — | No |
| `Logs/Logger/Log2026_04_24.log` | Datos/logs/estado | 75494 | — | No |
| `Logs/Logger/Log2026_04_27.log` | Datos/logs/estado | 131266 | — | No |
| `Logs/Logger/Log2026_04_28.log` | Datos/logs/estado | 1924451 | — | No |
| `Logs/Logger/Log2026_04_29.log` | Datos/logs/estado | 70424 | — | No |
| `Logs/Logger/Log2026_04_30.log` | Datos/logs/estado | 3830 | — | No |
| `Logs/Logger/Log2026_05_01.log` | Datos/logs/estado | 27016 | — | No |
| `Logs/Logger/Log2026_05_04.log` | Datos/logs/estado | 2395 | — | No |
| `Logs/Logger/Log2026_05_05.log` | Datos/logs/estado | 14651 | — | No |
| `Logs/Logger/Log2026_05_06.log` | Datos/logs/estado | 31931 | — | No |
| `Logs/Logger/Log2026_05_07.log` | Datos/logs/estado | 92653 | — | No |
| `Logs/Logger/Log2026_05_08.log` | Datos/logs/estado | 223844 | — | No |
| `Logs/Logger/Log2026_05_11.log` | Datos/logs/estado | 319018 | — | No |
| `Logs/Logger/Log2026_05_12.log` | Datos/logs/estado | 109432 | — | No |
| `Logs/Logger/Log2026_05_13.log` | Datos/logs/estado | 106693 | — | No |
| `Logs/Logger/Log2026_05_14.log` | Datos/logs/estado | 213370 | — | No |
| `Logs/Logger/Log2026_05_15.log` | Datos/logs/estado | 236419 | — | No |
| `Logs/Logger/Log2026_05_16.log` | Datos/logs/estado | 15903 | — | No |
| `Logs/Logger/Log2026_05_18.log` | Datos/logs/estado | 219213 | — | No |
| `Logs/Logger/Log2026_05_19.log` | Datos/logs/estado | 397296 | — | No |
| `Logs/Logger/Log2026_05_20.log` | Datos/logs/estado | 295194 | — | No |
| `Logs/Logger/Log2026_05_21.log` | Datos/logs/estado | 76854 | — | No |
| `Logs/Logger/Log2026_05_22.log` | Datos/logs/estado | 157097 | — | No |
| `Logs/Logger/Log2026_05_25.log` | Datos/logs/estado | 78360 | — | No |
| `Logs/Logger/Log2026_05_26.log` | Datos/logs/estado | 78179 | — | No |
| `Logs/Logger/Log2026_05_27.log` | Datos/logs/estado | 85812 | — | No |
| `Logs/Logger/Log2026_05_28.log` | Datos/logs/estado | 106865 | — | No |
| `Logs/Logger/Log2026_05_29.log` | Datos/logs/estado | 383932 | — | No |
| `Logs/Logger/Log2026_05_30.log` | Datos/logs/estado | 191150 | — | No |
| `Logs/Logger/Log2026_06_01.log` | Datos/logs/estado | 88210 | — | No |
| `Logs/Logger/Log2026_06_02.log` | Datos/logs/estado | 976860 | — | No |
| `Logs/Logger/Log2026_06_03.log` | Datos/logs/estado | 393946 | — | No |
| `Logs/Logger/Log2026_06_04.log` | Datos/logs/estado | 26908 | — | No |
| `Logs/Logger/Log2026_06_05.log` | Datos/logs/estado | 83824 | — | No |
| `Logs/Logger/Log2026_06_06.log` | Datos/logs/estado | 2959 | — | No |
| `Logs/Logger/Log2026_06_09.log` | Datos/logs/estado | 6126 | — | No |
| `Logs/Logger/Log2026_06_10.log` | Datos/logs/estado | 5347 | — | No |
| `Logs/Logger/Log2026_06_11.log` | Datos/logs/estado | 31153 | — | No |
| `Logs/Logger/Log2026_06_12.log` | Datos/logs/estado | 17316 | — | No |
| `Logs/Logger/Log2026_06_14.log` | Datos/logs/estado | 2089 | — | No |
| `Logs/Logger/Log2026_06_15.log` | Datos/logs/estado | 309721 | — | No |
| `Logs/Logger/Log2026_06_16.log` | Datos/logs/estado | 242595 | — | No |
| `Logs/Logger/Log2026_06_17.log` | Datos/logs/estado | 195881 | — | No |
| `Logs/Logger/Log2026_06_18.log` | Datos/logs/estado | 5778 | — | No |
| `Logs/Logger/Log2026_06_19.log` | Datos/logs/estado | 206152 | — | No |
| `Logs/Logger/Log2026_06_20.log` | Datos/logs/estado | 56334 | — | No |
| `Logs/Logger/Log2026_06_21.log` | Datos/logs/estado | 24271 | — | No |
| `Logs/Logger/Log2026_06_22.log` | Datos/logs/estado | 41162 | — | No |
| `Logs/Logger/Log2026_06_23.log` | Datos/logs/estado | 79196 | — | No |
| `Logs/Logger/Log2026_06_24.log` | Datos/logs/estado | 96214 | — | No |
| `Logs/Logger/Log2026_06_25.log` | Datos/logs/estado | 65125 | — | No |
| `Logs/Logger/Log2026_06_26.log` | Datos/logs/estado | 8696 | — | No |
| `Logs/Logger/Log2026_06_30.log` | Datos/logs/estado | 18151 | — | No |
| `Logs/Logger/Log2026_07_01.log` | Datos/logs/estado | 4315 | — | No |
| `Logs/Logger/Log2026_07_02.log` | Datos/logs/estado | 2198 | — | No |
| `Logs/Logger/Log2026_07_07.log` | Datos/logs/estado | 12599 | — | No |
| `Logs/Logger/Log2026_07_08.log` | Datos/logs/estado | 79171 | — | No |
| `Logs/Logger/Log2026_07_09.log` | Datos/logs/estado | 58290 | — | No |
| `Logs/Logger/Log2026_07_10.log` | Datos/logs/estado | 57725 | — | No |
| `Logs/Logger/Log2026_07_13.log` | Datos/logs/estado | 13502 | — | No |
| `Logs/Logger/Log2026_07_14.log` | Datos/logs/estado | 11659 | — | No |
| `Logs/Logger/Log2026_07_16.log` | Datos/logs/estado | 5551 | — | No |
| `Logs/Logger/Log2026_07_21.log` | Datos/logs/estado | 18744 | — | No |
| `Logs/Logger/Log2026_07_25.log` | Datos/logs/estado | 9244 | — | No |
| `Logs/Logger/Log2026_07_31.log` | Datos/logs/estado | 32646 | — | No |
| `Logs/Logger/Log2026_08_11.log` | Datos/logs/estado | 1507 | — | No |
| `Logs/Logger/Log2026_08_19.log` | Datos/logs/estado | 1505 | — | No |
| `Logs/Logger/Log2026_08_20.log` | Datos/logs/estado | 5295 | — | No |
| `Logs/Logger/Log2026_08_26.log` | Datos/logs/estado | 6619 | — | No |
| `Logs/Logger/Log2026_08_27.log` | Datos/logs/estado | 20636 | — | No |
| `Logs/Logger/Log2026_09_02.log` | Datos/logs/estado | 41627 | — | No |
| `Logs/Logger/Log2026_09_04.log` | Datos/logs/estado | 6708 | — | No |
| `Logs/Logger/Log2026_09_08.log` | Datos/logs/estado | 21492 | — | No |
| `Logs/Logger/Log2026_09_09.log` | Datos/logs/estado | 33698 | — | No |
| `Logs/Logger/Log2026_09_18.log` | Datos/logs/estado | 1514 | — | No |
| `Logs/Logger/Log2026_09_22.log` | Datos/logs/estado | 14703 | — | No |
| `Logs/Logger/Log2026_09_28.log` | Datos/logs/estado | 153990 | — | No |
| `Logs/Logger/Log2026_09_29.log` | Datos/logs/estado | 325771 | — | No |
| `Logs/Logger/Log2026_09_30.log` | Datos/logs/estado | 20197 | — | No |
| `Logs/Logger/Log2026_10_01.log` | Datos/logs/estado | 154520 | — | No |
| `Logs/Logger/Log2026_10_02.log` | Datos/logs/estado | 13120 | — | No |
| `Logs/Logger/Log2026_10_03.log` | Datos/logs/estado | 6203 | — | No |
| `Logs/Logger/Log2026_10_04.log` | Datos/logs/estado | 3993 | — | No |
| `Logs/Logger/Log2026_10_05.log` | Datos/logs/estado | 56242 | — | No |
| `Logs/Logger/Log2026_10_06.log` | Datos/logs/estado | 14016 | — | No |
| `Logs/Logger/Log2026_10_09.log` | Datos/logs/estado | 18686 | — | No |
| `Logs/Logger/Log2026_10_13.log` | Datos/logs/estado | 6579 | — | No |
| `Logs/Logger/Log2026_10_14.log` | Datos/logs/estado | 71145 | — | No |
| `Logs/Logger/Log2026_10_15.log` | Datos/logs/estado | 51783 | — | No |
| `Logs/Logger/Log2026_10_16.log` | Datos/logs/estado | 30789 | — | No |
| `Logs/Logger/Log2026_10_20.log` | Datos/logs/estado | 2127 | — | No |
| `Logs/Logger/Log2026_10_28.log` | Datos/logs/estado | 11312 | — | No |
| `Logs/Logger/Log2026_10_30.log` | Datos/logs/estado | 187314 | — | No |
| `Logs/Logger/Log2026_10_30.log_1` | Datos/logs/estado | 510 | — | No |
| `Logs/SQLLogs/Dummy.txt` | Datos/logs/estado | 3 | — | No |
| `Logs/TaskManager/Dummy.txt` | Datos/logs/estado | 3 | — | No |
| `Logs/TaskManager/TaskManager_20240830.log` | Datos/logs/estado | 475 | — | No |
| `Logs/TaskManager/TaskManager_20241230.log` | Datos/logs/estado | 2223139 | — | No |
| `Logs/TaskManager/TaskManager_20241231.log` | Datos/logs/estado | 1103426 | — | No |
| `Logs/TaskManager/TaskManager_20250101.log` | Datos/logs/estado | 185087 | — | No |
| `Logs/TaskManager/TaskManager_20250102.log` | Datos/logs/estado | 1817795 | — | No |
| `Logs/TaskManager/TaskManager_20250103.log` | Datos/logs/estado | 1714157 | — | No |
| `Logs/TaskManager/TaskManager_20250104.log` | Datos/logs/estado | 1180623 | — | No |
| `Logs/TaskManager/TaskManager_20250105.log` | Datos/logs/estado | 277629 | — | No |
| `Logs/TaskManager/TaskManager_20250106.log` | Datos/logs/estado | 1566609 | — | No |
| `Logs/TaskManager/TaskManager_20250107.log` | Datos/logs/estado | 1415284 | — | No |
| `Logs/TaskManager/TaskManager_20250108.log` | Datos/logs/estado | 912440 | — | No |
| `Logs/TaskManager/TaskManager_20250109.log` | Datos/logs/estado | 934159 | — | No |
| `Logs/TaskManager/TaskManager_20250110.log` | Datos/logs/estado | 969334 | — | No |
| `Logs/TaskManager/TaskManager_20250111.log` | Datos/logs/estado | 332635 | — | No |
| `Logs/TaskManager/TaskManager_20250112.log` | Datos/logs/estado | 311152 | — | No |
| `Logs/TaskManager/TaskManager_20250113.log` | Datos/logs/estado | 683681 | — | No |
| `Logs/TaskManager/TaskManager_20250114.log` | Datos/logs/estado | 651338 | — | No |
| `Logs/TaskManager/TaskManager_20250115.log` | Datos/logs/estado | 908426 | — | No |
| `Logs/TaskManager/TaskManager_20250116.log` | Datos/logs/estado | 1177554 | — | No |
| `Logs/TaskManager/TaskManager_20250117.log` | Datos/logs/estado | 977125 | — | No |
| `Logs/TaskManager/TaskManager_20250118.log` | Datos/logs/estado | 264881 | — | No |
| `Logs/TaskManager/TaskManager_20250119.log` | Datos/logs/estado | 633397 | — | No |
| `Logs/TaskManager/TaskManager_20250120.log` | Datos/logs/estado | 1258292 | — | No |
| `Logs/TaskManager/TaskManager_20250121.log` | Datos/logs/estado | 1277887 | — | No |
| `Logs/TaskManager/TaskManager_20250122.log` | Datos/logs/estado | 1139782 | — | No |
| `Logs/TaskManager/TaskManager_20250123.log` | Datos/logs/estado | 1686532 | — | No |
| `Logs/TaskManager/TaskManager_20250124.log` | Datos/logs/estado | 468379 | — | No |
| `Logs/TaskManager/TaskManager_20250125.log` | Datos/logs/estado | 166673 | — | No |
| `Logs/TaskManager/TaskManager_20250126.log` | Datos/logs/estado | 514650 | — | No |
| `Logs/TaskManager/TaskManager_20250127.log` | Datos/logs/estado | 1022923 | — | No |
| `Logs/TaskManager/TaskManager_20250128.log` | Datos/logs/estado | 397320 | — | No |
| `Logs/TaskManager/TaskManager_20250129.log` | Datos/logs/estado | 244578 | — | No |
| `Logs/TaskManager/TaskManager_20250130.log` | Datos/logs/estado | 321539 | — | No |
| `Logs/TaskManager/TaskManager_20250131.log` | Datos/logs/estado | 338301 | — | No |
| `Logs/TaskManager/TaskManager_20250201.log` | Datos/logs/estado | 289669 | — | No |
| `Logs/TaskManager/TaskManager_20250202.log` | Datos/logs/estado | 277629 | — | No |
| `Logs/TaskManager/TaskManager_20250203.log` | Datos/logs/estado | 341842 | — | No |
| `Logs/TaskManager/TaskManager_20250204.log` | Datos/logs/estado | 703748 | — | No |
| `Logs/TaskManager/TaskManager_20250205.log` | Datos/logs/estado | 453034 | — | No |
| `Logs/TaskManager/TaskManager_20250206.log` | Datos/logs/estado | 506151 | — | No |
| `Logs/TaskManager/TaskManager_20250207.log` | Datos/logs/estado | 1131991 | — | No |
| `Logs/TaskManager/TaskManager_20250208.log` | Datos/logs/estado | 311152 | — | No |
| `Logs/TaskManager/TaskManager_20250209.log` | Datos/logs/estado | 688639 | — | No |
| `Logs/TaskManager/TaskManager_20250210.log` | Datos/logs/estado | 1410798 | — | No |
| `Logs/TaskManager/TaskManager_20250211.log` | Datos/logs/estado | 305014 | — | No |
| `Logs/TaskManager/TaskManager_20250212.log` | Datos/logs/estado | 860739 | — | No |
| `Logs/TaskManager/TaskManager_20250213.log` | Datos/logs/estado | 286600 | — | No |
| `Logs/TaskManager/TaskManager_20250214.log` | Datos/logs/estado | 415970 | — | No |
| `Logs/TaskManager/TaskManager_20250215.log` | Datos/logs/estado | 754268 | — | No |
| `Logs/TaskManager/TaskManager_20250216.log` | Datos/logs/estado | 1930167 | — | No |
| `Logs/TaskManager/TaskManager_20250217.log` | Datos/logs/estado | 984207 | — | No |
| `Logs/TaskManager/TaskManager_20250218.log` | Datos/logs/estado | 873487 | — | No |
| `Logs/TaskManager/TaskManager_20250219.log` | Datos/logs/estado | 2861727 | — | No |
| `Logs/TaskManager/TaskManager_20250220.log` | Datos/logs/estado | 3223633 | — | No |
| `Logs/TaskManager/TaskManager_20250221.log` | Datos/logs/estado | 2551758 | — | No |
| `Logs/TaskManager/TaskManager_20250222.log` | Datos/logs/estado | 878917 | — | No |
| `Logs/TaskManager/TaskManager_20250223.log` | Datos/logs/estado | 1599660 | — | No |
| `Logs/TaskManager/TaskManager_20250224.log` | Datos/logs/estado | 1486343 | — | No |
| `Logs/TaskManager/TaskManager_20250225.log` | Datos/logs/estado | 3067586 | — | No |
| `Logs/TaskManager/TaskManager_20250226.log` | Datos/logs/estado | 3094735 | — | No |
| `Logs/TaskManager/TaskManager_20250227.log` | Datos/logs/estado | 3898577 | — | No |
| `Logs/TaskManager/TaskManager_20250228.log` | Datos/logs/estado | 2284755 | — | No |
| `Logs/TaskManager/TaskManager_20250301.log` | Datos/logs/estado | 298404 | — | No |
| `Logs/TaskManager/TaskManager_20250302.log` | Datos/logs/estado | 1164098 | — | No |
| `Logs/TaskManager/TaskManager_20250303.log` | Datos/logs/estado | 998372 | — | No |
| `Logs/TaskManager/TaskManager_20250304.log` | Datos/logs/estado | 996247 | — | No |
| `Logs/TaskManager/TaskManager_20250305.log` | Datos/logs/estado | 2809318 | — | No |
| `Logs/TaskManager/TaskManager_20250306.log` | Datos/logs/estado | 1922849 | — | No |
| `Logs/TaskManager/TaskManager_20250307.log` | Datos/logs/estado | 2020821 | — | No |
| `Logs/TaskManager/TaskManager_20250308.log` | Datos/logs/estado | 1038269 | — | No |
| `Logs/TaskManager/TaskManager_20250309.log` | Datos/logs/estado | 725231 | — | No |
| `Logs/TaskManager/TaskManager_20250310.log` | Datos/logs/estado | 98919 | — | No |
| `Logs/TaskManager/TaskManager_20250311.log` | Datos/logs/estado | 185087 | — | No |
| `Logs/TaskManager/TaskManager_20250312.log` | Datos/logs/estado | 860031 | — | No |
| `Logs/TaskManager/TaskManager_20250313.log` | Datos/logs/estado | 169742 | — | No |
| `Logs/TaskManager/TaskManager_20250314.log` | Datos/logs/estado | 1100121 | — | No |
| `Logs/TaskManager/TaskManager_20250315.log` | Datos/logs/estado | 419747 | — | No |
| `Logs/TaskManager/TaskManager_20250316.log` | Datos/logs/estado | 369227 | — | No |
| `Logs/TaskManager/TaskManager_20250317.log` | Datos/logs/estado | 95614 | — | No |
| `Logs/TaskManager/TaskManager_20250318.log` | Datos/logs/estado | 101988 | — | No |
| `Logs/TaskManager/TaskManager_20250319.log` | Datos/logs/estado | 142121 | — | No |
| `Logs/TaskManager/TaskManager_20250320.log` | Datos/logs/estado | 784486 | — | No |
| `Logs/TaskManager/TaskManager_20250321.log` | Datos/logs/estado | 92545 | — | No |
| `Logs/TaskManager/TaskManager_20250322.log` | Datos/logs/estado | 356951 | — | No |
| `Logs/TaskManager/TaskManager_20250323.log` | Datos/logs/estado | 332399 | — | No |
| `Logs/TaskManager/TaskManager_20250324.log` | Datos/logs/estado | 1123965 | — | No |
| `Logs/TaskManager/TaskManager_20250325.log` | Datos/logs/estado | 1398522 | — | No |
| `Logs/TaskManager/TaskManager_20250326.log` | Datos/logs/estado | 363089 | — | No |
| `Logs/TaskManager/TaskManager_20250327.log` | Datos/logs/estado | 917869 | — | No |
| `Logs/TaskManager/TaskManager_20250328.log` | Datos/logs/estado | 353882 | — | No |
| `Logs/TaskManager/TaskManager_20250329.log` | Datos/logs/estado | 163368 | — | No |
| `Logs/TaskManager/TaskManager_20250330.log` | Datos/logs/estado | 169034 | — | No |
| `Logs/TaskManager/TaskManager_20250331.log` | Datos/logs/estado | 839256 | — | No |
| `Logs/TaskManager/TaskManager_20250401.log` | Datos/logs/estado | 2161759 | — | No |
| `Logs/TaskManager/TaskManager_20250402.log` | Datos/logs/estado | 1588092 | — | No |
| `Logs/TaskManager/TaskManager_20250403.log` | Datos/logs/estado | 786611 | — | No |
| `Logs/TaskManager/TaskManager_20250404.log` | Datos/logs/estado | 3308 | — | No |
| `Logs/TaskManager/TaskManager_20250405.log` | Datos/logs/estado | 123707 | — | No |
| `Logs/TaskManager/TaskManager_20250406.log` | Datos/logs/estado | 92309 | — | No |
| `Logs/TaskManager/TaskManager_20250407.log` | Datos/logs/estado | 188156 | — | No |
| `Logs/TaskManager/TaskManager_20250408.log` | Datos/logs/estado | 203265 | — | No |
| `Logs/TaskManager/TaskManager_20250409.log` | Datos/logs/estado | 1506881 | — | No |
| `Logs/TaskManager/TaskManager_20250410.log` | Datos/logs/estado | 323900 | — | No |
| `Logs/TaskManager/TaskManager_20250411.log` | Datos/logs/estado | 369398 | — | No |
| `Logs/TaskManager/TaskManager_20250412.log` | Datos/logs/estado | 232745 | — | No |
| `Logs/TaskManager/TaskManager_20250413.log` | Datos/logs/estado | 27936 | — | No |
| `Logs/TaskManager/TaskManager_20250414.log` | Datos/logs/estado | 197565 | — | No |
| `Logs/TaskManager/TaskManager_20250415.log` | Datos/logs/estado | 78803 | — | No |
| `Logs/TaskManager/TaskManager_20250416.log` | Datos/logs/estado | 133914 | — | No |
| `Logs/TaskManager/TaskManager_20250417.log` | Datos/logs/estado | 74533 | — | No |
| `Logs/TaskManager/TaskManager_20250418.log` | Datos/logs/estado | 43545 | — | No |
| `Logs/TaskManager/TaskManager_20250419.log` | Datos/logs/estado | 8530 | — | No |
| `Logs/TaskManager/TaskManager_20250420.log` | Datos/logs/estado | 48518 | — | No |
| `Logs/TaskManager/TaskManager_20250421.log` | Datos/logs/estado | 33458 | — | No |
| `Logs/TaskManager/TaskManager_20250422.log` | Datos/logs/estado | 27936 | — | No |
| `Logs/TaskManager/TaskManager_20250423.log` | Datos/logs/estado | 96994 | — | No |
| `Logs/TaskManager/TaskManager_20250424.log` | Datos/logs/estado | 231812 | — | No |
| `Logs/TaskManager/TaskManager_20250425.log` | Datos/logs/estado | 321209 | — | No |
| `Logs/TaskManager/TaskManager_20250426.log` | Datos/logs/estado | 380347 | — | No |
| `Logs/TaskManager/TaskManager_20250427.log` | Datos/logs/estado | 388184 | — | No |
| `Logs/TaskManager/TaskManager_20250428.log` | Datos/logs/estado | 460284 | — | No |
| `Logs/TaskManager/TaskManager_20250429.log` | Datos/logs/estado | 461447 | — | No |
| `Logs/TaskManager/TaskManager_20250430.log` | Datos/logs/estado | 623916 | — | No |
| `Logs/TaskManager/TaskManager_20250501.log` | Datos/logs/estado | 390497 | — | No |
| `Logs/TaskManager/TaskManager_20250502.log` | Datos/logs/estado | 501435 | — | No |
| `Logs/TaskManager/TaskManager_20250503.log` | Datos/logs/estado | 241732 | — | No |
| `Logs/TaskManager/TaskManager_20250504.log` | Datos/logs/estado | 167458 | — | No |
| `Logs/TaskManager/TaskManager_20250505.log` | Datos/logs/estado | 553881 | — | No |
| `Logs/TaskManager/TaskManager_20250506.log` | Datos/logs/estado | 566049 | — | No |
| `Logs/TaskManager/TaskManager_20250507.log` | Datos/logs/estado | 611618 | — | No |
| `Logs/TaskManager/TaskManager_20250508.log` | Datos/logs/estado | 554615 | — | No |
| `Logs/TaskManager/TaskManager_20250509.log` | Datos/logs/estado | 460718 | — | No |
| `Logs/TaskManager/TaskManager_20250510.log` | Datos/logs/estado | 573101 | — | No |
| `Logs/TaskManager/TaskManager_20250511.log` | Datos/logs/estado | 256395 | — | No |
| `Logs/TaskManager/TaskManager_20250512.log` | Datos/logs/estado | 633389 | — | No |
| `Logs/TaskManager/TaskManager_20250513.log` | Datos/logs/estado | 503787 | — | No |
| `Logs/TaskManager/TaskManager_20250514.log` | Datos/logs/estado | 401882 | — | No |
| `Logs/TaskManager/TaskManager_20250515.log` | Datos/logs/estado | 428810 | — | No |
| `Logs/TaskManager/TaskManager_20250516.log` | Datos/logs/estado | 132009 | — | No |
| `Logs/TaskManager/TaskManager_20250517.log` | Datos/logs/estado | 40950 | — | No |
| `Logs/TaskManager/TaskManager_20250518.log` | Datos/logs/estado | 140037 | — | No |
| `Logs/TaskManager/TaskManager_20250519.log` | Datos/logs/estado | 152834 | — | No |
| `Logs/TaskManager/TaskManager_20250520.log` | Datos/logs/estado | 45780 | — | No |
| `Logs/TaskManager/TaskManager_20250521.log` | Datos/logs/estado | 29125 | — | No |
| `Logs/TaskManager/TaskManager_20250522.log` | Datos/logs/estado | 20598 | — | No |
| `Logs/TaskManager/TaskManager_20250523.log` | Datos/logs/estado | 41410 | — | No |
| `Logs/TaskManager/TaskManager_20250524.log` | Datos/logs/estado | 22260 | — | No |
| `Logs/TaskManager/TaskManager_20250525.log` | Datos/logs/estado | 93900 | — | No |
| `Logs/TaskManager/TaskManager_20250526.log` | Datos/logs/estado | 136496 | — | No |
| `Logs/TaskManager/TaskManager_20250527.log` | Datos/logs/estado | 70289 | — | No |
| `Logs/TaskManager/TaskManager_20250528.log` | Datos/logs/estado | 44044 | — | No |
| `Logs/TaskManager/TaskManager_20250529.log` | Datos/logs/estado | 15638 | — | No |
| `Logs/TaskManager/TaskManager_20250530.log` | Datos/logs/estado | 59154 | — | No |
| `Logs/TaskManager/TaskManager_20250531.log` | Datos/logs/estado | 23193 | — | No |
| `Logs/TaskManager/TaskManager_20250601.log` | Datos/logs/estado | 92507 | — | No |
| `Logs/TaskManager/TaskManager_20250602.log` | Datos/logs/estado | 283638 | — | No |
| `Logs/TaskManager/TaskManager_20250603.log` | Datos/logs/estado | 280518 | — | No |
| `Logs/TaskManager/TaskManager_20250604.log` | Datos/logs/estado | 149983 | — | No |
| `Logs/TaskManager/TaskManager_20250605.log` | Datos/logs/estado | 174809 | — | No |
| `Logs/TaskManager/TaskManager_20250606.log` | Datos/logs/estado | 190865 | — | No |
| `Logs/TaskManager/TaskManager_20250607.log` | Datos/logs/estado | 146941 | — | No |
| `Logs/TaskManager/TaskManager_20250608.log` | Datos/logs/estado | 93440 | — | No |
| `Logs/TaskManager/TaskManager_20250609.log` | Datos/logs/estado | 239137 | — | No |
| `Logs/TaskManager/TaskManager_20250610.log` | Datos/logs/estado | 446094 | — | No |
| `Logs/TaskManager/TaskManager_20250611.log` | Datos/logs/estado | 324546 | — | No |
| `Logs/TaskManager/TaskManager_20250612.log` | Datos/logs/estado | 241055 | — | No |
| `Logs/TaskManager/TaskManager_20250613.log` | Datos/logs/estado | 50653 | — | No |
| `Logs/TaskManager/TaskManager_20250614.log` | Datos/logs/estado | 9246 | — | No |
| `Logs/TaskManager/TaskManager_20250615.log` | Datos/logs/estado | 6868 | — | No |
| `Logs/TaskManager/TaskManager_20250616.log` | Datos/logs/estado | 61046 | — | No |
| `Logs/TaskManager/TaskManager_20250617.log` | Datos/logs/estado | 15868 | — | No |
| `Logs/TaskManager/TaskManager_20250618.log` | Datos/logs/estado | 21071 | — | No |
| `Logs/TaskManager/TaskManager_20250619.log` | Datos/logs/estado | 22017 | — | No |
| `Logs/TaskManager/TaskManager_20250620.log` | Datos/logs/estado | 28409 | — | No |
| `Logs/TaskManager/TaskManager_20250621.log` | Datos/logs/estado | 13733 | — | No |
| `Logs/TaskManager/TaskManager_20250622.log` | Datos/logs/estado | 27936 | — | No |
| `Logs/TaskManager/TaskManager_20250623.log` | Datos/logs/estado | 18003 | — | No |
| `Logs/TaskManager/TaskManager_20250624.log` | Datos/logs/estado | 29099 | — | No |
| `Logs/TaskManager/TaskManager_20250625.log` | Datos/logs/estado | 43775 | — | No |
| `Logs/TaskManager/TaskManager_20250626.log` | Datos/logs/estado | 53018 | — | No |
| `Logs/TaskManager/TaskManager_20250627.log` | Datos/logs/estado | 105061 | — | No |
| `Logs/TaskManager/TaskManager_20250628.log` | Datos/logs/estado | 73804 | — | No |
| `Logs/TaskManager/TaskManager_20250629.log` | Datos/logs/estado | 66735 | — | No |
| `Logs/TaskManager/TaskManager_20250630.log` | Datos/logs/estado | 36923 | — | No |
| `Logs/TaskManager/TaskManager_20250701.log` | Datos/logs/estado | 7341 | — | No |
| `Logs/TaskManager/TaskManager_20250702.log` | Datos/logs/estado | 34558 | — | No |
| `Logs/TaskManager/TaskManager_20250703.log` | Datos/logs/estado | 56559 | — | No |
| `Logs/TaskManager/TaskManager_20250704.log` | Datos/logs/estado | 56316 | — | No |
| `Logs/TaskManager/TaskManager_20250705.log` | Datos/logs/estado | 78343 | — | No |
| `Logs/TaskManager/TaskManager_20250706.log` | Datos/logs/estado | 55600 | — | No |
| `Logs/TaskManager/TaskManager_20250707.log` | Datos/logs/estado | 50167 | — | No |
| `Logs/TaskManager/TaskManager_20250708.log` | Datos/logs/estado | 28166 | — | No |
| `Logs/TaskManager/TaskManager_20250709.log` | Datos/logs/estado | 74776 | — | No |
| `Logs/TaskManager/TaskManager_20250710.log` | Datos/logs/estado | 61762 | — | No |
| `Logs/TaskManager/TaskManager_20250711.log` | Datos/logs/estado | 192605 | — | No |
| `Logs/TaskManager/TaskManager_20250712.log` | Datos/logs/estado | 7354 | — | No |
| `Logs/TaskManager/TaskManager_20250713.log` | Datos/logs/estado | 21544 | — | No |
| `Logs/TaskManager/TaskManager_20250714.log` | Datos/logs/estado | 34328 | — | No |
| `Logs/TaskManager/TaskManager_20250715.log` | Datos/logs/estado | 116106 | — | No |
| `Logs/TaskManager/TaskManager_20250716.log` | Datos/logs/estado | 214337 | — | No |
| `Logs/TaskManager/TaskManager_20250717.log` | Datos/logs/estado | 114291 | — | No |
| `Logs/TaskManager/TaskManager_20250718.log` | Datos/logs/estado | 17760 | — | No |
| `Logs/TaskManager/TaskManager_20250719.log` | Datos/logs/estado | 57991 | — | No |
| `Logs/TaskManager/TaskManager_20250720.log` | Datos/logs/estado | 47342 | — | No |
| `Logs/TaskManager/TaskManager_20250721.log` | Datos/logs/estado | 113076 | — | No |
| `Logs/TaskManager/TaskManager_20250722.log` | Datos/logs/estado | 45680 | — | No |
| `Logs/TaskManager/TaskManager_20250723.log` | Datos/logs/estado | 13260 | — | No |
| `Logs/TaskManager/TaskManager_20250724.log` | Datos/logs/estado | 6395 | — | No |
| `Logs/TaskManager/TaskManager_20250725.log` | Datos/logs/estado | 6868 | — | No |
| `Logs/TaskManager/TaskManager_20250726.log` | Datos/logs/estado | 56585 | — | No |
| `Logs/TaskManager/TaskManager_20250727.log` | Datos/logs/estado | 7341 | — | No |
| `Logs/TaskManager/TaskManager_20250728.log` | Datos/logs/estado | 50896 | — | No |
| `Logs/TaskManager/TaskManager_20250729.log` | Datos/logs/estado | 72871 | — | No |
| `Logs/TaskManager/TaskManager_20250731.log` | Datos/logs/estado | 18476 | — | No |
| `Logs/TaskManager/TaskManager_20250801.log` | Datos/logs/estado | 29112 | — | No |
| `Logs/TaskManager/TaskManager_20250802.log` | Datos/logs/estado | 13976 | — | No |
| `Logs/TaskManager/TaskManager_20250803.log` | Datos/logs/estado | 40950 | — | No |
| `Logs/TaskManager/TaskManager_20250804.log` | Datos/logs/estado | 82344 | — | No |
| `Logs/TaskManager/TaskManager_20250805.log` | Datos/logs/estado | 14206 | — | No |
| `Logs/TaskManager/TaskManager_20250806.log` | Datos/logs/estado | 22017 | — | No |
| `Logs/TaskManager/TaskManager_20250807.log` | Datos/logs/estado | 14922 | — | No |
| `Logs/TaskManager/TaskManager_20250808.log` | Datos/logs/estado | 21557 | — | No |
| `Logs/TaskManager/TaskManager_20250809.log` | Datos/logs/estado | 32666 | — | No |
| `Logs/TaskManager/TaskManager_20250810.log` | Datos/logs/estado | 31950 | — | No |
| `Logs/TaskManager/TaskManager_20250811.log` | Datos/logs/estado | 42612 | — | No |
| `Logs/TaskManager/TaskManager_20250812.log` | Datos/logs/estado | 26990 | — | No |
| `Logs/TaskManager/TaskManager_20250813.log` | Datos/logs/estado | 14922 | — | No |
| `Logs/TaskManager/TaskManager_20250814.log` | Datos/logs/estado | 31490 | — | No |
| `Logs/TaskManager/TaskManager_20250815.log` | Datos/logs/estado | 18233 | — | No |
| `Logs/TaskManager/TaskManager_20250816.log` | Datos/logs/estado | 15395 | — | No |
| `Logs/TaskManager/TaskManager_20250817.log` | Datos/logs/estado | 17287 | — | No |
| `Logs/TaskManager/TaskManager_20250818.log` | Datos/logs/estado | 372753 | — | No |
| `Logs/TaskManager/TaskManager_20250819.log` | Datos/logs/estado | 63181 | — | No |
| `Logs/TaskManager/TaskManager_20250820.log` | Datos/logs/estado | 58406 | — | No |
| `Logs/TaskManager/TaskManager_20250821.log` | Datos/logs/estado | 13733 | — | No |
| `Logs/TaskManager/TaskManager_20250822.log` | Datos/logs/estado | 58681 | — | No |
| `Logs/TaskManager/TaskManager_20250823.log` | Datos/logs/estado | 19179 | — | No |
| `Logs/TaskManager/TaskManager_20250824.log` | Datos/logs/estado | 20368 | — | No |
| `Logs/TaskManager/TaskManager_20250825.log` | Datos/logs/estado | 102683 | — | No |
| `Logs/TaskManager/TaskManager_20250826.log` | Datos/logs/estado | 94885 | — | No |
| `Logs/TaskManager/TaskManager_20250827.log` | Datos/logs/estado | 55127 | — | No |
| `Logs/TaskManager/TaskManager_20250828.log` | Datos/logs/estado | 34788 | — | No |
| `Logs/TaskManager/TaskManager_20250829.log` | Datos/logs/estado | 17044 | — | No |
| `Logs/TaskManager/TaskManager_20250830.log` | Datos/logs/estado | 14206 | — | No |
| `Logs/TaskManager/TaskManager_20250831.log` | Datos/logs/estado | 40004 | — | No |
| `Logs/TaskManager/TaskManager_20250901.log` | Datos/logs/estado | 75019 | — | No |
| `Logs/TaskManager/TaskManager_20250902.log` | Datos/logs/estado | 62005 | — | No |
| `Logs/TaskManager/TaskManager_20250903.log` | Datos/logs/estado | 33382 | — | No |
| `Logs/TaskManager/TaskManager_20250904.log` | Datos/logs/estado | 74303 | — | No |
| `Logs/TaskManager/TaskManager_20250905.log` | Datos/logs/estado | 28639 | — | No |
| `Logs/TaskManager/TaskManager_20250906.log` | Datos/logs/estado | 14449 | — | No |
| `Logs/TaskManager/TaskManager_20250907.log` | Datos/logs/estado | 28639 | — | No |
| `Logs/TaskManager/TaskManager_20250908.log` | Datos/logs/estado | 21544 | — | No |
| `Logs/TaskManager/TaskManager_20250909.log` | Datos/logs/estado | 7341 | — | No |
| `Logs/TaskManager/TaskManager_20250910.log` | Datos/logs/estado | 14679 | — | No |
| `Logs/TaskManager/TaskManager_20250911.log` | Datos/logs/estado | 20598 | — | No |
| `Logs/TaskManager/TaskManager_20250912.log` | Datos/logs/estado | 20598 | — | No |
| `Logs/TaskManager/TaskManager_20250913.log` | Datos/logs/estado | 29112 | — | No |
| `Logs/TaskManager/TaskManager_20250914.log` | Datos/logs/estado | 27450 | — | No |
| `Logs/TaskManager/TaskManager_20250915.log` | Datos/logs/estado | 187836 | — | No |
| `Logs/TaskManager/TaskManager_20250916.log` | Datos/logs/estado | 918032 | — | No |
| `Logs/TaskManager/TaskManager_20250917.log` | Datos/logs/estado | 105035 | — | No |
| `Logs/TaskManager/TaskManager_20250918.log` | Datos/logs/estado | 71248 | — | No |
| `Logs/TaskManager/TaskManager_20250919.log` | Datos/logs/estado | 77358 | — | No |
| `Logs/TaskManager/TaskManager_20250920.log` | Datos/logs/estado | 86128 | — | No |
| `Logs/TaskManager/TaskManager_20250921.log` | Datos/logs/estado | 117576 | — | No |
| `Logs/TaskManager/TaskManager_20250922.log` | Datos/logs/estado | 320263 | — | No |
| `Logs/TaskManager/TaskManager_20250923.log` | Datos/logs/estado | 367333 | — | No |
| `Logs/TaskManager/TaskManager_20250924.log` | Datos/logs/estado | 330209 | — | No |
| `Logs/TaskManager/TaskManager_20250925.log` | Datos/logs/estado | 236785 | — | No |
| `Logs/TaskManager/TaskManager_20250926.log` | Datos/logs/estado | 37166 | — | No |
| `Logs/TaskManager/TaskManager_20250928.log` | Datos/logs/estado | 37409 | — | No |
| `Logs/TaskManager/TaskManager_20250929.log` | Datos/logs/estado | 22733 | — | No |
| `Logs/TaskManager/TaskManager_20250930.log` | Datos/logs/estado | 6868 | — | No |
| `Logs/TaskManager/TaskManager_20251001.log` | Datos/logs/estado | 7827 | — | No |
| `Logs/TaskManager/TaskManager_20251002.log` | Datos/logs/estado | 6395 | — | No |
| `Logs/TaskManager/TaskManager_20251003.log` | Datos/logs/estado | 53964 | — | No |
| `Logs/TaskManager/TaskManager_20251004.log` | Datos/logs/estado | 18476 | — | No |
| `Logs/TaskManager/TaskManager_20251005.log` | Datos/logs/estado | 19409 | — | No |
| `Logs/TaskManager/TaskManager_20251006.log` | Datos/logs/estado | 55383 | — | No |
| `Logs/TaskManager/TaskManager_20251007.log` | Datos/logs/estado | 52775 | — | No |
| `Logs/TaskManager/TaskManager_20251008.log` | Datos/logs/estado | 15395 | — | No |
| `Logs/TaskManager/TaskManager_20251009.log` | Datos/logs/estado | 12314 | — | No |
| `Logs/TaskManager/TaskManager_20251010.log` | Datos/logs/estado | 33625 | — | No |
| `Logs/TaskManager/TaskManager_20251011.log` | Datos/logs/estado | 20368 | — | No |
| `Logs/TaskManager/TaskManager_20251012.log` | Datos/logs/estado | 139577 | — | No |
| `Logs/TaskManager/TaskManager_20251013.log` | Datos/logs/estado | 239150 | — | No |
| `Logs/TaskManager/TaskManager_20251014.log` | Datos/logs/estado | 76668 | — | No |
| `Logs/TaskManager/TaskManager_20251015.log` | Datos/logs/estado | 33382 | — | No |
| `Logs/TaskManager/TaskManager_20251016.log` | Datos/logs/estado | 48288 | — | No |
| `Logs/TaskManager/TaskManager_20251017.log` | Datos/logs/estado | 68141 | — | No |
| `Logs/TaskManager/TaskManager_20251018.log` | Datos/logs/estado | 35491 | — | No |
| `Logs/TaskManager/TaskManager_20251019.log` | Datos/logs/estado | 66019 | — | No |
| `Logs/TaskManager/TaskManager_20251020.log` | Datos/logs/estado | 194202 | — | No |
| `Logs/TaskManager/TaskManager_20251021.log` | Datos/logs/estado | 61046 | — | No |
| `Logs/TaskManager/TaskManager_20251022.log` | Datos/logs/estado | 45194 | — | No |
| `Logs/TaskManager/TaskManager_20251023.log` | Datos/logs/estado | 163470 | — | No |
| `Logs/TaskManager/TaskManager_20251024.log` | Datos/logs/estado | 97467 | — | No |
| `Logs/TaskManager/TaskManager_20251025.log` | Datos/logs/estado | 97493 | — | No |
| `Logs/TaskManager/TaskManager_20251026.log` | Datos/logs/estado | 39071 | — | No |
| `Logs/TaskManager/TaskManager_20251027.log` | Datos/logs/estado | 24855 | — | No |
| `Logs/TaskManager/TaskManager_20251028.log` | Datos/logs/estado | 21301 | — | No |
| `Logs/TaskManager/TaskManager_20251029.log` | Datos/logs/estado | 52085 | — | No |
| `Logs/TaskManager/TaskManager_20251030.log` | Datos/logs/estado | 43532 | — | No |
| `Logs/TaskManager/TaskManager_20251031.log` | Datos/logs/estado | 1665 | — | No |
| `Logs/TaskManager/TaskManager_20251101.log` | Datos/logs/estado | 69074 | — | No |
| `Logs/TaskManager/TaskManager_20251102.log` | Datos/logs/estado | 9719 | — | No |
| `Logs/TaskManager/TaskManager_20251103.log` | Datos/logs/estado | 233643 | — | No |
| `Logs/TaskManager/TaskManager_20251104.log` | Datos/logs/estado | 28882 | — | No |
| `Logs/TaskManager/TaskManager_20251105.log` | Datos/logs/estado | 15152 | — | No |
| `Logs/TaskManager/TaskManager_20251106.log` | Datos/logs/estado | 40707 | — | No |
| `Logs/TaskManager/TaskManager_20251107.log` | Datos/logs/estado | 42829 | — | No |
| `Logs/TaskManager/TaskManager_20251108.log` | Datos/logs/estado | 30301 | — | No |
| `Logs/TaskManager/TaskManager_20251109.log` | Datos/logs/estado | 154023 | — | No |
| `Logs/TaskManager/TaskManager_20251110.log` | Datos/logs/estado | 31950 | — | No |
| `Logs/TaskManager/TaskManager_20251111.log` | Datos/logs/estado | 28639 | — | No |
| `Logs/TaskManager/TaskManager_20251112.log` | Datos/logs/estado | 29099 | — | No |
| `Logs/TaskManager/TaskManager_20251113.log` | Datos/logs/estado | 20047 | — | No |
| `Logs/TaskManager/TaskManager_20251114.log` | Datos/logs/estado | 19179 | — | No |
| `Logs/TaskManager/TaskManager_20251115.log` | Datos/logs/estado | 7341 | — | No |
| `Logs/TaskManager/TaskManager_20251116.log` | Datos/logs/estado | 14449 | — | No |
| `Logs/TaskManager/TaskManager_20251117.log` | Datos/logs/estado | 20125 | — | No |
| `Logs/TaskManager/TaskManager_20251118.log` | Datos/logs/estado | 175818 | — | No |
| `Logs/TaskManager/TaskManager_20251119.log` | Datos/logs/estado | 65290 | — | No |
| `Logs/TaskManager/TaskManager_20251120.log` | Datos/logs/estado | 92520 | — | No |
| `Logs/TaskManager/TaskManager_20251121.log` | Datos/logs/estado | 70762 | — | No |
| `Logs/TaskManager/TaskManager_20251122.log` | Datos/logs/estado | 33842 | — | No |
| `Logs/TaskManager/TaskManager_20251123.log` | Datos/logs/estado | 28409 | — | No |
| `Logs/TaskManager/TaskManager_20251124.log` | Datos/logs/estado | 13260 | — | No |
| `Logs/TaskManager/TaskManager_20251125.log` | Datos/logs/estado | 15152 | — | No |
| `Logs/TaskManager/TaskManager_20251126.log` | Datos/logs/estado | 39288 | — | No |
| `Logs/TaskManager/TaskManager_20251127.log` | Datos/logs/estado | 34788 | — | No |
| `Logs/TaskManager/TaskManager_20251128.log` | Datos/logs/estado | 33855 | — | No |
| `Logs/TaskManager/TaskManager_20251129.log` | Datos/logs/estado | 42842 | — | No |
| `Logs/TaskManager/TaskManager_20251130.log` | Datos/logs/estado | 28882 | — | No |
| `Logs/TaskManager/TaskManager_20251201.log` | Datos/logs/estado | 40477 | — | No |
| `Logs/TaskManager/TaskManager_20251202.log` | Datos/logs/estado | 56329 | — | No |
| `Logs/TaskManager/TaskManager_20251203.log` | Datos/logs/estado | 19652 | — | No |
| `Logs/TaskManager/TaskManager_20251204.log` | Datos/logs/estado | 28639 | — | No |
| `Logs/TaskManager/TaskManager_20251205.log` | Datos/logs/estado | 9476 | — | No |
| `Logs/TaskManager/TaskManager_20251206.log` | Datos/logs/estado | 36450 | — | No |
| `Logs/TaskManager/TaskManager_20251207.log` | Datos/logs/estado | 38815 | — | No |
| `Logs/TaskManager/TaskManager_20251208.log` | Datos/logs/estado | 29368 | — | No |
| `Logs/TaskManager/TaskManager_20251209.log` | Datos/logs/estado | 42612 | — | No |
| `Logs/TaskManager/TaskManager_20251210.log` | Datos/logs/estado | 56342 | — | No |
| `Logs/TaskManager/TaskManager_20251211.log` | Datos/logs/estado | 20125 | — | No |
| `Logs/TaskManager/TaskManager_20251212.log` | Datos/logs/estado | 27220 | — | No |
| `Logs/TaskManager/TaskManager_20251213.log` | Datos/logs/estado | 7341 | — | No |
| `Logs/TaskManager/TaskManager_20251214.log` | Datos/logs/estado | 61762 | — | No |
| `Logs/TaskManager/TaskManager_20251215.log` | Datos/logs/estado | 59627 | — | No |
| `Logs/TaskManager/TaskManager_20251216.log` | Datos/logs/estado | 142260 | — | No |
| `Logs/TaskManager/TaskManager_20251217.log` | Datos/logs/estado | 38099 | — | No |
| `Logs/TaskManager/TaskManager_20251218.log` | Datos/logs/estado | 41896 | — | No |
| `Logs/TaskManager/TaskManager_20251219.log` | Datos/logs/estado | 28639 | — | No |
| `Logs/TaskManager/TaskManager_20251220.log` | Datos/logs/estado | 29815 | — | No |
| `Logs/TaskManager/TaskManager_20251221.log` | Datos/logs/estado | 62938 | — | No |
| `Logs/TaskManager/TaskManager_20251222.log` | Datos/logs/estado | 62452 | — | No |
| `Logs/TaskManager/TaskManager_20251223.log` | Datos/logs/estado | 132712 | — | No |
| `Logs/TaskManager/TaskManager_20251224.log` | Datos/logs/estado | 87534 | — | No |
| `Logs/TaskManager/TaskManager_20251225.log` | Datos/logs/estado | 72641 | — | No |
| `Logs/TaskManager/TaskManager_20251226.log` | Datos/logs/estado | 43302 | — | No |
| `Logs/TaskManager/TaskManager_20251227.log` | Datos/logs/estado | 39058 | — | No |
| `Logs/TaskManager/TaskManager_20251228.log` | Datos/logs/estado | 21314 | — | No |
| `Logs/TaskManager/TaskManager_20251229.log` | Datos/logs/estado | 21314 | — | No |
| `Logs/TaskManager/TaskManager_20251230.log` | Datos/logs/estado | 14679 | — | No |
| `Logs/TaskManager/TaskManager_20251231.log` | Datos/logs/estado | 14206 | — | No |
| `Logs/TaskManager/TaskManager_20260101.log` | Datos/logs/estado | 42369 | — | No |
| `Logs/TaskManager/TaskManager_20260102.log` | Datos/logs/estado | 12787 | — | No |
| `Logs/TaskManager/TaskManager_20260103.log` | Datos/logs/estado | 7341 | — | No |
| `Logs/TaskManager/TaskManager_20260104.log` | Datos/logs/estado | 7341 | — | No |
| `Logs/TaskManager/TaskManager_20260105.log` | Datos/logs/estado | 289032 | — | No |
| `Logs/TaskManager/TaskManager_20260106.log` | Datos/logs/estado | 456014 | — | No |
| `Logs/TaskManager/TaskManager_20260107.log` | Datos/logs/estado | 212662 | — | No |
| `Logs/TaskManager/TaskManager_20260108.log` | Datos/logs/estado | 157321 | — | No |
| `Logs/TaskManager/TaskManager_20260109.log` | Datos/logs/estado | 26990 | — | No |
| `Logs/TaskManager/TaskManager_20260110.log` | Datos/logs/estado | 87777 | — | No |
| `Logs/TaskManager/TaskManager_20260111.log` | Datos/logs/estado | 35977 | — | No |
| `Logs/TaskManager/TaskManager_20260112.log` | Datos/logs/estado | 43788 | — | No |
| `Logs/TaskManager/TaskManager_20260113.log` | Datos/logs/estado | 82344 | — | No |
| `Logs/TaskManager/TaskManager_20260114.log` | Datos/logs/estado | 53235 | — | No |
| `Logs/TaskManager/TaskManager_20260115.log` | Datos/logs/estado | 80222 | — | No |
| `Logs/TaskManager/TaskManager_20260116.log` | Datos/logs/estado | 134847 | — | No |
| `Logs/TaskManager/TaskManager_20260117.log` | Datos/logs/estado | 15625 | — | No |
| `Logs/TaskManager/TaskManager_20260118.log` | Datos/logs/estado | 21071 | — | No |
| `Logs/TaskManager/TaskManager_20260119.log` | Datos/logs/estado | 8057 | — | No |
| `Logs/TaskManager/TaskManager_20260120.log` | Datos/logs/estado | 25816 | — | No |
| `Logs/TaskManager/TaskManager_20260121.log` | Datos/logs/estado | 39531 | — | No |
| `Logs/TaskManager/TaskManager_20260122.log` | Datos/logs/estado | 35747 | — | No |
| `Logs/TaskManager/TaskManager_20260123.log` | Datos/logs/estado | 37422 | — | No |
| `Logs/TaskManager/TaskManager_20260124.log` | Datos/logs/estado | 28409 | — | No |
| `Logs/TaskManager/TaskManager_20260125.log` | Datos/logs/estado | 21544 | — | No |
| `Logs/TaskManager/TaskManager_20260126.log` | Datos/logs/estado | 23922 | — | No |
| `Logs/TaskManager/TaskManager_20260127.log` | Datos/logs/estado | 52289 | — | No |
| `Logs/TaskManager/TaskManager_20260128.log` | Datos/logs/estado | 288073 | — | No |
| `Logs/TaskManager/TaskManager_20260129.log` | Datos/logs/estado | 41410 | — | No |
| `Logs/TaskManager/TaskManager_20260130.log` | Datos/logs/estado | 31477 | — | No |
| `Logs/TaskManager/TaskManager_20260131.log` | Datos/logs/estado | 7341 | — | No |
| `Logs/TaskManager/TaskManager_20260202.log` | Datos/logs/estado | 13733 | — | No |
| `Logs/TaskManager/TaskManager_20260203.log` | Datos/logs/estado | 60100 | — | No |
| `Logs/TaskManager/TaskManager_20260204.log` | Datos/logs/estado | 14206 | — | No |
| `Logs/TaskManager/TaskManager_20260205.log` | Datos/logs/estado | 39761 | — | No |
| `Logs/TaskManager/TaskManager_20260206.log` | Datos/logs/estado | 21557 | — | No |
| `Logs/TaskManager/TaskManager_20260207.log` | Datos/logs/estado | 15395 | — | No |
| `Logs/TaskManager/TaskManager_20260208.log` | Datos/logs/estado | 22490 | — | No |
| `Logs/TaskManager/TaskManager_20260209.log` | Datos/logs/estado | 45207 | — | No |
| `Logs/TaskManager/TaskManager_20260210.log` | Datos/logs/estado | 10179 | — | No |
| `Logs/TaskManager/TaskManager_20260211.log` | Datos/logs/estado | 15395 | — | No |
| `Logs/TaskManager/TaskManager_20260212.log` | Datos/logs/estado | 30301 | — | No |
| `Logs/TaskManager/TaskManager_20260213.log` | Datos/logs/estado | 35031 | — | No |
| `Logs/TaskManager/TaskManager_20260214.log` | Datos/logs/estado | 719 | — | No |
| `Logs/TaskManager/TaskManager_20260215.log` | Datos/logs/estado | 62535 | — | No |
| `Logs/TaskManager/TaskManager_20260216.log` | Datos/logs/estado | 21787 | — | No |
| `Logs/TaskManager/TaskManager_20260217.log` | Datos/logs/estado | 44721 | — | No |
| `Logs/TaskManager/TaskManager_20260218.log` | Datos/logs/estado | 14679 | — | No |
| `Logs/TaskManager/TaskManager_20260219.log` | Datos/logs/estado | 45194 | — | No |
| `Logs/TaskManager/TaskManager_20260220.log` | Datos/logs/estado | 24395 | — | No |
| `Logs/TaskManager/TaskManager_20260221.log` | Datos/logs/estado | 113536 | — | No |
| `Logs/TaskManager/TaskManager_20260222.log` | Datos/logs/estado | 63897 | — | No |
| `Logs/TaskManager/TaskManager_20260223.log` | Datos/logs/estado | 52788 | — | No |
| `Logs/TaskManager/TaskManager_20260224.log` | Datos/logs/estado | 54654 | — | No |
| `Logs/TaskManager/TaskManager_20260225.log` | Datos/logs/estado | 51139 | — | No |
| `Logs/TaskManager/TaskManager_20260226.log` | Datos/logs/estado | 75492 | — | No |
| `Logs/TaskManager/TaskManager_20260227.log` | Datos/logs/estado | 79289 | — | No |
| `Logs/TaskManager/TaskManager_20260228.log` | Datos/logs/estado | 34788 | — | No |
| `Logs/TaskManager/TaskManager_20260301.log` | Datos/logs/estado | 55843 | — | No |
| `Logs/TaskManager/TaskManager_20260302.log` | Datos/logs/estado | 27463 | — | No |
| `Logs/TaskManager/TaskManager_20260303.log` | Datos/logs/estado | 36923 | — | No |
| `Logs/TaskManager/TaskManager_20260304.log` | Datos/logs/estado | 28409 | — | No |
| `Logs/TaskManager/TaskManager_20260305.log` | Datos/logs/estado | 53811 | — | No |
| `Logs/TaskManager/TaskManager_20260306.log` | Datos/logs/estado | 88250 | — | No |
| `Logs/TaskManager/TaskManager_20260307.log` | Datos/logs/estado | 62695 | — | No |
| `Logs/TaskManager/TaskManager_20260308.log` | Datos/logs/estado | 36936 | — | No |
| `Logs/TaskManager/TaskManager_20260309.log` | Datos/logs/estado | 460234 | — | No |
| `Logs/TaskManager/TaskManager_20260310.log` | Datos/logs/estado | 598144 | — | No |
| `Logs/TaskManager/TaskManager_20260311.log` | Datos/logs/estado | 190175 | — | No |
| `Logs/TaskManager/TaskManager_20260312.log` | Datos/logs/estado | 88736 | — | No |
| `Logs/TaskManager/TaskManager_20260313.log` | Datos/logs/estado | 58451 | — | No |
| `Logs/TaskManager/TaskManager_20260314.log` | Datos/logs/estado | 50180 | — | No |
| `Logs/TaskManager/TaskManager_20260315.log` | Datos/logs/estado | 14449 | — | No |
| `Logs/TaskManager/TaskManager_20260316.log` | Datos/logs/estado | 78113 | — | No |
| `Logs/TaskManager/TaskManager_20260317.log` | Datos/logs/estado | 331346 | — | No |
| `Logs/TaskManager/TaskManager_20260318.log` | Datos/logs/estado | 141009 | — | No |
| `Logs/TaskManager/TaskManager_20260319.log` | Datos/logs/estado | 49720 | — | No |
| `Logs/TaskManager/TaskManager_20260320.log` | Datos/logs/estado | 43801 | — | No |
| `Logs/TaskManager/TaskManager_20260321.log` | Datos/logs/estado | 22733 | — | No |
| `Logs/TaskManager/TaskManager_20260322.log` | Datos/logs/estado | 66505 | — | No |
| `Logs/TaskManager/TaskManager_20260323.log` | Datos/logs/estado | 68397 | — | No |
| `Logs/TaskManager/TaskManager_20260324.log` | Datos/logs/estado | 5997927 | — | No |
| `Logs/TaskManager/TaskManager_20260325.log` | Datos/logs/estado | 15265731 | — | No |
| `Logs/TaskManager/TaskManager_20260326.log` | Datos/logs/estado | 12796932 | — | No |
| `Logs/TaskManager/TaskManager_20260327.log` | Datos/logs/estado | 15527961 | — | No |
| `Logs/TaskManager/TaskManager_20260328.log` | Datos/logs/estado | 9708078 | — | No |
| `Logs/TaskManager/TaskManager_20260329.log` | Datos/logs/estado | 12566085 | — | No |
| `Logs/TaskManager/TaskManager_20260330.log` | Datos/logs/estado | 14532804 | — | No |
| `Logs/TaskManager/TaskManager_20260331.log` | Datos/logs/estado | 15185214 | — | No |
| `Logs/TaskManager/TaskManager_20260401.log` | Datos/logs/estado | 15322167 | — | No |
| `Logs/TaskManager/TaskManager_20260402.log` | Datos/logs/estado | 2071077 | — | No |
| `Logs/TaskManager/TaskManager_20260403.log` | Datos/logs/estado | 881073 | — | No |
| `Logs/TaskManager/TaskManager_20260404.log` | Datos/logs/estado | 503541 | — | No |
| `Logs/TaskManager/TaskManager_20260405.log` | Datos/logs/estado | 4825944 | — | No |
| `Logs/TaskManager/TaskManager_20260406.log` | Datos/logs/estado | 15219513 | — | No |
| `Logs/TaskManager/TaskManager_20260407.log` | Datos/logs/estado | 2813386 | — | No |
| `Logs/TaskManager/TaskManager_20260408.log` | Datos/logs/estado | 631011 | — | No |
| `Logs/TaskManager/TaskManager_20260409.log` | Datos/logs/estado | 631050 | — | No |
| `Logs/TaskManager/TaskManager_20260410.log` | Datos/logs/estado | 387199 | — | No |
| `Logs/TaskManager/TaskManager_20260411.log` | Datos/logs/estado | 646147 | — | No |
| `Logs/TaskManager/TaskManager_20260412.log` | Datos/logs/estado | 648985 | — | No |
| `Logs/TaskManager/TaskManager_20260413.log` | Datos/logs/estado | 647579 | — | No |
| `Logs/TaskManager/TaskManager_20260414.log` | Datos/logs/estado | 1574039 | — | No |
| `Logs/TaskManager/TaskManager_20260415.log` | Datos/logs/estado | 466970 | — | No |
| `Logs/TaskManager/TaskManager_20260416.log` | Datos/logs/estado | 544695 | — | No |
| `Logs/TaskManager/TaskManager_20260417.log` | Datos/logs/estado | 652591 | — | No |
| `Logs/TaskManager/TaskManager_20260418.log` | Datos/logs/estado | 642120 | — | No |
| `Logs/TaskManager/TaskManager_20260419.log` | Datos/logs/estado | 634708 | — | No |
| `Logs/TaskManager/TaskManager_20260420.log` | Datos/logs/estado | 549195 | — | No |
| `Logs/TaskManager/TaskManager_20260421.log` | Datos/logs/estado | 443871 | — | No |
| `Logs/TaskManager/TaskManager_20260422.log` | Datos/logs/estado | 534276 | — | No |
| `Logs/TaskManager/TaskManager_20260423.log` | Datos/logs/estado | 495286 | — | No |
| `Logs/TaskManager/TaskManager_20260424.log` | Datos/logs/estado | 532167 | — | No |
| `Logs/TaskManager/TaskManager_20260425.log` | Datos/logs/estado | 460284 | — | No |
| `Logs/TaskManager/TaskManager_20260426.log` | Datos/logs/estado | 139807 | — | No |
| `Logs/TaskManager/TaskManager_20260427.log` | Datos/logs/estado | 265408 | — | No |
| `Logs/TaskManager/TaskManager_20260428.log` | Datos/logs/estado | 197322 | — | No |
| `Logs/TaskManager/TaskManager_20260429.log` | Datos/logs/estado | 169658 | — | No |
| `Logs/TaskManager/TaskManager_20260430.log` | Datos/logs/estado | 84006 | — | No |
| `Logs/TaskManager/TaskManager_20260501.log` | Datos/logs/estado | 81654 | — | No |
| `Logs/TaskManager/TaskManager_20260502.log` | Datos/logs/estado | 255288 | — | No |
| `Logs/TaskManager/TaskManager_20260503.log` | Datos/logs/estado | 48045 | — | No |
| `Logs/TaskManager/TaskManager_20260504.log` | Datos/logs/estado | 243637 | — | No |
| `Logs/TaskManager/TaskManager_20260505.log` | Datos/logs/estado | 94399 | — | No |
| `Logs/TaskManager/TaskManager_20260506.log` | Datos/logs/estado | 243867 | — | No |
| `Logs/TaskManager/TaskManager_20260507.log` | Datos/logs/estado | 166334 | — | No |
| `Logs/TaskManager/TaskManager_20260508.log` | Datos/logs/estado | 269947 | — | No |
| `Logs/TaskManager/TaskManager_20260509.log` | Datos/logs/estado | 17530 | — | No |
| `Logs/TaskManager/TaskManager_20260510.log` | Datos/logs/estado | 160159 | — | No |
| `Logs/TaskManager/TaskManager_20260511.log` | Datos/logs/estado | 432607 | — | No |
| `Logs/TaskManager/TaskManager_20260512.log` | Datos/logs/estado | 338250 | — | No |
| `Logs/TaskManager/TaskManager_20260513.log` | Datos/logs/estado | 425308 | — | No |
| `Logs/TaskManager/TaskManager_20260514.log` | Datos/logs/estado | 388440 | — | No |
| `Logs/TaskManager/TaskManager_20260515.log` | Datos/logs/estado | 477160 | — | No |
| `Logs/TaskManager/TaskManager_20260516.log` | Datos/logs/estado | 534992 | — | No |
| `Logs/TaskManager/TaskManager_20260517.log` | Datos/logs/estado | 18476 | — | No |
| `Logs/TaskManager/TaskManager_20260518.log` | Datos/logs/estado | 211230 | — | No |
| `Logs/TaskManager/TaskManager_20260519.log` | Datos/logs/estado | 315585 | — | No |
| `Logs/TaskManager/TaskManager_20260520.log` | Datos/logs/estado | 306776 | — | No |
| `Logs/TaskManager/TaskManager_20260521.log` | Datos/logs/estado | 415010 | — | No |
| `Logs/TaskManager/TaskManager_20260522.log` | Datos/logs/estado | 345831 | — | No |
| `Logs/TaskManager/TaskManager_20260523.log` | Datos/logs/estado | 37166 | — | No |
| `Logs/TaskManager/TaskManager_20260524.log` | Datos/logs/estado | 19652 | — | No |
| `Logs/TaskManager/TaskManager_20260525.log` | Datos/logs/estado | 319113 | — | No |
| `Logs/TaskManager/TaskManager_20260526.log` | Datos/logs/estado | 302219 | — | No |
| `Logs/TaskManager/TaskManager_20260527.log` | Datos/logs/estado | 370657 | — | No |
| `Logs/TaskManager/TaskManager_20260528.log` | Datos/logs/estado | 429053 | — | No |
| `Logs/TaskManager/TaskManager_20260529.log` | Datos/logs/estado | 438513 | — | No |
| `Logs/TaskManager/TaskManager_20260530.log` | Datos/logs/estado | 182620 | — | No |
| `Logs/TaskManager/TaskManager_20260531.log` | Datos/logs/estado | 155481 | — | No |
| `Logs/TaskManager/TaskManager_20260601.log` | Datos/logs/estado | 358372 | — | No |
| `Logs/TaskManager/TaskManager_20260602.log` | Datos/logs/estado | 405685 | — | No |
| `Logs/TaskManager/TaskManager_20260603.log` | Datos/logs/estado | 506256 | — | No |
| `Logs/TaskManager/TaskManager_20260604.log` | Datos/logs/estado | 264219 | — | No |
| `Logs/TaskManager/TaskManager_20260605.log` | Datos/logs/estado | 211946 | — | No |
| `Logs/TaskManager/TaskManager_20260606.log` | Datos/logs/estado | 48275 | — | No |
| `Logs/TaskManager/TaskManager_20260607.log` | Datos/logs/estado | 8057 | — | No |
| `Logs/TaskManager/TaskManager_20260608.log` | Datos/logs/estado | 58937 | — | No |
| `Logs/TaskManager/TaskManager_20260609.log` | Datos/logs/estado | 200594 | — | No |
| `Logs/TaskManager/TaskManager_20260610.log` | Datos/logs/estado | 101021 | — | No |
| `Logs/TaskManager/TaskManager_20260611.log` | Datos/logs/estado | 154713 | — | No |
| `Logs/TaskManager/TaskManager_20260612.log` | Datos/logs/estado | 96790 | — | No |
| `Logs/TaskManager/TaskManager_20260613.log` | Datos/logs/estado | 46869 | — | No |
| `Logs/TaskManager/TaskManager_20260614.log` | Datos/logs/estado | 42369 | — | No |
| `Logs/TaskManager/TaskManager_20260615.log` | Datos/logs/estado | 257341 | — | No |
| `Logs/TaskManager/TaskManager_20260616.log` | Datos/logs/estado | 225407 | — | No |
| `Logs/TaskManager/TaskManager_20260617.log` | Datos/logs/estado | 274829 | — | No |
| `Logs/TaskManager/TaskManager_20260618.log` | Datos/logs/estado | 61762 | — | No |
| `Logs/TaskManager/TaskManager_20260619.log` | Datos/logs/estado | 167727 | — | No |
| `Logs/TaskManager/TaskManager_20260620.log` | Datos/logs/estado | 128685 | — | No |
| `Logs/TaskManager/TaskManager_20260621.log` | Datos/logs/estado | 134361 | — | No |
| `Logs/TaskManager/TaskManager_20260622.log` | Datos/logs/estado | 406605 | — | No |
| `Logs/TaskManager/TaskManager_20260623.log` | Datos/logs/estado | 452256 | — | No |
| `Logs/TaskManager/TaskManager_20260624.log` | Datos/logs/estado | 531201 | — | No |
| `Logs/TaskManager/TaskManager_20260625.log` | Datos/logs/estado | 590615 | — | No |
| `Logs/TaskManager/TaskManager_20260626.log` | Datos/logs/estado | 76655 | — | No |
| `Logs/TaskManager/TaskManager_20260627.log` | Datos/logs/estado | 49464 | — | No |
| `Logs/TaskManager/TaskManager_20260628.log` | Datos/logs/estado | 59154 | — | No |
| `Logs/TaskManager/TaskManager_20260629.log` | Datos/logs/estado | 54424 | — | No |
| `Logs/TaskManager/TaskManager_20260630.log` | Datos/logs/estado | 292369 | — | No |
| `Logs/TaskManager/TaskManager_20260701.log` | Datos/logs/estado | 74060 | — | No |
| `Logs/TaskManager/TaskManager_20260702.log` | Datos/logs/estado | 27693 | — | No |
| `Logs/TaskManager/TaskManager_20260707.log` | Datos/logs/estado | 108526 | — | No |
| `Logs/TaskManager/TaskManager_20260708.log` | Datos/logs/estado | 187715 | — | No |
| `Logs/TaskManager/TaskManager_20260709.log` | Datos/logs/estado | 245056 | — | No |
| `Logs/TaskManager/TaskManager_20260710.log` | Datos/logs/estado | 157998 | — | No |
| `Logs/TaskManager/TaskManager_20260713.log` | Datos/logs/estado | 35721 | — | No |
| `Logs/TaskManager/TaskManager_20260714.log` | Datos/logs/estado | 59870 | — | No |
| `Logs/TaskManager/TaskManager_20260716.log` | Datos/logs/estado | 71754 | — | No |
| `Logs/TaskManager/TaskManager_20260721.log` | Datos/logs/estado | 166269 | — | No |
| `Logs/TaskManager/TaskManager_20260725.log` | Datos/logs/estado | 57479 | — | No |
| `Logs/TaskManager/TaskManager_20260731.log` | Datos/logs/estado | 29355 | — | No |
| `Logs/TaskManager/TaskManager_20260811.log` | Datos/logs/estado | 78534 | — | No |
| `Logs/TaskManager/TaskManager_20260819.log` | Datos/logs/estado | 70966 | — | No |
| `Logs/TaskManager/TaskManager_20260820.log` | Datos/logs/estado | 159647 | — | No |
| `Logs/TaskManager/TaskManager_20260826.log` | Datos/logs/estado | 149957 | — | No |
| `Logs/TaskManager/TaskManager_20260827.log` | Datos/logs/estado | 56828 | — | No |
| `Logs/TaskManager/TaskManager_20260902.log` | Datos/logs/estado | 281313 | — | No |
| `Logs/TaskManager/TaskManager_20260904.log` | Datos/logs/estado | 199222 | — | No |
| `Logs/TaskManager/TaskManager_20260908.log` | Datos/logs/estado | 300863 | — | No |
| `Logs/TaskManager/TaskManager_20260909.log` | Datos/logs/estado | 257354 | — | No |
| `Logs/TaskManager/TaskManager_20260918.log` | Datos/logs/estado | 105495 | — | No |
| `Logs/TaskManager/TaskManager_20260921.log` | Datos/logs/estado | 291397 | — | No |
| `Logs/TaskManager/TaskManager_20260922.log` | Datos/logs/estado | 316464 | — | No |
| `Logs/TaskManager/TaskManager_20260928.log` | Datos/logs/estado | 184486 | — | No |
| `Logs/TaskManager/TaskManager_20260929.log` | Datos/logs/estado | 318262 | — | No |
| `Logs/TaskManager/TaskManager_20260930.log` | Datos/logs/estado | 223975 | — | No |
| `Logs/TaskManager/TaskManager_20261001.log` | Datos/logs/estado | 216919 | — | No |
| `Logs/TaskManager/TaskManager_20261002.log` | Datos/logs/estado | 187484 | — | No |
| `Logs/TaskManager/TaskManager_20261003.log` | Datos/logs/estado | 18936 | — | No |
| `Logs/TaskManager/TaskManager_20261004.log` | Datos/logs/estado | 22490 | — | No |
| `Logs/TaskManager/TaskManager_20261005.log` | Datos/logs/estado | 181400 | — | No |
| `Logs/TaskManager/TaskManager_20261006.log` | Datos/logs/estado | 56618 | — | No |
| `Logs/TaskManager/TaskManager_20261009.log` | Datos/logs/estado | 128358 | — | No |
| `Logs/TaskManager/TaskManager_20261013.log` | Datos/logs/estado | 25801 | — | No |
| `Logs/TaskManager/TaskManager_20261014.log` | Datos/logs/estado | 130373 | — | No |
| `Logs/TaskManager/TaskManager_20261015.log` | Datos/logs/estado | 86300 | — | No |
| `Logs/TaskManager/TaskManager_20261016.log` | Datos/logs/estado | 17517 | — | No |
| `Logs/TaskManager/TaskManager_20261020.log` | Datos/logs/estado | 8057 | — | No |
| `Logs/TaskManager/TaskManager_20261028.log` | Datos/logs/estado | 55587 | — | No |
| `Logs/TaskManager/TaskManager_20261030.log` | Datos/logs/estado | 317169 | — | No |
| `manifest.json` | Distribución activa/configuración/documentación | 332 | 15 | No |
| `packages.config` | Distribución activa/configuración/documentación | 3446 | 44 | No |
| `Reports/Files/Dummy.txt` | Distribución activa/configuración/documentación | 3 | 0 | No |
| `Reports/Persisted/Dummy.txt` | Distribución activa/configuración/documentación | 3 | 0 | No |
| `Scripts/barcode/JsBarcode.all.min.js` | Distribución activa/configuración/documentación | 60817 | 2 | No |
| `Scripts/bootstrap/bootstrap.js` | Distribución activa/configuración/documentación | 103288 | 3535 | No |
| `Scripts/Charts.js` | Distribución activa/configuración/documentación | 56589 | 1533 | No |
| `Scripts/Chess/EJEEjercicioEdit.js` | Distribución activa/configuración/documentación | 9971 | 301 | No |
| `Scripts/codemirror.min.js` | Distribución activa/configuración/documentación | 201973 | 65 | No |
| `Scripts/codeMirror/addon/comment/comment.js` | Distribución activa/configuración/documentación | 9203 | 209 | No |
| `Scripts/codeMirror/addon/comment/continuecomment.js` | Distribución activa/configuración/documentación | 3101 | 78 | No |
| `Scripts/codeMirror/addon/dialog/dialog.css` | Distribución activa/configuración/documentación | 539 | 32 | No |
| `Scripts/codeMirror/addon/dialog/dialog.js` | Distribución activa/configuración/documentación | 5336 | 161 | No |
| `Scripts/codeMirror/addon/display/autorefresh.js` | Distribución activa/configuración/documentación | 1591 | 47 | No |
| `Scripts/codeMirror/addon/display/fullscreen.css` | Distribución activa/configuración/documentación | 122 | 6 | No |
| `Scripts/codeMirror/addon/display/fullscreen.js` | Distribución activa/configuración/documentación | 1536 | 41 | No |
| `Scripts/codeMirror/addon/display/panel.js` | Distribución activa/configuración/documentación | 4482 | 127 | No |
| `Scripts/codeMirror/addon/display/placeholder.js` | Distribución activa/configuración/documentación | 2256 | 63 | No |
| `Scripts/codeMirror/addon/display/rulers.js` | Distribución activa/configuración/documentación | 1967 | 51 | No |
| `Scripts/codeMirror/addon/edit/closebrackets.js` | Distribución activa/configuración/documentación | 6818 | 187 | No |
| `Scripts/codeMirror/addon/edit/closetag.js` | Distribución activa/configuración/documentación | 8188 | 175 | No |
| `Scripts/codeMirror/addon/edit/continuelist.js` | Distribución activa/configuración/documentación | 3631 | 89 | No |
| `Scripts/codeMirror/addon/edit/matchbrackets.js` | Distribución activa/configuración/documentación | 6404 | 145 | No |
| `Scripts/codeMirror/addon/edit/matchtags.js` | Distribución activa/configuración/documentación | 2422 | 66 | No |
| `Scripts/codeMirror/addon/edit/trailingspace.js` | Distribución activa/configuración/documentación | 1031 | 27 | No |
| `Scripts/codeMirror/addon/fold/brace-fold.js` | Distribución activa/configuración/documentación | 4045 | 105 | No |
| `Scripts/codeMirror/addon/fold/comment-fold.js` | Distribución activa/configuración/documentación | 2221 | 59 | No |
| `Scripts/codeMirror/addon/fold/foldcode.js` | Distribución activa/configuración/documentación | 4967 | 152 | No |
| `Scripts/codeMirror/addon/fold/foldgutter.css` | Distribución activa/configuración/documentación | 455 | 20 | No |
| `Scripts/codeMirror/addon/fold/foldgutter.js` | Distribución activa/configuración/documentación | 4778 | 146 | No |
| `Scripts/codeMirror/addon/fold/indent-fold.js` | Distribución activa/configuración/documentación | 1722 | 48 | No |
| `Scripts/codeMirror/addon/fold/markdown-fold.js` | Distribución activa/configuración/documentación | 1655 | 49 | No |
| `Scripts/codeMirror/addon/fold/xml-fold.js` | Distribución activa/configuración/documentación | 6884 | 184 | No |
| `Scripts/codeMirror/addon/hint/anyword-hint.js` | Distribución activa/configuración/documentación | 1722 | 41 | No |
| `Scripts/codeMirror/addon/hint/css-hint.js` | Distribución activa/configuración/documentación | 2226 | 60 | No |
| `Scripts/codeMirror/addon/hint/html-hint.js` | Distribución activa/configuración/documentación | 11690 | 348 | No |
| `Scripts/codeMirror/addon/hint/javascript-hint.js` | Distribución activa/configuración/documentación | 6731 | 157 | No |
| `Scripts/codeMirror/addon/hint/show-hint.css` | Distribución activa/configuración/documentación | 659 | 36 | No |
| `Scripts/codeMirror/addon/hint/show-hint.js` | Distribución activa/configuración/documentación | 16425 | 434 | No |
| `Scripts/codeMirror/addon/hint/sql-hint.js` | Distribución activa/configuración/documentación | 9851 | 299 | No |
| `Scripts/codeMirror/addon/hint/xml-hint.js` | Distribución activa/configuración/documentación | 4846 | 110 | No |
| `Scripts/codeMirror/addon/lint/coffeescript-lint.js` | Distribución activa/configuración/documentación | 1513 | 47 | No |
| `Scripts/codeMirror/addon/lint/css-lint.js` | Distribución activa/configuración/documentación | 1350 | 40 | No |
| `Scripts/codeMirror/addon/lint/html-lint.js` | Distribución activa/configuración/documentación | 1914 | 53 | No |
| `Scripts/codeMirror/addon/lint/javascript-lint.js` | Distribución activa/configuración/documentación | 2159 | 63 | No |
| `Scripts/codeMirror/addon/lint/json-lint.js` | Distribución activa/configuración/documentación | 1373 | 40 | No |
| `Scripts/codeMirror/addon/lint/lint.css` | Distribución activa/configuración/documentación | 3072 | 73 | No |
| `Scripts/codeMirror/addon/lint/lint.js` | Distribución activa/configuración/documentación | 8862 | 252 | No |
| `Scripts/codeMirror/addon/lint/yaml-lint.js` | Distribución activa/configuración/documentación | 1293 | 41 | No |
| `Scripts/codeMirror/addon/merge/merge.css` | Distribución activa/configuración/documentación | 3542 | 119 | No |
| `Scripts/codeMirror/addon/merge/merge.js` | Distribución activa/configuración/documentación | 38651 | 1002 | No |
| `Scripts/codeMirror/addon/mode/loadmode.js` | Distribución activa/configuración/documentación | 2342 | 64 | No |
| `Scripts/codeMirror/addon/mode/multiplex_test.js` | Distribución activa/configuración/documentación | 867 | 33 | No |
| `Scripts/codeMirror/addon/mode/multiplex.js` | Distribución activa/configuración/documentación | 5040 | 131 | No |
| `Scripts/codeMirror/addon/mode/overlay.js` | Distribución activa/configuración/documentación | 3319 | 90 | No |
| `Scripts/codeMirror/addon/mode/simple.js` | Distribución activa/configuración/documentación | 8260 | 216 | No |
| `Scripts/codeMirror/addon/runmode/colorize.js` | Distribución activa/configuración/documentación | 1344 | 40 | No |
| `Scripts/codeMirror/addon/runmode/runmode-standalone.js` | Distribución activa/configuración/documentación | 5502 | 158 | No |
| `Scripts/codeMirror/addon/runmode/runmode.js` | Distribución activa/configuración/documentación | 2572 | 72 | No |
| `Scripts/codeMirror/addon/runmode/runmode.node.js` | Distribución activa/configuración/documentación | 7257 | 197 | No |
| `Scripts/codeMirror/addon/scroll/annotatescrollbar.js` | Distribución activa/configuración/documentación | 4566 | 122 | No |
| `Scripts/codeMirror/addon/scroll/scrollpastend.js` | Distribución activa/configuración/documentación | 1630 | 48 | No |
| `Scripts/codeMirror/addon/scroll/simplescrollbars.css` | Distribución activa/configuración/documentación | 1413 | 66 | No |
| `Scripts/codeMirror/addon/scroll/simplescrollbars.js` | Distribución activa/configuración/documentación | 5615 | 152 | No |
| `Scripts/codeMirror/addon/search/jump-to-line.js` | Distribución activa/configuración/documentación | 2067 | 50 | No |
| `Scripts/codeMirror/addon/search/match-highlighter.js` | Distribución activa/configuración/documentación | 6197 | 165 | No |
| `Scripts/codeMirror/addon/search/matchesonscrollbar.css` | Distribución activa/configuración/documentación | 196 | 8 | No |
| `Scripts/codeMirror/addon/search/matchesonscrollbar.js` | Distribución activa/configuración/documentación | 3906 | 97 | No |
| `Scripts/codeMirror/addon/search/search.js` | Distribución activa/configuración/documentación | 10935 | 258 | No |
| `Scripts/codeMirror/addon/search/searchcursor.js` | Distribución activa/configuración/documentación | 12261 | 293 | No |
| `Scripts/codeMirror/addon/selection/active-line.js` | Distribución activa/configuración/documentación | 2579 | 72 | No |
| `Scripts/codeMirror/addon/selection/mark-selection.js` | Distribución activa/configuración/documentación | 3966 | 119 | No |
| `Scripts/codeMirror/addon/selection/selection-pointer.js` | Distribución activa/configuración/documentación | 3391 | 98 | No |
| `Scripts/codeMirror/addon/tern/tern.css` | Distribución activa/configuración/documentación | 1959 | 87 | No |
| `Scripts/codeMirror/addon/tern/tern.js` | Distribución activa/configuración/documentación | 25746 | 718 | No |
| `Scripts/codeMirror/addon/tern/worker.js` | Distribución activa/configuración/documentación | 1253 | 44 | No |
| `Scripts/codeMirror/addon/wrap/hardwrap.js` | Distribución activa/configuración/documentación | 5697 | 145 | No |
| `Scripts/codeMirror/Common/Api._V_NC120513.js` | Distribución activa/configuración/documentación | 1644 | 52 | No |
| `Scripts/codeMirror/Common/Api.js` | Distribución activa/configuración/documentación | 1644 | 52 | No |
| `Scripts/codeMirror/Common/Auth._V_NC120513.js` | Distribución activa/configuración/documentación | 3088 | 89 | No |
| `Scripts/codeMirror/Common/Auth.js` | Distribución activa/configuración/documentación | 3088 | 89 | No |
| `Scripts/codeMirror/Common/ChessEngine.js` | Distribución activa/configuración/documentación | 8046 | 190 | No |
| `Scripts/codeMirror/Common/RTCService.js` | Distribución activa/configuración/documentación | 3157 | 93 | No |
| `Scripts/codeMirror/Common/Storage._V_NC120514.js` | Distribución activa/configuración/documentación | 479 | 17 | No |
| `Scripts/codeMirror/Common/Storage.js` | Distribución activa/configuración/documentación | 479 | 17 | No |
| `Scripts/codeMirror/lib/codemirror.css` | Distribución activa/configuración/documentación | 8888 | 346 | No |
| `Scripts/codeMirror/lib/codemirror.js` | Distribución activa/configuración/documentación | 382789 | 9672 | No |
| `Scripts/codeMirror/mode/javascript/index.html` | Distribución activa/configuración/documentación | 4308 | 114 | No |
| `Scripts/codeMirror/mode/javascript/javascript.js` | Distribución activa/configuración/documentación | 36796 | 899 | No |
| `Scripts/codeMirror/mode/javascript/json-ld.html` | Distribución activa/configuración/documentación | 2223 | 72 | No |
| `Scripts/codeMirror/mode/javascript/test.js` | Distribución activa/configuración/documentación | 19604 | 482 | No |
| `Scripts/codeMirror/mode/javascript/typescript.html` | Distribución activa/configuración/documentación | 1678 | 62 | No |
| `Scripts/codeMirror/mode/sql/index.html` | Distribución activa/configuración/documentación | 3262 | 89 | No |
| `Scripts/codeMirror/mode/sql/sql.js` | Distribución activa/configuración/documentación | 46927 | 519 | No |
| `Scripts/codeMirror/theme/darcula.css` | Distribución activa/configuración/documentación | 2140 | 46 | No |
| `Scripts/ColorPicker.js` | Distribución activa/configuración/documentación | 8345 | 180 | No |
| `Scripts/comp/sec._V_NC155323.js` | Distribución activa/configuración/documentación | 284 | 11 | No |
| `Scripts/comp/sec.js` | Distribución activa/configuración/documentación | 284 | 11 | No |
| `Scripts/CrossTable.js` | Distribución activa/configuración/documentación | 5873 | 185 | No |
| `Scripts/DataSeeker.js` | Distribución activa/configuración/documentación | 12450 | 332 | No |
| `Scripts/DateField.js` | Distribución activa/configuración/documentación | 4856 | 150 | No |
| `Scripts/design/design.js` | Distribución activa/configuración/documentación | 15799 | 412 | No |
| `Scripts/Dialogs/FormulaEditor.js` | Distribución activa/configuración/documentación | 16039 | 342 | No |
| `Scripts/Dialogs/SXPPath.js` | Distribución activa/configuración/documentación | 8240 | 190 | No |
| `Scripts/eCharts/echarts.js` | Distribución activa/configuración/documentación | 3361304 | 85683 | No |
| `Scripts/eCharts/echarts.js.map` | Distribución activa/configuración/documentación | 7188307 | — | No |
| `Scripts/eCharts/echarts.min.js` | Distribución activa/configuración/documentación | 1029203 | 45 | No |
| `Scripts/fullcalendar.js` | Distribución activa/configuración/documentación | 370329 | 12674 | No |
| `Scripts/Funciones._V_NC201457.js` | Distribución activa/configuración/documentación | 55139 | 1605 | No |
| `Scripts/Funciones.js` | Distribución activa/configuración/documentación | 55139 | 1605 | No |
| `Scripts/GroupColumns.js` | Distribución activa/configuración/documentación | 2819 | 82 | No |
| `Scripts/IconPicker.js` | Distribución activa/configuración/documentación | 9739 | 303 | No |
| `Scripts/jqte/jquery-te-1.4.0.css` | Distribución activa/configuración/documentación | 10089 | 457 | No |
| `Scripts/jqte/jquery-te-1.4.0.min.js` | Distribución activa/configuración/documentación | 19322 | 9 | No |
| `Scripts/jqte/jquery-te.png` | Distribución activa/configuración/documentación | 2603 | — | No |
| `Scripts/jquery-1.12.4.min.js` | Distribución activa/configuración/documentación | 97168 | 5 | No |
| `Scripts/jquery-1.4.1-vsdoc.js` | Distribución activa/configuración/documentación | 248068 | 8061 | No |
| `Scripts/jquery-1.4.1.js` | Distribución activa/configuración/documentación | 168792 | 6111 | No |
| `Scripts/jquery-1.4.1.min.js` | Distribución activa/configuración/documentación | 71922 | 167 | No |
| `Scripts/jquery-1.6.2.js` | Distribución activa/configuración/documentación | 91573 | 18 | No |
| `Scripts/jquery-1.6.4.js` | Distribución activa/configuración/documentación | 238159 | 9046 | No |
| `Scripts/jquery-1.6.4.min.js` | Distribución activa/configuración/documentación | 91669 | 4 | No |
| `Scripts/jquery-3.6.0.min.js` | Distribución activa/configuración/documentación | 89501 | 2 | No |
| `Scripts/jquery-migrate.js` | Distribución activa/configuración/documentación | 7200 | 2 | No |
| `Scripts/jquery-ui-1.12.1.min.js` | Distribución activa/configuración/documentación | 253680 | 13 | No |
| `Scripts/jquery-ui-timepicker-addon.js` | Distribución activa/configuración/documentación | 80766 | 2291 | No |
| `Scripts/jquery-ui.js` | Distribución activa/configuración/documentación | 253680 | 13 | No |
| `Scripts/jquery.are-you-sure.js` | Distribución activa/configuración/documentación | 5747 | 192 | No |
| `Scripts/jquery.caret-1.5.0.min.js` | Distribución activa/configuración/documentación | 4525 | 5 | No |
| `Scripts/jquery.js` | Distribución activa/configuración/documentación | 89503 | 2 | No |
| `Scripts/jquery.json.js` | Distribución activa/configuración/documentación | 2281 | 23 | No |
| `Scripts/jquery.limit-1.2.js` | Distribución activa/configuración/documentación | 593 | 1 | No |
| `Scripts/jquery.signalR-2.4.1.js` | Distribución activa/configuración/documentación | 138890 | 3152 | No |
| `Scripts/jquery.signalR-2.4.1.min._V_NC105731.js` | Distribución activa/configuración/documentación | 40630 | 9 | No |
| `Scripts/jquery.signalR-2.4.1.min.js` | Distribución activa/configuración/documentación | 40630 | 9 | No |
| `Scripts/jquery.svg.js` | Distribución activa/configuración/documentación | 19222 | 6 | No |
| `Scripts/jstree.js` | Distribución activa/configuración/documentación | 246120 | 6743 | No |
| `Scripts/moment.min._V_NC083417.js` | Distribución activa/configuración/documentación | 53324 | 1 | No |
| `Scripts/moment.min._V_NC140918.js` | Distribución activa/configuración/documentación | 53324 | 1 | No |
| `Scripts/moment.min._V_NC155458.js` | Distribución activa/configuración/documentación | 53324 | 1 | No |
| `Scripts/moment.min.js` | Distribución activa/configuración/documentación | 53324 | 1 | No |
| `Scripts/Pages/Browse.js` | Distribución activa/configuración/documentación | 22782 | 638 | No |
| `Scripts/Pages/BrowTree.js` | Distribución activa/configuración/documentación | 5360 | 128 | No |
| `Scripts/Pages/Calendar.js` | Distribución activa/configuración/documentación | 2628 | 78 | No |
| `Scripts/Pages/Edit.js` | Distribución activa/configuración/documentación | 47422 | 1331 | No |
| `Scripts/Pages/Main.js` | Distribución activa/configuración/documentación | 82112 | 2080 | No |
| `Scripts/Pages/TempEdit.js` | Distribución activa/configuración/documentación | 5412 | 133 | No |
| `Scripts/Pages/TopLevelPage.js` | Distribución activa/configuración/documentación | 19706 | 504 | No |
| `Scripts/plugins/jquery.fixedheadertable.js` | Distribución activa/configuración/documentación | 22624 | 706 | No |
| `Scripts/plugins/xt/fixed-header.js` | Distribución activa/configuración/documentación | 4033 | 129 | No |
| `Scripts/plugins/xt/Images.js` | Distribución activa/configuración/documentación | 6785 | 176 | No |
| `Scripts/plugins/xt/map/images/layers-2x.png` | Distribución activa/configuración/documentación | 1259 | — | No |
| `Scripts/plugins/xt/map/images/layers.png` | Distribución activa/configuración/documentación | 696 | — | No |
| `Scripts/plugins/xt/map/images/marker-icon-2x.png` | Distribución activa/configuración/documentación | 2464 | — | No |
| `Scripts/plugins/xt/map/images/marker-icon.png` | Distribución activa/configuración/documentación | 1466 | — | No |
| `Scripts/plugins/xt/map/images/marker-shadow.png` | Distribución activa/configuración/documentación | 618 | — | No |
| `Scripts/plugins/xt/map/leaflet-heat.js` | Distribución activa/configuración/documentación | 5168 | 11 | No |
| `Scripts/plugins/xt/map/leaflet.css` | Distribución activa/configuración/documentación | 14106 | 635 | No |
| `Scripts/plugins/xt/map/leaflet.js` | Distribución activa/configuración/documentación | 141129 | 5 | No |
| `Scripts/plugins/xt/map/leaflet.polylineDecorator.js` | Distribución activa/configuración/documentación | 15983 | 478 | No |
| `Scripts/plugins/xt/map/map.js` | Distribución activa/configuración/documentación | 39345 | 998 | No |
| `Scripts/plugins/xt/menu/menu.css` | Distribución activa/configuración/documentación | 3693 | 151 | No |
| `Scripts/plugins/xt/menu/menu.js` | Distribución activa/configuración/documentación | 4986 | 128 | No |
| `Scripts/plugins/xt/msg._V_NC155323.js` | Distribución activa/configuración/documentación | 2077 | 61 | No |
| `Scripts/plugins/xt/msg.js` | Distribución activa/configuración/documentación | 2077 | 61 | No |
| `Scripts/plugins/xt/multiselect/multiselect.js` | Distribución activa/configuración/documentación | 1320 | 47 | No |
| `Scripts/plugins/xt/multiselect/tagify.css` | Distribución activa/configuración/documentación | 12110 | 1 | No |
| `Scripts/plugins/xt/multiselect/tagify.js` | Distribución activa/configuración/documentación | 77211 | 29 | No |
| `Scripts/plugins/xt/multiselect/tagify.polyfills.min.js` | Distribución activa/configuración/documentación | 10325 | 29 | No |
| `Scripts/restapi.js` | Distribución activa/configuración/documentación | 1992 | 64 | No |
| `Scripts/select2.min.js` | Distribución activa/configuración/documentación | 68388 | 1 | No |
| `Scripts/sweetalert/sweetalert2.all.min._V_NC201457.js` | Distribución activa/configuración/documentación | 63588 | 2 | No |
| `Scripts/sweetalert/sweetalert2.all.min.js` | Distribución activa/configuración/documentación | 63588 | 2 | No |
| `Scripts/tether/tether.js` | Distribución activa/configuración/documentación | 57427 | 1792 | No |
| `Scripts/Time.js` | Distribución activa/configuración/documentación | 4153 | 156 | No |
| `Scripts/Utils._V_NC201349.js` | Distribución activa/configuración/documentación | 6491 | 158 | No |
| `Scripts/Utils.js` | Distribución activa/configuración/documentación | 6491 | 158 | No |
| `Scripts/xlsx.full.min.js` | Distribución activa/configuración/documentación | 944680 | 24 | No |
| `Service References/ReniecWS/configuration.svcinfo` | Distribución activa/configuración/documentación | 1467 | — | No |
| `Service References/ReniecWS/configuration91.svcinfo` | Distribución activa/configuración/documentación | 19792 | — | No |
| `Service References/ReniecWS/Evolver.Application.ReniecWS.BuscarPersonaResult.datasource` | Distribución activa/configuración/documentación | 661 | — | No |
| `Service References/ReniecWS/Reference.svcmap` | Distribución activa/configuración/documentación | 2534 | — | No |
| `Service References/ReniecWS/WCFSistemasService.disco` | Distribución activa/configuración/documentación | 409 | 4 | No |
| `Service References/ReniecWS/WCFSistemasService.wsdl` | Distribución activa/configuración/documentación | 6777 | 96 | No |
| `Service References/ValidatorService/Evolver.Application.ValidatorService.ValidateResponse.datasource` | Distribución activa/configuración/documentación | 671 | — | No |
| `Service References/ValidatorServiceSec/Evolver.Application.ValidatorServiceSec.ValidateResponse.datasource` | Distribución activa/configuración/documentación | 677 | — | No |
| `Service References/WSReniec/Evolver.Application.WSReniec.BuscarPersonaResult.datasource` | Distribución activa/configuración/documentación | 661 | — | No |
| `Service References/WSSunat/configuration.svcinfo` | Distribución activa/configuración/documentación | 1459 | — | No |
| `Service References/WSSunat/configuration91.svcinfo` | Distribución activa/configuración/documentación | 19784 | — | No |
| `Service References/WSSunat/Evolver.Application.WSSunat.BuscarEmpresaResult.datasource` | Distribución activa/configuración/documentación | 659 | — | No |
| `Service References/WSSunat/Reference.svcmap` | Distribución activa/configuración/documentación | 2498 | — | No |
| `Service References/WSSunat/WCFSistemasService.disco` | Distribución activa/configuración/documentación | 397 | 4 | No |
| `Service References/WSSunat/WCFSistemasService.wsdl` | Distribución activa/configuración/documentación | 5404 | 77 | No |
| `SqlServerTypes/x64/SqlServerSpatial110.dll` | Distribución activa/configuración/documentación | 768088 | — | No |
| `SqlServerTypes/x86/SqlServerSpatial110.dll` | Distribución activa/configuración/documentación | 521816 | — | No |
| `Styles/bootstrap/bootstrap-grid.css` | Distribución activa/configuración/documentación | 26848 | 1339 | No |
| `Styles/bootstrap/bootstrap-grid.css.map` | Distribución activa/configuración/documentación | 31527 | — | No |
| `Styles/bootstrap/bootstrap-grid.min.css` | Distribución activa/configuración/documentación | 18528 | 1 | No |
| `Styles/bootstrap/bootstrap-grid.min.css.map` | Distribución activa/configuración/documentación | 12300 | — | No |
| `Styles/bootstrap/bootstrap-reboot.css` | Distribución activa/configuración/documentación | 6374 | 459 | No |
| `Styles/bootstrap/bootstrap-reboot.css.map` | Distribución activa/configuración/documentación | 9322 | — | No |
| `Styles/bootstrap/bootstrap-reboot.min.css` | Distribución activa/configuración/documentación | 4707 | 1 | No |
| `Styles/bootstrap/bootstrap-reboot.min.css.map` | Distribución activa/configuración/documentación | 2668 | — | No |
| `Styles/bootstrap/bootstrap.css` | Distribución activa/configuración/documentación | 201057 | 9320 | No |
| `Styles/bootstrap/bootstrap.css.map` | Distribución activa/configuración/documentación | 235595 | — | No |
| `Styles/bootstrap/bootstrap.min.css` | Distribución activa/configuración/documentación | 151001 | 6 | No |
| `Styles/bootstrap/bootstrap.min.css.map` | Distribución activa/configuración/documentación | 68044 | — | No |
| `Styles/BrowseStyles.css` | Distribución activa/configuración/documentación | 6879 | 330 | No |
| `Styles/BrowTree.css` | Distribución activa/configuración/documentación | 3096 | 121 | No |
| `Styles/BrowTree.less` | Distribución activa/configuración/documentación | 4113 | 167 | No |
| `Styles/BrowTree.min.css` | Distribución activa/configuración/documentación | 2696 | 1 | No |
| `Styles/Calendar/fullcalendar.css` | Distribución activa/configuración/documentación | 29791 | 1260 | No |
| `Styles/CalendarStyles.css` | Distribución activa/configuración/documentación | 576 | 36 | No |
| `Styles/CalendarViewStyles.css` | Distribución activa/configuración/documentación | 7537 | 58 | No |
| `Styles/commonBase.css` | Distribución activa/configuración/documentación | 12039 | 473 | No |
| `Styles/commonBase.css.map` | Distribución activa/configuración/documentación | 179 | — | No |
| `Styles/commonBase.less` | Distribución activa/configuración/documentación | 9714 | 461 | No |
| `Styles/commonBase.min.css` | Distribución activa/configuración/documentación | 2362 | 1 | No |
| `Styles/components.css` | Distribución activa/configuración/documentación | 202 | 8 | No |
| `Styles/components.css.map` | Distribución activa/configuración/documentación | 130 | — | No |
| `Styles/components.less` | Distribución activa/configuración/documentación | 219 | 9 | No |
| `Styles/components.min.css` | Distribución activa/configuración/documentación | 81 | 1 | No |
| `Styles/css2/Environment.css` | Distribución activa/configuración/documentación | 2636 | 134 | No |
| `Styles/css2/TopLevel.css` | Distribución activa/configuración/documentación | 1678 | 94 | No |
| `Styles/design/design.css` | Distribución activa/configuración/documentación | 5770 | 234 | No |
| `Styles/design/design.css.map` | Distribución activa/configuración/documentación | 716 | — | No |
| `Styles/design/design.less` | Distribución activa/configuración/documentación | 6730 | 278 | No |
| `Styles/design/design.min.css` | Distribución activa/configuración/documentación | 1178 | 1 | No |
| `Styles/EditBase.css` | Distribución activa/configuración/documentación | 3345 | 120 | No |
| `Styles/EditBase.css.map` | Distribución activa/configuración/documentación | 1109 | — | No |
| `Styles/EditBase.less` | Distribución activa/configuración/documentación | 3705 | 148 | No |
| `Styles/EditBase.min.css` | Distribución activa/configuración/documentación | 2157 | 1 | No |
| `Styles/EditStyles old.css` | Distribución activa/configuración/documentación | 5896 | 301 | No |
| `Styles/EditStyles.css` | Distribución activa/configuración/documentación | 5828 | 275 | No |
| `Styles/EditStyles.css.map` | Distribución activa/configuración/documentación | 2654 | — | No |
| `Styles/EditStyles.less` | Distribución activa/configuración/documentación | 6595 | 313 | No |
| `Styles/EditStyles.min.css` | Distribución activa/configuración/documentación | 4821 | 1 | No |
| `Styles/engines/grid/grid.css` | Distribución activa/configuración/documentación | 14607 | 416 | No |
| `Styles/engines/grid/grid.css.map` | Distribución activa/configuración/documentación | 4726 | — | No |
| `Styles/engines/grid/grid.less` | Distribución activa/configuración/documentación | 3863 | 137 | No |
| `Styles/engines/grid/grid.min.css` | Distribución activa/configuración/documentación | 12429 | 1 | No |
| `Styles/engines/grid/gridold.css` | Distribución activa/configuración/documentación | 799 | 23 | No |
| `Styles/EnvSelRecentStyles.css` | Distribución activa/configuración/documentación | 3216 | 142 | No |
| `Styles/EnvSelStyles.css` | Distribución activa/configuración/documentación | 11283 | 539 | No |
| `Styles/fonts/font-awesome.css` | Distribución activa/configuración/documentación | 39751 | 2337 | No |
| `Styles/formsBase.css` | Distribución activa/configuración/documentación | 12364 | 537 | No |
| `Styles/formsBase.css.map` | Distribución activa/configuración/documentación | 2125 | — | No |
| `Styles/formsBase.less` | Distribución activa/configuración/documentación | 16030 | 689 | No |
| `Styles/formsBase.min.css` | Distribución activa/configuración/documentación | 9778 | 1 | No |
| `Styles/icons.css` | Distribución activa/configuración/documentación | 604 | 28 | No |
| `Styles/images/ui-bg_flat_0_aaaaaa_40x100.png` | Distribución activa/configuración/documentación | 251 | — | No |
| `Styles/images/ui-bg_flat_55_fbec88_40x100.png` | Distribución activa/configuración/documentación | 261 | — | No |
| `Styles/images/ui-bg_glass_75_d0e5f5_1x400.png` | Distribución activa/configuración/documentación | 375 | — | No |
| `Styles/images/ui-bg_glass_85_dfeffc_1x400.png` | Distribución activa/configuración/documentación | 380 | — | No |
| `Styles/images/ui-bg_glass_95_fef1ec_1x400.png` | Distribución activa/configuración/documentación | 371 | — | No |
| `Styles/images/ui-bg_gloss-wave_55_5c9ccc_500x100.png` | Distribución activa/configuración/documentación | 5863 | — | No |
| `Styles/images/ui-bg_inset-hard_100_f5f8f9_1x100.png` | Distribución activa/configuración/documentación | 372 | — | No |
| `Styles/images/ui-bg_inset-hard_100_fcfdfd_1x100.png` | Distribución activa/configuración/documentación | 331 | — | No |
| `Styles/images/ui-icons_217bc0_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | No |
| `Styles/images/ui-icons_2e83ff_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | No |
| `Styles/images/ui-icons_469bdd_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | No |
| `Styles/images/ui-icons_6da8d5_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | No |
| `Styles/images/ui-icons_cd0a0a_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | No |
| `Styles/images/ui-icons_d8e7f3_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | No |
| `Styles/images/ui-icons_f9bd01_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | No |
| `Styles/jquery-ui-timepicker-addon.css` | Distribución activa/configuración/documentación | 1974 | 30 | No |
| `Styles/jquery-ui.css` | Distribución activa/configuración/documentación | 36110 | 1203 | No |
| `Styles/Loader/EvolverLoader.css` | Distribución activa/configuración/documentación | 1449 | 74 | No |
| `Styles/Loader/EvolverLoader.less` | Distribución activa/configuración/documentación | 1599 | 82 | No |
| `Styles/Loader/EvolverLoader.min.css` | Distribución activa/configuración/documentación | 1122 | 1 | No |
| `Styles/LoginStyles old.css` | Distribución activa/configuración/documentación | 2387 | 120 | No |
| `Styles/LoginStyles.css` | Distribución activa/configuración/documentación | 2597 | 133 | No |
| `Styles/LoginStyles.css.map` | Distribución activa/configuración/documentación | 1235 | — | No |
| `Styles/LoginStyles.less` | Distribución activa/configuración/documentación | 2858 | 149 | No |
| `Styles/LoginStyles.min.css` | Distribución activa/configuración/documentación | 1886 | 1 | No |
| `Styles/MainStyles.css` | Distribución activa/configuración/documentación | 5053 | 271 | No |
| `Styles/pages/MainBase.css` | Distribución activa/configuración/documentación | 8422 | 388 | No |
| `Styles/pages/MainBase.less` | Distribución activa/configuración/documentación | 9486 | 468 | No |
| `Styles/pages/MainBase.min.css` | Distribución activa/configuración/documentación | 7116 | 1 | No |
| `Styles/PassChangeStyles.css` | Distribución activa/configuración/documentación | 8419 | 407 | No |
| `Styles/SharedBrowse.css` | Distribución activa/configuración/documentación | 3310 | 179 | No |
| `Styles/SharedBrowse.less` | Distribución activa/configuración/documentación | 274 | 19 | No |
| `Styles/SharedBrowse.min.css` | Distribución activa/configuración/documentación | 2543 | 1 | No |
| `Styles/Site.css` | Distribución activa/configuración/documentación | 4258 | 294 | No |
| `Styles/Styles.css` | Distribución activa/configuración/documentación | 16418 | 791 | No |
| `Styles/tether/tether.css` | Distribución activa/configuración/documentación | 285 | 8 | No |
| `Styles/themes/default/32px.png` | Distribución activa/configuración/documentación | 3121 | — | No |
| `Styles/themes/default/40px.png` | Distribución activa/configuración/documentación | 1880 | — | No |
| `Styles/themes/default/style.css` | Distribución activa/configuración/documentación | 29554 | 989 | No |
| `Styles/themes/default/style.min.css` | Distribución activa/configuración/documentación | 24311 | 1 | No |
| `Styles/themes/default/throbber.gif` | Distribución activa/configuración/documentación | 1720 | — | No |
| `Styles/Variables.css` | Distribución activa/configuración/documentación | 3 | 0 | No |
| `Styles/Variables.css.map` | Distribución activa/configuración/documentación | 3 | — | No |
| `Styles/Variables.less` | Distribución activa/configuración/documentación | 46 | 2 | No |
| `Styles/Variables.min.css` | Distribución activa/configuración/documentación | 3 | 0 | No |
| `Test/Charts.aspx` | Distribución activa/configuración/documentación | 2104 | 51 | No |
| `Test/FE.aspx` | Distribución activa/configuración/documentación | 4581 | 124 | No |
| `Test/Folder.aspx` | Distribución activa/configuración/documentación | 2049 | 52 | No |
| `Test/GenRDLC.aspx` | Distribución activa/configuración/documentación | 703 | 21 | No |
| `Test/Images/backg.jpg` | Distribución activa/configuración/documentación | 66995 | — | No |
| `Test/Images/fint.jpg` | Distribución activa/configuración/documentación | 19161 | — | No |
| `Test/Images/panel1.jpg` | Distribución activa/configuración/documentación | 9176 | — | No |
| `Test/Images/panel2.jpg` | Distribución activa/configuración/documentación | 28159 | — | No |
| `Test/JQTest.aspx` | Distribución activa/configuración/documentación | 9787 | 315 | No |
| `Test/LoginTest.aspx` | Distribución activa/configuración/documentación | 5115 | 156 | No |
| `Test/Mail.aspx` | Distribución activa/configuración/documentación | 2093 | 46 | No |
| `Test/MDLoader.aspx` | Distribución activa/configuración/documentación | 1560 | 33 | No |
| `Test/SandBox.aspx` | Distribución activa/configuración/documentación | 4392 | 55 | No |
| `Test/Signal.aspx` | Distribución activa/configuración/documentación | 1400 | 41 | No |
| `Test/SMS.aspx` | Distribución activa/configuración/documentación | 739 | 22 | No |
| `Test/SVG/Landscape1b.svg` | Distribución activa/configuración/documentación | 33262 | — | No |
| `Test/SVG/svg test.html` | Distribución activa/configuración/documentación | 6735 | 265 | No |
| `Test/SVG/SVGTest.aspx` | Distribución activa/configuración/documentación | 2435 | 77 | No |
| `Test/SXP/SXP/SXP.aspx` | Distribución activa/configuración/documentación | 2977 | 66 | No |
| `Test/SXP/SXP/SXP.css` | Distribución activa/configuración/documentación | 1049 | 54 | No |
| `Test/SXP/SXP/SXP.css.map` | Distribución activa/configuración/documentación | 572 | — | No |
| `Test/SXP/SXP/SXP.less` | Distribución activa/configuración/documentación | 1308 | 64 | No |
| `Test/SXP/SXP/SXP.min.css` | Distribución activa/configuración/documentación | 773 | 1 | No |
| `Test/Test.aspx` | Distribución activa/configuración/documentación | 6782 | 107 | No |
| `Test/Text.aspx` | Distribución activa/configuración/documentación | 1666 | 39 | No |
| `UserControls/DataSeeker.ascx` | Distribución activa/configuración/documentación | 624 | 6 | No |
| `UserControls/DateRange.ascx` | Distribución activa/configuración/documentación | 712 | 4 | No |
| `UserControls/FileBox.ascx` | Distribución activa/configuración/documentación | 682 | 9 | No |
| `UserControls/GridPager.ascx` | Distribución activa/configuración/documentación | 1564 | 28 | No |
| `UserControls/NumericRange.ascx` | Distribución activa/configuración/documentación | 380 | 3 | No |
| `UserControls/TabHeader.ascx` | Distribución activa/configuración/documentación | 202 | 2 | No |
| `Utilities/GenManual.aspx` | Distribución activa/configuración/documentación | 1056 | 43 | No |
| `Web.config` | Distribución activa/configuración/documentación | 12877 | 221 | No |
| `Web.cs.dev.Debug.config` | Distribución activa/configuración/documentación | 1285 | 30 | No |
| `Web.cs.dev.Release.config` | Distribución activa/configuración/documentación | 1346 | 31 | No |
| `Widgets/Generic/DynamicWidget.ascx` | Distribución activa/configuración/documentación | 229 | 2 | No |
| `Widgets/Generic/LiteralWidget.ascx` | Distribución activa/configuración/documentación | 199 | 2 | No |
| `Widgets/Portal/css/StickyFooter.css` | Distribución activa/configuración/documentación | 294 | 16 | No |
| `Widgets/Portal/FooterWidget.ascx` | Distribución activa/configuración/documentación | 311 | 6 | No |
| `Widgets/Portal/HeaderWidget.ascx` | Distribución activa/configuración/documentación | 172 | 4 | No |
| `Widgets/Portal/PortalWidget.ascx` | Distribución activa/configuración/documentación | 503 | 10 | No |
| `WS/CustomWS.asmx` | Distribución activa/configuración/documentación | 103 | 1 | No |
| `WS/MessageService.asmx` | Distribución activa/configuración/documentación | 115 | 1 | No |
| `XML/MenuView.xslt` | Distribución activa/configuración/documentación | 911 | 27 | No |
| `XMLModelProvider/.git/COMMIT_EDITMSG` | Metadatos Git | 47 | — | No |
| `XMLModelProvider/.git/config` | Metadatos Git | 521 | — | No |
| `XMLModelProvider/.git/description` | Metadatos Git | 73 | — | No |
| `XMLModelProvider/.git/FETCH_HEAD` | Metadatos Git | 146 | — | No |
| `XMLModelProvider/.git/HEAD` | Metadatos Git | 23 | — | No |
| `XMLModelProvider/.git/hooks/applypatch-msg.sample` | Metadatos Git | 478 | — | No |
| `XMLModelProvider/.git/hooks/commit-msg.sample` | Metadatos Git | 896 | — | No |
| `XMLModelProvider/.git/hooks/fsmonitor-watchman.sample` | Metadatos Git | 4726 | — | No |
| `XMLModelProvider/.git/hooks/post-update.sample` | Metadatos Git | 189 | — | No |
| `XMLModelProvider/.git/hooks/pre-applypatch.sample` | Metadatos Git | 424 | — | No |
| `XMLModelProvider/.git/hooks/pre-commit.sample` | Metadatos Git | 1643 | — | No |
| `XMLModelProvider/.git/hooks/pre-merge-commit.sample` | Metadatos Git | 416 | — | No |
| `XMLModelProvider/.git/hooks/pre-push.sample` | Metadatos Git | 1374 | — | No |
| `XMLModelProvider/.git/hooks/pre-rebase.sample` | Metadatos Git | 4898 | — | No |
| `XMLModelProvider/.git/hooks/pre-receive.sample` | Metadatos Git | 544 | — | No |
| `XMLModelProvider/.git/hooks/prepare-commit-msg.sample` | Metadatos Git | 1492 | — | No |
| `XMLModelProvider/.git/hooks/push-to-checkout.sample` | Metadatos Git | 2783 | — | No |
| `XMLModelProvider/.git/hooks/sendemail-validate.sample` | Metadatos Git | 2308 | — | No |
| `XMLModelProvider/.git/hooks/update.sample` | Metadatos Git | 3650 | — | No |
| `XMLModelProvider/.git/index` | Metadatos Git | 191621 | — | No |
| `XMLModelProvider/.git/info/exclude` | Metadatos Git | 251 | — | No |
| `XMLModelProvider/.git/logs/HEAD` | Metadatos Git | 8526 | — | No |
| `XMLModelProvider/.git/logs/refs/heads/master` | Metadatos Git | 3820 | — | No |
| `XMLModelProvider/.git/logs/refs/heads/wip/local-changes-20261001` | Metadatos Git | 3362 | — | No |
| `XMLModelProvider/.git/logs/refs/remotes/origin/HEAD` | Metadatos Git | 225 | — | No |
| `XMLModelProvider/.git/logs/refs/remotes/origin/master` | Metadatos Git | 3504 | — | No |
| `XMLModelProvider/.git/logs/refs/remotes/origin/wip/local-changes-20261001` | Metadatos Git | 240 | — | No |
| `XMLModelProvider/.git/logs/refs/stash` | Metadatos Git | 182 | — | No |
| `XMLModelProvider/.git/objects/00/1c4ef5de3ceed5992cc4814455d6dd39b56762` | Metadatos Git | 227 | — | No |
| `XMLModelProvider/.git/objects/00/59c216f6b26277981e92372fa9b37b47b62049` | Metadatos Git | 329 | — | No |
| `XMLModelProvider/.git/objects/00/c755c754e6c7cdb8ae108e4d29f6e4e3bc3e6b` | Metadatos Git | 13478 | — | No |
| `XMLModelProvider/.git/objects/00/cbf2bac225746cd23aa2c1895a353a565858e6` | Metadatos Git | 345 | — | No |
| `XMLModelProvider/.git/objects/00/e1ffc0c95e15aee22739720cbc9013e61affd2` | Metadatos Git | 10438 | — | No |
| `XMLModelProvider/.git/objects/01/6883bcd3d7c34189d3a16df900d4d68496040c` | Metadatos Git | 96805 | — | No |
| `XMLModelProvider/.git/objects/02/1195f7abdb5daa83887bb93f4d7450fb316df7` | Metadatos Git | 138 | — | No |
| `XMLModelProvider/.git/objects/02/3d21f06e334f904815b17956f3df00717eddd5` | Metadatos Git | 476 | — | No |
| `XMLModelProvider/.git/objects/02/d4733caee5272679b9f0c976371a29a226b82f` | Metadatos Git | 203 | — | No |
| `XMLModelProvider/.git/objects/03/6cc83f4ae03ddc031f637d925bef8ed603ee6d` | Metadatos Git | 194 | — | No |
| `XMLModelProvider/.git/objects/03/88fb8a84fbb3ac3712a0486209dc80405ba989` | Metadatos Git | 56 | — | No |
| `XMLModelProvider/.git/objects/03/e285f6a9076b7203fc4a3ef5eaf9a1932664a4` | Metadatos Git | 178 | — | No |
| `XMLModelProvider/.git/objects/04/055ec015a84fb86eadc7c61eae783e28386640` | Metadatos Git | 6378 | — | No |
| `XMLModelProvider/.git/objects/04/aaf7dc84b1390aa5b857ce2f52b86d9c9c6e9d` | Metadatos Git | 486 | — | No |
| `XMLModelProvider/.git/objects/05/a07a9499e49e6684c1390b72cd0de966b167c2` | Metadatos Git | 1296 | — | No |
| `XMLModelProvider/.git/objects/05/b39cedcafce0da6c67488f9216757460903c68` | Metadatos Git | 9753 | — | No |
| `XMLModelProvider/.git/objects/06/0b8db5d797b70bd3d33bd9b125e6ef95b9f799` | Metadatos Git | 5898 | — | No |
| `XMLModelProvider/.git/objects/06/1056da837c34f02d9bb8b37284b82ba5a5c148` | Metadatos Git | 162 | — | No |
| `XMLModelProvider/.git/objects/06/5f377729fc5d532cec76b60827edabec649c0e` | Metadatos Git | 197 | — | No |
| `XMLModelProvider/.git/objects/07/6e53b71c7101f7be7c8e1713b7db89a99e5175` | Metadatos Git | 539 | — | No |
| `XMLModelProvider/.git/objects/08/5326bf03a48db67b6e225ea6255ecb77f11a9a` | Metadatos Git | 2909 | — | No |
| `XMLModelProvider/.git/objects/09/0d3b32a7db15ccf196de1d4d24b12d912c089b` | Metadatos Git | 12998 | — | No |
| `XMLModelProvider/.git/objects/09/cf076d7e15dacab748fe1a686335e0dae8e3c7` | Metadatos Git | 10683 | — | No |
| `XMLModelProvider/.git/objects/09/e08c62925eb8f64e043e106c66b7b1a2482332` | Metadatos Git | 170 | — | No |
| `XMLModelProvider/.git/objects/0a/34c6e2371596f23f915c0d2c477333de74975c` | Metadatos Git | 476 | — | No |
| `XMLModelProvider/.git/objects/0b/01f4f52048b602a31e05127067b3747bdb1b49` | Metadatos Git | 1996 | — | No |
| `XMLModelProvider/.git/objects/0c/4816521c46ce1c2aa7b4c2e49aa2d7125a9803` | Metadatos Git | 365 | — | No |
| `XMLModelProvider/.git/objects/0d/96c9a7562c92ddeb512e909e166d75d3ff7e37` | Metadatos Git | 312 | — | No |
| `XMLModelProvider/.git/objects/0d/a327f9c9627d15191439bb8995fe710755a813` | Metadatos Git | 225 | — | No |
| `XMLModelProvider/.git/objects/0d/e1eead933a19905bcd4bbcbefdd48f49a9386a` | Metadatos Git | 4474 | — | No |
| `XMLModelProvider/.git/objects/0e/1cbccaa89f3afa7ba4535765b85ff75a2e8481` | Metadatos Git | 711 | — | No |
| `XMLModelProvider/.git/objects/0e/7de0f9d16ff2fd7d6cf255944e31150f50931b` | Metadatos Git | 1149 | — | No |
| `XMLModelProvider/.git/objects/0f/8cdd89cbaf859277a9318af5d7af4c86f9fb6c` | Metadatos Git | 334 | — | No |
| `XMLModelProvider/.git/objects/10/592a5f7a03df8643322fe738ec74958901286b` | Metadatos Git | 452 | — | No |
| `XMLModelProvider/.git/objects/10/dd4a5b18b02dfdbef9e7c441857381fab2782d` | Metadatos Git | 1149 | — | No |
| `XMLModelProvider/.git/objects/11/5566eaf6f3475656143b25bd26f33eeefc4efd` | Metadatos Git | 114 | — | No |
| `XMLModelProvider/.git/objects/11/8278499316fb183b226e82d4f2c1f4cd209bb4` | Metadatos Git | 7548 | — | No |
| `XMLModelProvider/.git/objects/11/c58384be60cde505ec171e95abb4ef0b93c3e6` | Metadatos Git | 3246 | — | No |
| `XMLModelProvider/.git/objects/12/67d4b3e6f8fc4bdd1f2edf88ef083828078185` | Metadatos Git | 55 | — | No |
| `XMLModelProvider/.git/objects/12/a370f11687e751189db55aaa2b707f975396cc` | Metadatos Git | 1797 | — | No |
| `XMLModelProvider/.git/objects/12/af5b948458f1fa9e7dbd1d5ec5bc6243f14bd7` | Metadatos Git | 146 | — | No |
| `XMLModelProvider/.git/objects/12/da14dc94fac3abbc87bf260520a46fd6fde09c` | Metadatos Git | 365 | — | No |
| `XMLModelProvider/.git/objects/13/79ae213e5323749eab8c6928ee08ba11b564a2` | Metadatos Git | 1785 | — | No |
| `XMLModelProvider/.git/objects/13/e52e5c3fd51f990105c37b1f4dcbb4d48a5cf6` | Metadatos Git | 49355 | — | No |
| `XMLModelProvider/.git/objects/14/717539fae591952e88f87cfb24207bafa12313` | Metadatos Git | 197 | — | No |
| `XMLModelProvider/.git/objects/15/2202acbe1c0a745a7f09bf13309f7e689b9c7e` | Metadatos Git | 196 | — | No |
| `XMLModelProvider/.git/objects/16/6a1049a6a8d7b6dfec2be3de8354e6e01ceb7a` | Metadatos Git | 49 | — | No |
| `XMLModelProvider/.git/objects/17/214301a1b8370b92923e0c904ebfc2baf2e52a` | Metadatos Git | 97633 | — | No |
| `XMLModelProvider/.git/objects/17/60dc0371fd4ea95925df0259700e5dccd1fa92` | Metadatos Git | 9531 | — | No |
| `XMLModelProvider/.git/objects/17/80db44d2cab99a3df729cef3d4553236fb5091` | Metadatos Git | 199 | — | No |
| `XMLModelProvider/.git/objects/17/a6edc6ad5f86c095ed3ab79573cbfec58540b5` | Metadatos Git | 479 | — | No |
| `XMLModelProvider/.git/objects/17/d31761e1da250e34645d0743e4cdc830b3bcc9` | Metadatos Git | 488 | — | No |
| `XMLModelProvider/.git/objects/18/aaf9f58a9c540fe4e134fd150a42ebcda5f8b4` | Metadatos Git | 166 | — | No |
| `XMLModelProvider/.git/objects/18/c6ae7ed0ea0e1d1dc71d4f16cbc5561ce46c37` | Metadatos Git | 190 | — | No |
| `XMLModelProvider/.git/objects/18/d743d68abd32bb4d7e5a5e9a390da53f3b3b11` | Metadatos Git | 811 | — | No |
| `XMLModelProvider/.git/objects/19/19c3c0dcfab6e7e8f665a2298d3f82f090f61e` | Metadatos Git | 539 | — | No |
| `XMLModelProvider/.git/objects/19/22d5ae0093cbd67c9d5c87d420cfdf48eee732` | Metadatos Git | 47 | — | No |
| `XMLModelProvider/.git/objects/19/246c6565ea41b8e2815eb54c1ff31d2c8de82e` | Metadatos Git | 197 | — | No |
| `XMLModelProvider/.git/objects/19/dd405665b941af549104a5446e334209da7ddb` | Metadatos Git | 49066 | — | No |
| `XMLModelProvider/.git/objects/1a/24502065bce191308566b8538e9edb5a7b30ce` | Metadatos Git | 442 | — | No |
| `XMLModelProvider/.git/objects/1b/03faa7be80bb56e7084dc9c8e655536ca9dd04` | Metadatos Git | 5574 | — | No |
| `XMLModelProvider/.git/objects/1b/4966ba152386502a59c761035ec4225e6120e5` | Metadatos Git | 1148 | — | No |
| `XMLModelProvider/.git/objects/1b/5d694f55914cbbb1bd02cd26a821dcdf9d7c05` | Metadatos Git | 238 | — | No |
| `XMLModelProvider/.git/objects/1b/8a64c19eb60a055825a1172a0f3e7166612e72` | Metadatos Git | 480 | — | No |
| `XMLModelProvider/.git/objects/1c/52c743101af0073b0469ad080c798104893899` | Metadatos Git | 5909 | — | No |
| `XMLModelProvider/.git/objects/1c/c69b2947c3929554e1d043eaa494bf30182914` | Metadatos Git | 20133 | — | No |
| `XMLModelProvider/.git/objects/1c/efa75022800ebcfd4e64b94824733a4545c857` | Metadatos Git | 1595 | — | No |
| `XMLModelProvider/.git/objects/1d/4e9dc594e4cd2058e0e90e6a8756302c2999d7` | Metadatos Git | 476 | — | No |
| `XMLModelProvider/.git/objects/1d/815458af77d604e11cc5784c5fe48bd7a10d75` | Metadatos Git | 237 | — | No |
| `XMLModelProvider/.git/objects/1d/a47cfe2824dde659b310ecffb3f1c915c80764` | Metadatos Git | 486 | — | No |
| `XMLModelProvider/.git/objects/1d/f1ab630a3f27a269fe47028dfffee76f602ca6` | Metadatos Git | 47 | — | No |
| `XMLModelProvider/.git/objects/1e/0aaf3297104b8c29de57443e0dba695804f682` | Metadatos Git | 15126 | — | No |
| `XMLModelProvider/.git/objects/1e/b3d86e1f113c731736e79d7f3d754bd9d8a5bf` | Metadatos Git | 48 | — | No |
| `XMLModelProvider/.git/objects/1f/1462681d18c0e6ad0699104a24d258f7ca90c8` | Metadatos Git | 442 | — | No |
| `XMLModelProvider/.git/objects/1f/5fe31c4d385b14929d91ef75a82479a2e3ce7b` | Metadatos Git | 142 | — | No |
| `XMLModelProvider/.git/objects/1f/da7cc1afbb66d2994495e6855076e5bb69f4b7` | Metadatos Git | 5121 | — | No |
| `XMLModelProvider/.git/objects/20/3fb413e0d9f0c5fd4a2827e33bab36216d4da4` | Metadatos Git | 55 | — | No |
| `XMLModelProvider/.git/objects/20/934f26394641dfaa7d171032735ac1dc95d4f4` | Metadatos Git | 365 | — | No |
| `XMLModelProvider/.git/objects/22/2e99391b7c3be74fba43e83927e96b82ef21f5` | Metadatos Git | 49167 | — | No |
| `XMLModelProvider/.git/objects/22/c977ae1fe71a4d2088ba47ad1301c034beb03e` | Metadatos Git | 1057 | — | No |
| `XMLModelProvider/.git/objects/22/da7ec2f2f808577aff1c9ef95d1eb169d1268d` | Metadatos Git | 238 | — | No |
| `XMLModelProvider/.git/objects/22/e1cc33d2b94641f82359bdc0a87507f58d1f10` | Metadatos Git | 47 | — | No |
| `XMLModelProvider/.git/objects/23/19547f4a31446a0668be6e1a0a5119a9183eb2` | Metadatos Git | 13098 | — | No |
| `XMLModelProvider/.git/objects/23/85b7e8fad681d2b8b2068d7a0abb0f760442c0` | Metadatos Git | 452 | — | No |
| `XMLModelProvider/.git/objects/23/eecfa14ce9ec5b67f2c31581c4e0b98071a4b9` | Metadatos Git | 1150 | — | No |
| `XMLModelProvider/.git/objects/24/00ab9073dbaf8eeeccc98407eef2fcb172ade3` | Metadatos Git | 147 | — | No |
| `XMLModelProvider/.git/objects/24/8d5673c86588a47be2440e2c106b3e2516becd` | Metadatos Git | 155 | — | No |
| `XMLModelProvider/.git/objects/25/649bd8b0b62aeed028f6db24b07c7658fcab84` | Metadatos Git | 328 | — | No |
| `XMLModelProvider/.git/objects/25/6aae084496f6a670933d9d825644ce8012bcb4` | Metadatos Git | 485 | — | No |
| `XMLModelProvider/.git/objects/25/6e22930a98335d43133eebcbb7247e0ec019f3` | Metadatos Git | 19475 | — | No |
| `XMLModelProvider/.git/objects/25/9aeb1cb0520dfdd6c85fcd7562b837ef4fd015` | Metadatos Git | 209 | — | No |
| `XMLModelProvider/.git/objects/25/aa8f115c3bea166ec1aabed57e190a0fba38b7` | Metadatos Git | 366 | — | No |
| `XMLModelProvider/.git/objects/25/f8b784b04ad9e5ae95b4ff5977394f04abccb8` | Metadatos Git | 145 | — | No |
| `XMLModelProvider/.git/objects/26/6d881f9267f75e0b4aae16b9c6e8c482239a93` | Metadatos Git | 71 | — | No |
| `XMLModelProvider/.git/objects/26/a4e105bc7b8b2490c74ba1dbbffed7168fca4e` | Metadatos Git | 10080 | — | No |
| `XMLModelProvider/.git/objects/26/ec82d29bcf6eb0b41de2fcc1af2ffb00fd2fd4` | Metadatos Git | 814 | — | No |
| `XMLModelProvider/.git/objects/27/065670ac96aae67f69c7e4ac378f1d8c740cd3` | Metadatos Git | 9145 | — | No |
| `XMLModelProvider/.git/objects/27/879add487252f489eb20f7bad041e541f7141b` | Metadatos Git | 10812 | — | No |
| `XMLModelProvider/.git/objects/27/b73ac58d53968125d570b91675a422bf0f2d78` | Metadatos Git | 50 | — | No |
| `XMLModelProvider/.git/objects/28/89bc43f05411e462600d7b47ce2fc7bced619c` | Metadatos Git | 1091 | — | No |
| `XMLModelProvider/.git/objects/28/ca943429bcde6dee72840f3ede44911d5f69f5` | Metadatos Git | 515 | — | No |
| `XMLModelProvider/.git/objects/28/ec17cdb9d074319c86ec2afc1ade1bc9b2c229` | Metadatos Git | 538 | — | No |
| `XMLModelProvider/.git/objects/28/f1797473c43a28d7d9bdb6dcc356625923d5b0` | Metadatos Git | 185 | — | No |
| `XMLModelProvider/.git/objects/29/0917cb85dc75700e1b6b5baa83c4e25bb560bb` | Metadatos Git | 539 | — | No |
| `XMLModelProvider/.git/objects/29/a195af56809bd7d7e250c2e8df64756559d67a` | Metadatos Git | 55 | — | No |
| `XMLModelProvider/.git/objects/2a/3945c971e4a3c74c22e155420b569d260c97f1` | Metadatos Git | 47 | — | No |
| `XMLModelProvider/.git/objects/2a/9ccaeb3d154c60321e7166cb53afb955db2c47` | Metadatos Git | 50446 | — | No |
| `XMLModelProvider/.git/objects/2c/02d29b7ef5347719db18d237558e3dab43d3e7` | Metadatos Git | 179 | — | No |
| `XMLModelProvider/.git/objects/2c/c5da412717d4b26a2eebca9bbd1861f44ce7be` | Metadatos Git | 1151 | — | No |
| `XMLModelProvider/.git/objects/2c/e061659e99be655b1e1dce4b69c953485a5dea` | Metadatos Git | 227 | — | No |
| `XMLModelProvider/.git/objects/2c/f8c9517841da3815ade28b40f386d7aecfbb0a` | Metadatos Git | 811 | — | No |
| `XMLModelProvider/.git/objects/2d/41e386d07990e32dfcde7339d445c4f13cfa74` | Metadatos Git | 84 | — | No |
| `XMLModelProvider/.git/objects/2d/64d172933d1e57450de89703741a6f17a8cf68` | Metadatos Git | 7478 | — | No |
| `XMLModelProvider/.git/objects/2d/824a9a1b1543ba4337f04cf4809065fe21d083` | Metadatos Git | 91343 | — | No |
| `XMLModelProvider/.git/objects/2d/83f57ffd882493e1d12eb1d42ec0bbb73dfed6` | Metadatos Git | 47 | — | No |
| `XMLModelProvider/.git/objects/2d/d1e81d8e26376939638434e64fc2843a63205d` | Metadatos Git | 916 | — | No |
| `XMLModelProvider/.git/objects/2e/7f6b351a1ebb0cfc79e6d3536dbf154386ccc5` | Metadatos Git | 812 | — | No |
| `XMLModelProvider/.git/objects/2e/ad338520f917d743731d997709ba0e93b67631` | Metadatos Git | 84 | — | No |
| `XMLModelProvider/.git/objects/2f/08ddb9ba06074b0784882486d36e559bd2702c` | Metadatos Git | 489 | — | No |
| `XMLModelProvider/.git/objects/2f/4b5d290bf167f70aa68a5a2356ac616a04da0f` | Metadatos Git | 329 | — | No |
| `XMLModelProvider/.git/objects/2f/b151de305379247d71f3f4d275487b4379ef42` | Metadatos Git | 11597 | — | No |
| `XMLModelProvider/.git/objects/30/556c53c8c0d9b32054191551d6141af6f7285b` | Metadatos Git | 91552 | — | No |
| `XMLModelProvider/.git/objects/30/9d62865d99d165fe61bd4e32af4a598da2c42b` | Metadatos Git | 47 | — | No |
| `XMLModelProvider/.git/objects/30/bdcaa49be413f57707f12da33a61dac2e3120b` | Metadatos Git | 51 | — | No |
| `XMLModelProvider/.git/objects/31/5cf09364eb0876319378292ef1cd8d58658635` | Metadatos Git | 5250 | — | No |
| `XMLModelProvider/.git/objects/31/b76327d63e84c8098cfc1376a6e7ba9b19638f` | Metadatos Git | 400 | — | No |
| `XMLModelProvider/.git/objects/32/4048000be26b40281f900240cd5d2f9413b2a7` | Metadatos Git | 484 | — | No |
| `XMLModelProvider/.git/objects/32/5a7dc0e2ce2c982d7c06c14fcce990bf241272` | Metadatos Git | 180 | — | No |
| `XMLModelProvider/.git/objects/32/6231b576c8b6061e0888b2b3b1bdbd4aa0c063` | Metadatos Git | 88840 | — | No |
| `XMLModelProvider/.git/objects/32/8750d332687d18c70ce9d66724fd23c32a450d` | Metadatos Git | 179 | — | No |
| `XMLModelProvider/.git/objects/32/b54950979cafead61f9b7e3933e7a3486b1be3` | Metadatos Git | 8657 | — | No |
| `XMLModelProvider/.git/objects/32/f4374fb56f48618949cf5cf1cd9534f79f3ae4` | Metadatos Git | 451 | — | No |
| `XMLModelProvider/.git/objects/34/151c30b04db4b7de1ecc79109eaf759d0e12c8` | Metadatos Git | 86599 | — | No |
| `XMLModelProvider/.git/objects/34/34e79aa8177f739481629bf695eb2b51c54395` | Metadatos Git | 452 | — | No |
| `XMLModelProvider/.git/objects/34/690a9d67e4c062b9ac01f1057dd98d4902980e` | Metadatos Git | 10361 | — | No |
| `XMLModelProvider/.git/objects/34/70de2df7240e0c55ee1da3ebd7cfbd1acd3a93` | Metadatos Git | 187 | — | No |
| `XMLModelProvider/.git/objects/34/d39d539f6388c2a7cb94a7c5546341f48f2850` | Metadatos Git | 488 | — | No |
| `XMLModelProvider/.git/objects/34/d69849df980904dea8f4ac45940395c9680896` | Metadatos Git | 6932 | — | No |
| `XMLModelProvider/.git/objects/34/e7954576b4cd05093baa9e2670ab37e38d9422` | Metadatos Git | 47 | — | No |
| `XMLModelProvider/.git/objects/35/172211795c46c64c958f74176b83e45db9ae9c` | Metadatos Git | 11508 | — | No |
| `XMLModelProvider/.git/objects/35/29eac565d349fa2f41d81942980601aa47c09a` | Metadatos Git | 334 | — | No |
| `XMLModelProvider/.git/objects/35/587554e20345b90679092656f6eb4a954e531b` | Metadatos Git | 1374 | — | No |
| `XMLModelProvider/.git/objects/35/6034fb3825f7d18411206e03f8ed4205ba75c8` | Metadatos Git | 539 | — | No |
| `XMLModelProvider/.git/objects/35/6780ba2c24c9c318982770b06ce0e20a533427` | Metadatos Git | 6377 | — | No |
| `XMLModelProvider/.git/objects/35/752ff7d24822db3af15f02417dfa6f71e7a5b6` | Metadatos Git | 623 | — | No |
| `XMLModelProvider/.git/objects/35/8f16b009af97c2d1a2a216d98223649a601eb9` | Metadatos Git | 366 | — | No |
| `XMLModelProvider/.git/objects/35/b934dac5c0a04b333b6ea3895ac9e5230de64e` | Metadatos Git | 881 | — | No |
| `XMLModelProvider/.git/objects/35/cbb96d916b30313c25e898003964a2a3e8e44f` | Metadatos Git | 170 | — | No |
| `XMLModelProvider/.git/objects/36/6ef43b6312052dfc344ff4d8fe8a443b46771d` | Metadatos Git | 1149 | — | No |
| `XMLModelProvider/.git/objects/37/a5c35456dcff244e0d0e67ddfb07c4fc228791` | Metadatos Git | 9287 | — | No |
| `XMLModelProvider/.git/objects/37/cdfb229ec0dc2efec043bf9ec4d650ac59a2ea` | Metadatos Git | 95609 | — | No |
| `XMLModelProvider/.git/objects/38/27de70b0ff3abab3934ecf7fd6dea47dffb0d9` | Metadatos Git | 480 | — | No |
| `XMLModelProvider/.git/objects/38/7555a7e8600a022964f19c5fbb5c118be568f0` | Metadatos Git | 452 | — | No |
| `XMLModelProvider/.git/objects/38/871cb90d8d3baf5689ed80841585e37ed49927` | Metadatos Git | 90823 | — | No |
| `XMLModelProvider/.git/objects/38/8bd86b38042c63971cd8cbdfbe2111331db384` | Metadatos Git | 1149 | — | No |
| `XMLModelProvider/.git/objects/38/eb76604dc76476aff47b23a1dd6b62e5ee3650` | Metadatos Git | 3004 | — | No |
| `XMLModelProvider/.git/objects/39/97f3c534bf820f182cf4bcdd0816c837d3ecff` | Metadatos Git | 21757 | — | No |
| `XMLModelProvider/.git/objects/39/b90de1898ec7368dfb3427e98810427df35251` | Metadatos Git | 485 | — | No |
| `XMLModelProvider/.git/objects/3a/5b3cd17fae3bb3a9db744dbb08c6174e2f0b7d` | Metadatos Git | 709 | — | No |
| `XMLModelProvider/.git/objects/3a/69c6d4a877b08af99fb151e6205b5373d1ebf3` | Metadatos Git | 480 | — | No |
| `XMLModelProvider/.git/objects/3a/729c23bdcf654482f174409f11efcc4c8755d8` | Metadatos Git | 6361 | — | No |
| `XMLModelProvider/.git/objects/3b/59d0809a8faafaad6d0af4021fbbd0e3b19ef8` | Metadatos Git | 37620 | — | No |
| `XMLModelProvider/.git/objects/3b/a6cac53c9e93f6129bf92a445bbe388d770a28` | Metadatos Git | 170 | — | No |
| `XMLModelProvider/.git/objects/3b/b99c216e53e25a6eae838c481ac6eeaf1ccef9` | Metadatos Git | 452 | — | No |
| `XMLModelProvider/.git/objects/3b/c21085c8314f7f9f50ca86d2139de0b42be3b3` | Metadatos Git | 91729 | — | No |
| `XMLModelProvider/.git/objects/3c/0c5c327864426aaf805644af21e061b6052cec` | Metadatos Git | 50 | — | No |
| `XMLModelProvider/.git/objects/3c/1f3307212924115085cd1fa5ed5612418d6260` | Metadatos Git | 4516 | — | No |
| `XMLModelProvider/.git/objects/3c/2c34f144bad196cb9443a45781ed365638db1a` | Metadatos Git | 812 | — | No |
| `XMLModelProvider/.git/objects/3c/2ce8124c63bb585b39c3ba41721672103e8cb6` | Metadatos Git | 10209 | — | No |
| `XMLModelProvider/.git/objects/3d/aedd51a01b09bd61d4b082567599c17068f56c` | Metadatos Git | 6468 | — | No |
| `XMLModelProvider/.git/objects/3e/3f50558ac70eaddfd69b31b061138a86a16f2c` | Metadatos Git | 12251 | — | No |
| `XMLModelProvider/.git/objects/3f/12d98f7c67c698080e138c89584fb28152e537` | Metadatos Git | 194 | — | No |
| `XMLModelProvider/.git/objects/3f/4336edf488467f33d9e368f83f6cac4332de00` | Metadatos Git | 196 | — | No |
| `XMLModelProvider/.git/objects/40/0693f63bbdaaba041cd67217af4af688dc1d8a` | Metadatos Git | 22344 | — | No |
| `XMLModelProvider/.git/objects/40/2e4760aadb3e98bfaa8420156be572802ed206` | Metadatos Git | 237 | — | No |
| `XMLModelProvider/.git/objects/40/66f6fe57ecc374f116180b4bb60171daf86550` | Metadatos Git | 812 | — | No |
| `XMLModelProvider/.git/objects/40/7907cdfd82a65cba6df007b29091850d0e46dc` | Metadatos Git | 442 | — | No |
| `XMLModelProvider/.git/objects/40/fa049a5c71324f1d69c5d354a8ef61f0a2a503` | Metadatos Git | 47 | — | No |
| `XMLModelProvider/.git/objects/41/028febc3641dc3bad61acd47d11351257bd179` | Metadatos Git | 10968 | — | No |
| `XMLModelProvider/.git/objects/41/08cda89ddbfe8935f253b923219d2ddc0a199a` | Metadatos Git | 83 | — | No |
| `XMLModelProvider/.git/objects/41/e1aa508ec49988b165c3ddc12b34574bb4d427` | Metadatos Git | 187 | — | No |
| `XMLModelProvider/.git/objects/42/2a63913d9ce816481e3cd36b16cf2323bdef3d` | Metadatos Git | 47 | — | No |
| `XMLModelProvider/.git/objects/42/4b4851546fe6004df3f181cbff21c4773c1066` | Metadatos Git | 476 | — | No |
| `XMLModelProvider/.git/objects/42/6c4ee68fd650b270482f27b7cbb036b850d5b4` | Metadatos Git | 329 | — | No |
| `XMLModelProvider/.git/objects/42/939c995afac06a20216e0a98b4d35c798a9a21` | Metadatos Git | 476 | — | No |
| `XMLModelProvider/.git/objects/42/9b7c599403b9c4df6ce4c5af40929e7fcddc89` | Metadatos Git | 149 | — | No |
| `XMLModelProvider/.git/objects/42/eec99d95dd0cb1be23636831f5ae8fb780b2ac` | Metadatos Git | 367 | — | No |
| `XMLModelProvider/.git/objects/43/26866dedb6cbb800851ed25e4948d7dece8b9c` | Metadatos Git | 2773 | — | No |
| `XMLModelProvider/.git/objects/43/721cb0bda8a8d23284508df5c630bc7a1d9958` | Metadatos Git | 23359 | — | No |
| `XMLModelProvider/.git/objects/44/08286224b457dc5a1074d5c5dff4372a2b03e8` | Metadatos Git | 196 | — | No |
| `XMLModelProvider/.git/objects/44/72116ced13e690d4b34e8cd9f2936677229c30` | Metadatos Git | 90037 | — | No |
| `XMLModelProvider/.git/objects/44/bb43fd2f91188648e3cdc84f8e3854bd8bca2f` | Metadatos Git | 177 | — | No |
| `XMLModelProvider/.git/objects/44/d16fb964061e902dfdc212a458ba59988bc7b2` | Metadatos Git | 179 | — | No |
| `XMLModelProvider/.git/objects/45/addf4025643070e7e3fe554caf8cdb844bc3ae` | Metadatos Git | 12936 | — | No |
| `XMLModelProvider/.git/objects/46/1f7353b00974a0acaaba3dcb3e9abd108f792f` | Metadatos Git | 47 | — | No |
| `XMLModelProvider/.git/objects/46/99f0f621538e1579b513fa7114939c5cf7921c` | Metadatos Git | 5953 | — | No |
| `XMLModelProvider/.git/objects/46/dac36fd0b8addf7c23e63533d096149469e011` | Metadatos Git | 55 | — | No |
| `XMLModelProvider/.git/objects/46/dde05ee9e0e73d02f5d9cb685e2bd3d30dd6df` | Metadatos Git | 485 | — | No |
| `XMLModelProvider/.git/objects/46/fdbcaa2f5de28f68fa366c90c9e58be032bc13` | Metadatos Git | 55 | — | No |
| `XMLModelProvider/.git/objects/47/12a5cab99ae76a1b3cd35582bc6bf21529a1bd` | Metadatos Git | 99327 | — | No |
| `XMLModelProvider/.git/objects/47/5db4ef0d1e30f6fecef2369eb32c656e5ca28e` | Metadatos Git | 329 | — | No |
| `XMLModelProvider/.git/objects/48/87e5b09a21e9512f63ddc827941c0d2bb1b788` | Metadatos Git | 55 | — | No |
| `XMLModelProvider/.git/objects/48/91a56c7ec07c9623a02ec41db0a7804baf1ed6` | Metadatos Git | 202 | — | No |
| `XMLModelProvider/.git/objects/49/0ac9bc8cac32645d40f4026036f6a59936ac83` | Metadatos Git | 13349 | — | No |
| `XMLModelProvider/.git/objects/49/65ad814a4a06d6416480bb49be364ebd79953b` | Metadatos Git | 7602 | — | No |
| `XMLModelProvider/.git/objects/4a/5e90604d44ceb0017b07a1711b6a1287d3142d` | Metadatos Git | 2387 | — | No |
| `XMLModelProvider/.git/objects/4a/bbf9227379e011ff2cb56d9e529d2ac21ec537` | Metadatos Git | 12851 | — | No |
| `XMLModelProvider/.git/objects/4a/eb1d39ba1c9a45ea7e9bc4bba8b27151a9ee4d` | Metadatos Git | 366 | — | No |
| `XMLModelProvider/.git/objects/4b/0e3eecab9bd4208bc46fd8ba95f97bbb8b4bf6` | Metadatos Git | 480 | — | No |
| `XMLModelProvider/.git/objects/4b/0ea8c143450aa615a1c866913ff3d3abd28156` | Metadatos Git | 8827 | — | No |
| `XMLModelProvider/.git/objects/4b/1d074f6fee832730c92d4973ba25d08200e479` | Metadatos Git | 7307 | — | No |
| `XMLModelProvider/.git/objects/4b/3bfa874ebdd61e18aad69c0c002cf40f19dd37` | Metadatos Git | 197 | — | No |
| `XMLModelProvider/.git/objects/4b/46fac0cc5f88fc05dacc95aedfd92687d9120b` | Metadatos Git | 485 | — | No |
| `XMLModelProvider/.git/objects/4b/a857be199ead3e0ee5ad9af1102c759dabfe4b` | Metadatos Git | 6774 | — | No |
| `XMLModelProvider/.git/objects/4b/aa750a3ecfa7b531a81193b3016713ce18aae0` | Metadatos Git | 11927 | — | No |
| `XMLModelProvider/.git/objects/4c/7fb9425876dc46ad848e95620d03a90a2a5ed0` | Metadatos Git | 223 | — | No |
| `XMLModelProvider/.git/objects/4c/dcd680905810b3d3714dfe58119be085db5847` | Metadatos Git | 6323 | — | No |
| `XMLModelProvider/.git/objects/4d/15ebb34f2a17c08125f4353ba27c8e5c236e78` | Metadatos Git | 452 | — | No |
| `XMLModelProvider/.git/objects/4d/fe21718a00af20613ccbe9ed0b9f2a68fc5224` | Metadatos Git | 238 | — | No |
| `XMLModelProvider/.git/objects/4e/111611769f68606ff2f29b1737924d06c9f2ae` | Metadatos Git | 142 | — | No |
| `XMLModelProvider/.git/objects/4e/33c2b851b0466633dc26d6e534dc839ee85506` | Metadatos Git | 237 | — | No |
| `XMLModelProvider/.git/objects/4e/9685ffbc7bbb9b15ce887b4f553d102a963bec` | Metadatos Git | 55 | — | No |
| `XMLModelProvider/.git/objects/4e/9aeb5c38a39f95e99526ee0b528b9701cc3006` | Metadatos Git | 71 | — | No |
| `XMLModelProvider/.git/objects/4f/415d5f8839599df69356742f0b8a82ebd51bc3` | Metadatos Git | 814 | — | No |
| `XMLModelProvider/.git/objects/4f/6b9a9a4ace0cac826898840db0c1f1ec25a8f8` | Metadatos Git | 478 | — | No |
| `XMLModelProvider/.git/objects/4f/7b8532fa70c9e0f64ab0914cd55447729beb58` | Metadatos Git | 13439 | — | No |
| `XMLModelProvider/.git/objects/4f/89bf0e3548d8f65d8ae1a2778a237fd0e3b092` | Metadatos Git | 5886 | — | No |
| `XMLModelProvider/.git/objects/4f/f05353a7b6ae246bf5815977c59761851b32ca` | Metadatos Git | 89213 | — | No |
| `XMLModelProvider/.git/objects/50/0486791dffc6a9184b7f2c219bd7c5ffc9e3f9` | Metadatos Git | 8277 | — | No |
| `XMLModelProvider/.git/objects/50/17271cf16e0566f69fffcfcb37d732eacba265` | Metadatos Git | 3963 | — | No |
| `XMLModelProvider/.git/objects/50/d8bab95b678fe41c5de2ea2875180ae66bfe7d` | Metadatos Git | 1149 | — | No |
| `XMLModelProvider/.git/objects/51/8629bc8085f97fa720cbb8b5dd9da768b44947` | Metadatos Git | 2635 | — | No |
| `XMLModelProvider/.git/objects/51/a467b4c00832be78b5f848594cf25e15d722bc` | Metadatos Git | 50 | — | No |
| `XMLModelProvider/.git/objects/51/b725e0431f6ee51b6e9b22351bd9a97c27c1a5` | Metadatos Git | 1149 | — | No |
| `XMLModelProvider/.git/objects/51/bdc17f163cf761eaba5520058cf0f1403a1d43` | Metadatos Git | 811 | — | No |
| `XMLModelProvider/.git/objects/52/0e988c4df4b0ac10a85e73afc264ce31f21ece` | Metadatos Git | 5705 | — | No |
| `XMLModelProvider/.git/objects/52/1cdf1bf83f3599fcc23e91c99ed0bc71dd8e57` | Metadatos Git | 9759 | — | No |
| `XMLModelProvider/.git/objects/52/c1919fbd00da2a07369fca453f82e4b87f7daf` | Metadatos Git | 47 | — | No |
| `XMLModelProvider/.git/objects/53/0b63cb89f66962f57fa584abc2ce8f2339b6f0` | Metadatos Git | 187 | — | No |
| `XMLModelProvider/.git/objects/53/3ae8ea72b1368be24eb9d85e7acf819546075f` | Metadatos Git | 147 | — | No |
| `XMLModelProvider/.git/objects/53/842f6ba491a274e26a67772406e40a1136e2c8` | Metadatos Git | 210 | — | No |
| `XMLModelProvider/.git/objects/53/f0151a4efbe2bc96340aa03cea115c8cef62e6` | Metadatos Git | 239 | — | No |
| `XMLModelProvider/.git/objects/53/f2384b614ce62cc9ba04c846097e96ad6f7491` | Metadatos Git | 84 | — | No |
| `XMLModelProvider/.git/objects/54/796ef49d9e0160db1a7adb59ba1acd090c6a5a` | Metadatos Git | 2516 | — | No |
| `XMLModelProvider/.git/objects/55/048d073e3d920112d1e56c68b819ff2f4519eb` | Metadatos Git | 237 | — | No |
| `XMLModelProvider/.git/objects/55/6a50fe34f68fdec00b891d9d5e9f22d4c773c4` | Metadatos Git | 10051 | — | No |
| `XMLModelProvider/.git/objects/55/96d76a013b4e7787a5179470c38e8b248eedbc` | Metadatos Git | 812 | — | No |
| `XMLModelProvider/.git/objects/56/2fc6c9bae680adb2eb7a8e309b363a9fe3efc8` | Metadatos Git | 11742 | — | No |
| `XMLModelProvider/.git/objects/57/42a2ec8498700ee664c92be9ecf794a6789b6f` | Metadatos Git | 21131 | — | No |
| `XMLModelProvider/.git/objects/57/4954327911cf22cec64677f6a59f0b504d2e21` | Metadatos Git | 49783 | — | No |
| `XMLModelProvider/.git/objects/57/bf841a23c482acc8972d582401cfdee7c3d342` | Metadatos Git | 475 | — | No |
| `XMLModelProvider/.git/objects/57/c1b4b6852d62b636ce0472bb49e8fa5753cf2a` | Metadatos Git | 452 | — | No |
| `XMLModelProvider/.git/objects/57/dd2bac7c27a5228e0f8dd4ee20734bdf479341` | Metadatos Git | 5758 | — | No |
| `XMLModelProvider/.git/objects/58/4451be0c1bee4228cdab11a1784030a8634e71` | Metadatos Git | 1151 | — | No |
| `XMLModelProvider/.git/objects/58/7e451940b6198901b453ff7d6636145ab4321d` | Metadatos Git | 237 | — | No |
| `XMLModelProvider/.git/objects/58/f9e360b3a0acd6eecff08b2bfcf489a9c8d4e8` | Metadatos Git | 83 | — | No |
| `XMLModelProvider/.git/objects/59/632b0d8f9013af0b41c7f246a62b4cab34be1c` | Metadatos Git | 187 | — | No |
| `XMLModelProvider/.git/objects/59/d8df2d838d9757023a1a5316927762bbf3a2e0` | Metadatos Git | 9689 | — | No |
| `XMLModelProvider/.git/objects/5a/4831260fda8f34925fa9e1788d15c74284865f` | Metadatos Git | 8318 | — | No |
| `XMLModelProvider/.git/objects/5a/639f31f5bd86501e7983e3bfbfdd1904e72523` | Metadatos Git | 487 | — | No |
| `XMLModelProvider/.git/objects/5b/69328a710d45e784513f85f1947c760d9024d5` | Metadatos Git | 1533 | — | No |
| `XMLModelProvider/.git/objects/5b/d79d6a8c01e4f3bccb47d879a8b66fc9bb279e` | Metadatos Git | 452 | — | No |
| `XMLModelProvider/.git/objects/5c/485141bfdb61c975c9cc7f2e28bdd6138e2187` | Metadatos Git | 170 | — | No |
| `XMLModelProvider/.git/objects/5c/e9ba0b952e9fea68bbfee2b271edc6502f74b5` | Metadatos Git | 197 | — | No |
| `XMLModelProvider/.git/objects/5d/259407c353c2682037569ac367219bc17b82d4` | Metadatos Git | 1843 | — | No |
| `XMLModelProvider/.git/objects/5d/8b5be9475745651a6694531e6a3f49e50bdd74` | Metadatos Git | 196 | — | No |
| `XMLModelProvider/.git/objects/5d/a4c07f324f428bfff2479eab65ec3319cb961d` | Metadatos Git | 206 | — | No |
| `XMLModelProvider/.git/objects/5d/e8cec8f0a0ba47a46d9631d0e1738dfc2cf3fe` | Metadatos Git | 803 | — | No |
| `XMLModelProvider/.git/objects/5e/222e1fef0379d35ba35975c7f409448a9bc2b5` | Metadatos Git | 180 | — | No |
| `XMLModelProvider/.git/objects/5e/4925907be4dabc362f5e5224e9235e72a75219` | Metadatos Git | 528 | — | No |
| `XMLModelProvider/.git/objects/5f/3697d16e5f1bd7e60cab8d697939ee154ec0ee` | Metadatos Git | 85 | — | No |
| `XMLModelProvider/.git/objects/5f/48057b1419258518a5184bd8f1e8713455a8da` | Metadatos Git | 237 | — | No |
| `XMLModelProvider/.git/objects/5f/6dca5b77484fee6c743e53bdaf10b7038ac33a` | Metadatos Git | 196 | — | No |
| `XMLModelProvider/.git/objects/60/49a2e52e6f4097c1a7008d31936b06b8e21547` | Metadatos Git | 10169 | — | No |
| `XMLModelProvider/.git/objects/60/5e87cee8a201f2ea2f13f122296cdd3f6f45a5` | Metadatos Git | 47 | — | No |
| `XMLModelProvider/.git/objects/60/b12b0edd8d299664602e7fa95a2e765accc5fc` | Metadatos Git | 243 | — | No |
| `XMLModelProvider/.git/objects/61/378acf432fe6eeda23eefbaab185afa24e7b55` | Metadatos Git | 479 | — | No |
| `XMLModelProvider/.git/objects/61/4302e89450b11c1ad1eee04023ba14c6ccfe49` | Metadatos Git | 12557 | — | No |
| `XMLModelProvider/.git/objects/61/5fad9bc7549862ffab254211075caf925fe622` | Metadatos Git | 185 | — | No |
| `XMLModelProvider/.git/objects/61/d95a6aed6cc54f0721bbb82132e926c5077a8e` | Metadatos Git | 10908 | — | No |
| `XMLModelProvider/.git/objects/62/3e8dec627e1c77a5cd41bc20d34fe776d64db5` | Metadatos Git | 2596 | — | No |
| `XMLModelProvider/.git/objects/62/a108f2de201adaf366eb4296e9fd1ad79b5cf4` | Metadatos Git | 47 | — | No |
| `XMLModelProvider/.git/objects/63/3041be42f48e0fa8bd91a9a987b78d42fca10b` | Metadatos Git | 211 | — | No |
| `XMLModelProvider/.git/objects/63/5667106ddab2c231713ddde334f6e25edcddb0` | Metadatos Git | 13464 | — | No |
| `XMLModelProvider/.git/objects/63/6581c69d8743365ee2b74eeaa107f81f8ad750` | Metadatos Git | 6023 | — | No |
| `XMLModelProvider/.git/objects/63/b8689b07fd4af347e6e6f6568dbb6d72cd1268` | Metadatos Git | 488 | — | No |
| `XMLModelProvider/.git/objects/64/733d9d24541613da6c1e328f7dcb323e0a2a39` | Metadatos Git | 452 | — | No |
| `XMLModelProvider/.git/objects/64/9491fb4661f2f66dce9892a9cfd03bc4cadef2` | Metadatos Git | 187 | — | No |
| `XMLModelProvider/.git/objects/64/e284fd2ed460f499d328a9c30f27b32d145a8d` | Metadatos Git | 328 | — | No |
| `XMLModelProvider/.git/objects/64/f6cbdc26c92c3cee35470baf633dfa4b4800dc` | Metadatos Git | 2514 | — | No |
| `XMLModelProvider/.git/objects/65/07a7ae8aa867d2d91b152005eb6eac1b3c9344` | Metadatos Git | 56 | — | No |
| `XMLModelProvider/.git/objects/65/541359b116edc594c068fff3dd7d02cc445014` | Metadatos Git | 88893 | — | No |
| `XMLModelProvider/.git/objects/65/ca85e1ad22d2b3e85f16d0000d676a923f4402` | Metadatos Git | 365 | — | No |
| `XMLModelProvider/.git/objects/65/f286c4d5061db006865d1c28f8f8331b45adda` | Metadatos Git | 196 | — | No |
| `XMLModelProvider/.git/objects/66/42b50bdeb6c6540ba88d087f3ebe714df69dd5` | Metadatos Git | 10390 | — | No |
| `XMLModelProvider/.git/objects/67/4569b8d6220fb3799de12865ee634ab3af7a06` | Metadatos Git | 5894 | — | No |
| `XMLModelProvider/.git/objects/67/6f56b3b671c0321f90cc9b4d39d607e2b4295a` | Metadatos Git | 1150 | — | No |
| `XMLModelProvider/.git/objects/67/82942a328a1709301556de540159223929021c` | Metadatos Git | 12453 | — | No |
| `XMLModelProvider/.git/objects/67/85b445476627607e5a8d913c5c50aaa6a6a247` | Metadatos Git | 184 | — | No |
| `XMLModelProvider/.git/objects/67/bb399d3c0a690243375542d1970ff72c489722` | Metadatos Git | 442 | — | No |
| `XMLModelProvider/.git/objects/67/f7beb0b85b0911cdc9145ce5f8606da5fd846c` | Metadatos Git | 10583 | — | No |
| `XMLModelProvider/.git/objects/69/0c63c16275101bf6b9ec651cbfa0488a8dbd5b` | Metadatos Git | 813 | — | No |
| `XMLModelProvider/.git/objects/69/74602b098c2c7a5bb74a33639e03dede507c12` | Metadatos Git | 86446 | — | No |
| `XMLModelProvider/.git/objects/6a/8a82d5c3d683d81d075ca335af05b1a3efb089` | Metadatos Git | 10638 | — | No |
| `XMLModelProvider/.git/objects/6a/eaca2025995a3278254470e2282ff5c2621b27` | Metadatos Git | 22467 | — | No |
| `XMLModelProvider/.git/objects/6a/f7a61a8cdfa2eb2aeae582280deeef5d08594b` | Metadatos Git | 452 | — | No |
| `XMLModelProvider/.git/objects/6b/3bac52a54b5adb068cce9bed5c2a9956a2f589` | Metadatos Git | 487 | — | No |
| `XMLModelProvider/.git/objects/6c/ba91a9f8faa23b3168a8ead3353da9fab72028` | Metadatos Git | 196 | — | No |
| `XMLModelProvider/.git/objects/6c/ccdbe41d8bc8719cd005ed8c4c9dcd3b0eeef7` | Metadatos Git | 179 | — | No |
| `XMLModelProvider/.git/objects/6d/f3e51f3eda2521e246de68a4530db12361cb69` | Metadatos Git | 106 | — | No |
| `XMLModelProvider/.git/objects/6e/2972c00ba25a34062f4b587cd76d55cdd95c65` | Metadatos Git | 4269 | — | No |
| `XMLModelProvider/.git/objects/6e/ba7d76c55bd2a4f3cadb8050c8441c58f484e1` | Metadatos Git | 1257 | — | No |
| `XMLModelProvider/.git/objects/6e/c89cba2d085728e881465a961f3336eb7cbfcc` | Metadatos Git | 488 | — | No |
| `XMLModelProvider/.git/objects/6e/ea769632bfa1d6c6c7d6bbcc9f3f71b335a10b` | Metadatos Git | 83 | — | No |
| `XMLModelProvider/.git/objects/6f/2079e35d1970bc51bb8c9fef3aee97eaaf8d2c` | Metadatos Git | 387 | — | No |
| `XMLModelProvider/.git/objects/6f/3213890c78525c4189c862d5353a6c4e1a2155` | Metadatos Git | 170 | — | No |
| `XMLModelProvider/.git/objects/6f/3b81fd74306f75750c6d7fcea561d2a5f8e251` | Metadatos Git | 405785 | — | No |
| `XMLModelProvider/.git/objects/70/664fe42f0b6fcf7a49d7f62da3352b067ebdd9` | Metadatos Git | 3658 | — | No |
| `XMLModelProvider/.git/objects/70/738fb026a17072495313633d80d18fc1399c3c` | Metadatos Git | 55 | — | No |
| `XMLModelProvider/.git/objects/70/c216dd0fafde6129201cb86fcc44a89d51a697` | Metadatos Git | 9260 | — | No |
| `XMLModelProvider/.git/objects/71/442e616e6ecde6e4e6fe3025d0f1ec06f11600` | Metadatos Git | 1381 | — | No |
| `XMLModelProvider/.git/objects/71/da8070cf9a2a7e4ddf731ad6137981482f8d45` | Metadatos Git | 10477 | — | No |
| `XMLModelProvider/.git/objects/71/ec5d29a0953fc44ffb70a6209b5e85b362ebb6` | Metadatos Git | 329 | — | No |
| `XMLModelProvider/.git/objects/71/f63f79fd018a0019555237e9b9ac3a1c9b7581` | Metadatos Git | 538 | — | No |
| `XMLModelProvider/.git/objects/73/b5d3da01989cf167833d3961e8d894f36e8685` | Metadatos Git | 1387 | — | No |
| `XMLModelProvider/.git/objects/74/8399f5537e5985a9dea3dfc9ac207262f3b714` | Metadatos Git | 812 | — | No |
| `XMLModelProvider/.git/objects/74/efe60c551184eeb2abaa061a8e9e8268529a2e` | Metadatos Git | 301 | — | No |
| `XMLModelProvider/.git/objects/74/fe52b161dede478e3a475378bc5f0f7d68860e` | Metadatos Git | 85767 | — | No |
| `XMLModelProvider/.git/objects/75/56ffb92ec4d30c3b62f0e1a2bc8ac2d51be1a4` | Metadatos Git | 188 | — | No |
| `XMLModelProvider/.git/objects/75/b4d657e3e77f0a8d7b298a9eae20acf67f113b` | Metadatos Git | 12410 | — | No |
| `XMLModelProvider/.git/objects/75/eb72c8d45c0b153832cf627cf20762b79ede06` | Metadatos Git | 50 | — | No |
| `XMLModelProvider/.git/objects/75/fd57b1ee3048bc00644984d70638b54645546a` | Metadatos Git | 539 | — | No |
| `XMLModelProvider/.git/objects/76/216ea093c02621a934ce1cdd0de64b893d1db7` | Metadatos Git | 485 | — | No |
| `XMLModelProvider/.git/objects/76/38435a4264ad40513eb036f38eba24bff2145d` | Metadatos Git | 915 | — | No |
| `XMLModelProvider/.git/objects/76/76a52c2b31df000483bd0b93c45644e827b250` | Metadatos Git | 106 | — | No |
| `XMLModelProvider/.git/objects/77/3ce361ef11bcfac856ff37d43bb735298913bd` | Metadatos Git | 6118 | — | No |
| `XMLModelProvider/.git/objects/77/4913b481748b527b39263b3c91c945112aef1c` | Metadatos Git | 1149 | — | No |
| `XMLModelProvider/.git/objects/77/6700f5c02f83128042943adb89b0224d9aa894` | Metadatos Git | 6460 | — | No |
| `XMLModelProvider/.git/objects/77/a349950026fbbf37f882f123370ae70e23147c` | Metadatos Git | 80 | — | No |
| `XMLModelProvider/.git/objects/77/b6646337e013da00153ecd9eb1f84763b00e46` | Metadatos Git | 187 | — | No |
| `XMLModelProvider/.git/objects/78/c648fec9544ea41e7a44e8558a96333f09fa17` | Metadatos Git | 47 | — | No |
| `XMLModelProvider/.git/objects/79/605f3e5a424be8758f1ab4c8e629e1b63d7b5a` | Metadatos Git | 11798 | — | No |
| `XMLModelProvider/.git/objects/79/708f141cd81c47e46705f358f6dacac702200b` | Metadatos Git | 1150 | — | No |
| `XMLModelProvider/.git/objects/79/f1d1fa3dd37d919d9ea8fe161ef72695dc6e23` | Metadatos Git | 178 | — | No |
| `XMLModelProvider/.git/objects/7b/2b143593fe3b07162a9037d5b4f0e1102ad7ab` | Metadatos Git | 812 | — | No |
| `XMLModelProvider/.git/objects/7b/9663f1a87364c234bd2f3d48f4f672150aae0a` | Metadatos Git | 237 | — | No |
| `XMLModelProvider/.git/objects/7c/0d71099741819678b000cdc2e7a87c6d480d45` | Metadatos Git | 812 | — | No |
| `XMLModelProvider/.git/objects/7c/3fb5696eb60545e3a1103a25e39d73aaca35bd` | Metadatos Git | 142 | — | No |
| `XMLModelProvider/.git/objects/7c/500634a57e7db3f31b0c084c4c33d74c0c5382` | Metadatos Git | 147 | — | No |
| `XMLModelProvider/.git/objects/7c/a3451fad3c64b52658fc949ff6bac054d7889f` | Metadatos Git | 170 | — | No |
| `XMLModelProvider/.git/objects/7d/8642a4a96c32d18992f9e7820cfac430102345` | Metadatos Git | 5892 | — | No |
| `XMLModelProvider/.git/objects/7d/b994a930c3c2ea8dd152c90259e208ab09459c` | Metadatos Git | 4491 | — | No |
| `XMLModelProvider/.git/objects/7d/d31ffe2555dd0596100813f4969d10261199b3` | Metadatos Git | 479 | — | No |
| `XMLModelProvider/.git/objects/7d/f5945dcd613dbaf1b2fe780e073502a3c77e34` | Metadatos Git | 451 | — | No |
| `XMLModelProvider/.git/objects/7e/7e045d98d8dd6de4f8851745d3688c92f8f819` | Metadatos Git | 488 | — | No |
| `XMLModelProvider/.git/objects/7f/7026ae2298c992804c710ca972f4e356632ade` | Metadatos Git | 225 | — | No |
| `XMLModelProvider/.git/objects/7f/c28ba8553fd66faa31e69497bd0e6b8ed7e044` | Metadatos Git | 1377 | — | No |
| `XMLModelProvider/.git/objects/7f/e5b835be2a451d8b802610bab7f79535d510dd` | Metadatos Git | 1150 | — | No |
| `XMLModelProvider/.git/objects/80/1b2fc5075d0b4d709de644efb64a9d08e6001f` | Metadatos Git | 442 | — | No |
| `XMLModelProvider/.git/objects/80/878676c87d8034fdb883ac6abebaf137de5ae8` | Metadatos Git | 181 | — | No |
| `XMLModelProvider/.git/objects/80/a2b92f32c8cfd3646f7668556a5ba61dc3c858` | Metadatos Git | 7517 | — | No |
| `XMLModelProvider/.git/objects/80/b7d19391fc11051132df9b89b760b824b23137` | Metadatos Git | 5119 | — | No |
| `XMLModelProvider/.git/objects/81/113f912af091a3e3bb617a87cef46e6e0c9b15` | Metadatos Git | 13502 | — | No |
| `XMLModelProvider/.git/objects/81/2cf2217c3f279a61944a5e12961ad60e4a8637` | Metadatos Git | 238 | — | No |
| `XMLModelProvider/.git/objects/81/3f946f97849733d2adb0a5f6c55d3cc596d428` | Metadatos Git | 171 | — | No |
| `XMLModelProvider/.git/objects/82/03f7520ffa723d641e5ce844f5f8e4a1765f35` | Metadatos Git | 113 | — | No |
| `XMLModelProvider/.git/objects/82/ca9c0f8bfd0c627eb81c93e6a99c3f459cc5b6` | Metadatos Git | 83 | — | No |
| `XMLModelProvider/.git/objects/83/02633c92d813baa95c2787b8a598491f44093a` | Metadatos Git | 218 | — | No |
| `XMLModelProvider/.git/objects/83/c33e85242afe87df70691a41fe1cc1213592ca` | Metadatos Git | 187 | — | No |
| `XMLModelProvider/.git/objects/83/c5c62d88729dcb455ccdebc0d4e3fc9ea04c2d` | Metadatos Git | 187 | — | No |
| `XMLModelProvider/.git/objects/83/f1448dca7500cbdcb59dcdf628db0d2ebb599c` | Metadatos Git | 179 | — | No |
| `XMLModelProvider/.git/objects/85/4f63145d255651980d338b58d159285f753160` | Metadatos Git | 10659 | — | No |
| `XMLModelProvider/.git/objects/86/0663326aae06f2b4fadc666618169973a89e6b` | Metadatos Git | 485 | — | No |
| `XMLModelProvider/.git/objects/86/303aae3c298774a8cb0534a6b30a5d87aa80a0` | Metadatos Git | 509 | — | No |
| `XMLModelProvider/.git/objects/86/957414ef957d1e74045183b7b08bb308987706` | Metadatos Git | 83 | — | No |
| `XMLModelProvider/.git/objects/86/d02326b522e91dcace8a354e83795c593187f5` | Metadatos Git | 365 | — | No |
| `XMLModelProvider/.git/objects/87/5e93afa16a9065e9c6efddcb6127aad082229b` | Metadatos Git | 8158 | — | No |
| `XMLModelProvider/.git/objects/87/889010bcf956b9c26e5277b0211447e925aa00` | Metadatos Git | 814 | — | No |
| `XMLModelProvider/.git/objects/88/66ee291f8b43301b7b68278055af5ce3f442ef` | Metadatos Git | 4037 | — | No |
| `XMLModelProvider/.git/objects/89/d1d74979c1d08dea2c550d00c339e3a347cbc7` | Metadatos Git | 452 | — | No |
| `XMLModelProvider/.git/objects/8a/14234d0ecf3e0fa8372714d9748e961cc32744` | Metadatos Git | 197 | — | No |
| `XMLModelProvider/.git/objects/8a/5123e2e1e3545dc9e095fe554426fa819aa3c9` | Metadatos Git | 484 | — | No |
| `XMLModelProvider/.git/objects/8a/a5b1785557f215c5bede75cab8c8638cd2c6de` | Metadatos Git | 488 | — | No |
| `XMLModelProvider/.git/objects/8a/df752ae1bdcecde0cbede560318ac4bf9adacf` | Metadatos Git | 812 | — | No |
| `XMLModelProvider/.git/objects/8b/6ddd32bcebd14138310751f0e1966b76e6e9b7` | Metadatos Git | 50 | — | No |
| `XMLModelProvider/.git/objects/8b/7989758ea2439343cb8f5102abab410fe725cf` | Metadatos Git | 83 | — | No |
| `XMLModelProvider/.git/objects/8b/a1bb7697ab1a78d1a615bb52830fdb734353ec` | Metadatos Git | 10269 | — | No |
| `XMLModelProvider/.git/objects/8c/8d56acf0fcaef1c845462215763861a4823aeb` | Metadatos Git | 196 | — | No |
| `XMLModelProvider/.git/objects/8c/ad3980f66a6f520de65d962c2463f2aacafa8c` | Metadatos Git | 365 | — | No |
| `XMLModelProvider/.git/objects/8d/e741d07f531c7a0635e11916765b9b79fcf09e` | Metadatos Git | 3423 | — | No |
| `XMLModelProvider/.git/objects/8e/4648c085dff52747fadbd000db67732c984420` | Metadatos Git | 55 | — | No |
| `XMLModelProvider/.git/objects/8f/65c9d2aab238a70df15d145ebd85857260c3c6` | Metadatos Git | 213 | — | No |
| `XMLModelProvider/.git/objects/8f/67bb02612f259a03bda3636819a8dfc7907fcb` | Metadatos Git | 366 | — | No |
| `XMLModelProvider/.git/objects/8f/af3bd5981dcecf392f2890e61f88fe008e38e1` | Metadatos Git | 480 | — | No |
| `XMLModelProvider/.git/objects/90/a7c1529e5a6ab67bbe014486c6355492d1b620` | Metadatos Git | 1768 | — | No |
| `XMLModelProvider/.git/objects/91/28841d9ebe93c03275effffe8b4d2bf94475d8` | Metadatos Git | 1455 | — | No |
| `XMLModelProvider/.git/objects/92/58cb9ae4a623e4e6e94fb31a4dd721b52b987a` | Metadatos Git | 55 | — | No |
| `XMLModelProvider/.git/objects/92/72368a912e56a4c6428143bb39b624bfbc45fe` | Metadatos Git | 1150 | — | No |
| `XMLModelProvider/.git/objects/92/a0c49fca383c17824a22e80d4ac6bf77ef72ad` | Metadatos Git | 6489 | — | No |
| `XMLModelProvider/.git/objects/93/1485345d0c75ed80b65ac22e89eb89bcfca88e` | Metadatos Git | 237 | — | No |
| `XMLModelProvider/.git/objects/93/2f17d9975dffe2f4dcb3ef2b600421210121ab` | Metadatos Git | 49 | — | No |
| `XMLModelProvider/.git/objects/93/518dc5d2892da939237ebf41c04cd133a94cdc` | Metadatos Git | 198 | — | No |
| `XMLModelProvider/.git/objects/93/f8978751c427f7fa46a41565c4d3fbe5ba6730` | Metadatos Git | 96667 | — | No |
| `XMLModelProvider/.git/objects/94/405e262b7e7317b14e7043973804f3046feb5a` | Metadatos Git | 8022 | — | No |
| `XMLModelProvider/.git/objects/94/439ae6b88b3dd22b33ce0757aa61cfd51ba45a` | Metadatos Git | 49 | — | No |
| `XMLModelProvider/.git/objects/94/b5dc260de5058ab46f5dfb9ba4e17df2bb2762` | Metadatos Git | 12288 | — | No |
| `XMLModelProvider/.git/objects/94/d7cf990448fa11d543353f956bdf0d058957a3` | Metadatos Git | 187 | — | No |
| `XMLModelProvider/.git/objects/95/2a83e562ac12c1b5de76c8fe0a8baa0e5db20b` | Metadatos Git | 47 | — | No |
| `XMLModelProvider/.git/objects/95/7a9279c9fac6255ba00350ea6ce0060055143a` | Metadatos Git | 9656 | — | No |
| `XMLModelProvider/.git/objects/95/b301c908e883decc66af901bb5cfe616477f93` | Metadatos Git | 2078 | — | No |
| `XMLModelProvider/.git/objects/96/28ed160d3d49c1e1a94d9a4823ace2f88fe617` | Metadatos Git | 91888 | — | No |
| `XMLModelProvider/.git/objects/96/380d68f691df5b361f9805d898fb223fa1afe7` | Metadatos Git | 187 | — | No |
| `XMLModelProvider/.git/objects/96/80190705a5804b23e304eca533b4b4e6ae104e` | Metadatos Git | 238 | — | No |
| `XMLModelProvider/.git/objects/97/c0b5f7a4b6cb0b04d10e2f4702471961ee81ad` | Metadatos Git | 88180 | — | No |
| `XMLModelProvider/.git/objects/97/d9c8370a20491d842a8d3684542f36beacae69` | Metadatos Git | 452 | — | No |
| `XMLModelProvider/.git/objects/98/17a7bced852a408d967038781097d8a0c5f127` | Metadatos Git | 97445 | — | No |
| `XMLModelProvider/.git/objects/98/29d86a539601389e88dc2e0c4b72e97a8dfd1f` | Metadatos Git | 84 | — | No |
| `XMLModelProvider/.git/objects/98/84b9d7c3d79375383b551c19a14075e1e41c18` | Metadatos Git | 209 | — | No |
| `XMLModelProvider/.git/objects/98/9a1d2e87ca30ffd220a8786f6b56f40761277b` | Metadatos Git | 1150 | — | No |
| `XMLModelProvider/.git/objects/9a/39746efde8294b40b156eb5f83beb328190946` | Metadatos Git | 23856 | — | No |
| `XMLModelProvider/.git/objects/9a/414f781ff65fda9bfff7805205ea75d0998f73` | Metadatos Git | 10718 | — | No |
| `XMLModelProvider/.git/objects/9a/5d4b4950ea33fa344d2e511245c8bcace32822` | Metadatos Git | 83 | — | No |
| `XMLModelProvider/.git/objects/9a/ac2d0e5016441262b005904a6f1078bebb2bb3` | Metadatos Git | 5317 | — | No |
| `XMLModelProvider/.git/objects/9a/ff08d98cf9b3751162511d40a687bf892356db` | Metadatos Git | 7408 | — | No |
| `XMLModelProvider/.git/objects/9b/37e2ee45d4a2c64a524821dfa5e7850f9228d3` | Metadatos Git | 83 | — | No |
| `XMLModelProvider/.git/objects/9b/4d4440cd2e7dcaa0f87acc544ed592912994e9` | Metadatos Git | 815 | — | No |
| `XMLModelProvider/.git/objects/9b/54abb73dc64ceb6ad8457306c0bb024f3e2bb5` | Metadatos Git | 314 | — | No |
| `XMLModelProvider/.git/objects/9b/7bd973ec3246d0b78aed6e211b0a96109df06c` | Metadatos Git | 10719 | — | No |
| `XMLModelProvider/.git/objects/9b/9b78a9690adccedb0b84a752ae9deef959c4de` | Metadatos Git | 1150 | — | No |
| `XMLModelProvider/.git/objects/9b/9ca30cd2415981863230313bbd1917796a745e` | Metadatos Git | 812 | — | No |
| `XMLModelProvider/.git/objects/9b/9e38b38fde24955e898aa1aedd04051fc8dd86` | Metadatos Git | 3793 | — | No |
| `XMLModelProvider/.git/objects/9b/b866bdf96e10c3ae0cbd6356b3bc83b125c97a` | Metadatos Git | 193 | — | No |
| `XMLModelProvider/.git/objects/9c/552d42fa2927e934789907048dab0cd02e4363` | Metadatos Git | 71 | — | No |
| `XMLModelProvider/.git/objects/9c/7ba434464242a7564bfff9bcd006b9e05a850d` | Metadatos Git | 6560 | — | No |
| `XMLModelProvider/.git/objects/9c/c01152dec76e2a0f25ebef0bd5383ef574309f` | Metadatos Git | 187 | — | No |
| `XMLModelProvider/.git/objects/9c/d6f942d539faaa6fa00a107dd5c73839fdf4d1` | Metadatos Git | 106 | — | No |
| `XMLModelProvider/.git/objects/9c/ff1ff208e65a02e56ef58deead4ea1a67105fa` | Metadatos Git | 13473 | — | No |
| `XMLModelProvider/.git/objects/9d/a8b9049ceada8f7138816ec3863ca687a746fb` | Metadatos Git | 84 | — | No |
| `XMLModelProvider/.git/objects/9d/d5f3a4870ced98ff756adbffd8c99ac4811d95` | Metadatos Git | 8744 | — | No |
| `XMLModelProvider/.git/objects/9d/e4d38e483e4f160a50f72f6bf774e1cc0508a8` | Metadatos Git | 87 | — | No |
| `XMLModelProvider/.git/objects/9e/598a2cd773b3130b11889dabc7ee343830b5f1` | Metadatos Git | 10351 | — | No |
| `XMLModelProvider/.git/objects/9e/c9f9e5b33da3d80a8bbd7e99aacafeb603e544` | Metadatos Git | 170 | — | No |
| `XMLModelProvider/.git/objects/9f/014886234e7dbf21bc15ff7fc1924440cffd38` | Metadatos Git | 9522 | — | No |
| `XMLModelProvider/.git/objects/9f/871026306b1cb96ca23229508955be54c1ddc3` | Metadatos Git | 186 | — | No |
| `XMLModelProvider/.git/objects/9f/8ba0e7eaeb949f67c5fd466e2678e509e2d48e` | Metadatos Git | 443 | — | No |
| `XMLModelProvider/.git/objects/9f/9f69104f1c41479656beb4b51c9075bc068edf` | Metadatos Git | 238 | — | No |
| `XMLModelProvider/.git/objects/a0/3034e3774c1fe83dd5f35e4c8ceb9d455f841b` | Metadatos Git | 99375 | — | No |
| `XMLModelProvider/.git/objects/a0/3d6225b82d864192184dc9a5e4130607de41c6` | Metadatos Git | 147 | — | No |
| `XMLModelProvider/.git/objects/a0/acc848bb3a60d43560718c7a94e8b76a8a788b` | Metadatos Git | 8184 | — | No |
| `XMLModelProvider/.git/objects/a0/ccfe7c78bee426ea3e275be8cbce1c5c42db2d` | Metadatos Git | 37561 | — | No |
| `XMLModelProvider/.git/objects/a0/e82febb2fe13b01f5afd945b2cfa56850cbfaa` | Metadatos Git | 197 | — | No |
| `XMLModelProvider/.git/objects/a0/ee9634ac86638aff258c741f37e8c1fdbf7572` | Metadatos Git | 49690 | — | No |
| `XMLModelProvider/.git/objects/a1/0df8866f6c31e24097754450ce9282d36a4f8c` | Metadatos Git | 3531 | — | No |
| `XMLModelProvider/.git/objects/a1/114ed5e59d60e464671d6355c36d12779e996d` | Metadatos Git | 452 | — | No |
| `XMLModelProvider/.git/objects/a1/37641b3f7eba72cdf6da168e221d0464019d8d` | Metadatos Git | 812 | — | No |
| `XMLModelProvider/.git/objects/a1/3d0459bb25dac2924643ced9f1f392dad23480` | Metadatos Git | 334 | — | No |
| `XMLModelProvider/.git/objects/a1/52b3bd17f409cd1dcb3403d5536f60564d215c` | Metadatos Git | 6529 | — | No |
| `XMLModelProvider/.git/objects/a1/c3119ae2c08d83fb6e5241bff9150949bdb2d8` | Metadatos Git | 162 | — | No |
| `XMLModelProvider/.git/objects/a1/e6e9c94b576a1ece0f0ee8c33976dfca83800d` | Metadatos Git | 452 | — | No |
| `XMLModelProvider/.git/objects/a1/fb0f2d6568cd895295b80f2a86c8a520c723d9` | Metadatos Git | 83 | — | No |
| `XMLModelProvider/.git/objects/a2/9ea44af43119d6e4018f7fdc85ca0484a5a5d1` | Metadatos Git | 185 | — | No |
| `XMLModelProvider/.git/objects/a3/a85ff61086068e8f9404bf518c61934489dd2c` | Metadatos Git | 479 | — | No |
| `XMLModelProvider/.git/objects/a3/c0f4d397863e1f3e3f3d3372696f948952470b` | Metadatos Git | 227 | — | No |
| `XMLModelProvider/.git/objects/a3/c58fb6898d4bd49e3f8d737628eae3e5df04f9` | Metadatos Git | 55 | — | No |
| `XMLModelProvider/.git/objects/a5/252f9e434826090b68a78c8208426cd519a681` | Metadatos Git | 452 | — | No |
| `XMLModelProvider/.git/objects/a6/0421d2d42ddf7bf2dbca8f90c81c05f7c1f996` | Metadatos Git | 486 | — | No |
| `XMLModelProvider/.git/objects/a6/1fb6bced01050127ba591ef99fc0b17d5c175d` | Metadatos Git | 5912 | — | No |
| `XMLModelProvider/.git/objects/a6/6bdc4dfdba99ae247f1e760ed813ce02966688` | Metadatos Git | 484 | — | No |
| `XMLModelProvider/.git/objects/a7/033ba1883c13853786d695bf4b865692d1ecb4` | Metadatos Git | 11394 | — | No |
| `XMLModelProvider/.git/objects/a7/588911ef3897b8eedcde15e11dd02848cb26ae` | Metadatos Git | 366 | — | No |
| `XMLModelProvider/.git/objects/a7/9ddd878644cb853a1c7b2564caf59c6f5155e5` | Metadatos Git | 12067 | — | No |
| `XMLModelProvider/.git/objects/a7/c04d3f842d4c10710a76bc26b02c30ca8f68c4` | Metadatos Git | 50 | — | No |
| `XMLModelProvider/.git/objects/a7/c5489168fed4cc183639daf474980e8bdaca94` | Metadatos Git | 162 | — | No |
| `XMLModelProvider/.git/objects/a8/e4765b7fe18245bec2ef6f524168fc868bfccc` | Metadatos Git | 79 | — | No |
| `XMLModelProvider/.git/objects/a9/16353865e5b1e369e12d7e57c6854c557fed95` | Metadatos Git | 366 | — | No |
| `XMLModelProvider/.git/objects/a9/1a4277278e11196c0f4fa2409dabe42abad44d` | Metadatos Git | 47 | — | No |
| `XMLModelProvider/.git/objects/a9/cbacab95df77360622d110856340394051d370` | Metadatos Git | 488 | — | No |
| `XMLModelProvider/.git/objects/a9/ebdfd0625cd9c230c6bfda875d652d401df003` | Metadatos Git | 86205 | — | No |
| `XMLModelProvider/.git/objects/aa/593d8e9e2a89488ee143bd8217dba455002d22` | Metadatos Git | 452 | — | No |
| `XMLModelProvider/.git/objects/ab/ab5e1ab43fc17ea5b9f44a288e698b1822a524` | Metadatos Git | 1150 | — | No |
| `XMLModelProvider/.git/objects/ab/fd8c1cb295454ecdbaddc43e8e2eba3cc449aa` | Metadatos Git | 14446 | — | No |
| `XMLModelProvider/.git/objects/ac/7d43fe0d7e97fb2cfcdf6db2b4ecea161fb143` | Metadatos Git | 83 | — | No |
| `XMLModelProvider/.git/objects/ac/ab8f124b48799ca5847853aed3f1f3cfc884da` | Metadatos Git | 197 | — | No |
| `XMLModelProvider/.git/objects/ac/ef4403e0af84eb0503028b2c1a27ddcfb1495c` | Metadatos Git | 452 | — | No |
| `XMLModelProvider/.git/objects/ad/2fc87ad85ff2ea1e71c906e3a85772f51c0eff` | Metadatos Git | 488 | — | No |
| `XMLModelProvider/.git/objects/ae/56376c01c74f63c9d25748aa94f209afd319f6` | Metadatos Git | 83 | — | No |
| `XMLModelProvider/.git/objects/ae/61f940e878d31746c2ab8ddf0bed76bdab7a82` | Metadatos Git | 49362 | — | No |
| `XMLModelProvider/.git/objects/b1/26a77fcb9cb7eed73e86ab971d5c3eaa9049bf` | Metadatos Git | 763 | — | No |
| `XMLModelProvider/.git/objects/b1/9f6372a0b007ca6f333de240078b0803771cbd` | Metadatos Git | 1831 | — | No |
| `XMLModelProvider/.git/objects/b2/0175f4aa1cb0832b8c4affc67a5d3e38fe4962` | Metadatos Git | 7299 | — | No |
| `XMLModelProvider/.git/objects/b2/40994f1ed16a030527204afb392d56a5423f0a` | Metadatos Git | 170 | — | No |
| `XMLModelProvider/.git/objects/b2/437d0e9ac0a39b47b40bac5b996eda4000fdd5` | Metadatos Git | 366 | — | No |
| `XMLModelProvider/.git/objects/b3/1ca7c05306239ca79938428d7ac4d46075596d` | Metadatos Git | 452 | — | No |
| `XMLModelProvider/.git/objects/b3/360564b7a0cb3e101d54b805233dc13378ddac` | Metadatos Git | 56 | — | No |
| `XMLModelProvider/.git/objects/b3/6774935cad9544742fd51209629dde9f63a31f` | Metadatos Git | 137025 | — | No |
| `XMLModelProvider/.git/objects/b4/27a85378d1547645fc3599375b4b0cdef822de` | Metadatos Git | 486 | — | No |
| `XMLModelProvider/.git/objects/b4/3af697c0f721a2a0060d403fb3a4e8c6724172` | Metadatos Git | 452 | — | No |
| `XMLModelProvider/.git/objects/b4/4901f4b5715b0314bf079b494c81097d887a38` | Metadatos Git | 452 | — | No |
| `XMLModelProvider/.git/objects/b4/7ea15e046f619851d0a8cdb2aa58644f2d2bae` | Metadatos Git | 90 | — | No |
| `XMLModelProvider/.git/objects/b4/a3095303b2abe5fa79f5e9cb48f0cbce235814` | Metadatos Git | 8134 | — | No |
| `XMLModelProvider/.git/objects/b5/b43dd909f38dca48fc18e84b9f2feafbfd0cbe` | Metadatos Git | 2608 | — | No |
| `XMLModelProvider/.git/objects/b5/cb7dda92a5fd4c8e2df5ca88317cfdc4b98d25` | Metadatos Git | 138 | — | No |
| `XMLModelProvider/.git/objects/b5/d15ce31de923c46f69e608f8517c77cfa1231a` | Metadatos Git | 6123 | — | No |
| `XMLModelProvider/.git/objects/b5/dde11ea764a12056b89a2daac80b94548beaec` | Metadatos Git | 399 | — | No |
| `XMLModelProvider/.git/objects/b6/48f842f3ef535af377c76820c24fe4373317d6` | Metadatos Git | 878 | — | No |
| `XMLModelProvider/.git/objects/b6/4bbc42eecda213cdaa3d0b69722f51a5aa8472` | Metadatos Git | 827 | — | No |
| `XMLModelProvider/.git/objects/b6/c3095c2db6baebe4a81ff1b71e6c9e9d38ae88` | Metadatos Git | 4792 | — | No |
| `XMLModelProvider/.git/objects/b6/c9d2a400cbdbd81d3d8130161b94603b88c5d4` | Metadatos Git | 196 | — | No |
| `XMLModelProvider/.git/objects/b7/be694ab770045ea31b87ef603e123502468e95` | Metadatos Git | 11683 | — | No |
| `XMLModelProvider/.git/objects/b7/bf9eb1001b68b9b8a58acb236eaed853031ffb` | Metadatos Git | 442 | — | No |
| `XMLModelProvider/.git/objects/b7/e0ba47dcfcea9d3410a61a282287f6855925f1` | Metadatos Git | 56 | — | No |
| `XMLModelProvider/.git/objects/b8/344db86a5b17bf67518167c73e82f9d87a5927` | Metadatos Git | 9465 | — | No |
| `XMLModelProvider/.git/objects/b8/4969e9d54405bad4a64679d70861a5f799fb26` | Metadatos Git | 177 | — | No |
| `XMLModelProvider/.git/objects/b8/a79323e39efd7bddda1dd1125a779d4570b1d3` | Metadatos Git | 452 | — | No |
| `XMLModelProvider/.git/objects/b8/e66b0c5a33ac13c7b547344af86349ee444227` | Metadatos Git | 10344 | — | No |
| `XMLModelProvider/.git/objects/b9/06122d1df4e73567c593ee8bad77e5bd4e25b3` | Metadatos Git | 382 | — | No |
| `XMLModelProvider/.git/objects/b9/1c90bfe3c5c704d46bbfe645d7e7d8c4d7f2f9` | Metadatos Git | 857 | — | No |
| `XMLModelProvider/.git/objects/b9/26fc6b9aa6fdc0870e0c8234b490900d21dcbf` | Metadatos Git | 197 | — | No |
| `XMLModelProvider/.git/objects/b9/8d0a4847bcc072c47857f9138e33df5c4c92b2` | Metadatos Git | 789 | — | No |
| `XMLModelProvider/.git/objects/b9/9a73b7f8410c5523dc343a64cf435b6b9554e5` | Metadatos Git | 452 | — | No |
| `XMLModelProvider/.git/objects/b9/ad891aad336932aa74f04f3ac2e3f7c89ad97e` | Metadatos Git | 142 | — | No |
| `XMLModelProvider/.git/objects/ba/89baf4d506855897a5c2fe9cff6d0c69204666` | Metadatos Git | 162 | — | No |
| `XMLModelProvider/.git/objects/ba/8cb0301b65bb909dee58cb44d81ed82dae5cd8` | Metadatos Git | 486 | — | No |
| `XMLModelProvider/.git/objects/ba/bf48b93ddecfaebb363aa234c952eea18753e9` | Metadatos Git | 196 | — | No |
| `XMLModelProvider/.git/objects/bc/87822eba050f110723f76ec8ace97001e4e00b` | Metadatos Git | 335 | — | No |
| `XMLModelProvider/.git/objects/bc/ed4f4ca26f5bdb49b77f051bd745020916aa63` | Metadatos Git | 453 | — | No |
| `XMLModelProvider/.git/objects/bd/e0c06356743ffdc07840ab1ab5d7b06da6ae9c` | Metadatos Git | 182 | — | No |
| `XMLModelProvider/.git/objects/be/526f8c005ea1c9dbf5ffec3b4d782e83275027` | Metadatos Git | 227 | — | No |
| `XMLModelProvider/.git/objects/be/7810a3201a497512f0643b5d1fb63c0e161fd9` | Metadatos Git | 485 | — | No |
| `XMLModelProvider/.git/objects/be/989d3ded67e5c50bc27ae656a03f44999af38a` | Metadatos Git | 247 | — | No |
| `XMLModelProvider/.git/objects/bf/0d44136ca8e2e34431af3668202d78c2306a5f` | Metadatos Git | 451 | — | No |
| `XMLModelProvider/.git/objects/bf/bbd2c77256b93ffb43e846dcd05424664953e1` | Metadatos Git | 114 | — | No |
| `XMLModelProvider/.git/objects/c0/157682682ec570512b31e92b96a9437632c08c` | Metadatos Git | 486 | — | No |
| `XMLModelProvider/.git/objects/c0/1cca4f129475f33f5e1d37a6476079f7f1b0bc` | Metadatos Git | 92208 | — | No |
| `XMLModelProvider/.git/objects/c0/fd34ebfbf646b260892578ce645d8fda35bfdb` | Metadatos Git | 5457 | — | No |
| `XMLModelProvider/.git/objects/c1/437031216d4b67729011e668f0e8bf24e8d4fb` | Metadatos Git | 3640 | — | No |
| `XMLModelProvider/.git/objects/c1/6c8a60f8878260b1967064af8613d4100ca2e9` | Metadatos Git | 83 | — | No |
| `XMLModelProvider/.git/objects/c1/78c1595c58f80b16cee015d433e2953814639b` | Metadatos Git | 235 | — | No |
| `XMLModelProvider/.git/objects/c1/ed103d0da24d7d74d23e4fe945483a231faa49` | Metadatos Git | 7177 | — | No |
| `XMLModelProvider/.git/objects/c2/a7ccdb54db16071bb2e668b5ea2eb12191c68a` | Metadatos Git | 12665 | — | No |
| `XMLModelProvider/.git/objects/c2/d219f0e5674f916836d37aa5aa2fda4adbb920` | Metadatos Git | 488 | — | No |
| `XMLModelProvider/.git/objects/c2/d3ae23528fe8a02567f9601deaa27e559edecd` | Metadatos Git | 515 | — | No |
| `XMLModelProvider/.git/objects/c2/d5bae8146a9f50c85939d706c209e7983e35fd` | Metadatos Git | 185 | — | No |
| `XMLModelProvider/.git/objects/c2/e8021d9024fd51c1b7f843b64313af01313963` | Metadatos Git | 93599 | — | No |
| `XMLModelProvider/.git/objects/c3/00656126ecdcc66bed18aed3301a310fb0f39e` | Metadatos Git | 10385 | — | No |
| `XMLModelProvider/.git/objects/c3/d16805da88d79c311f3491e15af3ae48e3708b` | Metadatos Git | 486 | — | No |
| `XMLModelProvider/.git/objects/c4/08668e0b624a4f08baa1ee696f60f5faf18d38` | Metadatos Git | 56 | — | No |
| `XMLModelProvider/.git/objects/c4/311367f86883246190e4183366c547853e26a3` | Metadatos Git | 227 | — | No |
| `XMLModelProvider/.git/objects/c4/44bf79ae6bd5e46c8806da7f566ca3e44a92d9` | Metadatos Git | 196 | — | No |
| `XMLModelProvider/.git/objects/c4/b7fa77ecaf5fcc36fea141992fe576402eee1b` | Metadatos Git | 96269 | — | No |
| `XMLModelProvider/.git/objects/c5/1913256ca598a02c394b1a6c6211cd48086536` | Metadatos Git | 488 | — | No |
| `XMLModelProvider/.git/objects/c5/51592de128bda11ec5ceb1706c2212a26dc6f4` | Metadatos Git | 479 | — | No |
| `XMLModelProvider/.git/objects/c5/8cd9dd50b64e81a7870340507080ee2c8616bf` | Metadatos Git | 177 | — | No |
| `XMLModelProvider/.git/objects/c5/c205ce5e33dd4cde6cc915fca9c17173230280` | Metadatos Git | 50 | — | No |
| `XMLModelProvider/.git/objects/c5/dae5d9e92d4516f19052f70d6448ac12f9bfb9` | Metadatos Git | 248 | — | No |
| `XMLModelProvider/.git/objects/c6/96b27166a5273390df3ad901371d54c972676c` | Metadatos Git | 540 | — | No |
| `XMLModelProvider/.git/objects/c6/9bac69654b9e5b3a367c151c2b6281f1b9a927` | Metadatos Git | 329 | — | No |
| `XMLModelProvider/.git/objects/c6/a5be3ae1578e29e95a8677c3e4b95fbea38693` | Metadatos Git | 2556 | — | No |
| `XMLModelProvider/.git/objects/c6/ad4f417e805a6c1616abd18ddcb1d2839566e5` | Metadatos Git | 1101 | — | No |
| `XMLModelProvider/.git/objects/c7/7b8c7086ec00fd9a57ebbc38c036d98b765fa5` | Metadatos Git | 1150 | — | No |
| `XMLModelProvider/.git/objects/c7/85d2a74e11653584cc663f56e0f6f1a9579ce9` | Metadatos Git | 365 | — | No |
| `XMLModelProvider/.git/objects/c7/94b6b118cf910f8e862c037af6fa1322efe59c` | Metadatos Git | 488 | — | No |
| `XMLModelProvider/.git/objects/c7/bffae12c2fab74d01aa0668700b2289db2f16e` | Metadatos Git | 771 | — | No |
| `XMLModelProvider/.git/objects/c8/0eedba4b2a130b47cd088588770e907ce90b0e` | Metadatos Git | 68 | — | No |
| `XMLModelProvider/.git/objects/c8/0f48854b20135827ba1a2677cfdc19bf409bef` | Metadatos Git | 169 | — | No |
| `XMLModelProvider/.git/objects/c8/422bd25ac685725cca6cefc5f9ab8ef1f7acd2` | Metadatos Git | 1149 | — | No |
| `XMLModelProvider/.git/objects/c9/a4017af49d17592a1618f9916aa0b5a427d6f3` | Metadatos Git | 1360 | — | No |
| `XMLModelProvider/.git/objects/ca/36ef55549acb33606e96ea6ddbf7a7624dd31d` | Metadatos Git | 21341 | — | No |
| `XMLModelProvider/.git/objects/ca/7d1e2c32791c0e252ba13dedc7ef0ac7ed7446` | Metadatos Git | 180 | — | No |
| `XMLModelProvider/.git/objects/cb/94ffb0bd7ddca6a32486887aadb46cdae50042` | Metadatos Git | 477 | — | No |
| `XMLModelProvider/.git/objects/cc/8c35436c4cf3ef48547775a8e77f70efad95b7` | Metadatos Git | 233 | — | No |
| `XMLModelProvider/.git/objects/cc/e47d2eea1a1398594815c9381f0f9b4aeb8698` | Metadatos Git | 1150 | — | No |
| `XMLModelProvider/.git/objects/cd/e212a2f4e1aba948c68f96a3cae77fceba5394` | Metadatos Git | 187 | — | No |
| `XMLModelProvider/.git/objects/ce/0753d1dafbd5d07645781ca36d20ab70611a4e` | Metadatos Git | 98 | — | No |
| `XMLModelProvider/.git/objects/ce/40b0ef9d688077c17ff0b332c675e95ea3dd28` | Metadatos Git | 7196 | — | No |
| `XMLModelProvider/.git/objects/ce/5ac5356337bcc1b1316a1aa670dbceac26c425` | Metadatos Git | 488 | — | No |
| `XMLModelProvider/.git/objects/ce/9319cf2b809fb449b3b0c1745483a8121130a1` | Metadatos Git | 3389 | — | No |
| `XMLModelProvider/.git/objects/ce/cb413eda1a29bf0c8ae82c7a802240376a8d69` | Metadatos Git | 329 | — | No |
| `XMLModelProvider/.git/objects/cf/a728c9dee5abca88325939527f23f9a0696b4e` | Metadatos Git | 49142 | — | No |
| `XMLModelProvider/.git/objects/cf/b0e135b8b088f72b5b3e6388bbc96dcc129ee1` | Metadatos Git | 488 | — | No |
| `XMLModelProvider/.git/objects/d0/581dde815bf08dd7817a3dd96c586612a057a7` | Metadatos Git | 48 | — | No |
| `XMLModelProvider/.git/objects/d0/584dadfef61696a740e7cea92bfbace473a706` | Metadatos Git | 10401 | — | No |
| `XMLModelProvider/.git/objects/d0/6e03594828d538ffd907df2687c934f40d2f7f` | Metadatos Git | 1150 | — | No |
| `XMLModelProvider/.git/objects/d0/6e57846429f2eeb1ae9902468ed9fd287893c4` | Metadatos Git | 238 | — | No |
| `XMLModelProvider/.git/objects/d0/7ef82ae13adc1edaff14ff5f93817336f0e267` | Metadatos Git | 21466 | — | No |
| `XMLModelProvider/.git/objects/d1/3cb192e48468529d866f2af694f8d9c59a4a05` | Metadatos Git | 2897 | — | No |
| `XMLModelProvider/.git/objects/d2/827bebeddb5a948d9e9f7b4d9863090283053e` | Metadatos Git | 193 | — | No |
| `XMLModelProvider/.git/objects/d2/9b312c514d6077210bd9b69059f63634257945` | Metadatos Git | 237 | — | No |
| `XMLModelProvider/.git/objects/d2/9c456b8236e3919cd60a2a7c464ad1b874d5fe` | Metadatos Git | 7779 | — | No |
| `XMLModelProvider/.git/objects/d3/05ab8cc94643bc47cf3d7727ac46e87079d82f` | Metadatos Git | 237 | — | No |
| `XMLModelProvider/.git/objects/d3/1a3291cb6c9c4a1ddad8a271cb524957eaeabb` | Metadatos Git | 3935 | — | No |
| `XMLModelProvider/.git/objects/d3/74d8fb478176f2e112ceffd60f5210363229f6` | Metadatos Git | 9382 | — | No |
| `XMLModelProvider/.git/objects/d3/91336c0a21d8c8b026214dbd1795cc904a6bb1` | Metadatos Git | 476 | — | No |
| `XMLModelProvider/.git/objects/d4/171f1d7228595e217661d04c340d0decdef3ec` | Metadatos Git | 13741 | — | No |
| `XMLModelProvider/.git/objects/d4/4b87949e919e43a2b89f07fd168f803b868bee` | Metadatos Git | 8639 | — | No |
| `XMLModelProvider/.git/objects/d4/816e41632b896d934c9103c00de4d8e5426a3f` | Metadatos Git | 451 | — | No |
| `XMLModelProvider/.git/objects/d5/ab5901894e73aea4492ee71b1bc05f96837263` | Metadatos Git | 209 | — | No |
| `XMLModelProvider/.git/objects/d5/bed216a7324448b86fbe596b2ed651ae0ef66d` | Metadatos Git | 340 | — | No |
| `XMLModelProvider/.git/objects/d5/e2baa57bba37bfb85b4252b8fc9db00f0ef28f` | Metadatos Git | 238 | — | No |
| `XMLModelProvider/.git/objects/d5/f6c0adb53172450f6ca8d2222e3c5d01531206` | Metadatos Git | 538 | — | No |
| `XMLModelProvider/.git/objects/d6/1fc670f3601cee7c8b284ba67e367c398decb8` | Metadatos Git | 656 | — | No |
| `XMLModelProvider/.git/objects/d6/3812a04ec82b90c750858ef08b54e6ce507ed8` | Metadatos Git | 2180 | — | No |
| `XMLModelProvider/.git/objects/d6/4c5252f1ad64b99a4fd6295ea950db462a4f08` | Metadatos Git | 5066 | — | No |
| `XMLModelProvider/.git/objects/d6/55f9186cbfec2e99e0fd156986609ce39ab3c0` | Metadatos Git | 366 | — | No |
| `XMLModelProvider/.git/objects/d6/a3e4c8bab844963e5df7be83e4c347f06f7626` | Metadatos Git | 441 | — | No |
| `XMLModelProvider/.git/objects/d6/db11f886fbdbf380f3480da95eb388797ee759` | Metadatos Git | 1782 | — | No |
| `XMLModelProvider/.git/objects/d7/18e3216e03c704f2823979b64e452c432db6f4` | Metadatos Git | 6401 | — | No |
| `XMLModelProvider/.git/objects/d7/4e38246beb52942ef2d1d36bc91d0ab0ac11f1` | Metadatos Git | 252 | — | No |
| `XMLModelProvider/.git/objects/d7/770e24a0b0c93924675c564b32518cef0f19ef` | Metadatos Git | 6685 | — | No |
| `XMLModelProvider/.git/objects/d7/f26bb0094c3bbcabfa8069b6da636c37af7a7d` | Metadatos Git | 1150 | — | No |
| `XMLModelProvider/.git/objects/d8/3fdaf6cc27c83af1b82bb56bf7917e13ef2f0c` | Metadatos Git | 197 | — | No |
| `XMLModelProvider/.git/objects/d8/51b9e4e3843ba5928eb7f816b01c17d7cd0862` | Metadatos Git | 1150 | — | No |
| `XMLModelProvider/.git/objects/d8/f4914bbf1db24f90cfe093921f309219c304cc` | Metadatos Git | 47 | — | No |
| `XMLModelProvider/.git/objects/d9/133cb457bfbe425d5f906d7e2893398c13ccaf` | Metadatos Git | 9533 | — | No |
| `XMLModelProvider/.git/objects/d9/29cedbe7383cd76c876d19c13b8ff8ad3a26df` | Metadatos Git | 366 | — | No |
| `XMLModelProvider/.git/objects/d9/46b4c860283d7841d928a1e9d77e79ad5ca6ae` | Metadatos Git | 9213 | — | No |
| `XMLModelProvider/.git/objects/d9/fdae9bac9dd095c65b944fdd64fa81ae70a2f6` | Metadatos Git | 486 | — | No |
| `XMLModelProvider/.git/objects/da/24dc5d16e77cbb3ca3c265fa82971cbc7d8ac9` | Metadatos Git | 9479 | — | No |
| `XMLModelProvider/.git/objects/da/55264c4380b97aa7b086cea2f92baa4c780bbe` | Metadatos Git | 1544 | — | No |
| `XMLModelProvider/.git/objects/da/56a4185e0928534551e38a5cb49c61fa183649` | Metadatos Git | 10684 | — | No |
| `XMLModelProvider/.git/objects/da/a7f266f8b68367976cc3a836e1631bb331bb10` | Metadatos Git | 917 | — | No |
| `XMLModelProvider/.git/objects/da/b3f84ca4de25c813173666a5ac2826c9e29c98` | Metadatos Git | 539 | — | No |
| `XMLModelProvider/.git/objects/da/e7ef3687f1e80be57622ed04d97e6b3bcdffb0` | Metadatos Git | 1151 | — | No |
| `XMLModelProvider/.git/objects/db/13a6bb8ad779ede65a23565441619ef64cf7ee` | Metadatos Git | 1150 | — | No |
| `XMLModelProvider/.git/objects/db/202cc6fd736f8489631b0210486f38e21282e2` | Metadatos Git | 89267 | — | No |
| `XMLModelProvider/.git/objects/db/5ea7ce37b4df455016077537bb8aa15b751b08` | Metadatos Git | 183 | — | No |
| `XMLModelProvider/.git/objects/dc/5837640d6878bec4abf9b0c979b4a004c5976d` | Metadatos Git | 88 | — | No |
| `XMLModelProvider/.git/objects/dc/98008a14014c2b980a5b18622aaf194bf3c779` | Metadatos Git | 477 | — | No |
| `XMLModelProvider/.git/objects/dc/dd2051b22c07f5ed4a86d6d13ef053f294954e` | Metadatos Git | 95855 | — | No |
| `XMLModelProvider/.git/objects/dd/76171aefcc0d21fd12459c2aa4e35c083ccda3` | Metadatos Git | 48 | — | No |
| `XMLModelProvider/.git/objects/de/6e01fd03691c162da3a5c33b4ad7323d8617df` | Metadatos Git | 539 | — | No |
| `XMLModelProvider/.git/objects/de/93b74b6a5b5f8dcf5916cb9aa12434592c30ba` | Metadatos Git | 1150 | — | No |
| `XMLModelProvider/.git/objects/de/9d3cdae78f29eeb96173924529fb46fdc492f2` | Metadatos Git | 187 | — | No |
| `XMLModelProvider/.git/objects/de/ec488118154c312f4798ffc86896053b6d6017` | Metadatos Git | 180 | — | No |
| `XMLModelProvider/.git/objects/de/fca186714f56a4a57c7d85173a83bd333f0856` | Metadatos Git | 14237 | — | No |
| `XMLModelProvider/.git/objects/df/6290836a3c6a61d5cf71eb013360063b22d6f3` | Metadatos Git | 37609 | — | No |
| `XMLModelProvider/.git/objects/df/acacec37e29354195c87f8311e42b4504746a3` | Metadatos Git | 56 | — | No |
| `XMLModelProvider/.git/objects/e0/03d3c8739941965b4f6e3174a7243b4132e80b` | Metadatos Git | 549 | — | No |
| `XMLModelProvider/.git/objects/e0/281f178f0e87df8ee5661c5d4fb5869462912b` | Metadatos Git | 4058 | — | No |
| `XMLModelProvider/.git/objects/e0/aaddb9d2db14f4a5d48a2e881e177098e6bfd7` | Metadatos Git | 225 | — | No |
| `XMLModelProvider/.git/objects/e0/d2af526226b0ac0136b3ead47c8a96dbadec1a` | Metadatos Git | 442 | — | No |
| `XMLModelProvider/.git/objects/e2/12f63966bbb496081d3a23e52ad4d49646cc03` | Metadatos Git | 12574 | — | No |
| `XMLModelProvider/.git/objects/e2/1c3457be6d4d42582c2f961da789705082fac5` | Metadatos Git | 451 | — | No |
| `XMLModelProvider/.git/objects/e2/4323ff1004082f460bdebd670832dbf975499a` | Metadatos Git | 146 | — | No |
| `XMLModelProvider/.git/objects/e2/bb02bad7ac365fa828b6f1d35bf7d68452c935` | Metadatos Git | 329 | — | No |
| `XMLModelProvider/.git/objects/e2/c4bfa31342e87a9743fc26f4b2ad715405e12a` | Metadatos Git | 12392 | — | No |
| `XMLModelProvider/.git/objects/e2/d7e8886b24a5ea032a2b9f2939cd7cc8007ddf` | Metadatos Git | 142 | — | No |
| `XMLModelProvider/.git/objects/e3/7bee12ad76e24791a95e465efcfb60c45a2bc6` | Metadatos Git | 3941 | — | No |
| `XMLModelProvider/.git/objects/e5/26555d15c7b6d9713f6572007452054c20ae65` | Metadatos Git | 488 | — | No |
| `XMLModelProvider/.git/objects/e5/de71a771e5ccecf437a9bb8b6d1b9592a5e4fd` | Metadatos Git | 788 | — | No |
| `XMLModelProvider/.git/objects/e6/3d8faa64ccf989044df92f1000058b4a559453` | Metadatos Git | 197 | — | No |
| `XMLModelProvider/.git/objects/e6/a7012fbe4ea2048cd905182ce52f402e194c6f` | Metadatos Git | 13042 | — | No |
| `XMLModelProvider/.git/objects/e7/386bab0791884b7608bec07d001818617d8573` | Metadatos Git | 5106 | — | No |
| `XMLModelProvider/.git/objects/e8/5e046236c727710aaccd719743c68f83486186` | Metadatos Git | 10464 | — | No |
| `XMLModelProvider/.git/objects/e8/8e70b7e6055eb7d545ffa1744bd7cee5b9c4dd` | Metadatos Git | 227 | — | No |
| `XMLModelProvider/.git/objects/e8/cdd2844501f8917838797fcbfd5dc9b2b019ec` | Metadatos Git | 451 | — | No |
| `XMLModelProvider/.git/objects/e8/e5e34c94b87b04dd149a81029319115e1ade1d` | Metadatos Git | 470 | — | No |
| `XMLModelProvider/.git/objects/e8/fe1953849cb8a46a8d9c260f6715b3251f58a8` | Metadatos Git | 12046 | — | No |
| `XMLModelProvider/.git/objects/e9/b5a870107505c77581c0f76c331360acf5d9fb` | Metadatos Git | 9719 | — | No |
| `XMLModelProvider/.git/objects/e9/c36b84e50b9ddc50503d4d72b289be852077ff` | Metadatos Git | 86831 | — | No |
| `XMLModelProvider/.git/objects/e9/cd9061b7dc218b523c5b5b2333494133d3547b` | Metadatos Git | 7270 | — | No |
| `XMLModelProvider/.git/objects/ea/353b2118fd2146225fb2d10cee5626c60f09fb` | Metadatos Git | 475 | — | No |
| `XMLModelProvider/.git/objects/ea/569eecd0ad46ebdf873fa5a4d3a986e43cd00b` | Metadatos Git | 83 | — | No |
| `XMLModelProvider/.git/objects/ea/9f5ae1fa6aad9e29c7691b245775163e30af82` | Metadatos Git | 237 | — | No |
| `XMLModelProvider/.git/objects/ea/ae5f77d66af7e6cfb2058919201d6a6d16d03e` | Metadatos Git | 49 | — | No |
| `XMLModelProvider/.git/objects/eb/378b14a3d86bf9810f8edec1fc043e5e8c024e` | Metadatos Git | 190 | — | No |
| `XMLModelProvider/.git/objects/eb/37cb97045028e15bb415b132083337d3ba73f9` | Metadatos Git | 184 | — | No |
| `XMLModelProvider/.git/objects/eb/456c36ed8a323d17234a5886346081075d59ac` | Metadatos Git | 6027 | — | No |
| `XMLModelProvider/.git/objects/eb/47c5a3267fb4f4a38f88d4274ccb12e692877f` | Metadatos Git | 9958 | — | No |
| `XMLModelProvider/.git/objects/eb/488e60874f602bd796b60a78aac525ee5f15af` | Metadatos Git | 6391 | — | No |
| `XMLModelProvider/.git/objects/eb/9cce526afabfc5a40cdd04866e8b8316c3916c` | Metadatos Git | 71 | — | No |
| `XMLModelProvider/.git/objects/eb/a4fde566e2baf261514791a8b8f57e3326a17e` | Metadatos Git | 4479 | — | No |
| `XMLModelProvider/.git/objects/ec/020dd259dcf888b50de3c18fbbad04645ae5b8` | Metadatos Git | 47 | — | No |
| `XMLModelProvider/.git/objects/ec/40041dcf50613ecfd5e7283c65c12c2cf12db9` | Metadatos Git | 37095 | — | No |
| `XMLModelProvider/.git/objects/ec/9e390ea74951cf2b32e2e280319131bbdf5e8f` | Metadatos Git | 11145 | — | No |
| `XMLModelProvider/.git/objects/ec/e05af2ed1b0ec18924d3bed48c9726be2cacff` | Metadatos Git | 812 | — | No |
| `XMLModelProvider/.git/objects/ed/42e814e2cf64118b9b17bf6b21ee2631be13b7` | Metadatos Git | 14818 | — | No |
| `XMLModelProvider/.git/objects/ed/8f04331f09834bdaf3c48eef366d3892742f9e` | Metadatos Git | 227 | — | No |
| `XMLModelProvider/.git/objects/ee/181bfbbfe711c745f5d5d4b41204b6f0209119` | Metadatos Git | 56 | — | No |
| `XMLModelProvider/.git/objects/ee/45e80275ab3caac25f37ff5e453a7e59f63b15` | Metadatos Git | 83 | — | No |
| `XMLModelProvider/.git/objects/ee/7201a7dd36cacfd85468e00d66d07b1d84ce0c` | Metadatos Git | 9916 | — | No |
| `XMLModelProvider/.git/objects/ee/d28d8e0525e945b0a40ec5e73e856833c2e66a` | Metadatos Git | 9519 | — | No |
| `XMLModelProvider/.git/objects/ef/9c38796f0136b0afb7db579b1f1ec1722ca411` | Metadatos Git | 485 | — | No |
| `XMLModelProvider/.git/objects/f0/d181431035112ba3313962b248f0679cb09522` | Metadatos Git | 452 | — | No |
| `XMLModelProvider/.git/objects/f0/e6da1d31cecf0566c8662dd7c07190eda81490` | Metadatos Git | 452 | — | No |
| `XMLModelProvider/.git/objects/f0/e875f0081ea4f87cbc133ab70a789abbc90061` | Metadatos Git | 179 | — | No |
| `XMLModelProvider/.git/objects/f1/383dbc0bc5688a1a0511d98688fa17d3063fec` | Metadatos Git | 6487 | — | No |
| `XMLModelProvider/.git/objects/f1/9b99914c1127b7b359048c81434cfcb1629a42` | Metadatos Git | 1149 | — | No |
| `XMLModelProvider/.git/objects/f2/49014dbf9715420e56a10607dad1275ead5be5` | Metadatos Git | 4926 | — | No |
| `XMLModelProvider/.git/objects/f2/b365674927faff6d4ac3b73db3e37cb471c1a7` | Metadatos Git | 227 | — | No |
| `XMLModelProvider/.git/objects/f3/1dff2cf730aa1777f8bd9dc55e26397cb9d3cd` | Metadatos Git | 176 | — | No |
| `XMLModelProvider/.git/objects/f3/454b5f3870b8d122335645591a1460f4e994e3` | Metadatos Git | 178 | — | No |
| `XMLModelProvider/.git/objects/f3/4fd1c6394a2bd622c9a997c801efc731bffd44` | Metadatos Git | 452 | — | No |
| `XMLModelProvider/.git/objects/f3/5ff3c0ebce45fd70240916d51b683672afd9bb` | Metadatos Git | 170 | — | No |
| `XMLModelProvider/.git/objects/f3/8be3ebfd8a63f6bd848c8ec95d81df16dd0a70` | Metadatos Git | 18887 | — | No |
| `XMLModelProvider/.git/objects/f3/96db79d620b9fa00570258f6bddc072ba667b2` | Metadatos Git | 1150 | — | No |
| `XMLModelProvider/.git/objects/f3/c66cc0f7b7b40a4226053816a63bd872cb34ec` | Metadatos Git | 442 | — | No |
| `XMLModelProvider/.git/objects/f3/cc0dcdb39317ad931d69963214ddc3c5939a7b` | Metadatos Git | 3589 | — | No |
| `XMLModelProvider/.git/objects/f3/ea12220c2ceeb0a23bf29b51b645fdeb1f7939` | Metadatos Git | 56 | — | No |
| `XMLModelProvider/.git/objects/f4/b99f8c704ec2969009de4921ce418f851be685` | Metadatos Git | 83 | — | No |
| `XMLModelProvider/.git/objects/f4/beba162bbd0a90ad6d188488afd6c60c2bb4bc` | Metadatos Git | 329 | — | No |
| `XMLModelProvider/.git/objects/f4/e938be54744fec68d0b04b8626981ad4b52078` | Metadatos Git | 55 | — | No |
| `XMLModelProvider/.git/objects/f4/edfe27d4fe8daa0d02cf42caf088cb7d036491` | Metadatos Git | 55 | — | No |
| `XMLModelProvider/.git/objects/f4/f0c2e42660ecc42fbb5d8eded137f6a63b8bb3` | Metadatos Git | 186 | — | No |
| `XMLModelProvider/.git/objects/f5/8fdb2a0dfea072bd0aa67a64e8b8987172e637` | Metadatos Git | 49 | — | No |
| `XMLModelProvider/.git/objects/f6/6e44dbde05835c5d947d7f83cdbb71be5460de` | Metadatos Git | 5520 | — | No |
| `XMLModelProvider/.git/objects/f6/82867fdd6bdbaf90e1617963cb70ce15e56ab2` | Metadatos Git | 7271 | — | No |
| `XMLModelProvider/.git/objects/f6/a69c4e3554007f152bdc60d4f8776a99ab2cc5` | Metadatos Git | 83 | — | No |
| `XMLModelProvider/.git/objects/f6/f28ce0091e80e35fa5c0ef66a284456c4f8f49` | Metadatos Git | 1406 | — | No |
| `XMLModelProvider/.git/objects/f8/46ef24f4dcc193601e9b582a8623e23bbf8543` | Metadatos Git | 1150 | — | No |
| `XMLModelProvider/.git/objects/f8/da962cf247202bed601926ebdd82a55da007ff` | Metadatos Git | 11137 | — | No |
| `XMLModelProvider/.git/objects/f9/7350c262e0e28485b6664a0e5a5a09bd4c1425` | Metadatos Git | 1150 | — | No |
| `XMLModelProvider/.git/objects/f9/bf0024e588855f56333906123a1d5a001a95cf` | Metadatos Git | 880 | — | No |
| `XMLModelProvider/.git/objects/f9/d7bcc83357ed900f3220799ce92b2ad21c8e92` | Metadatos Git | 8061 | — | No |
| `XMLModelProvider/.git/objects/f9/eec15969261df8af816d1a2cf0f7bd6951fad4` | Metadatos Git | 398 | — | No |
| `XMLModelProvider/.git/objects/fa/3beb5c0d31dd12510fc63ceb9c8b679ef20353` | Metadatos Git | 147 | — | No |
| `XMLModelProvider/.git/objects/fa/76e678a4ecfcb70855440a8236e63026fceec5` | Metadatos Git | 1149 | — | No |
| `XMLModelProvider/.git/objects/fa/fe5086c1f66054b3bebb392acd6b2d8cddc4f8` | Metadatos Git | 56 | — | No |
| `XMLModelProvider/.git/objects/fb/0f5ef3da09b2e0f1332b283722289b2a25fe55` | Metadatos Git | 1149 | — | No |
| `XMLModelProvider/.git/objects/fb/6096166a83108a71769175decdae52abe85c1b` | Metadatos Git | 182 | — | No |
| `XMLModelProvider/.git/objects/fc/11caa8029d847bf45398f9c5eb08bcacda5770` | Metadatos Git | 205 | — | No |
| `XMLModelProvider/.git/objects/fc/378fd8112178e828b6c78894dbf55770431409` | Metadatos Git | 3724 | — | No |
| `XMLModelProvider/.git/objects/fc/60aa569de44a37368ed5b79f34462cfcd9d407` | Metadatos Git | 146 | — | No |
| `XMLModelProvider/.git/objects/fc/c8fff1075273d70faddc00260c1e573e0a1acb` | Metadatos Git | 7051 | — | No |
| `XMLModelProvider/.git/objects/fc/cc4de8062e9916a72480073c6fc7c54636aec3` | Metadatos Git | 1150 | — | No |
| `XMLModelProvider/.git/objects/fd/4dc0b0c2e1ed6cf5dc5761767311e09213bb12` | Metadatos Git | 486 | — | No |
| `XMLModelProvider/.git/objects/fd/ed9f15830f5e8e98f1111fd89323d30412aeaf` | Metadatos Git | 204 | — | No |
| `XMLModelProvider/.git/objects/fe/5080af880243785756832c0356145f229025a7` | Metadatos Git | 47 | — | No |
| `XMLModelProvider/.git/objects/ff/52cf63c172a51ac6d7a4fdd9d4b01b8ed894bd` | Metadatos Git | 812 | — | No |
| `XMLModelProvider/.git/objects/ff/f02b5551dab8096eeb93dca40dbc751f877592` | Metadatos Git | 539 | — | No |
| `XMLModelProvider/.git/objects/pack/pack-8a1f5724228eba9c14c1e706e7850110896560e0.idx` | Metadatos Git | 410180 | — | No |
| `XMLModelProvider/.git/objects/pack/pack-8a1f5724228eba9c14c1e706e7850110896560e0.pack` | Metadatos Git | 385496576 | — | No |
| `XMLModelProvider/.git/objects/pack/pack-8a1f5724228eba9c14c1e706e7850110896560e0.rev` | Metadatos Git | 58496 | — | No |
| `XMLModelProvider/.git/objects/pack/pack-be876d848f2c83919cbb57f3f5bb18eb771cb094.idx` | Metadatos Git | 38592 | — | No |
| `XMLModelProvider/.git/objects/pack/pack-be876d848f2c83919cbb57f3f5bb18eb771cb094.pack` | Metadatos Git | 29978799 | — | No |
| `XMLModelProvider/.git/objects/pack/pack-be876d848f2c83919cbb57f3f5bb18eb771cb094.rev` | Metadatos Git | 5412 | — | No |
| `XMLModelProvider/.git/ORIG_HEAD` | Metadatos Git | 41 | — | No |
| `XMLModelProvider/.git/packed-refs` | Metadatos Git | 114 | — | No |
| `XMLModelProvider/.git/refs/heads/master` | Metadatos Git | 41 | — | No |
| `XMLModelProvider/.git/refs/heads/wip/local-changes-20261001` | Metadatos Git | 41 | — | No |
| `XMLModelProvider/.git/refs/remotes/origin/HEAD` | Metadatos Git | 32 | — | No |
| `XMLModelProvider/.git/refs/remotes/origin/master` | Metadatos Git | 41 | — | No |
| `XMLModelProvider/.git/refs/remotes/origin/wip/local-changes-20261001` | Metadatos Git | 41 | — | No |
| `XMLModelProvider/.git/refs/stash` | Metadatos Git | 41 | — | No |
| `XMLModelProvider/.git/shallow` | Metadatos Git | 41 | — | No |
| `XMLModelProvider/.gitignore` | Distribución activa/configuración/documentación | 212 | — | Sí |
| `XMLModelProvider/agent.md` | Distribución activa/configuración/documentación | 11025 | 178 | Sí |
| `XMLModelProvider/AGENTS.md` | Distribución activa/configuración/documentación | 928 | 17 | Sí |
| `XMLModelProvider/backup/aula-20261030-160620/01-antes-cambios-recientes.zip` | Respaldo/diagnóstico histórico | 567596 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/01-antes-cambios-recientes/manifest.json` | Respaldo/diagnóstico histórico | 6311 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/01-antes-cambios-recientes/Templates/PageTemplates/Chess/ChessBattle/Assets/Sounds/create-game-accept-alt.ogg` | Respaldo/diagnóstico histórico | 14339 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/01-antes-cambios-recientes/Templates/PageTemplates/Chess/ChessBattle/Assets/Sounds/create-game-accept-battle.wav` | Respaldo/diagnóstico histórico | 96814 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/01-antes-cambios-recientes/Templates/PageTemplates/Chess/ChessBattle/Assets/Sounds/create-game-accept.ogg` | Respaldo/diagnóstico histórico | 12225 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/01-antes-cambios-recientes/Templates/PageTemplates/Chess/ChessBattle/Assets/Sounds/create-game-cancel-alt.wav` | Respaldo/diagnóstico histórico | 13134 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/01-antes-cambios-recientes/Templates/PageTemplates/Chess/ChessBattle/Assets/Sounds/create-game-cancel-battle.wav` | Respaldo/diagnóstico histórico | 8142 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/01-antes-cambios-recientes/Templates/PageTemplates/Chess/ChessBattle/Assets/Sounds/create-game-cancel.wav` | Respaldo/diagnóstico histórico | 6094 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/01-antes-cambios-recientes/Templates/PageTemplates/Chess/ChessBattle/ChessBattle.css` | Respaldo/diagnóstico histórico | 452282 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/01-antes-cambios-recientes/Templates/PageTemplates/Chess/ChessBattle/ChessBattle.js` | Respaldo/diagnóstico histórico | 550977 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/01-antes-cambios-recientes/Templates/PageTemplates/Chess/ChessBattle/ChessBattle.less` | Respaldo/diagnóstico histórico | 473690 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/01-antes-cambios-recientes/Templates/PageTemplates/Chess/ChessBattle/ChessBattle.min.css` | Respaldo/diagnóstico histórico | 360309 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/01-antes-cambios-recientes/Templates/PageTemplates/Chess/ChessBattle/ChessSpectator.js` | Respaldo/diagnóstico histórico | 1351 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/01-antes-cambios-recientes/Templates/PageTemplates/ChessBattle.xml` | Respaldo/diagnóstico histórico | 28709 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/01-antes-cambios-recientes/Templates/PageTemplates/LMSCourse.xml` | Respaldo/diagnóstico histórico | 30062 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/01-antes-cambios-recientes/Templates/PageTemplates/LMSCourse/common.js` | Respaldo/diagnóstico histórico | 44678 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/01-antes-cambios-recientes/Templates/PageTemplates/LMSCourse/common.V18.js` | Respaldo/diagnóstico histórico | 6646 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/01-antes-cambios-recientes/Templates/PageTemplates/LMSCourse/common.V8.js` | Respaldo/diagnóstico histórico | 3438 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/01-antes-cambios-recientes/Templates/PageTemplates/LMSCourse/images/raise.png` | Respaldo/diagnóstico histórico | 30410 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/01-antes-cambios-recientes/Templates/PageTemplates/LMSCourse/images/Winner.png` | Respaldo/diagnóstico histórico | 58210 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/01-antes-cambios-recientes/Templates/PageTemplates/LMSCourse/script.js` | Respaldo/diagnóstico histórico | 382618 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/01-antes-cambios-recientes/Templates/PageTemplates/LMSCourse/script.V18.js` | Respaldo/diagnóstico histórico | 31062 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/01-antes-cambios-recientes/Templates/PageTemplates/LMSCourse/script.V8.js` | Respaldo/diagnóstico histórico | 15290 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/01-antes-cambios-recientes/Templates/PageTemplates/LMSCourse/styles.css` | Respaldo/diagnóstico histórico | 51569 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/01-antes-cambios-recientes/Templates/PageTemplates/LMSCourse/styles.less` | Respaldo/diagnóstico histórico | 41992 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/01-antes-cambios-recientes/Templates/PageTemplates/LMSCourse/styles.min.css` | Respaldo/diagnóstico histórico | 34679 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/01-antes-cambios-recientes/Templates/PageTemplates/LMSCourse/styles.V18.css` | Respaldo/diagnóstico histórico | 14479 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/01-antes-cambios-recientes/Templates/PageTemplates/LMSCourse/styles.V8.css` | Respaldo/diagnóstico histórico | 10862 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/02-antes-ultima-correccion.zip` | Respaldo/diagnóstico histórico | 572400 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/02-antes-ultima-correccion/manifest.json` | Respaldo/diagnóstico histórico | 6536 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/02-antes-ultima-correccion/Templates/PageTemplates/Chess/ChessBattle/Assets/Sounds/create-game-accept-alt.ogg` | Respaldo/diagnóstico histórico | 14339 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/02-antes-ultima-correccion/Templates/PageTemplates/Chess/ChessBattle/Assets/Sounds/create-game-accept-battle.wav` | Respaldo/diagnóstico histórico | 96814 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/02-antes-ultima-correccion/Templates/PageTemplates/Chess/ChessBattle/Assets/Sounds/create-game-accept.ogg` | Respaldo/diagnóstico histórico | 12225 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/02-antes-ultima-correccion/Templates/PageTemplates/Chess/ChessBattle/Assets/Sounds/create-game-cancel-alt.wav` | Respaldo/diagnóstico histórico | 13134 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/02-antes-ultima-correccion/Templates/PageTemplates/Chess/ChessBattle/Assets/Sounds/create-game-cancel-battle.wav` | Respaldo/diagnóstico histórico | 8142 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/02-antes-ultima-correccion/Templates/PageTemplates/Chess/ChessBattle/Assets/Sounds/create-game-cancel.wav` | Respaldo/diagnóstico histórico | 6094 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/02-antes-ultima-correccion/Templates/PageTemplates/Chess/ChessBattle/ChessBattle.css` | Respaldo/diagnóstico histórico | 452282 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/02-antes-ultima-correccion/Templates/PageTemplates/Chess/ChessBattle/ChessBattle.js` | Respaldo/diagnóstico histórico | 552026 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/02-antes-ultima-correccion/Templates/PageTemplates/Chess/ChessBattle/ChessBattle.less` | Respaldo/diagnóstico histórico | 473690 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/02-antes-ultima-correccion/Templates/PageTemplates/Chess/ChessBattle/ChessBattle.min.css` | Respaldo/diagnóstico histórico | 360309 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/02-antes-ultima-correccion/Templates/PageTemplates/Chess/ChessBattle/ChessSpectator.js` | Respaldo/diagnóstico histórico | 1351 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/02-antes-ultima-correccion/Templates/PageTemplates/ChessBattle.xml` | Respaldo/diagnóstico histórico | 28709 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/02-antes-ultima-correccion/Templates/PageTemplates/LMSCourse.xml` | Respaldo/diagnóstico histórico | 30629 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/02-antes-ultima-correccion/Templates/PageTemplates/LMSCourse/ChatSync.js` | Respaldo/diagnóstico histórico | 5636 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/02-antes-ultima-correccion/Templates/PageTemplates/LMSCourse/common.js` | Respaldo/diagnóstico histórico | 49825 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/02-antes-ultima-correccion/Templates/PageTemplates/LMSCourse/common.V18.js` | Respaldo/diagnóstico histórico | 6646 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/02-antes-ultima-correccion/Templates/PageTemplates/LMSCourse/common.V8.js` | Respaldo/diagnóstico histórico | 3438 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/02-antes-ultima-correccion/Templates/PageTemplates/LMSCourse/images/raise.png` | Respaldo/diagnóstico histórico | 30410 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/02-antes-ultima-correccion/Templates/PageTemplates/LMSCourse/images/Winner.png` | Respaldo/diagnóstico histórico | 58210 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/02-antes-ultima-correccion/Templates/PageTemplates/LMSCourse/script.js` | Respaldo/diagnóstico histórico | 388348 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/02-antes-ultima-correccion/Templates/PageTemplates/LMSCourse/script.V18.js` | Respaldo/diagnóstico histórico | 31062 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/02-antes-ultima-correccion/Templates/PageTemplates/LMSCourse/script.V8.js` | Respaldo/diagnóstico histórico | 15290 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/02-antes-ultima-correccion/Templates/PageTemplates/LMSCourse/styles.css` | Respaldo/diagnóstico histórico | 51569 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/02-antes-ultima-correccion/Templates/PageTemplates/LMSCourse/styles.less` | Respaldo/diagnóstico histórico | 41992 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/02-antes-ultima-correccion/Templates/PageTemplates/LMSCourse/styles.min.css` | Respaldo/diagnóstico histórico | 34679 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/02-antes-ultima-correccion/Templates/PageTemplates/LMSCourse/styles.V18.css` | Respaldo/diagnóstico histórico | 14479 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/02-antes-ultima-correccion/Templates/PageTemplates/LMSCourse/styles.V8.css` | Respaldo/diagnóstico histórico | 10862 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/03-local-actual-con-correccion/manifest.json` | Respaldo/diagnóstico histórico | 5270 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/03-local-actual-con-correccion/Templates/PageTemplates/Chess/ChessBattle/Assets/Sounds/create-game-accept-alt.ogg` | Respaldo/diagnóstico histórico | 14339 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/03-local-actual-con-correccion/Templates/PageTemplates/Chess/ChessBattle/Assets/Sounds/create-game-accept-battle.wav` | Respaldo/diagnóstico histórico | 96814 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/03-local-actual-con-correccion/Templates/PageTemplates/Chess/ChessBattle/Assets/Sounds/create-game-accept.ogg` | Respaldo/diagnóstico histórico | 12225 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/03-local-actual-con-correccion/Templates/PageTemplates/Chess/ChessBattle/Assets/Sounds/create-game-cancel-alt.wav` | Respaldo/diagnóstico histórico | 13134 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/03-local-actual-con-correccion/Templates/PageTemplates/Chess/ChessBattle/Assets/Sounds/create-game-cancel-battle.wav` | Respaldo/diagnóstico histórico | 8142 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/03-local-actual-con-correccion/Templates/PageTemplates/Chess/ChessBattle/Assets/Sounds/create-game-cancel.wav` | Respaldo/diagnóstico histórico | 6094 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/03-local-actual-con-correccion/Templates/PageTemplates/Chess/ChessBattle/ChessBattle.css` | Respaldo/diagnóstico histórico | 452282 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/03-local-actual-con-correccion/Templates/PageTemplates/Chess/ChessBattle/ChessBattle.js` | Respaldo/diagnóstico histórico | 552026 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/03-local-actual-con-correccion/Templates/PageTemplates/Chess/ChessBattle/ChessBattle.less` | Respaldo/diagnóstico histórico | 473690 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/03-local-actual-con-correccion/Templates/PageTemplates/Chess/ChessBattle/ChessBattle.min.css` | Respaldo/diagnóstico histórico | 360309 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/03-local-actual-con-correccion/Templates/PageTemplates/Chess/ChessBattle/ChessSpectator.js` | Respaldo/diagnóstico histórico | 1351 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/03-local-actual-con-correccion/Templates/PageTemplates/ChessBattle.xml` | Respaldo/diagnóstico histórico | 28709 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/03-local-actual-con-correccion/Templates/PageTemplates/LMSCourse.xml` | Respaldo/diagnóstico histórico | 30629 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/03-local-actual-con-correccion/Templates/PageTemplates/LMSCourse/ChatSync.js` | Respaldo/diagnóstico histórico | 5506 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/03-local-actual-con-correccion/Templates/PageTemplates/LMSCourse/common._V_NC155323.js` | Respaldo/diagnóstico histórico | 53761 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/03-local-actual-con-correccion/Templates/PageTemplates/LMSCourse/common.js` | Respaldo/diagnóstico histórico | 53761 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/03-local-actual-con-correccion/Templates/PageTemplates/LMSCourse/common.V18.js` | Respaldo/diagnóstico histórico | 6646 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/03-local-actual-con-correccion/Templates/PageTemplates/LMSCourse/common.V8.js` | Respaldo/diagnóstico histórico | 3438 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/03-local-actual-con-correccion/Templates/PageTemplates/LMSCourse/images/raise.png` | Respaldo/diagnóstico histórico | 30410 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/03-local-actual-con-correccion/Templates/PageTemplates/LMSCourse/images/Winner.png` | Respaldo/diagnóstico histórico | 58210 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/03-local-actual-con-correccion/Templates/PageTemplates/LMSCourse/script.js` | Respaldo/diagnóstico histórico | 394343 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/03-local-actual-con-correccion/Templates/PageTemplates/LMSCourse/script.V18.js` | Respaldo/diagnóstico histórico | 31062 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/03-local-actual-con-correccion/Templates/PageTemplates/LMSCourse/script.V8.js` | Respaldo/diagnóstico histórico | 15290 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/03-local-actual-con-correccion/Templates/PageTemplates/LMSCourse/styles._V_NC155323.css` | Respaldo/diagnóstico histórico | 51569 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/03-local-actual-con-correccion/Templates/PageTemplates/LMSCourse/styles.css` | Respaldo/diagnóstico histórico | 51569 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/03-local-actual-con-correccion/Templates/PageTemplates/LMSCourse/styles.less` | Respaldo/diagnóstico histórico | 41992 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/03-local-actual-con-correccion/Templates/PageTemplates/LMSCourse/styles.min.css` | Respaldo/diagnóstico histórico | 34679 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/03-local-actual-con-correccion/Templates/PageTemplates/LMSCourse/styles.V18.css` | Respaldo/diagnóstico histórico | 14479 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/03-local-actual-con-correccion/Templates/PageTemplates/LMSCourse/styles.V8.css` | Respaldo/diagnóstico histórico | 10862 | — | No |
| `XMLModelProvider/backup/aula-20261030-160620/manifest.json` | Respaldo/diagnóstico histórico | 679 | — | No |
| `XMLModelProvider/backup/diagnostico-doble-backoffice-20261030/eventos-main.json` | Respaldo/diagnóstico histórico | 241 | — | No |
| `XMLModelProvider/backup/diagnostico-doble-backoffice-20261030/index.html` | Respaldo/diagnóstico histórico | 1216 | — | No |
| `XMLModelProvider/backup/grillas-scroll-20261030-191311/Scheme3.xml` | Respaldo/diagnóstico histórico | 27053 | — | No |
| `XMLModelProvider/docs/agent-context/01-project-map.md` | Distribución activa/configuración/documentación | 4068 | 75 | Sí |
| `XMLModelProvider/docs/agent-context/02-working-rules.md` | Distribución activa/configuración/documentación | 6143 | 105 | Sí |
| `XMLModelProvider/docs/agent-context/03-database-and-versioning.md` | Distribución activa/configuración/documentación | 12403 | 250 | Sí |
| `XMLModelProvider/docs/agent-context/04-chessbattle.md` | Distribución activa/configuración/documentación | 10324 | 172 | Sí |
| `XMLModelProvider/docs/agent-context/05-matchmaking-rtc-rematch.md` | Distribución activa/configuración/documentación | 3724 | 90 | Sí |
| `XMLModelProvider/docs/agent-context/06-analysis-and-stockfish.md` | Distribución activa/configuración/documentación | 12259 | 217 | Sí |
| `XMLModelProvider/docs/agent-context/07-classroom.md` | Distribución activa/configuración/documentación | 28189 | 431 | Sí |
| `XMLModelProvider/docs/agent-context/08-profile-academies-and-elo.md` | Distribución activa/configuración/documentación | 6651 | 135 | Sí |
| `XMLModelProvider/docs/agent-context/09-implemented-history.md` | Distribución activa/configuración/documentación | 28847 | 446 | Sí |
| `XMLModelProvider/docs/agent-context/10-test-playbook.md` | Distribución activa/configuración/documentación | 21691 | 339 | Sí |
| `XMLModelProvider/docs/agent-context/11-current-roadmap.md` | Distribución activa/configuración/documentación | 35362 | 600 | Sí |
| `XMLModelProvider/Environments.xml` | Distribución activa/configuración/documentación | 185 | 4 | Sí |
| `XMLModelProvider/EvolverConfig.xml` | Distribución activa/configuración/documentación | 5207 | 104 | Sí |
| `XMLModelProvider/PythonChessAnalysisTest/.gitignore` | Distribución activa/configuración/documentación | 34 | — | Sí |
| `XMLModelProvider/PythonChessAnalysisTest/app.py` | Distribución activa/configuración/documentación | 10003 | 298 | Sí |
| `XMLModelProvider/PythonChessAnalysisTest/README.md` | Distribución activa/configuración/documentación | 1767 | 45 | Sí |
| `XMLModelProvider/PythonChessAnalysisTest/requirements.txt` | Distribución activa/configuración/documentación | 23 | 2 | Sí |
| `XMLModelProvider/PythonChessAnalysisTest/run.ps1` | Distribución activa/configuración/documentación | 318 | 14 | Sí |
| `XMLModelProvider/PythonChessAnalysisTest/setup.ps1` | Distribución activa/configuración/documentación | 1514 | 42 | Sí |
| `XMLModelProvider/PythonChessAnalysisTest/static/app.js` | Distribución activa/configuración/documentación | 5168 | 125 | Sí |
| `XMLModelProvider/PythonChessAnalysisTest/static/index.html` | Distribución activa/configuración/documentación | 3069 | 64 | Sí |
| `XMLModelProvider/Resources/Strings/Labels_english.xml` | Distribución activa/configuración/documentación | 2309 | 48 | Sí |
| `XMLModelProvider/Resources/Strings/Labels.xml` | Distribución activa/configuración/documentación | 3232 | 63 | Sí |
| `XMLModelProvider/Tasks/Tasks.xml` | Distribución activa/configuración/documentación | 726 | 25 | Sí |
| `XMLModelProvider/Templates/App/PwdRecoveryMail.html` | Distribución activa/configuración/documentación | 854 | 15 | Sí |
| `XMLModelProvider/Templates/DynamicReports/Basic.rdlc` | Distribución activa/configuración/documentación | 235424 | — | Sí |
| `XMLModelProvider/Templates/DynamicReports/Default.rdlc` | Distribución activa/configuración/documentación | 235426 | — | Sí |
| `XMLModelProvider/Templates/Environments/Generic/Generic.xml` | Distribución activa/configuración/documentación | 699 | 25 | Sí |
| `XMLModelProvider/Templates/Environments/Generic/Menu/MenuStruct.xml` | Distribución activa/configuración/documentación | 2245 | 45 | Sí |
| `XMLModelProvider/Templates/Environments/Generic/Resources/DataExporter/Templates.xml` | Distribución activa/configuración/documentación | 69 | 3 | Sí |
| `XMLModelProvider/Templates/Environments/Generic/Resources/Messages/Messages.xml` | Distribución activa/configuración/documentación | 422 | 16 | Sí |
| `XMLModelProvider/Templates/Environments/Generic/Resources/Messages/Segments/Fin.txt` | Distribución activa/configuración/documentación | 282 | 10 | Sí |
| `XMLModelProvider/Templates/Environments/Generic/Resources/Messages/Segments/Inicio.txt` | Distribución activa/configuración/documentación | 350 | 17 | Sí |
| `XMLModelProvider/Templates/Environments/Generic/Resources/Messages/Segments/Styles.txt` | Distribución activa/configuración/documentación | 1047 | 43 | Sí |
| `XMLModelProvider/Templates/Environments/Generic/Tables/CabTipo.xml` | Distribución activa/configuración/documentación | 7561 | 198 | Sí |
| `XMLModelProvider/Templates/Environments/Generic/Tables/DetTipo.xml` | Distribución activa/configuración/documentación | 8708 | 235 | Sí |
| `XMLModelProvider/Templates/Environments/Generic/Tables/EVOError.xml` | Distribución activa/configuración/documentación | 12095 | 328 | Sí |
| `XMLModelProvider/Templates/Environments/Generic/Tables/XTAccesos.xml` | Distribución activa/configuración/documentación | 4262 | 122 | Sí |
| `XMLModelProvider/Templates/Environments/Generic/Tables/XTPermisos.xml` | Distribución activa/configuración/documentación | 9720 | 243 | Sí |
| `XMLModelProvider/Templates/Environments/Generic/Tables/XTRoles.xml` | Distribución activa/configuración/documentación | 5861 | 150 | Sí |
| `XMLModelProvider/Templates/Environments/Generic/Tables/XTUsuarioExterno.xml` | Distribución activa/configuración/documentación | 4473 | 136 | Sí |
| `XMLModelProvider/Templates/Environments/Generic/Tables/XTUsuarioRol.xml` | Distribución activa/configuración/documentación | 3853 | 114 | Sí |
| `XMLModelProvider/Templates/Environments/Generic/Tables/XTUsuarios.xml` | Distribución activa/configuración/documentación | 13068 | 355 | Sí |
| `XMLModelProvider/Templates/MenuBase.xml` | Distribución activa/configuración/documentación | 2148 | 47 | Sí |
| `XMLModelProvider/Templates/PageTemplates/.gitignore` | Distribución activa/configuración/documentación | 151 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Assets/icons/default-avatar.png` | Distribución activa/configuración/documentación | 311504 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Assets/icons/icon-follower.png` | Distribución activa/configuración/documentación | 1028 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Assets/icons/icon-user.png` | Distribución activa/configuración/documentación | 509 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Assets/icons/icon-view.png` | Distribución activa/configuración/documentación | 814 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessAcademia/ChessAcademia._V_NC110002.css` | Distribución activa/configuración/documentación | 28868 | 1280 | No |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessAcademia/ChessAcademia._V_NC110002.js` | Distribución activa/configuración/documentación | 3012 | 110 | No |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessAcademia/ChessAcademia.css` | Distribución activa/configuración/documentación | 28868 | 1280 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessAcademia/ChessAcademia.js` | Distribución activa/configuración/documentación | 3012 | 110 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessAcademia/ChessAcademia.less` | Distribución activa/configuración/documentación | 35327 | 1580 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessAcademia/ChessAcademia.min.css` | Distribución activa/configuración/documentación | 22589 | 4 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBattle/Assets/Sounds/create-game-accept-alt.ogg` | Distribución activa/configuración/documentación | 14339 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBattle/Assets/Sounds/create-game-accept-battle.wav` | Distribución activa/configuración/documentación | 96814 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBattle/Assets/Sounds/create-game-accept.ogg` | Distribución activa/configuración/documentación | 12225 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBattle/Assets/Sounds/create-game-cancel-alt.wav` | Distribución activa/configuración/documentación | 13134 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBattle/Assets/Sounds/create-game-cancel-battle.wav` | Distribución activa/configuración/documentación | 8142 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBattle/Assets/Sounds/create-game-cancel.wav` | Distribución activa/configuración/documentación | 6094 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBattle/ChessBattle.css` | Distribución activa/configuración/documentación | 452282 | 13514 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBattle/ChessBattle.js` | Distribución activa/configuración/documentación | 552026 | 13913 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBattle/ChessBattle.less` | Distribución activa/configuración/documentación | 473690 | 14085 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBattle/ChessBattle.min.css` | Distribución activa/configuración/documentación | 360309 | 8 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBattle/ChessSpectator.js` | Distribución activa/configuración/documentación | 1351 | 37 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Assets/candidate.png` | Distribución activa/configuración/documentación | 10445 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Assets/candidate2.png` | Distribución activa/configuración/documentación | 24773 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Assets/cross2.png` | Distribución activa/configuración/documentación | 11293 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Assets/cross3.png` | Distribución activa/configuración/documentación | 24180 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Board.css` | Distribución activa/configuración/documentación | 30786 | 1183 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Board.js` | Distribución activa/configuración/documentación | 394050 | 9481 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Board.less` | Distribución activa/configuración/documentación | 31181 | 1068 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Board.min.css` | Distribución activa/configuración/documentación | 22883 | 1 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/BoardConfig.js` | Distribución activa/configuración/documentación | 2360 | 85 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/BoardThemes/Grass/Bg/GrassBoard.webp` | Distribución activa/configuración/documentación | 187084 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/BoardThemes/Sand/Bg/SandBoard.jpg` | Distribución activa/configuración/documentación | 459056 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/BoardThemes/Snow/Bg/snow1.jpg` | Distribución activa/configuración/documentación | 60310 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/BorderThemes/Desert/bg/desert1.png` | Distribución activa/configuración/documentación | 2373581 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/BorderThemes/Forest/bg/forest1.png` | Distribución activa/configuración/documentación | 2760712 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/BorderThemes/Ice/bg/ice1.png` | Distribución activa/configuración/documentación | 2511213 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/BorderThemes/Mountains/Bg/BorderMountains.png` | Distribución activa/configuración/documentación | 6452562 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/CUtils.js` | Distribución activa/configuración/documentación | 16639 | 483 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Global.js` | Distribución activa/configuración/documentación | 2181 | 90 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Messages.js` | Distribución activa/configuración/documentación | 18858 | 547 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Piece.js` | Distribución activa/configuración/documentación | 51846 | 1271 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/PieceThemes/Classic/black/Bishop/Bishop.png` | Distribución activa/configuración/documentación | 7533 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/PieceThemes/Classic/black/King/King.png` | Distribución activa/configuración/documentación | 7969 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/PieceThemes/Classic/black/Knight/Knight.png` | Distribución activa/configuración/documentación | 7561 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/PieceThemes/Classic/black/Pawn/Pawn.png` | Distribución activa/configuración/documentación | 5181 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/PieceThemes/Classic/black/Queen/Queen.png` | Distribución activa/configuración/documentación | 9161 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/PieceThemes/Classic/black/Rook/Rook.png` | Distribución activa/configuración/documentación | 6933 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/PieceThemes/Classic/white/Bishop/Bishop.png` | Distribución activa/configuración/documentación | 8004 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/PieceThemes/Classic/white/King/King.png` | Distribución activa/configuración/documentación | 8633 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/PieceThemes/Classic/white/Knight/Knight.png` | Distribución activa/configuración/documentación | 8305 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/PieceThemes/Classic/white/Pawn/Pawn.png` | Distribución activa/configuración/documentación | 5667 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/PieceThemes/Classic/white/Queen/Queen.png` | Distribución activa/configuración/documentación | 10615 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/PieceThemes/Classic/white/Rook/Rook.png` | Distribución activa/configuración/documentación | 7782 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/PieceThemes/Classic2/black/Bishop/Bishop.png` | Distribución activa/configuración/documentación | 18203 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/PieceThemes/Classic2/black/King/King.png` | Distribución activa/configuración/documentación | 26120 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/PieceThemes/Classic2/black/Knight/Knight.png` | Distribución activa/configuración/documentación | 19700 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/PieceThemes/Classic2/black/Pawn/Pawn.png` | Distribución activa/configuración/documentación | 10058 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/PieceThemes/Classic2/black/Queen/Queen.png` | Distribución activa/configuración/documentación | 27639 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/PieceThemes/Classic2/black/Rook/Rook.png` | Distribución activa/configuración/documentación | 7126 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/PieceThemes/Classic2/white/Bishop/Bishop.png` | Distribución activa/configuración/documentación | 27832 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/PieceThemes/Classic2/white/King/King.png` | Distribución activa/configuración/documentación | 25268 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/PieceThemes/Classic2/white/Knight/Knight.png` | Distribución activa/configuración/documentación | 25310 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/PieceThemes/Classic2/white/Pawn/Pawn.png` | Distribución activa/configuración/documentación | 16798 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/PieceThemes/Classic2/white/Queen/Queen.png` | Distribución activa/configuración/documentación | 37612 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/PieceThemes/Classic2/white/Rook/Rook.png` | Distribución activa/configuración/documentación | 10255 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/PieceThemes/Classic3/black/Bishop/Bishop.png` | Distribución activa/configuración/documentación | 19533 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/PieceThemes/Classic3/black/King/King.png` | Distribución activa/configuración/documentación | 31817 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/PieceThemes/Classic3/black/Knight/Knight.png` | Distribución activa/configuración/documentación | 23414 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/PieceThemes/Classic3/black/Pawn/Pawn.png` | Distribución activa/configuración/documentación | 11088 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/PieceThemes/Classic3/black/Queen/Queen.png` | Distribución activa/configuración/documentación | 30166 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/PieceThemes/Classic3/black/Rook/Rook.png` | Distribución activa/configuración/documentación | 7084 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/PieceThemes/Classic3/white/Bishop/Bishop.png` | Distribución activa/configuración/documentación | 27505 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/PieceThemes/Classic3/white/King/King.png` | Distribución activa/configuración/documentación | 28357 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/PieceThemes/Classic3/white/Knight/Knight.png` | Distribución activa/configuración/documentación | 28746 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/PieceThemes/Classic3/white/Pawn/Pawn.png` | Distribución activa/configuración/documentación | 18535 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/PieceThemes/Classic3/white/Queen/Queen.png` | Distribución activa/configuración/documentación | 43371 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/PieceThemes/Classic3/white/Rook/Rook.png` | Distribución activa/configuración/documentación | 7063 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Player.js` | Distribución activa/configuración/documentación | 41590 | 1028 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Square.js` | Distribución activa/configuración/documentación | 9470 | 247 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoardEloTest/ChessBoardEloTest.css` | Distribución activa/configuración/documentación | 841 | 50 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoardEloTest/ChessBoardEloTest.js` | Distribución activa/configuración/documentación | 2236 | 55 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoardEloTest/ChessBoardEloTest.less` | Distribución activa/configuración/documentación | 920 | 58 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoardEloTest/ChessBoardEloTest.min.css` | Distribución activa/configuración/documentación | 633 | 1 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoardEloTestExterno/ChessBoardEloTestExterno.css` | Distribución activa/configuración/documentación | 841 | 50 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoardEloTestExterno/ChessBoardEloTestExterno.js` | Distribución activa/configuración/documentación | 3364 | 72 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoardEloTestExterno/ChessBoardEloTestExterno.less` | Distribución activa/configuración/documentación | 920 | 58 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoardEloTestExterno/glicko2.js` | Distribución activa/configuración/documentación | 20144 | 553 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoardTest/ChessBoardTest.css` | Distribución activa/configuración/documentación | 50 | 3 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoardTest/ChessBoardTest.js` | Distribución activa/configuración/documentación | 12048 | 338 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoardTest/ChessBoardTest.less` | Distribución activa/configuración/documentación | 51 | 3 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessBoardTest/ChessBoardTest.min.css` | Distribución activa/configuración/documentación | 41 | 1 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessCreateTournament/ChessCreateTournament.css` | Distribución activa/configuración/documentación | 3079 | 169 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessCreateTournament/ChessCreateTournament.js` | Distribución activa/configuración/documentación | 6789 | 167 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessCreateTournament/ChessCreateTournament.less` | Distribución activa/configuración/documentación | 2901 | 109 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessCreateTournament/ChessCreateTournament.min.css` | Distribución activa/configuración/documentación | 1847 | 1 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessGrupo/ChessGrupo._V_NC110006.css` | Distribución activa/configuración/documentación | 24372 | 1172 | No |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessGrupo/ChessGrupo._V_NC110006.js` | Distribución activa/configuración/documentación | 10609 | 347 | No |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessGrupo/ChessGrupo.css` | Distribución activa/configuración/documentación | 24372 | 1172 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessGrupo/ChessGrupo.js` | Distribución activa/configuración/documentación | 10609 | 347 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessGrupo/ChessGrupo.less` | Distribución activa/configuración/documentación | 24567 | 1100 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessGrupo/ChessGrupo.min.css` | Distribución activa/configuración/documentación | 4495 | 2 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessHeader/ChessHeader.css` | Distribución activa/configuración/documentación | 76 | 1 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessHeader/ChessHeader.js` | Distribución activa/configuración/documentación | 305 | 9 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessHeader/ChessHeader.less` | Distribución activa/configuración/documentación | 77 | 1 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessHeader/ChessHeader.min.css` | Distribución activa/configuración/documentación | 76 | 1 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessHeader/ChessHeader.xml` | Distribución activa/configuración/documentación | 4729 | 62 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessInfoTournament/ChessInfoTournament.css` | Distribución activa/configuración/documentación | 19202 | 874 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessInfoTournament/ChessInfoTournament.js` | Distribución activa/configuración/documentación | 71173 | 1976 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessInfoTournament/ChessInfoTournament.less` | Distribución activa/configuración/documentación | 43 | 1 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessInfoTournament/ChessInfoTournament.min.css` | Distribución activa/configuración/documentación | 14773 | 1 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessInicio/ChessInicio._V_NC201457.css` | Distribución activa/configuración/documentación | 44555 | 2024 | No |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessInicio/ChessInicio._V_NC201457.js` | Distribución activa/configuración/documentación | 6197 | 170 | No |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessInicio/ChessInicio.css` | Distribución activa/configuración/documentación | 44555 | 2024 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessInicio/ChessInicio.js` | Distribución activa/configuración/documentación | 6197 | 170 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessInicio/ChessInicio.less` | Distribución activa/configuración/documentación | 44557 | 2025 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessInicio/ChessInicio.min.css` | Distribución activa/configuración/documentación | 40963 | 1895 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessJugar/ChessJugar._V_NC225525.css` | Distribución activa/configuración/documentación | 29098 | 1070 | No |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessJugar/ChessJugar._V_NC225525.js` | Distribución activa/configuración/documentación | 438 | 17 | No |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessJugar/ChessJugar.css` | Distribución activa/configuración/documentación | 29098 | 1070 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessJugar/ChessJugar.js` | Distribución activa/configuración/documentación | 438 | 17 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessJugar/ChessJugar.less` | Distribución activa/configuración/documentación | 29100 | 1071 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessJugar/ChessJugar.min.css` | Distribución activa/configuración/documentación | 29100 | 1071 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessLandingPlay/ChessLandingPlay._V_NC201205.css` | Distribución activa/configuración/documentación | 65898 | 3430 | No |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessLandingPlay/ChessLandingPlay._V_NC201205.js` | Distribución activa/configuración/documentación | 729 | 27 | No |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessLandingPlay/ChessLandingPlay.css` | Distribución activa/configuración/documentación | 65898 | 3430 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessLandingPlay/ChessLandingPlay.js` | Distribución activa/configuración/documentación | 729 | 27 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessLandingPlay/ChessLandingPlay.less` | Distribución activa/configuración/documentación | 66143 | 3431 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessLandingPlay/ChessLandingPlay.min.css` | Distribución activa/configuración/documentación | 66143 | 3431 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessListTournament/ChessListTournament.css` | Distribución activa/configuración/documentación | 18010 | 794 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessListTournament/ChessListTournament.js` | Distribución activa/configuración/documentación | 23159 | 624 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessListTournament/ChessListTournament.less` | Distribución activa/configuración/documentación | 43 | 1 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessListTournament/ChessListTournament.min.css` | Distribución activa/configuración/documentación | 14215 | 1 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessLogin/ChessLogin._V_NC201349.css` | Distribución activa/configuración/documentación | 33817 | 1518 | No |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessLogin/ChessLogin.css` | Distribución activa/configuración/documentación | 33817 | 1518 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessLogin/ChessLogin.js` | Distribución activa/configuración/documentación | 9865 | 283 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessLogin/ChessLogin.less` | Distribución activa/configuración/documentación | 34 | 1 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessMisAcademias/ChessMisAcademias._V_NC164830.css` | Distribución activa/configuración/documentación | 46334 | 1630 | No |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessMisAcademias/ChessMisAcademias.css` | Distribución activa/configuración/documentación | 46334 | 1630 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessMisAcademias/ChessMisAcademias.js` | Distribución activa/configuración/documentación | 11298 | 296 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessMisAcademias/ChessMisAcademias.less` | Distribución activa/configuración/documentación | 46430 | 1629 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessMisAcademias/ChessMisAcademias.min.css` | Distribución activa/configuración/documentación | 15904 | 1 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessPaymentApprov/ChessPaymentApprov.css` | Distribución activa/configuración/documentación | 552 | 30 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessPaymentApprov/ChessPaymentApprov.js` | Distribución activa/configuración/documentación | 2116 | 51 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessPaymentApprov/ChessPaymentApprov.less` | Distribución activa/configuración/documentación | 706 | 38 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessPaymentApprov/ChessPaymentApprov.min.css` | Distribución activa/configuración/documentación | 424 | 1 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessPaymentRef/ChessPaymentRef.css` | Distribución activa/configuración/documentación | 555 | 30 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessPaymentRef/ChessPaymentRef.js` | Distribución activa/configuración/documentación | 263 | 15 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessPaymentRef/ChessPaymentRef.less` | Distribución activa/configuración/documentación | 709 | 38 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessPaymentRef/ChessPaymentRef.min.css` | Distribución activa/configuración/documentación | 427 | 1 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessPayments/ChessPayments.css` | Distribución activa/configuración/documentación | 16598 | 816 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessPayments/ChessPayments.js` | Distribución activa/configuración/documentación | 7499 | 233 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessPayments/ChessPayments.less` | Distribución activa/configuración/documentación | 37 | 1 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessPayments/ChessPayments.min.css` | Distribución activa/configuración/documentación | 1486 | 1 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessPaymentTest/ChessPaymentTest.css` | Distribución activa/configuración/documentación | 3 | 0 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessPaymentTest/ChessPaymentTest.js` | Distribución activa/configuración/documentación | 2212 | 58 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessPaymentTest/ChessPaymentTest.less` | Distribución activa/configuración/documentación | 0 | 0 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessPaymentTest/ChessPaymentTest.min.css` | Distribución activa/configuración/documentación | 3 | 0 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessProfile/ChessProfile.css` | Distribución activa/configuración/documentación | 13280 | 637 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessProfile/ChessProfile.js` | Distribución activa/configuración/documentación | 9327 | 217 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessProfile/ChessProfile.less` | Distribución activa/configuración/documentación | 13089 | 590 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessProfile/ChessProfile.min.css` | Distribución activa/configuración/documentación | 4739 | 1 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessRegister/ChessRegister.css` | Distribución activa/configuración/documentación | 36758 | 1657 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessRegister/ChessRegister.js` | Distribución activa/configuración/documentación | 18775 | 498 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessRegister/ChessRegister.less` | Distribución activa/configuración/documentación | 37 | 1 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessStyles/ChessGlobal._V_NC201457.css` | Distribución activa/configuración/documentación | 104737 | 4210 | No |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessStyles/ChessGlobal._V_NC201457.js` | Distribución activa/configuración/documentación | 139328 | 3306 | No |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessStyles/ChessGlobal.css` | Distribución activa/configuración/documentación | 104737 | 4210 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessStyles/ChessGlobal.js` | Distribución activa/configuración/documentación | 139328 | 3306 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessStyles/ChessGlobal.less` | Distribución activa/configuración/documentación | 93248 | 3342 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessStyles/ChessGlobal.min.css` | Distribución activa/configuración/documentación | 84273 | 11 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessStyles/ChessTypography.css` | Distribución activa/configuración/documentación | 2327 | 108 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessSubscriptions/ChessSubscriptions.css` | Distribución activa/configuración/documentación | 14454 | 686 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessSubscriptions/ChessSubscriptions.js` | Distribución activa/configuración/documentación | 4344 | 134 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessSubscriptions/ChessSubscriptions.less` | Distribución activa/configuración/documentación | 42 | 1 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/ChessSubscriptions/ChessSubscriptions.min.css` | Distribución activa/configuración/documentación | 1486 | 1 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/Common/Api._V_NC201349.js` | Distribución activa/configuración/documentación | 4948 | 116 | No |
| `XMLModelProvider/Templates/PageTemplates/Chess/Common/Api.js` | Distribución activa/configuración/documentación | 4948 | 116 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/Common/Auth._V_NC201349.js` | Distribución activa/configuración/documentación | 50822 | 1184 | No |
| `XMLModelProvider/Templates/PageTemplates/Chess/Common/Auth.js` | Distribución activa/configuración/documentación | 50822 | 1184 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/Common/ChessEngine._V_NC155323.js` | Distribución activa/configuración/documentación | 45938 | 1101 | No |
| `XMLModelProvider/Templates/PageTemplates/Chess/Common/ChessEngine.js` | Distribución activa/configuración/documentación | 45938 | 1101 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/Common/ChessOfferConditions.js` | Distribución activa/configuración/documentación | 3771 | 98 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/Common/ErrorHandler.js` | Distribución activa/configuración/documentación | 416 | 10 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/Common/GameInviteListener.js` | Distribución activa/configuración/documentación | 14415 | 530 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/Common/RTCService.js` | Distribución activa/configuración/documentación | 15327 | 366 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/Common/Stockfish/Copying-stockfish-18.txt` | Distribución activa/configuración/documentación | 35821 | 674 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/Common/Stockfish/stockfish-18-lite-single.js` | Distribución activa/configuración/documentación | 21439 | 11 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/Common/Stockfish/stockfish-18-lite-single.wasm` | Distribución activa/configuración/documentación | 7295411 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/Common/Stockfish/stockfish-18-single.js` | Distribución activa/configuración/documentación | 21337 | 8 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/Common/Storage._V_NC201349.js` | Distribución activa/configuración/documentación | 549 | 21 | No |
| `XMLModelProvider/Templates/PageTemplates/Chess/Common/Storage.js` | Distribución activa/configuración/documentación | 549 | 21 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/Workflows/Reusable/AvanzarSiguienteEjercicio.xml` | Distribución activa/configuración/documentación | 763 | 15 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/Workflows/Reusable/CrearBatalla.xml` | Distribución activa/configuración/documentación | 1879 | 27 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/Workflows/Reusable/FinalizarBatalla.xml` | Distribución activa/configuración/documentación | 5578 | 16 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/Workflows/Reusable/InitUsuarioPuzzle.xml` | Distribución activa/configuración/documentación | 2199 | 30 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/Workflows/Reusable/ObtenerEjerciciosBatalla.xml` | Distribución activa/configuración/documentación | 1942 | 24 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/Workflows/Reusable/ObtenerEjerciciosPuzzleSesion.xml` | Distribución activa/configuración/documentación | 2570 | 23 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/Workflows/Reusable/ObtenerHoraServidorBattleRush.xml` | Distribución activa/configuración/documentación | 911 | 17 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/Workflows/Reusable/ObtenerRecordBattleRush.xml` | Distribución activa/configuración/documentación | 2528 | 79 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/Workflows/Reusable/RegistrarEjercicioUsuario.xml` | Distribución activa/configuración/documentación | 2147 | 23 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/Workflows/Reusable/RegistrarUsuario.xml` | Distribución activa/configuración/documentación | 7588 | 99 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/Workflows/Reusable/RegistrarUsuarioFB.xml` | Distribución activa/configuración/documentación | 3822 | 57 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Chess/Workflows/Reusable/RegistrarUsuarioGoogle.xml` | Distribución activa/configuración/documentación | 10769 | 136 | Sí |
| `XMLModelProvider/Templates/PageTemplates/ChessAcademia.xml` | Distribución activa/configuración/documentación | 9006 | 177 | Sí |
| `XMLModelProvider/Templates/PageTemplates/ChessBattle.xml` | Distribución activa/configuración/documentación | 28709 | 628 | Sí |
| `XMLModelProvider/Templates/PageTemplates/ChessBoardEloTest.xml` | Distribución activa/configuración/documentación | 4485 | 94 | Sí |
| `XMLModelProvider/Templates/PageTemplates/ChessBoardEloTestExterno.xml` | Distribución activa/configuración/documentación | 5239 | 112 | Sí |
| `XMLModelProvider/Templates/PageTemplates/ChessBoardTest.xml` | Distribución activa/configuración/documentación | 8068 | 138 | Sí |
| `XMLModelProvider/Templates/PageTemplates/ChessCreateTournament.xml` | Distribución activa/configuración/documentación | 9453 | 224 | Sí |
| `XMLModelProvider/Templates/PageTemplates/ChessGrupo.xml` | Distribución activa/configuración/documentación | 8484 | 144 | Sí |
| `XMLModelProvider/Templates/PageTemplates/ChessInfoTournament.xml` | Distribución activa/configuración/documentación | 11472 | 221 | Sí |
| `XMLModelProvider/Templates/PageTemplates/ChessInicio.xml` | Distribución activa/configuración/documentación | 14139 | 268 | Sí |
| `XMLModelProvider/Templates/PageTemplates/ChessJugar.xml` | Distribución activa/configuración/documentación | 6293 | 112 | Sí |
| `XMLModelProvider/Templates/PageTemplates/ChessLandingLearn.xml` | Distribución activa/configuración/documentación | 11367 | 169 | Sí |
| `XMLModelProvider/Templates/PageTemplates/ChessLandingPlay.xml` | Distribución activa/configuración/documentación | 18894 | 382 | Sí |
| `XMLModelProvider/Templates/PageTemplates/ChessLandingTrain.xml` | Distribución activa/configuración/documentación | 16254 | 215 | Sí |
| `XMLModelProvider/Templates/PageTemplates/ChessListTournament.xml` | Distribución activa/configuración/documentación | 4966 | 105 | Sí |
| `XMLModelProvider/Templates/PageTemplates/ChessLogin.xml` | Distribución activa/configuración/documentación | 10081 | 142 | Sí |
| `XMLModelProvider/Templates/PageTemplates/ChessMisAcademias.xml` | Distribución activa/configuración/documentación | 10148 | 189 | Sí |
| `XMLModelProvider/Templates/PageTemplates/ChessPaymentApprov.xml` | Distribución activa/configuración/documentación | 2905 | 49 | Sí |
| `XMLModelProvider/Templates/PageTemplates/ChessPaymentRef.xml` | Distribución activa/configuración/documentación | 2393 | 45 | Sí |
| `XMLModelProvider/Templates/PageTemplates/ChessPayments.xml` | Distribución activa/configuración/documentación | 7251 | 130 | Sí |
| `XMLModelProvider/Templates/PageTemplates/ChessPaymentTest.xml` | Distribución activa/configuración/documentación | 1764 | 34 | Sí |
| `XMLModelProvider/Templates/PageTemplates/ChessProfile.xml` | Distribución activa/configuración/documentación | 12613 | 209 | Sí |
| `XMLModelProvider/Templates/PageTemplates/ChessRegister.xml` | Distribución activa/configuración/documentación | 9399 | 149 | Sí |
| `XMLModelProvider/Templates/PageTemplates/ChessSubscriptions.xml` | Distribución activa/configuración/documentación | 6243 | 96 | Sí |
| `XMLModelProvider/Templates/PageTemplates/compilerconfig.json` | Distribución activa/configuración/documentación | 2748 | 82 | Sí |
| `XMLModelProvider/Templates/PageTemplates/compilerconfig.json.defaults` | Distribución activa/configuración/documentación | 1501 | 71 | Sí |
| `XMLModelProvider/Templates/PageTemplates/LMSActivity.xml` | Distribución activa/configuración/documentación | 2972 | 63 | Sí |
| `XMLModelProvider/Templates/PageTemplates/LMSActivity/script.js` | Distribución activa/configuración/documentación | 7450 | 198 | Sí |
| `XMLModelProvider/Templates/PageTemplates/LMSActivity/script.V18.js` | Distribución activa/configuración/documentación | 4342 | 120 | Sí |
| `XMLModelProvider/Templates/PageTemplates/LMSActivity/styles.css` | Distribución activa/configuración/documentación | 2664 | 130 | Sí |
| `XMLModelProvider/Templates/PageTemplates/LMSActivity/styles.less` | Distribución activa/configuración/documentación | 3179 | 148 | Sí |
| `XMLModelProvider/Templates/PageTemplates/LMSActivity/styles.min.css` | Distribución activa/configuración/documentación | 1573 | 1 | Sí |
| `XMLModelProvider/Templates/PageTemplates/LMSCourse.xml` | Distribución activa/configuración/documentación | 30629 | 691 | Sí |
| `XMLModelProvider/Templates/PageTemplates/LMSCourse/ChatSync.js` | Distribución activa/configuración/documentación | 5506 | 130 | Sí |
| `XMLModelProvider/Templates/PageTemplates/LMSCourse/common._V_NC155323.js` | Distribución activa/configuración/documentación | 53761 | 1116 | No |
| `XMLModelProvider/Templates/PageTemplates/LMSCourse/common.js` | Distribución activa/configuración/documentación | 53761 | 1116 | Sí |
| `XMLModelProvider/Templates/PageTemplates/LMSCourse/common.V18.js` | Distribución activa/configuración/documentación | 6646 | 183 | Sí |
| `XMLModelProvider/Templates/PageTemplates/LMSCourse/common.V8.js` | Distribución activa/configuración/documentación | 3438 | 100 | Sí |
| `XMLModelProvider/Templates/PageTemplates/LMSCourse/images/raise.png` | Distribución activa/configuración/documentación | 30410 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/LMSCourse/images/Winner.png` | Distribución activa/configuración/documentación | 58210 | — | Sí |
| `XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js` | Distribución activa/configuración/documentación | 394965 | 9474 | Sí |
| `XMLModelProvider/Templates/PageTemplates/LMSCourse/script.V18.js` | Distribución activa/configuración/documentación | 31062 | 824 | Sí |
| `XMLModelProvider/Templates/PageTemplates/LMSCourse/script.V8.js` | Distribución activa/configuración/documentación | 15290 | 440 | Sí |
| `XMLModelProvider/Templates/PageTemplates/LMSCourse/styles._V_NC155323.css` | Distribución activa/configuración/documentación | 51569 | 2193 | No |
| `XMLModelProvider/Templates/PageTemplates/LMSCourse/styles.css` | Distribución activa/configuración/documentación | 51569 | 2193 | Sí |
| `XMLModelProvider/Templates/PageTemplates/LMSCourse/styles.less` | Distribución activa/configuración/documentación | 41992 | 1555 | Sí |
| `XMLModelProvider/Templates/PageTemplates/LMSCourse/styles.min.css` | Distribución activa/configuración/documentación | 34679 | 1 | Sí |
| `XMLModelProvider/Templates/PageTemplates/LMSCourse/styles.V18.css` | Distribución activa/configuración/documentación | 14479 | 636 | Sí |
| `XMLModelProvider/Templates/PageTemplates/LMSCourse/styles.V8.css` | Distribución activa/configuración/documentación | 10862 | 480 | Sí |
| `XMLModelProvider/Templates/PageTemplates/LMSPage.xml` | Distribución activa/configuración/documentación | 7444 | 154 | Sí |
| `XMLModelProvider/Templates/PageTemplates/LMSPage/script.js` | Distribución activa/configuración/documentación | 15490 | 428 | Sí |
| `XMLModelProvider/Templates/PageTemplates/LMSPage/script.V18.js` | Distribución activa/configuración/documentación | 13864 | 401 | Sí |
| `XMLModelProvider/Templates/PageTemplates/LMSPage/styles - Copy.css` | Distribución activa/configuración/documentación | 4344 | 201 | Sí |
| `XMLModelProvider/Templates/PageTemplates/LMSPage/styles.css` | Distribución activa/configuración/documentación | 5409 | 247 | Sí |
| `XMLModelProvider/Templates/PageTemplates/LMSPage/styles.less` | Distribución activa/configuración/documentación | 6938 | 295 | Sí |
| `XMLModelProvider/Templates/PageTemplates/LMSPage/styles.min.css` | Distribución activa/configuración/documentación | 3038 | 1 | Sí |
| `XMLModelProvider/Templates/PageTemplates/svc/ServiceBase._V_NC201349.js` | Distribución activa/configuración/documentación | 7102 | 216 | No |
| `XMLModelProvider/Templates/PageTemplates/svc/ServiceBase.js` | Distribución activa/configuración/documentación | 7102 | 216 | Sí |
| `XMLModelProvider/Templates/PageTemplates/svc/services/ACAAlumnoService.js` | Distribución activa/configuración/documentación | 134 | 6 | Sí |
| `XMLModelProvider/Templates/PageTemplates/svc/services/ACAInscripcionService.js` | Distribución activa/configuración/documentación | 142 | 6 | Sí |
| `XMLModelProvider/Templates/PageTemplates/svc/services/CTACobranzaService.js` | Distribución activa/configuración/documentación | 138 | 6 | Sí |
| `XMLModelProvider/Templates/PageTemplates/svc/services/DetTipoService.js` | Distribución activa/configuración/documentación | 213 | 10 | Sí |
| `XMLModelProvider/Templates/PageTemplates/svc/services/ESTCapituloService.js` | Distribución activa/configuración/documentación | 1837 | 60 | Sí |
| `XMLModelProvider/Templates/PageTemplates/svc/services/ESTEstudioService.js` | Distribución activa/configuración/documentación | 3802 | 113 | Sí |
| `XMLModelProvider/Templates/PageTemplates/svc/services/FENPosicionService.js` | Distribución activa/configuración/documentación | 138 | 6 | Sí |
| `XMLModelProvider/Templates/PageTemplates/svc/services/JUGTipoPartidaService.js` | Distribución activa/configuración/documentación | 2705 | 82 | Sí |
| `XMLModelProvider/Templates/PageTemplates/svc/services/PARDesafioService.js` | Distribución activa/configuración/documentación | 1752 | 49 | Sí |
| `XMLModelProvider/Templates/PageTemplates/svc/services/PARJugadorService.js` | Distribución activa/configuración/documentación | 1812 | 48 | Sí |
| `XMLModelProvider/Templates/PageTemplates/svc/services/PARModalidadService.js` | Distribución activa/configuración/documentación | 140 | 6 | Sí |
| `XMLModelProvider/Templates/PageTemplates/svc/services/PARMovimientoService.js` | Distribución activa/configuración/documentación | 142 | 6 | Sí |
| `XMLModelProvider/Templates/PageTemplates/svc/services/PARPartidaService.js` | Distribución activa/configuración/documentación | 1319 | 33 | Sí |
| `XMLModelProvider/Templates/PageTemplates/svc/services/PARRitmoService.js` | Distribución activa/configuración/documentación | 132 | 6 | Sí |
| `XMLModelProvider/Templates/PageTemplates/svc/services/PARVarianteService.js` | Distribución activa/configuración/documentación | 138 | 6 | Sí |
| `XMLModelProvider/Templates/PageTemplates/svc/services/TABBordeService.js` | Distribución activa/configuración/documentación | 832 | 25 | Sí |
| `XMLModelProvider/Templates/PageTemplates/svc/services/TABColeccionService.js` | Distribución activa/configuración/documentación | 850 | 25 | Sí |
| `XMLModelProvider/Templates/PageTemplates/svc/services/TABPiezaService.js` | Distribución activa/configuración/documentación | 217 | 10 | Sí |
| `XMLModelProvider/Templates/PageTemplates/svc/services/TABTableroService.js` | Distribución activa/configuración/documentación | 837 | 25 | Sí |
| `XMLModelProvider/Templates/PageTemplates/svc/services/TABVarianteService.js` | Distribución activa/configuración/documentación | 220 | 10 | Sí |
| `XMLModelProvider/Templates/PageTemplates/svc/services/TORJugadorService.js` | Distribución activa/configuración/documentación | 3092 | 104 | Sí |
| `XMLModelProvider/Templates/PageTemplates/svc/services/TORTorneoService.js` | Distribución activa/configuración/documentación | 134 | 6 | Sí |
| `XMLModelProvider/Templates/PageTemplates/svc/services/USUAmigoService.js` | Distribución activa/configuración/documentación | 132 | 6 | Sí |
| `XMLModelProvider/Templates/PageTemplates/svc/services/USUUsuarioService.js` | Distribución activa/configuración/documentación | 6832 | 168 | Sí |
| `XMLModelProvider/Templates/PageTemplates/svc/services/XTUsuariosService.js` | Distribución activa/configuración/documentación | 302 | 13 | Sí |
| `XMLModelProvider/Templates/PageTemplates/Web.config` | Distribución activa/configuración/documentación | 507 | 15 | Sí |
| `XMLModelProvider/Templex/Assemblies/.locks/185c8aa9125366341fd7cb588b3ee38e746fc8a5344e6537f389876402686f79.lock` | Binario/herramienta/generado | 0 | — | No |
| `XMLModelProvider/Templex/Assemblies/Chess_1.dll` | Binario/herramienta/generado | 7168 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_1.pdb` | Binario/herramienta/generado | 17920 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_10.dll` | Binario/herramienta/generado | 8192 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_10.pdb` | Binario/herramienta/generado | 24064 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_11.dll` | Binario/herramienta/generado | 8192 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_11.pdb` | Binario/herramienta/generado | 24064 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_12.dll` | Binario/herramienta/generado | 7680 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_12.pdb` | Binario/herramienta/generado | 22016 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_13.dll` | Binario/herramienta/generado | 8704 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_13.pdb` | Binario/herramienta/generado | 24064 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_14.dll` | Binario/herramienta/generado | 9216 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_14.pdb` | Binario/herramienta/generado | 24064 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_15.dll` | Binario/herramienta/generado | 8704 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_15.pdb` | Binario/herramienta/generado | 24064 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_16.dll` | Binario/herramienta/generado | 8704 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_16.pdb` | Binario/herramienta/generado | 24064 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_17.dll` | Binario/herramienta/generado | 9216 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_17.pdb` | Binario/herramienta/generado | 26112 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_18.dll` | Binario/herramienta/generado | 9216 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_18.pdb` | Binario/herramienta/generado | 28160 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_19.dll` | Binario/herramienta/generado | 9216 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_19.pdb` | Binario/herramienta/generado | 26112 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_2.dll` | Binario/herramienta/generado | 7680 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_2.pdb` | Binario/herramienta/generado | 17920 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_20.dll` | Binario/herramienta/generado | 9216 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_20.pdb` | Binario/herramienta/generado | 24064 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_21.dll` | Binario/herramienta/generado | 8704 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_21.pdb` | Binario/herramienta/generado | 24064 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_22.dll` | Binario/herramienta/generado | 9216 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_22.pdb` | Binario/herramienta/generado | 24064 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_23.dll` | Binario/herramienta/generado | 9216 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_23.pdb` | Binario/herramienta/generado | 26112 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_24.dll` | Binario/herramienta/generado | 9216 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_24.pdb` | Binario/herramienta/generado | 26112 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_25.dll` | Binario/herramienta/generado | 9216 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_25.pdb` | Binario/herramienta/generado | 28160 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_26.dll` | Binario/herramienta/generado | 9728 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_26.pdb` | Binario/herramienta/generado | 28160 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_27.dll` | Binario/herramienta/generado | 9728 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_27.pdb` | Binario/herramienta/generado | 28160 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_28.dll` | Binario/herramienta/generado | 10240 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_28.pdb` | Binario/herramienta/generado | 30208 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_29.dll` | Binario/herramienta/generado | 10240 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_29.pdb` | Binario/herramienta/generado | 32256 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_3.dll` | Binario/herramienta/generado | 7680 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_3.pdb` | Binario/herramienta/generado | 19968 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_30.dll` | Binario/herramienta/generado | 11776 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_30.pdb` | Binario/herramienta/generado | 32256 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_31.dll` | Binario/herramienta/generado | 11264 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_32.dll` | Binario/herramienta/generado | 10752 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_32.pdb` | Binario/herramienta/generado | 32256 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_34.dll` | Binario/herramienta/generado | 11776 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_34.pdb` | Binario/herramienta/generado | 34304 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_38.dll` | Binario/herramienta/generado | 13824 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_38.pdb` | Binario/herramienta/generado | 38400 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_4.dll` | Binario/herramienta/generado | 8704 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_4.pdb` | Binario/herramienta/generado | 22016 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_41.dll` | Binario/herramienta/generado | 13824 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_41.pdb` | Binario/herramienta/generado | 38400 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_43.dll` | Binario/herramienta/generado | 13824 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_43.pdb` | Binario/herramienta/generado | 38400 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_45.dll` | Binario/herramienta/generado | 13824 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_45.pdb` | Binario/herramienta/generado | 38400 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_47.dll` | Binario/herramienta/generado | 14336 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_47.pdb` | Binario/herramienta/generado | 40448 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_49.dll` | Binario/herramienta/generado | 16896 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_49.pdb` | Binario/herramienta/generado | 46592 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_5.dll` | Binario/herramienta/generado | 7680 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_5.pdb` | Binario/herramienta/generado | 19968 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_51.dll` | Binario/herramienta/generado | 17408 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_51.pdb` | Binario/herramienta/generado | 46592 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_6.dll` | Binario/herramienta/generado | 7680 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_6.pdb` | Binario/herramienta/generado | 22016 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_66.dll` | Binario/herramienta/generado | 18944 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_66.pdb` | Binario/herramienta/generado | 50688 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_69.dll` | Binario/herramienta/generado | 19968 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_69.pdb` | Binario/herramienta/generado | 52736 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_7.dll` | Binario/herramienta/generado | 8192 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_7.pdb` | Binario/herramienta/generado | 24064 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_70.dll` | Binario/herramienta/generado | 20992 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_70.pdb` | Binario/herramienta/generado | 56832 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_71.dll` | Binario/herramienta/generado | 21504 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_71.pdb` | Binario/herramienta/generado | 56832 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_72.dll` | Binario/herramienta/generado | 20992 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_72.pdb` | Binario/herramienta/generado | 56832 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_73.dll` | Binario/herramienta/generado | 22528 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_73.pdb` | Binario/herramienta/generado | 58880 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_74.dll` | Binario/herramienta/generado | 20992 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_74.pdb` | Binario/herramienta/generado | 56832 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_75.dll` | Binario/herramienta/generado | 20480 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_75.pdb` | Binario/herramienta/generado | 56832 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_76.dll` | Binario/herramienta/generado | 20480 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_76.pdb` | Binario/herramienta/generado | 54784 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_77.dll` | Binario/herramienta/generado | 20992 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_77.pdb` | Binario/herramienta/generado | 54784 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_78.dll` | Binario/herramienta/generado | 20480 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_78.pdb` | Binario/herramienta/generado | 54784 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_79.dll` | Binario/herramienta/generado | 20480 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_79.pdb` | Binario/herramienta/generado | 56832 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_8.dll` | Binario/herramienta/generado | 7680 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_8.pdb` | Binario/herramienta/generado | 22016 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_80.dll` | Binario/herramienta/generado | 20480 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_80.pdb` | Binario/herramienta/generado | 56832 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_82.dll` | Binario/herramienta/generado | 20480 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_82.pdb` | Binario/herramienta/generado | 56832 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_83.dll` | Binario/herramienta/generado | 20480 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_83.pdb` | Binario/herramienta/generado | 56832 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_84.dll` | Binario/herramienta/generado | 20480 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_84.pdb` | Binario/herramienta/generado | 58880 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_85.dll` | Binario/herramienta/generado | 20992 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_85.pdb` | Binario/herramienta/generado | 58880 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_86.dll` | Binario/herramienta/generado | 20992 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_86.pdb` | Binario/herramienta/generado | 60928 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_87.dll` | Binario/herramienta/generado | 20992 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_87.pdb` | Binario/herramienta/generado | 62976 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_88.dll` | Binario/herramienta/generado | 20992 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_88.pdb` | Binario/herramienta/generado | 62976 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_89.dll` | Binario/herramienta/generado | 21504 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_89.pdb` | Binario/herramienta/generado | 65024 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_9.dll` | Binario/herramienta/generado | 8192 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_9.pdb` | Binario/herramienta/generado | 24064 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_90.dll` | Binario/herramienta/generado | 21504 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_90.pdb` | Binario/herramienta/generado | 67072 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_91.dll` | Binario/herramienta/generado | 22016 | — | Sí |
| `XMLModelProvider/Templex/Assemblies/Chess_91.pdb` | Binario/herramienta/generado | 67072 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/Logo/chessface-logo-large.png` | Distribución activa/configuración/documentación | 236496 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/Logo/chessface-logo.png` | Distribución activa/configuración/documentación | 64984 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/Logo/chessface-logo.svg` | Distribución activa/configuración/documentación | 1392 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/Logo/chessLogo.png` | Distribución activa/configuración/documentación | 74915 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Classic/black/Bishop/Bishop.png` | Distribución activa/configuración/documentación | 7533 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Classic/black/King/King.png` | Distribución activa/configuración/documentación | 7969 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Classic/black/Knight/Knight.png` | Distribución activa/configuración/documentación | 7561 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Classic/black/Pawn/Pawn.png` | Distribución activa/configuración/documentación | 5181 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Classic/black/Queen/Queen.png` | Distribución activa/configuración/documentación | 9161 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Classic/black/Rook/Rook.png` | Distribución activa/configuración/documentación | 6933 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Classic/white/Bishop/Bishop.png` | Distribución activa/configuración/documentación | 8004 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Classic/white/King/King.png` | Distribución activa/configuración/documentación | 8633 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Classic/white/Knight/Knight.png` | Distribución activa/configuración/documentación | 8305 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Classic/white/Pawn/Pawn.png` | Distribución activa/configuración/documentación | 5667 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Classic/white/Queen/Queen.png` | Distribución activa/configuración/documentación | 10615 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Classic/white/Rook/Rook.png` | Distribución activa/configuración/documentación | 7782 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Cristal/black/Bishop/Bishop.png` | Distribución activa/configuración/documentación | 120286 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Cristal/black/King/king.png` | Distribución activa/configuración/documentación | 135928 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Cristal/black/Knight/Knight.png` | Distribución activa/configuración/documentación | 151361 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Cristal/black/Pawn/Pawn.png` | Distribución activa/configuración/documentación | 149666 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Cristal/black/Queen/Queen.png` | Distribución activa/configuración/documentación | 149774 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Cristal/black/Rook/Rook.png` | Distribución activa/configuración/documentación | 130400 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Cristal/white/Bishop/Bishop.png` | Distribución activa/configuración/documentación | 120286 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Cristal/white/King/king.png` | Distribución activa/configuración/documentación | 135928 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Cristal/white/Knight/Knight.png` | Distribución activa/configuración/documentación | 151361 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Cristal/white/Pawn/Pawn.png` | Distribución activa/configuración/documentación | 149666 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Cristal/white/Queen/Queen.png` | Distribución activa/configuración/documentación | 149774 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Cristal/white/Rook/Rook.png` | Distribución activa/configuración/documentación | 130400 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Marble/black/Bishop/Bishop.png` | Distribución activa/configuración/documentación | 127470 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Marble/black/King/King.png` | Distribución activa/configuración/documentación | 148945 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Marble/black/Knight/Knight.png` | Distribución activa/configuración/documentación | 148012 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Marble/black/Pawn/Pawn.png` | Distribución activa/configuración/documentación | 109995 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Marble/black/Queen/Queen.png` | Distribución activa/configuración/documentación | 147968 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Marble/black/Rook/rook.png` | Distribución activa/configuración/documentación | 135698 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Marble/white/Bishop/Bishop.png` | Distribución activa/configuración/documentación | 127470 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Marble/white/King/King.png` | Distribución activa/configuración/documentación | 148945 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Marble/white/Knight/Knight.png` | Distribución activa/configuración/documentación | 148012 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Marble/white/Pawn/Pawn.png` | Distribución activa/configuración/documentación | 109995 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Marble/white/Queen/Queen.png` | Distribución activa/configuración/documentación | 147968 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Marble/white/Rook/rook.png` | Distribución activa/configuración/documentación | 135698 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Realistic/black/Bishop/Bishop.png` | Distribución activa/configuración/documentación | 8286 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Realistic/black/King/King.png` | Distribución activa/configuración/documentación | 9807 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Realistic/black/Knight/Knight.png` | Distribución activa/configuración/documentación | 7217 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Realistic/black/Pawn/Pawn.png` | Distribución activa/configuración/documentación | 5653 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Realistic/black/Queen/Queen.png` | Distribución activa/configuración/documentación | 9837 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Realistic/black/Rook/Rook.png` | Distribución activa/configuración/documentación | 7964 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Realistic/white/Bishop/Bishop.png` | Distribución activa/configuración/documentación | 8286 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Realistic/white/King/King.png` | Distribución activa/configuración/documentación | 9807 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Realistic/white/Knight/Knight.png` | Distribución activa/configuración/documentación | 7217 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Realistic/white/Pawn/Pawn.png` | Distribución activa/configuración/documentación | 5653 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Realistic/white/Queen/Queen.png` | Distribución activa/configuración/documentación | 9837 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Realistic/white/Rook/Rook.png` | Distribución activa/configuración/documentación | 7964 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Wood/black/Bishop/Bishop.png` | Distribución activa/configuración/documentación | 96491 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Wood/black/King/King.png` | Distribución activa/configuración/documentación | 104626 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Wood/black/Knight/Knight.png` | Distribución activa/configuración/documentación | 121307 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Wood/black/Pawn/Pawn.png` | Distribución activa/configuración/documentación | 90221 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Wood/black/Queen/Queen.png` | Distribución activa/configuración/documentación | 97586 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Wood/black/Rook/Rook.png` | Distribución activa/configuración/documentación | 101983 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Wood/white/Bishop/Bishop.png` | Distribución activa/configuración/documentación | 96491 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Wood/white/King/King.png` | Distribución activa/configuración/documentación | 104626 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Wood/white/Knight/Knight.png` | Distribución activa/configuración/documentación | 121307 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Wood/white/Pawn/Pawn.png` | Distribución activa/configuración/documentación | 90221 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Wood/white/Queen/Queen.png` | Distribución activa/configuración/documentación | 97586 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/PieceThemes/Wood/white/Rook/Rook.png` | Distribución activa/configuración/documentación | 101983 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Assets/puzzle_tutor.png` | Distribución activa/configuración/documentación | 490321 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Chess.xml` | Distribución activa/configuración/documentación | 5088 | 31 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Common/DataTable/DataTable.Client.js` | Distribución activa/configuración/documentación | 4698 | 149 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Common/DataTable/DataTable.Code.vb` | Distribución activa/configuración/documentación | 1680 | 49 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Common/DataTable/DataTable.Template.html` | Distribución activa/configuración/documentación | 2358 | 63 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Common/Footer/Footer.Code.vb` | Distribución activa/configuración/documentación | 143 | 9 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Common/Footer/Footer.Styles.css` | Distribución activa/configuración/documentación | 1292 | 61 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Common/Footer/Footer.Styles.less` | Distribución activa/configuración/documentación | 1401 | 72 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Common/Footer/Footer.Styles.min.css` | Distribución activa/configuración/documentación | 897 | 1 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Common/Footer/Footer.Template.html` | Distribución activa/configuración/documentación | 162 | 4 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Common/Header/Header.Template.html` | Distribución activa/configuración/documentación | 1036 | 24 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Common/PuzzleSidebar/PuzzleSidebar.Client.js` | Distribución activa/configuración/documentación | 13382 | 361 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Common/PuzzleSidebar/PuzzleSidebar.Styles.css` | Distribución activa/configuración/documentación | 64482 | 2126 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Common/PuzzleSidebar/PuzzleSidebar.Styles.less` | Distribución activa/configuración/documentación | 64484 | 2127 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Common/PuzzleSidebar/PuzzleSidebar.Styles.min.css` | Distribución activa/configuración/documentación | 48558 | 2 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Common/PuzzleSidebar/PuzzleSidebar.Template.html` | Distribución activa/configuración/documentación | 8029 | 142 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Common/StandardButton/StandardButton.Code.vb` | Distribución activa/configuración/documentación | 4001 | 110 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Common/StandardButton/StandardButton.Template.html` | Distribución activa/configuración/documentación | 552 | 15 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Common/StandardHeader/StandardHeader.Code.vb` | Distribución activa/configuración/documentación | 3151 | 86 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Common/StandardHeader/StandardHeader.Template.html` | Distribución activa/configuración/documentación | 662 | 19 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Common/TrainingModals/TrainingModals.Styles.css` | Distribución activa/configuración/documentación | 53121 | 1744 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Common/TrainingModals/TrainingModals.Styles.less` | Distribución activa/configuración/documentación | 51189 | 1678 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Common/ViewHeader/ViewHeader.Code.vb` | Distribución activa/configuración/documentación | 3884 | 110 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Common/ViewHeader/ViewHeader.Template.html` | Distribución activa/configuración/documentación | 480 | 16 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Common/XTFilteredTable/XTFilteredTable.Client.js` | Distribución activa/configuración/documentación | 5083 | 151 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Common/XTFilteredTable/XTFilteredTable.Code.vb` | Distribución activa/configuración/documentación | 152 | 9 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Common/XTFilteredTable/XTFilteredTable.Styles.css` | Distribución activa/configuración/documentación | 3736 | 168 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Common/XTFilteredTable/XTFilteredTable.Template.html` | Distribución activa/configuración/documentación | 924 | 28 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Layouts/Main/Main.Client.js` | Distribución activa/configuración/documentación | 30300 | 680 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Layouts/Main/Main.Styles.css` | Distribución activa/configuración/documentación | 9941 | 383 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Layouts/Main/Main.Styles.less` | Distribución activa/configuración/documentación | 5762 | 213 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Layouts/Main/Main.Styles.min.css` | Distribución activa/configuración/documentación | 4238 | 1 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Layouts/Main/Main.Template.html` | Distribución activa/configuración/documentación | 3237 | 52 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Scripts/BoardComponent.js` | Distribución activa/configuración/documentación | 6766 | 173 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Scripts/chess-rules._V_NC155323.js` | Distribución activa/configuración/documentación | 36113 | 15 | No |
| `XMLModelProvider/Templex/Packages/Chess/Scripts/chess-rules.js` | Distribución activa/configuración/documentación | 36113 | 15 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Scripts/chess-rules.LICENSE.txt` | Distribución activa/configuración/documentación | 1338 | 23 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Scripts/General.js` | Distribución activa/configuración/documentación | 33452 | 746 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Styles/Assets/candidate.png` | Distribución activa/configuración/documentación | 10445 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Styles/Assets/candidate2.png` | Distribución activa/configuración/documentación | 24773 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Styles/Assets/cross2.png` | Distribución activa/configuración/documentación | 11293 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Styles/Assets/cross3.png` | Distribución activa/configuración/documentación | 24180 | — | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Styles/Comp.css` | Distribución activa/configuración/documentación | 13919 | 600 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Styles/Comp.less` | Distribución activa/configuración/documentación | 850 | 41 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Styles/Comp.min.css` | Distribución activa/configuración/documentación | 13420 | 559 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Styles/General.css` | Distribución activa/configuración/documentación | 32239 | 1395 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Styles/General.less` | Distribución activa/configuración/documentación | 27583 | 1112 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Styles/General.min.css` | Distribución activa/configuración/documentación | 25598 | 7 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/Analysis/Analysis.Client.js` | Distribución activa/configuración/documentación | 200907 | 4853 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/Analysis/Analysis.Styles.css` | Distribución activa/configuración/documentación | 122815 | 4275 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/Analysis/Analysis.Template.html` | Distribución activa/configuración/documentación | 15239 | 249 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/BackOfficeRedirect/BackOfficeRedirect.Client.js` | Distribución activa/configuración/documentación | 1669 | 65 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/BackOfficeRedirect/BackOfficeRedirect.Code.vb` | Distribución activa/configuración/documentación | 154 | 9 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/BackOfficeRedirect/BackOfficeRedirect.Styles.css` | Distribución activa/configuración/documentación | 5742 | 251 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/BackOfficeRedirect/BackOfficeRedirect.Styles.less` | Distribución activa/configuración/documentación | 5742 | 251 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/BackOfficeRedirect/BackOfficeRedirect.Styles.min.css` | Distribución activa/configuración/documentación | 4531 | 1 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/BackOfficeRedirect/BackOfficeRedirect.Template.html` | Distribución activa/configuración/documentación | 1665 | 42 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/BoardStudentsExercise/BoardStudentsExercise.Client.js` | Distribución activa/configuración/documentación | 45970 | 1165 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/BoardStudentsExercise/BoardStudentsExercise.Code.vb` | Distribución activa/configuración/documentación | 157 | 9 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/BoardStudentsExercise/BoardStudentsExercise.Styles.css` | Distribución activa/configuración/documentación | 3258 | 142 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/BoardStudentsExercise/BoardStudentsExercise.Template.html` | Distribución activa/configuración/documentación | 1120 | 23 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/Chat/Chat.Client.js` | Distribución activa/configuración/documentación | 24835 | 613 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/Chat/Chat.Styles.css` | Distribución activa/configuración/documentación | 15562 | 672 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/Chat/Chat.Template.html` | Distribución activa/configuración/documentación | 2886 | 65 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/Friends/Friends.Client.js` | Distribución activa/configuración/documentación | 24667 | 646 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/Friends/Friends.Code.vb` | Distribución activa/configuración/documentación | 143 | 9 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/Friends/Friends.Styles.css` | Distribución activa/configuración/documentación | 18013 | 859 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/Friends/Friends.Template.html` | Distribución activa/configuración/documentación | 2251 | 58 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/GamesManagement/GamesManagement.Client.js` | Distribución activa/configuración/documentación | 8266 | 231 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/GamesManagement/GamesManagement.Code.vb` | Distribución activa/configuración/documentación | 151 | 9 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/GamesManagement/GamesManagement.Styles.css` | Distribución activa/configuración/documentación | 15608 | 604 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/GamesManagement/GamesManagement.Template.html` | Distribución activa/configuración/documentación | 941 | 20 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/GameViewer/GameViewer.Client.js` | Distribución activa/configuración/documentación | 32651 | 811 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/GameViewer/GameViewer.Styles.css` | Distribución activa/configuración/documentación | 71033 | 1976 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/GameViewer/GameViewer.Template.html` | Distribución activa/configuración/documentación | 4245 | 91 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/LessonDetail/LessonDetail.Client.js` | Distribución activa/configuración/documentación | 39556 | 973 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/LessonDetail/LessonDetail.Styles.css` | Distribución activa/configuración/documentación | 125427 | 3840 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/LessonDetail/LessonDetail.Template.html` | Distribución activa/configuración/documentación | 7029 | 129 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/Lessons/Lessons.Client.js` | Distribución activa/configuración/documentación | 21205 | 510 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/Lessons/Lessons.Code.vb` | Distribución activa/configuración/documentación | 143 | 9 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/Lessons/Lessons.Styles.css` | Distribución activa/configuración/documentación | 71078 | 2559 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/Lessons/Lessons.Template.html` | Distribución activa/configuración/documentación | 3583 | 69 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/Profile/Profile.Client.js` | Distribución activa/configuración/documentación | 88188 | 2214 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/Profile/Profile.Styles.css` | Distribución activa/configuración/documentación | 79670 | 2756 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/Profile/Profile.Styles.less` | Distribución activa/configuración/documentación | 89 | 3 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/Profile/Profile.Styles.min.css` | Distribución activa/configuración/documentación | 63263 | 1293 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/Profile/Profile.Template.html` | Distribución activa/configuración/documentación | 19676 | 406 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/Puzzles/ns.Puzzles.Server.vb` | Distribución activa/configuración/documentación | 260 | 8 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/Puzzles/Puzzles.Client.js` | Distribución activa/configuración/documentación | 206538 | 4542 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/Puzzles/Puzzles.Styles.css` | Distribución activa/configuración/documentación | 78055 | 2347 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/Puzzles/Puzzles.Styles.less` | Distribución activa/configuración/documentación | 78060 | 2348 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/Puzzles/Puzzles.Styles.min.css` | Distribución activa/configuración/documentación | 21342 | 14 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/Puzzles/Puzzles.Template.html` | Distribución activa/configuración/documentación | 2340 | 58 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/StudiesDashboard/StudiesDashboard.Client.js` | Distribución activa/configuración/documentación | 25169 | 538 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/StudiesDashboard/StudiesDashboard.Styles.css` | Distribución activa/configuración/documentación | 23391 | 979 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/StudiesDashboard/StudiesDashboard.Template.html` | Distribución activa/configuración/documentación | 5702 | 105 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/StudyDetail/StudyDetail.Client.js` | Distribución activa/configuración/documentación | 71229 | 1636 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/StudyDetail/StudyDetail.Styles.css` | Distribución activa/configuración/documentación | 42249 | 1489 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/StudyDetail/StudyDetail.Template.html` | Distribución activa/configuración/documentación | 16397 | 257 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/Test/Test.Client.js` | Distribución activa/configuración/documentación | 240 | 10 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/Test/Test.Code.vb` | Distribución activa/configuración/documentación | 140 | 9 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/Test/Test.Template.html` | Distribución activa/configuración/documentación | 430 | 14 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/Training/Training.Client.js` | Distribución activa/configuración/documentación | 92862 | 2072 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/Training/Training.Styles.css` | Distribución activa/configuración/documentación | 83474 | 2739 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/Training/Training.Styles.less` | Distribución activa/configuración/documentación | 83476 | 2740 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/Training/Training.Template.html` | Distribución activa/configuración/documentación | 30202 | 477 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/TrainingTopics/TrainingTopics.Client.js` | Distribución activa/configuración/documentación | 91289 | 2005 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/TrainingTopics/TrainingTopics.Styles.css` | Distribución activa/configuración/documentación | 28147 | 966 | Sí |
| `XMLModelProvider/Templex/Packages/Chess/Views/TrainingTopics/TrainingTopics.Template.html` | Distribución activa/configuración/documentación | 23807 | 393 | Sí |
| `XMLModelProvider/tests/board-selection-priority.js` | Distribución activa/configuración/documentación | 1535 | 23 | Sí |
| `XMLModelProvider/tests/classroom-board-readiness-http.cjs` | Distribución activa/configuración/documentación | 3949 | 47 | Sí |
| `XMLModelProvider/tests/classroom-board-readiness.cjs` | Distribución activa/configuración/documentación | 7421 | 118 | Sí |
| `XMLModelProvider/tests/classroom-capture-locked-upload.cjs` | Distribución activa/configuración/documentación | 3477 | 59 | No |
| `XMLModelProvider/tests/classroom-capture-locked-upload.ps1` | Distribución activa/configuración/documentación | 910 | 15 | No |
| `XMLModelProvider/tests/classroom-capture-recovery.cjs` | Distribución activa/configuración/documentación | 9201 | 143 | No |
| `XMLModelProvider/tests/classroom-chat-bootstrap.cjs` | Distribución activa/configuración/documentación | 894 | 16 | No |
| `XMLModelProvider/tests/classroom-chat-outbox.js` | Distribución activa/configuración/documentación | 4774 | 72 | Sí |
| `XMLModelProvider/tests/classroom-chat-sync.js` | Distribución activa/configuración/documentación | 7381 | 133 | Sí |
| `XMLModelProvider/tests/classroom-control-revision.js` | Distribución activa/configuración/documentación | 2289 | 45 | Sí |
| `XMLModelProvider/tests/classroom-control-stamp.js` | Distribución activa/configuración/documentación | 1303 | 25 | Sí |
| `XMLModelProvider/tests/classroom-edit-turn.js` | Distribución activa/configuración/documentación | 4703 | 86 | Sí |
| `XMLModelProvider/tests/classroom-en-passant-history.js` | Distribución activa/configuración/documentación | 7362 | 136 | Sí |
| `XMLModelProvider/tests/classroom-move-ack.js` | Distribución activa/configuración/documentación | 1918 | 41 | Sí |
| `XMLModelProvider/tests/classroom-move-dedup.js` | Distribución activa/configuración/documentación | 3495 | 83 | Sí |
| `XMLModelProvider/tests/classroom-move-numbering.js` | Distribución activa/configuración/documentación | 3102 | 53 | Sí |
| `XMLModelProvider/tests/classroom-move-recovery.js` | Distribución activa/configuración/documentación | 3558 | 92 | Sí |
| `XMLModelProvider/tests/classroom-navigation-ack.js` | Distribución activa/configuración/documentación | 1596 | 33 | Sí |
| `XMLModelProvider/tests/classroom-recorder-http.cjs` | Distribución activa/configuración/documentación | 2836 | 45 | Sí |
| `XMLModelProvider/tests/classroom-recorder.js` | Distribución activa/configuración/documentación | 6786 | 76 | Sí |
| `XMLModelProvider/tests/classroom-resync-retry.js` | Distribución activa/configuración/documentación | 1663 | 32 | Sí |
| `XMLModelProvider/tests/classroom-session-lifecycle.ps1` | Distribución activa/configuración/documentación | 2592 | 48 | Sí |
| `XMLModelProvider/tests/classroom-snapshot-playable.js` | Distribución activa/configuración/documentación | 1976 | 43 | Sí |
| `XMLModelProvider/tests/inspect-chat-session-metadata.ps1` | Distribución activa/configuración/documentación | 1490 | 19 | Sí |
| `XMLModelProvider/tests/measure-local-chat-delivery.cjs` | Distribución activa/configuración/documentación | 5997 | 90 | Sí |
| `XMLModelProvider/tests/measure-local-chat-delivery.ps1` | Distribución activa/configuración/documentación | 1660 | 29 | Sí |
| `XMLModelProvider/tests/measure-local-chat-http.cjs` | Distribución activa/configuración/documentación | 3923 | 56 | Sí |
| `XMLModelProvider/tests/measure-local-chat-sql.ps1` | Distribución activa/configuración/documentación | 2844 | 44 | Sí |
| `XMLModelProvider/tests/training-rush-replay.js` | Distribución activa/configuración/documentación | 11183 | 196 | Sí |
| `XMLModelProvider/Themes/basicblue/Fonts/glyphicons-halflings-regular.woff` | Distribución activa/configuración/documentación | 23424 | — | Sí |
| `XMLModelProvider/Themes/basicblue/Images/BackG/Fondo.jpg` | Distribución activa/configuración/documentación | 131237 | — | Sí |
| `XMLModelProvider/Themes/basicblue/Images/Elements/asterisk.png` | Distribución activa/configuración/documentación | 422 | — | Sí |
| `XMLModelProvider/Themes/basicblue/Images/Elements/download.png` | Distribución activa/configuración/documentación | 471 | — | Sí |
| `XMLModelProvider/Themes/basicblue/Images/Elements/LogoEnv.png` | Distribución activa/configuración/documentación | 2137 | — | Sí |
| `XMLModelProvider/Themes/basicblue/Images/Logo/LogoRoche.png` | Distribución activa/configuración/documentación | 1200 | — | Sí |
| `XMLModelProvider/Themes/basicblue/Images/Toolbar/edit_layout.png` | Distribución activa/configuración/documentación | 700 | — | Sí |
| `XMLModelProvider/Themes/basicblue/Images/Toolbar/view_entity.png` | Distribución activa/configuración/documentación | 754 | — | Sí |
| `XMLModelProvider/Themes/basicblue/Scripts/Custom/CustomMain.js` | Distribución activa/configuración/documentación | 115 | 3 | Sí |
| `XMLModelProvider/Themes/basicblue/Styles/BrowseStyles.css` | Distribución activa/configuración/documentación | 10072 | 497 | Sí |
| `XMLModelProvider/Themes/basicblue/Styles/custimg/applogo.png` | Distribución activa/configuración/documentación | 401 | — | Sí |
| `XMLModelProvider/Themes/basicblue/Styles/custimg/logo.png` | Distribución activa/configuración/documentación | 3431 | — | Sí |
| `XMLModelProvider/Themes/basicblue/Styles/EditStyles.css` | Distribución activa/configuración/documentación | 9611 | 432 | Sí |
| `XMLModelProvider/Themes/basicblue/Styles/EnvSelStyles.css` | Distribución activa/configuración/documentación | 4274 | 213 | Sí |
| `XMLModelProvider/Themes/basicblue/Styles/images/ui-bg_flat_0_aaaaaa_40x100.png` | Distribución activa/configuración/documentación | 251 | — | Sí |
| `XMLModelProvider/Themes/basicblue/Styles/images/ui-bg_flat_55_fbec88_40x100.png` | Distribución activa/configuración/documentación | 261 | — | Sí |
| `XMLModelProvider/Themes/basicblue/Styles/images/ui-bg_glass_75_d0e5f5_1x400.png` | Distribución activa/configuración/documentación | 375 | — | Sí |
| `XMLModelProvider/Themes/basicblue/Styles/images/ui-bg_glass_85_dfeffc_1x400.png` | Distribución activa/configuración/documentación | 380 | — | Sí |
| `XMLModelProvider/Themes/basicblue/Styles/images/ui-bg_glass_95_fef1ec_1x400.png` | Distribución activa/configuración/documentación | 371 | — | Sí |
| `XMLModelProvider/Themes/basicblue/Styles/images/ui-bg_gloss-wave_55_5c9ccc_500x100.png` | Distribución activa/configuración/documentación | 5863 | — | Sí |
| `XMLModelProvider/Themes/basicblue/Styles/images/ui-bg_inset-hard_100_f5f8f9_1x100.png` | Distribución activa/configuración/documentación | 372 | — | Sí |
| `XMLModelProvider/Themes/basicblue/Styles/images/ui-bg_inset-hard_100_fcfdfd_1x100.png` | Distribución activa/configuración/documentación | 331 | — | Sí |
| `XMLModelProvider/Themes/basicblue/Styles/images/ui-icons_217bc0_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | Sí |
| `XMLModelProvider/Themes/basicblue/Styles/images/ui-icons_2e83ff_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | Sí |
| `XMLModelProvider/Themes/basicblue/Styles/images/ui-icons_469bdd_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | Sí |
| `XMLModelProvider/Themes/basicblue/Styles/images/ui-icons_6da8d5_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | Sí |
| `XMLModelProvider/Themes/basicblue/Styles/images/ui-icons_cd0a0a_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | Sí |
| `XMLModelProvider/Themes/basicblue/Styles/images/ui-icons_d8e7f3_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | Sí |
| `XMLModelProvider/Themes/basicblue/Styles/images/ui-icons_f9bd01_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | Sí |
| `XMLModelProvider/Themes/basicblue/Styles/jquery-ui.css` | Distribución activa/configuración/documentación | 35922 | 1199 | Sí |
| `XMLModelProvider/Themes/basicblue/Styles/LoginStyles.css` | Distribución activa/configuración/documentación | 3222 | 155 | Sí |
| `XMLModelProvider/Themes/basicblue/Styles/MainStyles.css` | Distribución activa/configuración/documentación | 9441 | 481 | Sí |
| `XMLModelProvider/Themes/basicblue/Styles/Site.css` | Distribución activa/configuración/documentación | 4258 | 294 | Sí |
| `XMLModelProvider/Themes/basicblue/Styles/Styles.css` | Distribución activa/configuración/documentación | 13563 | 720 | Sí |
| `XMLModelProvider/Themes/basicblue/Styles/themes/default/32px.png` | Distribución activa/configuración/documentación | 3121 | — | Sí |
| `XMLModelProvider/Themes/basicblue/Styles/themes/default/40px.png` | Distribución activa/configuración/documentación | 1880 | — | Sí |
| `XMLModelProvider/Themes/basicblue/Styles/themes/default/style.css` | Distribución activa/configuración/documentación | 29554 | 989 | Sí |
| `XMLModelProvider/Themes/basicblue/Styles/themes/default/style.min.css` | Distribución activa/configuración/documentación | 24311 | 1 | Sí |
| `XMLModelProvider/Themes/basicblue/Styles/themes/default/throbber.gif` | Distribución activa/configuración/documentación | 1720 | — | Sí |
| `XMLModelProvider/Themes/capitalsoft/fonts/fa-regular-400 old.woff` | Distribución activa/configuración/documentación | 14672 | — | Sí |
| `XMLModelProvider/Themes/capitalsoft/fonts/fa-regular-400.woff` | Distribución activa/configuración/documentación | 18112 | — | Sí |
| `XMLModelProvider/Themes/capitalsoft/fonts/fa-solid-900 old.woff` | Distribución activa/configuración/documentación | 55484 | — | Sí |
| `XMLModelProvider/Themes/capitalsoft/fonts/fa-solid-900.woff` | Distribución activa/configuración/documentación | 104004 | — | Sí |
| `XMLModelProvider/Themes/capitalsoft/fonts/fontawesome-webfont.woff` | Distribución activa/configuración/documentación | 98024 | — | Sí |
| `XMLModelProvider/Themes/capitalsoft/fonts/glyphicons-halflings-regular.woff` | Distribución activa/configuración/documentación | 23424 | — | Sí |
| `XMLModelProvider/Themes/capitalsoft/Images/backg.jpg` | Distribución activa/configuración/documentación | 306917 | — | Sí |
| `XMLModelProvider/Themes/capitalsoft/Images/BackG/Fondo.jpg` | Distribución activa/configuración/documentación | 435136 | — | Sí |
| `XMLModelProvider/Themes/capitalsoft/Images/Logo/Logo.png` | Distribución activa/configuración/documentación | 15308 | — | Sí |
| `XMLModelProvider/Themes/capitalsoft/Styles/BrowseStyles.css` | Distribución activa/configuración/documentación | 12162 | 387 | Sí |
| `XMLModelProvider/Themes/capitalsoft/Styles/BrowseStyles.less` | Distribución activa/configuración/documentación | 10576 | 407 | Sí |
| `XMLModelProvider/Themes/capitalsoft/Styles/BrowseStyles.min.css` | Distribución activa/configuración/documentación | 9950 | 1 | Sí |
| `XMLModelProvider/Themes/capitalsoft/Styles/components.css` | Distribución activa/configuración/documentación | 338 | 13 | Sí |
| `XMLModelProvider/Themes/capitalsoft/Styles/components.less` | Distribución activa/configuración/documentación | 1607 | 74 | Sí |
| `XMLModelProvider/Themes/capitalsoft/Styles/components.min.css` | Distribución activa/configuración/documentación | 232 | 1 | Sí |
| `XMLModelProvider/Themes/capitalsoft/Styles/EditStyles.css` | Distribución activa/configuración/documentación | 11924 | 403 | Sí |
| `XMLModelProvider/Themes/capitalsoft/Styles/EditStyles.less` | Distribución activa/configuración/documentación | 12678 | 476 | Sí |
| `XMLModelProvider/Themes/capitalsoft/Styles/EditStyles.min.css` | Distribución activa/configuración/documentación | 9469 | 1 | Sí |
| `XMLModelProvider/Themes/capitalsoft/Styles/LoginStyles.css` | Distribución activa/configuración/documentación | 5217 | 255 | Sí |
| `XMLModelProvider/Themes/capitalsoft/Styles/LoginStyles.less` | Distribución activa/configuración/documentación | 5726 | 298 | Sí |
| `XMLModelProvider/Themes/capitalsoft/Styles/LoginStyles.min.css` | Distribución activa/configuración/documentación | 3368 | 1 | Sí |
| `XMLModelProvider/Themes/capitalsoft/Styles/MainStyles.css` | Distribución activa/configuración/documentación | 31426 | 895 | Sí |
| `XMLModelProvider/Themes/capitalsoft/Styles/MainStyles.css.map` | Distribución activa/configuración/documentación | 11210 | — | Sí |
| `XMLModelProvider/Themes/capitalsoft/Styles/MainStyles.less` | Distribución activa/configuración/documentación | 37681 | 1014 | Sí |
| `XMLModelProvider/Themes/capitalsoft/Styles/MainStyles.min.css` | Distribución activa/configuración/documentación | 24333 | 1 | Sí |
| `XMLModelProvider/Themes/capitalsoft/Styles/PassChangeStyles.css` | Distribución activa/configuración/documentación | 9379 | 437 | Sí |
| `XMLModelProvider/Themes/capitalsoft/Styles/Styles.css` | Distribución activa/configuración/documentación | 10317 | 416 | Sí |
| `XMLModelProvider/Themes/capitalsoft/Styles/Styles.less` | Distribución activa/configuración/documentación | 11594 | 503 | Sí |
| `XMLModelProvider/Themes/capitalsoft/Styles/Styles.min.css` | Distribución activa/configuración/documentación | 8073 | 1 | Sí |
| `XMLModelProvider/Themes/capitalsoft/Styles/variables.css` | Distribución activa/configuración/documentación | 68 | 2 | Sí |
| `XMLModelProvider/Themes/capitalsoft/Styles/variables.less` | Distribución activa/configuración/documentación | 1436 | 56 | Sí |
| `XMLModelProvider/Themes/capitalsoft/Styles/variables.min.css` | Distribución activa/configuración/documentación | 3 | 0 | Sí |
| `XMLModelProvider/Themes/compactblue/fonts/fa-regular-400 old.woff` | Distribución activa/configuración/documentación | 14672 | — | Sí |
| `XMLModelProvider/Themes/compactblue/fonts/fa-regular-400.woff` | Distribución activa/configuración/documentación | 18112 | — | Sí |
| `XMLModelProvider/Themes/compactblue/fonts/fa-solid-900 old.woff` | Distribución activa/configuración/documentación | 55484 | — | Sí |
| `XMLModelProvider/Themes/compactblue/fonts/fa-solid-900.woff` | Distribución activa/configuración/documentación | 104004 | — | Sí |
| `XMLModelProvider/Themes/compactblue/fonts/fontawesome-webfont.woff` | Distribución activa/configuración/documentación | 98024 | — | Sí |
| `XMLModelProvider/Themes/compactblue/fonts/glyphicons-halflings-regular.woff` | Distribución activa/configuración/documentación | 23424 | — | Sí |
| `XMLModelProvider/Themes/compactblue/images/backg.jpg` | Distribución activa/configuración/documentación | 306917 | — | Sí |
| `XMLModelProvider/Themes/compactblue/images/BackG/Fondo.jpg` | Distribución activa/configuración/documentación | 435136 | — | Sí |
| `XMLModelProvider/Themes/compactblue/Styles/BrowseStyles.css` | Distribución activa/configuración/documentación | 11746 | 380 | Sí |
| `XMLModelProvider/Themes/compactblue/Styles/BrowseStyles.css.map` | Distribución activa/configuración/documentación | 4843 | — | Sí |
| `XMLModelProvider/Themes/compactblue/Styles/BrowseStyles.less` | Distribución activa/configuración/documentación | 10360 | 400 | Sí |
| `XMLModelProvider/Themes/compactblue/Styles/BrowseStyles.min.css` | Distribución activa/configuración/documentación | 9417 | 1 | Sí |
| `XMLModelProvider/Themes/compactblue/Styles/BrowseStylesx.css` | Distribución activa/configuración/documentación | 6041 | 300 | Sí |
| `XMLModelProvider/Themes/compactblue/Styles/components.css` | Distribución activa/configuración/documentación | 251 | 10 | Sí |
| `XMLModelProvider/Themes/compactblue/Styles/components.css.map` | Distribución activa/configuración/documentación | 78 | — | Sí |
| `XMLModelProvider/Themes/compactblue/Styles/components.less` | Distribución activa/configuración/documentación | 1309 | 55 | Sí |
| `XMLModelProvider/Themes/compactblue/Styles/components.min.css` | Distribución activa/configuración/documentación | 3 | 0 | Sí |
| `XMLModelProvider/Themes/compactblue/Styles/EditStyles.css` | Distribución activa/configuración/documentación | 12084 | 403 | Sí |
| `XMLModelProvider/Themes/compactblue/Styles/EditStyles.css.map` | Distribución activa/configuración/documentación | 5019 | — | Sí |
| `XMLModelProvider/Themes/compactblue/Styles/EditStyles.less` | Distribución activa/configuración/documentación | 12523 | 468 | Sí |
| `XMLModelProvider/Themes/compactblue/Styles/EditStyles.min.css` | Distribución activa/configuración/documentación | 9794 | 1 | Sí |
| `XMLModelProvider/Themes/compactblue/Styles/LoginStyles.css` | Distribución activa/configuración/documentación | 3698 | 190 | Sí |
| `XMLModelProvider/Themes/compactblue/Styles/LoginStyles.css.map` | Distribución activa/configuración/documentación | 2575 | — | Sí |
| `XMLModelProvider/Themes/compactblue/Styles/LoginStyles.less` | Distribución activa/configuración/documentación | 7230 | 372 | Sí |
| `XMLModelProvider/Themes/compactblue/Styles/LoginStyles.min.css` | Distribución activa/configuración/documentación | 4056 | 1 | Sí |
| `XMLModelProvider/Themes/compactblue/Styles/MainStyles.css` | Distribución activa/configuración/documentación | 29281 | 827 | Sí |
| `XMLModelProvider/Themes/compactblue/Styles/MainStyles.css.map` | Distribución activa/configuración/documentación | 11603 | — | Sí |
| `XMLModelProvider/Themes/compactblue/Styles/MainStyles.less` | Distribución activa/configuración/documentación | 34856 | 932 | Sí |
| `XMLModelProvider/Themes/compactblue/Styles/MainStyles.min.css` | Distribución activa/configuración/documentación | 23459 | 1 | Sí |
| `XMLModelProvider/Themes/compactblue/Styles/PassChangeStyles.css` | Distribución activa/configuración/documentación | 9379 | 437 | Sí |
| `XMLModelProvider/Themes/compactblue/Styles/Styles.css` | Distribución activa/configuración/documentación | 8237 | 341 | Sí |
| `XMLModelProvider/Themes/compactblue/Styles/Styles.css.map` | Distribución activa/configuración/documentación | 3270 | — | Sí |
| `XMLModelProvider/Themes/compactblue/Styles/Styles.less` | Distribución activa/configuración/documentación | 9265 | 420 | Sí |
| `XMLModelProvider/Themes/compactblue/Styles/Styles.min.css` | Distribución activa/configuración/documentación | 6120 | 1 | Sí |
| `XMLModelProvider/Themes/compactblue/Styles/variables.css` | Distribución activa/configuración/documentación | 294 | 11 | Sí |
| `XMLModelProvider/Themes/compactblue/Styles/variables.css.map` | Distribución activa/configuración/documentación | 77 | — | Sí |
| `XMLModelProvider/Themes/compactblue/Styles/variables.less` | Distribución activa/configuración/documentación | 1659 | 57 | Sí |
| `XMLModelProvider/Themes/compactblue/Styles/variables.min.css` | Distribución activa/configuración/documentación | 3 | 0 | Sí |
| `XMLModelProvider/Themes/darkembedded/fonts/fa-regular-400 old.woff` | Distribución activa/configuración/documentación | 14672 | — | Sí |
| `XMLModelProvider/Themes/darkembedded/fonts/fa-regular-400.woff` | Distribución activa/configuración/documentación | 18112 | — | Sí |
| `XMLModelProvider/Themes/darkembedded/fonts/fa-solid-900 old.woff` | Distribución activa/configuración/documentación | 55484 | — | Sí |
| `XMLModelProvider/Themes/darkembedded/fonts/fa-solid-900.woff` | Distribución activa/configuración/documentación | 95436 | — | Sí |
| `XMLModelProvider/Themes/darkembedded/fonts/fontawesome-webfont.woff` | Distribución activa/configuración/documentación | 98024 | — | Sí |
| `XMLModelProvider/Themes/darkembedded/fonts/glyphicons-halflings-regular.woff` | Distribución activa/configuración/documentación | 23424 | — | Sí |
| `XMLModelProvider/Themes/darkembedded/images/backg 2.jpg` | Distribución activa/configuración/documentación | 18260 | — | Sí |
| `XMLModelProvider/Themes/darkembedded/images/backg.jpg` | Distribución activa/configuración/documentación | 306917 | — | Sí |
| `XMLModelProvider/Themes/darkembedded/Styles/BrowseStyles.css` | Distribución activa/configuración/documentación | 13007 | 424 | Sí |
| `XMLModelProvider/Themes/darkembedded/Styles/BrowseStyles.css.map` | Distribución activa/configuración/documentación | 5199 | — | Sí |
| `XMLModelProvider/Themes/darkembedded/Styles/BrowseStyles.less` | Distribución activa/configuración/documentación | 11661 | 443 | Sí |
| `XMLModelProvider/Themes/darkembedded/Styles/BrowseStyles.min.css` | Distribución activa/configuración/documentación | 9443 | 1 | Sí |
| `XMLModelProvider/Themes/darkembedded/Styles/BrowseStylesx.css` | Distribución activa/configuración/documentación | 6041 | 300 | Sí |
| `XMLModelProvider/Themes/darkembedded/Styles/components.css` | Distribución activa/configuración/documentación | 295 | 11 | Sí |
| `XMLModelProvider/Themes/darkembedded/Styles/components.css.map` | Distribución activa/configuración/documentación | 78 | — | Sí |
| `XMLModelProvider/Themes/darkembedded/Styles/components.less` | Distribución activa/configuración/documentación | 1210 | 58 | Sí |
| `XMLModelProvider/Themes/darkembedded/Styles/components.min.css` | Distribución activa/configuración/documentación | 3 | 0 | Sí |
| `XMLModelProvider/Themes/darkembedded/Styles/EditStyles.css` | Distribución activa/configuración/documentación | 13611 | 451 | Sí |
| `XMLModelProvider/Themes/darkembedded/Styles/EditStyles.css.map` | Distribución activa/configuración/documentación | 4927 | — | Sí |
| `XMLModelProvider/Themes/darkembedded/Styles/EditStyles.less` | Distribución activa/configuración/documentación | 14187 | 518 | Sí |
| `XMLModelProvider/Themes/darkembedded/Styles/EditStyles.min.css` | Distribución activa/configuración/documentación | 8704 | 1 | Sí |
| `XMLModelProvider/Themes/darkembedded/Styles/formsBase.css` | Distribución activa/configuración/documentación | 402 | 10 | Sí |
| `XMLModelProvider/Themes/darkembedded/Styles/formsBase.css.map` | Distribución activa/configuración/documentación | 129 | — | Sí |
| `XMLModelProvider/Themes/darkembedded/Styles/formsBase.less` | Distribución activa/configuración/documentación | 485 | 17 | Sí |
| `XMLModelProvider/Themes/darkembedded/Styles/formsBase.min.css` | Distribución activa/configuración/documentación | 3 | 0 | Sí |
| `XMLModelProvider/Themes/darkembedded/Styles/grid.css` | Distribución activa/configuración/documentación | 401 | 12 | Sí |
| `XMLModelProvider/Themes/darkembedded/Styles/grid.css.map` | Distribución activa/configuración/documentación | 181 | — | Sí |
| `XMLModelProvider/Themes/darkembedded/Styles/grid.less` | Distribución activa/configuración/documentación | 430 | 18 | Sí |
| `XMLModelProvider/Themes/darkembedded/Styles/grid.min.css` | Distribución activa/configuración/documentación | 126 | 1 | Sí |
| `XMLModelProvider/Themes/darkembedded/Styles/MainStyles.css` | Distribución activa/configuración/documentación | 29199 | 827 | Sí |
| `XMLModelProvider/Themes/darkembedded/Styles/MainStyles.css.map` | Distribución activa/configuración/documentación | 11651 | — | Sí |
| `XMLModelProvider/Themes/darkembedded/Styles/MainStyles.less` | Distribución activa/configuración/documentación | 34637 | 932 | Sí |
| `XMLModelProvider/Themes/darkembedded/Styles/MainStyles.min.css` | Distribución activa/configuración/documentación | 23137 | 1 | Sí |
| `XMLModelProvider/Themes/darkembedded/Styles/PassChangeStyles.css` | Distribución activa/configuración/documentación | 8335 | 402 | Sí |
| `XMLModelProvider/Themes/darkembedded/Styles/Styles.css` | Distribución activa/configuración/documentación | 8938 | 358 | Sí |
| `XMLModelProvider/Themes/darkembedded/Styles/Styles.css.map` | Distribución activa/configuración/documentación | 3497 | — | Sí |
| `XMLModelProvider/Themes/darkembedded/Styles/Styles.less` | Distribución activa/configuración/documentación | 9603 | 421 | Sí |
| `XMLModelProvider/Themes/darkembedded/Styles/Styles.min.css` | Distribución activa/configuración/documentación | 6287 | 1 | Sí |
| `XMLModelProvider/Themes/darkembedded/Styles/variables.css` | Distribución activa/configuración/documentación | 294 | 11 | Sí |
| `XMLModelProvider/Themes/darkembedded/Styles/variables.css.map` | Distribución activa/configuración/documentación | 77 | — | Sí |
| `XMLModelProvider/Themes/darkembedded/Styles/variables.less` | Distribución activa/configuración/documentación | 1583 | 53 | Sí |
| `XMLModelProvider/Themes/darkembedded/Styles/variables.min.css` | Distribución activa/configuración/documentación | 3 | 0 | Sí |
| `XMLModelProvider/Themes/darkgray/Images/BackG/AppIcon.png` | Distribución activa/configuración/documentación | 6354 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/BackG/BackG2.jpg` | Distribución activa/configuración/documentación | 87556 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/BackG/ItemBG.jpg` | Distribución activa/configuración/documentación | 14361 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/BackG/Logo.png` | Distribución activa/configuración/documentación | 19023 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/BackG/LogoSmall.png` | Distribución activa/configuración/documentación | 5026 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Chequeos/Adjunto.png` | Distribución activa/configuración/documentación | 952 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Chequeos/Aprobado.png` | Distribución activa/configuración/documentación | 922 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Chequeos/Confirmado.png` | Distribución activa/configuración/documentación | 873 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Chequeos/Editar.jpg` | Distribución activa/configuración/documentación | 876 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Chequeos/Escalonado.png` | Distribución activa/configuración/documentación | 915 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Chequeos/Ficha.png` | Distribución activa/configuración/documentación | 893 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Chequeos/Fisico.png` | Distribución activa/configuración/documentación | 847 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Chequeos/Informe.png` | Distribución activa/configuración/documentación | 863 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Chequeos/Logo.png` | Distribución activa/configuración/documentación | 6250 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Chequeos/Masiva.png` | Distribución activa/configuración/documentación | 674 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Chequeos/Reevaluacion.png` | Distribución activa/configuración/documentación | 872 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Chequeos/Reprogramado.png` | Distribución activa/configuración/documentación | 782 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Diagram/gear_ok.png` | Distribución activa/configuración/documentación | 1854 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Diagram/gear.png` | Distribución activa/configuración/documentación | 1741 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Diagram/pin_green.png` | Distribución activa/configuración/documentación | 1082 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Diagram/pin_grey.png` | Distribución activa/configuración/documentación | 1036 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Elements/acceso.png` | Distribución activa/configuración/documentación | 889 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Elements/area.png` | Distribución activa/configuración/documentación | 898 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Elements/audit.png` | Distribución activa/configuración/documentación | 856 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Elements/centro_fis.png` | Distribución activa/configuración/documentación | 877 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Elements/chequeo_ocu.png` | Distribución activa/configuración/documentación | 765 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Elements/chequeo_pos.png` | Distribución activa/configuración/documentación | 776 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Elements/chequeo_pre.png` | Distribución activa/configuración/documentación | 772 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Elements/chequeo.png` | Distribución activa/configuración/documentación | 891 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Elements/clin.png` | Distribución activa/configuración/documentación | 882 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Elements/clinica.png` | Distribución activa/configuración/documentación | 882 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Elements/cron.png` | Distribución activa/configuración/documentación | 929 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Elements/download.png` | Distribución activa/configuración/documentación | 471 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Elements/examen.png` | Distribución activa/configuración/documentación | 917 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Elements/folder.png` | Distribución activa/configuración/documentación | 795 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Elements/grup.png` | Distribución activa/configuración/documentación | 954 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Elements/grupo.png` | Distribución activa/configuración/documentación | 954 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Elements/info.png` | Distribución activa/configuración/documentación | 875 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Elements/inicio.png` | Distribución activa/configuración/documentación | 883 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Elements/line.png` | Distribución activa/configuración/documentación | 922 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Elements/linea.png` | Distribución activa/configuración/documentación | 922 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Elements/misc_link.png` | Distribución activa/configuración/documentación | 594 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Elements/misc.png` | Distribución activa/configuración/documentación | 898 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Elements/perfil.png` | Distribución activa/configuración/documentación | 854 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Elements/peri.png` | Distribución activa/configuración/documentación | 929 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Elements/periodo_vis.png` | Distribución activa/configuración/documentación | 954 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Elements/periodo.png` | Distribución activa/configuración/documentación | 929 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Elements/report.png` | Distribución activa/configuración/documentación | 906 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Elements/sede.png` | Distribución activa/configuración/documentación | 877 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Elements/user.png` | Distribución activa/configuración/documentación | 828 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Elements/usuario.png` | Distribución activa/configuración/documentación | 787 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Elements4/chequeo.png` | Distribución activa/configuración/documentación | 3225 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Elements4/cron.png` | Distribución activa/configuración/documentación | 4123 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Elements4/env.png` | Distribución activa/configuración/documentación | 4982 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Elements4/user.png` | Distribución activa/configuración/documentación | 1695 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Examenes/ConProtocolo.png` | Distribución activa/configuración/documentación | 893 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Gradients/AccHeader - Copy.jpg` | Distribución activa/configuración/documentación | 640 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Gradients/AccHeader.jpg` | Distribución activa/configuración/documentación | 634 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Gradients/AccHeaderSel.jpg` | Distribución activa/configuración/documentación | 651 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Gradients/catalogos.png` | Distribución activa/configuración/documentación | 1726 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Gradients/configuracion.png` | Distribución activa/configuración/documentación | 1643 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Gradients/Content.jpg` | Distribución activa/configuración/documentación | 787 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Gradients/EditBackG.jpg` | Distribución activa/configuración/documentación | 805 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Gradients/EditToolbar.jpg` | Distribución activa/configuración/documentación | 632 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Gradients/GridHeader.jpg` | Distribución activa/configuración/documentación | 619 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Gradients/GridTBSep.png` | Distribución activa/configuración/documentación | 261 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Gradients/GridToolbar.jpg` | Distribución activa/configuración/documentación | 638 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Gradients/LinkGroup.jpg` | Distribución activa/configuración/documentación | 636 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Gradients/logo2.JPG` | Distribución activa/configuración/documentación | 19628 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Gradients/logoSmall.png` | Distribución activa/configuración/documentación | 6744 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Gradients/MainTitle - Copy.jpg` | Distribución activa/configuración/documentación | 649 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Gradients/MainTitle.jpg` | Distribución activa/configuración/documentación | 650 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Gradients/MainTitleRight - Copy.jpg` | Distribución activa/configuración/documentación | 1754 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Gradients/MainTitleRight.jpg` | Distribución activa/configuración/documentación | 3034 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Gradients/MainTitleRight.png` | Distribución activa/configuración/documentación | 8495 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Gradients/MainToolbar.jpg` | Distribución activa/configuración/documentación | 636 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Gradients/operaciones.png` | Distribución activa/configuración/documentación | 1717 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Gradients/reportes.png` | Distribución activa/configuración/documentación | 1594 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Gradients/required.png` | Distribución activa/configuración/documentación | 126 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Gradients/seguridad.png` | Distribución activa/configuración/documentación | 1457 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Gradients/Title2.jpg` | Distribución activa/configuración/documentación | 634 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Loading/EvolverLoading.gif` | Distribución activa/configuración/documentación | 13300 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Login/BoxTitle.png` | Distribución activa/configuración/documentación | 14591 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Login/EvolverLogo.png` | Distribución activa/configuración/documentación | 61014 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Login/EvolverLogoSmall old.png` | Distribución activa/configuración/documentación | 12750 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Login/EvolverLogoSmall.png` | Distribución activa/configuración/documentación | 32132 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Login/login_pic.jpg` | Distribución activa/configuración/documentación | 177033 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Login/LoginBGGrad.jpg` | Distribución activa/configuración/documentación | 902 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Login/LoginBGGrad.png` | Distribución activa/configuración/documentación | 315 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Login/LoginBox.png` | Distribución activa/configuración/documentación | 33791 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Login/logoIP - Copy.png` | Distribución activa/configuración/documentación | 32132 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Login/vert_line.jpg` | Distribución activa/configuración/documentación | 878 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Pager/GotoFirst.gif` | Distribución activa/configuración/documentación | 927 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Pager/GotoLast.gif` | Distribución activa/configuración/documentación | 931 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Pager/GotoNext.gif` | Distribución activa/configuración/documentación | 882 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Pager/GotoPrevious.gif` | Distribución activa/configuración/documentación | 883 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Pages/lock_ok.png` | Distribución activa/configuración/documentación | 1554 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Tabs/header_back.gif` | Distribución activa/configuración/documentación | 42 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Tabs/tab_back_active.gif` | Distribución activa/configuración/documentación | 52 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Tabs/tab_back.jpg` | Distribución activa/configuración/documentación | 632 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Toolbar/aceptar.png` | Distribución activa/configuración/documentación | 822 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Toolbar/anular.png` | Distribución activa/configuración/documentación | 914 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Toolbar/anular2.png` | Distribución activa/configuración/documentación | 757 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Toolbar/asistencia.png` | Distribución activa/configuración/documentación | 928 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Toolbar/buscar.png` | Distribución activa/configuración/documentación | 844 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Toolbar/cargar_result.png` | Distribución activa/configuración/documentación | 905 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Toolbar/cerrar.png` | Distribución activa/configuración/documentación | 892 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Toolbar/confirmado.png` | Distribución activa/configuración/documentación | 896 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Toolbar/conforme.png` | Distribución activa/configuración/documentación | 691 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Toolbar/default.png` | Distribución activa/configuración/documentación | 949 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Toolbar/dropdown.png` | Distribución activa/configuración/documentación | 170 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Toolbar/dude3.png` | Distribución activa/configuración/documentación | 787 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Toolbar/edit_layout.png` | Distribución activa/configuración/documentación | 700 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Toolbar/edit.png` | Distribución activa/configuración/documentación | 401 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Toolbar/enviar.png` | Distribución activa/configuración/documentación | 943 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Toolbar/excel.png` | Distribución activa/configuración/documentación | 464 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Toolbar/filtro.png` | Distribución activa/configuración/documentación | 938 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Toolbar/gears.png` | Distribución activa/configuración/documentación | 1643 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Toolbar/grabar_cerrar.png` | Distribución activa/configuración/documentación | 922 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Toolbar/grabar_nuevo.png` | Distribución activa/configuración/documentación | 815 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Toolbar/grabar.png` | Distribución activa/configuración/documentación | 876 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Toolbar/limpiar.png` | Distribución activa/configuración/documentación | 955 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Toolbar/nuevo.png` | Distribución activa/configuración/documentación | 702 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Toolbar/nuevo2.png` | Distribución activa/configuración/documentación | 729 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Toolbar/nuevo3.png` | Distribución activa/configuración/documentación | 753 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Toolbar/rechazar.png` | Distribución activa/configuración/documentación | 796 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Toolbar/reg_result.png` | Distribución activa/configuración/documentación | 894 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Toolbar/regdoc.png` | Distribución activa/configuración/documentación | 863 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Toolbar/reprogramar.png` | Distribución activa/configuración/documentación | 915 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Toolbar/revisado.png` | Distribución activa/configuración/documentación | 664 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Toolbar/solicitar.png` | Distribución activa/configuración/documentación | 961 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Toolbar/unir.png` | Distribución activa/configuración/documentación | 797 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Toolbar/upload.png` | Distribución activa/configuración/documentación | 956 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Toolbar/view_entity.png` | Distribución activa/configuración/documentación | 754 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Images/Toolbar/wait.png` | Distribución activa/configuración/documentación | 965 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/bootstrap/bootstrap-grid.css` | Distribución activa/configuración/documentación | 26848 | 1339 | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/bootstrap/bootstrap-grid.css.map` | Distribución activa/configuración/documentación | 31527 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/bootstrap/bootstrap-grid.min.css` | Distribución activa/configuración/documentación | 18528 | 1 | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/bootstrap/bootstrap-grid.min.css.map` | Distribución activa/configuración/documentación | 12300 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/bootstrap/bootstrap-reboot.css` | Distribución activa/configuración/documentación | 6374 | 459 | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/bootstrap/bootstrap-reboot.css.map` | Distribución activa/configuración/documentación | 9322 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/bootstrap/bootstrap-reboot.min.css` | Distribución activa/configuración/documentación | 4707 | 1 | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/bootstrap/bootstrap-reboot.min.css.map` | Distribución activa/configuración/documentación | 2668 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/bootstrap/bootstrap.css` | Distribución activa/configuración/documentación | 201057 | 9320 | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/bootstrap/bootstrap.css.map` | Distribución activa/configuración/documentación | 235595 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/bootstrap/bootstrap.min.css` | Distribución activa/configuración/documentación | 151001 | 6 | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/bootstrap/bootstrap.min.css.map` | Distribución activa/configuración/documentación | 68044 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/BrowseStyles.css` | Distribución activa/configuración/documentación | 6041 | 300 | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/Calendar/fullcalendar.css` | Distribución activa/configuración/documentación | 29791 | 1260 | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/CalendarStyles.css` | Distribución activa/configuración/documentación | 576 | 36 | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/css2/Environment.css` | Distribución activa/configuración/documentación | 2636 | 134 | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/css2/TopLevel.css` | Distribución activa/configuración/documentación | 1678 | 94 | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/EditStyles.css` | Distribución activa/configuración/documentación | 5872 | 296 | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/EnvSelStyles.css` | Distribución activa/configuración/documentación | 3530 | 182 | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/fonts/font-awesome.css` | Distribución activa/configuración/documentación | 39751 | 2337 | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/images/ui-bg_flat_0_aaaaaa_40x100.png` | Distribución activa/configuración/documentación | 251 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/images/ui-bg_flat_55_fbec88_40x100.png` | Distribución activa/configuración/documentación | 261 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/images/ui-bg_glass_75_d0e5f5_1x400.png` | Distribución activa/configuración/documentación | 375 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/images/ui-bg_glass_85_dfeffc_1x400.png` | Distribución activa/configuración/documentación | 380 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/images/ui-bg_glass_95_fef1ec_1x400.png` | Distribución activa/configuración/documentación | 371 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/images/ui-bg_gloss-wave_55_5c9ccc_500x100.png` | Distribución activa/configuración/documentación | 5863 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/images/ui-bg_inset-hard_100_f5f8f9_1x100.png` | Distribución activa/configuración/documentación | 372 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/images/ui-bg_inset-hard_100_fcfdfd_1x100.png` | Distribución activa/configuración/documentación | 331 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/images/ui-icons_217bc0_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/images/ui-icons_2e83ff_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/images/ui-icons_469bdd_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/images/ui-icons_6da8d5_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/images/ui-icons_cd0a0a_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/images/ui-icons_d8e7f3_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/images/ui-icons_f9bd01_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/jquery-ui.css` | Distribución activa/configuración/documentación | 35922 | 1199 | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/LoginStyles.css` | Distribución activa/configuración/documentación | 2387 | 120 | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/MainStyles.css` | Distribución activa/configuración/documentación | 5053 | 271 | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/Site.css` | Distribución activa/configuración/documentación | 4258 | 294 | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/Styles.css` | Distribución activa/configuración/documentación | 11889 | 669 | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/tether/tether.css` | Distribución activa/configuración/documentación | 285 | 8 | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/themes/default/32px.png` | Distribución activa/configuración/documentación | 3121 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/themes/default/40px.png` | Distribución activa/configuración/documentación | 1880 | — | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/themes/default/style.css` | Distribución activa/configuración/documentación | 29554 | 989 | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/themes/default/style.min.css` | Distribución activa/configuración/documentación | 24311 | 1 | Sí |
| `XMLModelProvider/Themes/darkgray/Styles/themes/default/throbber.gif` | Distribución activa/configuración/documentación | 1720 | — | Sí |
| `XMLModelProvider/Themes/flatbase/fonts/fa-regular-400 old.woff` | Distribución activa/configuración/documentación | 14672 | — | Sí |
| `XMLModelProvider/Themes/flatbase/fonts/fa-regular-400.woff` | Distribución activa/configuración/documentación | 18112 | — | Sí |
| `XMLModelProvider/Themes/flatbase/fonts/fa-solid-900 old.woff` | Distribución activa/configuración/documentación | 55484 | — | Sí |
| `XMLModelProvider/Themes/flatbase/fonts/fa-solid-900.woff` | Distribución activa/configuración/documentación | 104004 | — | Sí |
| `XMLModelProvider/Themes/flatbase/fonts/fontawesome-webfont.woff` | Distribución activa/configuración/documentación | 98024 | — | Sí |
| `XMLModelProvider/Themes/flatbase/fonts/glyphicons-halflings-regular.woff` | Distribución activa/configuración/documentación | 23424 | — | Sí |
| `XMLModelProvider/Themes/flatbase/fonts/LexendDeca-VariableFont_wght.ttf` | Distribución activa/configuración/documentación | 174048 | — | Sí |
| `XMLModelProvider/Themes/flatbase/images/backg.jpg` | Distribución activa/configuración/documentación | 306917 | — | Sí |
| `XMLModelProvider/Themes/flatbase/images/BackG/AppIcon.png` | Distribución activa/configuración/documentación | 6354 | — | Sí |
| `XMLModelProvider/Themes/flatbase/images/BackG/BackG2.jpg` | Distribución activa/configuración/documentación | 87556 | — | Sí |
| `XMLModelProvider/Themes/flatbase/images/BackG/Fondo.jpg` | Distribución activa/configuración/documentación | 435136 | — | Sí |
| `XMLModelProvider/Themes/flatbase/images/BackG/Hurpay.FlatBase.png` | Distribución activa/configuración/documentación | 422940 | — | Sí |
| `XMLModelProvider/Themes/flatbase/images/BackG/ItemBG.jpg` | Distribución activa/configuración/documentación | 14361 | — | Sí |
| `XMLModelProvider/Themes/flatbase/images/BackG/Logo.png` | Distribución activa/configuración/documentación | 19023 | — | Sí |
| `XMLModelProvider/Themes/flatbase/images/BackG/LogoSmall.png` | Distribución activa/configuración/documentación | 5026 | — | Sí |
| `XMLModelProvider/Themes/flatbase/images/Login/avatar.jpg` | Distribución activa/configuración/documentación | 404142 | — | Sí |
| `XMLModelProvider/Themes/flatbase/images/Login/BoxTitle.png` | Distribución activa/configuración/documentación | 14591 | — | Sí |
| `XMLModelProvider/Themes/flatbase/images/Login/EvolverLogo.png` | Distribución activa/configuración/documentación | 61014 | — | Sí |
| `XMLModelProvider/Themes/flatbase/images/Login/EvolverLogoSmall old.png` | Distribución activa/configuración/documentación | 12750 | — | Sí |
| `XMLModelProvider/Themes/flatbase/images/Login/EvolverLogoSmall.png` | Distribución activa/configuración/documentación | 32132 | — | Sí |
| `XMLModelProvider/Themes/flatbase/images/Login/login_pic.jpg` | Distribución activa/configuración/documentación | 177033 | — | Sí |
| `XMLModelProvider/Themes/flatbase/images/Login/LoginBGGrad.jpg` | Distribución activa/configuración/documentación | 902 | — | Sí |
| `XMLModelProvider/Themes/flatbase/images/Login/LoginBGGrad.png` | Distribución activa/configuración/documentación | 315 | — | Sí |
| `XMLModelProvider/Themes/flatbase/images/Login/LoginBox.png` | Distribución activa/configuración/documentación | 33791 | — | Sí |
| `XMLModelProvider/Themes/flatbase/images/Login/logoIP - Copy.png` | Distribución activa/configuración/documentación | 32132 | — | Sí |
| `XMLModelProvider/Themes/flatbase/images/Login/vert_line.jpg` | Distribución activa/configuración/documentación | 878 | — | Sí |
| `XMLModelProvider/Themes/flatbase/Resources/Strings/Labels.xml` | Distribución activa/configuración/documentación | 456 | 20 | Sí |
| `XMLModelProvider/Themes/flatbase/schemes/Default.xml` | Distribución activa/configuración/documentación | 34318 | 364 | Sí |
| `XMLModelProvider/Themes/flatbase/schemes/Hurpay2.xml` | Distribución activa/configuración/documentación | 23424 | 254 | Sí |
| `XMLModelProvider/Themes/flatbase/schemes/Scheme2.xml` | Distribución activa/configuración/documentación | 17952 | 190 | Sí |
| `XMLModelProvider/Themes/flatbase/schemes/Scheme3.xml` | Distribución activa/configuración/documentación | 27329 | 244 | Sí |
| `XMLModelProvider/Themes/flatbase/Styles/BrowseStyles.css` | Distribución activa/configuración/documentación | 33754 | 1174 | Sí |
| `XMLModelProvider/Themes/flatbase/Styles/BrowseStyles.css.map` | Distribución activa/configuración/documentación | 4843 | — | Sí |
| `XMLModelProvider/Themes/flatbase/Styles/BrowseStyles.less` | Distribución activa/configuración/documentación | 34090 | 1256 | Sí |
| `XMLModelProvider/Themes/flatbase/Styles/BrowseStyles.min.css` | Distribución activa/configuración/documentación | 12827 | 1 | Sí |
| `XMLModelProvider/Themes/flatbase/Styles/BrowseStylesx.css` | Distribución activa/configuración/documentación | 6041 | 300 | Sí |
| `XMLModelProvider/Themes/flatbase/Styles/components.css` | Distribución activa/configuración/documentación | 576 | 23 | Sí |
| `XMLModelProvider/Themes/flatbase/Styles/components.css.map` | Distribución activa/configuración/documentación | 78 | — | Sí |
| `XMLModelProvider/Themes/flatbase/Styles/components.less` | Distribución activa/configuración/documentación | 2607 | 110 | Sí |
| `XMLModelProvider/Themes/flatbase/Styles/components.min.css` | Distribución activa/configuración/documentación | 270 | 1 | Sí |
| `XMLModelProvider/Themes/flatbase/Styles/EditStyles.css` | Distribución activa/configuración/documentación | 27030 | 884 | Sí |
| `XMLModelProvider/Themes/flatbase/Styles/EditStyles.css.map` | Distribución activa/configuración/documentación | 5019 | — | Sí |
| `XMLModelProvider/Themes/flatbase/Styles/EditStyles.less` | Distribución activa/configuración/documentación | 27818 | 959 | Sí |
| `XMLModelProvider/Themes/flatbase/Styles/EditStyles.min.css` | Distribución activa/configuración/documentación | 16122 | 1 | Sí |
| `XMLModelProvider/Themes/flatbase/Styles/EnvSelStyles.css` | Distribución activa/configuración/documentación | 11840 | 548 | Sí |
| `XMLModelProvider/Themes/flatbase/Styles/LoginStyles.css` | Distribución activa/configuración/documentación | 5893 | 259 | Sí |
| `XMLModelProvider/Themes/flatbase/Styles/LoginStyles.css.map` | Distribución activa/configuración/documentación | 2575 | — | Sí |
| `XMLModelProvider/Themes/flatbase/Styles/LoginStyles.less` | Distribución activa/configuración/documentación | 6654 | 295 | Sí |
| `XMLModelProvider/Themes/flatbase/Styles/LoginStyles.min.css` | Distribución activa/configuración/documentación | 4126 | 1 | Sí |
| `XMLModelProvider/Themes/flatbase/Styles/MainStyles.css` | Distribución activa/configuración/documentación | 57198 | 1509 | Sí |
| `XMLModelProvider/Themes/flatbase/Styles/MainStyles.css.map` | Distribución activa/configuración/documentación | 11603 | — | Sí |
| `XMLModelProvider/Themes/flatbase/Styles/MainStyles.less` | Distribución activa/configuración/documentación | 54028 | 1486 | Sí |
| `XMLModelProvider/Themes/flatbase/Styles/MainStyles.min.css` | Distribución activa/configuración/documentación | 30796 | 1 | Sí |
| `XMLModelProvider/Themes/flatbase/Styles/PassChangeStyles.css` | Distribución activa/configuración/documentación | 9379 | 437 | Sí |
| `XMLModelProvider/Themes/flatbase/Styles/Styles.css` | Distribución activa/configuración/documentación | 28328 | 999 | Sí |
| `XMLModelProvider/Themes/flatbase/Styles/Styles.css.map` | Distribución activa/configuración/documentación | 3270 | — | Sí |
| `XMLModelProvider/Themes/flatbase/Styles/Styles.less` | Distribución activa/configuración/documentación | 31528 | 1237 | Sí |
| `XMLModelProvider/Themes/flatbase/Styles/Styles.min.css` | Distribución activa/configuración/documentación | 21514 | 1 | Sí |
| `XMLModelProvider/Themes/flatbase/Styles/variables.css` | Distribución activa/configuración/documentación | 251 | 10 | Sí |
| `XMLModelProvider/Themes/flatbase/Styles/variables.css.map` | Distribución activa/configuración/documentación | 77 | — | Sí |
| `XMLModelProvider/Themes/flatbase/Styles/variables.less` | Distribución activa/configuración/documentación | 1673 | 58 | Sí |
| `XMLModelProvider/Themes/flatbase/Styles/variables.min.css` | Distribución activa/configuración/documentación | 3 | 0 | Sí |
| `XMLModelProvider/Themes/flatportal/fonts/fa-regular-400.woff` | Distribución activa/configuración/documentación | 18112 | — | Sí |
| `XMLModelProvider/Themes/flatportal/fonts/fa-solid-900.woff` | Distribución activa/configuración/documentación | 104004 | — | Sí |
| `XMLModelProvider/Themes/flatportal/fonts/fontawesome-webfont.woff` | Distribución activa/configuración/documentación | 98024 | — | Sí |
| `XMLModelProvider/Themes/flatportal/fonts/glyphicons-halflings-regular.woff` | Distribución activa/configuración/documentación | 23424 | — | Sí |
| `XMLModelProvider/Themes/flatportal/images/backg.jpg` | Distribución activa/configuración/documentación | 306917 | — | Sí |
| `XMLModelProvider/Themes/flatportal/images/BackG/Fondo.jpg` | Distribución activa/configuración/documentación | 435136 | — | Sí |
| `XMLModelProvider/Themes/flatportal/Styles/BrowseStyles.css` | Distribución activa/configuración/documentación | 12486 | 398 | Sí |
| `XMLModelProvider/Themes/flatportal/Styles/BrowseStyles.css.map` | Distribución activa/configuración/documentación | 4843 | — | Sí |
| `XMLModelProvider/Themes/flatportal/Styles/BrowseStyles.less` | Distribución activa/configuración/documentación | 10829 | 414 | Sí |
| `XMLModelProvider/Themes/flatportal/Styles/BrowseStyles.min.css` | Distribución activa/configuración/documentación | 8910 | 1 | Sí |
| `XMLModelProvider/Themes/flatportal/Styles/BrowseStylesx.css` | Distribución activa/configuración/documentación | 6041 | 300 | Sí |
| `XMLModelProvider/Themes/flatportal/Styles/components.css` | Distribución activa/configuración/documentación | 295 | 11 | Sí |
| `XMLModelProvider/Themes/flatportal/Styles/components.css.map` | Distribución activa/configuración/documentación | 78 | — | Sí |
| `XMLModelProvider/Themes/flatportal/Styles/components.less` | Distribución activa/configuración/documentación | 1291 | 54 | Sí |
| `XMLModelProvider/Themes/flatportal/Styles/components.min.css` | Distribución activa/configuración/documentación | 3 | 0 | Sí |
| `XMLModelProvider/Themes/flatportal/Styles/EditStyles.css` | Distribución activa/configuración/documentación | 12721 | 426 | Sí |
| `XMLModelProvider/Themes/flatportal/Styles/EditStyles.css.map` | Distribución activa/configuración/documentación | 5019 | — | Sí |
| `XMLModelProvider/Themes/flatportal/Styles/EditStyles.less` | Distribución activa/configuración/documentación | 13213 | 483 | Sí |
| `XMLModelProvider/Themes/flatportal/Styles/EditStyles.min.css` | Distribución activa/configuración/documentación | 9124 | 1 | Sí |
| `XMLModelProvider/Themes/flatportal/Styles/LoginStyles.css` | Distribución activa/configuración/documentación | 3698 | 190 | Sí |
| `XMLModelProvider/Themes/flatportal/Styles/LoginStyles.css.map` | Distribución activa/configuración/documentación | 2575 | — | Sí |
| `XMLModelProvider/Themes/flatportal/Styles/LoginStyles.less` | Distribución activa/configuración/documentación | 7230 | 372 | Sí |
| `XMLModelProvider/Themes/flatportal/Styles/LoginStyles.min.css` | Distribución activa/configuración/documentación | 4056 | 1 | Sí |
| `XMLModelProvider/Themes/flatportal/Styles/MainStyles.css` | Distribución activa/configuración/documentación | 29008 | 819 | Sí |
| `XMLModelProvider/Themes/flatportal/Styles/MainStyles.css.map` | Distribución activa/configuración/documentación | 11603 | — | Sí |
| `XMLModelProvider/Themes/flatportal/Styles/MainStyles.less` | Distribución activa/configuración/documentación | 34486 | 923 | Sí |
| `XMLModelProvider/Themes/flatportal/Styles/MainStyles.min.css` | Distribución activa/configuración/documentación | 23221 | 1 | Sí |
| `XMLModelProvider/Themes/flatportal/Styles/PassChangeStyles.css` | Distribución activa/configuración/documentación | 9379 | 437 | Sí |
| `XMLModelProvider/Themes/flatportal/Styles/Styles.css` | Distribución activa/configuración/documentación | 8443 | 346 | Sí |
| `XMLModelProvider/Themes/flatportal/Styles/Styles.css.map` | Distribución activa/configuración/documentación | 3270 | — | Sí |
| `XMLModelProvider/Themes/flatportal/Styles/Styles.less` | Distribución activa/configuración/documentación | 9628 | 432 | Sí |
| `XMLModelProvider/Themes/flatportal/Styles/Styles.min.css` | Distribución activa/configuración/documentación | 6459 | 1 | Sí |
| `XMLModelProvider/Themes/flatportal/Styles/variables.css` | Distribución activa/configuración/documentación | 294 | 11 | Sí |
| `XMLModelProvider/Themes/flatportal/Styles/variables.css.map` | Distribución activa/configuración/documentación | 77 | — | Sí |
| `XMLModelProvider/Themes/flatportal/Styles/variables.less` | Distribución activa/configuración/documentación | 1733 | 59 | Sí |
| `XMLModelProvider/Themes/flatportal/Styles/variables.min.css` | Distribución activa/configuración/documentación | 3 | 0 | Sí |
| `XMLModelProvider/Themes/formalblue/Fonts/glyphicons-halflings-regular.woff` | Distribución activa/configuración/documentación | 23424 | — | Sí |
| `XMLModelProvider/Themes/formalblue/Images/BackG/Fondo.jpg` | Distribución activa/configuración/documentación | 131237 | — | Sí |
| `XMLModelProvider/Themes/formalblue/Images/Elements/asterisk.png` | Distribución activa/configuración/documentación | 422 | — | Sí |
| `XMLModelProvider/Themes/formalblue/Images/Elements/download.png` | Distribución activa/configuración/documentación | 471 | — | Sí |
| `XMLModelProvider/Themes/formalblue/Images/Elements/LogoEnv.png` | Distribución activa/configuración/documentación | 2137 | — | Sí |
| `XMLModelProvider/Themes/formalblue/Images/Logo/Logo.png` | Distribución activa/configuración/documentación | 5167 | — | Sí |
| `XMLModelProvider/Themes/formalblue/Images/Toolbar/edit_layout.png` | Distribución activa/configuración/documentación | 700 | — | Sí |
| `XMLModelProvider/Themes/formalblue/Images/Toolbar/view_entity.png` | Distribución activa/configuración/documentación | 754 | — | Sí |
| `XMLModelProvider/Themes/formalblue/Scripts/Custom/CustomMain.js` | Distribución activa/configuración/documentación | 115 | 3 | Sí |
| `XMLModelProvider/Themes/formalblue/Styles/BrowseStyles.css` | Distribución activa/configuración/documentación | 11226 | 545 | Sí |
| `XMLModelProvider/Themes/formalblue/Styles/custimg/applogo.png` | Distribución activa/configuración/documentación | 401 | — | Sí |
| `XMLModelProvider/Themes/formalblue/Styles/custimg/logo.png` | Distribución activa/configuración/documentación | 3431 | — | Sí |
| `XMLModelProvider/Themes/formalblue/Styles/EditStyles.css` | Distribución activa/configuración/documentación | 9536 | 462 | Sí |
| `XMLModelProvider/Themes/formalblue/Styles/EnvSelStyles.css` | Distribución activa/configuración/documentación | 4274 | 213 | Sí |
| `XMLModelProvider/Themes/formalblue/Styles/images/ui-bg_flat_0_aaaaaa_40x100.png` | Distribución activa/configuración/documentación | 251 | — | Sí |
| `XMLModelProvider/Themes/formalblue/Styles/images/ui-bg_flat_55_fbec88_40x100.png` | Distribución activa/configuración/documentación | 261 | — | Sí |
| `XMLModelProvider/Themes/formalblue/Styles/images/ui-bg_glass_75_d0e5f5_1x400.png` | Distribución activa/configuración/documentación | 375 | — | Sí |
| `XMLModelProvider/Themes/formalblue/Styles/images/ui-bg_glass_85_dfeffc_1x400.png` | Distribución activa/configuración/documentación | 380 | — | Sí |
| `XMLModelProvider/Themes/formalblue/Styles/images/ui-bg_glass_95_fef1ec_1x400.png` | Distribución activa/configuración/documentación | 371 | — | Sí |
| `XMLModelProvider/Themes/formalblue/Styles/images/ui-bg_gloss-wave_55_5c9ccc_500x100.png` | Distribución activa/configuración/documentación | 5863 | — | Sí |
| `XMLModelProvider/Themes/formalblue/Styles/images/ui-bg_inset-hard_100_f5f8f9_1x100.png` | Distribución activa/configuración/documentación | 372 | — | Sí |
| `XMLModelProvider/Themes/formalblue/Styles/images/ui-bg_inset-hard_100_fcfdfd_1x100.png` | Distribución activa/configuración/documentación | 331 | — | Sí |
| `XMLModelProvider/Themes/formalblue/Styles/images/ui-icons_217bc0_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | Sí |
| `XMLModelProvider/Themes/formalblue/Styles/images/ui-icons_2e83ff_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | Sí |
| `XMLModelProvider/Themes/formalblue/Styles/images/ui-icons_469bdd_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | Sí |
| `XMLModelProvider/Themes/formalblue/Styles/images/ui-icons_6da8d5_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | Sí |
| `XMLModelProvider/Themes/formalblue/Styles/images/ui-icons_cd0a0a_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | Sí |
| `XMLModelProvider/Themes/formalblue/Styles/images/ui-icons_d8e7f3_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | Sí |
| `XMLModelProvider/Themes/formalblue/Styles/images/ui-icons_f9bd01_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | Sí |
| `XMLModelProvider/Themes/formalblue/Styles/jquery-ui.css` | Distribución activa/configuración/documentación | 35922 | 1199 | Sí |
| `XMLModelProvider/Themes/formalblue/Styles/LoginStyles.css` | Distribución activa/configuración/documentación | 3222 | 155 | Sí |
| `XMLModelProvider/Themes/formalblue/Styles/MainStyles.css` | Distribución activa/configuración/documentación | 10465 | 528 | Sí |
| `XMLModelProvider/Themes/formalblue/Styles/Site.css` | Distribución activa/configuración/documentación | 4258 | 294 | Sí |
| `XMLModelProvider/Themes/formalblue/Styles/Styles.css` | Distribución activa/configuración/documentación | 15032 | 794 | Sí |
| `XMLModelProvider/Themes/formalblue/Styles/themes/default/32px.png` | Distribución activa/configuración/documentación | 3121 | — | Sí |
| `XMLModelProvider/Themes/formalblue/Styles/themes/default/40px.png` | Distribución activa/configuración/documentación | 1880 | — | Sí |
| `XMLModelProvider/Themes/formalblue/Styles/themes/default/style.css` | Distribución activa/configuración/documentación | 29554 | 989 | Sí |
| `XMLModelProvider/Themes/formalblue/Styles/themes/default/style.min.css` | Distribución activa/configuración/documentación | 24311 | 1 | Sí |
| `XMLModelProvider/Themes/formalblue/Styles/themes/default/throbber.gif` | Distribución activa/configuración/documentación | 1720 | — | Sí |
| `XMLModelProvider/Themes/friendlyportal/fonts/fa-regular-400.woff` | Distribución activa/configuración/documentación | 18112 | — | Sí |
| `XMLModelProvider/Themes/friendlyportal/fonts/fa-solid-900.woff` | Distribución activa/configuración/documentación | 104004 | — | Sí |
| `XMLModelProvider/Themes/friendlyportal/fonts/fontawesome-webfont.woff` | Distribución activa/configuración/documentación | 98024 | — | Sí |
| `XMLModelProvider/Themes/friendlyportal/fonts/glyphicons-halflings-regular.woff` | Distribución activa/configuración/documentación | 23424 | — | Sí |
| `XMLModelProvider/Themes/friendlyportal/images/backg.jpg` | Distribución activa/configuración/documentación | 306917 | — | Sí |
| `XMLModelProvider/Themes/friendlyportal/images/BackG/Fondo.jpg` | Distribución activa/configuración/documentación | 435136 | — | Sí |
| `XMLModelProvider/Themes/friendlyportal/Styles/BrowseStyles.css` | Distribución activa/configuración/documentación | 12669 | 407 | Sí |
| `XMLModelProvider/Themes/friendlyportal/Styles/BrowseStyles.css.map` | Distribución activa/configuración/documentación | 4843 | — | Sí |
| `XMLModelProvider/Themes/friendlyportal/Styles/BrowseStyles.less` | Distribución activa/configuración/documentación | 11032 | 420 | Sí |
| `XMLModelProvider/Themes/friendlyportal/Styles/BrowseStyles.min.css` | Distribución activa/configuración/documentación | 8950 | 1 | Sí |
| `XMLModelProvider/Themes/friendlyportal/Styles/BrowseStylesx.css` | Distribución activa/configuración/documentación | 6041 | 300 | Sí |
| `XMLModelProvider/Themes/friendlyportal/Styles/components.css` | Distribución activa/configuración/documentación | 295 | 11 | Sí |
| `XMLModelProvider/Themes/friendlyportal/Styles/components.css.map` | Distribución activa/configuración/documentación | 78 | — | Sí |
| `XMLModelProvider/Themes/friendlyportal/Styles/components.less` | Distribución activa/configuración/documentación | 1291 | 54 | Sí |
| `XMLModelProvider/Themes/friendlyportal/Styles/components.min.css` | Distribución activa/configuración/documentación | 3 | 0 | Sí |
| `XMLModelProvider/Themes/friendlyportal/Styles/EditStyles.css` | Distribución activa/configuración/documentación | 14532 | 482 | Sí |
| `XMLModelProvider/Themes/friendlyportal/Styles/EditStyles.css.map` | Distribución activa/configuración/documentación | 5019 | — | Sí |
| `XMLModelProvider/Themes/friendlyportal/Styles/EditStyles.less` | Distribución activa/configuración/documentación | 15294 | 548 | Sí |
| `XMLModelProvider/Themes/friendlyportal/Styles/EditStyles.min.css` | Distribución activa/configuración/documentación | 10431 | 1 | Sí |
| `XMLModelProvider/Themes/friendlyportal/Styles/LoginStyles.css` | Distribución activa/configuración/documentación | 3698 | 190 | Sí |
| `XMLModelProvider/Themes/friendlyportal/Styles/LoginStyles.css.map` | Distribución activa/configuración/documentación | 2575 | — | Sí |
| `XMLModelProvider/Themes/friendlyportal/Styles/LoginStyles.less` | Distribución activa/configuración/documentación | 7230 | 372 | Sí |
| `XMLModelProvider/Themes/friendlyportal/Styles/LoginStyles.min.css` | Distribución activa/configuración/documentación | 4056 | 1 | Sí |
| `XMLModelProvider/Themes/friendlyportal/Styles/MainStyles.css` | Distribución activa/configuración/documentación | 29085 | 822 | Sí |
| `XMLModelProvider/Themes/friendlyportal/Styles/MainStyles.css.map` | Distribución activa/configuración/documentación | 11603 | — | Sí |
| `XMLModelProvider/Themes/friendlyportal/Styles/MainStyles.less` | Distribución activa/configuración/documentación | 34485 | 923 | Sí |
| `XMLModelProvider/Themes/friendlyportal/Styles/MainStyles.min.css` | Distribución activa/configuración/documentación | 23245 | 1 | Sí |
| `XMLModelProvider/Themes/friendlyportal/Styles/PassChangeStyles.css` | Distribución activa/configuración/documentación | 9379 | 437 | Sí |
| `XMLModelProvider/Themes/friendlyportal/Styles/Styles.css` | Distribución activa/configuración/documentación | 8550 | 352 | Sí |
| `XMLModelProvider/Themes/friendlyportal/Styles/Styles.css.map` | Distribución activa/configuración/documentación | 3270 | — | Sí |
| `XMLModelProvider/Themes/friendlyportal/Styles/Styles.less` | Distribución activa/configuración/documentación | 9672 | 436 | Sí |
| `XMLModelProvider/Themes/friendlyportal/Styles/Styles.min.css` | Distribución activa/configuración/documentación | 6503 | 1 | Sí |
| `XMLModelProvider/Themes/friendlyportal/Styles/variables.css` | Distribución activa/configuración/documentación | 294 | 11 | Sí |
| `XMLModelProvider/Themes/friendlyportal/Styles/variables.css.map` | Distribución activa/configuración/documentación | 77 | — | Sí |
| `XMLModelProvider/Themes/friendlyportal/Styles/variables.less` | Distribución activa/configuración/documentación | 1883 | 65 | Sí |
| `XMLModelProvider/Themes/friendlyportal/Styles/variables.min.css` | Distribución activa/configuración/documentación | 3 | 0 | Sí |
| `XMLModelProvider/Themes/office/Images/BackG/AppIcon.png` | Distribución activa/configuración/documentación | 6354 | — | Sí |
| `XMLModelProvider/Themes/office/Images/BackG/BackG2.jpg` | Distribución activa/configuración/documentación | 87556 | — | Sí |
| `XMLModelProvider/Themes/office/Images/BackG/Logo.png` | Distribución activa/configuración/documentación | 19023 | — | Sí |
| `XMLModelProvider/Themes/office/Images/BackG/LogoSmall.png` | Distribución activa/configuración/documentación | 5026 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Chequeos/Adjunto.png` | Distribución activa/configuración/documentación | 952 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Chequeos/Aprobado.png` | Distribución activa/configuración/documentación | 922 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Chequeos/Confirmado.png` | Distribución activa/configuración/documentación | 873 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Chequeos/Editar.jpg` | Distribución activa/configuración/documentación | 876 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Chequeos/Escalonado.png` | Distribución activa/configuración/documentación | 915 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Chequeos/Ficha.png` | Distribución activa/configuración/documentación | 893 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Chequeos/Fisico.png` | Distribución activa/configuración/documentación | 847 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Chequeos/Informe.png` | Distribución activa/configuración/documentación | 863 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Chequeos/Logo.png` | Distribución activa/configuración/documentación | 6250 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Chequeos/Masiva.png` | Distribución activa/configuración/documentación | 674 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Chequeos/Reevaluacion.png` | Distribución activa/configuración/documentación | 872 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Chequeos/Reprogramado.png` | Distribución activa/configuración/documentación | 782 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Diagram/gear_ok.png` | Distribución activa/configuración/documentación | 1854 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Diagram/gear.png` | Distribución activa/configuración/documentación | 1741 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Diagram/pin_green.png` | Distribución activa/configuración/documentación | 1082 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Diagram/pin_grey.png` | Distribución activa/configuración/documentación | 1036 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Elements/acceso.png` | Distribución activa/configuración/documentación | 889 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Elements/area.png` | Distribución activa/configuración/documentación | 898 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Elements/audit.png` | Distribución activa/configuración/documentación | 856 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Elements/centro_fis.png` | Distribución activa/configuración/documentación | 877 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Elements/chequeo_ocu.png` | Distribución activa/configuración/documentación | 765 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Elements/chequeo_pos.png` | Distribución activa/configuración/documentación | 776 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Elements/chequeo_pre.png` | Distribución activa/configuración/documentación | 772 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Elements/chequeo.png` | Distribución activa/configuración/documentación | 891 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Elements/clin.png` | Distribución activa/configuración/documentación | 882 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Elements/clinica.png` | Distribución activa/configuración/documentación | 882 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Elements/cron.png` | Distribución activa/configuración/documentación | 929 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Elements/download.png` | Distribución activa/configuración/documentación | 471 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Elements/examen.png` | Distribución activa/configuración/documentación | 917 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Elements/folder.png` | Distribución activa/configuración/documentación | 795 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Elements/grup.png` | Distribución activa/configuración/documentación | 954 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Elements/grupo.png` | Distribución activa/configuración/documentación | 954 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Elements/info.png` | Distribución activa/configuración/documentación | 875 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Elements/inicio.png` | Distribución activa/configuración/documentación | 883 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Elements/line.png` | Distribución activa/configuración/documentación | 922 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Elements/linea.png` | Distribución activa/configuración/documentación | 922 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Elements/misc_link.png` | Distribución activa/configuración/documentación | 594 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Elements/misc.png` | Distribución activa/configuración/documentación | 898 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Elements/perfil.png` | Distribución activa/configuración/documentación | 854 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Elements/peri.png` | Distribución activa/configuración/documentación | 929 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Elements/periodo_vis.png` | Distribución activa/configuración/documentación | 954 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Elements/periodo.png` | Distribución activa/configuración/documentación | 929 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Elements/report.png` | Distribución activa/configuración/documentación | 906 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Elements/sede.png` | Distribución activa/configuración/documentación | 877 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Elements/user.png` | Distribución activa/configuración/documentación | 828 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Elements/usuario.png` | Distribución activa/configuración/documentación | 787 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Elements4/chequeo.png` | Distribución activa/configuración/documentación | 3225 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Elements4/cron.png` | Distribución activa/configuración/documentación | 4123 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Elements4/env.png` | Distribución activa/configuración/documentación | 4982 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Examenes/ConProtocolo.png` | Distribución activa/configuración/documentación | 893 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Gradients/AccHeader - Copy.jpg` | Distribución activa/configuración/documentación | 640 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Gradients/AccHeader.jpg` | Distribución activa/configuración/documentación | 634 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Gradients/AccHeaderSel.jpg` | Distribución activa/configuración/documentación | 651 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Gradients/catalogos.png` | Distribución activa/configuración/documentación | 1726 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Gradients/configuracion.png` | Distribución activa/configuración/documentación | 1643 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Gradients/Content.jpg` | Distribución activa/configuración/documentación | 787 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Gradients/EditBackG.jpg` | Distribución activa/configuración/documentación | 805 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Gradients/EditToolbar.jpg` | Distribución activa/configuración/documentación | 632 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Gradients/GridHeader.jpg` | Distribución activa/configuración/documentación | 619 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Gradients/GridTBSep.png` | Distribución activa/configuración/documentación | 261 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Gradients/GridToolbar.jpg` | Distribución activa/configuración/documentación | 638 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Gradients/LinkGroup.jpg` | Distribución activa/configuración/documentación | 636 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Gradients/logo2.JPG` | Distribución activa/configuración/documentación | 19628 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Gradients/logoSmall.png` | Distribución activa/configuración/documentación | 6744 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Gradients/MainTitle - Copy.jpg` | Distribución activa/configuración/documentación | 649 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Gradients/MainTitle.jpg` | Distribución activa/configuración/documentación | 650 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Gradients/MainTitleRight - Copy.jpg` | Distribución activa/configuración/documentación | 1754 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Gradients/MainTitleRight.jpg` | Distribución activa/configuración/documentación | 3034 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Gradients/MainTitleRight.png` | Distribución activa/configuración/documentación | 8495 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Gradients/MainToolbar.jpg` | Distribución activa/configuración/documentación | 636 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Gradients/operaciones.png` | Distribución activa/configuración/documentación | 1717 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Gradients/reportes.png` | Distribución activa/configuración/documentación | 1594 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Gradients/required.png` | Distribución activa/configuración/documentación | 126 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Gradients/seguridad.png` | Distribución activa/configuración/documentación | 1457 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Gradients/Title2.jpg` | Distribución activa/configuración/documentación | 634 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Login/BoxTitle.png` | Distribución activa/configuración/documentación | 14591 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Login/EvolverLogo.png` | Distribución activa/configuración/documentación | 61014 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Login/EvolverLogoSmall.png` | Distribución activa/configuración/documentación | 12750 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Login/login_pic.jpg` | Distribución activa/configuración/documentación | 177033 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Login/LoginBGGrad.jpg` | Distribución activa/configuración/documentación | 902 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Login/LoginBGGrad.png` | Distribución activa/configuración/documentación | 315 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Login/LoginBox.png` | Distribución activa/configuración/documentación | 33791 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Login/vert_line.jpg` | Distribución activa/configuración/documentación | 878 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Pager/GotoFirst.gif` | Distribución activa/configuración/documentación | 927 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Pager/GotoLast.gif` | Distribución activa/configuración/documentación | 931 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Pager/GotoNext.gif` | Distribución activa/configuración/documentación | 882 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Pager/GotoPrevious.gif` | Distribución activa/configuración/documentación | 883 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Pages/lock_ok.png` | Distribución activa/configuración/documentación | 1554 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Tabs/header_back.gif` | Distribución activa/configuración/documentación | 42 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Tabs/tab_back_active.gif` | Distribución activa/configuración/documentación | 52 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Tabs/tab_back.jpg` | Distribución activa/configuración/documentación | 632 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Toolbar/aceptar.png` | Distribución activa/configuración/documentación | 822 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Toolbar/anular.png` | Distribución activa/configuración/documentación | 914 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Toolbar/anular2.png` | Distribución activa/configuración/documentación | 757 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Toolbar/asistencia.png` | Distribución activa/configuración/documentación | 928 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Toolbar/buscar.png` | Distribución activa/configuración/documentación | 844 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Toolbar/cargar_result.png` | Distribución activa/configuración/documentación | 905 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Toolbar/cerrar.png` | Distribución activa/configuración/documentación | 892 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Toolbar/confirmado.png` | Distribución activa/configuración/documentación | 896 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Toolbar/conforme.png` | Distribución activa/configuración/documentación | 691 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Toolbar/default.png` | Distribución activa/configuración/documentación | 949 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Toolbar/dropdown.png` | Distribución activa/configuración/documentación | 170 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Toolbar/dude3.png` | Distribución activa/configuración/documentación | 787 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Toolbar/edit.png` | Distribución activa/configuración/documentación | 401 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Toolbar/enviar.png` | Distribución activa/configuración/documentación | 943 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Toolbar/excel.png` | Distribución activa/configuración/documentación | 464 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Toolbar/filtro.png` | Distribución activa/configuración/documentación | 938 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Toolbar/gears.png` | Distribución activa/configuración/documentación | 1643 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Toolbar/grabar_cerrar.png` | Distribución activa/configuración/documentación | 922 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Toolbar/grabar_nuevo.png` | Distribución activa/configuración/documentación | 815 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Toolbar/grabar.png` | Distribución activa/configuración/documentación | 876 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Toolbar/limpiar.png` | Distribución activa/configuración/documentación | 955 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Toolbar/nuevo.png` | Distribución activa/configuración/documentación | 702 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Toolbar/nuevo2.png` | Distribución activa/configuración/documentación | 729 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Toolbar/nuevo3.png` | Distribución activa/configuración/documentación | 753 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Toolbar/rechazar.png` | Distribución activa/configuración/documentación | 796 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Toolbar/reg_result.png` | Distribución activa/configuración/documentación | 894 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Toolbar/regdoc.png` | Distribución activa/configuración/documentación | 863 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Toolbar/reprogramar.png` | Distribución activa/configuración/documentación | 915 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Toolbar/revisado.png` | Distribución activa/configuración/documentación | 664 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Toolbar/solicitar.png` | Distribución activa/configuración/documentación | 961 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Toolbar/unir.png` | Distribución activa/configuración/documentación | 797 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Toolbar/upload.png` | Distribución activa/configuración/documentación | 956 | — | Sí |
| `XMLModelProvider/Themes/office/Images/Toolbar/wait.png` | Distribución activa/configuración/documentación | 965 | — | Sí |
| `XMLModelProvider/Themes/office/Scripts/jquery-1.4.1.js` | Distribución activa/configuración/documentación | 168792 | 6111 | Sí |
| `XMLModelProvider/Themes/office/Scripts/jquery-1.4.1.min.js` | Distribución activa/configuración/documentación | 71922 | 167 | Sí |
| `XMLModelProvider/Themes/office/Scripts/jquery-1.6.2.js` | Distribución activa/configuración/documentación | 91573 | 18 | Sí |
| `XMLModelProvider/Themes/office/Scripts/jquery-migrate.js` | Distribución activa/configuración/documentación | 7200 | 2 | Sí |
| `XMLModelProvider/Themes/office/Scripts/jquery-ui.js` | Distribución activa/configuración/documentación | 237560 | 13 | Sí |
| `XMLModelProvider/Themes/office/Scripts/jquery.js` | Distribución activa/configuración/documentación | 92633 | 5 | Sí |
| `XMLModelProvider/Themes/office/Scripts/jquery.svg.js` | Distribución activa/configuración/documentación | 19222 | 6 | Sí |
| `XMLModelProvider/Themes/office/Scripts/jstree.js` | Distribución activa/configuración/documentación | 246120 | 6743 | Sí |
| `XMLModelProvider/Themes/office/Styles/BrowseStyles.css` | Distribución activa/configuración/documentación | 5781 | 288 | Sí |
| `XMLModelProvider/Themes/office/Styles/EditStyles.css` | Distribución activa/configuración/documentación | 4651 | 233 | Sí |
| `XMLModelProvider/Themes/office/Styles/images/ui-bg_flat_0_aaaaaa_40x100.png` | Distribución activa/configuración/documentación | 251 | — | Sí |
| `XMLModelProvider/Themes/office/Styles/images/ui-bg_flat_55_fbec88_40x100.png` | Distribución activa/configuración/documentación | 261 | — | Sí |
| `XMLModelProvider/Themes/office/Styles/images/ui-bg_glass_75_d0e5f5_1x400.png` | Distribución activa/configuración/documentación | 375 | — | Sí |
| `XMLModelProvider/Themes/office/Styles/images/ui-bg_glass_85_dfeffc_1x400.png` | Distribución activa/configuración/documentación | 380 | — | Sí |
| `XMLModelProvider/Themes/office/Styles/images/ui-bg_glass_95_fef1ec_1x400.png` | Distribución activa/configuración/documentación | 371 | — | Sí |
| `XMLModelProvider/Themes/office/Styles/images/ui-bg_gloss-wave_55_5c9ccc_500x100.png` | Distribución activa/configuración/documentación | 5863 | — | Sí |
| `XMLModelProvider/Themes/office/Styles/images/ui-bg_inset-hard_100_f5f8f9_1x100.png` | Distribución activa/configuración/documentación | 372 | — | Sí |
| `XMLModelProvider/Themes/office/Styles/images/ui-bg_inset-hard_100_fcfdfd_1x100.png` | Distribución activa/configuración/documentación | 331 | — | Sí |
| `XMLModelProvider/Themes/office/Styles/images/ui-icons_217bc0_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | Sí |
| `XMLModelProvider/Themes/office/Styles/images/ui-icons_2e83ff_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | Sí |
| `XMLModelProvider/Themes/office/Styles/images/ui-icons_469bdd_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | Sí |
| `XMLModelProvider/Themes/office/Styles/images/ui-icons_6da8d5_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | Sí |
| `XMLModelProvider/Themes/office/Styles/images/ui-icons_cd0a0a_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | Sí |
| `XMLModelProvider/Themes/office/Styles/images/ui-icons_d8e7f3_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | Sí |
| `XMLModelProvider/Themes/office/Styles/images/ui-icons_f9bd01_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | Sí |
| `XMLModelProvider/Themes/office/Styles/jquery-ui.css` | Distribución activa/configuración/documentación | 35922 | 1199 | Sí |
| `XMLModelProvider/Themes/office/Styles/MainStyles.css` | Distribución activa/configuración/documentación | 5035 | 270 | Sí |
| `XMLModelProvider/Themes/office/Styles/Site.css` | Distribución activa/configuración/documentación | 4258 | 294 | Sí |
| `XMLModelProvider/Themes/office/Styles/Styles.css` | Distribución activa/configuración/documentación | 8493 | 494 | Sí |
| `XMLModelProvider/Themes/office/Styles/themes/default/32px.png` | Distribución activa/configuración/documentación | 3121 | — | Sí |
| `XMLModelProvider/Themes/office/Styles/themes/default/40px.png` | Distribución activa/configuración/documentación | 1880 | — | Sí |
| `XMLModelProvider/Themes/office/Styles/themes/default/style.css` | Distribución activa/configuración/documentación | 29554 | 989 | Sí |
| `XMLModelProvider/Themes/office/Styles/themes/default/style.min.css` | Distribución activa/configuración/documentación | 24311 | 1 | Sí |
| `XMLModelProvider/Themes/office/Styles/themes/default/throbber.gif` | Distribución activa/configuración/documentación | 1720 | — | Sí |
| `XMLModelProvider/Themes/portal/fonts/fa-regular-400 old.woff` | Distribución activa/configuración/documentación | 14672 | — | Sí |
| `XMLModelProvider/Themes/portal/fonts/fa-regular-400.woff` | Distribución activa/configuración/documentación | 18112 | — | Sí |
| `XMLModelProvider/Themes/portal/fonts/fa-solid-900 old.woff` | Distribución activa/configuración/documentación | 55484 | — | Sí |
| `XMLModelProvider/Themes/portal/fonts/fa-solid-900.woff` | Distribución activa/configuración/documentación | 95436 | — | Sí |
| `XMLModelProvider/Themes/portal/fonts/fontawesome-webfont.woff` | Distribución activa/configuración/documentación | 98024 | — | Sí |
| `XMLModelProvider/Themes/portal/fonts/glyphicons-halflings-regular.woff` | Distribución activa/configuración/documentación | 23424 | — | Sí |
| `XMLModelProvider/Themes/portal/fonts/PermanentMarker.woff` | Distribución activa/configuración/documentación | 20816 | — | Sí |
| `XMLModelProvider/Themes/portal/fonts/PermanentMarker.woff2` | Distribución activa/configuración/documentación | 20816 | — | Sí |
| `XMLModelProvider/Themes/portal/images/backg.jpg` | Distribución activa/configuración/documentación | 306917 | — | Sí |
| `XMLModelProvider/Themes/portal/images/BackG/BackG2.jpg` | Distribución activa/configuración/documentación | 87556 | — | Sí |
| `XMLModelProvider/Themes/portal/images/BackG/Fondo.jpg` | Distribución activa/configuración/documentación | 435136 | — | Sí |
| `XMLModelProvider/Themes/portal/images/envlogo.png` | Distribución activa/configuración/documentación | 378870 | — | Sí |
| `XMLModelProvider/Themes/portal/images/Login/BoxTitle.png` | Distribución activa/configuración/documentación | 14591 | — | Sí |
| `XMLModelProvider/Themes/portal/login/backg.svg` | Distribución activa/configuración/documentación | 33262 | — | Sí |
| `XMLModelProvider/Themes/portal/Scripts/CustomLogin.js` | Distribución activa/configuración/documentación | 2590 | 77 | Sí |
| `XMLModelProvider/Themes/portal/Styles/BrowseStyles.css` | Distribución activa/configuración/documentación | 11772 | 381 | Sí |
| `XMLModelProvider/Themes/portal/Styles/BrowseStyles.css.map` | Distribución activa/configuración/documentación | 4843 | — | Sí |
| `XMLModelProvider/Themes/portal/Styles/BrowseStyles.less` | Distribución activa/configuración/documentación | 10360 | 400 | Sí |
| `XMLModelProvider/Themes/portal/Styles/BrowseStyles.min.css` | Distribución activa/configuración/documentación | 9327 | 1 | Sí |
| `XMLModelProvider/Themes/portal/Styles/BrowseStylesx.css` | Distribución activa/configuración/documentación | 6041 | 300 | Sí |
| `XMLModelProvider/Themes/portal/Styles/components.css` | Distribución activa/configuración/documentación | 295 | 11 | Sí |
| `XMLModelProvider/Themes/portal/Styles/components.css.map` | Distribución activa/configuración/documentación | 78 | — | Sí |
| `XMLModelProvider/Themes/portal/Styles/components.less` | Distribución activa/configuración/documentación | 1287 | 54 | Sí |
| `XMLModelProvider/Themes/portal/Styles/components.min.css` | Distribución activa/configuración/documentación | 3 | 0 | Sí |
| `XMLModelProvider/Themes/portal/Styles/EditStyles.css` | Distribución activa/configuración/documentación | 11950 | 400 | Sí |
| `XMLModelProvider/Themes/portal/Styles/EditStyles.css.map` | Distribución activa/configuración/documentación | 5019 | — | Sí |
| `XMLModelProvider/Themes/portal/Styles/EditStyles.less` | Distribución activa/configuración/documentación | 12416 | 464 | Sí |
| `XMLModelProvider/Themes/portal/Styles/EditStyles.min.css` | Distribución activa/configuración/documentación | 9671 | 1 | Sí |
| `XMLModelProvider/Themes/portal/Styles/EnvSelStyles.css` | Distribución activa/configuración/documentación | 3530 | 182 | Sí |
| `XMLModelProvider/Themes/portal/Styles/LoginStyles.css` | Distribución activa/configuración/documentación | 8840 | 443 | Sí |
| `XMLModelProvider/Themes/portal/Styles/LoginStyles.css.map` | Distribución activa/configuración/documentación | 2575 | — | Sí |
| `XMLModelProvider/Themes/portal/Styles/LoginStyles.less` | Distribución activa/configuración/documentación | 9926 | 508 | Sí |
| `XMLModelProvider/Themes/portal/Styles/LoginStyles.min.css` | Distribución activa/configuración/documentación | 5093 | 1 | Sí |
| `XMLModelProvider/Themes/portal/Styles/MainStyles.css` | Distribución activa/configuración/documentación | 29032 | 820 | Sí |
| `XMLModelProvider/Themes/portal/Styles/MainStyles.css.map` | Distribución activa/configuración/documentación | 11603 | — | Sí |
| `XMLModelProvider/Themes/portal/Styles/MainStyles.less` | Distribución activa/configuración/documentación | 34482 | 923 | Sí |
| `XMLModelProvider/Themes/portal/Styles/MainStyles.min.css` | Distribución activa/configuración/documentación | 23115 | 1 | Sí |
| `XMLModelProvider/Themes/portal/Styles/PassChangeStyles.css` | Distribución activa/configuración/documentación | 9379 | 437 | Sí |
| `XMLModelProvider/Themes/portal/Styles/Styles.css` | Distribución activa/configuración/documentación | 8086 | 333 | Sí |
| `XMLModelProvider/Themes/portal/Styles/Styles.css.map` | Distribución activa/configuración/documentación | 3270 | — | Sí |
| `XMLModelProvider/Themes/portal/Styles/Styles.less` | Distribución activa/configuración/documentación | 9134 | 412 | Sí |
| `XMLModelProvider/Themes/portal/Styles/Styles.min.css` | Distribución activa/configuración/documentación | 6081 | 1 | Sí |
| `XMLModelProvider/Themes/portal/Styles/variables.css` | Distribución activa/configuración/documentación | 294 | 11 | Sí |
| `XMLModelProvider/Themes/portal/Styles/variables.css.map` | Distribución activa/configuración/documentación | 77 | — | Sí |
| `XMLModelProvider/Themes/portal/Styles/variables.less` | Distribución activa/configuración/documentación | 1659 | 57 | Sí |
| `XMLModelProvider/Themes/portal/Styles/variables.min.css` | Distribución activa/configuración/documentación | 3 | 0 | Sí |
| `XMLModelProvider/Themes/portalbase/fonts/fa-regular-400 old.woff` | Distribución activa/configuración/documentación | 14672 | — | Sí |
| `XMLModelProvider/Themes/portalbase/fonts/fa-regular-400.woff` | Distribución activa/configuración/documentación | 18112 | — | Sí |
| `XMLModelProvider/Themes/portalbase/fonts/fa-solid-900 old.woff` | Distribución activa/configuración/documentación | 55484 | — | Sí |
| `XMLModelProvider/Themes/portalbase/fonts/fa-solid-900.woff` | Distribución activa/configuración/documentación | 104004 | — | Sí |
| `XMLModelProvider/Themes/portalbase/fonts/fontawesome-webfont.woff` | Distribución activa/configuración/documentación | 98024 | — | Sí |
| `XMLModelProvider/Themes/portalbase/fonts/glyphicons-halflings-regular.woff` | Distribución activa/configuración/documentación | 23424 | — | Sí |
| `XMLModelProvider/Themes/portalbase/fonts/LexendDeca-VariableFont_wght.ttf` | Distribución activa/configuración/documentación | 174048 | — | Sí |
| `XMLModelProvider/Themes/portalbase/images/backg.jpg` | Distribución activa/configuración/documentación | 306917 | — | Sí |
| `XMLModelProvider/Themes/portalbase/images/BackG/AppIcon.png` | Distribución activa/configuración/documentación | 6354 | — | Sí |
| `XMLModelProvider/Themes/portalbase/images/BackG/BackG2.jpg` | Distribución activa/configuración/documentación | 87556 | — | Sí |
| `XMLModelProvider/Themes/portalbase/images/BackG/Fondo.jpg` | Distribución activa/configuración/documentación | 435136 | — | Sí |
| `XMLModelProvider/Themes/portalbase/images/BackG/ItemBG.jpg` | Distribución activa/configuración/documentación | 14361 | — | Sí |
| `XMLModelProvider/Themes/portalbase/images/BackG/Logo.png` | Distribución activa/configuración/documentación | 19023 | — | Sí |
| `XMLModelProvider/Themes/portalbase/images/BackG/LogoSmall.png` | Distribución activa/configuración/documentación | 5026 | — | Sí |
| `XMLModelProvider/Themes/portalbase/images/Login/avatar.jpg` | Distribución activa/configuración/documentación | 404142 | — | Sí |
| `XMLModelProvider/Themes/portalbase/images/Login/BoxTitle.png` | Distribución activa/configuración/documentación | 14591 | — | Sí |
| `XMLModelProvider/Themes/portalbase/images/Login/EvolverLogo.png` | Distribución activa/configuración/documentación | 61014 | — | Sí |
| `XMLModelProvider/Themes/portalbase/images/Login/EvolverLogoSmall old.png` | Distribución activa/configuración/documentación | 12750 | — | Sí |
| `XMLModelProvider/Themes/portalbase/images/Login/EvolverLogoSmall.png` | Distribución activa/configuración/documentación | 32132 | — | Sí |
| `XMLModelProvider/Themes/portalbase/images/Login/login_pic.jpg` | Distribución activa/configuración/documentación | 177033 | — | Sí |
| `XMLModelProvider/Themes/portalbase/images/Login/LoginBGGrad.jpg` | Distribución activa/configuración/documentación | 902 | — | Sí |
| `XMLModelProvider/Themes/portalbase/images/Login/LoginBGGrad.png` | Distribución activa/configuración/documentación | 315 | — | Sí |
| `XMLModelProvider/Themes/portalbase/images/Login/LoginBox.png` | Distribución activa/configuración/documentación | 33791 | — | Sí |
| `XMLModelProvider/Themes/portalbase/images/Login/logoIP - Copy.png` | Distribución activa/configuración/documentación | 32132 | — | Sí |
| `XMLModelProvider/Themes/portalbase/images/Login/vert_line.jpg` | Distribución activa/configuración/documentación | 878 | — | Sí |
| `XMLModelProvider/Themes/portalbase/schemes/Default.xml` | Distribución activa/configuración/documentación | 17230 | 181 | Sí |
| `XMLModelProvider/Themes/portalbase/Styles/BrowseStyles.css` | Distribución activa/configuración/documentación | 14673 | 584 | Sí |
| `XMLModelProvider/Themes/portalbase/Styles/BrowseStyles.css.map` | Distribución activa/configuración/documentación | 4843 | — | Sí |
| `XMLModelProvider/Themes/portalbase/Styles/BrowseStyles.less` | Distribución activa/configuración/documentación | 14932 | 614 | Sí |
| `XMLModelProvider/Themes/portalbase/Styles/BrowseStyles.min.css` | Distribución activa/configuración/documentación | 9841 | 1 | Sí |
| `XMLModelProvider/Themes/portalbase/Styles/BrowseStylesx.css` | Distribución activa/configuración/documentación | 6041 | 300 | Sí |
| `XMLModelProvider/Themes/portalbase/Styles/components.css` | Distribución activa/configuración/documentación | 251 | 10 | Sí |
| `XMLModelProvider/Themes/portalbase/Styles/components.css.map` | Distribución activa/configuración/documentación | 78 | — | Sí |
| `XMLModelProvider/Themes/portalbase/Styles/components.less` | Distribución activa/configuración/documentación | 1793 | 74 | Sí |
| `XMLModelProvider/Themes/portalbase/Styles/components.min.css` | Distribución activa/configuración/documentación | 3 | 0 | Sí |
| `XMLModelProvider/Themes/portalbase/Styles/EditStyles.css` | Distribución activa/configuración/documentación | 10442 | 433 | Sí |
| `XMLModelProvider/Themes/portalbase/Styles/EditStyles.css.map` | Distribución activa/configuración/documentación | 5019 | — | Sí |
| `XMLModelProvider/Themes/portalbase/Styles/EditStyles.less` | Distribución activa/configuración/documentación | 11123 | 451 | Sí |
| `XMLModelProvider/Themes/portalbase/Styles/EditStyles.min.css` | Distribución activa/configuración/documentación | 7395 | 1 | Sí |
| `XMLModelProvider/Themes/portalbase/Styles/EnvSelStyles.css` | Distribución activa/configuración/documentación | 3723 | 191 | Sí |
| `XMLModelProvider/Themes/portalbase/Styles/LoginStyles.css` | Distribución activa/configuración/documentación | 4903 | 225 | Sí |
| `XMLModelProvider/Themes/portalbase/Styles/LoginStyles.css.map` | Distribución activa/configuración/documentación | 2575 | — | Sí |
| `XMLModelProvider/Themes/portalbase/Styles/LoginStyles.less` | Distribución activa/configuración/documentación | 5532 | 257 | Sí |
| `XMLModelProvider/Themes/portalbase/Styles/LoginStyles.min.css` | Distribución activa/configuración/documentación | 3631 | 1 | Sí |
| `XMLModelProvider/Themes/portalbase/Styles/MainStyles.css` | Distribución activa/configuración/documentación | 34915 | 992 | Sí |
| `XMLModelProvider/Themes/portalbase/Styles/MainStyles.css.map` | Distribución activa/configuración/documentación | 11603 | — | Sí |
| `XMLModelProvider/Themes/portalbase/Styles/MainStyles.less` | Distribución activa/configuración/documentación | 42073 | 1129 | Sí |
| `XMLModelProvider/Themes/portalbase/Styles/MainStyles.min.css` | Distribución activa/configuración/documentación | 27315 | 1 | Sí |
| `XMLModelProvider/Themes/portalbase/Styles/PassChangeStyles.css` | Distribución activa/configuración/documentación | 9379 | 437 | Sí |
| `XMLModelProvider/Themes/portalbase/Styles/Styles.css` | Distribución activa/configuración/documentación | 19925 | 784 | Sí |
| `XMLModelProvider/Themes/portalbase/Styles/Styles.css.map` | Distribución activa/configuración/documentación | 3270 | — | Sí |
| `XMLModelProvider/Themes/portalbase/Styles/Styles.less` | Distribución activa/configuración/documentación | 23584 | 982 | Sí |
| `XMLModelProvider/Themes/portalbase/Styles/Styles.min.css` | Distribución activa/configuración/documentación | 14434 | 1 | Sí |
| `XMLModelProvider/Themes/portalbase/Styles/variables.css` | Distribución activa/configuración/documentación | 29289 | 827 | Sí |
| `XMLModelProvider/Themes/portalbase/Styles/variables.css.map` | Distribución activa/configuración/documentación | 77 | — | Sí |
| `XMLModelProvider/Themes/portalbase/Styles/variables.less` | Distribución activa/configuración/documentación | 1673 | 58 | Sí |
| `XMLModelProvider/Themes/portalbase/Styles/variables.min.css` | Distribución activa/configuración/documentación | 23479 | 1 | Sí |
| `XMLModelProvider/Themes/produce/Images/Elements/asterisk.png` | Distribución activa/configuración/documentación | 422 | — | Sí |
| `XMLModelProvider/Themes/produce/Images/Elements/download.png` | Distribución activa/configuración/documentación | 471 | — | Sí |
| `XMLModelProvider/Themes/produce/Scripts/Custom/CustomMain.js` | Distribución activa/configuración/documentación | 115 | 3 | Sí |
| `XMLModelProvider/Themes/produce/Styles/BrowseStyles.css` | Distribución activa/configuración/documentación | 7649 | 366 | Sí |
| `XMLModelProvider/Themes/produce/Styles/custimg/applogo.png` | Distribución activa/configuración/documentación | 2156 | — | Sí |
| `XMLModelProvider/Themes/produce/Styles/custimg/logo.png` | Distribución activa/configuración/documentación | 14991 | — | Sí |
| `XMLModelProvider/Themes/produce/Styles/EditStyles.css` | Distribución activa/configuración/documentación | 6579 | 322 | Sí |
| `XMLModelProvider/Themes/produce/Styles/images/ui-bg_flat_0_aaaaaa_40x100.png` | Distribución activa/configuración/documentación | 251 | — | Sí |
| `XMLModelProvider/Themes/produce/Styles/images/ui-bg_flat_55_fbec88_40x100.png` | Distribución activa/configuración/documentación | 261 | — | Sí |
| `XMLModelProvider/Themes/produce/Styles/images/ui-bg_glass_75_d0e5f5_1x400.png` | Distribución activa/configuración/documentación | 375 | — | Sí |
| `XMLModelProvider/Themes/produce/Styles/images/ui-bg_glass_85_dfeffc_1x400.png` | Distribución activa/configuración/documentación | 380 | — | Sí |
| `XMLModelProvider/Themes/produce/Styles/images/ui-bg_glass_95_fef1ec_1x400.png` | Distribución activa/configuración/documentación | 371 | — | Sí |
| `XMLModelProvider/Themes/produce/Styles/images/ui-bg_gloss-wave_55_5c9ccc_500x100.png` | Distribución activa/configuración/documentación | 5863 | — | Sí |
| `XMLModelProvider/Themes/produce/Styles/images/ui-bg_inset-hard_100_f5f8f9_1x100.png` | Distribución activa/configuración/documentación | 372 | — | Sí |
| `XMLModelProvider/Themes/produce/Styles/images/ui-bg_inset-hard_100_fcfdfd_1x100.png` | Distribución activa/configuración/documentación | 331 | — | Sí |
| `XMLModelProvider/Themes/produce/Styles/images/ui-icons_217bc0_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | Sí |
| `XMLModelProvider/Themes/produce/Styles/images/ui-icons_2e83ff_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | Sí |
| `XMLModelProvider/Themes/produce/Styles/images/ui-icons_469bdd_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | Sí |
| `XMLModelProvider/Themes/produce/Styles/images/ui-icons_6da8d5_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | Sí |
| `XMLModelProvider/Themes/produce/Styles/images/ui-icons_cd0a0a_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | Sí |
| `XMLModelProvider/Themes/produce/Styles/images/ui-icons_d8e7f3_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | Sí |
| `XMLModelProvider/Themes/produce/Styles/images/ui-icons_f9bd01_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | Sí |
| `XMLModelProvider/Themes/produce/Styles/jquery-ui.css` | Distribución activa/configuración/documentación | 35922 | 1199 | Sí |
| `XMLModelProvider/Themes/produce/Styles/MainStyles.css` | Distribución activa/configuración/documentación | 7890 | 410 | Sí |
| `XMLModelProvider/Themes/produce/Styles/Site.css` | Distribución activa/configuración/documentación | 4258 | 294 | Sí |
| `XMLModelProvider/Themes/produce/Styles/Styles.css` | Distribución activa/configuración/documentación | 12166 | 637 | Sí |
| `XMLModelProvider/Themes/produce/Styles/themes/default/32px.png` | Distribución activa/configuración/documentación | 3121 | — | Sí |
| `XMLModelProvider/Themes/produce/Styles/themes/default/40px.png` | Distribución activa/configuración/documentación | 1880 | — | Sí |
| `XMLModelProvider/Themes/produce/Styles/themes/default/style.css` | Distribución activa/configuración/documentación | 29554 | 989 | Sí |
| `XMLModelProvider/Themes/produce/Styles/themes/default/style.min.css` | Distribución activa/configuración/documentación | 24311 | 1 | Sí |
| `XMLModelProvider/Themes/produce/Styles/themes/default/throbber.gif` | Distribución activa/configuración/documentación | 1720 | — | Sí |
| `XMLModelProvider/Themes/produce2/Fonts/glyphicons-halflings-regular.woff` | Distribución activa/configuración/documentación | 23424 | — | Sí |
| `XMLModelProvider/Themes/produce2/Images/Elements/asterisk.png` | Distribución activa/configuración/documentación | 422 | — | Sí |
| `XMLModelProvider/Themes/produce2/Scripts/Custom/CustomMain.js` | Distribución activa/configuración/documentación | 115 | 3 | Sí |
| `XMLModelProvider/Themes/produce2/Styles/BrowseStyles.css` | Distribución activa/configuración/documentación | 8983 | 428 | Sí |
| `XMLModelProvider/Themes/produce2/Styles/custimg/applogo.png` | Distribución activa/configuración/documentación | 2156 | — | Sí |
| `XMLModelProvider/Themes/produce2/Styles/custimg/logo.png` | Distribución activa/configuración/documentación | 10793 | — | Sí |
| `XMLModelProvider/Themes/produce2/Styles/EditStyles.css` | Distribución activa/configuración/documentación | 7975 | 388 | Sí |
| `XMLModelProvider/Themes/produce2/Styles/images/ui-bg_flat_0_aaaaaa_40x100.png` | Distribución activa/configuración/documentación | 251 | — | Sí |
| `XMLModelProvider/Themes/produce2/Styles/images/ui-bg_glass_75_d0e5f5_1x400.png` | Distribución activa/configuración/documentación | 375 | — | Sí |
| `XMLModelProvider/Themes/produce2/Styles/images/ui-bg_glass_85_dfeffc_1x400.png` | Distribución activa/configuración/documentación | 380 | — | Sí |
| `XMLModelProvider/Themes/produce2/Styles/images/ui-bg_glass_95_fef1ec_1x400.png` | Distribución activa/configuración/documentación | 371 | — | Sí |
| `XMLModelProvider/Themes/produce2/Styles/images/ui-bg_gloss-wave_55_5c9ccc_500x100.png` | Distribución activa/configuración/documentación | 5863 | — | Sí |
| `XMLModelProvider/Themes/produce2/Styles/images/ui-bg_inset-hard_100_f5f8f9_1x100.png` | Distribución activa/configuración/documentación | 372 | — | Sí |
| `XMLModelProvider/Themes/produce2/Styles/images/ui-bg_inset-hard_100_fcfdfd_1x100.png` | Distribución activa/configuración/documentación | 331 | — | Sí |
| `XMLModelProvider/Themes/produce2/Styles/images/ui-icons_217bc0_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | Sí |
| `XMLModelProvider/Themes/produce2/Styles/images/ui-icons_2e83ff_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | Sí |
| `XMLModelProvider/Themes/produce2/Styles/images/ui-icons_469bdd_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | Sí |
| `XMLModelProvider/Themes/produce2/Styles/images/ui-icons_6da8d5_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | Sí |
| `XMLModelProvider/Themes/produce2/Styles/images/ui-icons_cd0a0a_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | Sí |
| `XMLModelProvider/Themes/produce2/Styles/images/ui-icons_d8e7f3_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | Sí |
| `XMLModelProvider/Themes/produce2/Styles/images/ui-icons_f9bd01_256x240.png` | Distribución activa/configuración/documentación | 4599 | — | Sí |
| `XMLModelProvider/Themes/produce2/Styles/jquery-ui.css` | Distribución activa/configuración/documentación | 35922 | 1199 | Sí |
| `XMLModelProvider/Themes/produce2/Styles/MainStyles.css` | Distribución activa/configuración/documentación | 8133 | 425 | Sí |
| `XMLModelProvider/Themes/produce2/Styles/Site.css` | Distribución activa/configuración/documentación | 4258 | 294 | Sí |
| `XMLModelProvider/Themes/produce2/Styles/Styles.css` | Distribución activa/configuración/documentación | 13589 | 712 | Sí |
| `XMLModelProvider/Themes/produce2/Styles/themes/default/32px.png` | Distribución activa/configuración/documentación | 3121 | — | Sí |
| `XMLModelProvider/Themes/produce2/Styles/themes/default/40px.png` | Distribución activa/configuración/documentación | 1880 | — | Sí |
| `XMLModelProvider/Themes/produce2/Styles/themes/default/style.css` | Distribución activa/configuración/documentación | 29554 | 989 | Sí |
| `XMLModelProvider/Themes/produce2/Styles/themes/default/style.min.css` | Distribución activa/configuración/documentación | 24311 | 1 | Sí |
| `XMLModelProvider/Themes/produce2/Styles/themes/default/throbber.gif` | Distribución activa/configuración/documentación | 1720 | — | Sí |
| `XMLModelProvider/Version/DataFixes/20260724_ReconstruirEloHistorico_chess_desa.sql` | Distribución activa/configuración/documentación | 48339 | 981 | Sí |
| `XMLModelProvider/Version/DataFixes/20260724_ReconstruirEloHistorico_chessface.sql` | Distribución activa/configuración/documentación | 8898 | 239 | Sí |
| `XMLModelProvider/Version/DataFixes/20260727_CompletarEloPosteriorChessface.sql` | Distribución activa/configuración/documentación | 9794 | 263 | Sí |
| `XMLModelProvider/Version/DataFixes/20260820_EstablecerSesionesDisponiblesChessface.sql` | Distribución activa/configuración/documentación | 1201 | 38 | Sí |
| `XMLModelProvider/Version/DataFixes/20261009_CopiarDataAcademiaQA_XT8_a_XT6.sql` | Distribución activa/configuración/documentación | 13582 | 428 | Sí |
| `XMLModelProvider/Version/DataFixes/20261009_ImportarEstudiosProduccion_a_XT6.ps1` | Distribución activa/configuración/documentación | 7964 | 220 | Sí |
| `XMLModelProvider/Version/DataFixes/20261014_ImportarEjerciciosProduccion.ps1` | Distribución activa/configuración/documentación | 7518 | 185 | Sí |
| `XMLModelProvider/Version/SPs/20260716_RepararIntegridadChessfacePartidas.sql` | Distribución activa/configuración/documentación | 7072 | 217 | Sí |
| `XMLModelProvider/Version/SPs/safe_LMS_EnterCourse_chessface.sql` | Distribución activa/configuración/documentación | 4724 | 133 | Sí |
| `XMLModelProvider/Version/SPs/safe_LMS_EnterCourse.sql` | Distribución activa/configuración/documentación | 4939 | 136 | Sí |
| `XMLModelProvider/Version/SPs/safe_LMS_JoinSession_chessface.sql` | Distribución activa/configuración/documentación | 5470 | 139 | Sí |
| `XMLModelProvider/Version/SPs/safe_LMS_JoinSession.sql` | Distribución activa/configuración/documentación | 5499 | 140 | Sí |
| `XMLModelProvider/Version/SPs/SP_ActualizarSnapshotPartida_chessface.sql` | Distribución activa/configuración/documentación | 2461 | 67 | Sí |
| `XMLModelProvider/Version/SPs/SP_ActualizarSnapshotPartida.sql` | Distribución activa/configuración/documentación | 2470 | 67 | Sí |
| `XMLModelProvider/Version/SPs/SP_CancelarDesafio.sql` | Distribución activa/configuración/documentación | 1600 | 55 | Sí |
| `XMLModelProvider/Version/SPs/SP_CancelarMisDesafios.sql` | Distribución activa/configuración/documentación | 2229 | 72 | Sí |
| `XMLModelProvider/Version/SPs/SP_ConfirmarPagoYAsignarSesiones_chessface.sql` | Distribución activa/configuración/documentación | 9286 | 222 | Sí |
| `XMLModelProvider/Version/SPs/SP_ConfirmarPagoYAsignarSesiones.sql` | Distribución activa/configuración/documentación | 9325 | 222 | Sí |
| `XMLModelProvider/Version/SPs/SP_CrearDesafio.sql` | Distribución activa/configuración/documentación | 7528 | 185 | Sí |
| `XMLModelProvider/Version/SPs/SP_CrearPartidaTorneoArena_chessface.sql` | Distribución activa/configuración/documentación | 14815 | 411 | Sí |
| `XMLModelProvider/Version/SPs/SP_CrearPartidaTorneoArena.sql` | Distribución activa/configuración/documentación | 14881 | 411 | Sí |
| `XMLModelProvider/Version/SPs/SP_EmparejarTorneoSuizo_chessface.sql` | Distribución activa/configuración/documentación | 25434 | 635 | Sí |
| `XMLModelProvider/Version/SPs/SP_EmparejarTorneoSuizo.sql` | Distribución activa/configuración/documentación | 25539 | 635 | Sí |
| `XMLModelProvider/Version/SPs/SP_FinalizarPartidaConElo_chessface.sql` | Distribución activa/configuración/documentación | 9853 | 246 | Sí |
| `XMLModelProvider/Version/SPs/SP_FinalizarPartidaConElo.sql` | Distribución activa/configuración/documentación | 9898 | 246 | Sí |
| `XMLModelProvider/Version/SPs/SP_GetRandomUSUUsuarioByEloRangeTipoPartida.sql` | Distribución activa/configuración/documentación | 3267 | 90 | Sí |
| `XMLModelProvider/Version/SPs/SP_InicializarSnapshotPartida.sql` | Distribución activa/configuración/documentación | 2432 | 66 | Sí |
| `XMLModelProvider/Version/SPs/SP_ListarDesafiosDisponibles.sql` | Distribución activa/configuración/documentación | 5852 | 133 | Sí |
| `XMLModelProvider/Version/SPs/SP_ListarMisDesafios.sql` | Distribución activa/configuración/documentación | 3352 | 76 | Sí |
| `XMLModelProvider/Version/SPs/SP_ObtenerContextoEloPartida_chessface.sql` | Distribución activa/configuración/documentación | 7443 | 209 | Sí |
| `XMLModelProvider/Version/SPs/SP_ObtenerContextoEloPartida.sql` | Distribución activa/configuración/documentación | 7488 | 209 | Sí |
| `XMLModelProvider/Version/SPs/SP_ObtenerDetallePartidaJugadores.sql` | Distribución activa/configuración/documentación | 2548 | 67 | Sí |
| `XMLModelProvider/Version/SPs/SP_ObtenerEstadoEnVivoTorneo_chessface.sql` | Distribución activa/configuración/documentación | 1947 | 44 | Sí |
| `XMLModelProvider/Version/SPs/SP_ObtenerEstadoEnVivoTorneo.sql` | Distribución activa/configuración/documentación | 1965 | 44 | Sí |
| `XMLModelProvider/Version/SPs/SP_ObtenerGanadoresTorneo.sql` | Distribución activa/configuración/documentación | 2093 | 61 | Sí |
| `XMLModelProvider/Version/SPs/SP_ObtenerPartidasEnVivoTorneo_chessface.sql` | Distribución activa/configuración/documentación | 1259 | 32 | Sí |
| `XMLModelProvider/Version/SPs/SP_ObtenerPartidasEnVivoTorneo.sql` | Distribución activa/configuración/documentación | 1280 | 32 | Sí |
| `XMLModelProvider/Version/SPs/SP_ObtenerRatingsJugadorTipoPartida_chessface.sql` | Distribución activa/configuración/documentación | 2106 | 66 | Sí |
| `XMLModelProvider/Version/SPs/SP_ObtenerRatingsJugadorTipoPartida.sql` | Distribución activa/configuración/documentación | 2082 | 62 | Sí |
| `XMLModelProvider/Version/SPs/SP_ObtenerUltimoColorPartidaRapida_chessface.sql` | Distribución activa/configuración/documentación | 2048 | 58 | Sí |
| `XMLModelProvider/Version/SPs/SP_ObtenerUltimoColorPartidaRapida.sql` | Distribución activa/configuración/documentación | 2066 | 58 | Sí |
| `XMLModelProvider/Version/SPs/SP_PostProcesarPartidaTorneo_chessface.sql` | Distribución activa/configuración/documentación | 6779 | 173 | Sí |
| `XMLModelProvider/Version/SPs/SP_PostProcesarPartidaTorneo.sql` | Distribución activa/configuración/documentación | 7097 | 190 | Sí |
| `XMLModelProvider/Version/SPs/SP_RegistrarMovimientoPartida.sql` | Distribución activa/configuración/documentación | 9085 | 253 | Sí |
| `XMLModelProvider/Version/SPs/SP_ResolverFinalPorTiempo_chessface.sql` | Distribución activa/configuración/documentación | 4456 | 91 | Sí |
| `XMLModelProvider/Version/SPs/SP_ResolverFinalPorTiempo.sql` | Distribución activa/configuración/documentación | 4468 | 91 | Sí |
| `XMLModelProvider/Version/SPs/SP_safe_LMS_AddModule_chessface.sql` | Distribución activa/configuración/documentación | 4210 | 153 | Sí |
| `XMLModelProvider/Version/SPs/SP_safe_LMS_AddModule.sql` | Distribución activa/configuración/documentación | 4228 | 153 | Sí |
| `XMLModelProvider/Version/SPs/SP_TomarDesafio.sql` | Distribución activa/configuración/documentación | 11766 | 284 | Sí |
| `XMLModelProvider/Version/SPs/SP_UnirseTorneoJugador.sql` | Distribución activa/configuración/documentación | 7839 | 238 | Sí |
| `XMLModelProvider/Version/SPs/SP_USUUsuario_ActualizarPerfil.sql` | Distribución activa/configuración/documentación | 641 | 24 | Sí |
| `XMLModelProvider/Version/SPs/SP_ValidarDisponibilidadJugadorPartida.sql` | Distribución activa/configuración/documentación | 3884 | 105 | Sí |
| `XMLModelProvider/Version/SPs/SP_ValidarInscripcion.sql` | Distribución activa/configuración/documentación | 1676 | 68 | Sí |
| `XMLModelProvider/Version/SPs/SP_ValidationACACursoOfertado_chessface.sql` | Distribución activa/configuración/documentación | 1530 | 49 | Sí |
| `XMLModelProvider/Version/SPs/SP_ValidationACACursoOfertado.sql` | Distribución activa/configuración/documentación | 1536 | 49 | Sí |
| `XMLModelProvider/Version/SPs/TR_Chess_ACACurso_CrearTableroInicial_chessface.sql` | Distribución activa/configuración/documentación | 1072 | 39 | Sí |
| `XMLModelProvider/Version/SPs/TR_Chess_ACACurso_CrearTableroInicial.sql` | Distribución activa/configuración/documentación | 1084 | 39 | Sí |
| `XMLModelProvider/Version/Wfs/actualizarPago.xml` | Distribución activa/configuración/documentación | 3481 | 38 | Sí |
| `XMLModelProvider/Version/Wfs/ActualizarSnapshotPartida.xml` | Distribución activa/configuración/documentación | 1118 | 20 | Sí |
| `XMLModelProvider/Version/Wfs/AprobarCobranza.xml` | Distribución activa/configuración/documentación | 2695 | 38 | Sí |
| `XMLModelProvider/Version/Wfs/CancelarDesafio.xml` | Distribución activa/configuración/documentación | 908 | 18 | Sí |
| `XMLModelProvider/Version/Wfs/CancelarMisDesafios.xml` | Distribución activa/configuración/documentación | 935 | 18 | Sí |
| `XMLModelProvider/Version/Wfs/CancelarSuscripcion.xml` | Distribución activa/configuración/documentación | 4451 | 64 | Sí |
| `XMLModelProvider/Version/Wfs/CargarAcademias.xml` | Distribución activa/configuración/documentación | 1205 | 25 | Sí |
| `XMLModelProvider/Version/Wfs/ConsultarSuscripcion.xml` | Distribución activa/configuración/documentación | 6309 | 91 | Sí |
| `XMLModelProvider/Version/Wfs/CrearCobranza.xml` | Distribución activa/configuración/documentación | 1882 | 29 | Sí |
| `XMLModelProvider/Version/Wfs/CrearDesafio.xml` | Distribución activa/configuración/documentación | 1233 | 22 | Sí |
| `XMLModelProvider/Version/Wfs/ESTCapitulo_Guardar.xml` | Distribución activa/configuración/documentación | 4102 | 53 | Sí |
| `XMLModelProvider/Version/Wfs/FinalizarPartidaConElo.xml` | Distribución activa/configuración/documentación | 2593 | 37 | Sí |
| `XMLModelProvider/Version/Wfs/generarPago.xml` | Distribución activa/configuración/documentación | 3454 | 38 | Sí |
| `XMLModelProvider/Version/Wfs/generarPagobk.xml` | Distribución activa/configuración/documentación | 2219 | 28 | Sí |
| `XMLModelProvider/Version/Wfs/GenerarSuscripcion.xml` | Distribución activa/configuración/documentación | 4760 | 43 | Sí |
| `XMLModelProvider/Version/Wfs/GuardarSuscripcionGenerada.xml` | Distribución activa/configuración/documentación | 1082 | 19 | Sí |
| `XMLModelProvider/Version/Wfs/InscribirGrupo.xml` | Distribución activa/configuración/documentación | 3641 | 64 | Sí |
| `XMLModelProvider/Version/Wfs/ListarDesafiosDisponibles.xml` | Distribución activa/configuración/documentación | 1101 | 20 | Sí |
| `XMLModelProvider/Version/Wfs/ListarMisDesafios.xml` | Distribución activa/configuración/documentación | 829 | 17 | Sí |
| `XMLModelProvider/Version/Wfs/ObtenerBordesDisponibles.xml` | Distribución activa/configuración/documentación | 905 | 17 | Sí |
| `XMLModelProvider/Version/Wfs/ObtenerColeccionesDisponibles.xml` | Distribución activa/configuración/documentación | 923 | 17 | Sí |
| `XMLModelProvider/Version/Wfs/ObtenerConfiguracionMercadoPago.xml` | Distribución activa/configuración/documentación | 1010 | 18 | Sí |
| `XMLModelProvider/Version/Wfs/ObtenerContextoEloPartida.xml` | Distribución activa/configuración/documentación | 933 | 18 | Sí |
| `XMLModelProvider/Version/Wfs/ObtenerDashboardPerfil.xml` | Distribución activa/configuración/documentación | 5221 | 75 | Sí |
| `XMLModelProvider/Version/Wfs/ObtenerDetallePartida.xml` | Distribución activa/configuración/documentación | 4786 | 80 | Sí |
| `XMLModelProvider/Version/Wfs/ObtenerEjerciciosBatalla.xml` | Distribución activa/configuración/documentación | 1942 | 24 | Sí |
| `XMLModelProvider/Version/Wfs/ObtenerEjerciciosClassroomPorTema.xml` | Distribución activa/configuración/documentación | 1562 | 21 | Sí |
| `XMLModelProvider/Version/Wfs/ObtenerEstadoEnVivoTorneo.xml` | Distribución activa/configuración/documentación | 808 | 17 | Sí |
| `XMLModelProvider/Version/Wfs/ObtenerHoraServidorBattleRush.xml` | Distribución activa/configuración/documentación | 911 | 17 | Sí |
| `XMLModelProvider/Version/Wfs/ObtenerPartidasEnVivoTorneo.xml` | Distribución activa/configuración/documentación | 769 | 17 | Sí |
| `XMLModelProvider/Version/Wfs/ObtenerRatingsJugadorTipoPartida.xml` | Distribución activa/configuración/documentación | 872 | 17 | Sí |
| `XMLModelProvider/Version/Wfs/ObtenerTablerosDisponibles.xml` | Distribución activa/configuración/documentación | 947 | 17 | Sí |
| `XMLModelProvider/Version/Wfs/ObtenerTopEloBlitz.xml` | Distribución activa/configuración/documentación | 1024 | 17 | Sí |
| `XMLModelProvider/Version/Wfs/ObtenerUltimoColorPartidaRapida.xml` | Distribución activa/configuración/documentación | 946 | 17 | Sí |
| `XMLModelProvider/Version/Wfs/PostProcesarPartidaTorneo.xml` | Distribución activa/configuración/documentación | 879 | 18 | Sí |
| `XMLModelProvider/Version/Wfs/RegistrarEjercicioUsuario.xml` | Distribución activa/configuración/documentación | 2147 | 23 | Sí |
| `XMLModelProvider/Version/Wfs/RegistrarUsuarioGoogle.xml` | Distribución activa/configuración/documentación | 10769 | 136 | Sí |
| `XMLModelProvider/Version/Wfs/ResolverFinalPorTiempo.xml` | Distribución activa/configuración/documentación | 839 | 17 | Sí |
| `XMLModelProvider/Version/Wfs/TomarDesafio.xml` | Distribución activa/configuración/documentación | 899 | 18 | Sí |
| `XMLModelProvider/Version/Wfs/TomarDesafioAutomatico.xml` | Distribución activa/configuración/documentación | 1018 | 19 | Sí |
| `XMLModelProvider/Version/Wfs/UnirAcademia.xml` | Distribución activa/configuración/documentación | 1906 | 42 | Sí |
| `XMLModelProvider/Version/Wfs/ValidarDisponibilidadJugadorPartida.xml` | Distribución activa/configuración/documentación | 1068 | 18 | Sí |
| `XMLModelProvider/Version/Wfs/WFJson1.xml` | Distribución activa/configuración/documentación | 8530 | 55 | Sí |
| `XMLModelProvider/Workflows/Chess/Me.Vars!File` | Distribución activa/configuración/documentación | 182 | — | Sí |
| `XMLModelProvider/Workflows/Chess/ObtenerConfiguracionMercadoPago.xml` | Distribución activa/configuración/documentación | 1010 | 18 | Sí |
| `XMLModelProvider/Workflows/Chess/WFJson1.xml` | Distribución activa/configuración/documentación | 8530 | 55 | Sí |

## Comprobación de totales

Filas de archivos: 7332; rutas únicas: 7332; carpetas únicas: 1202; archivos del índice no enumerados: 0. Las sumas por clase del informe 08 coinciden con el total.

## Validación final de los entregables

Se verificaron los once archivos, 7.332 filas únicas de archivos, existencia de todos los destinos de los enlaces absolutos y cierre de los bloques de código. No se encontraron enlaces absolutos rotos. Se contrastaron valores sensibles elegibles de la configuración contra el texto de los informes sin detectar coincidencias. El estado Git final del código coincide con el observado al iniciar el inventario. Los dos documentos originales de ChessAI se conservaron.
