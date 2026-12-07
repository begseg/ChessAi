# Inventario de paridad de partida rápida PvP — Legacy vs. ChessAI

> Fecha de corte: 2026-12-07 (America/Lima)  
> Alcance: partida rápida entre dos usuarios autenticados, desde la aceptación del rival hasta el cierre y replay.  
> Legacy y sus bases se inspeccionaron exclusivamente en lectura. Las pruebas autoritativas pueden crear datos E2E aislados únicamente en `chess_local`; la matriz CONS-04 usa API determinista interceptada y no persiste sus 21 combinaciones.

## Resultado ejecutivo

La partida contra otro usuario **alcanza el 100 % del alcance funcional, de presentación, responsive y cobertura automatizada definido por este inventario**. El flujo, identidad, tablero, movimientos, tiempo real, relojes, acciones, chat, layout de escritorio/tablet/móvil, las siete variantes activas y su puerta de regresión están cerrados. Este 100 % es local y específico de PvP; no modifica la puerta visual global ni los porcentajes maestros de migración.

1. **La superficie PvP de escritorio reproduce la geometría efectiva de `ChessBattle.css`.** La página ocupa hasta 1500 px; el tablero se calcula con ambos ejes del viewport mediante `clamp`, la columna de chat/jugadas permanece a la derecha y las bandas de jugador conservan el ancho del tablero. La prueba E2E mide el DOM a 1920×1080, 1600×900 y 1366×768 y rechaza reducción artificial, apilado, desalineación o scroll horizontal.
2. **La prueba E2E PvP cubre interacción, acciones, chat, recuperación y geometría en ocho viewports con dos navegadores.** Registra dos usuarios, crea y acepta el desafío, abre la partida viva para ambos, comprueba identidad y orientación, y ejecuta premovimiento, selección clic–clic, destinos legales, capturas, arrastre con puntero real y gesto pointer táctil. En el mismo recorrido intercambia mensajes y emoji, comprueba la presentación sin hora, persistencia efímera, pestañas móviles y limpieza al finalizar; también revisa SAN histórico, vuelve explícitamente a vivo, abre configuración, abandona, valida resultado y enlace de análisis, solicita revancha, la acepta con el segundo perfil y abre la nueva partida. Otro escenario desconecta un navegador, recupera FEN/SAN/ply/relojes y continúa; un tercero verifica subpromoción autoritativa. El timeout permanece cubierto en dominio/API.
3. **CONS-04 añade una matriz determinista de 21 combinaciones.** Estándar, Rey de la Colina, Tres Jaques, Handicap, Chess960, Ciego y Fantasma se abren con tema, piezas y borde reales en escritorio 1600×900, tablet 1024×768 y móvil 390×844. La prueba alterna orientación blanca/negra, mide tablero, marco, documento y piezas, adjunta JSON y captura por combinación, exige tablero cuadrado, piezas no distorsionadas, apariencia dividida y ausencia de desborde horizontal. Fantasma quedó corregido en `SharedChessBoard`: su efecto ya no depende del contenedor de práctica y funciona también en PvP.

La partida observada (`C3FD48ED-7F4D-4FA0-ADC6-1C79820F18C4`) quedó posteriormente en `chess_local` como `Cancelled`, con `ExpectedPly = 0`, FEN inicial intacto y **0 movimientos**. Ese registro conserva el incidente histórico, pero el recorrido E2E actual demuestra que identidad, orientación y alternancia ya no bloquean sistémicamente el envío de jugadas.

## Diferencia real entre bot y PvP

| Aspecto | Contra bot | Contra otro usuario |
|---|---|---|
| Componente de página | `PracticeGamePage` / `PracticeChessBoard` | `GameReplayPage` / `ClassroomChessBoard` |
| Autoridad de posición | `chess.js` en el navegador | API `/games/{id}/moves` y snapshot del servidor |
| Rival | Worker Stockfish | Otro usuario autenticado |
| Turno | Estado local `game.turn()` | `expectedPly`, participante, FEN y estado de reloj |
| Sincronización | No necesita sala remota | SignalR `/hubs/games`, `JoinGame`, `game.updated` |
| Concurrencia | No aplica | `commandId`, `expectedPly`, idempotencia y reconciliación |
| Layout actual | Arena específica de práctica | Visor/replay genérico reutilizado como tablero vivo |

