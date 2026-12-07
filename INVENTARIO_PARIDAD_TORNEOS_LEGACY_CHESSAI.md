# Inventario de paridad de torneos — legacy vs. ChessAI

**Fecha de corte:** 2026-12-07  
**Alcance:** administración, configuración, publicación, inscripción, Arena, Suizo, partidas, tiempo real, chat, rating/ELO, presentación, responsive, seguridad y pruebas.  
**Resultado global ponderado:** **100 % de paridad funcional local verificada**.  
**Clasificación:** inventario funcional completo; aceptación compartida, publicación y corte legacy permanecen como gates externos de la migración maestra.

> Este porcentaje mide paridad observable y trazable, no cantidad de archivos ni apariencia general. Una pantalla existente con reglas distintas no se considera completa.

## 1. Método y límites de la revisión

La revisión combinó cuatro fuentes:

1. Ejecución autenticada de legacy y ChessAI en navegador, sin ejecutar escrituras en legacy.
2. Inspección estática de las plantillas, JavaScript, CSS, tablas, workflows y procedimientos de legacy.
3. Inspección de rutas React, contratos, controladores, servicios, dominio, persistencia, migraciones y pruebas de ChessAI.
4. Pruebas focalizadas y build local de ChessAI.

Legacy y sus bases se mantuvieron estrictamente en modo de sólo lectura. No se creó, editó, inscribió, emparejó ni finalizó ningún torneo legacy.

### Escala

| Porcentaje | Interpretación |
| --- | --- |
| 100 % | Flujo, reglas, persistencia, permisos, presentación y responsive equivalentes y verificados. |
| 80–99 % | Operativo y muy avanzado; quedan diferencias acotadas o evidencia E2E. |
| 50–79 % | Existe el flujo principal, pero hay reglas o superficies relevantes pendientes. |
| 1–49 % | Implementación parcial o sólo estructural. |
| 0 % | Capacidad legacy no implementada en ChessAI. |

## 2. Resumen ponderado

| Área | Peso | Paridad | Aporte | Estado |
| --- | ---: | ---: | ---: | --- |
| TOR-ADM — administración y catálogo interno | 8 % | 100 % | 8.00 | Completo |
| TOR-CFG — campos y configuración | 10 % | 100 % | 10.00 | Completo |
| TOR-VIS — público, privado e histórico | 5 % | 100 % | 5.00 | Completo |
| TOR-REG — inscripción y retiro | 9 % | 100 % | 9.00 | Completo |
| TOR-ARE — modalidad Arena | 11 % | 100 % | 11.00 | Completo |
| TOR-SWZ — modalidad Suizo | 11 % | 100 % | 11.00 | Completo |
| TOR-GAM — creación y persistencia de partidas | 12 % | 100 % | 12.00 | Completo |
| TOR-RTM — lobby, espectador y tiempo real | 7 % | 100 % | 7.00 | Completo |
| TOR-CHT — chat del torneo | 5 % | 100 % | 5.00 | Completo |
| TOR-RAT — ELO/rating | 8 % | 100 % | 8.00 | Completo |
| TOR-UI — CSS, JS y responsive público | 7 % | 100 % | 7.00 | Completo |
| TOR-SEC — autorización y aislamiento | 4 % | 100 % | 4.00 | Completo |
| TOR-TST — pruebas, recuperación y observabilidad | 3 % | 100 % | 3.00 | Completo |
| **Total** | **100 %** |  | **100.00 %** | **Completo en alcance funcional local** |

## 3. Evidencia de ejecución observada

### 3.1 Legacy — administración

En el browse autenticado de `TORTorneo` se observaron:

- filtros por academia, estado, tipo y variante;
- acciones `Exportar`, `Filtrar`, `Nuevo`, `Eliminar`;
- columnas código, academia, nombre, fecha inicio, fecha fin, tipo, modalidad, ritmo y estado;
- edición de un torneo finalizado con campos bloqueados, acción `Emparejar` y grilla hija `Jugadores`;
- formulario de creación con tipo Arena/Suizo, estado, nombre, calendario, variante, ELO, cupos, mínimo de partidas, rachas, modalidad y ritmo.

### 3.2 Legacy — listado y detalle público

En `ChessListTournament` se observaron portada, contadores, búsqueda, filtros, tabla completa y torneos finalizados visibles. En `ChessInfoTournament` se observaron resumen, chat, regreso, podio, posiciones, estadísticas y partidas en vivo.

### 3.3 ChessAI

En `/torneos` se mantienen portada, filtros, tabla responsive y torneos Arena/Suizo. El catálogo permite separar disponibles, propios e históricos; un torneo público finalizado conserva detalle, rondas, posiciones y partidas. Los torneos privados permanecen fuera de toda ruta anónima y sólo se incorporan a la experiencia del usuario después de canjear una invitación autorizada.

## 4. Inventario detallado

### TOR-ADM — administración y catálogo interno — 100 %

| ID | Capacidad legacy | Estado ChessAI | Paridad | Falta para 100 % |
| --- | --- | --- | ---: | --- |
| TOR-ADM-01 | Browse con filtros Academia/Estado/Tipo/Variante | Browse administrativo con academias precargadas y filtros combinables | 100 % | — |
| TOR-ADM-02 | Crear torneo | Formulario específico con los campos administrativos observados en el alta legacy, catálogos dependientes y validación | 100 % | — |
| TOR-ADM-03 | Editar torneo | Edición completa; bloquea configuración cuando el torneo ya inició o finalizó | 100 % | — |
| TOR-ADM-04 | Eliminar/archivar | Operación individual y masiva, guardas por estado, confirmación y resumen de éxitos/errores | 100 % | — |
| TOR-ADM-05 | Exportar browse | CSV UTF-8 de los registros filtrados con las mismas nueve columnas y orden de legacy | 100 % | — |
| TOR-ADM-06 | Grilla hija de jugadores | Consulta de inscritos con todos sus campos, detalle individual y navegación contextual a operación | 100 % | — |
| TOR-ADM-07 | Acción manual Emparejar | Comando explícito e idempotente `/pair`, con recuperación de ronda activa y reintento transaccional | 100 % | — |
| TOR-ADM-08 | Asignación a academia | Permite asignar, cambiar o retirar la academia antes del inicio mediante intención explícita | 100 % | — |

