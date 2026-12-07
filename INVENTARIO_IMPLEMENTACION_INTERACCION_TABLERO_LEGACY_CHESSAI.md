# Inventario de implementación — interacción de tablero

**Fecha de contraste:** 2026-12-07  
**Alcance:** selección, marcas visuales, atajos de teclado y premovimiento de una partida. No evalúa las reglas de variantes ni el motor.  
**Método:** cada porcentaje exige evidencia en código de ChessAI para el mismo comportamiento observable en legacy; no mide una intención ni una similitud aproximada. Un `100%` requiere comportamiento, restricciones de contexto, presentación y prueba automatizada proporcional.

## Fuentes revisadas en solo lectura

| Sistema | Archivos contrastados |
| --- | --- |
| Legacy | `D:\EVOLVER\chess.desa.evolverapps.com\XMLModelProvider\Templates\PageTemplates\Chess\ChessBattle\ChessBattle.js`, `Chess\ChessBoard\Board.js`, `Chess\ChessBoard\Board.css`, `Chess\ChessBoard\Player.js`, `Chess\ChessBoard\Square.js`, `LMSCourse\script.js` |
| ChessAI | `sistema/codigo/aplicaciones/apps/chess-web/src/features/chess/SharedChessBoard.tsx`, `ClassroomChessBoard.tsx`, `PracticeChessBoard.tsx`, `ChessPromotionPicker.tsx`, `src/routes/GameReplayPage.tsx`, `src/index.css`, y pruebas de `SharedChessBoard` |

## Resumen verificable

| Área | Avance ponderado | Situación |
| --- | ---: | --- |
| Estados visuales de interacción | **100%** | Todos los estados visuales contrastados tienen una prueba de comportamiento y un contrato de recurso/estilo frente a legacy. |
| Atajos de tablero y aula | **100%** | El visor y la secuencia activa del aula reproducen los atajos existentes y respetan una única política de foco editable. |
| Premovimiento en partidas entre usuarios | **100%** | Autorización, captura por clic/arrastre, intención única, despacho autoritativo, invalidación, cancelación, promoción, marcas visuales y batería integral están verificados. |
| **Total de este inventario** | **100%** | Todos los comportamientos inventariados cuentan con evidencia de implementación y regresión proporcional. |

## A. Estados visuales del tablero

