# Fase 07 — Matriz de auditoría visual, UX y accesibilidad

**Estado de fase:** `in-progress-public-cut-1`  
**Regla de evidencia:** sólo `verified` cuando existe observación reproducible en este corte. `pending` no significa ausencia ni incumplimiento; requiere la condición indicada. Legacy y sus bases se mantuvieron exclusivamente en lectura.

El inventario cuantificado de rutas y su clasificación está en `evidence/fase7/INVENTARIO_RUTAS_FASE_07_20261105.md`: 14 rutas públicas modernas, 5 con rol, 17 administrativas bajo guardia padre y 2 redirecciones/fallback; legacy conserva 32 hojas accionables estáticas sin permiso efectivo observado.

La ausencia de captura mobile legacy no se interpreta como ausencia de responsive: `evidence/fase7/RESPONSIVE_ESTATICO_LEGACY_FASE_07_20261105.md` confirma reglas CSS declaradas para seis superficies, clasificadas sólo como evidencia estática y no como render/paridad.

El inventario semántico de 12 rutas públicas modernas está en `evidence/fase7/SEMANTICA_PUBLICA_NUEVO_FASE_07_20261105.md`; documenta h1, landmarks, salto, labels y alt sin introducir datos.

## Inventario de superficies

| Grupo | Legacy candidato | Nuevo candidato | Estado F7 | Condición restante |
| --- | --- | --- | --- | --- |
| Landing pública | `/wpage/ChessLandingPlay/0` | `/` | ambos observados a 1440/768/320, sólo estado inicial | Recorrido de teclado seguro, detalle visual aprobado y comparación por estados. |
| Inicio/hub | `/wpage/ChessInicio/0` | `/inicio` | `observed-anonymous-difference`; nuevo también 768/320 | Legacy redirige a login sin sesión; falta fixture/rol para el inicio legacy autenticado. |
| Identidad pública | `/wpage/ChessLogin/0`, `/wpage/ChessRegister/0` | `/login`, `/registro` | ambos observados en escritorio, 768 y 320; sólo estado inicial | Decisión Producto/Legal/Seguridad sobre usuario, consentimiento y proveedor; recorridos seguros de teclado. |
| Juego/torneos públicos | `ChessJugar/0` | `/jugar`, `/ranking` | juego legacy/nuevo observado a 768 y 320; escritorio también | Fixture legacy de torneo/ranking y recorridos seguros de teclado para comparar. |
| Entrenamiento/estudios | ChessLandingTrain/ListStudy | `/entrenar`, `/estudios` | entrenamiento legacy/nuevo observado a 768/320; ListStudy saneado por error | Estudios legacy móvil/tablet no utilizable y aprendizaje/Battle sin activar ejercicio, partida o estudio. |
| Academia pública | ChessAcademia/MisAcademias | `/academias` | academia/MisAcademias legacy y nuevo a 768/320; sólo visitante | Navegación personal sólo con fixture; no iniciar matrícula, aula o pago. |
| Recuperación / reset / 404 | recuperación legacy pendiente de ruta autorizada | `/recuperar-cuenta`, `/restablecer-contrasena`, `*` | `observed-modern-public-desktop-and-320` | Fixture de token/correo y ruta legacy equivalente; no enviar formularios en este corte. |
| Perfil y flujos autenticados | ChessProfile y derivados | `/perfil` y derivados | `blocked-auth-fixture` | Rol, fixture anonimizado, autorización de QA y evidencia legacy por dueño/lector/denegado. |
| Administración | Menú XML: 32 hojas accionables, 14 rutas modernas candidatas | `/admin/*` | `blocked-auth-role` | Captura legacy por rol, cuenta/fixture segura y aprobación QA/Seguridad; no abrir ni ejecutar operaciones bajo una sesión no autorizada. |

El inventario administrativo procede de `evidence/INVENTARIO_NAVEGACION_LEGACY_FASE_01_20261104.json` y es estático: no acredita visibilidad efectiva por rol ni paridad de menú.

## Cobertura por breakpoint

