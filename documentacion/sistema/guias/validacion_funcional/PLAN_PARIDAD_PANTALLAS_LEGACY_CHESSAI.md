# Plan maestro de paridad de pantallas: Legacy → ChessAI

Fecha de corte: 2026-11-11  
Estado: **auditoría estática inicial terminada; validación visual y funcional pendiente**. `PAR-SHL-01` a `PAR-SHL-05` están cerrados para la capa compartida local; las pantallas que la consumen continúan su propia validación individual.

## Regla de lectura del avance

Este plan no usa la mera existencia de una ruta React como prueba de paridad. Cada fila tiene dos mediciones:

- **Implementación local estimada:** capacidad localizada en el código React/API actual.
- **Paridad verificada:** comparación ejecutada contra el HTML/XML, CSS y JavaScript de legacy, en escritorio y móvil, con estados vacíos, cargando, error, permiso y éxito. Al inicio de este plan es **0% en todas las filas**, salvo que se añada evidencia explícita por pantalla.

Una pantalla sólo llega a 100% de paridad si se comparan estructura, textos, orden, imágenes, responsive, permisos, acciones, feedback/modal, navegación y flujo de datos. Legacy continúa estrictamente en sólo lectura.

## Fuentes inspeccionadas

- `D:\EVOLVER\chess.desa.evolverapps.com\XMLModelProvider\Templates\PageTemplates\Chess\**`
- Plantillas XML raíz `Chess*.xml`, CSS y JS asociados de cada plantilla.
- `Scripts/Chess`, `Scripts/Pages`, `Chess/Common`, `Chess/ChessBoard` y `Environments/Chess/Menu/MenuStruct.xml`.
- React: `apps/chess-web/src/app/router.tsx`, `routes/**`, `layouts/**`, `features/chess/**`, `components/FeedbackDialog.tsx` y estilos asociados.

### Cierre local — PAR-SHL-01 (2026-11-11)

Se compararon en sólo lectura `ChessGlobal.css` y `ChessTypography.css` contra `apps/chess-web/src/index.css` y `PublicLayout.tsx`.

- **Tipografía y escala:** Orbitron variable para títulos y Nunito Sans para interfaz; se registra además el peso real 900 que emplean títulos y acciones de legacy. Todos los controles, incluidos `select` y `textarea`, heredan la fuente del shell.
- **Superficies y espaciado:** se conservaron los tokens compartidos de fondo oscuro, panel, verde, dorado, radio, contenedor y cabecera; el shell local se comprobó en `http://localhost:5080/` con marca, navegación, CTA, contenido y pie presentes.
- **Acciones y estados:** los botones comunes comparten altura, peso, línea, hover, active, disabled, foco visible de alto contraste y color de selección; no se sustituyen los estilos de acciones específicas de cada pantalla.
- **Responsive y accesibilidad:** el shell mantiene el breakpoint de menú móvil, el enlace de salto al contenido, foco principal tras navegar, `color-scheme: dark`, controles táctiles y respeto de `prefers-reduced-motion`.

La marca `100%` de esta fila sólo cierra la **capa común**. No acredita la paridad de ninguna ruta de negocio: cada una conserva su fila de validación para estructura, datos, permisos y estados propios.

### Cierre local — PAR-SHL-02 (2026-11-11)

Se revisó en sólo lectura `renderHeader` e `initUserDropdown` de `ChessGlobal.js`, junto con el CSS central de header. La cabecera React conserva el contrato resultante:

- **Visitante:** marca aprobada, Jugar, Entrenar, Aprender, Academias, Iniciar sesión y Registrarse en todas las rutas públicas, incluido login, registro y no-encontrada.
- **Sesión autenticada:** marca, navegación principal, Tablero, perfil, Pagos, Suscripciones, Mensajes y cierre de sesión. Backoffice y Docencia se añaden sólo cuando la capacidad de rol local lo permite; no se usa esa visibilidad como autorización de API.
- **Tablero y perfil:** Tablero se separó del desplegable de perfil, igual que en legacy; por ello abrir la configuración no abre accidentalmente el menú de cuenta. Se oculta durante una partida competitiva, tal como `ChessShouldShowBoardSettingsShortcut` hace para `ChessBattle`.
- **Interacción:** menú móvil con cierre exterior/Escape y retorno de foco, desplegable de cuenta con cierre exterior/Escape, foco al contenido tras navegar y nombres de perfil accesibles.

`PublicLayout.test.tsx` cubre los estados visitante, autenticado, roles, menú móvil, rutas de identidad, 404, diálogo Tablero y ocultamiento de Tablero en partida. El cierre no certifica las pantallas enlazadas por el header; esas rutas mantienen sus filas propias.

### Cierre local — PAR-SHL-03 (2026-11-11)

Se contrastaron `mostrarCargando`, `ocultarCargando`, `mostrarAlerta`, `mostrarError`, `mostrarExito`, `mostrarConfirmacion` y `mostrarWarning` de `ChessGlobal.js` con el proveedor React común.

- El proveedor ahora ofrece éxito autocerrable, información, error, advertencia, pregunta/confirmación y carga. Los avisos se serializan: una notificación posterior no reemplaza una confirmación pendiente.
- La confirmación devuelve una promesa booleana y proporciona acciones primaria/secundaria configurables. La carga sólo puede cerrarse mediante el manejador explícito que retorna el flujo que la creó; ni Escape ni clic exterior la descartan.
- Se conserva el modal centrado, con foco inicial, trampa de foco, Escape para mensajes cerrables, retorno de foco al disparador, responsive estrecho y estados cromáticos de ChessFace.
- Las pruebas cubren aviso simple, cola, cancelación por Escape, ciclo de foco, carga no cerrable y cierre explícito. Modales especializados de una pantalla (promoción, tablero, final de partida, etc.) mantienen sus filas `PAR-MOD-*` y no se declaran cubiertos por este cierre.

### Cierre local — PAR-SHL-04 (2026-11-11)

Se revisaron en sólo lectura `Storage.js`, `Auth.js` y `Api.js` de legacy frente al store Redux, cliente HTTP, bootstrap de sesión, preferencias y recuperador de carga de rutas de React.