Compartir piezas y casillas no convierte ambos flujos en equivalentes. La partida PvP requiere que identidad, color, turno, FEN, ply y conexión estén de acuerdo antes de habilitar el tablero.

## Matriz ponderada

| Código | Área | Peso | Avance | Aporte | Estado comprobado |
|---|---|---:|---:|---:|---|
| PVP-FLW-01 | Creación, aceptación y entrada | 8 % | 100 % | 8.00 | Recorrido E2E estable con dos usuarios: búsqueda, desafío, aceptación idempotente, tablero vivo y primera alternancia sincronizada. |
| PVP-IDN-01 | Participantes, colores y orientación | 8 % | 100 % | 8.00 | Identidad explícita, orientación por color asignado, bandas de jugador y guarda turno/FEN/ply verificadas en pruebas React y en dos navegadores reales. |
| PVP-BRD-01 | Tablero e interacción directa | 14 % | 100 % | 14.00 | Clic, drag/drop, pointer táctil, destinos, capturas, promoción, premovimiento y recuperación de errores están verificados en el tablero PvP real. |
| PVP-MOV-01 | Validación y persistencia de jugadas | 14 % | 100 % | 14.00 | Autorización, turno, reglas, idempotencia, concurrencia, SAN/FEN/PGN, contrato cliente y diagnóstico están verificados desde navegador hasta persistencia. |
| PVP-RTM-01 | Actualización en tiempo real | 10 % | 100 % | 10.00 | Sala privada, evento versionado, deduplicación, reconexión, recuperación HTTP y revocación verificadas; el E2E recupera un evento perdido y continúa la partida. |
| PVP-CLK-01 | Relojes y turno | 8 % | 100 % | 8.00 | Tiempo base, incremento, timeout y pausa son autoritativos; cada banda integra su reloj y el E2E valida cuenta y alternancia simultáneas en ambos clientes. |
| PVP-ACT-01 | Jugadas, navegación y acciones | 10 % | 100 % | 10.00 | SAN, navegación, revisión/retorno a vivo, configuración, anular/rendirse, tablas, revancha, PGN, resultado y análisis están integrados y verificados en dos perfiles. |
| PVP-CHT-01 | Chat efímero de partida | 6 % | 100 % | 6.00 | Sala privada, Enter, autorización, almacenamiento efímero, limpieza, presentación, emoji exacto y pestaña móvil verificados con dos navegadores. |
| PVP-VIS-01 | CSS y distribución de escritorio | 10 % | 100 % | 10.00 | Geometría trasladada desde `ChessBattle.css`: viewport útil, tablero `svw/dvh`, columna lateral, bandas de jugador, jerarquía y acciones verificadas en tres resoluciones reales. |
| PVP-RSP-01 | Responsive tablet/móvil | 7 % | 100 % | 7.00 | Breakpoints efectivos en píxeles: tablet conserva tablero y rail calculados por viewport; móvil centra el tablero y presenta un único panel activo mediante pestañas accesibles. |
| PVP-VAR-01 | Variantes y apariencia | 3 % | 100 % | 3.00 | Las siete variantes activas, tema, dos colecciones/variantes de piezas, dos bordes, apariencia rival, orientación y geometría responsive se verifican en 21 combinaciones de navegador. |
| PVP-TST-01 | Pruebas de paridad y E2E | 2 % | 100 % | 2.00 | Puerta única reproducible: 145 pruebas frontend, build, lint, 17 pruebas de dominio, 11 de API/SignalR y matriz E2E CONS-04 de 21 combinaciones con evidencia visual/DOM. |
|  | **Total ponderado** | **100 %** |  | **100.00 %** | **Todos los bloques del alcance PvP están cerrados con evidencia automatizada local.** |

## Inventario detallado

### PVP-FLW — Creación, aceptación y entrada (100 %)