#### Evidencia de cierre TOR-ADM

- La exportación usa exactamente `Código`, `Academia`, `Nombre`, `Fecha inicio`, `Fecha fin`, `Tipo`, `Modalidad`, `Ritmo` y `Estado`; respeta simultáneamente búsqueda y filtros del browse.
- La selección masiva sólo archiva torneos `Draft`/`Scheduled` y sólo elimina permanentemente torneos `Cancelled`; procesa cada registro con las mismas guardas del endpoint individual y presenta un resultado agregado.
- La grilla hija y la consola operativa comparten navegación por `tournamentId` y `participantId`, sin perder el registro seleccionado.
- `POST /api/v1/admin/tournaments/{id}/pair` recupera una ronda activa sin duplicarla, inicia el torneo cuando corresponde o genera la siguiente ronda ya completada. La prueba de integración verifica el reintento idempotente.
- La edición distingue entre conservar la academia y reemplazar su asignación; enviar una asignación vacía la retira de manera efectiva mientras el torneo siga configurable.
- Los campos de fidelidad transversal `Entrenador`, `TipoEvaluacion` y el selector conceptual de posición inicial permanecen inventariados exclusivamente en `TOR-CFG`; no son una brecha del flujo CRUD administrativo cerrado en esta sección.

### TOR-CFG — campos y configuración — 100 %

#### Matriz de campos

| ID | Campo/regla | Legacy | ChessAI verificado | Paridad |
| --- | --- | --- | --- | ---: |
| TOR-CFG-01 | Código | Requerido | Requerido, único y validado | 100 % |
| TOR-CFG-02 | Nombre | Requerido | Requerido y validado | 100 % |
| TOR-CFG-03 | Academia | Opcional | Opcional, asignable y retirable antes del inicio | 100 % |
| TOR-CFG-04 | Entrenador | Referencia opcional a usuario | Referencia opcional a usuario activo, visible en alta, edición y detalle | 100 % |
| TOR-CFG-05 | Tipo | Arena/Suizo | Arena/Swiss con equivalencia explícita | 100 % |
| TOR-CFG-06 | Estado | Pendiente/En progreso/Finalizado | `Draft`/`Scheduled` → Pendiente; `Running` → En progreso; `Finished` → Finalizado; `Cancelled` → Cancelado | 100 % |
| TOR-CFG-07 | Visibilidad | Público/Privado | Public/Private; Public nace Scheduled y Private nace Draft | 100 % de configuración; invitación privada pertenece a TOR-VIS |
| TOR-CFG-08 | Tipo de evaluación | Evaluada/No evaluada | `Evaluated`/`NotEvaluated`, persistido y editable | 100 % |
| TOR-CFG-09 | Fecha/hora inicio y fin | Separadas | `DateTimeOffset` UTC con validación de intervalo | 100 % |
| TOR-CFG-10 | Variante | Catálogo legacy | Catálogo activo y motor soportado; rechazo de códigos inactivos/no soportados | 100 % |
| TOR-CFG-11 | Posición inicial | `FENPosicion` + FEN personalizado | Selector catalogado separado, FEN opcional validado por motor y aplicado a cada partida | 100 % |
| TOR-CFG-12 | Modalidad | Catálogo | Catálogo activo | 100 % |
| TOR-CFG-13 | Ritmo | Catálogo dependiente | Catálogo activo dependiente de modalidad | 100 % |
| TOR-CFG-14 | Duración/incremento manual | Campos decimales propios | Campos decimales propios, separados del ritmo, persistidos con límites | 100 % |
| TOR-CFG-15 | ELO mínimo/máximo | Sí | Sí, validados y aplicados al inscribir | 100 % |
| TOR-CFG-16 | Jugadores mínimo/máximo | Sí | Sí, validados y aplicados | 100 % |
| TOR-CFG-17 | Partidas mínimas | Sí | Persistido, expuesto en estado de registro y aplicado al inscribir | 100 % |
| TOR-CFG-18 | Rondas | Sí | Sí para Suizo, validadas y operadas | 100 % |
| TOR-CFG-19 | Ronda actual | Persistida/editable | Derivada de rondas durables; equivalencia funcional sin dato duplicado | 100 % |
| TOR-CFG-20 | Racha mínima/incremento/máxima | Bono Arena | Victoria base 2, tablas 1, derrota 0; bono incremental desde umbral y limitado por máximo | 100 % |

#### Evidencia de cierre TOR-CFG

- `competition.TournamentConfigurationProfiles` conserva entrenador, evaluación, posición inicial y temporización manual sin alterar la entidad operativa de ritmo.
- La migración `20261124162259_AddTournamentConfigurationProfileTorCfg` fue aplicada exclusivamente a `chess_local`.
- Los torneos históricos sin perfil mantienen valores de lectura compatibles; al editarlos se crea el perfil completo.
- `TournamentService` calcula partidas finalizadas del jugador y devuelve `tournament.minimum_games_not_met` antes de registrar.
- `TournamentParticipant.RecordArenaResult` aplica base 2/1/0, racha incremental, límite y reinicio por tablas o derrota.
- FEN, catálogos y referencias se validan en servidor; el formulario sólo ofrece modalidad, ritmo, variante, posición y usuarios activos.
- Pruebas focalizadas: dominio TOR-CFG/Torneo **20/20**, integración de perfil completo/mínimo de partidas/capacidad **3/3**, administración React **24/24**, build backend y frontend correctos.

### TOR-VIS — público, privado e histórico — 100 %

| ID | Regla | ChessAI verificado | Paridad |
| --- | --- | --- | ---: |
| TOR-VIS-01 | Torneo público visible en catálogo | Catálogo público incluye `Scheduled`, `Running` y `Finished`; excluye `Draft`, `Private` y `Cancelled`. La vista separa disponibles e histórico sin consultas N+1. | 100 % |
| TOR-VIS-02 | Torneo finalizado consultable | El detalle público finalizado conserva resumen, rondas, posiciones/podio y partidas enlazadas; el espectador carga el snapshot durable aun después del cierre. | 100 % |
| TOR-VIS-03 | Torneo privado | Un administrador publica el borrador privado y genera enlaces de invitación de un solo uso con expiración. Sólo se persiste SHA-256 del código; el enlace en claro se entrega una vez, puede revocarse y habilita detalle, rondas, posiciones, partidas e inscripción al usuario que lo canjeó. | 100 % |
| TOR-VIS-04 | Actor anónimo | Puede consultar catálogo, detalle, histórico y partidas de torneos públicos. Recibe `404` para privados, incluso si conoce su identificador, y `401` en las superficies de miembro. | 100 % |
| TOR-VIS-05 | Mis torneos | Una consulta autenticada por lote reúne inscripciones actuales/históricas e invitaciones privadas canjeadas, informa el tipo de acceso y evita consultas individuales por cada tarjeta. | 100 % |