| ID | Comportamiento verificable en legacy | Evidencia actual en ChessAI | Avance | Pendiente exacto para cerrar |
| --- | --- | --- | ---: | --- |
| TAB-VIS-01 | Pieza/casilla seleccionada: capa azul `#0a41d880` y borde `#21345f`. | `.practice-square.selected` aplica el mismo azul semitransparente y el borde en `src/index.css`; el estado controlado llega desde `SharedChessBoard`. | **100%** | Mantener prueba de regresión al cambiar el tema. |
| TAB-VIS-02 | Destino legal sin captura: marcador gráfico `candidate.png` centrado al 80% de la casilla. | `.target::after` usa el SVG administrado `assets/chess/markers/candidate.svg`, que reproduce la cruz circular negra sobre transparencia, centrada y al 80%; `legalTargets` mantiene la semántica de destino. | **100%** | Mantener prueba de regresión del estado vacío y del recurso al cambiar el tema. |
| TAB-VIS-03 | Captura candidata: cruz roja `cross2.png` con pulso y giro de 3 segundos. | El destino ocupado usa `assets/chess/markers/capture-candidate.svg`, cruz circular roja equivalente, al 80%, con `chess-capture-candidate` que replica `spinAndPulse` (0°/1, 180°/1.4, 360°/1 en 3 s). Respeta `prefers-reduced-motion`. | **100%** | Mantener prueba de destino ocupado y del recurso/animación al cambiar el tema. |
| TAB-VIS-04 | Última jugada: origen/destino gris `#92908f` y azul `#305494` cuando contiene pieza propia. | `SharedChessBoard` reproduce la evaluación legacy de `xt-mine`: origen/destino son grises y sólo una casilla marcada que conserva pieza del color del observador recibe `last-move-mine` azul. Práctica, ejercicio, aula y partida en vivo propagan el color/movimiento cuando lo conocen. | **100%** | Mantener pruebas de pieza propia, rival y superposición con selección. |
| TAB-VIS-05 | Arrastre: origen azul con borde; destino bajo cursor rosa/gris `#e4d4d5`. | `SharedChessBoard` aplica `drag-origin` con `#305494` y borde `#21345f`, además de `drag-over` en `#e4d4d5`; los estados funcionan y se limpian para HTML5 mouse y puntero táctil. | **100%** | Mantener pruebas de arrastre mouse/táctil, cancelación y limpieza al soltar. |
| TAB-VIS-06 | Rey en jaque: resplandor rojo radial animado. | `.in-check:not(.selected)::before` usa el radial exacto `red 30%, transparent 70%` y el pulso de escala `1 → 1.3 → 1` cada segundo. La selección conserva prioridad, como en legacy. | **100%** | Mantener prueba de jaque y de prioridad de selección. |
| TAB-VIS-07 | Ciego: último origen amarillo `#ffc107` y destino celeste `#00b8d4`, con contornos; caso solapado dividido en diagonal. | `SharedChessBoard` reconoce Ciego/Blind y dibuja capas específicas: origen amarillo con contorno claro, destino celeste con contorno claro y la combinación diagonal amarillo/celeste con doble contorno y sombra. La selección conserva prioridad. | **100%** | Mantener pruebas de los dos extremos, solapamiento y prioridad de selección. |
| TAB-VIS-08 | Anotaciones manuales de casilla/flecha con paleta y forma de legacy. | `SharedChessBoard` dibuja capas de casilla translúcidas y flechas SVG con el polígono, margen, orientación invertida, opacidades y prioridad de `Board.js`/`Board.css`; Aula expone las cinco paletas de legacy y el dominio valida/persiste también Dorado. | **100%** | Mantener pruebas de capa de casilla, flecha y orientación. |
| TAB-VIS-09 | Cobertura de regresión de interacción. | `SharedChessBoard.test.tsx` cubre semántica/estado para selección, destinos, captura, arrastre mouse/táctil, última jugada propia/rival, jaque, Ciego, anotaciones y orientación. Además fija recursos SVG y los contratos CSS de color, tamaño, opacidad, animación, capa y prioridad contra `Board.css`. | **100%** | Mantener la suite en cada modificación de tablero, recursos o estilos. |

## B. Atajos de teclado

| ID | Comportamiento verificable en legacy | Evidencia actual en ChessAI | Avance | Pendiente exacto para cerrar |
| --- | --- | --- | ---: | --- |
| TAB-KEY-01 | `←`, `→`, `↑`, `↓`: anterior, siguiente, inicio y última jugada en partida. | `GameReplayPage` escucha el documento igual que `ChessBattle.js`: `←` reduce un ply, `→` avanza, `↑` va al inicio y `↓` a la última posición; los límites se mantienen y el evento se consume. Los campos editables quedan excluidos. | **100%** | Mantener las pruebas de los cuatro destinos, límites y campo editable. |
| TAB-KEY-02 | `F`: gira el tablero sólo en partida normal, fuera de aula, sin modal y sin modificadores. | `GameReplayPage` cambia localmente `displayOrientation` sólo para `standard`/normal, sin modificadores, sin un diálogo activo y fuera de aula por diseño de la ruta. La decisión vive en la utilidad compartida con la navegación y no modifica la partida. | **100%** | Mantener pruebas de variante, diálogo, modificadores, foco editable y ambas mayúsculas. |
| TAB-KEY-03 | Los atajos no actúan en `input`, `textarea`, `select` ni contenido editable. | `isChessBoardKeyboardEditableTarget` es la guarda compartida para las flechas y `F` del visor, el selector de promoción y el diálogo de configuración. Identifica el control y sus descendientes editables; ningún atajo implementado se ejecuta desde ellos. | **100%** | Mantener pruebas de cada tipo de campo y de los atajos que consumen el documento. |
| TAB-KEY-04 | Aula: las flechas navegan la secuencia/PGN del tablero embebido bajo sus restricciones. | `ClassroomChessBoard` conserva la secuencia de posiciones recibidas y generadas en el aula activa. `←`, `→`, `↑` y `↓` navegan anterior, siguiente, inicio y última; consume el evento sólo si existe una secuencia y deja los campos editables al navegador. Al revisar una posición histórica el tablero es de sólo lectura hasta volver a la última. | **100%** | Mantener las pruebas de los cuatro destinos, límites, modo de revisión y foco editable. |
| TAB-KEY-05 | `Enter` envía el chat si el foco está en su campo. | El campo de chat de `GameReplayPage` intercepta Enter, excluye composición IME y llama a `requestSubmit`, igualando la activación explícita de `FieldText` en legacy. El formulario conserva validación, conexión SignalR y limpieza sólo tras un envío confirmado. | **100%** | Mantener prueba de Enter, composición y fallo de conexión. |
| TAB-KEY-06 | Promoción: la elección puede resolverse sin usar el ratón. | `ChessPromotionPicker` enfoca Dama y acepta `Q`, `R`, `B` o `N` sin distinguir mayúsculas; `Escape` cancela antes de escoger. Ignora teclas IME, campos editables, estado de envío y repeticiones tras la primera elección, por lo que sólo emite una promoción. | **100%** | Mantener pruebas de teclas, composición, cancelación, duplicado y envío bloqueado. |