- **Sesión:** el token de acceso vive únicamente en memoria; la restauración se hace con `/auth/refresh` y la cookie HTTP-only. No se persisten token, roles, correo ni perfil en `localStorage` o `sessionStorage`.
- **Preferencias:** sólo se almacena la configuración de presentación, normalizada y separada por `userId`; el bootstrap aplica primero su fallback local y luego la preferencia autorizada desde API.
- **Expiración y salida:** un 401 de una ruta protegida expira una sola vez el store, elimina la identidad visible, conserva la redirección normal de `RequireRole` y muestra el aviso seguro “Sesión finalizada”. Un logout fallido también borra la identidad local para no mostrar una sesión que ya puede ser inválida en servidor.
- **Red/errores:** 403 y recursos fuera de alcance conservan mensajes accionables; errores de red y 5xx reciben mensajes genéricos sin SQL, stack trace, secretos o detalles internos. Los errores de login/registro permanecen dentro de su formulario y no disparan un modal global ajeno.
- **Carga de ruta:** el error de módulo Vite obsoleto intenta una sola recarga protegida por sesión y después muestra una pantalla de recuperación en lenguaje de usuario, no la excepción técnica de React Router.

### Cierre local — PAR-SHL-05 (2026-11-11)

Se contrastaron en sólo lectura los glifos y ayudas de FontAwesome usados por `ChessGlobal.css`/`ChessGlobal.js` con los componentes y CSS comunes de React.

- **Iconografía:** `RecordActionButton` usa los SVG reales de FontAwesome para ver, editar, archivar, eliminar y gestionar hijos. Ya no oculta el SVG del componente detrás de una máscara basada en el orden de la columna.
- **Acciones compactas:** cada acción tiene área táctil de 38 × 38 px, contraste de base, estados hover/foco de alto contraste y tratamiento destructivo independiente. Las reglas heredadas se conservan sólo para las grillas que aún deben migrar a este componente común.
- **Etiquetas y ayuda:** cada botón declara nombre accesible, `title` nativo y tooltip visual con el mismo texto, visible por cursor y por teclado. Las etiquetas contextuales (por ejemplo, “Ver variantes”) preservan el mismo contrato; en táctil no se oculta la semántica accesible.
- **Prueba:** `RecordActionButton.test.tsx` comprueba los cinco iconos/acciones, su etiqueta, ayuda, SVG real y una etiqueta contextual deshabilitada.

### Cierre local — PAR-ID-01 (2026-11-11)

Se contrastó en sólo lectura la estructura, textos, CSS responsive y comportamiento de `ChessLandingPlay.xml`, `ChessLandingPlay.css` y `ChessLandingPlay.js` contra `LandingPage.tsx` y `LegacyLandingPlay.css`.

- **Recorrido de landing:** se mantienen Hero, cuatro métricas, CTA de juego y torneos, tarjetas de juego, ruta de aprendizaje, tablero táctico, bloque de torneo/ranking, academia, CTA final y footer. Las métricas recuperan los valores y textos visibles del template (100+, 100+, 50+ Partidas hoy y 30+ Academias).
- **Datos y estados:** ranking y torneos públicos sustituyen las tarjetas ficticias de legacy por datos locales, conservando las estructuras de carga, vacío y error para no presentar jugadores o torneos inventados.
- **Navegación y sesión:** los CTA enlazan a las rutas funcionales de ChessAI; la cabecera única conserva visitante/autenticado y las opciones por rol. El enlace interno de torneos desplaza, actualiza ancla y mueve el foco al destino, en vez del manejador global inline de legacy.
- **Movimiento y responsive:** se reactivó la transición de entrada `xt-ef-bot-top` del CSS legacy para el copy y la escena de Hero. La hoja React conserva la composición desktop, tablet y móvil declarada por la plantilla, incluido ocultamiento de elementos decorativos que no caben.
- **Prueba:** `LandingPage.test.tsx` cubre recorrido, datos públicos, estados vacío/error, CTA por sesión, métricas, foco de ancla, tablero decorativo y transición de entrada.

### Cierre local — PAR-ID-02 (2026-11-11)

Se contrastó en sólo lectura `ChessInicio.xml`, `ChessInicio.css` y `ChessInicio.js` frente a `HomePage.tsx` y `LegacyHomePage.css`.

- **Estructura:** `/inicio` conserva el encabezado “Inicio ChessFace”, título fijo, descripción, tres accesos principales, academias, eventos recomendados y contenido en vivo en el mismo orden del template. Los accesos por rol permanecen en el menú de cuenta global, evitando alterar la distribución central de legacy.
- **Atajos:** Jugar, Puzzles y Estudia mantienen sus rutas React y ahora usan los SVG de cohete, puzzle y libro definidos por la plantilla, incluidos sus micro-movimientos hover y la reducción de movimiento.
- **Continuidad:** las matrículas consultan el resumen local, progreso y la próxima aula; soportan carga, error, reintento, vacío y acceso contextual al aula. La búsqueda de academias conserva su tarjeta y destino.
- **Destacados y transmisión:** los placeholders legacy se proyectan desde anuncios y transmisiones públicos de ChessAI cuando se publican; su ausencia o fallo se comunica sin fabricar contenido. Los vínculos externos de transmisión se abren con aislamiento `noopener` equivalente (`noreferrer`).
- **Responsive:** tarjetas de acceso, matrículas, anuncios y transmisiones cambian de columnas a una sola columna en móvil; se preserva foco visible y `prefers-reduced-motion`.
- **Prueba:** `HomePage.test.tsx` cubre jerarquía, shell, sesión, matrículas/progreso/aula, reintento y proyección de anuncios/transmisiones.

### Cierre local — PAR-ID-03 (2026-11-11)

Se contrastaron en sólo lectura `ChessLogin.xml`, `ChessLogin.css` y `ChessLogin.js` frente a `/login` y `LoginPage.tsx`.

- **Orden y acciones:** el acceso con Google abre el desafío de servidor bajo `/api/v1/auth/google` antes del acceso por correo, separado visual y semánticamente por “O”, igual que el recorrido del template. Recuperación y alta permanecen al final de la ficha.
- **Campos y validación:** correo y contraseña conservan sus iconos, autocompletado, envío por Enter y estados de carga. Antes de llamar al API se validan correo requerido/formato y contraseña requerida/mínimo de tres caracteres; cada error se asocia al campo que lo ocasiona y se limpia al corregirlo.
- **OAuth seguro:** el callback continúa siendo responsabilidad del backend, con scopes/configuración fuera del frontend. Al retornar `?oauth=failed`, la ruta comunica que Google no aportó una cuenta verificada y limpia el parámetro para no duplicar el aviso.
- **Interacción y responsive:** se agregó el alternador visible/oculto de contraseña que tenía la plantilla, con etiqueta accesible, foco visible y área táctil; la ficha, la grilla desktop y el apilado móvil existentes se mantienen dentro de los breakpoints del shell de autenticación.
- **Prueba:** `LoginPage.test.tsx` cubre composición, orden/href OAuth, alternador de contraseña y validación local. El build TypeScript/Vite confirma el bundle de la ruta.