#### Evidencia de cierre TOR-VIS

- `competition.TournamentInvitations` conserva invitación, vencimiento, creador, canje, revocación y usuario autorizado; la migración reversible fue aplicada exclusivamente a `chess_local`.
- El código de invitación usa 128 bits aleatorios y nunca se almacena ni vuelve a listarse en claro. Un segundo usuario no puede reutilizarlo y la revocación elimina el acceso concedido por esa invitación.
- Las rutas públicas nunca devuelven un torneo privado. Las rutas autenticadas vuelven a validar el acceso en detalle, rondas, posiciones y partida antes de entregar información.
- El catálogo React presenta `Disponibles`, `Mis torneos` e `Histórico`; el detalle canjea el parámetro `invite` antes de cargar la superficie privada y conserva el destino al pasar por login.
- Pruebas focalizadas: React público/privado/histórico y operación administrativa **14/14**; integración HTTP de catálogo público, histórico finalizado, partida finalizada, denegación privada, canje, inscripción y código de un solo uso **4/4**; build backend y frontend correctos.

### TOR-REG — inscripción, retiro y elegibilidad — 100 %

| ID | Regla | Legacy | ChessAI | Paridad |
| --- | --- | --- | --- | ---: |
| TOR-REG-01 | Inscripción autenticada | Workflow sobre el usuario de sesión | Endpoint tipado sobre el sujeto autenticado y autorización privada cuando corresponde | 100 % |
| TOR-REG-02 | Idempotencia | Una inscripción activa devuelve `YA_ACTIVO` y conserva la fila | Reintentos secuenciales y concurrentes devuelven el mismo participante; índice único y transacción serializable | 100 % |
| TOR-REG-03 | Capacidad | Cuenta todas las filas históricas de `TORJugador`; un retiro no libera cupo | Cuenta todas las filas durables; sólo un usuario nuevo consume cupo y la reactivación no incrementa | 100 % |
| TOR-REG-04 | ELO min/max | Límites inclusivos configurados | Límites inclusivos aplicados al estado y al comando; prueba de frontera y rechazo fuera de rango | 100 % |
| TOR-REG-05 | Mínimo de partidas | Campo configurado | Cuenta partidas finalizadas, informa progreso exacto y bloquea inscripción insuficiente | 100 % |
| TOR-REG-06 | Conflicto de torneo en la misma fecha | Impide otra inscripción activa no finalizada en la misma fecha | Misma regla por fecha de negocio `America/Lima`, excluye el torneo actual y devuelve el código conflictivo | 100 % |
| TOR-REG-07 | Retiro | Archiva la inscripción y permite reactivarla conservando identidad y cupo | Retiro idempotente en torneo programado/en curso; reingreso reactiva la misma fila y conserva el conteo histórico | 100 % |
| TOR-REG-08 | Privado/invitado | Campo de visibilidad y acceso autorizado | Invitación privada de un solo uso, acceso autorizado e inscripción posterior | 100 % |
| TOR-REG-09 | Mensajes de elegibilidad | Mensajes del workflow | Motivo y detalle tipados para cierre, ELO, partidas mínimas, aforo, inscripción activa y conflicto de fecha | 100 % |

#### Evidencia de cierre TOR-REG

- La inspección de sólo lectura de `SP_UnirseTorneoJugador.sql` confirmó las reglas exactas de idempotencia, conteo histórico de cupos, reactivación y conflicto por fecha; `ChessListTournament.js` confirmó retiro disponible mientras el torneo no esté finalizado.
- `TournamentService` ejecuta inscripción y retiro con aislamiento serializable. Una inscripción activa es idempotente; una fila archivada se reactiva con su mismo identificador; la capacidad se calcula sobre todas las filas del torneo.
- El estado de elegibilidad devuelve progreso de partidas, límites Elo, capacidad, posibilidad de retiro, detalle legible y código del torneo que produce conflicto de fecha.
- La interfaz presenta el motivo exacto recibido del servidor, confirma inscripción/reactivación y explica que retirar conserva el registro histórico.
- Pruebas focalizadas: dominio de participante **3/3**; integración HTTP de inscripción/elegibilidad **5/5**; concurrencia SQL Server real sobre `chess_local` **2/2**; React de detalle/registro **4/4**; build backend correcto.
- No fue necesario modificar el esquema. Legacy, sus archivos y sus bases permanecieron estrictamente en modo de sólo lectura.

### TOR-ARE — Arena — 100 %

| ID | Capacidad legacy comprobada | Implementación y evidencia ChessAI | Estado |
| --- | --- | --- | ---: |
| TOR-ARE-01 | Inicio con mínimo histórico inscrito y al menos dos activos | Comando serializable e idempotente con ambos conteos separados | 100 % |
| TOR-ARE-02 | Lobby renovable y presencia reciente | Heartbeat durable, ventana de 30 s, salida explícita y expiración de inactivos | 100 % |
| TOR-ARE-03 | Emparejamiento concurrente único | Transacción serializable, reintento de deadlock y prueba SQL Server de dos heartbeats simultáneos | 100 % |
| TOR-ARE-04 | Evitar sólo al último rival cuando hay alternativa | Se excluye al último rival si existe otro; con dos jugadores se permite la revancha continua | 100 % |
| TOR-ARE-05 | Selección por color y cercanía de puntaje | Ordena por infracción dura, puntaje de color, diferencia de score y desempate estable | 100 % |
| TOR-ARE-06 | Alternancia, racha y balance histórico de colores | Replica bonificación por alternancia, penalización de racha, diferencia blancas/negras y bloqueo de cuarta repetición cuando hay alternativa | 100 % |
| TOR-ARE-07 | Partida con variante, FEN, ritmo e incremento del torneo | La partida Arena usa configuración normalizada, FEN persistido, reloj e indicador competitivo correspondientes | 100 % |
| TOR-ARE-08 | Persistencia y entrega privada de partida | Ronda, pairing y partida durables; ambos jugadores quedan asignados y el rival recibe notificación privada | 100 % |
| TOR-ARE-09 | Escala 2/1/0 | Victoria, tablas y derrota actualizan puntaje y estadísticas exactamente en esa escala | 100 % |
| TOR-ARE-10 | Bono legacy de racha | Desde la segunda victoria suma `min(Máximo, round(Mínimo + (racha-2)*incremento))`; tablas/derrota reinician racha | 100 % |
| TOR-ARE-11 | Resultado fuera del horario | Liquida el pairing y libera jugadores, pero no suma score, victoria, tablas, derrota ni racha | 100 % |
| TOR-ARE-12 | Ciclo continuo y cierre | E2E verificado: lobby → partida → resultado → nuevo lobby → revancha → resultado → cierre; el cierre espera partidas activas | 100 % |

