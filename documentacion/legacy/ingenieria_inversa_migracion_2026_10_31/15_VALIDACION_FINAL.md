# 15 · Validación final y límites de reconstrucción

Fecha: 2026-10-31. Raíz analizada: `D:/EVOLVER/chess.desa.evolverapps.com`. Entrega en `D:/EVOLVER/ChessAI/02_INGENIERIA_INVERSA_Y_MIGRACION_2026-10-31`. Se generaron los 15 informes y `REQUERIMIENTOS_MIGRACION.json` solicitados. No se implementó la migración ni se modificó la aplicación, base de datos o Git.

## Resultado y criterio de aceptación

La documentación ofrece arquitectura, contratos encontrados, modelos lógicos, reglas trazables, flujos, dependencias, riesgos y un plan de migración. **No certifica que sea posible reconstruir íntegramente el producto sin consultar más evidencia.** Faltan el esquema y procedimientos realmente instalados, pruebas integradas y el proceso de compilación/publicación del motor propietario. Esos pendientes están en los informes y backlog, no se reemplazaron por comportamientos inventados.

El umbral solicitado del 95% se cumple para **inventario físico y lectura del universo textual elegible**. No existe un denominador verificado de toda la lógica efectiva, reglas, endpoints dinámicos o dependencias transitivas de DLL: su cobertura semántica global es **N/D**, no 95–100%. Leer un archivo, extraer sus símbolos y documentar una regla son comprobaciones diferentes.

## Consistencia con la fase anterior

Se reutilizaron los once informes anteriores. La comparación de rutas, tamaños y fechas de modificación no encontró archivos agregados, retirados ni alterados: **7332 archivos y 1202 carpetas**. HEAD y estado de trabajo coinciden con la fase anterior: `c2d5bae8146a9f50c85939d706c209e7983e35fd`, rama `master`. Los cambios locales preexistentes están incluidos en la evidencia y se conservaron.

La fase anterior no tenía hashes de contenido para todos los fuentes. Por ello, la comparación entre fases es de metadatos; en esta fase se calcularon SHA-256 y se comprobaron de nuevo **1816 textos**, sin cambios. No se atribuye equivalencia criptográfica retroactiva a la fase anterior.

| Documento anterior leído | SHA-256 de esta fase |
| --- | --- |
| [00_INVENTARIO_MONOREPO.md](<../00_INVENTARIO_MONOREPO.md>) | cc367e41dde386d446513dec41d7a20d0a872e3a0ade4b4cb77feec6d4c8791d |
| [01_APLICACIONES_DETECTADAS.md](<../01_APLICACIONES_DETECTADAS.md>) | db41584a604f08f99b91f20767d4feb5f2d3334ffc8da74976a1a72e981c69d7 |
| [02_LIBRERIAS_DETECTADAS.md](<../02_LIBRERIAS_DETECTADAS.md>) | 65058cddb15b9529806376d959ee7166ddaf80090657e12988e90df678dd1c44 |
| [03_MAPA_DEPENDENCIAS.md](<../03_MAPA_DEPENDENCIAS.md>) | d13ebcb144847a2977c3c02a29e0319a855f02ca43ebd492cf9823e6b1eb393d |
| [04_DEPENDENCIAS_CICLICAS.md](<../04_DEPENDENCIAS_CICLICAS.md>) | f67bf95e636edfe79a9cbfd607e8b5a960bff48198d12e8101810d1d301b2ddf |
| [05_MAPA_DESPLIEGUE.md](<../05_MAPA_DESPLIEGUE.md>) | e807b786c5d007c9a25585077c5ad5c17d6171b9f1e4f02ff8aa09b24f15a527 |
| [06_INVENTARIO_ENVIRONMENTS.md](<../06_INVENTARIO_ENVIRONMENTS.md>) | fa4d26dfa08dd1b59b53e4a4ea56919376d17664cbaef4598a92e17195301244 |
| [07_INVENTARIO_XMLMODELPROVIDER.md](<../07_INVENTARIO_XMLMODELPROVIDER.md>) | 4bfa7cac44fb8cf5da0b77b8c5accd47632d375e73e9e24df9956c2b9ce280a2 |
| [08_METRICAS_REPOSITORIO.md](<../08_METRICAS_REPOSITORIO.md>) | ef24802b2f78c84a391caf17b96a216b1d7d6679f2f85f284015480ac2015816 |
| [09_COBERTURA_INVENTARIO.md](<../09_COBERTURA_INVENTARIO.md>) | 9a4998cb97805a020dcc56a9ec43790cb97be0c79f5914cb7ed447616b4bd898 |
| [10_INCERTIDUMBRES_DETECTADAS.md](<../10_INCERTIDUMBRES_DETECTADAS.md>) | 1e5093b990ec553444ff4dee89b57c1a6da7dc76c90466721c1f1df07da4e013 |