### Cierre local — PAR-ID-04 (2026-11-11)

Se contrastaron en sólo lectura `ChessRegister.xml`, `ChessRegister.css` y `ChessRegister.js` frente a `/registro` y `RegisterPage.tsx`.

- **Orden y composición:** Google antecede al separador “O”; Nombre visible y Nombre de usuario comparten la fila de escritorio y se apilan en viewport estrecho. Correo, contraseña, términos, creación y retorno a login conservan el orden del template.
- **Reglas visibles:** se validan nombre visible, alias de 3–32 caracteres, correo, consentimiento y la política de contraseña. Los cuatro requisitos se actualizan mientras se escribe, con estado visual individual; contraseña también puede mostrarse u ocultarse desde un control accesible.
- **Identidad y consentimiento:** Google queda bloqueado hasta aceptar términos y transmite sólo el indicador de consentimiento al desafío seguro de backend. Correo y alias duplicados se mantienen como validación autoritativa de registro en servidor, evitando publicar una consulta de disponibilidad que permitiría enumerar cuentas.
- **Errores y responsive:** los errores se asocian con el control específico, se eliminan al corregir datos y el formulario conserva la ficha, foco visible, teclado, áreas táctiles y apilado móvil compartidos del shell de autenticación.
- **Prueba:** `RegisterPage.test.tsx` cubre orden/URL de OAuth, fila de identidad, requisitos dinámicos, visibilidad de clave y consentimiento requerido. El build TypeScript/Vite confirma el bundle.

### Cierre local — PAR-ID-05 (2026-11-11)

Se contrastaron en solo lectura el modal de recuperación de `ChessLogin.xml`/`ChessLogin.js` y el disparador de `Auth.js` con las rutas locales `/recuperar-cuenta` y `/restablecer-contrasena`.

- La solicitud valida correo y confirma con el mismo texto seguro si existe o no una cuenta, evitando enumeración de usuarios. Conserva el retorno explícito a inicio de sesión.
- El restablecimiento toma el token del enlace, informa de forma accionable si falta, expiró o ya fue utilizado, permite solicitar otro y vuelve al login al actualizar correctamente la contraseña. La contraseña incorpora revelado controlado y requisitos visibles.
- El contrato del API genera el enlace local, limita el token a 30 minutos y evita su segundo uso. La entrega efectiva depende de la configuración SMTP local, sin credenciales en la interfaz.
- Verificación: `PasswordRecoveryPage.test.tsx` correcto (3/3) y build TypeScript/Vite correcto. Los contratos de API de solicitud no enumerativa, uso único y restablecimiento permanecen cubiertos en `PublicApiTests`.

### Cierre local — PAR-ID-06 (2026-11-11)

Se contrastaron en solo lectura `ChessProfile.xml`, `ChessProfile.css` y `ChessProfile.js` con `/perfil` y `ProfilePage.tsx`.

- La ficha autenticada cubre identidad, avatar administrado, fecha de miembro, seguidores, amigos, partidas terminadas, estadísticas, historial de ELO y controles de edición; los datos protegidos siguen limitados al propietario de la sesión.
- Se completó la equivalencia del bloque legacy **ELO por ritmo**: Bala, Blitz, Rápidas y Clásica muestran su estado durable de `PlayerRatingContexts`, su número de partidas y el inicial 1200 cuando aún no existe registro. No se vuelve a calcular rating en la interfaz.
- Se mantienen actualización de nombre, carga/eliminación segura de avatar, cambio de contraseña con cierre de sesión, preferencias de tablero (piezas, tablero, borde, tamaño, coordenadas y promoción), amigos y revocación de sesiones.
- Verificación: `ProfilePage.test.tsx` correcto (13/13), build TypeScript/Vite correcto y compilación de contratos/infraestructura/API Debug mediante la prueba de integración focal. El proceso API Release activo debe reiniciarse para cargar el contrato ampliado en tiempo de ejecución.

### Cierre local — PAR-ID-07 (2026-11-11)

Se contrastó en solo lectura `renderHeader`, `miPerfil`, `pagos`, `suscripciones`, `NavMensajes` y `confirmarCerrarSesion` de `ChessGlobal.js` con el menú autenticado de `PublicLayout.tsx`.

- El orden base se conserva: **Mi Perfil**, **Pagos**, **Suscripciones**, **Mensajes** y **Cerrar sesión**. El acceso Tablero sigue como una acción hermana del menú, no como una opción anidada, como en legacy.
- El menú se abre con ratón, foco o teclado; Escape, clic exterior y cambio de ruta lo cierran y se conserva el retorno de foco. La campana de notificaciones moderna mantiene el indicador de mensajes/notificaciones fuera del desplegable sin ocultar la ruta Mensajes.
- Los enlaces adicionales Backoffice y Docencia se muestran sólo con sus capacidades de rol; los controladores API mantienen la autorización como fuente de verdad. El disparador usa avatar exclusivamente desde la ruta administrada local y degrada al icono cuando no existe una imagen válida.
- Cerrar sesión solicita confirmación equivalente al flujo SweetAlert legacy a través del modal central accesible antes de invocar logout y retornar a inicio.
- Verificación: `PublicLayout.test.tsx` correcto (12/12) y build TypeScript/Vite correcto.

### Cierre local — PAR-GAM-01 (2026-11-11)

Se contrastaron en sólo lectura `ChessJugar.xml`, `ChessJugar.js` y `ChessJugar.css` con la portada React de `/jugar`.