#### Evidencia de cierre TOR-ARE

- `ChessInfoTournament.js`, `SP_CrearPartidaTorneoArena.sql`, `SP_PostProcesarPartidaTorneo.sql` y `SP_ObtenerEstadoEnVivoTorneo.sql` se inspeccionaron en modo de sólo lectura para fijar mínimos, presencia, rival, colores, score, racha y corte temporal.
- El flujo ya no bloquea a todos los rivales históricos: evita únicamente al último cuando existe alternativa y permite una revancha si es la única pareja disponible.
- El planificador considera simultáneamente racha de color, totales blancas/negras, diferencia de puntaje y restricción de cuarta repetición.
- La partida creada conserva variante, FEN, ritmo e incremento configurados. La interfaz explica la escala Arena real y la bonificación de racha.
- Pruebas focalizadas: dominio **9/9**; integración HTTP Arena **9/9**; concurrencia SQL Server real contra `chess_local` **1/1**; React de juego **20/20**; builds backend y frontend correctos.
- No fue necesaria una migración de base de datos. Legacy, sus archivos y todas sus bases permanecieron estrictamente en modo de sólo lectura.

### TOR-SWZ — Suizo — 100 %

| Id | Capacidad cerrada | Evidencia implementada | Estado |
| --- | --- | --- | ---: |
| TOR-SWZ-01 | Inicio y mínimos | Exige mínimo histórico configurado y al menos dos inscripciones activas; un retirado histórico no impide iniciar si permanecen dos activos | 100 % |
| TOR-SWZ-02 | Semilla de ronda | Ordena por puntaje, Elo contextual del ritmo, última variación Elo y clave durable estable | 100 % |
| TOR-SWZ-03 | Bye impar | Elige por menor cantidad de byes, menor puntaje, punto más antiguo y orden estable; persiste 2 puntos sin sumar victoria | 100 % |
| TOR-SWZ-04 | Rival | Prefiere rival nunca enfrentado, luego menos cruces, cercanía de semilla y orden durable | 100 % |
| TOR-SWZ-05 | Colores | Evalúa ambas orientaciones, balance acumulado, repetición reciente y evita el cuarto color consecutivo cuando existe alternativa | 100 % |
| TOR-SWZ-06 | Partida de ronda | Conserva variante, FEN, ritmo, incremento, rating y vínculo durable torneo/ronda/pairing | 100 % |
| TOR-SWZ-07 | Puntaje | Victoria 2, tablas 1, derrota 0; la interfaz administrativa muestra la misma escala | 100 % |
| TOR-SWZ-08 | Retiro y corte temporal | El resultado de una partida ya iniciada queda durable aunque el jugador se retire; no vuelve a emparejarse. Una partida terminada fuera del torneo no suma puntos ni abre otra ronda | 100 % |
| TOR-SWZ-09 | Avance automático | La última partida de una ronda completa la ronda y genera inmediatamente la siguiente, sin comando manual obligatorio | 100 % |
| TOR-SWZ-10 | Límite y cierre | Nunca supera las rondas configuradas y finaliza el torneo al cerrar la última o quedar menos de dos activos | 100 % |
| TOR-SWZ-11 | Clasificación e histórico | Posiciones por puntaje, Buchholz, victorias, Elo y nombre; podio, rondas, partidas y detalle permanecen disponibles al finalizar | 100 % |
| TOR-SWZ-12 | Idempotencia y concurrencia | Inicio/emparejamiento recuperables, pairing liquidado una sola vez y liquidación SQL serializada por torneo para impedir dos siguientes rondas | 100 % |

#### Evidencia de cierre TOR-SWZ

- `SP_EmparejarTorneoSuizo.sql`, `SP_PostProcesarPartidaTorneo.sql`, `SP_ObtenerEstadoEnVivoTorneo.sql` y `SP_ObtenerGanadoresTorneo.sql` se inspeccionaron exclusivamente en lectura para fijar mínimos, semilla, bye, rival, colores, score, avance y cierre.
- El planificador utiliza el historial completo: cuenta byes y cruces previos, calcula las dos orientaciones de color y mantiene un desempate estable. El Elo de semilla usa el contexto bullet/blitz/rapid/clásico correspondiente al ritmo configurado.
- El postproceso aplica 2/1/0, registra un bye de 2 sin victoria, conserva el resultado de un retirado y genera la siguiente ronda automáticamente. SQL Server toma un bloqueo transaccional exclusivo por torneo antes de liquidar y crear la ronda siguiente.
- El E2E cubre campo par e impar, dos rondas, byes distintos, rendición, avance automático, cierre, standings y permanencia en el histórico público.
- Pruebas focalizadas: dominio Suizo **9/9**; integración HTTP Suizo **3/3**; React operativo **4/4**; builds backend y frontend correctos.
- No fue necesaria una migración de base de datos. Legacy, sus archivos y todas sus bases permanecieron estrictamente en modo de sólo lectura.

### TOR-GAM — partidas y persistencia — 100 %

