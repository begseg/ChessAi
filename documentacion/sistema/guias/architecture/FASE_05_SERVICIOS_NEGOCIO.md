# Fase 05 — Servicios de negocio ChessFace

Fecha: 2026-11-06 (America/Lima)  
Estado: auditoría inicial, cuarenta y seis cortes funcionales verificados y reservas durables de partida directa/matchmaking comprobadas por carrera SQL. No constituye paridad legacy ni habilita proveedores externos.

El [corte local de avance](FASE_05_CORTE_LOCAL_20261106.md) consolida el porcentaje verificable en **85%** y los insumos externos que impiden aumentar esa cifra de manera honesta.

## Regla de ejecución

Este inventario se construyó sobre el sistema nuevo. Legacy no se escribió, ejecutó ni usó como dependencia en esta fase. `chess_local` es el único almacén modificable y en este primer corte no fue necesaria una migración: se endurecieron contratos y reglas de exposición sin cambiar el esquema.

## Corte 05.46 — creación idempotente de sesiones Rush

Iniciar Rush congela una selección balanceada de ejercicios para el jugador. Si el navegador pierde la respuesta y repite la misma intención, crear dos sesiones cambiaba indebidamente la exposición de puzzles y dejaba una segunda sesión activa que el jugador no pidió.

`CreateRushRequest` y `RushSession` incorporan una `commandId` opcional. La migración reversible `20261106054157_AddRushSessionCommandId` crea el índice filtrado único por jugador y comando. El servicio revisa el replay dentro de su transacción serializable y, si dos scopes compiten, recupera exclusivamente esa colisión durable; una intención distinta, sin embargo, conserva la posibilidad de iniciar otro Rush con su propia selección. La interfaz genera la clave al pulsar, bloquea el botón durante la petición y la conserva para reintentar un fallo incierto.

Verificación: dominio `RushSessionTests` 3/3; API 1/1 con replay HTTP de la misma sesión; React `TrainingPage` 6/6; y carrera SQL Server 1/1 que ejecuta dos scopes con la misma clave más cuatro intenciones independientes, conservando cinco sesiones y cinco conjuntos de puzzles sin intersección. La migración fue aplicada sólo a `chess_local`; EF no presenta diferencias pendientes. Legacy no se modificó ni se declara paridad.

## Corte 05.45 — creación idempotente de retos Battle Rush

Crear un reto Battle Rush construye su agregado y congela la lista balanceada de ejercicios. Si el navegador perdía la respuesta y reenviaba la petición, el sistema podía crear un segundo reto válido con una segunda selección de puzzles, aunque la intención del jugador era una sola.

`CreateBattleRushRequest` y `BattleRush` incorporan una `commandId` opcional. La migración reversible `20261106053736_AddBattleRushCommandId` establece un índice filtrado único por retador y comando. El servicio comprueba el replay dentro de la transacción serializable y recupera únicamente esa colisión durable; en ambos casos devuelve el reto original y sólo el primer commit publica la actualización realtime. Un nuevo clic después de un éxito genera una clave nueva, por lo que todavía permite retos separados cuando el usuario lo decide.

En React, el botón de reto se bloquea durante la llamada y conserva la clave si falla el transporte. La selección de rival o dificultad forma parte de la intención visible: si cambia, se crea un comando nuevo. No se cambian la dificultad, el origen, la selección balanceada, las reglas terminales ni el ranking de Battle Rush.

Verificación: `BattleRushTests` 5/5; integración API 1/1 con replay del mismo reto; carrera SQL Server 1/1 que ejecuta dos scopes con la misma clave y luego cuatro intenciones distintas, conservando cinco retos y cinco conjuntos de puzzles sin intersección. La migración fue aplicada sólo a `chess_local`; EF no presenta diferencias pendientes. Legacy no se modificó ni se declara paridad.

## Corte 05.44 — reintento idempotente de ejercicios de entrenamiento

Los intentos normales protegían correctamente el máximo de respuestas mediante transacción serializable, pero una respuesta HTTP perdida podía llevar al navegador a enviar la misma jugada otra vez y consumir un cupo legítimo del ejercicio. No era correcto deducir si se trataba de un replay a partir del texto: un alumno puede responder deliberadamente lo mismo en intentos distintos.

`SubmitTrainingPuzzleAttemptRequest` admite una `commandId` opcional y `TrainingPuzzleAttempt` la guarda. La migración reversible `20261106053031_AddTrainingPuzzleAttemptCommandId` añade el índice filtrado único `(PuzzleId, UserId, CommandId)`. Dentro de la misma frontera serializable, el servicio devuelve el intento durable si la clave ya existe; ante una colisión entre scopes recupera sólo ese índice y conserva los errores funcionales de intento agotado o ejercicio resuelto para una intención nueva.

La pantalla de entrenamiento genera una clave por respuesta, impide un segundo clic mientras espera y la conserva si falla el transporte, de modo que el reintento no consume otro intento. Cambiar la respuesta crea una nueva intención. Las reglas de respuesta, dificultad, selección, ranking, Rush y Battle Rush no fueron modificadas.

Verificación: dominio `TrainingPuzzleAttemptTests` 2/2; API 1/1, incluido replay correcto de una respuesta ya resuelta y rechazo de una intención nueva; React `TrainingPage` 6/6; y carrera SQL Server 1/1, que conserva el límite entre intenciones distintas y devuelve el intento 1 a dos scopes con la misma clave. La migración se aplicó sólo a `chess_local`; EF confirmó cero diferencias pendientes. No se modificó legacy ni se declara paridad legacy.

## Corte 05.43 — idempotencia durable de mensajes de aula

Una pérdida de respuesta HTTP o dos clics sobre el mismo envío podían crear dos filas de chat: el aula ya serializaba su estado `Open`, pero no identificaba una intención de envío. El riesgo afectaba a alumno, docente y propietario de academia, así como al consumidor realtime que podía recibir más de un evento para la misma intención.

`SendClassroomMessageRequest` admite una `commandId` opcional para conservar compatibilidad con consumidores locales históricos. Cuando se proporciona, `ClassroomMessage` la conserva y la migración reversible `20261106052121_AddClassroomMessageCommandId` agrega el índice filtrado único `(ClassroomSessionId, SenderUserId, CommandId)`. Los tres escritores autorizan y verifican el aula abierta dentro de su transacción serializable; luego recuperan un mensaje existente o, si la carrera la gana otro scope, releen exclusivamente la colisión de ese índice. El replay devuelve el mismo DTO y no vuelve a publicar realtime.

`/mensajes` crea una clave con `crypto.randomUUID`, deshabilita el segundo envío mientras espera y conserva la misma clave para un reintento tras un fallo incierto. Si el usuario cambió de conversación mientras llega la respuesta, no mezcla el mensaje ni borra el borrador de la conversación actualmente visible.

Verificación: dominio `ClassroomMessageTests` 2/2, integración de aula 33/33 —incluido replay HTTP que publica una sola vez—, carrera SQL Server 1/1 con dos scopes y una sola fila durable, y React `MessagesPage` 4/4. La migración se aplicó sólo a `chess_local`; EF confirmó cero diferencias pendientes. No se modificó legacy ni se habilitó chat social, proveedor, moderación o paridad legacy.

## Corte 05.42 — bandeja de mensajes de aula con recuperación realtime

La bandeja de alumno consultaba el historial HTTP, pero no se unía a `ClassroomHub`: los mensajes nuevos exigían recargar y la respuesta HTTP de un envío podía duplicarse al incorporar realtime en otro consumidor. Además, ofrecía el formulario en aulas cerradas aunque el servidor debía rechazarlo.

`MessagesPage` se suscribe únicamente a la sesión actualmente seleccionada y durablemente `Open`, reutilizando el hub autenticado y el envelope `classroom.message`. Los eventos se deduplican y ordenan por el identificador/hora durable; en reconexión vuelve a unirse y recupera el historial autorizado. La respuesta al envío usa el mismo merge, por lo que un evento propio y la respuesta HTTP no generan dos mensajes. Para sesiones `Closed` o `Cancelled` conserva el historial y deja la pantalla explícitamente en solo lectura, sin intentar una escritura que el ciclo de vida rechaza.

Las regresiones React `MessagesPage` pasaron 3/3 y el build Vite pasó. Este corte reutiliza autorización, API, persistencia y publicación existentes; no abre mensajería social directa, presencia, moderación ni proveedor externo, que continúan sujetos a decisión funcional y de Seguridad. No hay migración EF ni acceso/escritura legacy.

## Corte 05.41 — anulación idempotente de partida persistida sin movimientos

La práctica local ya separaba **Anular** de **Abandonar**, pero una partida persistida sólo exponía la rendición. Esto asignaba un resultado competitivo incluso si nadie había movido una pieza, y no distinguía una partida de torneo, cuya liquidación pertenece a rondas y clasificaciones.