| Superficie | 1440 | 768 | 320 | Estado |
| --- | --- | --- | --- | --- |
| Landing legacy | observado | observado sin desborde; controles de cabecera sin activar | observado sin desborde; cabecera compacta y menú etiquetado | faltan teclado, foco y comparación por estados |
| Landing nueva | observado | observado sin desborde; menú 12×33 px | observado | sin conclusión de paridad responsive |
| Juego nuevo | observado a 1280 | observado sin desborde; menú 12×33 px | observado sin desborde; acciones de acceso y práctica visibles | sin comparación responsive legacy |
| Juego legacy | observado a 1280 | observado sin desborde (`scrollWidth=768`); sin `h1`/`main` semánticos observables | observado sin desborde (`scrollWidth=320`); `main`, sin `h1` | faltan teclado y destinos de acción |
| Práctica nueva | pendiente inicial de seguridad | observado sin desborde (`scrollWidth=753`); `h1`/`main`/salto/tablero presentes | observado sin desborde (`scrollWidth=320`); `h1`/`main`/salto/tablero presentes | no seleccionar casilla ni solicitar análisis sin guion; no existe par legacy directo demostrado |
| Login legacy | observado a 1280 | observado sin desborde (`scrollWidth=768`) | observado sin desborde (`scrollWidth=320`) | faltan teclado y estados; comparación funcional incompleta |
| Login nuevo | observado a 1280 | observado sin desborde; menú 12×33 px | observado | incidencia `F7-VIS-003` confirmada a 320 |
| Registro legacy | observado a 1280 | observado sin desborde (`scrollWidth=768`); consentimiento visible | observado sin desborde (`scrollWidth=320`); consentimiento visible | faltan teclado y estados; comparación funcional incompleta |
| Registro nuevo | observado a 1280 | observado sin desborde; menú 12×33 px | observado | incidencia `F7-VIS-004` confirmada a 320 |
| Ranking nuevo | observado a 1280 | observado sin desborde; tabla 703 px en contenedor 703 px | observado: tabla en contenedor `overflow-x:auto` | sin fixture legacy para paridad de datos o paginación |
| Entrenamiento nuevo | observado a 1280 | observado sin desborde; menú 12×33 px | observado sin desborde | sin comparación responsive legacy |
| Entrenamiento legacy | observado a 1280 | observado sin desborde (`scrollWidth=758`); sin `h1` semántico observable | observado sin desborde (`scrollWidth=310`); sin `h1` semántico observable | faltan teclado y destinos de acción |
| Academias nueva | observado a 1280 | observado sin desborde; menú 12×33 px | observado sin desborde; menú abierto/cerrado | sin comparación responsive legacy |
| Academia legacy | observado a 1280 | observado sin desborde (`scrollWidth=768`); `main`/encabezado inicial presentes | observado sin desborde (`scrollWidth=320`); `h1`/`main` iniciales presentes | faltan teclado, oferta, matrícula y aula con fixture |
| MisAcademias legacy | observado a 1280 | observado sin desborde (`scrollWidth=768`); `h1`/`main` y búsqueda inicial presentes | observado sin desborde (`scrollWidth=320`); `h1`/`main` y búsqueda inicial presentes | faltan teclado, carrusel y gestión por rol |
| Inicio/hub nuevo | observado a 1280 | observado sin desborde; menú 12×33 px | observado sin desborde; menú 23×35 px | tarjeta `Estudiar` enlaza a `/entrenar`, no a `/estudios` |
| Estudios nuevo | observado a 1280 | observado sin desborde; menú 12×33 px | observado sin desborde; estado vacío y CTA a login | sin comparación responsive legacy ni fixture de estudio público |
| Recuperación nueva | observado a 1280 | observado sin desborde; menú 12×33 px | observado: `scrollWidth=334`, `innerWidth=320` | desborde confirmado; sin comparación responsive legacy |
| Restablecimiento nuevo sin token | observado a 1280 | observado sin desborde; menú 12×33 px | observado: `scrollWidth=334`, `innerWidth=320` | desborde confirmado; no se introdujo token/contraseña |
| 404 nuevo | observado a 1280 | observado sin desborde (`scrollWidth=768`) | observado sin desborde (`scrollWidth=320`) | persiste revisión de landmarks y sin comparación legacy |

## Hallazgos priorizados