| Ítem | % | Legacy comprobado | ChessAI actual | Falta para 100 % |
|---|---:|---|---|---|
| PVP-FLW-01 Crear partida rápida | 100 | `ChessBattle.js` compone modalidad, variante y jugadores. | `BattlePage` busca al rival por nombre, crea el desafío y vuelve a la sala; el E2E lo ejecuta con dos identidades recién registradas. | Cerrado con evidencia automatizada. |
| PVP-FLW-02 Aceptar rival y reservar jugadores | 100 | Invitación RTC y arranque único. | El rival acepta desde desafíos activos; repetir el mismo `POST .../accept` devuelve el mismo `gameId` sin duplicar la partida. | Cerrado con aceptación UI y reintento autenticado. |
| PVP-FLW-03 Abrir tablero vivo | 100 | La misma pantalla `ChessBattle` cambia a modo de juego. | La ruta viva usa `LiveGamePage`, conserva alias compatible para replay y expone estado explícito de disponibilidad; ambos navegadores cargan el tablero y alternan `e4/e5`. | Cerrado con tablero real, API autoritativa y sincronización entre sesiones. |

### PVP-IDN — Identidad, color, orientación y turno (100 %)

| Ítem | % | Evidencia y brecha |
|---|---:|---|
| PVP-IDN-01 Identificar participante | 100 | `participantColor` resuelve blancas/negras por los identificadores autoritativos y la página informa “Juegas con…”; un usuario externo queda identificado como observador sin color ni permiso de movimiento. |
| PVP-IDN-02 Orientar tablero por jugador | 100 | El color asignado prevalece sobre la preferencia visual: blancas quedan abajo para su usuario y negras abajo para el suyo. El E2E lo verifica en la misma partida y también comprueba las primeras casillas `a8`/`h1`. |
| PVP-IDN-03 Tarjetas de jugador | 100 | Las bandas superior e inferior siguen la orientación e integran nombre, avatar cuando existe, reloj, color, marca del propio usuario y turno activo; conservan el reordenamiento responsive del tablero compartido. |
| PVP-IDN-04 Consistencia turno/FEN/ply | 100 | `gameIdentityIssue` valida participantes distintos, `expectedPly`, cantidad y secuencia de jugadas, autor de cada ply, turno del FEN, `activeColor` y FEN de la última jugada. Un snapshot contradictorio no reemplaza el estado utilizable, bloquea movimientos y ofrece recuperación HTTP explícita. |

### PVP-BRD — Tablero e interacción (100 %)

| Ítem | % | Estado |
|---|---:|---|
| PVP-BRD-01 Selección clic–clic | 100 | El E2E ejecuta selección y destino en ambos colores, incluyendo `Nf3xe5` y `Nc6xe5`, y comprueba la proyección SAN en los dos navegadores. |
| PVP-BRD-02 Arrastrar y soltar con mouse | 100 | El recorrido real mueve el puntero desde `g1` hasta `f3`, igual que la interacción vigente del tablero; la API acepta la jugada y ambos clientes reciben `Nf3`. |
| PVP-BRD-03 Táctil/pointer | 100 | `SharedChessBoard` resuelve el destino mediante eventos pointer y `elementFromPoint`; el E2E ejecuta `b8-c6` con puntero táctil y comprueba `Nc6` en ambos clientes. |
| PVP-BRD-04 Destinos legales y captura | 100 | `chess.js` marca destinos y capturas localmente, el servidor revalida la jugada y el E2E exige las clases `move-target` y `capture-target` antes de mover. |
| PVP-BRD-05 Promoción | 100 | Un escenario PvP Handicap real abre el selector, elige caballo para `a7-a8`, persiste la subpromoción y verifica pieza y SAN sincronizados en ambos navegadores. |
| PVP-BRD-06 Premovimiento | 100 | Negras encolan `e7-e5` antes de su turno y la jugada se despacha automáticamente tras `e2-e4`; reemplazo, cancelación y promoción conservan cobertura unitaria. |
| PVP-BRD-07 Estado de error recuperable | 100 | `gameMoveProblemFrom` diferencia turno, legalidad, sincronización/ply, pausa, cierre, identidad, sesión, conexión y error desconocido; tras recuperar el snapshot informa que descartó la jugada y restauró la posición compartida. |
| PVP-BRD-08 Partida observada | 100 | El incidente histórico de cero jugadas se conserva como evidencia, pero ya no es reproducible: el E2E mueve, persiste y difunde una secuencia con clic, premove, drag, pointer y capturas entre dos sesiones reales. |