`Game.CancelBeforeFirstMove` deja la partida en `Cancelled`, sin resultado ni cambio de Elo, sólo cuando conserva `ExpectedPly = 0`. `GameService.CancelBeforeFirstMoveAsync` exige participación, excluye cualquier partida enlazada a `TournamentPairings`, vuelve idempotente un replay ya cancelado y, ante una carrera EF, sólo devuelve el estado durable si la ganadora ya quedó `Cancelled`. La expiración del reloj conserva su circuito autoritativo de resultado, rating y publicación; no se reinterpreta como anulación. La carrera SQL Server de dos cancelaciones pasó 1/1 contra `chess_local`: ambas reciben el mismo snapshot cancelado, no quedan reservas de jugadores ni cambios de rating.

La API autenticada `POST /api/v1/games/{id}/cancel` responde conflictos explícitos para partida iniciada o de torneo. `GameReplayPage` muestra **Anular partida** antes de la primera jugada y **Abandonar partida** desde la primera jugada, sin cambiar el diseño global del frontoffice. Las regresiones pasaron: dominio 9/9, API 4/4 y React 10/10; además de la idempotencia y los rechazos, la API comprueba que la anulación libera ambas reservas activas y permite crear otra partida directa. El build Vite también pasó. No hay migración EF, proveedor externo, acceso/escritura legacy ni declaración de paridad.

## Corte 05.38 — replay de fragmento de grabación con frontera exacta

`AppendChunkAsync` trataba toda excepción `DbUpdateException` como si fuese el replay idempotente de una secuencia ya persistida. Esa amplitud podía ocultar un fallo de almacenamiento o integridad que no representa una repetición del mismo fragmento.

La recuperación quedó condicionada exclusivamente al índice único `IX_ClassroomRecordingChunks_ClassroomRecordingId_Sequence`. Tras esa colisión conocida, limpia el tracking y obtiene la cabecera durable; cualquier error distinto se propaga. La carrera `ClassroomRecording_ConcurrentSameFragmentPersistsOneChunkAndReturnsTheDurableRecording` pasó 1/1 contra `chess_local`, con dos scopes y un único fragmento durable. Build Release aislado y la guardia `Test-Phase5BusinessServices.ps1` pasaron. No hubo migración EF, acceso a legacy ni proveedor externo.

## Corte 05.37 — inicio de grabación de aula con recuperación acotada

El inicio de grabación ya usaba una transacción `Serializable` y un índice filtrado que admite una sola cabecera `Recording` por aula. La auditoría encontró que recuperaba cualquier `DbUpdateException` como si fuera la colisión esperada, ocultando errores ajenos y dejando un deadlock SQL Server `1205` sin recuperación explícita.

`ClassroomRecordingService.StartAsync` ahora recupera sólo el índice `IX_ClassroomRecordings_ClassroomSessionId_Status` como replay de grabación activa. El `1205` reintenta únicamente la transacción previa al commit, con máximo tres intentos, limpieza de tracking y backoff; la publicación realtime queda fuera de ese límite para evitar una actualización duplicada después de una persistencia correcta.

`ClassroomRecording_ConcurrentStartsReturnOneDurableRecording` pasó 1/1 contra `chess_local` con dos scopes independientes y una única cabecera durable. Build Release aislado y guardia Fase 05 pasaron. No hay migración EF, proveedor, media externa ni paridad legacy.

## Corte 05.35 — recuperación acotada de deadlock en escrituras concurrentes de aula

La regresión SQL serializada detectó cuatro operaciones de aula que ya usaban transacciones `Serializable`, pero propagaban directamente el deadlock transitorio SQL Server `1205`: ingreso de alumno, asistencia por docente, asistencia por propietario y creación de tarea por propietario. El reintento no se aplica a conflictos funcionales, duplicados ni errores de base ajenos.

`StudentLearningService.JoinClassroomAsync`, `TeachingService.RegisterAttendanceAsync`, `AcademyAdministrationService.RegisterClassroomAttendanceAsync` y `AcademyAdministrationService.CreateClassroomAssignmentAsync` ahora envuelven toda su transacción en un máximo de tres intentos. Sólo cuando el proveedor es SQL Server y la cadena de excepciones contiene `SqlException.Number == 1205` limpian el tracking EF y esperan un backoff breve antes de repetir. Se conservan las fronteras existentes de idempotencia por índice único, los conflictos de dominio y el commit antes de cualquier publicación.

Las cuatro carreras SQL Server focalizadas pasaron 4/4 contra `chess_local`. El diagnóstico inicial de 12 fallos XML correspondía al corte Fase 04 `TableContractId` antes de aplicarse; tras la migración local revisada y la incorporación de la carrera de chat, la agregada serial `SqlServerEnrollmentConcurrencyTests` pasó 60/60. No se creó migración Fase 05 ni se accedió a legacy.

## Corte 05.36 — recuperación acotada de deadlock en chat de aula

Los emisores de chat de alumno, docente y propietario ya mantenían una transacción `Serializable` que validaba el aula abierta antes de insertar y publicar el mensaje. Bajo presión SQL Server, sin embargo, podían exponer un deadlock transitorio `1205` aunque no existiera una contradicción de negocio.

`StudentLearningService.SendClassroomMessageAsync`, `TeachingService.SendMessageAsync` y `AcademyAdministrationService.SendClassroomMessageAsync` envuelven ahora sólo la transacción previa al commit en el reintento local existente: como máximo tres intentos, exclusivamente `SqlException.Number == 1205` en SQL Server, limpieza del tracking obsoleto y backoff breve. La recarga y publicación posteriores al commit no se reintentan, evitando insertar un segundo mensaje si el primero ya quedó durable. No se absorben cierres de aula, autorización, fallos de integridad ni otras excepciones de persistencia.

`TeacherClassroomChat_ConcurrentMessagesPersistBothDurably` pasó 1/1 contra `chess_local` con dos scopes independientes y verificó dos mensajes diferentes persistidos. El build Release aislado de integración finalizó sin advertencias ni errores, `Test-Phase5BusinessServices.ps1` comprueba los tres envoltorios y la agregada SQL completa pasó 60/60. La prueba de orden de lotes XML que acompañó la regresión persiste ahora sus dos lotes en commits separados, ya que un único `AddRange` no garantiza orden de secuencia SQL. No hay migración EF, cambio de proveedor, paridad legacy ni cambio porcentual.

## Matriz de capacidades auditadas

| Vertical | Capacidades observadas | Estado local | Brecha / límite para cierre |
| --- | --- | --- | --- |
| Juego | desafíos, aceptar/rechazar/cancelar, partida persistida, jugadas legales, reloj autoritativo, rendición, revancha, replay, Elo, notificación y SignalR privado | Verificado y reforzado localmente | Variantes/ritmos no estándar y reglas legacy ambiguas siguen bloqueadas por `CON-007`/`CON-020`. |
| Academia y aula | Academia→Curso→Oferta→Matrícula→Sesión; asistencia, Jitsi configurado, chat con replay idempotente, tablero/anotaciones, tareas, intentos, rúbricas, feedback y grabación local fragmentada | Verificado localmente | Política proveedor/Jitsi, ACL/JWT y grabación externa no están aprobadas (`CON-017`); no se inventan. |
| Pagos | términos de oferta, matrícula, referencia manual, revisión, aprobación/rechazo, activación, suscripción pendiente y auditoría | Verificado localmente para pago manual | No hay checkout, proveedor, webhook, crédito, reembolso ni conciliación; quedan bloqueados por contrato/sandbox/aprobaciones (`CON-010`). |
| Entrenamiento | catálogo, puzzle/intentos con replay idempotente, progreso, creación de Rush con replay idempotente, creación/cancelación/expiración de Battle Rush y realtime autorizado | Verificado localmente | Reglas pedagógicas, ranking final y terminación de Battle requieren decisión (`CON-021`). |
| Perfil y social | perfil, avatar, preferencias, rating personal, amistad unidireccional, sesión/revocación y auditoría HTTP | Parcial, primer corte Fase 5 aplicado | Privacidad, bloqueo, presencia, mensajería, consentimiento e identidad social requieren decisión funcional/seguridad. |
| Media | avatar gestionado, logo/banner de academia, validación MIME/firma/tamaño, reemplazo atómico, fragmentos/retención de grabación de aula | Parcial, primer corte Fase 5 aplicado | Almacenamiento administrado, antimalware y política de retención de imágenes necesitan proveedor/política aprobados. |

La clasificación **verificado localmente** significa que existen implementación tipada, autorización y pruebas propias; no significa equivalencia legacy ni aceptación de negocio. Los elementos marcados **parcial** tienen una brecha concreta, no una capacidad duplicada.

## Corte 05.01 — frontera de avatar gestionado

La auditoría detectó una incoherencia: el cliente ya cargaba avatares mediante `POST /api/v1/session/avatar` con validación de formato y almacenamiento local controlado, pero `PUT /api/v1/session/profile` también aceptaba una URL HTTP arbitraria. Eso permitía que una escritura genérica introdujera un recurso externo sin pasar por la frontera de media.

Se separaron las responsabilidades:

- `UpdateProfileRequest` contiene sólo `DisplayName`; actualizar perfil no acepta ni modifica ruta de avatar.
- `UserAccount.UpdateProfile` actualiza únicamente datos visibles de texto.
- `UserAccount.SetManagedAvatar` exige una ruta perteneciente al usuario bajo `/uploads/avatars/{userId}/`.
- Las respuestas de sesión y amistad exponen `PublicAvatarUrl`, que devuelve `null` si algún registro histórico contiene una URL no gestionada; React aplica la misma lista permitida antes de renderizar una imagen, como defensa ante estado cliente obsoleto o manipulado.
- La carga autenticada mantiene validación de MIME, firma PNG/JPEG/WebP, límite de tamaño, directorio por propietario, nombre no predecible, reemplazo y eliminación segura del archivo anterior.

No se eliminan ni reinterpretan datos históricos: una URL externa preexistente deja de exponerse; no se ejecuta ninguna migración de datos sin política/propietario aprobados.

## Contratos y autorización

Las APIs continúan devolviendo DTOs de `Chess.Contracts`, no entidades EF. La autorización permanece en servidor: usuario autenticado para perfil/media; propiedad de academia o administrador para academia/cobros; docente/matrícula activa para aula; participantes para juego/Battle; y políticas administrativas explícitas para operaciones globales.

El primer corte no modifica permisos de frontoffice ni el diseño aprobado. La pantalla de Perfil conserva su formulario y usa la carga de avatar separada; React ya no envía una URL de avatar con el cambio de nombre.

## Verificación reproducible del corte 05.01

```powershell
dotnet test tests/Chess.Domain.Tests/Chess.Domain.Tests.csproj --no-restore --filter FullyQualifiedName~UserAccountTests
dotnet test tests/Chess.Api.IntegrationTests/Chess.Api.IntegrationTests.csproj -c Release --no-build --no-restore --filter "FullyQualifiedName~ProfileUpdate|FullyQualifiedName~AuthenticatedAvatarUpload"
npm run test --prefix apps/chess-web -- --run src/routes/ProfilePage.test.tsx
npm run build --prefix apps/chess-web
pwsh ./scripts/Test-Phase5BusinessServices.ps1
```

Resultados del corte: 7 pruebas de dominio, 4 de API, 6 de React y build Vite correctos. El script estructural verifica que el contrato genérico no contenga avatar, que el setter gestionado y la proyección segura existan y que la aplicación no introduzca una URL externa mediante la ruta de perfil. La prueba React cubre además que una URL externa retenida en estado cliente no genere una etiqueta `img`.

## Siguiente corte priorizado

## Corte 05.30 — baja social idempotente bajo concurrencia

La relación social local es direccional y su eliminación ya devolvía éxito si no existía al comienzo de la solicitud. La auditoría detectó que dos solicitudes simultáneas podían leer la misma relación y que la segunda recibiera una excepción de concurrencia al persistir una eliminación ya realizada por la primera.

`SocialService.RemoveFriendAsync` ahora maneja exclusivamente `DbUpdateConcurrencyException`: limpia la entidad obsoleta y vuelve a comprobar la relación durable. Si ya no existe, responde con éxito idempotente; si aún existe, propaga el fallo real. No cambia los límites de privacidad, búsqueda, presencia, mensajería ni consentimiento.

La integración HTTP confirmó que una repetición de `DELETE` devuelve `204`; la carrera SQL con dos scopes dejó cero relaciones y ambas operaciones finalizaron correctamente. No se requiere migración EF, no se modificó `chess_local` fuera de los datos desechables de prueba y legacy no fue conectado ni modificado.

## Corte 05.31 — cancelación idempotente de matchmaking bajo concurrencia

La cancelación de cola ya rechazaba que otro usuario alterase el ticket, pero dos cancelaciones simultáneas del mismo jugador podían competir sobre la `rowversion`: una ganaba y la otra devolvía un conflicto técnico, aunque el desenlace durable ya fuera `Cancelled`.

- `GameMatchmakingTicket.Cancel` admite la repetición cuando el ticket ya está `Cancelled`, preservando el control de propietario para cualquier otro actor.
- `MatchmakingService.CancelAsync` recupera únicamente `matchmaking.concurrent_update`, vuelve a consultar el ticket y responde éxito sólo si su estado durable es `Cancelled`; otros desenlaces continúan como conflicto real.
- `MatchmakingStore.SaveChangesAsync` limpia el snapshot obsoleto del `DbContext` antes de propagar ese conflicto, por lo que la relectura no puede ser satisfecha por la entidad previamente rastreada.

La integración HTTP comprobó dos `POST /api/v1/game-matchmaking/cancel` consecutivos con el mismo ticket `Cancelled`. La prueba SQL Server usa dos scopes independientes y confirma que ambas cancelaciones devuelven ese ticket y que la fila persistida termina `Cancelled`. No hay migración EF ni cambio de modelo; los datos de prueba fueron desechables en `chess_local`. Esto no define variantes, ritmos, pairing, torneo/Arena, proveedor, paridad legacy ni aceptación de negocio.

## Corte 05.32 — retención de grabaciones idempotente entre workers

La retención local tomaba todas las grabaciones vencidas, escribía el evento de auditoría y eliminaba fragmentos/cabecera. Dos workers podían seleccionar la misma fila vencida antes de borrar: uno completaba y el segundo encontraba una colisión de borrado o podía intentar duplicar la evidencia de retención.

- `ClassroomRecordingRetentionEvents.ClassroomRecordingId` es ahora único mediante la migración reversible `20261105211315_AddClassroomRecordingRetentionAuditUniqueness`; cada grabación purgada conserva exactamente una evidencia de retención.
- La selección, auditoría y borrado se ejecutan dentro de una transacción SQL `Serializable`. El worker que llega después vuelve a observar el conjunto vacío y devuelve `0` en vez de fallar o duplicar un audit.
- El reintento está acotado a tres intentos y sólo para el deadlock transitorio `1205` de SQL Server; limpia el tracking EF antes de reintentar, sin convertir otros fallos en éxito.

El preflight no encontró auditorías duplicadas antes de aplicar la migración y el migrador local terminó con 91 migraciones, 0 pendientes y 0 diferencias de modelo. La prueba de retención normal pasó 1/1 y la carrera SQL Server de dos scopes pasó 1/1: la suma de borrados fue uno, existe un único audit y no quedan cabecera ni fragmentos. Sólo `chess_local` recibió la migración y los datos de prueba se eliminaron. Este corte no habilita almacenamiento administrado, antimalware, política aprobada de retención, proveedor, datos legacy ni paridad.

## Corte 05.33 — alta social idempotente sólo ante su índice direccional

El alta de amistad ya volvía a consultar la relación durable tras un `DbUpdateException`, pero la captura era demasiado amplia: un error de persistencia no relacionado podía tratarse como replay si una relación aparecía durante la misma ventana.

`SocialService.AddFriendAsync` ahora recupera exclusivamente la violación del índice único `IX_UserFriends_UserId_FriendUserId`. Tras limpiar el tracking relee la relación sólo para ese caso de duplicidad; cualquier otra excepción de base se conserva para observabilidad y respuesta de error. La carrera SQL Server existente de dos scopes pasó 1/1 y dejó exactamente una amistad direccional. No se requiere migración EF porque el índice ya formaba parte del esquema local. Este corte no cambia privacidad, bloqueo, presencia, mensajería, identidad externa, legacy ni paridad.

## Corte 05.34 — purga de retención inmediata al arrancar el worker

El worker de retención tenía una periodicidad correcta de doce horas, pero esperaba el primer tick. Tras un reinicio, una grabación ya vencida podía conservarse hasta doce horas pese a que la política técnica local ya ordenaba purgarla.

`ClassroomRecordingRetentionWorker` ejecuta ahora el mismo límite seguro de purga una vez al iniciar y mantiene luego la periodicidad de doce horas. Los errores no cancelan el servicio: se registran como antes y el worker continúa al siguiente ciclo; una cancelación de apagado se trata por separado. La prueba `ClassroomRecordingRetentionWorker_PurgesOnceAtStartup` pasó 1/1 con un servicio scoped controlado y verifica una llamada antes de esperar el timer. No hay migración EF, cambio de datos de producción, proveedor, política externa ni paridad legacy.

## Corte 05.26 — suscripción realtime docente limitada a aula abierta

El servidor ya exige que una nueva unión a `ClassroomHub` corresponda a una sesión durable `Open`. La auditoría React detectó que `TeacherPage` intentaba llamar `JoinClassroom` sobre toda la lista asignada, incluidas sesiones cerradas o canceladas, y descartaba indistintamente cualquier error. El cliente ahora construye la lista de IDs `Open` antes de iniciar/reconectar SignalR; la recuperación posterior a reconexión usa la misma lista. La consulta histórica sigue por HTTP autorizado y no se oculta ni se altera.

El build Vite pasó y `Test-Phase5BusinessServices.ps1` exige la condición de estado en la pantalla docente. No se requiere migración EF ni se declara proveedor/Jitsi, ACL/JWT, grabación externa, equivalencia legacy o paridad aceptada.