**Aclaración:** legacy no permite seleccionar ni mover una pieza mediante teclado. Las teclas de la tabla son de navegación/orientación; la jugada se realiza por clic origen→destino o arrastre.

## C. Premovimiento real en partidas normales

| ID | Comportamiento verificable en legacy | Evidencia actual en ChessAI | Avance | Pendiente exacto para cerrar |
| --- | --- | --- | ---: | --- |
| TAB-PMV-01 | Se habilita sólo para partida normal de dos jugadores, identidad del jugador y fuera de espectador/cuatro jugadores/individual; aula tiene sus propias guardas. | `canQueuePremove` recibe el snapshot autoritativo de partida y la identidad de sesión. Sólo autoriza estándar activo, dos IDs distintos, jugador identificado que espera su turno, posición en vivo, reloj disponible y conexión vigente; excluye espectador, variantes, Bot/Práctica/Individual/Aula. `GameReplayPage` usa esa capacidad sin habilitar aún el gesto de cola. | **100%** | Mantener pruebas de jugador, rival, espectador, variante, origen, reloj, vivo y conexión. |
| TAB-PMV-02 | Clic origen→destino durante turno rival registra un premove. | Cuando `canQueuePremove` lo autoriza, `GameReplayPage` habilita el gesto y `ClassroomChessBoard` acepta sólo la pieza del jugador identificado y un destino por clic. Se registra una intención local separada de `onMove`, visible como pendiente; no se envía al servidor ni desplaza la posición. | **100%** | Mantener prueba de identidad, clic origen/destino y ausencia de envío prematuro. |
| TAB-PMV-03 | Arrastrar durante turno rival registra un premove. | El arrastre autorizado usa el mismo `queuePremoveIntent` que el clic: valida pieza del jugador, registra origen/destino local y no llama a `onMove` ni a la API. La promoción queda excluida hasta TAB-PMV-08. | **100%** | Mantener prueba de arrastre propio, pieza rival, promoción y ausencia de envío. |
| TAB-PMV-04 | Sólo queda un premove; uno nuevo reemplaza al anterior. | `GameReplayPage` mantiene una única intención tipada (origen, destino y futura promoción). `replacePremoveIntent` sustituye determinísticamente el valor anterior, igual que el `clearPremove(false)` seguido de registro de legacy; no existe cola. | **100%** | Mantener la regresión de reemplazo y conservar la promoción al incorporarla en TAB-PMV-08. |
| TAB-PMV-05 | Al recibir el turno, legacy lo intenta automáticamente. | Al llegar un snapshot autoritativo que entrega el turno al propietario, `GameReplayPage` toma la única intención pendiente, la limpia y envía una sola orden por `id + expectedPly + movimiento`, usando el `expectedPly` del snapshot. | **100%** | Mantener prueba de evento SignalR, `expectedPly` vigente y ausencia de doble despacho. |
| TAB-PMV-06 | Si el rival dejó la jugada inválida, se cancela sin mover. | Antes del despacho, el FEN del snapshot se valida con `chess.js`: deben coincidir jugador, turno, modo, estado, pieza origen y legalidad de la jugada. Si falla, se borra la intención sin llamar a `/moves`; navegación, fin, revocación y rechazo también la limpian. | **100%** | Mantener regresión de pieza capturada, FEN inválido, fin, revocación y cambio de partida. |
| TAB-PMV-07 | Doble clic sobre el origen cancela el premove. | El tablero compartido propaga doble clic únicamente desde una pieza. `ClassroomChessBoard` lo acepta sólo si coincide con el origen pendiente; `GameReplayPage` limpia la intención. Además, expone el botón accesible `Cancelar premovimiento`. | **100%** | Mantener pruebas de origen, pieza distinta y control accesible. |
| TAB-PMV-08 | Promoción del premove solicita pieza antes de quedar en cola. | El selector compartido se abre para una promoción de premovimiento antes de guardar la intención. La elección `q/r/b/n` se conserva junto a origen/destino y se propaga al despacho autoritativo; no aplica auto-Dama de jugada inmediata. | **100%** | Mantener pruebas de selector, cancelación y payload de promoción. |
| TAB-PMV-09 | Origen/destino premove: gris semitransparente, azul si contiene pieza, borde oscuro; se distingue de último movimiento/selección. | `GameReplayPage` propaga una única intención a `ClassroomChessBoard` y éste a `SharedChessBoard`. Las clases `premove-origin`/`premove-target` aplican la capa gris `#92908f` al 70%, borde `#21345f` y azul `#305494` cuando la casilla marcada conserva pieza, igual que `xt-premove-*`/`xt-has-piece` de legacy. Las pruebas cubren origen vacío/ocupado, destino ocupado y coexistencia con selección/última jugada. | **100%** | Mantener las regresiones de identidad, colores y prioridad visual. |
| TAB-PMV-10 | Pruebas de permisos, reemplazo, promoción, ejecución, rechazo y cancelación. | `premoveEligibility.test.ts` cubre permisos y exclusiones. `ClassroomChessBoard.test.tsx` cubre clic, arrastre, promoción, cancelación y proyección visual. `GameReplayPage.test.tsx` cubre reemplazo, promoción, snapshot que habilita el turno, despacho único con `expectedPly`, invalidación, rechazo HTTP sin reintento y cancelación accesible/doble clic. El doble de tablero respeta `premoveEnabled`, por lo que también verifica que espectador y Chess960 no expongan gesto de cola. | **100%** | Mantener esta batería integral al modificar autorización, SignalR o el contrato de movimientos. |

## Orden de implementación propuesto

1. **TAB-PMV-01 a TAB-PMV-06:** contrato y máquina de estado de una intención única en la pantalla de partida en vivo; no debe simularse sólo en el cliente.
2. **TAB-PMV-07 a TAB-PMV-10:** promoción, cancelación, capa visual y pruebas de concurrencia/rechazo.
3. **TAB-KEY-01 a TAB-KEY-04:** atajos compartidos con filtro de foco y de modal, conectados a visor y aula según aplique.
4. **TAB-VIS-02 a TAB-VIS-08:** corregir recursos, colores, arrastre, ciego y anotaciones después de exponer los estados necesarios.
5. **TAB-VIS-09:** consolidar una batería de regresión para impedir que se vuelvan a declarar completos sin evidencia.

## Criterio de cierre del inventario

No se actualizará este documento a `100%` por una apariencia parecida. Cada fila requiere: contraste contra la ruta legacy aplicable, implementación en el flujo de partida correspondiente, manejo de error/estado, y prueba automatizada que cubra el caso normal y su restricción principal.
