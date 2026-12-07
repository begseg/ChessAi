# C. Juego, tablero y partidas - guía de desarrollo y QA

**Fuente funcional:** `INVENTARIO_FUNCIONAL_IMPLEMENTACION.md`  
**Corte:** 2026-11-09  
**Ámbito:** frontoffice React, API ASP.NET Core, SignalR y `chess_local`. Legacy y sus bases permanecen en sólo lectura.

## Preparación común de QA

1. Abrir `http://localhost:5080`; usar dos navegadores o perfiles distintos para recorridos de dos jugadores.
2. Usar cuentas QA diferentes para jugadores y, si se requiere, una cuenta administrativa para catálogo de bots. No exponer contraseñas, tokens o cookies en evidencias.
3. Mantener el backend local reiniciado cuando un corte de juego lo indique, para no probar DLLs anteriores.
4. Documentar por caso: cuentas/roles, ritmo, variante, URL, movimientos, resultado, evidencia saneada y defecto.
5. No usar ni modificar legacy: todas las pruebas se ejecutan sólo en `chess_local`.

## Casos por funcionalidad

### FO-GAM-01 - Tablero de práctica local (100%)

**Implementado:** `/jugar/practica` soporta estándar, jugadas legales, FEN/PGN, historial navegable, orientación, coordenadas, arrastre/clic, promoción manual/automática, anulación, abandono y análisis autenticado de sólo lectura. Una práctica incompleta se reanuda localmente; puede reiniciarse y las posiciones terminales quedan bloqueadas.

**QA:** jugar apertura legal con clic y arrastre, probar las cuatro promociones, navegar historial, cambiar orientación/coordenadas, anular/abandonar, recargar antes de terminar y comprobar reanudación. Llegar o cargar una posición terminal y comprobar que no admite más jugadas.

**Para cerrar 100%:** no requiere desarrollo adicional para práctica estándar. Compartir análisis, bot y variantes son capacidades independientes.

### FO-GAM-02 - Jugar contra bot (100%)

**Implementado:** `/jugar/batalla` permite elegir categoría, bot activo y ritmo; abre práctica estándar aislada por bot/ritmo. El bot responde únicamente movimientos legales, usa configuración de nivel para priorizar capturas, muestra dificultad/Elo de referencia, reloj con incremento, historial, resultado, análisis y reanudación. Un bot retirado informa error, no degrada a práctica libre. Es local y no competitivo: no modifica Elo.

**QA:** seleccionar bots de distintas categorías/niveles, jugar varias jugadas y validar respuesta legal. Confirmar relojes/incremento, abandono/anulación/reinicio y reanudación al recargar. Desactivar o elegir bot no disponible y comprobar retorno claro al selector. Verificar que Elo personal no cambia.

**Para cerrar 100%:** no requiere desarrollo local para bot de catálogo. Motor externo, rating competitivo y sincronización multi-dispositivo son producto/infraestructura futuros.

### FO-GAM-03 - Buscar/seleccionar oponente (95%)

**Implementado:** directorio de oponentes activos que excluye usuario actual, ocupados y bloqueos en ambos sentidos; no expone correo/metadatos de sesión. Busca por nombre, filtra conectados, permite selección, bloqueo y creación de desafío con validaciones autoritativas.

**QA:** con tres cuentas, validar exclusión del propio usuario y jugador ocupado; buscar por nombre, activar filtro conectados, seleccionar rival y crear desafío. Bloquear en ambas direcciones y comprobar que desaparece/no permite desafío. Verificar que el directorio no muestra correo/IP/sesión.

**Para cerrar 100%:** reiniciar host local con binarios actuales y aplicar la migración EF reversible `AddChallengeBlocks` sólo a `chess_local`; ejecutar luego comprobación HTTP/integración del endpoint de bloqueo. No modificar legacy.

### FO-GAM-04 - Enviar, aceptar, rechazar y cancelar desafío (100%)

**Implementado:** desafío directo durable con creación, aceptación que abre partida, rechazo, cancelación idempotente y vencimiento a 30 minutos. Autoriza participantes, publica notificaciones/outbox privadas y la sala muestra modal de entrante, bloquea doble respuesta y presenta vencidos sin acciones.

**QA:** usar dos cuentas: crear desafío, aceptarlo y comprobar que ambos llegan a la misma partida. Repetir para rechazar y cancelar; presionar respuestas repetidas/recargar durante envío y confirmar un único desenlace. Validar modal, vencimiento y que terceros no ven/actúan sobre el desafío.