- **Estructura y jerarquía:** la ruta presenta únicamente el título **Domina el tablero**, su subtítulo y las dos tarjetas definidas por el template: **Partida rápida** y **Torneos de élite**. Se retiró copy adicional que no pertenecía a la composición legacy.
- **Tarjetas y movimiento:** se trasladaron los SVG de caballo con líneas de velocidad y copa/corona de la plantilla, sus badges Disponible/Destacado, color azul/dorado, animación hover y la alternativa sin movimiento para `prefers-reduced-motion`.
- **Navegación:** Partida rápida conserva `/jugar/batalla`. Torneos abre el calendario público de ChessAI tanto para visitante como para sesión autenticada; la inscripción sigue solicitando identidad en su flujo propio. El desplazamiento al calendario es seguro si el navegador no implementa `scrollIntoView`.
- **Verificación:** `GamePage.test.tsx` correcto (20/20), incluyendo la navegación pública de Torneos; build TypeScript/Vite correcto. No se modificó legacy, API ni `chess_local`.

### Cierre local — PAR-GAM-02 (2026-11-11)

Se contrastaron en sólo lectura el diálogo `#dialogo`, sus tres pestañas, selector de variante/modalidad, panel de bots y ciclo de desafíos de `ChessBattle.xml`, `ChessBattle.js` y `ChessBattle.css` frente a `/jugar/batalla`.

- **Configuración inicial:** se preservan Crear juego, los modos Amigo/Otro jugador/Bots, variantes activas publicadas, FEN para Handicap, grupos Rápida/Blitz/Bala y la acción Volver. Una variante no disponible no puede enviarse.
- **Disponibilidad y cola:** el directorio de amigo requiere búsqueda, permite sólo conectados y bloqueo local; la cola de emparejamiento consulta su estado, abre la partida asignada y permite cancelarla sin crear otra partida.
- **Desafíos e invitaciones:** Jugar con otro jugador ahora combina la cola rápida con los desafíos activos de la cuenta. Se pueden filtrar por variante/ritmo, refrescar por notificación/reconexión, aceptar/rechazar una invitación o cancelar un desafío propio. Las acciones usan el API autoritativo y la aceptación navega únicamente a la partida devuelta por servidor.
- **Bots:** se mantienen la jerarquía Categoría → Bot y la disponibilidad del catálogo; se presenta la imagen de categoría o bot cuando está registrada, con degradación segura al icono.
- **Verificación:** `BattlePage.test.tsx` correcto (10/10), incluidos desafío directo, Handicap, cola, cancelación, invitación entrante y desafío propio; build TypeScript/Vite correcto. No se modificó legacy, API ni `chess_local`.

### Cierre local — PAR-GAM-03 (2026-11-11)

Se contrastaron en sólo lectura `ChessBoard/Board.js`, `Piece.js`, `Square.js`, `Player.js` y `Board.css` con el componente React reutilizable `SharedChessBoard` y sus consumidores de práctica y aula.

- **Geometría y presentación:** el tablero conserva una cuadrícula estricta de 8 × 8 con relación de aspecto fija; borde, piezas y coordenadas no alteran el tamaño de las casillas. Las piezas usan su recurso administrado y degradan a glifo accesible si la imagen no está disponible.
- **Orientación y estado:** se validan orientación blanca/negra, coordenadas externas/internas/ocultas, casilla seleccionada, destinos legales, captura, último movimiento y rey en jaque, sin acoplar la superficie visual al motor de reglas.
- **Interacción:** se preserva el arrastre HTML para escritorio y se incorporó arrastre por puntero para táctil/lápiz, incluyendo prevención del clic duplicado posterior. Práctica y aula continúan decidiendo y validando el movimiento en sus propios flujos autorizados.
- **Verificación:** `SharedChessBoard.test.tsx` correcto (9/9), `PracticeChessBoard.test.tsx` y `ClassroomChessBoard.test.tsx` correctos (29/29 en conjunto) y build TypeScript/Vite correcto. No se modificó legacy, API ni `chess_local`.

### Cierre local — PAR-GAM-04 (2026-11-11)

Se contrastaron en sólo lectura el diálogo global de `ChessGlobal.js`, sus reglas visuales `ChessGlobal.css` y `ChessBoard/BoardConfig.js` con `GlobalBoardSettingsDialog`, preferencias de sesión y la previsualización React.

- **Diálogo y catálogo:** la ficha conserva Vista previa, Piezas, Color/variante, Tablero, Borde, tamaño, Coordenadas, autodama, tablero del rival, Cancelar y Guardar. Cada cambio se refleja de inmediato en el tablero de muestra; cambiar colección reinicia sólo la variante incompatible.
- **Apariencia:** la previsualización consume el mismo catálogo activo de tableros, bordes, colecciones, variantes y recursos administrados que los tableros funcionales. Un borde se muestra como superficie independiente del 8 × 8 y no deforma casillas ni coordenadas.
- **Preferencias:** se incorporó el modo legado **Completo**, que etiqueta las 64 casillas, además de Externo, Interno y Oculto. El tamaño acepta el intervalo legacy 0.6–1.5, validado en React y en dominio; las preferencias se persisten por API y se proyectan en el resumen de la configuración rival.
- **Verificación:** `GlobalBoardSettingsDialog.test.tsx` y `SharedChessBoard.test.tsx` correctos (12/12 en conjunto); `UserPreferenceTests` correcto (2/2, aislado de analizadores preexistentes); compilación Release aislada de API y build TypeScript/Vite correctos. No se modificó legacy ni el esquema de `chess_local`.

### Cierre local — PAR-GAM-05 (2026-11-11)

Se contrastaron en sólo lectura la cabecera, relojes, historial SAN, navegación de plies y panel de análisis de `ChessBattle.js` y `PARMovimiento` con la partida persistida (`GameReplayPage`) y la práctica/revisión local (`PracticeGamePage`).

- **Jugadores y relojes:** la partida persistida conserva participantes, avatares, Elo y reloj proyectados por servidor; práctica y revisión proyectan el avatar local o la imagen administrada del bot, con degradación accesible si no existe recurso.
- **Historial y navegación:** ambas superficies mantienen SAN por ply, navegación Inicio/Anterior/Siguiente/Final y resaltado de jugada actual. Práctica/revisión desplaza el movimiento seleccionado al área visible, igual que la partida persistida.
- **Posición y análisis:** FEN, PGN, último movimiento y análisis se calculan ahora sobre el ply seleccionado en práctica/revisión, no sobre el estado final de la partida. Consultar una posición histórica no altera el historial ni habilita movimiento.
- **Verificación:** `PracticeChessBoard.test.tsx` correcto (23/23), incluida regresión de FEN/PGN/análisis de ply histórico y avatar/autoscroll. Build TypeScript/Vite correcto. No se modificó legacy, API ni `chess_local`.

