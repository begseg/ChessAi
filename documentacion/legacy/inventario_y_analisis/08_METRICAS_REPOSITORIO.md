# 08 · Métricas del repositorio

Fecha: **2026-10-31 (America/Lima)**. Fuente: `D:/EVOLVER/chess.desa.evolverapps.com`. Destino: `D:/EVOLVER/ChessAI`. Inspección estática del árbol de trabajo, incluidos cambios sin commit. Git: `XMLModelProvider`, rama `master`, HEAD `c2d5bae8146a9f50c85939d706c209e7983e35fd`.

Las rutas enlazadas son absolutas. **Alta** = declaración/presencia comprobada; **media** = relación inferida de referencias estáticas; **baja** = intención o consumo no verificable. Criticidad = estimación técnica por papel estructural, no impacto de negocio validado. No se analizaron reglas de negocio, no se ejecutaron aplicaciones/builds, no se consultaron bases ni servidores remotos y no se diseñó migración.

## Definiciones y reproducibilidad

Recorrido recursivo de todos los directorios, incluidos ocultos, sin seguir enlaces simbólicos. Se enumeraron archivos por ruta/tamaño y se leyeron extensiones textuales elegibles del conjunto técnico. No se descomprimieron ZIP ni se inspeccionaron contenidos de logs, media o .git. Las líneas son **líneas físicas**, incluyen comentarios/blancos/copias/versiones y código de terceros; no son SLOC semánticas ni código propio neto.

| Métrica | Valor | Base / evidencia |
| --- | --- | --- |
| Aplicaciones ejecutables identificadas | 2 | 01: Global.asax y Python app.py |
| Bibliotecas .NET declaradas | 41 | packages.config; 02 |
| Paquetes npm con manifiesto operativo | 1 | Custom/Stockfish/package.json; no workspace |
| DLL distribuidas bajo bin | 138 | 09; no equivale a bibliotecas de fuente independientes |
| Archivos JS compartidos/candidatos canónicos | 193 | 02; clasificación por rutas y referencias |
| Módulos del modelo (ModuleName distinto) | 21 | 07; no apps |
| Componentes PageTemplate | 27 | XML root Template |
| Componentes Templex catalogados | 25 | Chess.xml TemplexList |
| Servicios cliente de entidad | 25 | Catálogo svc/services; no servicios independientes |
| Endpoints físicos .asmx/.ashx | 7 | 01; no cuenta rutas dinámicas API |
| Documentos Workflow | 201 | 07; incluye espejos/versiones |
| Entidades Chess | 81 | Environments/Chess/Tables |
| Archivos físicos | 7332 | 09 listado completo |
| Carpetas descendientes | 1202 | 00 listado completo; raíz no incluida |
| Carpetas contando raíz | 1203 | Definición explícita |
| Bytes físicos | 2101404788 | Metadatos de archivo |
| GiB físicos | 1.957 | Bytes / 2^30 |
| Archivos rastreados por Git | 1569 | git ls-files; no remoto |
| Archivos elegibles leídos | 1816 | Registro de extracción |
| Líneas físicas de texto | 631203 | Incluye XML/JSON/MD/estilos/código |
| Líneas físicas en extensiones de código | 291677 | JS/CJS/MJS/TS/VB/CS/PY/PS1/SQL; no SLOC |
| Referencias literales únicas | 1060 | 03; incluye enlaces navegables |
| Referencias léxicas de globals | 181 | 03; candidatas |
| Referencias de entidad | 135 | 07/03 |
| Errores de acceso | 0 | Recorrido físico |

## Distribución por clase física

La etiqueta «distribución activa/configuración/documentación» solo distingue el árbol técnico de copias/estado/binarios; **no asegura que cada archivo esté cargado**. Puede contener archivos V8/V18 y exportaciones antiguas.

| Clase | Archivos | Bytes |
| --- | --- | --- |
| Binario/herramienta/generado | 613 | 238025693 |
| Respaldo/diagnóstico histórico | 619 | 40540814 |
| Distribución activa/configuración/documentación | 3222 | 240393966 |
| Datos/logs/estado | 2105 | 1160801298 |
| Metadatos Git | 773 | 421643017 |

## Tecnologías por extensión en conjunto técnico

| Extensión | Archivos | Líneas físicas contadas |
| --- | --- | --- |
| .png | 1021 | 0 |
| .css | 371 | 197543 |
| .xml | 357 | 45410 |
| .json | 310 | 478 |
| .js | 303 | 279884 |
| .jpg | 138 | 0 |
| .less | 110 | 71672 |
| .txt | 98 | 1878 |
| .map | 75 | 0 |
| .aspx | 72 | 11800 |
| .sql | 59 | 9615 |
| .woff | 58 | 0 |
| .html | 37 | 3881 |
| .ttf | 30 | 0 |
| .gif | 27 | 0 |
| .md | 18 | 5490 |
| .ascx | 14 | 170 |
| .vb | 13 | 435 |
| .woff2 | 11 | 0 |
| .skin | 10 | 70 |
| .ps1 | 9 | 616 |
| .cjs | 8 | 574 |
| .svg | 7 | 0 |
| .config | 6 | 347 |
| .ashx | 5 | 89 |
| .datasource | 5 | 0 |
| .otf | 4 | 0 |
| .svcinfo | 4 | 0 |
| .wav | 4 | 0 |
| .master | 3 | 131 |
| (sin extensión) | 3 | 0 |
| .resx | 2 | 285 |
| .wasm | 2 | 0 |
| .docx | 2 | 0 |
| .jpeg | 2 | 0 |
| .svcmap | 2 | 0 |
| .disco | 2 | 8 |
| .wsdl | 2 | 173 |
| .dll | 2 | 0 |
| .asmx | 2 | 2 |
| .rdlc | 2 | 0 |
| .ogg | 2 | 0 |
| .ini | 1 | 0 |
| .cs | 1 | 255 |
| .zip | 1 | 0 |
| .eot | 1 | 0 |
| .asax | 1 | 1 |
| .xslt | 1 | 27 |
| .py | 1 | 298 |
| .webp | 1 | 0 |
| .defaults | 1 | 71 |
| .vars!file | 1 | 0 |

## Frameworks identificados

ASP.NET Web Forms/System.Web, Evolver, Web API 2, OWIN, SignalR 2, Entity Framework 6 y Swagger/Swashbuckle están declarados en Global.asax/Web.config/packages.config. JavaScript global/jQuery y Templex HTML/VB en fuentes; LESS en compilerconfig; Python http.server + python-chess en laboratorio. No se detectó una aplicación Angular/React/Nx/Turbo en los manifiestos inspeccionados. Confianza alta en declaraciones; versiones efectivas de runtime pueden diferir.