| ID | Severidad | Ruta / condición | Evidencia verificable | Impacto | Recomendación / dependencia |
| --- | --- | --- | --- | --- | --- |
| `F7-VIS-001` | alta | `/` a 1440 | Legacy tiene cuatro destinos de navegación y registro verde; nuevo tiene seis destinos distintos y registro dorado, además de bloques visuales adicionales. | El frontoffice aprobado deja de tener fidelidad visual/navegacional demostrable. | Revisión UX/Producto contra referencia aprobada; decidir cada destino y tokens visuales antes de corregir. |
| `F7-VIS-002` | alta | `/` a 768 | El nuevo oculta los destinos de navegación principal y reordena héroe/estadísticas. La landing legacy inicial ya fue observada a 768 sin desborde y con controles de cabecera detectables, pero no se abrió el menú ni se comparó teclado/foco. | La navegación tablet sigue sin equivalencia demostrable aunque ya existe referencia runtime inicial. | Ejecutar teclado `Tab`/foco seguro en ambas superficies y revisión UX de destinos/orden visual. |
| `F7-VIS-003` | alta | `/login` a 320 | Medición: `innerWidth=320`, `scrollWidth=334`, `clientWidth=305`; barra horizontal visible. | Desplazamiento lateral en una entrada crítica de identidad. | Corregir layout por debajo de 320/scrollbar y añadir prueba visual automatizada. No requiere decisión de negocio. |
| `F7-VIS-004` | alta | `/registro` a 320 | Medición: `innerWidth=320`, `scrollWidth=334`, `clientWidth=305`; barra horizontal visible. | Desplazamiento lateral y logotipo/cabecera cortados en alta de cuenta. | Corregir layout y añadir prueba visual automatizada. No requiere decisión de negocio. |
| `F7-UX-005` | alta | `/registro` escritorio | Legacy muestra nombre de usuario, aceptación de términos y Google; nuevo muestra tres campos y `checkbox=0`. | Brecha observable de contrato de registro, consentimiento y proveedor; no puede clasificarse como diferencia intencional sin responsable. | Decisión formal Producto/Legal/Seguridad e inventario de contrato de identidad. Luego fixture QA de casos válidos/negativos. |
| `F7-UX-006` | media | `/login` escritorio | Legacy expone Google, `Volver` y recuperación; el nuevo observado no expone esos controles. | Brecha de UX y posible capacidad de recuperación/proveedor. | Producto/Seguridad deben confirmar alcance; QA debe comparar tratamiento de error y recuperación con fixture seguro. |
| `F7-A11Y-007` | pendiente | portada nueva a 320 y resto de rutas | Primer `Tab` llegó al enlace `Saltar al contenido principal` y tuvo indicador visual. Nuevo también expone labels y nombres de navegación; no se hicieron recorridos completos, contraste, zoom o lector de pantalla. | Un primer foco correcto no acredita accesibilidad completa. | Ejecutar matriz WCAG con QA/UX: Tab/Shift+Tab, foco visible, contraste, semántica, zoom y estados de error/carga. |
| `F7-VIS-008` | alta | `/jugar` escritorio | Legacy presenta dos rutas de juego estáticas; nuevo presenta cuatro acciones/superficies y estado de carga de torneos. | La presentación y mapa de decisiones no conservan una equivalencia visual demostrable. | Producto/UX deben definir la referencia aprobada y QA comparar estados anónimo/autenticado con fixture. |
| `F7-ERR-009` | alta | Legacy `/wpage/ChessListStudy/0` público | Renderizó diagnóstico técnico interno; el detalle no se retuvo. Nuevo `/estudios` mostró estado vacío público. | Riesgo de divulgación de información en legacy que no debe heredarse; la pantalla legacy no es baseline de UX. | Seguridad debe registrar/validar la no reproducción en nuevo; QA debe probar un error moderno saneado con entorno permitido. |
| `F7-VIS-010` | alta | `/academias` y `/entrenar` escritorio | Academia legacy es una vista de detalle/programa; nueva es catálogo vacío. Train legacy promociona instructor/academia; nuevo ofrece Puzzles/Rush/Battle Rush. | Dos pares de ruta son semántica y visualmente diferentes; no se puede asumir correspondencia desde el nombre. | Producto debe aprobar el mapa legacy→nuevo; QA debe obtener fixture y capturas para catálogo, oferta, inscripción, estudio y entrenamiento. |
| `F7-DATA-011` | media | `/ranking` público | La tabla moderna se resolvió con filas locales de prueba; la auditoría sólo retuvo la estructura de cinco columnas, no sus valores. | La semántica de la grilla está presente, pero no existe comparación aprobada de datos, orden, Elo o paginación. | DBA/Producto deben entregar fixture anonimizado y regla de ranking; QA compara en entorno controlado. |
| `F7-UX-012` | alta | `ChessMisAcademias/0` → `/academias` anónimo | Legacy expone carrusel vacío y búsqueda; nuevo presenta catálogo vacío e inicio de sesión para cursos. | Descubrimiento y gestión personal no tienen equivalencia visual/operativa demostrada. | Producto/QA deben aprobar la frontera catálogo/gestión; fixture por estudiante, instructor y visitante antes de prueba controlada. |
| `F7-A11Y-013` | alta | Cabecera nueva responsive | El botón accesible `Abrir menú` mide 12×33 px a 768 y 23×35 px a 320; abre/cierra y expone seis destinos sin abrirlos. | Objetivo táctil reducido y descubribilidad visual limitada, aunque la semántica expandido/colapsado fue observada. | Corregir posteriormente a un objetivo visible y táctil adecuado; QA valida teclado, foco, Escape y tap target en 320/768. |
| `F7-UX-014` | media | `/ranking` a 320 | Tabla de 700 px dentro de contenedor horizontal `overflow-x:auto` de 290 px; el documento no desborda. | El patrón preserva columnas, pero requiere desplazamiento horizontal y no se validó ayuda/teclado del contenedor. | UX/QA deben decidir indicación de scroll y validar teclado, lector de pantalla y orden de columnas. |
| `F7-ERR-015` | baja | Ruta moderna inexistente controlada | Estado 404 renderiza mensaje de usuario y retorno, sin diagnóstico interno observado. | Patrón seguro visible; todavía no hay comparación legacy ni prueba de foco/teclado. | QA debe añadir caso 404 por breakpoint y Seguridad validar respuesta/telemetría fuera de esta auditoría visual. |
| `F7-UX-016` | alta | `/wpage/ChessInicio/0` → `/inicio` anónimo | Legacy redirigió a login; nuevo renderiza hub público con rutas a juego, puzzles, estudios, academias y torneos. | Frontera de acceso y jerarquía inicial diferentes; no hay paridad anónima demostrable. | Producto/Seguridad deben decidir descubrimiento público frente a sesión; QA necesita fixture del inicio legacy autenticado. |
| `F7-A11Y-017` | alta | Menú móvil de `/academias` a 320 | Tras abrirlo, `Escape` dejó el botón `expanded` y los seis enlaces visibles en el árbol; sólo el segundo click cerró el menú. Un `Tab` sí llevó al primer enlace `Inicio`. | Usuarios de teclado no disponen de un mecanismo esperado de descarte del menú, aunque la entrada inicial al listado es correcta. | Implementar después cierre por Escape y retorno de foco; QA valida Tab/Shift+Tab, Escape, foco de apertura/cierre y lector de pantalla. |
| `F7-A11Y-018` | media | Landing `/` y 404 moderno | Landing expone dos `<main>`; 404 controlado expone `h1` pero no `<main>` ni salto a contenido. Las otras diez rutas observadas tienen un `main` y un salto. | Landmarks inconsistentes para navegación asistida y salto ausente en estado de error. | Normalizar a un único `<main>` por documento y aplicar layout/salto al 404; QA verifica lector de pantalla y navegación por landmarks. |
| `F7-A11Y-021` | media | Landing e identidad legacy vs. nueva a 320 | Cinco `Tab` en ambas landings alternaron enlaces/botones, pero sólo el nuevo comenzó con salto a contenido. Primer foco legacy: contorno automático de 1 px; nuevo: contorno sólido de 3 px y contraste computable 11.85:1 sobre su fondo inmediato. En login/registro legacy el primer foco llegó a un campo y tampoco se detectó salto. | La secuencia e indicador inicial de teclado no son equivalentes; adoptar la carencia legacy degradaría la accesibilidad del nuevo. | Mantener el salto y foco explícito del nuevo; QA valida orden completo, contraste/visibilidad, foco y lector de pantalla, sin exigir regresión hacia legacy. |
| `F7-A11Y-022` | media | `/jugar/practica` a 320/768 | Casilla: 36×52 px a 320 y 83×102 px a 768. Control de análisis: 88×30 px en ambos. | Objetivo de casilla móvil y control auxiliar por debajo de la recomendación ergonómica de 44 px en un eje; no hay incumplimiento WCAG declarado. | UX/QA accesibilidad definen objetivo para tablero y controles; validar tap, teclado, zoom y lector de pantalla antes de decidir corrección. |
| `F7-A11Y-023` | media | Semántica de `/jugar/practica` | El componente declara `grid` y `gridcell`, sin declaración `row`; el árbol público expone tabla/celdas. | La jerarquía efectiva para lector de pantalla y navegación por grilla necesita verificación; no se declara incumplimiento por la sola lectura estática. | QA accesibilidad prueba lector de pantalla, Tab/flechas, anuncio de celda y orden; Arquitectura/Frontend corrigen sólo si el comportamiento observado lo requiere. |
| `F7-VIS-019` | alta | `/recuperar-cuenta` y `/restablecer-contrasena` a 320 | Ambas rutas midieron `innerWidth=320`, `clientWidth=305`, `scrollWidth=334`; se observó barra horizontal. | Desplazamiento lateral en solicitudes y actualización de credenciales, superficies críticas de identidad. | Corregir layout a 320 y añadir prueba visual automatizada para recuperación/restablecimiento; no requiere decisión de negocio. |
| `F7-UX-020` | alta | Tarjeta `Estudiar` de `/inicio` a 320 y 768 | DOM visible: la tarjeta describe “Crea estudios y capítulos”, pero su `href` es `/entrenar`; la navegación global sí expone `Estudiar` hacia `/estudios`. No se activó enlace. | El hub público puede llevar al visitante a entrenamiento en lugar de estudios, contradiciendo su rótulo y la navegación global. | Corregir destino y añadir prueba de enlace para `/inicio`; Producto/UX deben confirmar el copy/destino final antes de calificarlo como diferencia aceptada. |