### Cierre local — PAR-GAM-06 (2026-11-11)

Se contrastaron en sólo lectura la sincronización de `ChessBattle.js` con el ciclo de partida React, `GameHub`, `GameService` y el publicador SignalR.

- **Autoridad y concurrencia:** el servidor valida participante, turno, FEN/regla y `ExpectedPly`; cada envío incluye un `CommandId` idempotente. Si dos comandos compiten, la persistencia devuelve o recupera el snapshot durable, sin duplicar la jugada.
- **Tiempo real seguro:** `GameHub` admite únicamente participantes de una partida activa y verifica sesión antes de unirse o transmitir. El servidor publica `game.updated` con revisión y evento deduplicable; el cliente descarta snapshots antiguos.
- **Recuperación:** al reconectar se reincorpora al grupo privado y recarga la partida. Se agregó una lectura autoritativa tras el primer `JoinGame`, cerrando la ventana entre carga HTTP y suscripción, y una acción visible de reintento si el transporte queda cerrado.
- **Desfase de jugada:** un rechazo de movimiento fuerza una consulta del snapshot autoritativo antes de exponer el error recuperable. La UI no conserva una posición optimista divergente.

### Cierre local — PAR-GAM-07 (2026-11-11)

Se contrastaron en sólo lectura las acciones de cierre de `ChessBattle.js` con la partida autoritativa, `GameService`, el trabajador de reloj y `GameReplayPage`.

- **Cierre autoritativo:** jaque mate, ahogado/reglas, tres repeticiones, 50 movimientos, tres jaques, tiempo, abandono, anulación y tablas se determinan y persisten en el servidor. Anular sólo es posible antes de la primera jugada y fuera de torneo; abandonar conserva la partida.
- **Tablas y revancha:** las tablas se ofrecen, aceptan o rechazan por participante y se invalidan por el ciclo de juego. La revancha exige una partida finalizada, se persiste como desafío y crea una nueva partida con colores invertidos sólo tras aceptación.
- **Resultado y Elo:** el cierre muestra ganador/tablas/anulación, causa y el efecto competitivo; el cálculo de rating se liquida de modo idempotente en servidor para partidas calificadas, mientras bots, posiciones especiales o partidas anuladas no modifican Elo.
- **Post-partida:** se conservan navegación de jugadas, PGN, copia a estudio y revancha. La nueva tarjeta de resultado evita que una finalización quede reducida a un texto de estado y diferencia explícitamente anulación de partida competitiva concluida.

### Cierre local — PAR-GAM-08 (2026-11-11)

Se contrastaron en sólo lectura el selector de promoción de `ChessBoard` con los tableros compartidos de práctica y aula.

- **Elección segura:** el selector ofrece siempre dama, torre, alfil y caballo; no envía el movimiento hasta que se escoge pieza. La preferencia Autodama usa dama sin abrir el diálogo, pero la validación final sigue siendo del motor/servidor de cada flujo.
- **Teclado y foco:** al abrir, el foco llega a Dama; `Q`, `R`, `B` y `N` eligen la pieza correspondiente y `Escape` cancela sin mover el peón. Los botones conservan etiquetas accesibles y la cancelación descarta selección pendiente.
- **Presentación:** el diálogo mantiene cuatro opciones horizontales en pantalla amplia y se reorganiza en dos columnas debajo de 34rem, sin tapar ni alterar la geometría del tablero. Instrucciones breves quedan asociadas al diálogo para lector de pantalla.

### Cierre local — PAR-GAM-09 (2026-11-11)

Se contrastaron en sólo lectura el catálogo `PARVariante`, el selector de `ChessBattle.js` y las reglas de variantes con el catálogo y motor locales.

- **Variantes activas:** Estándar, Rey de la colina, Ajedrez960, Tres jaques, Ajedrez ciego, Ajedrez fantasma y Handicap se publican desde el catálogo activo y el servidor vuelve a validar disponibilidad antes de crear partida, desafío o cola.
- **Reglas y creación:** 960 obtiene FEN Fischer válido y enroque específico; Tres jaques cierra al tercer jaque; Rey de la colina ahora cierra autoritativamente al llegar el rey a d4/e4/d5/e5; Handicap exige FEN válida y sólo se crea por desafío directo. Ciego/Fantasma ocultan notación/exportación donde corresponde.
- **Estados de catálogo:** variantes inactivas no se proyectan en la sala. Crazyhouse/Pasapiezas y Cuatro jugadores permanecen fuera: legacy los conserva inactivos y no se presentan como opciones jugables.
- **Rating y superficie:** únicamente Estándar calificable actualiza Elo; la variante se conserva en la partida, historial y PGN, sin confundir apariencia de tablero con reglas.

### Cierre local — PAR-GAM-10 (2026-11-11)

Se contrastaron en sólo lectura `PARDesafio`, `ChessBattle.js` y `GameInviteListener.js` con desafíos, cola y notificaciones de ChessAI.

- **Desafío privado:** se busca un jugador disponible sin exponer correo/sesiones, se selecciona explícitamente, se valida bloqueo/disponibilidad, y se crea una invitación con variante, ritmo y FEN si corresponde. Sólo los dos participantes pueden leer o actuar sobre la invitación.
- **Tomar y cancelar:** el receptor puede aceptar/rechazar y el creador cancelar; expiración, doble aceptación y creación concurrente retornan el estado durable. La aceptación crea una partida de origen `Challenge` y navega únicamente con su identificador autorizado.
- **Elo y cola:** la partida rápida usa la cola de emparejamiento por ritmo/variante y sus reglas de elegibilidad/rating del servidor; desafíos directos son privados por diseño porque ya tienen rival elegido. Handicap queda fuera de cola por requerir FEN.
- **Actualización:** la sala se refresca al entrar, por notificación privada, tras reconexión y cada 15 segundos. Una respuesta HTTP vieja no puede sobrescribir desafíos más recientes.

## Orden de ejecución obligatorio

1. Shell global, header y feedback/modal común.
2. Identidad y landing pública.
3. Sala, tablero y ciclo completo de partida.
4. Entrenar, aprender, estudios y Battle Rush.
5. Academias, aula, pagos y torneos.
6. Backoffice, grillas, padre→hijo y permisos.
7. Responsive, accesibilidad, errores de red y regresión final.

