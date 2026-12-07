# I. Catálogos de juego, entrenamiento y aprendizaje - guía de desarrollo y QA

**Fuente funcional:** `INVENTARIO_FUNCIONAL_IMPLEMENTACION.md`  
**Corte:** 2026-11-09  
**Estado del grupo:** 100% de implementación local en sus seis capacidades.  
**Ámbito:** backoffice React, API ASP.NET Core y `chess_local`. Legacy y sus bases son sólo lectura.

## Preparación común de QA

1. Iniciar sesión con una cuenta `Administrator` y otra sin dicho rol para verificar tanto recorridos válidos como denegados.
2. Usar códigos, títulos, FEN, PGN, UCI e imágenes sintéticas autorizadas; no cargar datos de producción ni archivos personales.
3. Crear datos de prueba con relaciones padre→hijo para comprobar orden, estado, archivado y restricciones de dependencia.
4. Para las pruebas de concurrencia, abrir dos sesiones de administrador contra el mismo registro y conservar sólo evidencia saneada de la respuesta y estado final.

## Casos por funcionalidad

### BO-CAT-01 - Configurar categorías de bots (100%)

**Implementado:** `/admin/bots` permite crear, consultar, editar, ordenar, activar/archivar y ver el detalle de categorías. Cada categoría admite descripción e imagen controlada, expone sus bots hijos, impide el archivado con dependencias activas y audita sus escrituras.

**QA:** crear dos categorías con orden distinto, descripción e imagen válida; comprobar orden y visibilidad en el detalle. Editar y alternar estado, verificando que el catálogo de práctica sólo proyecte las activas. Crear un bot activo dependiente e intentar archivar la categoría: debe rechazarse. Desactivar o retirar la dependencia y repetir. Como no administrador, intentar alta/edición/archivado por UI y API: debe denegarse.

**Para cerrar 100%:** no requiere desarrollo local. Dificultad, motor y disponibilidad pertenecen al bot hijo y a la ejecución de partida.

### BO-CAT-02 - Configurar bots (100%)

**Implementado:** cada bot tiene categoría, código, nombre, imagen, dificultad, Elo, esperas mínima/máxima y configuración de motor validada. El catálogo público de práctica sólo recibe categorías y bots activos, ordenados por categoría y dificultad.

**QA:** crear bot bajo categoría activa con valores límite válidos y confirmar detalle, grilla y catálogo de práctica. Probar dificultad fuera de 1–20, Elo fuera de 0–4000, espera fuera de 0–120 y texto de motor con sintaxis no permitida: todo debe rechazarse sin persistencia parcial. Desactivar bot o categoría y confirmar que desaparece del catálogo público. Intentar crear bot sin categoría activa o como rol no administrador: debe denegarse.

**Para cerrar 100%:** no requiere desarrollo local de configuración o catálogo. Motor externo y telemetría de proveedor requieren contrato e infraestructura aprobados.

### BO-CAT-03 - Configurar ejercicios y categorías (100%)

**Implementado:** `/admin/entrenamiento` administra temas y ejercicios tipados padre→hijo, con estado, orden, FEN, PGN, solución UCI validada contra el tablero, dificultad, intentos y archivado protegido.

**QA:** crear tema y ejercicio válido con posición FEN, PGN y solución UCI; revisar que aparezca bajo su padre con el orden elegido. Probar FEN inválido, PGN inválido, movimiento UCI no legal, dificultad/intententos fuera de límites o relación padre inexistente: debe rechazarse. Archivar un tema con ejercicio activo y validar protección de dependencias; luego ajustar el hijo y comprobar el flujo permitido. Confirmar que un no administrador no escribe ni archiva por API.

**Para cerrar 100%:** no requiere desarrollo local del catálogo seguro. Importación masiva y publicación diferida requieren un flujo editorial explícito.

### BO-CAT-04 - Configurar Battle Rush (100%)

**Implementado:** `/admin/battle-rush` ofrece configuración única con control de concurrencia, reglas inmutables por batalla, ejercicios Battle activos/equilibrados, expiración, cancelación administrativa, idempotencia y resultados durables.

**QA:** configurar parámetros válidos y abrir una batalla de prueba; confirmar que las reglas aplicadas se mantienen en esa batalla incluso si luego cambia la configuración. Usar dos sesiones para guardar una misma configuración y comprobar conflicto controlado de concurrencia. Crear/reintentar/cancelar una operación y validar que no duplica batalla ni resultados. Incluir ejercicios inactivos o desequilibrados y comprobar rechazo. Dejar expirar una batalla y confirmar la transición esperada. Un rol no administrador no debe modificar configuración ni cancelar.

**Para cerrar 100%:** no requiere desarrollo local de configuración/operación. Matchmaking global, temporadas y ranking competitivo son productos independientes.

### BO-CAT-05 - Configurar lecciones, estudios y capítulos (100%)

**Implementado:** `/admin/aprendizaje` y `/admin/estudios` permiten lecciones categorizadas con FEN y límites; estudios públicos/privados, capítulos ordenados con FEN/PGN validados, invitados Reader/Editor, revocación/restauración y compartición controlada. El servidor conserva autoría y autorización por recurso.

**QA:** crear categoría y lección válida, editar su orden/estado y probar FEN o límites inválidos. Crear estudio privado con dos capítulos, confirmar orden y validación de FEN/PGN. Invitar cuenta Reader y Editor: Reader sólo consulta; Editor puede realizar las acciones permitidas; tercero queda denegado. Revocar y restaurar invitación, comprobar pérdida/recuperación del acceso. Cambiar visibilidad y enlace compartible, verificando que sólo se muestre lo autorizado. Simular edición concurrente del orden de capítulos y confirmar conflicto o estado consistente.

**Para cerrar 100%:** no requiere desarrollo local de configuración y colaboración segura. Importación PGN masiva y aprobaciones editoriales requieren flujo explícito.

### BO-CAT-06 - Administrar apariencia del tablero (100%)

**Implementado:** `/admin/tableros`, `/admin/colecciones`, `/admin/piezas` y `/admin/bordes` administran la jerarquía tablero → colección → variante → piezas y los bordes. Orden y estado determinan defaults. La carga local valida PNG/JPEG/WebP, MIME, firma y máximo de 5 MB; permite previsualizar, asociar, reemplazar, desasociar y eliminar activos sin borrar un archivo aún referenciado. Todas las escrituras están auditadas y restringidas a `Administrator`.

**QA:** crear tablero, colección, variante, activo de pieza y borde, asignando orden/estado; comprobar jerarquía y default resultante. Cargar imagen válida y previsualizar antes de asociar. Probar archivo de tipo no permitido, firma falsificada o tamaño superior a 5 MB: debe rechazarse. Reemplazar y retirar un activo, validando limpieza sólo cuando no queden referencias. Intentar eliminar un activo usado por otra entidad: debe denegarse. Un no administrador no debe consultar acciones de escritura ni subir archivos. Revisar auditoría de cada cambio.

**Para cerrar 100%:** no requiere desarrollo local del catálogo visual. CDN, antimalware y almacenamiento externo son evoluciones de infraestructura independientes.

## Cierre del punto I

QA registra cada ID como **Aprobado**, **Fallido** o **Bloqueado** con evidencia saneada. El punto I queda cerrado localmente al aprobar permisos administrativos de servidor, relaciones padre→hijo, orden y estado, validación de FEN/PGN/UCI, concurrencia e idempotencia donde corresponde, archivado sin romper dependencias y protección de los archivos gestionados.
