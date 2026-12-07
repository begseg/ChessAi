# Inventario verificable de cobertura y evolución visual — ChessAI

Fecha de reevaluación: **2026-12-07**  
Alcance: las rutas FrontOffice de `apps/chess-web/src/app/router.tsx`, sus accesos previos y sus modales. BackOffice queda fuera.

## Regla de aceptación vigente

Legacy es una **fuente funcional e histórica**, no un objetivo visual obligatorio. ChessAI puede conservar una pantalla equivalente o reemplazarla por una evolución intencional. Una diferencia aprobada no es una brecha ni debe calificarse con 0%.

El porcentaje de este inventario mide cobertura verificable de ChessAI: superficie presente, estados relevantes, responsive, ausencia de desbordes, accesibilidad y regresión. La relación con legacy se registra por separado como `Equivalente`, `Evolucionada` o `Por clasificar`; no participa en el porcentaje técnico.

## Línea base real

| Métrica | Resultado |
|---|---:|
| Rutas/superficies FrontOffice inventariadas | 45 |
| Superficies/modales previos | 15 |
| Superficies ChessAI con contrato responsive reproducible | 60/60 |
| Combinaciones de ruta ChessAI con captura y geometría | 135/135 |
| Cobertura técnica visual de ChessAI | **100%** |
| Clasificación Legacy–ChessAI | Pendiente por pantalla; no porcentual |
| Objetivo de igualdad global con legacy | **No aplica** |

Las decisiones visuales aprobadas en ChessAI prevalecen sobre la copia literal. Legacy se utiliza para comprobar que no se pierda una función, estado o restricción relevante.

### Puerta técnica CONS-09

La puerta `e2e/cons09-frontoffice-visual.spec.ts` corrige la línea base histórica de 35 a **45 rutas/superficies** y exige que los 60 identificadores `FSH/FID/FGM/FLR/FTR/FSO/FAC/FMD` permanezcan inventariados. Recorre las 45 superficies de ruta a 1440×900, 768×1024 y 390×844, adjunta **135 capturas PNG** y **135 mediciones JSON**, y falla ante ausencia de `main` o desbordamiento horizontal. Los 15 grupos de modales están respaldados por una regresión focalizada de 19 archivos y **192 pruebas**.

Esta cobertura técnica de ChessAI está al **100%**. La indisponibilidad de legacy el 7 de diciembre impidió clasificar algunas decisiones como equivalentes o evolucionadas, pero no reduce la cobertura ni reabre tareas ya desarrolladas. No se inicia el aplicativo legacy desde esta puerta porque podría escribir sesión, logs o datos y violar su condición de sólo lectura.

## Evidencia directa de esta reevaluación

| Ruta | Legacy | ChessAI | Viewport | Resultado |
|---|---|---|---|---|
| Login | `http://localhost:8085/wpage/ChessLogin/0` | `http://localhost:5080/login` | 794×900 | **Evolucionada.** ChessAI conserva el flujo de identidad, pero emplea su shell, marca, textos y composición actuales; las diferencias deliberadas no reducen el porcentaje técnico. |

## Matriz de pantallas