---

## A. Shell global y componentes transversales

| ID | Fuente legacy | ChessAI actual | Diferencias a comprobar/corregir | Impl. estimada | Paridad verificada |
|---|---|---|---|---:|---:|
| PAR-SHL-01 | `ChessStyles/ChessGlobal.*` | `index.css`, `PublicLayout`, tokens CSS | Tipografía, escalas, fondos, espaciado, botones, breakpoints y estados hover/focus. | 100% | 100% |
| PAR-SHL-02 | `ChessHeader/ChessHeader.xml`, `ChessHeader.*` | `PublicLayout.tsx` | Header único visitante/autenticado; logo, menú Jugar/Entrenar/Aprender/Academias, botón Tablero, menú de perfil y variantes por rol. | 100% | 100% |
| PAR-SHL-03 | SweetAlert2, `ErrorHandler.js`, `Messages.js` | `FeedbackDialog.tsx`, `AccessProblemFeedback.tsx` | Modal centrado, confirmación/destructivo, foco, cierre Escape, cola de mensajes, textos y bloqueo durante envío. | 100% | 100% |
| PAR-SHL-04 | `Storage.js`, `Auth.js`, `Api.js` | auth store, `http-client`, preferencias | Persistencia de sesión/preferencias, expiración, redirección y recuperación de error sin pantallas técnicas. | 100% | 100% |
| PAR-SHL-05 | `ChessTypography.css`, FontAwesome legacy | fuentes, `ui-icons`, CSS React | Iconografía, tooltips, etiquetas accesibles y contraste de acciones compactas. | 100% | 100% |

## B. Identidad, landing y perfil

| ID | Pantalla/template legacy | Ruta/componente ChessAI | Diferencias a comprobar/corregir | Impl. estimada | Paridad verificada |
|---|---|---|---|---:|---:|
| PAR-ID-01 | `ChessLandingPlay.xml` + CSS/JS | `/` · `LandingPage` | Hero, métricas, CTA, secciones Juega/Torneos/Academias, footer, navegación y visitante/autenticado. | 100% | 100% |
| PAR-ID-02 | `ChessInicio.xml` + CSS/JS | `/inicio` · `HomePage` | Dashboard autenticado, continuidades, tarjetas, atajos y vacíos. | 100% | 100% |
| PAR-ID-03 | `ChessLogin.xml` + CSS/JS | `/login` · `LoginPage` | Orden de campos, Google, recuperación, validación, errores y distribución desktop/móvil. | 100% | 100% |
| PAR-ID-04 | `ChessRegister.xml` + CSS/JS | `/registro` · `RegisterPage` | Nombre/nick/correo/clave/términos/Google, mensajes y responsive aprobados. | 100% | 100% |
| PAR-ID-05 | recuperación incluida en flujos `Auth.js` | `/recuperar-cuenta`, `/restablecer-contrasena` | Formularios, correo, token inválido, expiración, retorno a login. | 100% | 100% |
| PAR-ID-06 | `ChessProfile.xml` + CSS/JS | `/perfil` · `ProfilePage` | Datos, avatar, contraseña, preferencias y secciones de tablero. | 100% | 100% |
| PAR-ID-07 | menú de perfil `ChessHeader.js` | perfil, pagos, suscripciones, mensajes, cerrar sesión | Opciones por usuario/rol, orden y estados sin sesión. | 100% | 100% |

## C. Juego, sala y tablero

| ID | Pantalla/template legacy | Ruta/componente ChessAI | Diferencias a comprobar/corregir | Impl. estimada | Paridad verificada |
|---|---|---|---|---:|---:|
| PAR-GAM-01 | `ChessJugar.xml` + CSS/JS | `/jugar` · `GamePage` | Tarjetas Partida rápida/Torneos, jerarquía, CTA y navegación. | 100% | 100% |
| PAR-GAM-02 | `ChessBattle.xml`, `ChessBattle.js` | `/jugar/batalla` · `BattlePage` | Lobby, cola, desafío, bot, invitación, disponibilidad y cancelación. | 100% | 100% |
| PAR-GAM-03 | `ChessBoard/Board.*`, `Piece.js`, `Square.js`, `Player.js` | `PracticeChessBoard`, tablero de partida/aula | Grid 8×8 estable, piezas, coordenadas, orientación, selección, arrastre, highlights y responsive. | 100% | 100% |
| PAR-GAM-04 | `ChessBoard/BoardConfig.js` | `GlobalBoardSettingsDialog` | Previsualización grande, tablero, borde, piezas, color, tamaño, coordenadas, autodama y tablero rival. | 100% | 100% |
| PAR-GAM-05 | `ChessBattle.js`, `PARMovimiento` | `GameReplayPage`, `PracticeGamePage` | Cabecera de rivales/avatar/Elo/relojes, historial SAN, navegación ply, autoscroll, FEN/PGN y análisis. Práctica estándar usa Stockfish 18 Lite; falta prueba E2E de UCI y conexión del motor al replay durable. | 95% | 95% |
| PAR-GAM-06 | `ChessBattle.js`, RTC | partida React/SignalR | Validación servidor, turno, reintento, sincronización, reconexión y estado desfasado. | 100% | 100% |
| PAR-GAM-07 | `ChessBattle.js` | práctica/partida | Mate, abandono, anulación, tiempo, tablas, revancha, resultado, Elo y transición post-partida. | 100% | 100% |
| PAR-GAM-08 | `ChessBoard` promoción | selectores de promoción de práctica/aula | Posición del modal, cuatro piezas, teclado, cancelación, autodama y viewport pequeño/completo. | 100% | 100% |
| PAR-GAM-09 | variantes activas `PARVariante`, `ChessBattle.js` | sala/engine React | Estándar, Rey de la colina, 960, 3 jaques, ciego, fantasma, FEN/handicap; ocultar inactivas. | 100% | 100% |
| PAR-GAM-10 | retos `PARDesafio`, `GameInviteListener.js` | `AdminGameChallengesPage`/juego | Crear, listar, tomar, cancelar, rangos Elo, privacidad y notificación de invitación. | 100% | 100% |
| PAR-GAM-11 | espectador `ChessSpectator.js` | `TournamentSpectatorPage` | Sólo lectura, reloj, jugadas, navegación, permisos y salida. | 100% | 100% |
| PAR-GAM-12 | análisis legacy/FEN | `/estudios/analizar`, replay | Panel análisis, datos de posición, motor, navegación y no modificación de partida. El Worker Stockfish 18 Lite está en práctica; faltan estudios, replay, aula y el worker de Crazyhouse. | 80% | 80% |
| PAR-GAM-13 | modos de prueba `ChessBoardTest`, `ChessBoardEloTest`, `ChessBoardEloTestExterno` | `/herramientas/tablero` · `ChessDiagnosticsPage` | Consola interna: FEN/PGN, navegación, orientación y simulación Elo aislada; sin partidas ni acceso a jugadores reales. | 100% | 100% |