## Corte 05.27 — cancelación segura de intención de suscripción local

La auditoría de pagos encontró que la cancelación de matrícula protegía referencias manuales, pero una matrícula recurrente podía ser cancelada dejando una fila `EnrollmentSubscription` en `PendingProvider`. Esa fila es sólo una intención local todavía sin proveedor; mantenerla activa era inconsistente y podía confundir la operación administrativa.

`CancelMyEnrollmentAsync` ahora incluye la suscripción dentro de la misma transacción serializable. Si permanece en `PendingProvider` y no tiene referencia externa, la marca `Cancelled` junto con la matrícula. Si ya existe referencia de proveedor (`PendingAuthorization` o posterior), la operación devuelve el conflicto explícito `subscription.provider_cancellation_required`: el sistema no finge cancelar una suscripción que requeriría coordinación externa.

Las pruebas de dominio cubren ambos estados y la integración HTTP confirma matrícula recurrente, rechazo de pago manual, cancelación local y ambas filas persistidas como `Cancelled`. No se creó migración EF ni se invocó proveedor, sandbox, webhook, crédito o reembolso.

## Corte 05.28 — header público sin desbordamiento a 320 px

La verificación visual local encontraba que la landing pública excedía el viewport mínimo soportado: el header alcanzaba 373 px de ancho para una pantalla de 320 px. El problema se concentraba en el logotipo de dos piezas, la acción de registro y el disparador del menú móvil.

Se conserva el logotipo aprobado completo —marca y wordmark— y la acción de registro. Sólo bajo 375 px se compactan sus dimensiones, los espacios y el padding del CTA para que las tres acciones permanezcan disponibles sin scroll horizontal. El test Playwright público dejó de estar omitido y comprueba 320, 768 y 1440 px.

No cambia contrato, autorización, dato persistido ni esquema EF. La corrección es de presentación local; no declara equivalencia visual contra legacy ni sustituye las capturas/QA aprobadas.

## Corte 05.29 — fixture de privacidad Jitsi alineado con proveedor configurado

La regresión local de privacidad de aula construía una sala con `meet.jit.si`, aunque la aplicación tiene configurado y valida `jitsi2.lexonlms.com`. La proyección segura debe devolver vacío cuando una URL durable no coincide con el proveedor y sala canónica; por tanto, el fallo no justificaba relajar esa defensa.

El fixture ahora crea la sala mediante el mismo dominio configurado y espera su URL canónica sólo después de que la matrícula esté activa y el aula abierta. El caso focalizado pasó 1/1 en build Release aislado; la regresión completa posterior pasó dominio 132/132, integración 278/278 y React 120/120. No se abre sala externa, no se configura ACL/JWT y no se invoca Jitsi.

El pase agregado local no reemplaza las pruebas SQL dedicadas de concurrencia ni constituye aprobación de proveedor o paridad legacy.

## Corte 05.02 — disponibilidad de jugadores en creación directa

La auditoría de creación de partida encontró que el flujo de desafíos comprobaba que ambos jugadores estuvieran libres, pero `POST /api/v1/games` comprobaba únicamente que ambas cuentas existieran y estuvieran activas. En consecuencia, una invocación directa y secuencial podía abrir otra partida para un jugador que ya estaba en juego.

- `GameService.CreateAsync` consulta la disponibilidad de ambos participantes antes de crear la partida y devuelve el conflicto estable `game.player_busy` si alguno tiene una partida activa.
- `DomainExceptionStatus` expone ese conflicto como HTTP `409`, sin confundirlo con un jugador inexistente o no autorizado.
- La migración reversible EF `20261105115102_AddActiveGameAvailabilityIndexes` sustituye los índices históricos de jugador por índices filtrados a `[Status] = 'Active'` en ambos colores. No transforma datos ni toca legacy; `Down` restituye exactamente los dos índices no filtrados.
- Se aplicó exclusivamente a `chess_local` tras verificar 69 migraciones conocidas, una pendiente y cero diferencias de modelo. La revalidación posterior informó cero pendientes y cero diferencias.

La corrección cubre el camino directo secuencial. La exclusión entre procesos para creación directa sigue siendo una brecha de concurrencia separada: requerirá una decisión de arquitectura para escoger una reserva durable por jugador o serialización transaccional, sin afirmar que un índice no único resuelva por sí solo una carrera.

## Verificación reproducible del corte 05.02

```powershell
dotnet test tests/Chess.Api.IntegrationTests/Chess.Api.IntegrationTests.csproj -c Release --no-restore --filter "FullyQualifiedName~GameCreation|FullyQualifiedName~AuthenticatedWrite_AuditsOnlyTheValidatedCorrelationIdentifier|FullyQualifiedName~GameRealtimeTests|FullyQualifiedName~TournamentSpectatorRealtimeTests" -v:q
dotnet test tests/Chess.Domain.Tests/Chess.Domain.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~Games" -v:q
npm run test --prefix apps/chess-web -- --run src/routes/GamePage.test.tsx src/routes/GameReplayPage.test.tsx src/routes/TournamentSpectatorPage.test.tsx
pwsh ./scripts/Test-Phase5BusinessServices.ps1
```

Resultados: 5 pruebas de integración API, 14 de dominio y 20 de React correctas. La consulta de migrador posterior a la aplicación confirmó `pendingCount=0` y `modelDifferenceCount=0` en `chess_local`.

## Corte 05.03 — revocación durable para operadores de grabación

La auditoría de aula encontró una diferencia entre dos fronteras del mismo recurso: `ClassroomHub` verificaba que un docente asignado conservara el rol `Teacher`, mientras el servicio HTTP de grabaciones aceptaba al docente asignado sólo por su identificador. Una revocación de rol podía bloquear la sala realtime y aun así permitir iniciar, leer o descargar grabaciones.

- `ClassroomRecordingService.SessionForOperatorAsync` exige ahora el rol durable `Teacher` para el docente asignado; propietario de academia y administrador conservan sus vías explícitas.
- La respuesta sigue siendo `404` para un operador no autorizado, evitando revelar el recurso de aula.
- La prueba de revocación conecta al docente, elimina su rol durable y comprueba tanto el rechazo del hub como `POST /recordings` denegado. La cobertura de grabaciones existente mantiene las rutas de docente válido, propietario, administrador, ajeno y docente de otra academia.

No se requiere migración: no cambió el modelo EF ni datos persistidos. No se creó ni abrió reunión Jitsi; el proveedor, JWT/ACL, ciclo de sala y capturas por rol de legacy siguen explícitamente bloqueados por `CON-017`.

## Verificación reproducible del corte 05.03

```powershell
dotnet test tests/Chess.Api.IntegrationTests/Chess.Api.IntegrationTests.csproj -c Release --no-restore --filter "FullyQualifiedName~ClassroomRealtimeTests|FullyQualifiedName~StudentLearningPrivacyTests|FullyQualifiedName~ClassroomRecording_StoresSequentialWebMFragmentsIdempotentlyAndRestrictsOperators" -v:q
npm run test --prefix apps/chess-web -- --run src/routes/AdminClassroomPage.realtime.test.tsx src/features/classroom/ClassroomRecordingPanel.test.tsx src/features/chess/ClassroomChessBoard.test.tsx
```

Resultados: 11 pruebas de integración API y 11 de React correctas. La migración EF 05.02 continúa con cero pendientes y cero diferencias en `chess_local`.

## Corte 05.04 — enlaces de comprobante de pago manual

La auditoría verificó que la matrícula se resuelve por el usuario autenticado, que el pago queda único por matrícula, que el reenvío está restringido a pagos rechazados y que la revisión sólo permite propietario de la academia o administrador. La brecha encontrada estaba en el dato opcional `ProofUrl`: aceptaba HTTP y una URL HTTPS podía incorporar credenciales en la autoridad, pese a que luego se exponía como enlace para revisión administrativa.

- `EnrollmentPayment` acepta ahora sólo una URL absoluta HTTPS, sin `UserInfo`/credenciales embebidas; HTTP o una autoridad con credenciales devuelve `payment.invalid_proof_url` antes de persistir un pago.
- La pantalla del alumno conserva el diseño y el flujo manual, pero declara expresamente que el enlace opcional debe ser HTTPS y sin credenciales.
- Se agregó cobertura de dominio para HTTP y credenciales embebidas, de API para rechazo sin crear fila de pago, y de React para el envío del comprobante HTTPS.

No se añadió una carga de archivos ni se transforma una URL en prueba financiera verificada. La URL queda como referencia proporcionada por el alumno; la revisión humana, el comprobante real y la conciliación requieren política de negocio. No se configura checkout, sandbox, webhook, crédito, reembolso ni proveedor hasta una decisión y contrato aprobados bajo `CON-010`.

## Verificación reproducible del corte 05.04

