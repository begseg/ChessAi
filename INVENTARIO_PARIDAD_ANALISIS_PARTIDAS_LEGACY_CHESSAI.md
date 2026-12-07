# Inventario de paridad del análisis de partidas — Legacy vs. ChessAI

> Fecha de corte: 2026-12-07 (America/Lima)  
> Alcance: acceso al análisis desde una partida finalizada, tablero de análisis, motor, edición/importación de posiciones, variantes, exportación, juego desde posición y comportamiento responsive.  
> Legacy y sus bases se revisaron exclusivamente en modo lectura. No se modificó ningún archivo ni dato del sistema legacy.

## Resultado ejecutivo

La ruta actual de ChessAI permite abrir una partida o posición, navegar y editar la línea principal y sus subvariantes, ejecutar Stockfish 19 Lite local reutilizable con MultiPV progresivo, WDL, caché y cancelación, girar el tablero, copiar o descargar FEN, exportar PGN completo, configurar una copia visual, importar FEN o PGN y comenzar una partida desde la posición visible conservando su configuración. El espacio de trabajo ya reproduce la composición responsive observada en legacy: tablero principal y panel lateral medido en escritorio/tableta, barra inferior de seis acciones y drawers superpuestos en móvil, y adaptación de poca altura sin perder acciones.

El avance ponderado verificable es **100 %**. Este porcentaje mide comportamiento observable y cobertura, no cantidad de código. **ANL-FLW, ANL-BRD, ANL-POS, ANL-IMP, ANL-MOV, ANL-VAR, ANL-ENG, ANL-EXP, ANL-PLY, ANL-RSP, ANL-ACC y ANL-TST están cerrados al 100 %**: el recorrido autenticado completo y el corpus FEN/PGN protegen el motor, editor, importador, árbol editable, exportador, contrato de juego, presentación responsive y accesibilidad verificados en legacy sin escribir la partida oficial.

### Flujo legacy comprobado en navegador

1. El usuario abre `Mi perfil`.
2. En `Partidas completadas` ve ELO, oponente, resultado, marcador, movimientos, fecha y la acción `Ver`.
3. El visor de partida muestra tablero, jugadas, detalles, navegación Inicio/Anterior/Siguiente/Final y las acciones `Analizar` y `Volver`.
4. `Analizar` abre `Chess/Views.Analysis/{id}` conservando la partida y su línea principal.
5. El análisis carga automáticamente Stockfish, permite navegar jugadas, crear ramas, editar/importar una posición, copiar FEN, exportar PGN, girar el tablero y comenzar una partida desde la posición elegida.

## Evidencia revisada

### Legacy — sólo lectura

- Navegador autenticado: `Chess/Views.GameViewer/1?from=profile&uid=3` y `Chess/Views.Analysis/1`.
- `XMLModelProvider/Templex/Packages/Chess/Views/Analysis/Analysis.Template.html`.
- `XMLModelProvider/Templex/Packages/Chess/Views/Analysis/Analysis.Client.js`.
- `XMLModelProvider/Templex/Packages/Chess/Views/Analysis/Analysis.Styles.css`.

### ChessAI

- `apps/chess-web/src/routes/PositionAnalysisPage.tsx`.
- `apps/chess-web/src/routes/PositionAnalysisPage.test.tsx`.
- `apps/chess-web/e2e/analysis-responsive.spec.ts`.
- `apps/chess-web/e2e/analysis-parity.spec.ts`.
- `apps/chess-web/src/features/chess/SharedChessBoard.tsx`.
- `apps/chess-web/src/features/chess/analysisBoardEditor.ts`.
- `apps/chess-web/src/features/chess/analysisImport.ts`.
- `apps/chess-web/src/features/chess/AnalysisPositionImportDialog.tsx`.
- `apps/chess-web/src/features/chess/analysisMoveTree.ts`.
- `apps/chess-web/src/features/chess/analysisPlay.ts`.
- `apps/chess-web/src/features/chess/AnalysisMoveTreeList.tsx`.
- `apps/chess-web/src/features/chess/chessApi.ts`.
- `apps/chess-web/src/routes/GameReplayPage.tsx`.
- `apps/chess-web/src/routes/BattlePage.tsx`.
- `apps/chess-web/src/index.css`, bloque `legacy-analysis-*`.
- Ruta protegida `/estudios/analizar` en `apps/chess-web/src/app/router.tsx`.