| ID | Capacidad legacy | Estado ChessAI | Paridad |
| --- | --- | --- | ---: |
| TOR-GAM-01 | Partida vinculada al torneo | Vínculo durable `Tournament` → `Round` → `Pairing` → `Game` | 100 % |
| TOR-GAM-02 | Jugadores y colores | Blancas/negras persistidos en pairing y partida con nombres proyectados | 100 % |
| TOR-GAM-03 | Variante y posición inicial | Variante soportada y FEN del torneo aplicados sin sustituirlos por estándar | 100 % |
| TOR-GAM-04 | Ritmo e incremento | Reloj autoritativo, control `minutos+incremento` y tiempos restantes por color | 100 % |
| TOR-GAM-05 | Exclusividad durante la partida | Reserva durable y única por cada jugador en partidas Swiss y Arena | 100 % |
| TOR-GAM-06 | Registro de movimientos | Comando idempotente, turno y `ply` esperado; conserva origen, destino, promoción y fecha | 100 % |
| TOR-GAM-07 | Notación y posición | SAN, FEN posterior y PGN se actualizan en cada movimiento validado | 100 % |
| TOR-GAM-08 | Finales autoritativos | Jaque mate/regla, rendición, tablas aceptadas y timeout fijan resultado y motivo | 100 % |
| TOR-GAM-09 | Puntaje de torneo | Suizo y Arena aplican victoria 2, tablas 1 y derrota 0; Arena conserva bono de racha legacy | 100 % |
| TOR-GAM-10 | Liquidación integral | Partida, pairing, score, Elo contextual, reservas y avance/cierre quedan en una transacción relacional | 100 % |
| TOR-GAM-11 | Idempotencia y concurrencia | Reintentos recuperan el resultado durable; pairing y Elo se liquidan una sola vez | 100 % |
| TOR-GAM-12 | Corte temporal | El resultado tardío queda en el histórico, libera jugadores y no puntúa ni abre ronda | 100 % |
| TOR-GAM-13 | Historial y recuperación | Cada participante recupera partida, jugadas, PGN, FEN, resultado y revisión durable | 100 % |
| TOR-GAM-14 | Espectador | La partida pública activa aplica retraso antiayuda y la finalizada expone el registro completo | 100 % |

#### Evidencia de cierre TOR-GAM

- Se inspeccionaron exclusivamente en lectura `SP_RegistrarMovimientoPartida.sql`, `SP_CrearPartidaTorneoArena.sql`, `SP_EmparejarTorneoSuizo.sql` y `SP_PostProcesarPartidaTorneo.sql`. La comparación fijó secuencia, reloj, PGN, colores, asociación, corte temporal y postproceso.
- Se corrigió una brecha de exclusividad: Swiss y Arena ahora crean las mismas reservas durables por jugador que las partidas directas. Mientras existe el emparejamiento no puede abrirse otra partida; al terminar se eliminan las dos reservas.
- El E2E TOR-GAM ejecuta un mate real de siete medias jugadas. Verifica variante, ritmo e incremento, SAN, FEN, PGN, jaque mate, reintento del comando terminal, pairing, score 2/0, Elo contextual, cierre de ronda/torneo, histórico del jugador y espectador final sin retraso.
- La prueba SQL Server de dos rendiciones concurrentes conserva un único resultado, dos cambios Elo —uno por jugador— y una sola liquidación del pairing. La serialización por torneo protege también la creación de la siguiente ronda.
- Evidencia focalizada: dominio partida/torneo **26/26**, integración HTTP TOR-GAM/Arena/espectador **5/5**, React de partida/histórico/espectador **46/46** y build API sin advertencias. No fue necesaria migración de base de datos y legacy permaneció estrictamente en sólo lectura.

### TOR-RTM — lobby, partidas en vivo y espectador — 100 %

| ID | Capacidad legacy | Estado ChessAI | Paridad | Falta para 100 % |
| --- | --- | --- | ---: | --- |
| TOR-RTM-01 | Presencia breve del jugador en lobby | Heartbeat Arena de 30 s, intervalo mínimo y limpieza de presencia vencida | 100 % | — |
| TOR-RTM-02 | Emparejamiento sólo con jugadores presentes | Transacción serializable y reserva durable por ambos jugadores | 100 % | — |
| TOR-RTM-03 | Estado vivo consolidado de todos los inscritos | Snapshot único con estado registrado/retirado/lobby/jugando, puesto, score, racha y partida | 100 % | — |
| TOR-RTM-04 | Elo contextual mostrado por ritmo | Snapshot usa `PlayerRatingContext` del ritmo con fallback inicial/base | 100 % | — |
| TOR-RTM-05 | Partidas activas agrupadas con ambos jugadores | Proyección ordenada por ronda con nombres, Elo, relojes, ply, revisión y enlace | 100 % | — |
| TOR-RTM-06 | Espectador con FEN, PGN, jugadas, reloj y resultado | Espectador React de sólo lectura y snapshot HTTP autoritativo | 100 % | — |
| TOR-RTM-07 | Retardo de información durante una partida activa | Ventana de 15 s; partidas finalizadas exponen el historial completo | 100 % | — |
| TOR-RTM-08 | Actualización en tiempo real | Grupo SignalR validado por torneo/partida, eventos tipados, revisión y `eventId` | 100 % | — |
| TOR-RTM-09 | Recuperación ante desconexión | Rejoin tras reconexión, recarga HTTP y conservación del último snapshot completo | 100 % | — |
| TOR-RTM-10 | Orden y no duplicación | Revisión monotónica, descarte de revisión obsoleta y deduplicación por `eventId` probados | 100 % | — |
| TOR-RTM-11 | Espectar histórico finalizado | Torneo finalizado, rondas, posiciones y partida completa permanecen públicos | 100 % | — |
| TOR-RTM-12 | Carga simultánea de lobby y varias partidas | Heartbeat SQL concurrente y 24 lectores paralelos sobre dos partidas activas verificados | 100 % | — |

La pantalla de detalle consulta el snapshot consolidado al cargar y cada cinco segundos como recuperación determinista. SignalR conserva la actualización inmediata dentro de cada partida; ninguna ruta privada queda expuesta por el endpoint anónimo.

### TOR-CHT — chat del torneo — 100 %