## Cobertura y score solicitado

| Dimensión | Numerador / denominador | Resultado | Alcance exacto |
| --- | ---: | ---: | --- |
| Archivos físicos inventariados/clasificados | 7332 / 7332 | 100% | Se reutiliza el catálogo completo de fase 1; no lectura semántica de binarios/datos |
| Carpetas documentadas | 1202 / 1202 | 100% | Inventario previo completo más mapa funcional en 02 |
| Textos elegibles leídos y estructuralmente examinados | 1816 / 1816 | 100% | Equivalen al 24.77% de todos los archivos físicos; resto clasificado por tipo/alcance |
| Dependencias con referencia textual revalidada | 1241 / 1241 | 100% | 1060 literales +181 globals léxicos, incluidos externos; no ejecución |
| Referencias resueltas frente a candidatas extraídas | 1241 / 1274 | 97.41% | 33 candidatas no resueltas documentadas; no son necesariamente fallos |
| APIs efectivas validadas en ejecución | 0 / universo desconocido | N/D | 28 entradas de contrato catalogadas, no porcentaje de endpoints reales |
| XML y formatos relacionados bien formados | 370 / 370 | 100% | XmlReader, DTD prohibido y resolver null; no XSD ni negocio |
| Modelos lógicos con diccionario | 97 / 97 | 100% | 81 Chess +9 Generic +7 __MODEL__; 699 campos, 44 restricciones declaradas |
| Workflows catalogados | 201 / 201 documentos | 100% | 141 IDs distintos; no asumir que las copias estén activas |
| Flujos técnicos con fuentes existentes | 11 / 11 | 100% | Diagramas de 10; 9 flujos funcionales adicionales en 03; ninguno ejecutado aquí |
| Reglas catalogadas con fuente/línea existente | 73 / 73 | 100% | Evidencia estática, no cobertura de todas las reglas ni tests aprobados |

Se mantuvo el matiz de dependencias: un ejemplo comentado ECharts produce una arista léxica pero no demuestra ejecución; las referencias dinámicas y DLL transitivas no tienen cierre verificado. Véanse [09_DEPENDENCIAS.md](09_DEPENDENCIAS.md) y [11_CODIGO_MUERTO.md](11_CODIGO_MUERTO.md).

Detalle documental de APIs: **21/28 fichas con evidencia del productor**, **18/28 con consumidor** y **11/28 con enlaces de ambos lados (39.29%)**. Estos enlaces incluyen evidencia parcial o proxy generado donde así se indica; no prueban contrato completo ni uso actual. Además se registraron 38 operaciones con RouteAttribute y 5 clientes SOAP configurados. No se suman estos universos como endpoints únicos ni se considera que proveedores externos estén validados.

### Denominador de lectura y exclusiones explícitas