```powershell
dotnet test tests/Chess.Domain.Tests/Chess.Domain.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~EnrollmentTests" -v:q
dotnet test tests/Chess.Api.IntegrationTests/Chess.Api.IntegrationTests.csproj -c Release --no-restore --filter "FullyQualifiedName~StudentPaymentSubmission|FullyQualifiedName~StudentCannotSubmitPayment|FullyQualifiedName~AcademyOwner_CannotListOrReviewAnotherAcademysPayment|FullyQualifiedName~Administrator_CanListAndReviewPayments" -v:q
npm run test --prefix apps/chess-web -- --run src/routes/PaymentsPage.test.tsx src/routes/AdminPaymentsPage.test.tsx
npm run build --prefix apps/chess-web
pwsh ./scripts/Test-Phase5BusinessServices.ps1
```

Resultados: 7 pruebas de dominio, 5 de integración API, 2 de React y build Vite correctos.

## Corte 05.05 — sesión durable en Battle Rush realtime

La auditoría de entrenamiento confirmó que las rutas HTTP ya verifican al actor y que el hub Battle Rush limitaba el grupo a participantes. Se reforzó la frontera realtime: ahora exige también un `session_version` vigente contra la identidad durable antes de permitir el ingreso a la sala. El middleware de autenticación ya rechaza el token revocado durante negociación; la comprobación explícita mantiene la misma condición al ejecutar `JoinBattle` y evita depender de la topología de negociación.

- `BattleRushHub` valida sujeto, `session_version` y estado duradero mediante `IRealtimeResourceAccessService.HasActiveSessionAsync`, antes de comprobar participación.
- La prueba de integración invalida las sesiones de un participante y confirma que la negociación realtime es rechazada; las pruebas existentes confirman participantes, actor ajeno, actualización persistida, reconexión y cancelación administrativa.
- No se cambia el conjunto de puzzles, dificultad, puntuación, duración, ranking ni terminación de Battle. Esas reglas siguen fuera de este corte hasta decisión funcional/QA de `CON-021`.

No se requiere migración: la versión de sesión ya era persistida y no se modifica el esquema.

## Verificación reproducible del corte 05.05

```powershell
dotnet test tests/Chess.Api.IntegrationTests/Chess.Api.IntegrationTests.csproj -c Release --no-restore --filter "FullyQualifiedName~BattleRushRealtimeTests|FullyQualifiedName~BattleRushHubNegotiation|FullyQualifiedName~BattleRush" -v:q
npm run test --prefix apps/chess-web -- --run src/routes/TrainingPage.test.tsx src/routes/AdminBattleRushPage.test.tsx
pwsh ./scripts/Test-Phase5BusinessServices.ps1
```

Resultados: 13 pruebas de integración API y 5 de React correctas; build API Release correcto.

## Corte 05.06 — reemplazo resiliente y presentación compatible de avatar gestionado

La auditoría de media encontró dos brechas locales después de que el nuevo avatar ya había sido validado y persistido. Primero, la limpieza del archivo anterior ocurría después de la actualización durable, pero un bloqueo temporal del sistema de archivos podía propagar un error HTTP aunque el nuevo avatar ya estuviera asociado a la cuenta. Segundo, el dominio proyectaba como seguros tanto los nombres modernos `avatar-<GUID>.<ext>` como las rutas históricas locales `avatar.<ext>` bajo el directorio del propietario; la lista permitida del cliente sólo mostraba los nombres modernos y ocultaba un medio local válido.

- La limpieza del avatar obsoleto ahora es compensatoria y no crítica: `IOException` y `UnauthorizedAccessException` se registran con el evento estructurado `ObsoleteAvatarCleanupFailed`; la respuesta correcta y la referencia duradera al archivo nuevo no se revierten ni se convierten en fallo de la operación.
- La lista permitida React reconoce exclusivamente `/uploads/avatars/{GUID-N}/avatar.png|jpg|webp` y los nombres modernos equivalentes. Sigue rechazando cualquier URL externa, ruta de otro formato o nombre arbitrario.
- La prueba HTTP bloquea temporalmente el archivo anterior durante una carga de reemplazo y comprueba que la respuesta sea correcta y que la nueva ruta quede persistida. La prueba React conserva `alt=""` decorativo y comprueba la presentación de una ruta histórica local segura.

No se añadió almacenamiento externo, escáner, política de retención ni migración EF porque el modelo/datos no cambian. Un archivo obsoleto que el sistema operativo no permita borrar se deja para la futura política aprobada de limpieza/versionado; queda registrado y no autoriza borrar rutas ajenas.

## Verificación reproducible del corte 05.06

```powershell
dotnet test tests/Chess.Api.IntegrationTests/Chess.Api.IntegrationTests.csproj -c Release --no-restore --filter "FullyQualifiedName~AuthenticatedAvatarUpload|FullyQualifiedName~ProfileUpdate|FullyQualifiedName~SocialFriends" -v:q
npm run test --prefix apps/chess-web -- --run src/routes/ProfilePage.test.tsx
npm run build --prefix apps/chess-web
pwsh ./scripts/Test-Phase5BusinessServices.ps1
```

Resultados: 7 integraciones API y 7 pruebas React correctas; build API Release, Vite y el verificador estructural correctos.

## Corte 05.07 — reserva durable de participantes de partida (aplicación local)

La migración reversible `20261105123530_AddActiveGameParticipantReservations` agrega `game.ActiveGameParticipants`: una reserva por participante de una partida y un índice único por jugador. `GameStore` registra ambas reservas al crear una partida activa y las retira en la misma confirmación que cierra la partida; ante una colisión del índice de jugador convierte el error de persistencia en `game.player_busy`.

La primera ejecución SQL expuso un defecto de ese esquema: el índice de `GameId` también era único, lo cual impedía persistir el segundo participante de la misma partida. La migración correctiva y reversible `20261105125455_FixActiveGameParticipantGameIndex` conserva la unicidad exclusivamente sobre `UserId` y deja `GameId` como índice de consulta no único. Ambas migraciones se aplicaron únicamente a `chess_local`; el migrador posterior confirmó 73 migraciones conocidas, cero pendientes y cero diferencias de modelo.

La prueba real contra SQL Server `DirectGameReservations_AllowOneConcurrentActiveGameAndReleaseAfterFinish` prepara dos contextos independientes que intentan crear una partida directa para el mismo jugador. Confirma una única partida/reserva durable, el rechazo estable `game.player_busy` de la otra operación y la liberación al finalizar, seguida por una nueva partida válida. No se infiere comportamiento legacy, variantes, ritmos o rating.

La auditoría mostró además que matchmaking ya rechazaba jugadores con partidas activas, pero al crear una coincidencia escribía `Game` de forma directa y no registraba sus reservas. `MatchmakingStore` ahora crea las dos reservas en la misma transacción serializable del ticket, juego y notificación. Sus dos pruebas SQL existentes comprueban que cada juego emparejado conserva dos reservas de sus participantes, además de la carrera de dos ingresos que deja un solo juego. Esta incorporación comparte únicamente la regla moderna ya declarada de jugador ocupado; no modifica el rango Elo ni las reglas de cola.

## Corte 05.08 — limpieza compensatoria de logo y portada de academia

La auditoría de `POST /api/v1/admin/academies/{academyId}/media` encontró que el nuevo logo o portada se persiste antes de borrar el archivo gestionado anterior. Esa secuencia era correcta, pero una excepción de sistema de archivos durante la limpieza posterior todavía convertía una actualización ya durable en una respuesta de error, dejando al usuario sin confirmación del resultado real.

- `AcademiesController` trata `IOException` y `UnauthorizedAccessException` durante la eliminación del logo/portada obsoletos como limpieza compensatoria, registrando el evento estructurado `ObsoleteAcademyMediaCleanupFailed` con el identificador de academia.
- La nueva referencia permanece persistida y la respuesta devuelve éxito; sólo se intenta borrar rutas locales, sin separadores y bajo `/uploads/academies/{academyId}/`.
- Si falla la persistencia previa, se mantiene la compensación de los archivos recién cargados; no se oculta un fallo de validación, autorización o base de datos.

No hay migración EF porque el esquema, las entidades y los contratos persistidos no cambian. La integración bloquea temporalmente el banner antiguo con `FileShare.None`, carga el reemplazo y comprueba respuesta `200`, referencia EF nueva y presencia del archivo nuevo. Pasaron 4 integraciones enfocadas de media de academia, build Release y `Test-Phase5BusinessServices.ps1`. No se leyó, ejecutó ni modificó legacy.

## Corte 05.09 — proyección segura de media histórica de academia

La auditoría posterior comprobó que la escritura de logo/portada validaba el prefijo de `/uploads/academies`, pero las proyecciones administrativa y pública todavía podían devolver un valor histórico corrupto, externo o perteneciente a otra academia. Además, las pantallas lo usaban directamente como `src`. Un registro heredado o manipulado desde fuera de la frontera de dominio no debe provocar que el navegador solicite un recurso ajeno.