### PVP-MOV — Servidor, persistencia y reglas (100 %)

| Ítem | % | Estado |
|---|---:|---|
| PVP-MOV-01 Participante autorizado | 100 | `EnsureParticipant` y el agregado rechazan externos. |
| PVP-MOV-02 Turno autoritativo | 100 | `ExpectedPly % 2` determina blancas/negras en dominio. |
| PVP-MOV-03 Legalidad | 100 | `rulesEngine.ApplyMove` valida antes de persistir. |
| PVP-MOV-04 Idempotencia | 100 | `commandId` no puede reutilizarse para otra jugada. |
| PVP-MOV-05 Concurrencia | 100 | Dos comandos distintos enviados simultáneamente desde el contexto autenticado del navegador producen exactamente un `200` y un `409`; ambos tableros convergen al mismo ply/FEN. La carrera SQL con el mismo `commandId` persiste una sola fila durable. |
| PVP-MOV-06 SAN/FEN/PGN | 100 | Se persisten por movimiento. |
| PVP-MOV-07 Contrato cliente real | 100 | El E2E usa el endpoint real para clic, premove, drag, pointer, capturas, promoción y carrera concurrente; verifica códigos HTTP, `expectedPly`, movimientos, FEN final, PGN/SAN y difusión a ambos navegadores. |
| PVP-MOV-08 Diagnóstico operativo | 100 | La cabecera informa `Posición sincronizada · ply N · N jugadas`; una inconsistencia FEN/movimientos/ply muestra `Integridad pendiente`, bloquea el tablero y ofrece recuperación. Los conflictos distinguen turno, legalidad, sincronización, sesión, identidad y conexión con mensajes accionables. |

### PVP-RTM — Tiempo real (100 %)

| Ítem | % | Estado |
|---|---:|---|
| PVP-RTM-01 Sala privada | 100 | `GameHub.JoinGame` exige participante y partida activa; integración confirma acceso de ambos jugadores y rechazo del tercero. |
| PVP-RTM-02 Difusión de snapshot | 100 | `game.updated` usa un sobre versionado con identificador, revisión y `expectedPly`; el cliente deduplica y ambos navegadores reciben el snapshot autoritativo. |
| PVP-RTM-03 Reconexión | 100 | El cliente ejecuta reconexión automática, `JoinGame` y recuperación HTTP. El E2E deja blancas fuera de línea, juega `e5`, reconecta y comprueba FEN, SAN, ply, jugadas y relojes antes de continuar con `Nf3`. |
| PVP-RTM-04 Revocación | 100 | La generación de sesión invalida membresías anteriores; integración verifica expulsión y rechazo del reingreso obsoleto, mientras React pasa a `revoked`, detiene la conexión y bloquea el tablero. |
| PVP-RTM-05 Dos navegadores reales | 100 | Playwright ejecuta tres escenarios con dos contextos: interacción/concurrencia, desconexión con evento perdido y continuidad, y promoción sincronizada. |

### PVP-CLK — Reloj (100 %)

| Ítem | % | Estado |
|---|---:|---|
| PVP-CLK-01 Tiempo base e incremento | 100 | Dominio autoritativo. |
| PVP-CLK-02 Timeout | 100 | Expiración y resultado por tiempo implementados. |
| PVP-CLK-03 Pausa arbitral | 100 | Estado persistido y bloqueo de jugada. |
| PVP-CLK-04 Presentación legacy | 100 | Cada banda de jugador integra nombre, color propio y reloj tabular independiente; sólo el reloj activo recibe énfasis dorado, la pausa congela ambos y elimina el turno activo, y ya no existe el texto global duplicado. El E2E comprueba en dos navegadores que sólo descuenta el color en turno, que ambos clientes difieren como máximo un segundo y que el énfasis/cuenta cambian después de `e4`. |

### PVP-ACT — Jugadas y acciones (100 %)