## Matriz ponderada

| Grupo | Alcance | Peso | Avance | Aporte |
|---|---|---:|---:|---:|
| ANL-FLW | Acceso y continuidad del flujo | 12 % | 100 % | 12.00 |
| ANL-BRD | Tablero e interacción | 12 % | 100 % | 12.00 |
| ANL-POS | Configuración visual de posición | 16 % | 100 % | 16.00 |
| ANL-IMP | Importación FEN/PGN | 8 % | 100 % | 8.00 |
| ANL-MOV | Navegación y lista de jugadas | 10 % | 100 % | 10.00 |
| ANL-VAR | Árbol y gestión de variantes | 12 % | 100 % | 12.00 |
| ANL-ENG | Motor Stockfish y evaluación | 12 % | 100 % | 12.00 |
| ANL-EXP | Copia y exportación | 6 % | 100 % | 6.00 |
| ANL-PLY | Jugar desde una posición | 4 % | 100 % | 4.00 |
| ANL-RSP | Presentación y responsive | 5 % | 100 % | 5.00 |
| ANL-ACC | Accesibilidad y teclado | 1 % | 100 % | 1.00 |
| ANL-TST | Pruebas de paridad | 2 % | 100 % | 2.00 |
|  | **Total ponderado** | **100 %** |  | **100.00 %** |

## Inventario detallado

### ANL-FLW — Acceso y continuidad del flujo (100 %)

| ID | Legacy comprobado | ChessAI actual | % | Falta para 100 % |
|---|---|---|---:|---|
| ANL-FLW-01 | Perfil → partidas completadas → Ver. | Perfil y listado completo enlazan al replay persistido; el replay finalizado expone `Analizar` y su panel lateral ofrece `Abrir análisis completo`. | 100 | Cerrado con contrato y pruebas de navegación. |
| ANL-FLW-02 | Visor → Analizar abre la misma partida; Volver regresa al visor. | El vínculo conserva FEN inicial, PGN, ply seleccionado, orientación, título y ruta exacta de retorno. El analizador abre directamente el snapshot solicitado y `Volver` regresa al replay; destinos externos o malformados se rechazan. | 100 | Cerrado con pruebas de ply, retorno y redirección segura. |
| ANL-FLW-03 | La misma superficie recibe partida guardada, FEN, PGN o posición libre. | PvP/replay, práctica contra bot, espectador de torneo, estudios propios/compartidos y entrenamiento usan `buildAnalysisUrl` y la ruta única `/estudios/analizar`; el modo antiguo de práctica redirige al espacio común. | 100 | Cerrado con pruebas focalizadas por origen. |

### ANL-BRD — Tablero e interacción (100 %)

| ID | Legacy comprobado | ChessAI actual | % | Falta para 100 % |
|---|---|---|---:|---|
| ANL-BRD-01 | Tablero central, coordenadas externas, tema/piezas/borde del usuario y barra de evaluación. | El analizador usa `SharedChessBoard`, que resuelve tema, colección/variante/tamaño de piezas, borde y modo de coordenadas desde las preferencias autenticadas; conserva barra de evaluación y geometría fluida. | 100 | Cerrado con el mismo render común usado por los demás tableros. |
| ANL-BRD-02 | Girar tablero y atajos de navegación. | Botón y tecla `F` giran el tablero; ←/→ navegan, Inicio/Fin van a extremos, no se intercepta escritura en campos y Escape cancela la edición. | 100 | Cerrado con regresión React de orientación, navegación y foco. |
| ANL-BRD-03 | En modo libre se colocan, mueven y borran piezas por clic y arrastre. | `Editar posición` abre una copia aislada con paletas blancas/negras; permite colocar por paleta+clic, mover por origen/destino o arrastre, y borrar por doble clic, botón o Supr. Aplicar valida y desprende el análisis del PGN sin escribir la partida oficial. | 100 | Cerrado con unidad del editor y regresión de interacción. |

### ANL-POS — Configuración visual de posición (100 %)