| ID | Capacidad legacy/contrato requerido | ChessAI verificado | Paridad |
| --- | --- | --- | ---: |
| TOR-CHT-01 | Chat contextual por torneo | Canal aislado por `TournamentId`; nunca mezcla mensajes entre torneos | 100 % |
| TOR-CHT-02 | Autor y texto plano | Persiste autor, nombre, avatar administrado y texto normalizado de 1–500 caracteres; React no interpreta HTML | 100 % |
| TOR-CHT-03 | Envío por Enter | `Enter` envía, `Shift+Enter` conserva salto y el botón Enviar mantiene alternativa accesible | 100 % |
| TOR-CHT-04 | Selector de emoticonos legacy | Selector responsive de 20 emoticonos de ajedrez, estado y reacción | 100 % |
| TOR-CHT-05 | Historial recuperable | Historial durable paginado, orden estable, carga de anteriores y retención de 365 días | 100 % |
| TOR-CHT-06 | Tiempo real RTC | Hub autenticado, grupo autorizado, evento tipado/versionado y deduplicación por `eventId` | 100 % |
| TOR-CHT-07 | Recuperación tras desconexión | Rejoin y recarga HTTP tras reconectar, más sondeo de recuperación cada 15 segundos | 100 % |
| TOR-CHT-08 | Permisos de lectura | Público anónimo; privado sólo participante, invitado, propietario o rol elevado | 100 % |
| TOR-CHT-09 | Permisos de escritura | Participante activo, propietario de academia, Administrador o Arquitecto; retirado/externo reciben 403 | 100 % |
| TOR-CHT-10 | Torneo finalizado | Historial permanece visible y el compositor pasa a sólo lectura | 100 % |
| TOR-CHT-11 | Moderación | Propietario, Administrador o Arquitecto aplican borrado lógico auditable con tombstone visible | 100 % |
| TOR-CHT-12 | Idempotencia y abuso | `CommandId` único por torneo/autor, transacción serializable, intervalo durable y rate limit HTTP | 100 % |
| TOR-CHT-13 | Presentación responsive | Panel de 38 rem equivalente al legacy, scroll interno, autor/mensaje, composer fijo y adaptación tablet/móvil | 100 % |
| TOR-CHT-14 | Persistencia y esquema | `competition.TournamentChatMessages`, índices de cursor/idempotencia y FKs restrictivas | 100 % |

Legacy enviaba el payload transitorio `__RTC_ROUTING__tnmtId` y lo representaba como texto. ChessAI conserva el comportamiento observable —canal contextual, Enter, emoticonos, autor y mensaje— y cierra la brecha operativa con persistencia, paginación, autorización, moderación y recuperación. La migración reversible `20261124185617_AddTournamentChatTorCht` fue aplicada exclusivamente a `chess_local`.

Evidencia de cierre: dominio **3/3**, integración HTTP/SignalR/reconexión **2/2**, React de detalle/chat **5/5**, build API y build TypeScript/Vite correctos. Se verificaron anónimo, participante activo, retirado, administrador moderador, duplicado idempotente, borrado lógico y recuperación después de desconexión.

### TOR-RAT — ELO/rating — 100 %

| ID | Capacidad legacy | Estado ChessAI | Paridad | Evidencia de cierre |
| --- | --- | --- | ---: | --- |
| TOR-RAT-01 | Estado inicial por jugador y ritmo | `1500 / 350 / 0.06`, igual que `USUUsuario` y `JUGTipoPartida` | 100 % | Constantes de dominio y migración local de filas intactas |
| TOR-RAT-02 | Cuatro bolsas de ritmo | Bullet `3`, Blitz `1`, Rapid `2`, Classical `4` | 100 % | Política única `RatingContextPolicy` |
| TOR-RAT-03 | Fronteras por tiempo estimado | `inicial + incremento × 40`, cortes `179/479/1499` | 100 % | 7 fixtures de frontera |
| TOR-RAT-04 | Algoritmo Glicko-2 | `tau=0.5`, escala `173.7178`, foto previa de ambos jugadores | 100 % | Corpus ejecutado contra `glicko2.js` legacy |
| TOR-RAT-05 | Victoria, derrota y tablas | Puntajes `1`, `0` y `0.5` | 100 % | 3 vectores iniciales exactos |
| TOR-RAT-06 | Jugadores establecidos | Rating, RD y volatilidad diferentes por jugador | 100 % | 3 vectores asimétricos exactos |
| TOR-RAT-07 | Redondeo persistido | Elo entero, RD entero y volatilidad a 8 decimales con rango legacy | 100 % | Resultados `1662/290/.05999968`, `1500/290/.05999896`, `1338/290/.05999968` |
| TOR-RAT-08 | Elegibilidad de partidas | Sólo humano vs. humano, variante estándar y resultado soportado | 100 % | Dominio e integración de cancelación/no estándar |
| TOR-RAT-09 | Timeout y otros cierres | El resultado autoritativo usa el mismo cálculo, sin depender del motivo visual | 100 % | Cierre de juego y liquidación autoritativa común |
| TOR-RAT-10 | Idempotencia y concurrencia | Un cambio por partida/jugador; reintento devuelve snapshot durable | 100 % | Índice único, reintento HTTP y prueba SQL concurrente existente |
| TOR-RAT-11 | Inscripción y semilla de torneo | Usa el rating del ritmo del torneo, con fallback al rating base | 100 % | Integración contextual de inscripción y pairing |
| TOR-RAT-12 | Clasificación y operación | Live state, administración y standings usan el mismo contexto | 100 % | Proyección contextual compartida |
| TOR-RAT-13 | Ranking público | Orden Elo, partidas jugadas y `UserId`, como legacy | 100 % | Consulta estable por tipo `1..4` |
| TOR-RAT-14 | Historial auditable | Snapshot previo/posterior, delta, rival, RD, volatilidad, resultado y fecha | 100 % | `RatingChanges` inmutable y consulta personal |

La comparación no se hizo por aproximación. Se ejecutó directamente el archivo legacy de sólo lectura `ChessBoardEloTestExterno/glicko2.js` y sus resultados se fijaron como corpus dorado del dominio moderno. Los seis vectores numéricos coinciden en Elo, RD y volatilidad después de aplicar exactamente el redondeo de `ChessBattle.js`. Los límites de ritmo coinciden con `SP_ObtenerContextoEloPartida.sql`.