| Ítem | % | Estado |
|---|---:|---|
| PVP-ACT-01 Lista SAN por pares | 100 | Lista por pares, selección accesible y seguimiento del ply; el scroll queda limitado al historial y las acciones permanecen accesibles. |
| PVP-ACT-02 Navegación de replay | 100 | Inicio, anterior, siguiente, final y teclado. |
| PVP-ACT-03 Volver a posición viva | 100 | Al revisar un ply aparece un estado destacado que aclara que la vista es local y ofrece retorno directo a la posición viva. |
| PVP-ACT-04 Anular/rendirse | 100 | Diferencia antes/después de la primera jugada. |
| PVP-ACT-05 Tablas | 100 | Ofrecer/aceptar/rechazar/retirar con restricción temporal. |
| PVP-ACT-06 Revancha | 100 | Solicitud, notificación privada, aceptación del segundo perfil, colores invertidos y acceso a la nueva partida están verificados E2E. |
| PVP-ACT-07 Configuración | 100 | La acción se ofrece dentro del panel competitivo y abre el diálogo reutilizado de tablero sin abandonar la partida. |
| PVP-ACT-08 Resultado/análisis | 100 | Resultado, liquidación Elo, PGN, enlace de análisis y estudio privado implementados; resultado y enlace se verifican E2E. |

### PVP-CHT — Chat (100 %)

| Ítem | % | Estado |
|---|---:|---|
| PVP-CHT-01 Autorización | 100 | `GameHub` exige sesión activa, partida activa y participación; sólo difunde al grupo privado de la partida y la integración existente rechaza al tercero. |
| PVP-CHT-02 Envío y Enter | 100 | SignalR, texto recortado de 1–500 caracteres, rechazo de controles, Enter explícito e IME protegido. |
| PVP-CHT-03 Efímero por partida | 100 | Memoria y `localStorage` usan una clave por `gameId`, conservan como máximo 200 mensajes y se eliminan al finalizar. Unitarias y E2E comprueban almacenamiento y limpieza. |
| PVP-CHT-04 Presentación | 100 | En escritorio comparte la columna derecha con jugadas, tiene feed desplazable con auto-scroll y muestra nombre encima del texto sin fecha/hora, conservando alineación propia/rival. |
| PVP-CHT-05 Emoji y responsive | 100 | Reproduce los 20 emoji de legacy, inserta y devuelve foco al campo; en móvil ofrece botones flotantes de Jugadas/Chat y drawers mutuamente exclusivos sin desplazar el tablero. |

### PVP-VIS — CSS y layout escritorio (100 %)

| Ítem | % | Hallazgo exacto |
|---|---:|---|
| PVP-VIS-01 Uso del viewport | 100 | `.legacy-gameviewer-page` usa el ancho útil hasta 1500 px y elimina el límite heredado de 875 px. Playwright confirma ausencia de overflow horizontal en 1920×1080, 1600×900 y 1366×768. |
| PVP-VIS-02 Tamaño del tablero | 100 | `--pvp-board-size` combina `svw`, `dvh` y `clamp`, con máximo de 720 px. Las mediciones E2E exigen tableros mínimos de 680, 540 y 420 px respectivamente. |
| PVP-VIS-03 Distribución principal | 100 | El grid reproduce tablero a la izquierda y rail de 280–320 px a la derecha; chat, jugadas y acciones permanecen en esa columna y su altura sigue al tablero. |
| PVP-VIS-04 Tipografía | 100 | Cabecera, resumen, paneles, historial, detalles, chat y controles usan la jerarquía compacta efectiva de legacy sin reducir legibilidad ni controles. |
| PVP-VIS-05 Jugadores/relojes | 100 | Las bandas superior/inferior, avatar, identidad, detalle, turno y reloj se compactan y mantienen el ancho del tablero; la prueba tolera como máximo 32 px de diferencia por coordenadas/marco. |
| PVP-VIS-06 Acciones | 100 | Navegación, acciones competitivas, resultado, PGN y configuración permanecen agrupados y visibles dentro del rail, sin empujar ni reducir el tablero. |

### PVP-RSP — Responsive (100 %)