- `Academy.SetMedia` exige directorio de la propia academia, nombre histórico permitido (`logo|banner.ext`) o nombre generado (`logo|banner-<GUID-N>.ext`) y PNG/JPG/JPEG/WebP.
- `PublicLogoPath` y `PublicBannerPath` son proyecciones defensivas: retienen el valor almacenado para no alterar datos, pero devuelven `null` si no cumple ese contrato. Administración y catálogo público usan exclusivamente esas proyecciones.
- React incorpora `managedAcademyMediaPath` y lo usa tanto en las grillas/detalle Backoffice como en el catálogo público, para no renderizar un valor externo presente en estado de cliente desactualizado o manipulado.

No hay migración EF: no se cambia el esquema ni se reescriben datos históricos. Las pruebas cubren rechazo de directorio ajeno/nombre arbitrario, ocultamiento en contrato público desde una fila EF deliberadamente corrupta y ausencia de etiquetas `img` externas en ambos consumidores React. No se leyó, ejecutó ni modificó legacy.

## Corte 05.10 — proyección segura de salas Jitsi históricas

La auditoría de las tres proyecciones de aula detectó una frontera inconsistente: administración, docente y alumno devolvían `MeetingUrl` persistida sin revalidarla. En Backoffice ese dato se usaba para cargar `external_api.js`; una fila histórica corrupta podía orientar al navegador hacia un origen ajeno. La sala no debe ser una URL genérica: el servidor es la autoridad para emitirla desde el dominio Jitsi configurado y el identificador durable de oferta/sesión.

- `ClassroomSession.PublicMeetingUrl` reconstruye la sala canónica `https://{Jitsi:Domain}/XT.Lexon.Session.C_{offering:N}_S_{session:N}` y sólo la proyecta si el valor guardado coincide por host, ruta, HTTPS sin puerto alterno, credenciales, consulta o fragmento.
- Las proyecciones de administración, docente y alumno usan exclusivamente esa proyección; una fila histórica ajena queda persistida para revisión, pero la API devuelve cadena vacía y ningún consumidor obtiene un enlace accionable.
- React replica una defensa de presentación: exige el estado `Open`, HTTPS, sala `XT.Lexon`, sin credenciales/parámetros/fragmentos y el identificador de sesión correcto. El Backoffice usa el valor validado antes de abrir una pestaña o inyectar `external_api.js`.

No hay migración EF: no cambia el modelo persistido ni se reescriben URLs históricas. `dotnet ef migrations has-pending-model-changes` confirmó que no hay diferencias de modelo. Pasaron `ClassroomSessionTests` 6/6, la integración que corrompe deliberadamente una URL y comprueba las tres proyecciones 1/1, React de helper/Backoffice 3/3, build Release API, build Vite y `Test-Phase5BusinessServices.ps1`. No se leyó, ejecutó ni modificó legacy.

## Corte 05.11 — descubrimiento social sin enumeración inicial

La auditoría de Perfil encontró que la interfaz llamaba a candidatos de amistad con una búsqueda vacía al montarse. El servidor interpretaba ese valor como una lista de los primeros veinte usuarios activos: aunque no exponía correo o presencia, convertía una pantalla privada de amistad en un mecanismo de enumeración no solicitado.

- `SocialService` devuelve una colección vacía ante búsqueda ausente/vacía y rechaza búsquedas de uno o más de ochenta caracteres con `social.invalid_search`; las búsquedas explícitas de 2–80 caracteres conservan filtros de cuenta activa, exclusión del propio actor y de relaciones existentes.
- Perfil ya no consulta candidatos al abrirse. Muestra que se necesitan al menos dos caracteres, no realiza la llamada hasta que el usuario confirma una búsqueda válida y vuelve a vaciar candidatos al eliminar una amistad sin búsqueda activa.
- El modelo de amistad sigue direccional y privado: este corte no agrega solicitudes mutuas, presencia, mensajería, bloqueo, proveedor social ni decisiones de consentimiento.

No hay migración EF: no se modifica esquema ni se reescriben relaciones existentes. La integración de amistad verifica búsqueda explícita, vacía y de un carácter; React comprueba que no se realiza consulta automática y que el feedback central pide el mínimo. Pasaron API 1/1, Perfil React 8/8, build Release API, build Vite y el estado EF sin diferencias. Legacy no se leyó, ejecutó ni modificó.

## Corte 05.12 — revocación durable de notificaciones realtime

La auditoría de notificaciones encontró que desactivar una cuenta ya retiraba su conexión del grupo privado, pero el cambio administrativo de roles invalidaba la sesión sin revocar ese grupo. Además, `NotificationHub` validaba sólo el `sub`, de modo que una conexión eliminada podía volver a negociar con un JWT de `session_version` anterior.

- `NotificationHub` ahora exige sujeto y `session_version` que coincidan con la identidad durable antes de incorporar la conexión al grupo privado.
- El cambio de roles revoca explícitamente las suscripciones de notificación, además de las de aula. Cambio de contraseña y restablecimiento exitoso aplican la misma revocación después de persistir la nueva versión de sesión.
- La integración abre una conexión, cambia los roles, despacha una notificación y prueba ausencia de entrega; luego intenta reconectar con el JWT viejo y recibe rechazo.

No hay migración EF: se usan la versión de sesión y el registro de conexiones ya persistidos/existentes. Pasó la integración realtime 1/1 y la compilación Release del API; no se leyó, ejecutó ni modificó legacy. Esto no implementa backplane distribuido, retención, proveedor social ni paridad realtime legacy.

## Corte 05.13 — proyección segura de destinos de notificaciones históricas

La auditoría de las notificaciones persistidas encontró que los productores actuales usan rutas internas conocidas, pero las cuatro proyecciones de salida podían reenviar un `TargetPath` histórico sin revalidarlo. Aunque los consumidores actuales no navegan directamente desde ese campo, no se debe convertir un dato durable corrupto o de una integración anterior en un destino accionable de API o realtime.

- `UserNotification.PublicTargetPath` conserva `TargetPath` sin reescribirlo para auditoría, pero sólo proyecta `/academias`, `/pagos`, `/jugar` o `/jugar/partidas/{GUID-D}`.
- La lectura HTTP de notificaciones, los dos mapeadores de notificaciones de aula y la publicación del outbox usan exclusivamente esa proyección. Una ruta externa, con parámetros o con identificador inválido llega como `null`.
- La prueba de dominio cubre rutas conocidas y rechaza un destino externo o un identificador de partida inválido. La integración persiste una ruta externa, comprueba que no sale por `GET /api/v1/notifications` ni por la entrega realtime del outbox, y no modifica el valor almacenado.

No hay migración EF: el esquema no cambia y no se reescriben notificaciones existentes. El contrato sigue permitiendo que la auditoría consulte el valor persistido internamente; no se añadió navegación automática, proveedor, backplane distribuido ni paridad legacy.

## Verificación reproducible del corte 05.13

```powershell
dotnet test tests/Chess.Domain.Tests/Chess.Domain.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~NotificationOutboxMessageTests" -v:q
dotnet test tests/Chess.Api.IntegrationTests/Chess.Api.IntegrationTests.csproj -c Release --no-restore --filter "FullyQualifiedName~NotificationTargets_SuppressHistoricUnsafePathInHttpAndRealtimeProjection|FullyQualifiedName~NotificationOutbox_PersistsThenPublishesExactlyOnce" -v:q
pwsh ./scripts/Test-Phase5BusinessServices.ps1
dotnet ef migrations has-pending-model-changes --project server/Chess.Infrastructure --startup-project server/Chess.Api --context ChessDbContext --no-build
```

Resultados: 3 pruebas de dominio y 2 integraciones API correctas; la guardia estructural Fase 05, el build Release API y `dotnet ef migrations has-pending-model-changes` también pasaron, este último sin diferencias de modelo.

## Corte 05.14 — proyección segura de comprobantes de pago históricos

La validación de escritura de pagos manuales ya exigía HTTPS sin credenciales embebidas. La auditoría encontró que las proyecciones del alumno y del revisor seguían usando `ProofUrl` directamente: una fila histórica corrupta podía llegar al Backoffice, donde el revisor abre el comprobante en otra pestaña.

- `EnrollmentPayment.PublicProofUrl` conserva el valor persistido para auditoría, pero sólo proyecta la misma forma admitida en escritura: URL absoluta HTTPS, sin `UserInfo` y de hasta 1,000 caracteres. Se mantienen URLs externas HTTPS válidas porque un comprobante manual puede pertenecer a un proveedor autorizado por la academia.
- Las proyecciones de alumno y de revisión administrativa usan exclusivamente ese valor. Una URL HTTP, con credenciales o malformada queda como `null`, sin reescribir el registro.
- Backoffice aplica el mismo control `paymentProofUrl` antes de renderizar `href`; un estado cliente histórico o manipulado no genera un enlace accionable.

No hay migración EF: el modelo persistido no cambia y ninguna referencia de pago se modifica. Este corte no valida comprobantes, no añade archivos, proveedor, checkout, sandbox, webhooks, créditos, reembolsos ni conciliación; esas capacidades siguen bloqueadas por `CON-010` y sus decisiones de negocio, seguridad y proveedor.

## Verificación reproducible del corte 05.14