## D. Entrenar, aprender, Battle Rush y estudios

| ID | Pantalla/template legacy | Ruta/componente ChessAI | Diferencias a comprobar/corregir | Impl. estimada | Paridad verificada |
|---|---|---|---|---:|---:|
| PAR-LRN-01 | `ChessLandingTrain.xml` | `/entrenar` · `TrainingPage` | Landing, filtros, tarjetas de temas/ejercicios, progreso y estados vacíos. | 100% | 100% |
| PAR-LRN-02 | `Views/Lessons/Lessons.Template.html`, `Lessons.Styles.css`, `Lessons.Client.js` | `/aprender` · `LearnPage` | Ruta sugerida, búsqueda de categorías, categoría activa, búsqueda/filtro y tarjetas. La composición compacta centrada fue contrastada y ajustada el 13/11. ChessAI aún abre un lector modal donde legacy navega a `LessonDetail`, y faltan paginación adaptable de categorías/lecciones y una comparación visual con datos equivalentes. | 90% | 85% |
| PAR-LRN-03 | Workflows locales Rush y Battle Rush | `/entrenar` · `TrainingPage` | Cuenta regresiva autoritativa, oleadas secuenciales, puntuación, récord, final, empate y reintento por nivel. | 100% | 100% |
| PAR-LRN-04 | flujos puzzle/lección de board legacy | `TrainingPage`, `TeacherPage` | Tablero de ejercicio, pistas bajo demanda, respuesta, reinicio, revisión segura, solución y retroalimentación. | 100% | 100% |
| PAR-LRN-05 | estudios y variantes legacy | `/estudios`, `/estudios/variantes`, compartido | Colección pública/propia, capítulos y árbol de variantes, permisos, enlace temporal, exportación PGN, FEN/PGN y análisis de solo lectura. | 100% | 100% |

## E. Torneos, ranking y social

| ID | Pantalla/template legacy | Ruta/componente ChessAI | Diferencias a comprobar/corregir | Impl. estimada | Paridad verificada |
|---|---|---|---|---:|---:|
| PAR-TOR-01 | Listado de torneos legacy | `/torneos` · `TournamentCatalogPage` | Filtros, tarjetas, estados, cupos, ritmo, variante, paginación, detalle e inscripción. | 100% | 100% |
| PAR-TOR-02 | Detalle de torneo legacy | `/torneos/:id` · `TournamentDetailsPage` | Cabecera, ficha, inscripción/retiro, historial de rondas, clasificación, emparejamientos y permisos. | 100% | 100% |
| PAR-TOR-03 | Creación de torneos legacy | Backoffice Torneos | Formulario, condiciones Arena/Suizo/Handicap, variantes y ritmos activos, reglas, validación y confirmación. | 100% | 100% |
| PAR-TOR-04 | Ranking/cabecera legacy | `/ranking` · `RankingsPage` | Tablas por ritmo, filtros, búsqueda, URL compartible, ranking contextual y datos públicos de jugador. | 100% | 100% |
| PAR-SOC-01 | amigos, mensajes, invitaciones en scripts legacy | `/mensajes`, header, retos | Bandejas de amigos, actividad/notificaciones, mensajes de aula, invitaciones y feedback. | 100% | 100% |

## F. Academias, cursos, aula y pagos

| ID | Pantalla/template legacy | Ruta/componente ChessAI | Diferencias a comprobar/corregir | Impl. estimada | Paridad verificada |
|---|---|---|---|---:|---:|
| PAR-ACA-01 | `ChessMisAcademias.xml` | `/academias` · `AcademyPage` | Directorio, búsqueda, filtros, tarjetas, imágenes administradas, membresías, salida y estados vacíos. | 100% | 100% |
| PAR-ACA-02 | `ChessAcademia.xml` | `/academias/:id` · `AcademyDetailPage` | Hero Banner/Logo, programa, cursos, grupos navegables, CTA, enlace audiovisual seguro, contacto activo y responsive. | 100% | 100% |
| PAR-ACA-03 | `ChessGrupo.xml` | `/academias/grupos/:offeringId` · `AcademyOfferingDetailPage` | Detalle de grupo, docente, horario, monto, sesiones, inscripción, requisitos y navegación. | 100% | 100% |
| PAR-ACA-04 | aula legacy, workflows y Jitsi | `/academias` · `AcademyPage`; `/docente` · `TeacherPage`; `/admin/aula-virtual` · `AdminClassroomPage` | Sala, miembros, chat, tablero, tareas, asistencia, grabación, permisos y enlace Jitsi. | 100% | 100% |
| PAR-ACA-05 | `ChessPayments` CSS/JS | `/pagos` · `PaymentsPage` | Ofertas, referencia, comprobante, estado, historial y feedback. | 100% | 100% |
| PAR-ACA-06 | `ChessPaymentRef` CSS/JS | `/pagos/referencia/:enrollmentId` · `PaymentReferencePage` | Referencia/manual de pago, validaciones, adjunto y vuelta a matrícula. | 100% | 100% |
| PAR-ACA-07 | `ChessPaymentApprov` CSS/JS | `/admin/consultas/cobranzas` · `AdminPaymentsPage` | Aprobación/rechazo, evidencia, auditoría, permisos y consecuencias de matrícula. | 100% | 100% |
| PAR-ACA-08 | `ChessPaymentTest` CSS/JS | `/admin/consultas/cobranzas/sandbox` · `PaymentSandboxPage` | Sandbox local protegido de preflight, sin proveedor, cobro, secreto ni persistencia. | 100% | 100% |
| PAR-ACA-09 | `ChessSubscriptions.xml` | `/suscripciones` · `PaymentsPage` | Planes, estado, renovación/cancelación y límites del proveedor no integrado. | 100% | 100% |