**Para cerrar 100%:** no requiere desarrollo local. Duraciones diferentes, variantes y mensajería externa son capacidades de producto separadas.

### FO-GAM-05 - Buscar rival automático (100%)

**Implementado:** cola durable estándar con una solicitud activa por jugador, cancelación idempotente, vencimiento a cinco minutos, transacción serializable, reintento de deadlock, reserva contra partidas simultáneas y notificación privada. Matchmaking inicia ±100 Elo, amplía ±50 por minuto hasta ±400 y la UI explica rango/abre la partida encontrada.

**QA:** iniciar dos cuentas elegibles con mismo ritmo y comprobar emparejamiento/apertura de partida. Crear ticket individual, revisar rango visible, cancelar y confirmar que no crea partida. Intentar segundo ticket para mismo jugador y confirmar rechazo/control. Probar cuentas fuera de rango inicial tras espera controlada y verificar expansión de rango.

**Para cerrar 100%:** no requiere desarrollo local para estándar. Variantes y cambios de política Elo son decisiones independientes.

### FO-GAM-06 - Partida estándar entre dos personas (100%)

**Implementado:** `/jugar/partidas/:gameId` es privada y persistida; sólo participantes leen, se unen a realtime o juegan. Servidor valida FEN/PGN/SAN, turno, `expectedPly`, idempotencia, reloj y reserva de jugador; publica snapshots privados. Cliente reconcilia tras reconexión o carrera de turno.

**QA:** abrir misma partida en dos perfiles, alternar jugadas legales y validar actualización/turno en ambos. Intentar jugada ilegal, fuera de turno y duplicada; deben rechazarse sin corromper tablero. Desconectar/reconectar un jugador y confirmar snapshot autoritativo. Un tercer usuario debe no poder abrir ni conectar.

**Para cerrar 100%:** no requiere desarrollo local para partida estándar privada. Variantes, espectación pública y carga productiva son capacidades separadas.

### FO-GAM-07 - Reloj autoritativo (100%)

**Implementado:** reloj durable por snapshot: descuenta sólo turno activo, agrega incremento al mover y dispatcher revisa al iniciar host/cada dos segundos, recuperando vencimientos durante detención. Cliente interpola visualmente sin inventar tiempo; ritmos no se duplican.

**QA:** iniciar partida con ritmo corto, comprobar descenso sólo del turno activo e incremento posterior a movimiento. Dejar vencer un lado y confirmar resultado. Reiniciar el host durante partida/reanudar y comprobar timeout recuperado. Confirmar mismos valores en ambos participantes.

**Para cerrar 100%:** no requiere desarrollo local. Multi-nodo y reglas competitivas avanzadas son infraestructura/producto futuros.

### FO-GAM-08 - Rendirse, anular y pedir revancha (100%)

**Implementado:** anulación sólo antes del primer movimiento y fuera de torneo; abandono autoritativo con resultado; revancha con solicitud/aceptación y colores invertidos. UI bloquea respuestas duplicadas, usa modal y notificaciones/outbox privadas.

**QA:** anular antes del primer movimiento; después mover y verificar rechazo de anulación. Abandonar desde cada lado y comprobar resultado. Solicitar revancha, aceptar/rechazar desde rival y validar colores invertidos al aceptar. Repetir clics/recargar para confirmar idempotencia.

**Para cerrar 100%:** no requiere desarrollo local. Reglas especiales de torneo/arena pertenecen a módulos competitivos.

### FO-GAM-09 - Repetir/revisar una partida (100%)

**Implementado:** sólo participantes autorizados revisan historial durable, navegan FEN por jugada, consultan/descargan PGN portable sin datos personales y crean estudio privado durable con capítulo inicial, FEN y PGN para continuar en `/estudios`.

**QA:** terminar una partida, abrir historial y recorrer inicio/intermedios/final confirmando tablero correspondiente. Descargar PGN y validar formato/contenido de jugadas sin datos personales. Crear estudio, abrir `/estudios` y comprobar capítulo/FEN/PGN. Un tercero debe ser rechazado.

**Para cerrar 100%:** no requiere desarrollo local. Espectación, anotación colaborativa y motor de análisis son capacidades independientes.

### FO-GAM-10 - Realtime de partida (100%)

**Implementado:** `GameHub` privado autoriza sesión/participantes, rechaza terceros/partidas terminadas, entrega snapshots idempotentes y permite reconectar recuperando HTTP durable. Al invalidar sesión/permisos avisa `game.access_revoked`, retira membresía y bloquea jugadas en UI.