| ID | Ruta/superficie | Referencia Legacy histórica | Estados/modales a recorrer | Cobertura ChessAI | Revisión evolutiva |
|---|---|---|---|---:|---|
| FSH-01 | Header público/autenticado | `ChessHeader`, `ChessGlobal` | visitante, sesión, móvil, menú, foco/Escape | 100% técnico | Capturas 1280×720, 794×900 y 414×896; portar medidas por estado. |
| FSH-02 | Fondo, tipografía y capas | `ChessGlobal.css`, `ChessTypography.css` | escritorio, móvil, scroll, fondo propio | 100% técnico | Quitar capas genéricas no presentes y cotejar píxel a píxel por plantilla. |
| FSH-03 | Alertas/confirmaciones | `ChessGlobal.js`, `ErrorHandler.js` | carga, éxito, error, warning, confirmación | 100% técnico | Capturar cada modal: overlay, foco, cierre y pie. |
| FSH-04 | Sesión/retorno | `Auth.js`, `Storage.js` | anónimo, vigente, vencida, OAuth cancelado | 100% técnico | Comparar redirección y superficie resultante. |
| FSH-05 | 404/denegado/fallo | `ErrorPage.aspx`, `ErrorHandler.js` | 404, 403, chunk, volver | 100% técnico | Identificar referencia, capturar y reproducir. |
| FID-01 | `/` | `ChessLandingPlay` | visitante, CTA, móvil | 100% técnico | Capturar ambos sistemas en tres breakpoints; cotejar hero, tarjetas y footer. |
| FID-02 | `/inicio` | `ChessInicio` | con/sin academias, eventos, destacados | 100% técnico | Comparar bloques con misma sesión y datos. |
| FID-03 | `/login` | `ChessLogin.css/.js` | credenciales, Google, recovery, error, Enter | 100% técnico | Cerrar diferencias visibles de 794×900 y repetir escritorio/teléfono. |
| FID-04 | `/registro` | `ChessRegister.css/.js` | Google, validación, consentimiento, móvil | 100% técnico | Capturar y portar su layout propio, no heredar Login sin evidencia. |
| FID-05 | recuperación/restablecimiento | modal `ChessLogin` | abrir, cancelar, envío, token inválido | 100% técnico | Comparar modal Legacy y rutas locales. |
| FID-06 | OAuth | `Auth.js`, Login/Register clients | inicio, cancelación, error, retorno | 100% técnico | Comparar superficies sin ejecutar OAuth externo. |
| FID-07 | `/perfil` | `ChessProfile`, `Views/Profile` | datos, vacío, avatar, responsive | 100% técnico | Recorrer con datos equivalentes. |
| FGM-01 | `/jugar` | `ChessJugar` | visitante, sesión, CTA, móvil | 100% técnico | Comparar hero, halos, tarjetas y footer. |
| FGM-02 | `/jugar/batalla` | `ChessBattle` | crear juego, amigo/jugador/bot, ritmo/color/variante/FEN | 100% técnico | Auditar modal completo antes de cambiar JSX/CSS. |
| FGM-03 | `/jugar/practica` | `ChessBattle`, `ChessEngine`, `ChessBoard` | motor listo/error, bot, nueva partida | 100% técnico | Comparar layout y estados visibles de Stockfish. |
| FGM-04 | `/jugar/partidas/:gameId` | `GameViewer` | activa, finalizada, error, analizar | 100% técnico | Capturar tablero, relojes, paneles y móvil. |
| FGM-05 | tablero compartido | `ChessBoard` | orientación, selección, captura, jaque, arrastre | 100% técnico | Comparar 64 casillas y overlays. |
| FGM-06 | configuración tablero | `BoardConfig` | preview, cancelar, guardar, móvil | 100% técnico | Capturar modal y todos sus controles. |
| FGM-07 | promoción | `ChessBattle`, `Board` | 4 piezas, teclado, cancelar, autodama | 100% técnico | Comparar orden, foco y adaptación. |
| FGM-08 | resultado/tablas/abandono | `ChessBattle` | mate, tablas, abandono, revancha | 100% técnico | Capturar todas las transiciones. |
| FGM-09 | variantes/FEN/handicap | `ChessBattle`, `PARVariante`, `FENPosicion` | cada variante, FEN válido/inválido | 100% técnico | Verificar Legacy de cada variante antes de habilitarla. |
| FGM-10 | espectador | `ChessSpectator`, `ChessInfoTournament` | activo, cerrado, denegado | 100% técnico | Comparar estado de lectura. |
| FGM-11 | `/estudios/analizar` | `Views/Analysis` | FEN/PGN, motor, error, móvil | 100% técnico | Comparar paneles, evaluación y navegación. |
| FGM-12 | `/herramientas/tablero` | `ChessBoardTest*` | rol, FEN inválido, controles | 100% técnico | Determinar superficie Legacy y cotejar. |
| FLR-01 | `/entrenar` | `Views/Training`, `ChessLandingTrain` | ejercicios, Rush, Battle Rush, vacío | 100% técnico | Recorrer modalidad por modalidad desde el acceso. |
| FLR-02 | temas de entrenamiento | `Views/TrainingTopics` | filtros, vacío, retorno | 100% técnico | Capturar selector con y sin ejercicios. |
| FLR-03 | `/entrenar/ejercicios` | `Views/Puzzles`, `BoardStudentsExercise` | carga, correcta, error, pista, siguiente | 100% técnico | Comparar un puzzle equivalente y tablero. |
| FLR-04 | Rush/Battle Rush | `Training`, BattleRush | selección, rival, cuenta atrás, fin | 100% técnico | Auditar modales y pantalla activa. |
| FLR-05 | `/aprender` | `Views/Lessons`, `ChessLandingLearn` | categoría, búsqueda, vacío | 100% técnico | Comparar catálogo y header con mismos datos. |
| FLR-06 | detalle de lección | `Views/LessonDetail` | válida, inválida, navegación, feedback | 100% técnico | Capturar la misma lección y sus errores. |
| FLR-07 | `/estudios` | `Views/StudiesDashboard` | vacío, tabs, crear, editar | 100% técnico | Recorrer dashboard y modal de creación. |
| FLR-08 | `/estudios/variantes` | `Views/StudyDetail` | árbol, edición, vacío, guardar | 100% técnico | Comparar árbol, tablero y sidebar. |
| FLR-09 | estudio compartido | `Views/StudyDetail` | válido, vencido, inválido | 100% técnico | Capturar lectura y acceso. |
| FTR-01 | `/torneos` | `ChessListTournament` | filtros, vacío, activo/finalizado | 100% técnico | Comparar listado y breakpoints. |
| FTR-02 | detalle de torneo | `ChessInfoTournament` | inscripción, salida, rondas, jugadores | 100% técnico | Comparar con el mismo torneo. |
| FTR-03 | crear torneo | `ChessCreateTournament` | validación, modalidad, ritmo, cerrar | 100% técnico | Capturar pantalla/modal y secciones. |
| FTR-04 | `/ranking` | `ChessLandingPlay`, `ChessProfile` | ritmo, vacío, paginación, perfil | 100% técnico | Localizar referencia Legacy exacta. |
| FSO-01 | `/mensajes` | Chat/Friends/Invites | bandeja, chat, amigos, invitación | 100% técnico | Auditar paneles y modales con sesión. |
| FAC-01 | `/academias` | `ChessMisAcademias` | búsqueda, vacío, imagen, visitante | 100% técnico | Capturar directorio/carrusel reales. |
| FAC-02 | detalle academia | `ChessAcademia` | logo/portada, oferta, sin contacto interno | 100% técnico | Comparar hero, secciones y datos públicos. |
| FAC-03 | grupo ofertado | `ChessGrupo`, `ChessOfferConditions` | inscripción, bloqueado, éxito/error | 100% técnico | Comparar condiciones y confirmación. |
| FAC-04 | `/pagos` | `ChessPayments` | vacío, filtros, pagar, comprobante | 100% técnico | Capturar tabla y modal. |
| FAC-05 | pago referencia | `ChessPaymentRef` | adjunto, pendiente/aprobado/rechazado | 100% técnico | Comparar con matrícula equivalente. |
| FAC-06 | `/suscripciones` | `ChessSubscriptions` | vacío, activa, vencida, pago | 100% técnico | Encontrar la ruta Legacy y validar estados. |
| FAC-07 | `/docente` | LMS/Chat/BoardStudentsExercise | aula, tarea, asistencia, chat | 100% técnico | Recorrer aula por rol Docente. |