La elegibilidad textual conserva el criterio de la fase anterior: fuentes/configuración/documentación de la distribución activa en los formatos allí catalogados. Se enumeraron también recursos, binarios, respaldos, datos y Git; no se afirma haber leído íntegramente esos contenidos. En los 1406 recursos activos fuera de lectura predominan imágenes, fuentes tipográficas y source maps. Algunos formatos auxiliares, como .datasource y SVG, quedaron clasificados pero sin análisis de contenido. Los métodos DLL seleccionados sí tuvieron inspección adicional; no se extiende a todos los binarios.

| Clasificación heredada | Archivos | Lectura textual completa | Clasificados sin lectura textual completa |
| --- | ---: | ---: | ---: |
| Binario/herramienta/generado | 613 | 0 | 613 |
| Respaldo/diagnóstico histórico | 619 | 0 | 619 |
| Distribución activa/configuración/documentación | 3222 | 1816 | 1406 |
| Datos/logs/estado | 2105 | 0 | 2105 |
| Metadatos Git | 773 | 0 | 773 |

Por tanto, **1816/7332 (24.77%)** es la fracción física con lectura textual, no se oculta detrás del 100% del corpus elegible. Los datos privados, grabaciones, logs y metadatos Git no aportan por sí solos código de negocio y no se copiaron a los entregables. Los respaldos siguen inventariados, sin tratarlos como versión activa.

### Confianza global: Media — 70/100 de preparación documental

Este score es una rúbrica explícita de **diez puertas de preparación**, con 10 puntos por puerta satisfecha y 0 si sigue pendiente. **No es una probabilidad de exactitud ni un porcentaje de funcionalidad reconstruida.** Se usa para cumplir el score solicitado sin confundir inventario con validación funcional.

| Puerta | Puntos | Evidencia o pendiente |
| --- | ---: | --- |
| Inventario anterior comprobado y reutilizado | 10 | Comparación de metadatos, HEAD y status |
| Fuentes elegibles leídas, identificadas y preservadas | 10 | Manifiesto SHA-256 en JSON |
| Aplicaciones, librerías y dependencias documentadas con límites | 10 | 01, 02, 09, 11 |
| Configuraciones y consumidores descritos con valores sensibles omitidos | 10 | 04 |
| Modelos y workflows con campos/contratos/evidencia | 10 | 05, 07 y JSON |
| Contratos API catalogados, productores/consumidores y brechas explícitas | 10 | 06; no implica todos los endpoints resueltos |
| Reglas, flujos y plan trazables | 10 | 03, 08, 10, 12, 13, 14 |
| Esquema físico, SP instalados y datos conciliados | 0 | Exportación de metadata/DDL y contratos pendientes |
| Aceptación integrada, seguridad/concurrencia y recuperación ejecutadas | 0 | No se ejecutaron en esta fase |
| Build, despliegue reproducible y rollback ensayados | 0 | No hay solución/proceso completo del motor en este árbol |

## Validaciones de artefactos y fuentes

- JSON parseable; 97 modelos identificados por ruta, 201 documentos workflow, 73 reglas con IDs únicos y 11 flujos técnicos con IDs únicos.
- Backlog: 48 elementos, dependencias internas resueltas y sin ciclos; rangos de esfuerzo son estimaciones, no compromisos.
- Modelos, workflows, fuentes de reglas y fuentes de flujos existen; líneas de referencia dentro del archivo. Esto comprueba trazabilidad material, no la corrección semántica de cada conclusión.
- Markdown: enlaces locales, secciones de supuestos y cierres de bloques comprobados mediante el validador de esta fase. Los resultados de la última pasada aparecen al final de este informe.
- Se inspeccionaron métodos seleccionados de DLL con ILSpy. Sus coordenadas de texto descompilado son auxiliares; la fuente primaria es la DLL original, su SHA-256 y clase/método. No son fuentes originales ni prueba de ejecución.
- Las pruebas/probes existentes se inventariaron; **0 pruebas funcionales ejecutadas**. No se inició el sitio ni se llamó a APIs, SQL o proveedores para producir datos.