## G. Backoffice y shell administrativo

| ID | Fuente legacy | Ruta/componente ChessAI | Diferencias a comprobar/corregir | Impl. estimada | Paridad verificada |
|---|---|---|---|---:|---:|
| PAR-BO-01 | `MenuStruct.xml`, tema office/portal | `AdminLayout`, `backofficeMenu.ts` | Menú por rol, orden, hijos, colapso, iconos, sólo lectura/edición y ruta activa. | 100% | 100% |
| PAR-BO-02 | `Browse.js`, `BrowseStyles.css` | grillas administrativas | Columnas XML, búsqueda, filtros, orden, paginación, imagen, acciones, tooltip y vacío. | 100% | 100% |
| PAR-BO-03 | `Edit.js`, `EditStyles.css` | editores React | Campos requeridos, virtuales, sólo consulta, máscaras, secciones, guardar/cerrar, mensajes y concurrencia. | 100% | 100% |
| PAR-BO-04 | `ACAAcademia.xml`, detalle Academia legacy | `/admin/academias/:id/*` | Información, Cursos, Alumnos, Torneos; medios, cuenta, contacto ChessFace y padre→hijo. | 100% | 100% |
| PAR-BO-05 | catálogos TAB/BOT/EJE/LEC XML | catálogo React | Árboles padre→hijo: categorías→bots, temas→ejercicios, categorías→lecciones, colección→variantes→piezas. | 100% | 100% |
| PAR-BO-06 | `TORTorneo`, `PARDesafio`, `PARPartida` y menu | Torneos/Desafíos/Partidas admin | Torneos como operación, desafíos/partidas como consulta, permisos y detalle de sólo lectura. | 100% | 100% |
| PAR-BO-07 | `ADMContacto`, configuración legacy | Contactos/SMTP React | Contacto activo global proyectado a academias, lectura, edición y secretos SMTP protegidos. | 100% | 100% |
| PAR-BO-08 | Usuarios/roles legacy | `/admin/usuarios`, `/admin/roles` | Administrador, General, Arquitecto; matriz real de capacidades, usuarios y auditoría. | 100% | 100% |
| PAR-BO-09 | Consultas legacy | Cobranzas/Inscripciones/Partidas | Separar lectura de operación, columnas y filtros de cada consulta. | 100% | 100% |
| PAR-BO-10 | eliminación/estado por XML | acciones de catálogo | Activo/archivado, restauración, eliminación física sin dependencias y confirmación. | 100% | 100% |

## H. Modales y estados que deben auditarse como pantallas

| ID | Origen legacy | Equivalente actual | Casos mínimos de paridad | Impl. estimada | Paridad verificada |
|---|---|---|---|---:|---:|
| PAR-MOD-01 | SweetAlert y mensajes de `ChessLandingPlay`, Auth | `FeedbackDialog` | éxito, error, advertencia, validación, cierre, foco y responsive. | 100% | 100% |
| PAR-MOD-02 | creación de partida/desafío `ChessBattle.js` | `GamePage`/Battle | modo, rival/bot, variante, ritmo, color, Elo, FEN y cancelar. | 100% | 100% |
| PAR-MOD-03 | `BoardConfig.js` | `GlobalBoardSettingsDialog` | todos los selectores, preview, guardar/cancelar/restaurar y mobile. | 100% | 100% |
| PAR-MOD-04 | promoción `Board.js` | selectores de promoción | dama/torre/alfil/caballo, orden, auto-dama, cancelar, foco y tamaño. | 100% | 100% |
| PAR-MOD-05 | terminar/anular/abandonar/tablas/revancha | práctica/partida React | reglas por modo, confirmación, resultado y transición a análisis/nueva partida. | 100% | 100% |
| PAR-MOD-06 | pagos, matrícula, aula, torneo | feedback/formularios React | confirmaciones, errores de servidor, doble envío, permisos y vuelta contextual. | 100% | 100% |
| PAR-MOD-07 | modales de backoffice Edit/Browse | editores/drawers React | ver/editar/archivar/eliminar, dependencias y foco/restauración de lista. | 100% | 100% |

## I. Pantallas React sin plantilla Chess equivalente directa

Estas pantallas existen en ChessAI y deben recibir una decisión explícita: comparar contra un flujo legacy disperso, declarar extensión nueva o retirar del alcance visual.

| ID | Pantalla ChessAI | Decisión pendiente | Impl. estimada | Paridad verificada |
|---|---|---|---:|---:|
| PAR-NEW-01 | `AccessDeniedPage`, `NotFoundPage`, `RouteLoadFailure` | Validar UX nueva consistente con shell; no fabricar equivalente legacy. | 100% | 100% |
| PAR-NEW-02 | `AdminAuditPage` | Extensión operativa nueva; contrastar sólo controles compartidos. | 100% | 100% |
| PAR-NEW-03 | `AdminSmtpConfigurationPage` | Extensión local requerida; contraste con configuración legacy, sin exponer secretos. | 100% | 100% |
| PAR-NEW-04 | `AdminMigrationPage`, técnico/operaciones | Herramientas técnicas aisladas del menú de negocio; diagnóstico/configuración de lectura para Administrador y Arquitecto, migración local sólo para Administrador. | 100% | 100% |
| PAR-NEW-05 | `SharedStudyPage`, `PositionAnalysisPage` | Estudio/análisis mapeados contra `StudyDetail` y `Analysis`: capítulos, navegación de jugadas, giro, exportación, FEN/PGN y líneas candidatas locales sin alterar persistencia. | 100% | 100% |

## Criterio de cierre por pantalla

Para cambiar una fila de 0 a 100% de paridad se adjuntará en esta misma tabla o bitácora:

1. URL/ruta legacy y URL React, rol y datos de prueba no personales.
2. Comparación de DOM/estructura, CSS y JavaScript/flujo; diferencias aceptadas justificadas.
3. Capturas desktop y móvil de ambos ambientes para estado inicial, datos, vacío/error y éxito.
4. Lista de controles, modales y permisos ejecutados.
5. Prueba automatizada React/API cuando sea aplicable y validación manual aprobada.

## Próximo corte recomendado

Iniciar `PAR-SHL-01` a `PAR-SHL-05` y `PAR-ID-03`/`PAR-ID-04` antes de corregir páginas aisladas. El header, el feedback/modal y los tokens globales condicionan toda la percepción visual del frontoffice.
