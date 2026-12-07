# B. Navegación, páginas públicas y descubrimiento - guía de desarrollo y QA

**Fuente funcional:** `INVENTARIO_FUNCIONAL_IMPLEMENTACION.md`  
**Corte:** 2026-11-09  
**Estado del grupo:** 100% de implementación local en sus siete capacidades.  
**Ámbito:** frontoffice React, API ASP.NET Core y `chess_local`. Legacy se mantiene sólo lectura.

## Uso de esta guía

La guía define qué está implementado, cómo debe probarlo QA y el criterio de cierre por capacidad. El 100% corresponde al flujo local disponible y no sustituye aprobación visual de negocio ni paridad certificada con legacy.

## Preparación común de QA

1. Levantar el sistema local y abrir `http://localhost:5080` en navegador de escritorio y móvil/responsive.
2. Disponer de datos locales de academias, ofertas, matrículas, partidas/rating y torneos. Si un catálogo está vacío, documentar el estado vacío esperado; no cargar ni alterar legacy.
3. Ejecutar al menos una vuelta como visitante, una como jugador autenticado y otra como `qa-admin`, `qa-owner` y `qa-teacher` para comprobar menús por rol.
4. Registrar URL inicial/final, viewport, rol, resultado, evidencia saneada y defecto. No incluir tokens o datos personales en evidencias.

## Casos por funcionalidad

### FO-PUB-01 - Landing pública (100%)

**Implementado:** `/` presenta marca, header global, hero, anclas, rutas de descubrimiento y CTA de registro. Ranking y torneos se alimentan de proyecciones públicas reales y distinguen carga, vacío y fallo recuperable sin inventar resultados. Una sesión local adapta el llamado principal sin cambiar la composición aprobada. Hay pruebas React del recorrido, datos, vacío, fallo, foco y estado autenticado.

**QA:** como visitante abrir `/`, comprobar logotipo, hero, CTA, anclas y navegación. Validar que ranking/torneos muestran datos locales o ausencia explícita, nunca valores ficticios. Simular indisponibilidad temporal y usar reintento; debe diferenciarse de vacío. Iniciar sesión, volver a `/` y comprobar CTA adaptado. Recorrer con teclado y validar foco visible.

**Para cerrar 100%:** no requiere desarrollo local adicional. QA aprueba estados de datos, vacío/fallo, sesión y teclado. La aprobación visual por breakpoint es externa.

### FO-PUB-02 - Header global (100%)

**Implementado:** header uniforme con logotipo y Jugar, Entrenar, Aprender y Academias. Cuenta, tablero y menús móvil/cuenta se adaptan por rol. Incluye salto al contenido, foco tras navegación, cierre por Escape/clic exterior y limpieza de menús en cada cambio de ruta. Las pruebas cubren visitante, autenticado, administrador, owner y docente.

**QA:** validar el header como visitante, jugador, docente, owner y administrador; comprobar que no aparecen opciones privilegiadas a quien no corresponda. Abrir menús móvil/cuenta y cerrarlos con Escape, clic exterior y cambio de ruta. Recorrer con Tab/Shift+Tab y activar salto al contenido. Probar escritorio, tableta y móvil.

**Para cerrar 100%:** no requiere desarrollo local adicional. QA aprueba roles, accesibilidad y responsive. La aprobación visual por viewport es externa.

### FO-PUB-03 - Inicio autenticado (100%)

**Implementado:** `/inicio` ofrece bienvenida contextual, accesos generales y por rol, hasta tres matrículas locales con acceso a su aula, progreso durable de hojas de curso y priorización de ingreso cuando un aula está abierta. Distingue carga, vacío y fallo recuperable dentro de una región principal del shell público.

**QA:** como jugador sin matrículas validar estado vacío útil. Como alumno con matrículas, comprobar máximo tres tarjetas y acceso a aula correcta. Abrir una sesión marcada abierta y validar priorización de ingreso. Con docente/owner/admin validar accesos por rol. Provocar fallo temporal y comprobar reintento diferente de vacío.