| ID | Legacy comprobado | ChessAI actual | % | Falta para 100 % |
|---|---|---|---:|---|
| ANL-POS-01 | Paletas de piezas blancas/negras y colocación clic/drag. | Paletas accesibles a ambos lados del tablero; colocación por clic y movimiento por clic/arrastre. | 100 | Cerrado como parte de ANL-BRD. |
| ANL-POS-02 | Borrar pieza, limpiar tablero y restaurar posición inicial. | `Borrar pieza`, doble clic y Supr eliminan; `Vaciar` pide confirmación y retira todo; `Inicial` restaura la posición estándar; `Volver` conserva el origen. | 100 | Cerrado con regresiones de confirmación, borrado, vaciado y restauración. |
| ANL-POS-03 | Selección de turno y permisos de enroque K/Q/k/q. | Selector Blancas/Negras y cuatro permisos independientes se serializan en orden canónico dentro del FEN, conservando los demás campos. | 100 | Cerrado con unidades de serialización y regresión React. |
| ANL-POS-04 | Valida reyes, peones en filas extremas, material y consistencia antes de aplicar. | El panel vivo exige un rey por color, rechaza peones en filas extremas, comprueba rey/torre para cada enroque, advierte material ampliado y ejecuta validación legal final. `Aplicar` queda bloqueado mientras existan errores. | 100 | Cerrado con mensajes accionables y pruebas del corpus de errores. |
| ANL-POS-05 | Al editar una partida oficial solicita separar el análisis de su origen. | Para replay, práctica o torneo se muestra la confirmación legacy; cancelar conserva el borrador y continuar crea una raíz local `Posición configurada`, elimina el PGN de esa copia y nunca llama API ni escribe la partida. | 100 | Cerrado con prueba de cancelar/continuar y aislamiento. |

### ANL-IMP — Importación FEN/PGN (100 %)

| ID | Legacy comprobado | ChessAI actual | % | Falta para 100 % |
|---|---|---|---:|---|
| ANL-IMP-01 | Modal con pestaña FEN, validación y aplicación. | Modal dedicado FEN/PGN; valida la posición con mensajes guiados, normaliza el FEN, conserva turno/enroques/captura al paso/contadores y aplica sólo a la copia de análisis. | 100 | Cerrado con errores inline, foco inicial, Escape, trampa y retorno de foco. |
| ANL-IMP-02 | PGN pegado o archivo; interpreta cabeceras `SetUp`, `FEN` y `Variant`. | Acepta texto o `.pgn`; interpreta `FEN` incluso sin `SetUp`, mapea Estándar/Chess960/Crazyhouse/Three-check/Handicap, reconstruye la línea principal desde la raíz correcta y conserva intactos comentarios, NAG y ramas en el PGN original. Crazyhouse no compatible se rechaza sin importación parcial. | 100 | Cerrado con corpus de cabeceras, ramas anidadas, archivo y error seguro. |
| ANL-IMP-03 | Modal contenido por viewport con scroll interno en poca altura. | El diálogo limita ancho/alto al viewport, desplaza sólo su contenido, mantiene cabecera/pie y acciones visibles, bloquea el scroll de fondo y adapta controles en móvil/poca altura. | 100 | Cerrado con reglas responsive y regresiones del ciclo del diálogo. |

### ANL-MOV — Navegación y lista de jugadas (100 %)

| ID | Legacy comprobado | ChessAI actual | % | Falta para 100 % |
|---|---|---|---:|---|
| ANL-MOV-01 | Inicio, anterior, siguiente y final. | Los cuatro controles recorren el árbol activo: Inicio vuelve a raíz, Anterior al padre, Siguiente al primer hijo y Final al último nodo de esa línea. ←/→/Inicio/Fin ejecutan lo mismo; ↑/↓ cambian entre variantes hermanas y devuelven el foco al nodo. | 100 | Cerrado con botones, teclado, estados deshabilitados y foco. |
| ANL-MOV-02 | Clic sobre cualquier jugada actualiza tablero, evaluación y línea activa. | Cada nodo restaura su FEN, invalida evaluación anterior, dispara el análisis del nuevo tablero, marca `aria-current`, resalta la ruta activa y se desplaza suavemente al elemento seleccionado. | 100 | Cerrado con selección, motor, foco y scroll sincronizados. |
| ANL-MOV-03 | La lista representa principal y subvariantes con jerarquía visual. | El PGN se transforma en un árbol de posiciones; línea principal y ramas anidadas conservan SAN, FEN, comentarios y NAG. Las ramas usan sangría, bloque y estilo de variación equivalentes a legacy, sin aplanarse dentro de la principal. | 100 | Cerrado para representación/navegación; mutaciones de ramas continúan exclusivamente en ANL-VAR. |