La migración de datos `20261124191936_AlignLegacyRatingDefaultsTorRat` fue aplicada exclusivamente a `chess_local`: normaliza de 1200 a 1500 sólo ratings sin partidas, sin alterar historiales ya disputados. Su reversión es deliberadamente por roll-forward auditado, porque convertir indiscriminadamente todo 1500 a 1200 dañaría valores legacy legítimos.

Evidencia de cierre: dominio completo **269/269** —incluidos **23/23** fixtures TOR-RAT—, integración focalizada de contexto, frontera de ritmo, cierre, reintento, cancelación, historial y orden de ranking **7/7**, React de batalla/torneo/rankings **25/25**, build API y build TypeScript/Vite correctos.

### TOR-UI — CSS, JavaScript y responsive — 100 %

| ID | Capacidad verificada | Resultado | Evidencia |
| --- | --- | ---: | --- |
| TOR-UI-01 | Encabezado y navegación pública/autenticada | 100 % | Comparación directa Legacy/ChessAI; marca, cuatro acciones y cuenta no se superponen. Matriz autenticada en 821, 954 y 1024 px. |
| TOR-UI-02 | Catálogo público | 100 % | Portada, contadores, búsqueda, filtros, tabla/tarjetas, estados, foco y acciones conservan el contrato efectivo de `ChessListTournament.css`. |
| TOR-UI-03 | Detalle de torneo | 100 % | Hero, regreso, información, podio, clasificación, estadísticas, rondas/partidas, inscripción y chat se reorganizan sin cortes en todos los rangos aprobados. |
| TOR-UI-04 | Visor de partida | 100 % | Tablero, cabecera, jugadores, relojes, jugadas y estado permanecen contenidos en escritorio, tablet y teléfono. |
| TOR-UI-05 | Operación administrativa | 100 % | Alta, edición, detalle, jugadores, emparejamiento y acciones usan los estados visuales y límites responsive del backoffice aprobado. |
| TOR-UI-06 | Interacción y accesibilidad | 100 % | Estados hover/focus/disabled, navegación por teclado, etiquetas y acciones recuperables cubiertos por React y Playwright. |
| TOR-UI-07 | Matriz responsive completa | 100 % | Playwright verifica 1920×1080, 1600×900, 1366×768, 1024×768, 768×1024, 430×932, 390×844 y 360×800, sin desborde horizontal ni controles inaccesibles. |

La capa responsive final de `TournamentCatalogPage.css` se trasladó desde las reglas efectivas de sólo lectura de legacy, incluyendo escritorio ancho, tablet, móvil y extra pequeño. En el encabezado autenticado se corrigió la colisión causada por el centrado absoluto heredado: entre 821 y 1024 px la marca, el menú y las acciones ocupan pistas independientes, mientras que los tamaños menores conservan el menú desplegable accesible. No se modificó legacy ni se requirió cambio de esquema o datos.

Evidencia de cierre: React focalizado **29/29**, Playwright TOR-UI **15/15**, build TypeScript/Vite correcto con **295 módulos**, y comparación visual autenticada Legacy/ChessAI en el mismo navegador.

### TOR-SEC — permisos y aislamiento — 100 %

| ID | Capacidad verificada | Resultado | Evidencia |
| --- | --- | ---: | --- |
| TOR-SEC-01 | Descubrimiento anónimo | 100 % | Sólo expone torneos `Public` en estado `Scheduled`, `Running` o `Finished`; `Private`, `Draft` y `Cancelled` responden como no encontrados. |
| TOR-SEC-02 | Actor de inscripción/retiro | 100 % | El usuario se obtiene exclusivamente del `sub` JWT; ningún contrato acepta un identificador de usuario aportado por el cliente. |
| TOR-SEC-03 | Invitación privada | 100 % | Código aleatorio de un uso, expiración, hash SHA-256 durable, canje autenticado, revocación y denegación posterior; la consulta administrativa nunca devuelve el código almacenado. |
| TOR-SEC-04 | Lectura privada autorizada | 100 % | Canje o participación activa habilitan detalle, rondas, clasificación, estado en vivo, partida y chat; el actor ajeno recibe `404` para evitar enumeración. |
| TOR-SEC-05 | Histórico y cancelación | 100 % | `Finished` público continúa legible y sin escrituras; `Cancelled` queda fuera de catálogo, detalle, tiempo real y chat. |
| TOR-SEC-06 | Propietario de academia | 100 % | Opera únicamente torneos con asignación durable a una academia propia; academia o torneo cruzados devuelven `404`. |
| TOR-SEC-07 | Administrador y Arquitecto | 100 % | Ambos son administración global; Arquitecto conserva además herramientas técnicas. Propietario, docente, alumno y general no escalan a operación global. |
| TOR-SEC-08 | Espectador HTTP/SignalR | 100 % | Antes de entregar snapshot o unir un grupo se verifica torneo público y pertenencia exacta de la partida; torneo privado y partida no enlazada se rechazan. |
| TOR-SEC-09 | Mutación de partida | 100 % | Los comandos de juego siguen ligados a los participantes autorizados y al estado activo; el espectador sólo recibe proyecciones. |
| TOR-SEC-10 | Chat y moderación | 100 % | Lectura privada exige acceso, escritura exige participante activo o moderador, torneo finalizado es sólo lectura y cancelado no se expone. |
| TOR-SEC-11 | Límites antiabuso | 100 % | Políticas por actor para inscripción/canje/retiro (30/min), heartbeat Arena (120/min), comandos/emparejamiento (30/min) y chat (12/min), con `429` y `Retry-After`. |
| TOR-SEC-12 | Matriz negativa y anti-enumeración | 100 % | Pruebas por rol, academia, invitación revocada, torneo privado, partida ajena y escritura no autorizada cubren las fronteras de API y hubs. |

La autorización de torneo usa dos niveles explícitos: `SystemAdministration` para Administrador/Arquitecto y `Backoffice` más asignación durable para propietarios. La interfaz replica la misma matriz; Arquitecto entra al backoffice global y no queda restringido al menú técnico. La seguridad efectiva permanece en API/persistencia, no en la visibilidad de botones.