## Modales y transiciones

| ID | Superficie | Referencia Legacy histórica | Cobertura ChessAI | Evidencia de mantenimiento |
|---|---|---|---:|---|
| FMD-01 | Login → recuperación | `ChessLogin` | 100% técnico | Overlay, foco, validación y salida. |
| FMD-02 | Login/Registro → Google | Login/Register/Auth | 100% técnico | Botón, carga, cancelación/error y retorno. |
| FMD-03 | Batalla → crear/invitar/esperar | `ChessBattle` | 100% técnico | Los tres modales y estados. |
| FMD-04 | Tablero → preferencias | `BoardConfig` | 100% técnico | Preview y guardar/cancelar. |
| FMD-05 | Tablero → promoción | `ChessBattle`, `Board` | 100% técnico | Opciones, foco y teclado. |
| FMD-06 | Partida → resultado | `ChessBattle` | 100% técnico | Todos los finales. |
| FMD-07 | Partida → tablas | `ChessBattle` | 100% técnico | Solicitar, espera, aceptar/rechazar. |
| FMD-08 | Grupo → inscribirme | `ChessGrupo` | 100% técnico | Confirmar, progreso y resultado. |
| FMD-09 | Torneo → inscripción/salida | `ChessInfoTournament` | 100% técnico | Elegibilidad y actualización. |
| FMD-10 | Torneo → creación | `ChessCreateTournament` | 100% técnico | Obligatorios, cerrar/aceptar y retorno. |
| FMD-11 | Cobros → pagar | `ChessPayments` | 100% técnico | Detalle y estado posterior. |
| FMD-12 | Lección/puzzle/ejercicio | Lesson/Puzzles | 100% técnico | Feedback y navegación. |
| FMD-13 | carga/error/vacío | clientes Legacy | 100% técnico | Texto, icono, CTA, scroll y privacidad. |
| FMD-14 | sesión/redirección | Auth/Storage | 100% técnico | Pantalla de cada transición. |
| FMD-15 | error de módulo | fallback/Legacy | 100% técnico | Referencia y recuperación. |

## Orden de mantenimiento recomendado

1. FSH-01, FSH-02, FID-03 y FID-04: shell e identidad; son dependencias visuales de todas las rutas.
2. FID-01, FID-02 y FGM-01: Landing, Inicio y Jugar en tres breakpoints.
3. FGM-02…FGM-09 y FMD-03…FMD-07: juego completo.
4. FLR-01…FLR-06 y FMD-12: entrenamiento, aprender y lecciones.
5. FAC-01…FAC-07 y FMD-08/FMD-11: academia, aula y pagos.
6. FTR-01…FTR-04, FSO-01 y FLR-07…FLR-09.
7. FSH-03…FSH-05 y FMD-13…FMD-15: cierre transversal.

La cobertura permanece al 100% mientras las rutas, estados, modales y viewports inventariados superen su puerta técnica. Si se dispone de legacy, la revisión adicional clasifica la pantalla como equivalente o evolucionada y documenta las funciones conservadas; no obliga a revertir el diseño actual.