### ANL-VAR — Árbol y gestión de variantes (100 %)

| ID | Legacy comprobado | ChessAI actual | % | Falta para 100 % |
|---|---|---|---:|---|
| ANL-VAR-01 | Mover una pieza desde un ply anterior crea una variante. | El tablero de análisis acepta selección por dos clics y arrastre desde el nodo visible; valida legalidad, resuelve promociones en un diálogo central y añade o reutiliza el hijo por posición resultante. La mutación ocurre sobre una copia local aislada. | 100 | Cerrado con árbol inmutable, SAN/FEN por nodo, promociones y prueba desde un ply histórico. |
| ANL-VAR-02 | Acción `Agregar variante` desde botón o menú contextual. | La barra de gestión y el menú contextual de cada jugada vuelven al padre y muestran una guía para realizar la alternativa. El menú se abre con clic secundario, botón táctil o `Shift+F10`, se cierra con Escape/clic exterior y usa semántica `menu/menuitem`. | 100 | Cerrado para mouse, teclado y táctil. |
| ANL-VAR-03 | `Promover a principal` reordena la rama. | La promoción reordena determinísticamente el nodo seleccionado en cada ancestro, conserva las demás ramas, vuelve a renderizar árbol/tablero y regenera el PGN local con cabeceras, comentarios y NAG. | 100 | Cerrado con promoción multinivel y serialización probadas. |
| ANL-VAR-04 | `Eliminar rama` confirma y conserva un nodo válido. | La eliminación exige confirmación, retira el subárbol completo, devuelve selección/FEN al padre y restaura el foco en el nodo válido o en la raíz del árbol. Nunca modifica la partida oficial. | 100 | Cerrado con confirmación, retorno, foco e inmutabilidad probados. |

### ANL-ENG — Motor Stockfish y evaluación (100 %)

| ID | Legacy comprobado | ChessAI actual | % | Falta para 100 % |
|---|---|---|---:|---|
| ANL-ENG-01 | Stockfish inicia automáticamente al cambiar la posición. | El análisis se inicia tras 350 ms; cada cambio de nodo invalida el request anterior, aborta la búsqueda activa, descarta callbacks atrasados y reinicia el worker sólo cuando es necesario. | 100 | Cerrado con `AbortSignal`, id de request y regresión de cancelación/reinicio. |
| ANL-ENG-02 | MultiPV y líneas progresivas con SAN, evaluación y profundidad. | MultiPV 1–5 publica resultados parciales y finales con SAN, PV, profundidad/seldepth, nodos, nps, mate y WDL. El panel muestra progreso, barra WDL y detalle por candidata. | 100 | Cerrado con parsing UCI y pruebas de perspectiva/progreso. |
| ANL-ENG-03 | Worker reutilizable, caché por posición, cancelación y fallback. | Una instancia compartida reutiliza el worker; caché LRU acotada a 32 claves por variante/FEN/MultiPV; cancelación limpia timeout/listener/worker. Si Stockfish falla, se informa y entrega una evaluación material local determinista sin simular profundidad de motor. | 100 | Cerrado con pruebas de reutilización, cache hit, aborto, reinicio y fallback. |
| ANL-ENG-04 | Barra desde perspectiva de blancas, mate, terminales y motor no disponible. | Evaluación, mate y WDL se normalizan siempre a perspectiva de blancas. Jaque mate, ahogado, material insuficiente y tablas se resuelven localmente sin iniciar worker; el fallback queda visible como diagnóstico. | 100 | Cerrado con corpus terminal y prueba de turno negro. |
| ANL-ENG-05 | Una línea del motor puede abrirse como posición candidata sin romper la partida. | `Ver posición` abre una vista previa aislada, bloquea edición accidental y ofrece `Volver al nodo`; `Añadir variante` inserta la candidata legal en el árbol/PGN local editable sin modificar la partida oficial. | 100 | Cerrado con regresión de vista previa, retorno e integración de variante. |

