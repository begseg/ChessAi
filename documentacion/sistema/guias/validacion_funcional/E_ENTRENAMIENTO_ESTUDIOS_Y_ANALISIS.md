# E. Entrenamiento, estudios y análisis - guía de desarrollo y QA

**Fuente funcional:** `INVENTARIO_FUNCIONAL_IMPLEMENTACION.md`  
**Corte:** 2026-11-09  
**Estado del grupo:** 100% de implementación local en sus siete capacidades.  
**Ámbito:** React, API ASP.NET Core, SignalR y `chess_local`. Legacy es estrictamente de solo lectura.

## Preparación común de QA

1. Abrir `http://localhost:5080`; preparar una cuenta jugador, una segunda cuenta jugador y una cuenta administrativa/docente para contenido cuando aplique.
2. Tener puzzles, temas, estudios y capítulos activos en `chess_local`; no cargar ni editar datos legacy.
3. Para pruebas de tiempo, usar cronómetro visible y registrar inicio/fin; para colaboración, usar perfiles de navegador distintos.
4. No incluir FEN/PGN privados, tokens de invitación, cookies ni credenciales en evidencias compartidas.

## Casos por funcionalidad

### FO-TRN-01 - Resolver ejercicios/puzzles (100%)

**Implementado:** `/entrenar` ofrece catálogo activo administrable con filtros por tema/modo, tablero FEN, secuencias, pista, intentos durables/idempotentes, límite de intentos, progreso por tema y puntuación transparente de un punto por ejercicio resuelto. API valida en servidor y nunca entrega la solución como parte del catálogo.

**QA:** filtrar por tema/modo, abrir ejercicio y resolver secuencia correcta; validar incremento de progreso/punto. Probar movimiento erróneo, pista y límite de intentos. Recargar durante un intento y repetir el envío: no debe duplicar progreso ni puntuación. Inspeccionar respuesta del catálogo y confirmar que no contiene solución.

**Para cerrar 100%:** no requiere desarrollo local. QA aprueba catálogo, filtros, resolución, límite, idempotencia, progreso y protección de solución. Curaduría masiva/explicaciones/reglas competitivas son expansión de contenido.

### FO-TRN-02 - Rush (100%)

**Implementado:** Rush individual local completo con configuración administrativa, dificultad, selección balanceada de puzzles activos, reloj autoritativo, contador, límite de errores/objetivo, intentos idempotentes, récord durable y recuperación después de recarga o reinicio. Al listar, servidor liquida sesiones vencidas antes de devolverlas.

**QA:** iniciar Rush con configuración conocida, responder correcto/incorrecto y validar contador, errores, objetivo y reloj. Alcanzar límite de errores y objetivo en recorridos separados. Recargar durante sesión y comprobar recuperación. Detener/reiniciar host local con sesión activa y confirmar liquidación/recuperación coherente. Repetir envío de respuesta y validar que no cuenta dos veces; comprobar récord al finalizar.

**Para cerrar 100%:** no requiere desarrollo local. QA aprueba tiempo, reglas, recuperación, idempotencia y récord. Ranking competitivo, temporadas y escalado son capacidades posteriores.

### FO-TRN-03 - Battle Rush (100%)

**Implementado:** reto directo entre dos jugadores con crear/aceptar/cancelar idempotentes, puzzles equilibrados por dificultad, objetivo/errores/tiempo autoritativos, resultado durable, contador, vencimiento recuperable, Hub privado, reconexión y rechazo de terceros.

**QA:** con dos perfiles crear reto, aceptar y comprobar inicio sincronizado. Resolver puzzles en ambos y validar contador/resultado. Cancelar antes de aceptar, repetir acciones y recargar para comprobar idempotencia. Desconectar/reconectar un jugador y validar recuperación. Intentar abrir reto/hub con tercer usuario: debe denegarse. Dejar vencer y comprobar resultado durable.

**Para cerrar 100%:** no requiere desarrollo local. Matchmaking público, ranking, espectadores y carga multi-nodo son extensiones separadas.

### FO-STD-01 - Explorar estudios públicos (100%)

**Implementado:** `/estudios` expone estudios públicos activos mediante consulta paginada, búsqueda por título, descripción y nombre de capítulo, estado vacío, limpieza de filtros y navegación anterior/siguiente. API nunca publica privados, no listados, archivados o borradores, incluso con identificador conocido.