**Para cerrar 100%:** no requiere desarrollo local adicional. QA aprueba alumno sin/con matrículas, aula abierta, roles y recuperación.

### FO-PUB-04 - Buscar academias (100%)

**Implementado:** `/academias` consulta directorio de academias activas con búsqueda por nombre/descripción, orden determinista y paginación de servidor de 12. Búsqueda y página persisten en URL compartible. Distingue carga, vacío y fallo, identifica matrículas activas y valida medios gestionados antes de mostrarlos.

**QA:** abrir el directorio como visitante y validar hasta 12 resultados por página. Buscar término con resultados y uno sin resultados. Navegar páginas, copiar URL y abrirla en otra pestaña; debe conservar búsqueda/página. Como alumno inscrito validar indicador de matrícula. Validar medios y estado de error/reintento sin mezclarlo con vacío.

**Para cerrar 100%:** no requiere desarrollo local adicional. QA aprueba búsqueda, URL, paginación, matrícula, medios y estados. Ubicación/contraste visual por breakpoint son validaciones externas.

### FO-PUB-05 - Ver academia y sus ofertas (100%)

**Implementado:** `/academias/:academyId` muestra perfil público, cursos, grupos y ediciones vigentes con fechas, horario, sesiones, cupos e inversión. Conserva búsqueda/página origen, distingue 404 de fallo recuperable, actualiza título, valida medios y bloquea inscripción de edición llena.

**QA:** entrar desde directorio, validar perfil, cursos, ofertas y datos contra datos locales autorizados. Seleccionar oferta disponible y comprobar salto a inscripción. Volver al directorio y validar que conserva búsqueda/página. Abrir academia inexistente para 404; simular fallo API para estado recuperable. Con oferta llena confirmar ausencia de acción de inscripción.

**Para cerrar 100%:** no requiere desarrollo local adicional. QA aprueba detalle, oferta, retorno, 404, error y cupo. SEO/filtros/contenido futuro son decisiones de producto.

### FO-PUB-06 - Consultar ranking público (100%)

**Implementado:** `/ranking` muestra ranking estándar público paginado de 25, URL compartible, normalización de páginas fuera de rango y límites de contrato probados. Distingue carga, ausencia de partidas y fallo recuperable; comunica título y tabla accesible.

**QA:** validar columnas y hasta 25 filas. Navegar páginas, copiar URL y abrirla en otra pestaña. Cambiar la URL a página fuera de rango y confirmar normalización. Validar estado sin partidas y fallo temporal/reintento como casos diferentes. Revisar navegación de teclado/tabla accesible.

**Para cerrar 100%:** no requiere desarrollo local adicional para estándar. QA aprueba paginación, URL, fuera de rango, vacío/fallo y accesibilidad. Períodos/variantes son capacidades nuevas sujetas a producto.

### FO-PUB-07 - Página 404/fallback (100%)

**Implementado:** rutas React desconocidas muestran página de no encontrado con header público, título y destinos de recuperación a Inicio, Jugar, Entrenar y Academias; soporta ruta profunda. API bajo `/api/*` devuelve `404 application/problem+json` con código estable y correlación, sin caer al SPA.

**QA:** abrir ruta frontoffice inexistente y profunda como `/prueba/inexistente`; comprobar 404 y cada enlace de recuperación. Solicitar una ruta desconocida bajo `/api/v1/...` con cliente HTTP o herramientas de red; debe devolver 404 JSON `application/problem+json`, código estable y `correlationId`, nunca HTML del SPA. Validar título y foco/teclado.

**Para cerrar 100%:** no requiere desarrollo local adicional. QA aprueba fallback React/API, accesibilidad y viewport. La aprobación visual por breakpoint es externa.

## Cierre del punto B

QA debe registrar cada uno de los siete IDs como **Aprobado**, **Fallido** o **Bloqueado** con evidencia saneada. El punto B queda cerrado cuando todos los recorridos estén aprobados y no existan regresiones de rutas públicas, header, carga/vacío/error, navegación por teclado, roles, URL compartible ni fallback API. La validación visual final por viewport se registra como aprobación externa complementaria, sin modificar el porcentaje local.