### ANL-EXP — Copia y exportación (100 %)

| ID | Legacy comprobado | ChessAI actual | % | Falta para 100 % |
|---|---|---|---:|---|
| ANL-EXP-01 | Copiar FEN de la posición visible. | `Copiar FEN` usa Clipboard API y, si falta permiso o soporte, un textarea oculto con selección local; restaura el foco, informa éxito/error mediante `role=status` y mantiene `Exportar FEN` como descarga alternativa. | 100 | Cerrado con pruebas de portapapeles ausente y permiso rechazado. |
| ANL-EXP-02 | Exportar PGN con cabeceras, FEN inicial, variante y árbol. | El generador reconstruye las siete cabeceras obligatorias, conserva metadatos extra, escapa valores, determina resultado terminal y serializa línea principal, subvariantes anidadas, comentarios y NAG desde el árbol actual. Incluye `SetUp/FEN` para raíces personalizadas y `Variant` para reglas no estándar. | 100 | Cerrado con pruebas de cabeceras, anotaciones, ramas y resultado. |
| ANL-EXP-03 | Exportar una posición libre válida como PGN de posición. | Toda posición sin jugadas se exporta explícitamente con `SetUp "1"`, `FEN`, variante cuando corresponde y resultado `*`, incluso si visualmente coincide con el tablero inicial. La descarga usa MIME PGN y confirma su finalización de forma accesible. | 100 | Cerrado con prueba de posición libre, turno, contadores y variante Handicap. |

### ANL-PLY — Jugar desde una posición (100 %)

| ID | Legacy comprobado | ChessAI actual | % | Falta para 100 % |
|---|---|---|---:|---|
| ANL-PLY-01 | Botón `Jugar una partida` desde la posición actual. | La acción principal transfiere el FEN visible completo y la variante al creador. Una posición personalizada se preselecciona como Hándicap —única variante autorizada por el servidor para FEN arbitrario— y conserva la variante de origen como contexto. | 100 | Cerrado con contrato tipado y regresión de navegación. |
| ANL-PLY-02 | La partida nueva conserva la configuración válida de la posición. | El creador conserva piezas, turno, enroques, captura al paso y contadores; desafío directo y práctica contra bot reciben el FEN exacto. `Volver` restaura la URL completa del análisis y rechaza destinos externos. | 100 | Cerrado con pruebas de ida, request de desafío y retorno seguro. |

### ANL-RSP — Presentación y responsive (100 %)

| ID | Legacy comprobado | ChessAI actual | % | Falta para 100 % |
|---|---|---|---:|---|
| ANL-RSP-01 | Escritorio: tablero/evaluación a la izquierda; análisis compacto arriba y jugadas debajo en un lateral del alto del tablero. | El workspace calcula el tablero por ancho y alto disponibles, mantiene la barra de evaluación pegada a su izquierda y alinea un lateral fluido con exactamente el mismo alto útil. Stockfish ocupa la franja superior compacta, Jugadas consume el espacio restante y los controles se distribuyen bajo el tablero como en legacy. En tableta reduce panel, separaciones y controles sin desbordar horizontalmente. | 100 | Cerrado con medición automatizada de tamaño, alineación, orden vertical y overflow. |
| ANL-RSP-02 | Móvil: barra inferior con Análisis, Jugadas, Jugar, PGN, FEN y Posición; paneles superpuestos cerrables. | La barra fija conserva las seis acciones exactas. Análisis y Jugadas abren drawers por encima de la barra con backdrop, scroll interno, cierre explícito/Escape, estado activo, bloqueo y restauración del scroll de fondo; las demás acciones ejecutan su contrato existente. | 100 | Cerrado con pruebas React y Playwright en 390×844. |
| ANL-RSP-03 | Pantallas de poca altura adaptan editor e importación sin cortar acciones. | Editor, importador, barra móvil y drawers limitan su alto al viewport, desplazan contenido interno y conservan cabecera, pie y acciones en escritorio, móvil y 390×600. | 100 | Cerrado con prueba de viewport de poca altura. |
| ANL-RSP-04 | El editor de posición usa dos columnas en escritorio y una en móvil. | Tablero/paletas son fluidos; herramientas, turno, enroques, validación y pie pasan a una columna en móvil sin ocultar acciones. | 100 | Cerrado para el editor ANL-POS. |