Evidencia de cierre de ese corte: dominio completo **269/269** (incluye focalizado torneos/autorización **36/36**), integración de seguridad TOR-SEC **9/9**, React completo **710/710** (incluye capacidades/menú/rutas **31/31**), build API Release correcto y build TypeScript/Vite correcto con **295 módulos**. La corrida amplia de entonces detectó dos fixtures desactualizados; ambos quedaron corregidos y la regresión completa posterior pasó **437/437** durante el cierre de `TOR-TST`.

### TOR-TST — pruebas, recuperación y observabilidad — 100 %

| ID | Capacidad | Estado | Evidencia |
| --- | --- | ---: | --- |
| TOR-TST-01 | Regresión funcional completa | 100 % | Dominio **269/269**, API integración **437/437** y React **710/710**, sin omitidas. |
| TOR-TST-02 | Matriz Suizo | 100 % | Participantes impares, bye único y balanceado, empate 2/1/0, color, rival previo, avance y cierre automáticos están cubiertos en dominio e integración. |
| TOR-TST-03 | Matriz Arena | 100 % | Dos ciclos lobby→partida→resultado, rematch sin alternativa, rival alternativo, heartbeat vencido, final tardío y cierre están automatizados. |
| TOR-TST-04 | Inscripción bajo conflicto | 100 % | Último cupo concurrente SQL, idempotencia, retiro/reingreso, mínimo de partidas, Elo contextual, conflicto diario e invitación privada quedan cubiertos. |
| TOR-TST-05 | Tiempo real y recuperación | 100 % | Espectador y chat prueban múltiples conexiones, exclusión, desconexión, recuperación HTTP durable, rejoin y entrega posterior. |
| TOR-TST-06 | Carga reproducible | 100 % | **150** lecturas concurrentes de detalle público retornan 200, quedan contabilizadas en una plantilla acotada y no producen 5xx. |
| TOR-TST-07 | Observabilidad acotada | 100 % | `GET /api/v1/admin/operations/tournaments/readiness` está restringido a Administrador/Arquitecto y no expone IDs, correos ni query strings. |
| TOR-TST-08 | Alertas operativas | 100 % | Detecta lobby Arena vencido, referencia a partida huérfana, Suizo sin ronda activa y ronda pendiente de conciliación, con severidad, conteo y acción segura. |
| TOR-TST-09 | Recuperación durable | 100 % | Un estado `Running` se recupera desde un scope de persistencia independiente y el diagnóstico identifica la operación idempotente necesaria. |
| TOR-TST-10 | Gate y runbook | 100 % | `Test-TournamentOperationalGate.ps1` ejecuta pruebas/builds y valida el runbook de diagnóstico, recuperación, reversa y prohibición de SQL ad hoc. |

Los dos fixtures pendientes quedaron corregidos: el estado en vivo usa el rating inicial vigente de **1500** y el recorrido de academia siembra las tres partidas finalizadas requeridas por su configuración. La regresión de torneos/Arena pasó **46/46**, las cinco suites React focalizadas **17/17**, el build API Release terminó con cero advertencias/errores y Vite transformó **295 módulos**.

## 5. Brechas prioritarias

No quedan brechas funcionales abiertas dentro del inventario `TOR-*`. La aceptación QA/UAT, la restauración aprobada sobre copia aislada, el piloto, la publicación y el retiro legacy pertenecen a la migración maestra y no se infieren de este 100 % local.

## 6. Ruta recomendada de implementación

1. Ejecutar `scripts/Test-TournamentOperationalGate.ps1` antes de cada artefacto candidato.
2. Adjuntar la evidencia del gate y el diagnóstico de readiness al QA/UAT del ambiente objetivo.
3. Mantener la recuperación de base, piloto, reconciliación y reversa como aprobaciones separadas de publicación.

## 7. Archivos principales revisados

### Legacy, sólo lectura

- `XMLModelProvider/Templates/PageTemplates/Chess/ChessCreateTournament/*`
- `XMLModelProvider/Templates/PageTemplates/Chess/ChessListTournament/*`
- `XMLModelProvider/Templates/PageTemplates/Chess/ChessInfoTournament/*`
- `XMLModelProvider/Templates/PageTemplates/svc/services/TORTorneoService.js`
- `Environments/Chess/Tables/TORTorneo.xml`
- workflows `UnirseTorneoJugador`, `SalirTorneoJugador`, `CrearPartidaTorneo`, `EmparejarTorneoSuizo`, `PostProcesarPartidaTorneo`, `FinalizarPartidaConElo` y consultas en vivo;
- procedimientos `SP_UnirseTorneoJugador`, `SP_CrearPartidaTorneoArena`, `SP_EmparejarTorneoSuizo`, `SP_PostProcesarPartidaTorneo`, `SP_FinalizarPartidaConElo` y relacionados.

### ChessAI

- `apps/chess-web/src/routes/TournamentCatalogPage.tsx/.css`
- `apps/chess-web/src/routes/TournamentDetailsPage.tsx/.css`
- `apps/chess-web/src/routes/TournamentSpectatorPage.tsx`
- `apps/chess-web/src/routes/AdminTournamentOperationsPage.tsx`
- `apps/chess-web/src/routes/AdminContentPage.tsx`
- `server/Chess.Api/Controllers/*Tournament*`
- `server/Chess.Api/Hubs/TournamentSpectatorHub.cs`
- `server/Chess.Infrastructure/Persistence/TournamentService.cs`
- `server/Chess.Infrastructure/Persistence/TournamentOperationsService.cs`
- `server/Chess.Infrastructure/Persistence/ArenaTournamentService.cs`
- `server/Chess.Infrastructure/Persistence/RatingService.cs`
- `server/Chess.Domain/Backoffice/BackofficeModels.cs`
- `server/Chess.Domain/Competition/TournamentRounds.cs`

## 8. Conclusión

ChessAI tiene cerradas al **100 %** todas las familias `TOR-ADM`, `TOR-CFG`, `TOR-VIS`, `TOR-REG`, `TOR-ARE`, `TOR-SWZ`, `TOR-GAM`, `TOR-RTM`, `TOR-CHT`, `TOR-RAT`, `TOR-UI`, `TOR-SEC` y `TOR-TST`. La paridad funcional local ponderada de torneos queda en **100 %**. Esto no modifica por sí solo el 50 % de implementación global de la migración maestra ni autoriza QA/UAT, publicación, recuperación de base, piloto o corte legacy.