## Estado por área

| Área | Comprobación documental | Pendiente operativo |
| --- | --- | --- |
| Aplicación Evolver/ChessFace | Entradas, rutas, APIs, configuración y dependencias cruzadas | Compilación reproducible, configuración IIS heredada y publicación efectiva |
| Laboratorio Python | app.py, argumentos, requirements, rutas HTTP y proceso UCI | Instalación/arranque, ejecución y paridad de resultados |
| Librerías | Catálogos JS/DLL/NuGet/npm, exportaciones o familia de contrato y consumidores | Reflexión, carga efectiva y transitivas completas |
| Environments | Claves, valores técnicos seguros, consumidores encontrados y no localizados | Valores remotos y overrides fuera del disco |
| XMLModelProvider | Cargadores/serializadores inspeccionados, diccionarios, validaciones declaradas | Esquema real, ejecución de expresiones y equivalencia de permisos |
| API/integraciones | Endpoints, productor/consumidor observado o brecha, request/response/auth | Disponibilidad, configuración efectiva, pruebas de autorización y contrato |
| Flujos/reglas | Fuente, clase/método cuando aplica, línea, condición y confianza | Tests con roles independientes, sesiones simultáneas y fallos controlados |

## SUPOSICIONES DETECTADAS

| Supuesto / motivo | Evidencia | Impacto |
| --- | --- | --- |
| El estado local sirve de base; no se equipara con desarrollo/producción | 04 y snapshot Git | Comparar artefactos y configuración al preparar despliegue |
| Los XML representan el modelo lógico, no todo el DDL instalado | 05/07, sin consulta DB | No generar EF Core definitivo ni eliminar SP a partir de nombres |
| Una rama de código no demuestra resultado integrado | 03/06/08, sin pruebas runtime | Mantener casos de aceptación en backlog |
| Propuestas y esfuerzos no son implementación existente | 12/13/14 | Confirmar ADRs, dependencias, licencias y estimaciones |
| Un candidato sin referencias no es código muerto probado | 09/11 | No borrar sin comprobar rutas dinámicas y uso real |
| Las referencias IL temporales son coordenadas auxiliares | DLL y hashes en 04/05/06/07/JSON | Los contratos descritos deben validarse con Evolver cuando cambien binarios |

## Uso de la entrega

Empezar por [01_ARQUITECTURA_ACTUAL.md](01_ARQUITECTURA_ACTUAL.md), continuar con [12_PLAN_MIGRACION.md](12_PLAN_MIGRACION.md) y usar [REQUERIMIENTOS_MIGRACION.json](REQUERIMIENTOS_MIGRACION.json) como catálogo estructurado. Resolver primero las puertas de DB, contrato de autenticación/sesión y build; conservar los comportamientos actuales documentados y decidir explícitamente qué defectos corregir.

## Resultado de la última pasada automática

- **16/16 entregables presentes:** 15 Markdown y un JSON parseable.
- **10860 enlaces locales comprobados**, 1049 destinos distintos; **0 enlaces rotos**, 0 líneas fuera del archivo, 0 marcadores de referencia pendientes y bloques de código cerrados. Se comprobó estructura de bloques Mermaid, no su renderizado gráfico.
- Consolidación coherente: 97 modelos/699 campos, 201 documentos workflow, 73 reglas, 48 tareas, 28 fichas API y 38 operaciones REST declaradas.
- **0 coincidencias** con los 11 valores sensibles conocidos comparados; revisión adicional específica del árbol XML documentada en JSON. Esto es una comprobación acotada, no una certificación universal de ausencia de secretos.
- **1816 hashes de fuentes sin cambios**, inventario físico sin altas/bajas/cambios de tamaño/fecha y HEAD/status Git preservados.
- **0 pruebas funcionales ejecutadas**; validación de base y comportamiento remoto pendientes como se detalló.