**QA:** crear/identificar estudios públicos activos y comprobar búsqueda por título, descripción y capítulo. Probar paginación, anterior/siguiente y limpiar filtros. Buscar término inexistente y validar estado vacío. Como visitante, intentar abrir identificador de estudio privado/no listado/archivado/borrador: debe denegarse/no exponerse.

**Para cerrar 100%:** no requiere desarrollo local. Etiquetas, recomendaciones y popularidad son mejoras de producto independientes.

### FO-STD-02 - Crear/editar estudio y capítulos (100%)

**Implementado:** propietario crea, edita, archiva/restaura y ajusta visibilidad. Puede agregar, editar/eliminar capítulos con FEN, PGN, orientación y orden validados por servidor. Las variaciones forman árbol: crear, editar, reordenar/eliminar, bloquear ciclos/colisiones y controlar eliminación de padre. Editor visual genera SAN sin sustituir FEN inicial; PGN se pega/importa como texto y se valida con su FEN.

**QA:** crear estudio privado, editar título/visibilidad, crear capítulos con FEN/PGN válido y probar inválidos. Reordenar/eliminar capítulos y comprobar persistencia. Crear árbol de variaciones, intentar ciclo/orden duplicado/eliminar nodo padre y validar restricciones. Usar editor visual y confirmar SAN/FEN inicial correctos. Archivar/restaurar y comprobar impacto en listado público.

**Para cerrar 100%:** no requiere desarrollo local. Colaboración pertenece a FO-STD-03; archivos PGN de terceros, comentarios y versiones son extensiones futuras.

### FO-STD-03 - Compartir estudio con invitados (100%)

**Implementado:** propietario asigna lector/editor, cambia permiso al reinvitar y revoca acceso. Lector sólo consulta; editor puede añadir capítulos en estudio privado activo. Enlaces temporales de sólo lectura duran 1–168 horas, usan token de 256 bits entregado una vez, hash durable, vencimiento y revocación. Hay auditoría HTTP local y pantalla de estado/vencimiento.

**QA:** con propietario, lector y editor: invitar como lector y comprobar consulta sin escritura; cambiar a editor y comprobar creación de capítulo; revocar y comprobar denegación. Generar enlace temporal, abrirlo en sesión anónima, verificar sólo lectura y vencimiento. Revocar enlace y confirmar rechazo. Intentar usar token alterado o expirado; debe fallar de forma segura. Revisar auditoría local sin exponer token.

**Para cerrar 100%:** no requiere desarrollo local. Correo de invitación, colaboración simultánea y revisión de cambios son ampliaciones posteriores.

### FO-STD-04 - Analizar posición (100%)

**Implementado:** `/estudios/analizar` y práctica/revisión permiten FEN validado, tablero sólo lectura, 1–5 líneas, evaluación en centipeones, FEN resultante y explicación material. API autenticada no crea partidas ni modifica Elo; MultiPV está acotado, tiene rate limit por IP, concurrencia máxima y timeout cooperativo. El perfil local determinista no se presenta como motor externo.

**QA:** iniciar sesión, abrir analizador, ingresar FEN válido y solicitar una, tres y cinco líneas; validar tablero, SAN/FEN resultante y explicación. Enviar FEN inválido y comprobar rechazo. Confirmar que no se crea partida ni cambia Elo. Hacer solicitudes rápidas hasta límite y validar respuesta segura; abrir dos análisis concurrentes y comprobar que la interfaz responde sin bloqueo. Acceder sin sesión: debe requerir autenticación.

**Para cerrar 100%:** no requiere desarrollo local. Motor externo más fuerte, análisis persistente, nube y colas distribuidas son mejoras de capacidad independientes.

## Cierre del punto E

QA debe marcar los siete IDs como **Aprobado**, **Fallido** o **Bloqueado** y adjuntar evidencia saneada. El punto E queda cerrado para local al aprobar resolución de puzzles, Rush, Battle Rush, visibilidad pública/privada de estudios, edición/variaciones, invitados/enlaces y análisis protegido, sin duplicidad, filtración de solución, acceso cruzado o mutación indebida de partidas/Elo.