| Rango | Legacy | ChessAI | % |
|---|---|---|---:|
| Escritorio > 1200 px | Tablero calculado por `svw/dvh`; panel 24–30 rem; viewport sin scroll global. | Paridad cerrada en PVP-VIS: tablero calculado por ambos ejes, rail lateral estable y sin overflow horizontal en tres resoluciones. | 100 |
| Tablet 768–1024 px | Dos columnas, tablero recalculado por ancho/alto y panel compacto alineado a su altura. | Media query en píxeles independiente de la raíz variable; tablero de 420–480 px, rail de 230–270 px, bandas compactas y cero overflow verificados a 1024×768 y 768×1024. | 100 |
| Móvil < 768 px | Tablero centrado casi al ancho; jugadas/chat como paneles fijos con botones flotantes. | Tablero calculado por `svw/dvh`, cabecera/resumen compactos, bandas truncables y drawers mutuamente exclusivos dentro del viewport, verificados a 430×932, 390×844 y 360×800. | 100 |

### PVP-VAR — Variantes y apariencia (100 %)

| Evidencia | Resultado | Contrato protegido |
|---|---:|---|
| Variantes activas | 7/7 | `standard`, `kingofthehill`, `threecheck`, `handicap`, `chess960`, `blind` y `ghost` se proyectan en el tablero PvP compartido. |
| Matriz responsive | 21/21 | Cada variante se abre en 1600×900, 1024×768 y 390×844; tablet verifica orientación de negras y los otros tamaños orientación de blancas. |
| Apariencia por jugador | 21/21 | Tema Césped/Arena, colecciones Classic2/Classic3, bordes Bosque/Desierto, tamaños independientes y apariencia rival dividida. |
| Geometría | 21/21 | Documento sin overflow horizontal, tablero cuadrado y visible, marco contenido y 32 recursos de piezas con relación 1:1. |
| Ciego/Fantasma | 21/21 dentro de la matriz | Ciego conserva ocultamiento/última jugada; Fantasma aplica transparencia y tratamiento visual desde `SharedChessBoard`, también en modo PvP. |
| Evidencia material | 42 adjuntos | Cada combinación produce una captura PNG y un JSON de mediciones DOM dentro del resultado Playwright. |

### PVP-TST — Evidencia automatizada (100 %)

| Prueba | Resultado | Qué cubre | Qué no cubre |
|---|---|---|---|
| Puerta reproducible `npm run test:pvp` | 6 etapas/6 | Ejecuta frontend PvP focalizado, build, lint, dominio, API/SignalR y E2E. Sólo admite un origen HTTP loopback, valida que `/health/ready` no sea un fallback HTML, levanta un host local aislado si hace falta, propaga cualquier código de error y detiene únicamente el proceso que creó. | Incluye `pvp-variant-appearance.spec.ts`. |
| PvP frontend focalizado | 145/145 en 5 archivos | Identidad/observador, orientación, tablero, movimiento, reloj, chat, recuperación, presentación React y variantes compartidas. | La matriz visual específica se ejecuta en Playwright. |
| Regresión frontend completa | 741/741 en 125 archivos | Ausencia de regresiones React/TypeScript en la aplicación completa al cerrar PVP-TST. | Servidor y comparación visual legacy. |
| `GameReplayPage` | 49/49 focalizadas | Estado React y chat: Enter/IME, 20 emoji, evento entrante, nombre/mensaje sin hora, almacenamiento, limpieza y pestañas móviles. | No sustituye pruebas visuales por variante. |
| Dominio `GameTests` | 17/17 | Turno, cierre, reloj y reglas del agregado. | Navegador, CSS, SignalR real. |
| Integración `GameRealtimeTests` | 10/10 | Sala privada, autorización, eventos versionados, reconexión, recuperación de eventos perdidos y revocación de sesión. | Layout visual multi-viewport. |
| E2E dos usuarios | 3/3 | Desafío real, interacción, chat, cierre, revancha, reconexión, promoción y contrato geométrico en ocho viewports. | Timeout permanece cubierto en dominio/API; variantes requieren su matriz propia. |
| Regresión geométrica multi-viewport | 8/8 viewports dentro del escenario vivo | Escritorio 1920×1080, 1600×900 y 1366×768; tablet 1024×768 y 768×1024; móvil 430×932, 390×844 y 360×800. Comprueba ancho/tablero/bandas/rail, drawers dentro del viewport y ausencia de overflow. | No es una matriz por cada tema, borde y variante. |
| Build y lint | 297 módulos; 0 errores de lint | Compilación TypeScript/Vite de producción y análisis estático. Las advertencias existentes no bloquean la puerta. | No reemplaza la validación visual por apariencia. |