### ANL-ACC — Accesibilidad y teclado (100 %)

| ID | Estado | % | Falta para 100 % |
|---|---|---:|---|
| ANL-ACC-01 | El workspace usa regiones y controles semánticos; evaluación `meter`, navegación `nav`, gestión de variantes `toolbar`, estado del motor localizado y árbol con foco itinerante. Importador, promoción y drawers usan `role=dialog`, nombre/descripción, foco inicial y atrapado, Escape, bloqueo de scroll y retorno al disparador. Los menús de variantes abren con clic secundario/teclado, recorren opciones habilitadas con flechas/Inicio/Fin y devuelven foco al origen. | 100 | Cerrado con regresiones React y Playwright en escritorio, móvil y poca altura. |
| ANL-ACC-02 | Inicio/Fin, flechas y F operan sin mouse; Escape y Supr gobiernan el editor, sin secuestrar teclas dentro de campos. | 100 | Cerrado con pruebas de teclado y foco. |

### ANL-TST — Pruebas de paridad (100 %)

| ID | Estado | % | Falta para 100 % |
|---|---|---:|---|
| ANL-TST-01 | Veinticuatro pruebas de página, tres del contrato de juego, doce del motor, cinco del exportador, tres del diálogo y dieciocho unidades de editor/importación/árbol cubren MultiPV, WDL, caché, aborto, fallback, terminales, replay, teclado, copia FEN, cabeceras PGN, posiciones libres, transferencia exacta al creador, variantes/anotaciones exportadas, archivo PGN, candidatas del motor, creación por tablero, promoción, eliminación, serialización, menús accesibles, drawers, bloqueo de scroll, errores y separación confirmada. Dos recorridos Playwright adicionales verifican geometría de escritorio, barra/drawers móviles y poca altura. | 100 | Cerrado con regresión funcional, accesible y responsive. |
| ANL-TST-02 | Playwright recorre una sesión autenticada desde Perfil y una partida finalizada hasta el visor y el análisis; comprueba ELO/resultado, nodo visible, creación, eliminación y promoción de variantes, descarga PGN, transferencia FEN exacta al creador y retorno. Un segundo caso importa un corpus FEN/PGN con raíz personalizada, turno, contadores y variante, y rechaza FEN inválido sin perder el diálogo. La auditoría de transporte exige cero mutaciones sobre `/games/*` y conserva el PGN oficial intacto. | 100 | Cerrado con puerta E2E integral y corpus determinista. |

## Reglas funcionales que deben conservarse

1. Analizar una partida nunca modifica la partida oficial ni su PGN persistido.
2. Cambiar de ply cancela o invalida resultados atrasados del motor.
3. Una rama sólo nace desde el nodo visible; no se mezcla con la línea principal hasta promoverla.
4. Una posición inválida no se analiza, exporta ni usa para crear una partida.
5. Las variantes especiales deben conservar `Variant`, FEN y reglas compatibles.
6. El análisis funciona sin depender de una API externa de Stockfish.
7. La barra de evaluación mantiene una perspectiva única y explícita.
8. En móvil, el tablero sigue siendo la superficie principal; paneles y acciones no lo reducen innecesariamente.

## Estado de implementación

Todos los grupos ANL están cerrados al 100 %. No quedan brechas funcionales o de prueba dentro del alcance inventariado.

## Definición de 100 %

El criterio se encuentra satisfecho: un usuario autenticado puede repetir en ChessAI el recorrido observado en legacy —abrir una partida terminada, analizarla, navegar, crear/promover/eliminar variantes, configurar o importar una posición, recibir evaluación, exportar y jugar desde esa posición— con adaptación de escritorio, tablet, móvil y poca altura. El flujo queda protegido por pruebas React y Playwright; la semejanza visual aislada o la presencia de botones sin comportamiento nunca se contabilizó como paridad.