```powershell
dotnet test tests/Chess.Domain.Tests/Chess.Domain.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~EnrollmentTests" -v:q
dotnet test tests/Chess.Api.IntegrationTests/Chess.Api.IntegrationTests.csproj -c Release --no-restore --filter "FullyQualifiedName~StudentPaymentSubmission_RejectsAnInsecureProofLinkWithoutCreatingAPayment|FullyQualifiedName~PaymentProofProjections_SuppressAnUnsafeHistoricLinkForStudentAndReviewer" -v:q
npm run test --prefix apps/chess-web -- --run src/routes/AdminPaymentsPage.test.tsx
pwsh ./scripts/Test-Phase5BusinessServices.ps1
dotnet ef migrations has-pending-model-changes --project server/Chess.Infrastructure --startup-project server/Chess.Api --context ChessDbContext --no-build
```

Resultados: 8 pruebas de dominio, 2 integraciones API y 2 pruebas React correctas. También pasaron la guardia Fase 05, build Release API, build Vite y comprobación EF sin diferencias de modelo.

## Corte 05.15 — revocación de memberships realtime de partida y Battle Rush

La autenticación HTTP y la negociación SignalR validaban la sesión durable, pero una conexión ya unida a un grupo privado de partida o Battle Rush no estaba registrada para retirarla cuando la identidad se invalidaba. Eso dejaba una ventana en la que podía recibir actualizaciones posteriores hasta desconectarse por sí sola.

- `GameHub` y `BattleRushHub` verifican sujeto y `session_version` durable al conectar y antes de unirse, registran la conexión y sus grupos, y protegen la carrera entre la autorización y una revocación concurrente.
- Los nuevos revocadores SignalR eliminan las memberships privadas de juego y Battle Rush. Cambio de roles, desactivación, cambio de contraseña y restablecimiento revocan ahora notificaciones, aula, juego y Battle Rush después de persistir la invalidación.
- Las implementaciones nulas mantienen el límite de infraestructura: los servicios de Application/Infrastructure siguen operables sin hospedar SignalR, mientras la API registra los adaptadores reales.

No hay migración EF: sesiones y recursos ya eran persistidos. No se cambian variantes, reloj, resultados, emparejamiento, ranking, reglas de Battle ni backplane distribuido. La revocación es local al proceso; escalamiento multiinstancia sigue requiriendo diseño de backplane y Operación/Security.

## Verificación reproducible del corte 05.15

```powershell
dotnet test tests/Chess.Api.IntegrationTests/Chess.Api.IntegrationTests.csproj -c Release --no-restore --filter "FullyQualifiedName~RoleInvalidation_EvictsExistingGameMembershipAndRejectsStaleReconnect|FullyQualifiedName~RoleInvalidation_EvictsExistingBattleMembershipAndRejectsStaleReconnect|FullyQualifiedName~ChangingRoles_EvictsNotificationConnectionAndRejectsItsStaleSessionOnReconnect" -v:q
pwsh ./scripts/Test-Phase5BusinessServices.ps1
dotnet build server/Chess.Api/Chess.Api.csproj -c Release --no-restore -v:q
dotnet ef migrations has-pending-model-changes --project server/Chess.Infrastructure --startup-project server/Chess.Api --context ChessDbContext --no-build
```

Resultados: 3 integraciones realtime correctas. La guardia, build Release API y comprobación EF se ejecutan como cierre del corte.

## Corte 05.16 — proyección segura de sitios web históricos de academia

La escritura de `WebsiteUrl` de academia tenía validación, pero las proyecciones de administración devolvían el valor durable directamente y el detalle React lo convertía en enlace. Por tanto, un registro histórico corrupto podía volver a aparecer como `javascript:` o con credenciales embebidas aunque no pudiera crearse por el formulario actual.

- `Academy.PublicWebsiteUrl` conserva `WebsiteUrl` para auditoría, pero sólo proyecta URL absoluta HTTP/HTTPS, sin `UserInfo` y de hasta 1,000 caracteres. La misma normalización protege las escrituras nuevas.
- `AcademyDto` y `AcademyDetailDto` permiten `websiteUrl: null`; el servicio administrativo consume exclusivamente la proyección segura. No se reescribe ningún valor histórico.
- El Backoffice valida de nuevo antes de construir `href`, incluso si recibe estado cliente obsoleto o manipulado.

No hay migración EF: ni el modelo persistido ni los datos cambian. No se leyó, ejecutó ni modificó legacy.

## Verificación reproducible del corte 05.16

```powershell
dotnet test tests/Chess.Domain.Tests/Chess.Domain.Tests.csproj --configuration Release --no-restore --filter "FullyQualifiedName~AcademyProfileTests"
dotnet test tests/Chess.Api.IntegrationTests/Chess.Api.IntegrationTests.csproj --configuration Release --no-restore --filter "FullyQualifiedName~AcademyAdministration_SuppressesHistoricalUnsafeWebsiteUrls"
npm run test --prefix apps/chess-web -- --run src/routes/AdminAcademiesPage.test.tsx --reporter=dot
pwsh ./scripts/Test-Phase5BusinessServices.ps1
npm run build --prefix apps/chess-web
dotnet build server/Chess.Api/Chess.Api.csproj --configuration Release --no-restore -v:q
dotnet tool run dotnet-ef migrations has-pending-model-changes --project server/Chess.Infrastructure --startup-project server/Chess.Api --context ChessDbContext --configuration Release --no-build
```

Resultados: dominio 4/4, integración API 1/1 y React 3/3 correctas. La guardia Fase 05, los builds Release API/Vite y EF sin diferencias de modelo también pasaron. Esto no demuestra paridad legacy, aprobación de datos ni habilita proveedor externo.

## Corte 05.17 — proyección segura de banderas históricas de país

`ReferenceCountry.FlagImagePath` no cuenta con carga ni almacenamiento gestionado, pero la API administrativa lo devolvía directamente. Un valor histórico externo podía así cruzar el contrato sin una frontera de media. `PublicFlagImagePath` conserva el valor durable para auditoría y sólo permite la forma local gestionada `/uploads/countries/{GUID}/flag.{png|jpg|jpeg|webp}`; la proyección administrativa usa exclusivamente ese valor. Una ruta histórica externa se suprime como `null` y no se reescribe.

No hay migración EF, proveedor ni carga de archivos. `AcademyProfileTests` 5/5 y la integración `CountryCatalog_SuppressesAnUnsafeHistoricFlagPath` 1/1, además del build Release API, pasaron. Legacy no fue leído, ejecutado ni modificado; no hay cambio de porcentaje ni paridad declarada.

## Corte 05.18 — suscripción realtime limitada al ciclo vivo de Battle Rush

El hub privado de Battle Rush validaba sesión durable y participación, pero permitía una nueva suscripción SignalR a cualquier batalla histórica de sus participantes, incluso `Finished` o `Cancelled`. La lectura HTTP sigue siendo el canal autorizado de historial; el canal realtime se limita al ciclo vivo que puede producir una aceptación, intento, expiración o cancelación.

- `IRealtimeResourceAccessService.HasLiveBattleRushAccessAsync` exige participante durable y estado `Pending` o `Running` antes de agregar el grupo privado.
- Una conexión ya presente conserva la actualización terminal que la cierra; una nueva conexión a una batalla ya cerrada recibe rechazo de hub.
- `TrainingPage` sólo intenta unirse/reunirse a batallas `Pending` o `Running` tras carga o reconexión. Continúa recuperando todo el historial permitido por HTTP.

No se requiere migración EF: ni el agregado `BattleRush` ni sus datos cambian. La integración realtime prueba participantes, tercero, invalidación de sesión y que un participante no puede suscribirse de nuevo tras cancelación; React prueba que una lista durable con batalla cancelada no invoca `JoinBattle`. No se cambian puzzles, duración, scoring, ranking, reglas terminales ni proveedor; `CON-021` sigue abierto.

## Corte 05.19 — chat de aula serializado contra su cierre

Los tres escritores de chat comprobaban que la sesión estuviera abierta antes de guardar, pero la lectura no se mantenía dentro de un límite transaccional frente a un cierre concurrente. En SQL Server, un cierre podía intercalarse entre la comprobación y la inserción y dejar un mensaje aceptado después del ciclo de vida de la sesión.

- Docente, alumno y propietario de academia abren ahora una transacción `Serializable` antes de autorizar y cargar la sesión, guardan el mensaje y confirman antes de su publicación realtime. Si el cierre se linealiza primero, los tres reciben `classroom_message.classroom_not_open`; si el mensaje se confirma primero, el cierre espera y el historial conserva un orden transaccional válido.
- `DomainExceptionStatus` expone ese rechazo como HTTP `409`, sin ocultar un recurso inexistente o una denegación de autorización.
- La integración HTTP cierra un aula y confirma que los tres caminos autorizados —docente, alumno matriculado y propietario de academia— reciben `409`, mientras el historial queda con los dos mensajes previos y la sesión permanece `Closed`.