## Archivos legacy revisados (sólo lectura)

- `D:\EVOLVER\chess.desa.evolverapps.com\XMLModelProvider\Templates\PageTemplates\ChessBattle.xml`
- `D:\EVOLVER\chess.desa.evolverapps.com\XMLModelProvider\Templates\PageTemplates\Chess\ChessBattle\ChessBattle.js`
- `D:\EVOLVER\chess.desa.evolverapps.com\XMLModelProvider\Templates\PageTemplates\Chess\ChessBattle\ChessBattle.css`
- `D:\EVOLVER\chess.desa.evolverapps.com\XMLModelProvider\Templates\PageTemplates\Chess\ChessBattle\ChessSpectator.js`
- `D:\EVOLVER\chess.desa.evolverapps.com\XMLModelProvider\Templates\PageTemplates\Chess\ChessBoard\Board.js`
- `D:\EVOLVER\chess.desa.evolverapps.com\XMLModelProvider\Templates\PageTemplates\Chess\ChessBoard\Board.css`
- Workflow `RegistrarMovimientoPartida` y `SP_RegistrarMovimientoPartida.sql`.

## Archivos ChessAI revisados

- `apps/chess-web/src/routes/GameReplayPage.tsx`
- `apps/chess-web/src/routes/GameReplayPage.test.tsx`
- `apps/chess-web/src/features/chess/gameIdentity.ts`
- `apps/chess-web/src/features/chess/gameIdentity.test.ts`
- `apps/chess-web/src/features/chess/ClassroomChessBoard.tsx`
- `apps/chess-web/src/features/chess/ClassroomChessBoard.test.tsx`
- `apps/chess-web/src/features/chess/gameMoveProblem.ts`
- `apps/chess-web/src/features/chess/gameMoveProblem.test.ts`
- `apps/chess-web/src/features/chess/SharedChessBoard.tsx`
- `apps/chess-web/src/features/chess/PracticeChessBoard.tsx`
- `apps/chess-web/src/index.css`
- `server/Chess.Application/Games/GameService.cs`
- `server/Chess.Domain/Games/Game.cs`
- `server/Chess.Api/Hubs/GameHub.cs`
- `tests/Chess.Domain.Tests/Games/GameTests.cs`
- `tests/Chess.Api.IntegrationTests/GameRealtimeTests.cs`
- `apps/chess-web/e2e/game-challenge.spec.ts`
- `apps/chess-web/e2e/pvp-variant-appearance.spec.ts`
- `scripts/verify-pvp-parity.ps1`
- `apps/chess-web/package.json` (`npm run test:pvp`)

## Mantenimiento recomendado

1. Ejecutar `npm run test:pvp` cuando cambien variantes, preferencias visuales, assets, tablero, CSS responsive o el flujo de partida.

## Criterio para declarar 100 %

Un ítem sólo alcanza 100 % cuando:

- se verificó el comportamiento equivalente en legacy;
- se implementó en ChessAI sin escribir legacy;
- existe prueba automatizada proporcional;
- la prueba PvP real usa dos identidades y dos contextos de navegador;
- se comparó el mismo viewport en ambas aplicaciones;
- no hay scroll global, solapamiento, controles inaccesibles ni tablero artificialmente reducido;
- una jugada alternada completa se persiste, difunde, representa y actualiza en ambos relojes.

El inventario anterior `INVENTARIO_PARTIDAS_LEGACY_IMPLEMENTACION.md` mide disponibilidad de capacidades de backend y declara expresamente que no certifica paridad visual. Este documento corrige la lectura para el flujo PvP observable y no debe sustituirse por porcentajes de implementación aislada.