**QA:** en dos perfiles comprobar actualización de movimiento sin recargar. Reconectar uno y confirmar sincronización. Con tercer perfil intentar unirse al hub/abrir partida: debe denegarse. Revocar sesión de jugador y confirmar evento, bloqueo de tablero y mensaje seguro.

**Para cerrar 100%:** no requiere desarrollo local de host único. Backplane y carga multi-nodo son infraestructura futura.

### FO-GAM-11 - Variante estándar (100%)

**Implementado:** sólo `standard` es jugable/configurable. Motor valida piezas, capturas, jaque, enroque, captura al paso, cuatro promociones, mate, ahogado y cincuenta movimientos; rechaza FEN/casilla/movimiento inválido. Partidas/desafíos/rondas generan estándar y servidor rechaza variantes no soportadas.

**QA:** cubrir movimiento/captura, enroque permitido/no permitido, captura al paso, las cuatro promociones, jaque/mate/ahogado y regla de cincuenta. Enviar FEN, casilla o variante inválida por UI/API: debe rechazar sin crear partida inconsistente.

**Para cerrar 100%:** no requiere desarrollo local para estándar. Chess960/Crazyhouse requieren reglas, serialización y rating propios.

### FO-GAM-12 - Variantes (100%)

**Implementado:** la variante local habilitada es **Rey de la Colina**. El motor autoritativo conserva las reglas estándar y termina la partida cuando el rey que acaba de mover alcanza d4, e4, d5 o e5. La variante se persiste en la partida, llega en el snapshot realtime/historial, mantiene reloj, `expectedPly`, idempotencia y autorización, y no actualiza el Elo estándar. Desafíos y matchmaking guardan y comparan variante; por ello una cola o desafío estándar nunca se cruza con Rey de la Colina. Torneos Swiss/Arena pueden configurarla desde Backoffice. El catálogo público declara Chess960 y Crazyhouse como históricos/inactivos: no se aceptan en API ni se degradan a Standard.

**QA:** con dos cuentas, crear y aceptar desafío Rey de la Colina; comprobar que la partida conserva `kingofthehill`, que ambas conexiones reciben el mismo snapshot, y que al mover un rey al centro finaliza con resultado correcto. Abrir dos colas del mismo ritmo pero variantes distintas y comprobar que no emparejan; usar la misma variante y comprobar que sí. Crear torneo con Rey de la Colina, iniciar ronda y revisar la variante de la partida. Confirmar que el perfil Elo estándar no cambia al finalizar.

**QA:** no ejecutar pruebas de negocio en el sistema nuevo ni presentarlo como disponible. Solicitar al DBA un extracto legacy autorizado y de sólo lectura de `PARVariante` con Código, Nombre y Estado; contrastarlo con los flujos donde se referencia variante (desafío, partida y torneo). Separar explícitamente: catálogo activo, soporte de visualización/replay y reglas autoritativas. Sólo después de esa clasificación se define la matriz de pruebas por variante.

**Para cerrar 100%:** con la lista legacy autorizada, definir y aprobar cada variante activa. Implementar por cada una motor/reglas autoritativas, serialización FEN/PGN, reloj, rating, catálogo con estado, autorización, desafíos/matchmaking/torneos y matriz completa de pruebas. No migrar ni activar variantes por el solo estado de catálogo.

### FO-GAM-13 - Calcular Elo (100%)

**Implementado:** sólo partidas estándar terminadas actualizan Elo local; rating inicial 1200, K=32, límite 100–3000 e idempotencia por partida. Historial privado conserva rating antes/después, rival, expectativa, K, resultado y delta; perfil lo explica.

**QA:** finalizar partida estándar con dos cuentas y validar cambios de ambos ratings contra fórmula/datos autorizados. Intentar recalcular/repetir evento y confirmar que no duplica rating. Revisar historial privado, límites 100–3000 y que bot/práctica/no estándar no alteran Elo.

**Para cerrar 100%:** no requiere desarrollo local para estándar. Rating de variantes se implementará junto a cada variante.

## Cierre del punto C

QA registra cada ID como **Aprobado**, **Fallido** o **Bloqueado** con evidencia saneada. El punto C queda cerrado para su alcance local al aprobar todos los casos estándar y al completar el reinicio/migración/verificación de bloqueo de FO-GAM-03. FO-GAM-12 queda cerrado para Rey de la Colina; Chess960 y Crazyhouse siguen inactivos y no forman parte de ese cierre.