No hay migración EF: no cambia el esquema, no se reescriben mensajes y no se altera el proveedor Jitsi. La publicación realtime ocurre sólo después del commit. La prueba no acredita una política de mensajes, moderación, presencia, proveedor de chat ni paridad legacy; `CON-017` y las decisiones sociales siguen abiertos.

## Corte 05.20 — asistencia de aula serializada contra el cierre y el consumo de matrícula

La asistencia tiene mayor efecto que el chat: además de crear una fila, reduce `Enrollment.AvailableSessions`. Los caminos de alumno, docente y propietario comprobaban que la sesión estaba abierta antes de ese consumo, sin una frontera transaccional que impidiera un cierre entre lectura y guardado.

- `JoinClassroomAsync`, `RegisterAttendanceAsync` y `RegisterClassroomAttendanceAsync` ejecutan el estado de aula, la matrícula, la deduplicación, el consumo y la persistencia en transacción `Serializable` cuando usan proveedor relacional.
- Las repeticiones conservan su idempotencia: recuperan la asistencia durable y confirman la transacción sin descontar otra sesión. Los cierres que se linealizan antes devuelven `404` al alumno para no revelar el recurso y `409 attendance.classroom_not_open` a docente/propietario autorizados.
- La integración de aula cerrada confirma los tres rechazos, ninguna asistencia adicional y `AvailableSessions` intacto.

No hay migración EF ni acceso a legacy. Este corte no define asistencia tardía, reglas de recuperación de sesiones, asistencia automática, proveedor de videollamada ni paridad funcional; esas políticas requieren Producto/QA.

## Corte 05.21 — creación de tareas serializada contra el cierre de aula

El tablero y las anotaciones actualizan `ClassroomSession` con `rowversion`, por lo que un cierre concurrente compite sobre el mismo agregado y resulta en conflicto. La creación de tarea no actualizaba la sesión: tras comprobar que estaba abierta podía insertar tarea, rúbrica y notificaciones aun si un cierre ocurría antes del guardado.

- Docente y propietario de academia ejecutan el estado de aula, validación de puzzle, deduplicación, tarea, rúbrica y outbox de notificaciones bajo `Serializable` en proveedor relacional.
- Los reintentos conservan el resultado durable por tarea/sesión; un cierre linealizado antes devuelve `assignment.classroom_closed`/HTTP `409`, sin crear tarea ni notificación.
- La integración de aula cerrada confirma que ambos caminos rechazan la creación y la colección mantiene sólo la tarea existente.

No hay migración EF ni acceso a legacy. Esto no cambia la política de entrega de tareas tras el cierre, revisión, rúbricas, moderación ni paridad; esas reglas requieren decisión funcional.

## Corte 05.22 — inicio de grabación serializado contra el cierre de aula

La grabación comprobaba que la sesión estuviera `Open` antes de insertar el encabezado de captura, pero no retenía esa lectura frente a un cierre concurrente. Como iniciar una grabación no modifica `ClassroomSession`, un cierre podía intercalarse antes de guardar y dejar una nueva captura activa en un aula ya cerrada.

- `ClassroomRecordingService.StartAsync` ahora agrupa autorización del operador, estado `Open`, comprobación de grabación activa e inserción bajo `Serializable` en proveedor relacional. La publicación realtime sucede sólo después del commit.
- Si el cierre se linealiza primero, el inicio responde `classroom_recording.classroom_not_open`/HTTP `409` y no crea un encabezado de grabación. La repetición del mismo operador contra una grabación activa conserva su resultado durable; la colisión de otro operador conserva el conflicto existente.
- La finalización, aborto y descarga de una grabación que ya existe no se bloquean por cierre: completar o abortar la evidencia iniciada antes evita dejar una captura fragmentada sin resolución. No se define política de grabación, proveedor, retención o moderación con este cambio.

La integración de grabación cierra una aula después de completar una captura y verifica que un nuevo `POST /recordings` autorizado devuelve `409`. La guardia Fase 05, build Release de integración y la comprobación EF sin diferencias también pasaron. No se creó migración porque no cambia el modelo ni los datos. Legacy no fue leído, ejecutado ni modificado; `CON-017` y la paridad siguen abiertos.

## Corte 05.23 — cancelación de matrícula serializada contra pago manual

La cancelación de matrícula comprobaba fechas y asistencia, pero no retenía una frontera transaccional común con el envío de la referencia manual. Podía cancelar mientras otra solicitud persistía una referencia `Submitted`, dejando un pago manual sin matrícula cancelable ni una resolución financiera explícita.

- `CancelMyEnrollmentAsync` ahora abre el mismo límite `Serializable` que el envío de pago antes de leer matrícula, oferta, asistencia y pago. La operación se reintenta sólo ante el deadlock SQL Server transitorio ya manejado por el servicio.
- Una referencia `Submitted` o un pago `Approved` impiden cancelar y devuelven el conflicto existente `learning.enrollment_cannot_cancel`/HTTP `409`; una referencia `Rejected` no bloquea la cancelación antes del inicio y sin asistencia. Si la cancelación se linealiza primero, el envío posterior observa `Cancelled` y se rechaza como matrícula no pagable; si el pago se linealiza primero, la cancelación se rechaza y ambas filas permanecen coherentes.
- La integración HTTP crea una matrícula pendiente con referencia manual enviada, exige `409`, conserva matrícula `Pending`, pago `Submitted` y auditoría de la escritura rechazada.

No hay migración EF: el esquema y los datos no cambian. No se implementa devolución, crédito, checkout, sandbox, webhook, conciliación ni proveedor; este límite evita una incoherencia local mientras esas políticas siguen pendientes de `CON-010`. Legacy no fue leído, ejecutado ni modificado y no se declara paridad ni incremento porcentual.

## Corte 05.24 — carrera aceptar/cancelar Battle Rush con resultado durable

`BattleRush` tiene `rowversion`, pero aceptar o cancelar una batalla pendiente no recuperaban una `DbUpdateConcurrencyException`. Cuando el retador cancelaba a la vez que el rival aceptaba, el segundo escritor podía alcanzar la frontera HTTP como excepción técnica, en vez de recibir el estado de ciclo de vida que ganó la carrera.

- `AcceptBattleAsync` relee el registro durable tras una colisión: si ya está `Running` para el rival, devuelve ese resultado idempotente; si `Cancelled` o `Finished`, traduce la condición a `battle_rush.cannot_start`.
- `CancelBattleAsync` devuelve el resultado idempotente cuando el estado durable ya es `Cancelled`; si la aceptación ganó y deja `Running` (o posterior `Finished`), responde `battle_rush.cannot_cancel`. Sólo un estado inesperado conserva `battle_rush.concurrent_update`.
- La prueba real de SQL Server `BattleRush_AcceptAndParticipantCancelRaceLeavesOneDurableLifecycleOutcome` ejecuta ambos comandos con scopes independientes. Prueba que persiste exactamente un desenlace (`Running` o `Cancelled`) y que el otro comando recibe el conflicto de dominio coherente, no una excepción de concurrencia sin mapear.

No hay migración EF: la protección utiliza `rowversion` ya persistido. No se modifica scoring, duración, selección de puzzles, ranking, reglas terminales ni proveedor; `CON-021` sigue requiriendo decisión Producto/QA. Legacy no fue leído, ejecutado ni modificado y no hay cambio porcentual ni paridad declarada.

## Corte 05.25 — suscripción realtime limitada al ciclo activo de partida

`GameHub` validaba sesión durable y participación, pero todavía permitía una unión nueva a cualquier partida histórica de sus jugadores. Una partida `Finished` ya no puede emitir movimientos ni requiere un grupo privado; el replay y la solicitud de revancha se conservan mediante la lectura HTTP autorizada y notificaciones privadas.

- `JoinGame` exige ahora que el agregado esté `Active`, además de que el actor sea participante con sesión durable vigente. Una conexión nueva a partida terminada recibe rechazo del hub.
- `GameReplayPage` espera el snapshot HTTP y sólo abre/reabre SignalR para una partida `Active`; cuando recibe el evento terminal o la respuesta de abandono, el efecto se desmonta. Un replay terminado no intenta una unión que el servidor rechazaría.
- La integración realtime verifica que el participante no puede volver a suscribirse tras abandonar, y que el mismo participante obtiene el replay `Finished` por `GET /games/{id}`. React verifica que un replay terminado permanece disponible sin crear la conexión y que una partida activa sí procesa un snapshot realtime posterior.

No se requiere migración EF: ni el agregado ni sus datos cambian. No se modifican variantes, ritmos, reloj, Elo, revancha, pairing ni reglas de torneo/Arena. Legacy no fue leído, ejecutado ni modificado; `CON-007`, `CON-020` y las decisiones de coexistencia siguen abiertas, sin paridad ni cambio porcentual.

## Siguiente corte priorizado

Continuar con **juego concurrente**: decidir con Producto/QA si una ronda Swiss o Arena debe bloquear una partida directa/cola externa; recién con esa regla se evaluará la reserva cruzada de torneo/Arena. Mantener social/media sin identidad externa, presencia, chat, bloqueo o proveedor hasta decisión de Producto y Seguridad.