## Casos bloqueados y requisito exacto

| Caso | Bloqueo | Insumo mínimo para desbloquear |
| --- | --- | --- |
| Visual por rol de perfil, academia, aula, juego y torneos | No hay fixture aprobado ni autorización de acceso autenticado. | Cuenta temporal por rol, dataset anonimizado, ruta/estado esperado, vigencia, dueño QA y permiso explícito de ejecución. |
| Backoffice completo | Menú runtime legacy, permisos y datos no se pueden inferir del XML estático. | Captura legacy por rol, mapa de permisos, fixture de sólo consulta y aprobación Seguridad/QA. |
| Errores, éxito, modales y acciones mutables | Requieren enviar formularios o alterar estado. | Guion negativo/no persistente o entorno/fixture desechable, dueño del dato, resultado esperado y aprobación QA. |
| Paridad tablet legacy restante | Landing/login/registro ya tienen estado inicial a 768, pero juego, academia, entrenamiento, estudios y demás superficies legacy no. | Sesión de navegador aislada a 768 por ruta, sin autenticación/escritura, o capturas autorizadas equivalentes. |

## Siguiente corte seguro

1. Obtener estado inicial runtime legacy a 768 para juego, academia, entrenamiento y estudios mediante sesión aislada; landing/login/registro ya fueron observados, pero no sustituyen los demás cortes.
2. Ejecutar, cuando QA/Seguridad entreguen roles y fixtures, los guiones ya preparados de teclado completo, formularios negativos, grillas y menú de administración.
3. Mantener sin ejecutar rutas por entidad, práctica, token, pago, aula, torneo o administración hasta recibir el requisito detallado en la cobertura ruta por ruta.

No hay porcentaje, equivalencia, diferencia aceptada ni cierre de Fase 07 en este corte.
