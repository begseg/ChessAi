# 08 · Reglas de negocio observadas

Fecha: 2026-10-31. Raíz: `D:/EVOLVER/chess.desa.evolverapps.com`. Fase 2 autorizada de `monoproceso.md`; alcance de este documento: reglas funcionales con evidencia JS, workflows y SQL. Instantánea de trabajo de XMLModelProvider en `master`, HEAD `c2d5bae8146a9f50c85939d706c209e7983e35fd`, incluidos cambios sin commit. No se ejecutaron aplicación, pruebas, SQL, servicios ni consultas de base. No se modificó código ni base de datos.

## Cómo interpretar el catálogo

**Implementada en fuente** significa que existe una rama verificable en disco; no certifica despliegue, éxito en runtime ni protección frente a un cliente manipulado. **Posible defecto/brecha** conserva exactamente lo observado y propone una decisión de migración; no se cambia silenciosamente a la intención documental. Confianza alta corresponde al comportamiento local de la rama; la configuración y el comportamiento efectivos del flujo integrado no se validaron dinámicamente. Las líneas son de esta instantánea, y el ID RN es estable aunque cambie la línea.

El alcance directo de 03/08 es la extracción funcional desde JS, workflows y SQL. La fase completa sí incluye inspección por descompilación de caminos de `AuthController`, `FormController`, `WorkflowController`, `LoginHandler`, `XMLLoader`, `Table`, `Column`, hub y upload; véase [06_APIS_DETECTADAS.md](06_APIS_DETECTADAS.md). Estos caminos aportan evidencia estática del runtime. Las reservas de este catálogo sobre comprobaciones backend se refieren al cuerpo citado y al contexto efectivo no validado, no a un desconocimiento general de los binarios ni a ausencia demostrada de controles en toda la aplicación.

`source.class` identifica clase JS, objeto, cierre de página, workflow o «Procedimiento SQL (sin clase)»; no se inventan clases .NET. El método SQL corresponde al nombre funcional del archivo, cuya declaración de esquema debe homologarse antes de migrar. `validation_candidate` es una prueba propuesta o existente **no ejecutada**. Ningún control visual ni parámetro usuarioId demuestra por sí mismo autorización del servidor.

Los flujos F01–F09 y sus orígenes, destinos, servicios, archivos, diagramas y límites están en [03_MAPA_FUNCIONAL.md](03_MAPA_FUNCIONAL.md). La representación estructurada de las reglas se encuentra en la sección `business_rules` de [REQUERIMIENTOS_MIGRACION.json](REQUERIMIENTOS_MIGRACION.json).

## Catálogo trazable

### RN-MAT-001 · Creación exige datos y rango Elo ordenado.

**Estado:** Implementada en fuente. **Flujo:** F02. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Se recibe JugadorId, Variante, Modalidad, Ritmo y límites opcionales.
- **Comportamiento exacto:** Rechaza NULL en los cuatro datos obligatorios; rechaza mínimo mayor al máximo cuando ambos existen. No equivale a validar toda FK o rechazar todo cero.
- **Estado/salida:** Success=0 y Mensaje; no inserción por estas ramas.
- **Evidencia:** [XMLModelProvider/Version/SPs/SP_CrearDesafio.sql:12](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_CrearDesafio.sql:12>); clase/objeto `Procedimiento SQL (sin clase)`; método/actividad `CrearDesafio`.
- **Validación candidata:** Casos NULL, cero, límites iguales, invertidos y sin límites.

### RN-MAT-002 · El Elo del desafío depende de modalidad y ritmo.

**Estado:** Implementada en fuente. **Flujo:** F02. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Modalidad y ritmo consultables.
- **Comportamiento exacto:** Prioriza nombre bala/bullet=3, blitz=1, rápida/rapid=2 y clásica/classical/correspondencia=4; respaldo por segundos base + incremento×40: <=179=3, <=479=1, <=1499=2, resto=4. Usa JUGTipoPartida positivo, luego USUUsuario.Elo positivo y luego 1500.
- **Estado/salida:** PARJugador del desafío recibe el Elo resuelto.
- **Evidencia:** [XMLModelProvider/Version/SPs/SP_CrearDesafio.sql:37](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_CrearDesafio.sql:37>); clase/objeto `Procedimiento SQL (sin clase)`; método/actividad `CrearDesafio`.
- **Validación candidata:** Verificar umbrales 179/180, 479/480, 1499/1500 y rating contextual ausente.

### RN-MAT-003 · Disponibilidad bloquea creación de desafíos.

**Estado:** Implementada en fuente. **Flujo:** F02. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Transacción abierta con UPDLOCK/HOLDLOCK.
- **Comportamiento exacto:** Rechaza partida en progreso -1019 y TORJugador activo (NULL tratado activo) de torneo no finalizado, en progreso o con inicio <= ahora UTC-5 +30 minutos. La expresión no contiene límite inferior de fecha.
- **Estado/salida:** Rollback y Success=0.
- **Evidencia:** [XMLModelProvider/Version/SPs/SP_CrearDesafio.sql:81](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_CrearDesafio.sql:81>); clase/objeto `Procedimiento SQL (sin clase)`; método/actividad `CrearDesafio`.
- **Validación candidata:** Partida pendiente frente a activa; torneo antiguo no finalizado, dentro y fuera de 30 minutos.

### RN-MAT-004 · Permite varios desafíos, impide duplicado exacto.

**Estado:** Implementada en fuente. **Flujo:** F02. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Mismo usuario con PARJugador.PARPartida NULL.
- **Comportamiento exacto:** Compara variante, modalidad, ritmo y ambos límites con igualdad explícita de NULL. Inserta PARJugador sin partida y PARDesafio dentro de una transacción.
- **Estado/salida:** Success=1 con DesafioId/PARJugadorDesafio y configuración, o rechazo de duplicado.
- **Evidencia:** [XMLModelProvider/Version/SPs/SP_CrearDesafio.sql:141](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_CrearDesafio.sql:141>); clase/objeto `Procedimiento SQL (sin clase)`; método/actividad `CrearDesafio`.
- **Validación candidata:** Dos desafíos distintos y dos iguales concurrentes.

### RN-MAT-005 · Toma valida propietario, disponibilidad y compatibilidad.

**Estado:** Implementada en fuente. **Flujo:** F02. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Desafío existente; DesafioPropioId positivo sólo para toma automática.
- **Comportamiento exacto:** Rechaza tomarse a sí mismo, Elo del tomador fuera del rango y desafíos propios inexistentes; en automático exige variante/modalidad/ritmo iguales y rango recíproco. También bloquea partida en curso o torneo incompatible.
- **Estado/salida:** Success=0 con Mensaje o datos del rival/configuración.
- **Evidencia:** [XMLModelProvider/Version/SPs/SP_TomarDesafio.sql:99](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_TomarDesafio.sql:99>); clase/objeto `Procedimiento SQL (sin clase)`; método/actividad `TomarDesafio`.
- **Validación candidata:** Toma manual y automática, rango en cada extremo y rival ocupado.

### RN-MAT-006 · Consumir desafío no crea una partida en la misma transacción.

**Estado:** Implementada; brecha de atomicidad del flujo. **Flujo:** F02. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Toma validada.
- **Comportamiento exacto:** Borra todos los PARDesafio y PARJugador sin partida de ambos jugadores; confirma transacción y devuelve configuración. Este SP no inserta PARPartida.
- **Estado/salida:** Desafíos consumidos; creación posterior depende del cliente.
- **Evidencia:** [XMLModelProvider/Version/SPs/SP_TomarDesafio.sql:236](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_TomarDesafio.sql:236>); clase/objeto `Procedimiento SQL (sin clase)`; método/actividad `TomarDesafio`.
- **Validación candidata:** Interrumpir entre toma y creación en un entorno futuro aislado; definir compensación.

### RN-MAT-007 · El cliente crea la partida después de consumir el desafío.

**Estado:** Implementada; consistencia distribuida pendiente. **Flujo:** F02. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Success=1 desde PARDesafioService.tomarDesafio.
- **Comportamiento exacto:** Cancela desafíos propios, llama iniciarPartidaDesdeDesafio→crearPartida y notifica RTC. Configura challengeSync y waitForBothPlayersReady.
- **Estado/salida:** No hay transacción común visible entre consumo y creación.
- **Evidencia:** [XMLModelProvider/Templates/PageTemplates/Chess/ChessBattle/ChessBattle.js:7725](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/ChessBattle/ChessBattle.js:7725>); clase/objeto `ChessBattle (funciones de página)`; método/actividad `tomarDesafioDesdeRegistro / iniciarPartidaDesdeDesafio`.
- **Validación candidata:** Fallo de red después de Success; dos tableros listos y evento duplicado.

### RN-PAR-001 · Creación normal persiste partida y jugadores en solicitudes separadas.

**Estado:** Implementada; riesgo de persistencia parcial. **Flujo:** F01. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** idPartida===null; humanos pasan validación de disponibilidad.
- **Comportamiento exacto:** Inserta PARPartida con Origen=-1012, Estado=-1019, Precision=50, FenInicial=customSetup, Torneo NULL y configuración. Inserta después jugadores con ID no temporal; aplica snapshot visual y startGame.
- **Estado/salida:** ID asignado, jugadores asociados y tablero iniciado; atomicidad entre peticiones no visible.
- **Evidencia:** [XMLModelProvider/Templates/PageTemplates/Chess/ChessBattle/ChessBattle.js:11970](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/ChessBattle/ChessBattle.js:11970>); clase/objeto `ChessBattle (funciones de página)`; método/actividad `crearPartida`.
- **Validación candidata:** Fallo al insertar segundo jugador y reingreso; verificar estado parcial.

### RN-PAR-002 · Registrar movimiento limita estado y secuencia.

**Estado:** Implementada en fuente. **Flujo:** F01. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Partida encontrada y bloqueada.
- **Comportamiento exacto:** Rechaza estado no NULL fuera de -1018/-1019. ExpectedPly positivo debe ser MoveCount+1 salvo repetición exacta del último movimiento; NULL/<=0 omite esa validación.
- **Estado/salida:** PARTIDA_NO_ACTIVA o SECUENCIA_DESFASADA; rollback.
- **Evidencia:** [XMLModelProvider/Version/SPs/SP_RegistrarMovimientoPartida.sql:64](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_RegistrarMovimientoPartida.sql:64>); clase/objeto `Procedimiento SQL (sin clase)`; método/actividad `RegistrarMovimientoPartida`.
- **Validación candidata:** Estado NULL, pendiente, activa, finalizada; secuencia omitida, adelantada y retrasada.

### RN-PAR-003 · Sólo el reenvío exacto del último ply es idempotente.

**Estado:** Implementada en fuente. **Flujo:** F01. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** MoveCount>=ExpectedPly>0.
- **Comportamiento exacto:** Acepta Duplicated=1 únicamente si MoveCount=ExpectedPly y coinciden Inicio, Destino, Pieza y Pgn; un ply anterior idéntico con jugadas posteriores se rechaza.
- **Estado/salida:** Devuelve MovimientoId y snapshot sin nueva inserción ni descuento de reloj.
- **Evidencia:** [XMLModelProvider/Version/SPs/SP_RegistrarMovimientoPartida.sql:102](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_RegistrarMovimientoPartida.sql:102>); clase/objeto `Procedimiento SQL (sin clase)`; método/actividad `RegistrarMovimientoPartida`.
- **Validación candidata:** Repetir último ply; repetir penúltimo; variar PGN manteniendo casillas.

### RN-PAR-004 · Control de turno es opcional y reloj se actualiza por tiempo servidor.

**Estado:** Implementada; límites de validación. **Flujo:** F01. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** MoverColor normalizado a 1/2 o NULL.
- **Comportamiento exacto:** Si se aporta color distinto al turno, rechaza; calcula elapsed no negativo desde epoch guardado, resta hasta piso cero, añade incremento y alterna turno. No se observa aquí validación ajedrecística del movimiento ni rechazo por reloj agotado antes del incremento.
- **Estado/salida:** Inserta PARMovimiento y actualiza reloj/epoch en la transacción.
- **Evidencia:** [XMLModelProvider/Version/SPs/SP_RegistrarMovimientoPartida.sql:172](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_RegistrarMovimientoPartida.sql:172>); clase/objeto `Procedimiento SQL (sin clase)`; método/actividad `RegistrarMovimientoPartida`.
- **Validación candidata:** Color incorrecto/omitido, elapsed negativo y elapsed mayor al saldo con incremento.

### RN-PAR-005 · Finalización valida participantes y colores.

**Estado:** Implementada en fuente. **Flujo:** F01. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Partida encontrada.
- **Comportamiento exacto:** Exige IDs positivos distintos, colores -1079/-1078 distintos y ambos jugadores asociados a la partida. Estados finalizables -1018/-1019/-1020.
- **Estado/salida:** Errores específicos y rollback ante incompatibilidad.
- **Evidencia:** [XMLModelProvider/Version/SPs/SP_FinalizarPartidaConElo.sql:57](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_FinalizarPartidaConElo.sql:57>); clase/objeto `Procedimiento SQL (sin clase)`; método/actividad `FinalizarPartidaConElo`.
- **Validación candidata:** Jugador ajeno, mismo color, estado cancelado y partida inexistente.

### RN-PAR-006 · Cierre completo evita aplicar dos veces los ratings.

**Estado:** Implementada en fuente. **Flujo:** F01. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Estado -1020 y resultados de ambos jugadores no NULL.
- **Comportamiento exacto:** Marca YaProcesada y omite actualizaciones de partida, jugadores y rating.
- **Estado/salida:** Success=1, AlreadyProcessed=1 y variaciones persistidas.
- **Evidencia:** [XMLModelProvider/Version/SPs/SP_FinalizarPartidaConElo.sql:102](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_FinalizarPartidaConElo.sql:102>); clase/objeto `Procedimiento SQL (sin clase)`; método/actividad `FinalizarPartidaConElo`.
- **Validación candidata:** Dos cierres concurrentes; cierre -1020 con un Resultado NULL.

### RN-PAR-007 · Sólo variantes con código estándar conservan actualización de rating.

**Estado:** Implementada en fuente. **Flujo:** F01. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Se resuelve código de PARVariante.
- **Comportamiento exacto:** Si código normalizado no es estandar/standard/default, fuerza ActualizarRating=0 y ambas variaciones a cero. Para estándar recibe nuevos Elo, desviación y volatilidad como parámetros; no los recalcula en este SP.
- **Estado/salida:** Rating actualizado sólo cuando flag válido y filas pertenecen a jugadores.
- **Evidencia:** [XMLModelProvider/Version/SPs/SP_FinalizarPartidaConElo.sql:76](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_FinalizarPartidaConElo.sql:76>); clase/objeto `Procedimiento SQL (sin clase)`; método/actividad `FinalizarPartidaConElo`.
- **Validación candidata:** Variante especial enviando ActualizarRating=1; revisar autoridad del cálculo recibido.

### RN-PAR-008 · Cierre por tiempo puede exigir vencimiento autoritativo.

**Estado:** Implementada en fuente. **Flujo:** F01. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** ValidarTiempo=1.
- **Comportamiento exacto:** Exige snapshot y colores válidos, calcula restante con SYSUTCDATETIME y rechaza si >0; asigna victoria al contrario del color al turno.
- **Estado/salida:** TIEMPO_AUN_VIGENTE o resultados -1009/-1011; parámetro por defecto 0.
- **Evidencia:** [XMLModelProvider/Version/SPs/SP_FinalizarPartidaConElo.sql:124](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_FinalizarPartidaConElo.sql:124>); clase/objeto `Procedimiento SQL (sin clase)`; método/actividad `FinalizarPartidaConElo`.
- **Validación candidata:** Tiempo aún vigente, cero y snapshot ausente; verificar qué consumidores activan la bandera.

### RN-PAR-009 · Revancha conserva opciones e invierte colores.

**Estado:** Implementada en fuente. **Flujo:** F01. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** puedeSolicitarRevancha devuelve true.
- **Comportamiento exacto:** Clona opciones, invierte color local/rival, limpia gameId y flags de desafío; guarda previousGameId y excludeAvailabilityGameId.
- **Estado/salida:** Nueva invitación; no reutilización del ID terminado.
- **Evidencia:** [XMLModelProvider/Templates/PageTemplates/Chess/ChessBattle/ChessBattle.js:8279](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/ChessBattle/ChessBattle.js:8279>); clase/objeto `ChessBattle (funciones de página)`; método/actividad `crearOpcionesRevancha`.
- **Validación candidata:** Dos humanos, rechazo/timeout; contrastar exclusiones bot/torneo/aula en puedeSolicitarRevancha.

### RN-TOR-001 · Inscripción ya activa es idempotente; aforo cuenta inactivos.

**Estado:** Implementada en fuente. **Flujo:** F03. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Torneo existente y no finalizado.
- **Comportamiento exacto:** Retorna YA_ACTIVO si fila activa; para usuario nuevo compara máximo positivo contra todas las filas TORJugador. Reactivación no consume una nueva fila.
- **Estado/salida:** YA_ACTIVO, AFORO_COMPLETO o alta/reactivación.
- **Evidencia:** [XMLModelProvider/Version/SPs/SP_UnirseTorneoJugador.sql:86](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_UnirseTorneoJugador.sql:86>); clase/objeto `Procedimiento SQL (sin clase)`; método/actividad `UnirseTorneoJugador`.
- **Validación candidata:** Mismo usuario repetido, aforo lleno con inactivos y reactivación.

### RN-TOR-002 · Bloquea otra inscripción activa en torneo del mismo día.

**Estado:** Implementada en fuente. **Flujo:** F03. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** No aplica retorno temprano YA_ACTIVO.
- **Comportamiento exacto:** Busca otro TORJugador activo en torneo distinto no finalizado con FechaInicio de la misma fecha calendario; no compara solapamiento horario.
- **Estado/salida:** TORNEO_MISMO_DIA.
- **Evidencia:** [XMLModelProvider/Version/SPs/SP_UnirseTorneoJugador.sql:143](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_UnirseTorneoJugador.sql:143>); clase/objeto `Procedimiento SQL (sin clase)`; método/actividad `UnirseTorneoJugador`.
- **Validación candidata:** Mismo día con horarios distintos y días distintos.

### RN-TOR-003 · Arena exige tipo y mínimo de inscritos.

**Estado:** Implementada en fuente. **Flujo:** F03. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Solicitud de pareja para torneo.
- **Comportamiento exacto:** Tipo debe ser -1036; si mínimo positivo, cuenta inscritos y rechaza cuando no alcanza. Obtiene FEN del torneo únicamente para TipoPartida=6.
- **Estado/salida:** Partida Arena o rechazo; FenInicial NULL para otras variantes.
- **Evidencia:** [XMLModelProvider/Version/SPs/SP_CrearPartidaTorneoArena.sql:60](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_CrearPartidaTorneoArena.sql:60>); clase/objeto `Procedimiento SQL (sin clase)`; método/actividad `CrearPartidaTorneoArena`.
- **Validación candidata:** Mínimo insuficiente y Handicap con FEN turno negro.

### RN-TOR-004 · Suizo controla rondas, mínimo y partidas sin terminar.

**Estado:** Implementada en fuente. **Flujo:** F03. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Tipo -1037, Rondas>0 y mínimo alcanzado; al menos dos jugadores considerados.
- **Comportamiento exacto:** Si ronda actual tiene partidas -1018/-1019 devuelve RONDA_ACTUAL_CON_PARTIDAS; si ronda alcanza total devuelve RONDAS_COMPLETAS; en otro caso incrementa ronda.
- **Estado/salida:** Resultado/Motivo y nueva ronda cuando procede.
- **Evidencia:** [XMLModelProvider/Version/SPs/SP_EmparejarTorneoSuizo.sql:44](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_EmparejarTorneoSuizo.sql:44>); clase/objeto `Procedimiento SQL (sin clase)`; método/actividad `EmparejarTorneoSuizo`.
- **Validación candidata:** Ronda activa, límite total y jugadores insuficientes.

### RN-TOR-005 · Descanso Suizo puntúa dos.

**Estado:** Implementada en fuente. **Flujo:** F03. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Número impar y mayor que uno; jugador de descanso seleccionado.
- **Comportamiento exacto:** Selección previa prioriza historial de descansos y puntaje bajo; al jugador sin pareja suma 2.0. No se debe sustituir por un punto de un reglamento externo.
- **Estado/salida:** TORJugador.Puntaje incrementado.
- **Evidencia:** [XMLModelProvider/Version/SPs/SP_EmparejarTorneoSuizo.sql:586](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_EmparejarTorneoSuizo.sql:586>); clase/objeto `Procedimiento SQL (sin clase)`; método/actividad `EmparejarTorneoSuizo`.
- **Validación candidata:** Cinco jugadores, rondas sucesivas y distribución de descansos.

### RN-TOR-006 · Partida terminada fuera de horario no suma puntaje.

**Estado:** Implementada en fuente. **Flujo:** F03. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Partida vinculada a torneo y TORJugador aún vinculado a esa partida.
- **Comportamiento exacto:** Compara FechaHoraFin (o hora actual si NULL) con fecha/hora límite. Si supera límite, libera PARPartida en TORJugador y retorna sin puntuar.
- **Estado/salida:** FUERA_DE_HORARIO_NO_PUNTUA; no cambia Elo aquí.
- **Evidencia:** [XMLModelProvider/Version/SPs/SP_PostProcesarPartidaTorneo.sql:67](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_PostProcesarPartidaTorneo.sql:67>); clase/objeto `Procedimiento SQL (sin clase)`; método/actividad `PostProcesarPartidaTorneo`.
- **Validación candidata:** Fin antes del límite con postproceso tardío; fin después y fecha fin ausente.

### RN-TOR-007 · Puntaje de torneo es 2/1/0 con bono de racha Arena.

**Estado:** Implementada en fuente. **Flujo:** F03. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** GanadorId NULL representa empate.
- **Comportamiento exacto:** Victoria=2, empate=1, derrota=0. Empate/derrota reinicia racha; victoria incrementa. Arena desde segunda victoria añade min(MaxRacha, ROUND(MinRacha+(racha-2)*IncrementoRacha,0)).
- **Estado/salida:** Actualiza puntos/contadores; desvincula PARPartida y recalcula puestos.
- **Evidencia:** [XMLModelProvider/Version/SPs/SP_PostProcesarPartidaTorneo.sql:90](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_PostProcesarPartidaTorneo.sql:90>); clase/objeto `Procedimiento SQL (sin clase)`; método/actividad `PostProcesarPartidaTorneo`.
- **Validación candidata:** Victoria doble, empate, tope de bono; reintento devuelve YA_PROCESADO al no haber vínculo.

### RN-ACA-001 · Validación distingue propietario, docente y matrícula previa.

**Estado:** Implementada en fuente. **Flujo:** F07. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Oferta consultada con academia.
- **Comportamiento exacto:** Prioridad: propietario→3, docente→4, pendiente -1031→1, aprobada -1032→2, resto→0. Consulta ACAAlumno.Usuario, no ALUAlumno.
- **Estado/salida:** Escalar 0/1/2/3/4.
- **Evidencia:** [XMLModelProvider/Version/SPs/SP_ValidarInscripcion.sql:26](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_ValidarInscripcion.sql:26>); clase/objeto `Procedimiento SQL (sin clase)`; método/actividad `ValidarInscripcion`.
- **Validación candidata:** Propietario y docente coincidentes; duplicadas pendiente/aprobada; oferta inexistente.

### RN-ACA-002 · Inscripción nace pendiente y diferencia pago único/suscripción.

**Estado:** Implementada; prevención de duplicados no demostrada. **Flujo:** F07. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** ACAAlumno ya recuperado; usuario distinto de docente y propietario.
- **Comportamiento exacto:** TipoPago -1048 inserta Estado=-1031, EstadoSuscripcion=-1050; -1049 inserta Estado=-1031 y EstadoSuscripcion=-1051. No hay chequeo de duplicados dentro de este workflow.
- **Estado/salida:** ACAInscripcion nueva con monto de oferta.
- **Evidencia:** [Environments/Chess/Workflows/Reusable/InscribirGrupo.xml:29](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Workflows/Reusable/InscribirGrupo.xml:29>); clase/objeto `Workflow InscribirGrupo`; método/actividad `InsertarInscripcionUnico / InsertarInscripcionSuscripcion`.
- **Validación candidata:** Invocación repetida y concurrente, usuario sin ACAAlumno; contrastar validación previa del cliente.

### RN-ACA-003 · Crear curso inicializa tablero sin devolver resultado auxiliar.

**Estado:** Implementada en fuente. **Flujo:** F07. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** INSERT de ACACurso y ausencia de módulos.
- **Comportamiento exacto:** Trigger llama safe_LMS_AddModule con nombres Tablero, SoloSiSinModulos=1 y DevolverResultado=0; no está definido AFTER UPDATE.
- **Estado/salida:** Estructura inicial vía SP; evita un resultset auxiliar del trigger.
- **Evidencia:** [XMLModelProvider/Version/SPs/TR_Chess_ACACurso_CrearTableroInicial.sql:3](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/TR_Chess_ACACurso_CrearTableroInicial.sql:3>); clase/objeto `Trigger SQL (sin clase)`; método/actividad `TR_Chess_ACACurso_CrearTableroInicial`.
- **Validación candidata:** Inserción múltiple, edición posterior y curso ya con módulo.

### RN-ACA-004 · Docente entra sin saldo de alumno.

**Estado:** Implementada en fuente. **Flujo:** F04. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Oferta válida; docente resuelto por USUUsuario.Usuario→XTUsuarios.
- **Comportamiento exacto:** Actualiza o inserta CURParticipante y devuelve TieneAcceso=1 con Alumno/AluCurso=0.
- **Estado/salida:** Acceso docente sin matrícula de estudiante.
- **Evidencia:** [XMLModelProvider/Version/SPs/safe_LMS_EnterCourse.sql:45](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/safe_LMS_EnterCourse.sql:45>); clase/objeto `Procedimiento SQL (sin clase)`; método/actividad `safe_LMS_EnterCourse`.
- **Validación candidata:** Docente sin saldo ni ALUAlumno; docente ajeno al curso.

### RN-ACA-005 · Alumno necesita matrícula aprobada y saldo salvo gratuidad explícita.

**Estado:** Implementada en fuente. **Flujo:** F04. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Identidades ALUAlumno, USUUsuario y ACAAlumno resueltas; oferta válida.
- **Comportamiento exacto:** Selecciona inscripción aprobada -1032 más reciente. Sólo Monto=0 hace gratuito; NULL no. Rechaza vínculos ausentes o saldo <=0 en pagado; autorizado registra participante y crea ALUCurso si falta con Matricula=26.
- **Estado/salida:** TieneAcceso, AluCurso, SesionesDisponibles, EsCursoGratuito y Motivo.
- **Evidencia:** [XMLModelProvider/Version/SPs/safe_LMS_EnterCourse.sql:88](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/safe_LMS_EnterCourse.sql:88>); clase/objeto `Procedimiento SQL (sin clase)`; método/actividad `safe_LMS_EnterCourse`.
- **Validación candidata:** Monto NULL/cero/positivo, vínculo de identidad roto y aprobación pendiente.

### RN-ACA-006 · Ingreso de alumno sólo admite sesión iniciada del curso correspondiente.

**Estado:** Implementada en fuente. **Flujo:** F04. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** CURSesion Estado=53 y ALUCurso del mismo CURCursoAbierto.
- **Comportamiento exacto:** Revalida identidad y última matrícula aprobada; usa bloqueo y transacción/savepoint. Crea ALUSesion si falta, con Presencia=1 y Puntaje=0.
- **Estado/salida:** AluSesion, Registrado, Minutos, TieneAcceso, saldo y Transmision.
- **Evidencia:** [XMLModelProvider/Version/SPs/safe_LMS_JoinSession.sql:28](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/safe_LMS_JoinSession.sql:28>); clase/objeto `Procedimiento SQL (sin clase)`; método/actividad `safe_LMS_JoinSession`.
- **Validación candidata:** Sesión terminada, ALUCurso de otro curso y matrícula revocada.

### RN-ACA-007 · JoinSession pagado descuenta una unidad incluso con asistencia existente.

**Estado:** Implementada; posible defecto funcional a decidir. **Flujo:** F04. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Saldo positivo y matrícula válida; rama posterior a búsqueda/alta ALUSesion.
- **Comportamiento exacto:** UPDATE SesionesDisponibles=saldo-1 está fuera de IF @ALUSesion<=0. Reingreso admitido vuelve a descontar; con saldo agotado se rechaza antes de devolver la asistencia existente.
- **Estado/salida:** Saldo decrementado; gratuito registra asistencia sin consumir.
- **Evidencia:** [XMLModelProvider/Version/SPs/safe_LMS_JoinSession.sql:108](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/safe_LMS_JoinSession.sql:108>); clase/objeto `Procedimiento SQL (sin clase)`; método/actividad `safe_LMS_JoinSession`.
- **Validación candidata:** Dos JoinSession iguales y recarga con saldo inicial 1/2; decidir si el consumo debe ser por ingreso o por sesión.

### RN-AUL-001 · Sólo docente puede iniciar; hay exclusión de inicio/finalización/captura.

**Estado:** Implementada en fuente. **Flujo:** F04. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** IsTrainer true; sin start/finish pendiente, Recording, _startPromise o _stopping.
- **Comportamiento exacto:** Invoca safe_LMS_StartSession(CURAbierto), toma Data[0].sesid y envía ses_start. Luego solicita captura; si se deniega la clase continúa sin grabación.
- **Estado/salida:** SessionId asignado; bandera de inicio liberada en finally.
- **Evidencia:** [XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:9118](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:9118>); clase/objeto `LMSCourse / manejador de página`; método/actividad `click.classroomSession ButStartSes`.
- **Validación candidata:** Pruebas disponibles classroom-recorder.js y classroom-capture-recovery.cjs; sin ejecutar.

### RN-AUL-002 · Finalizar sesión limpia aula antes de esperar subida final.

**Estado:** Implementada en fuente. **Flujo:** F04. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Docente y sin finalización pendiente; respuesta válida de safe_LMS_EndSession.
- **Comportamiento exacto:** Llama Recorder.Stop, libera bloqueo PGN, detiene transmisión y restaura tablero; emite ses_end, limpia configuración/marcador y pone SessionId=0. Después espera grabación y solicita descarga si hay datos.
- **Estado/salida:** Aula inactiva; resultado de captura informa copia del servidor completa o fallida.
- **Evidencia:** [XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:9173](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:9173>); clase/objeto `LMSCourse / manejador de página`; método/actividad `click.classroomSession ButFinishSes`.
- **Validación candidata:** classroom-recorder.js: último fragmento debe conservar sesión original y no descargar antes de terminar.

### RN-AUL-003 · Captura fija callback y serializa fragmentos WebM.

**Estado:** Implementada en fuente. **Flujo:** F04. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Pantalla y micrófono aceptados, mismo runId.
- **Comportamiento exacto:** MediaRecorder video/webm produce cada 5000 ms; acumula todos los blobs locales y encadena uploads. Callback del inicio conserva sessionId; Upload exige >0 y target ses_<id>.webm.
- **Estado/salida:** POST FUHandler.ashx; copia local independiente.
- **Evidencia:** [XMLModelProvider/Templates/PageTemplates/LMSCourse/common.js:977](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/common.js:977>); clase/objeto `Recorder`; método/actividad `StartCapture / Upload`.
- **Validación candidata:** classroom-recorder.js, classroom-capture-locked-upload.cjs; validar secuencia y destino de último fragmento.

### RN-AUL-004 · Upload ambiguo no se reintenta y detiene los siguientes envíos.

**Estado:** Implementada en fuente. **Flujo:** F04. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Fallo de un append o timeout.
- **Comportamiento exacto:** Marca UploadError, conserva blobs locales y omite uploads posteriores; Stop espera finalización hasta 5s y drenaje hasta 65s, abortando request activo al vencer. Upload usa timeout 60s.
- **Estado/salida:** recorded/uploaded/captureError separados; descarga local todavía posible.
- **Evidencia:** [XMLModelProvider/Templates/PageTemplates/LMSCourse/common.js:983](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/common.js:983>); clase/objeto `Recorder`; método/actividad `StartCapture / Stop`.
- **Validación candidata:** Forzar fragmento fallido/lento en futuro entorno autorizado; comprobar que no se duplican bytes.

### RN-AUL-005 · Permisos tardíos no reactivan una captura cancelada.

**Estado:** Implementada en fuente. **Flujo:** F04. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Solicitud de medio pendiente.
- **Comportamiento exacto:** Timeout de permiso por defecto 60s; Stop invalida runId y cancela espera. Si llega stream antiguo, detiene sus pistas.
- **Estado/salida:** Sin grabación nueva del intento cancelado; recursos liberados.
- **Evidencia:** [XMLModelProvider/Templates/PageTemplates/LMSCourse/common.js:936](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/common.js:936>); clase/objeto `Recorder`; método/actividad `AcquireMedia / Stop`.
- **Validación candidata:** classroom-capture-recovery.cjs y classroom-recorder.js: aceptar permiso después de finalizar.

### RN-AUL-006 · Autoapertura respeta acceso, rol y visibilidad.

**Estado:** Implementada en fuente. **Flujo:** F05. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** ClassroomContentAccess=true; rol esperado coincide; sin actividad ya seleccionada o autoabierta.
- **Comportamiento exacto:** Docente intenta restaurar ejercicio activo; si no, selecciona primera actividad con ID válido, saltando nodos ocultos y privados no mostrados.
- **Estado/salida:** Click de actividad una vez; sin acceso devuelve false.
- **Evidencia:** [XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:315](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:315>); clase/objeto `LMSCourse (funciones auxiliares)`; método/actividad `lmsCourseOpenFirstActivity`.
- **Validación candidata:** Docente/alumno, módulo privado y curso sin actividad visible.

### RN-AUL-007 · Tablero embebido lleva contexto explícito de aula.

**Estado:** Implementada en fuente. **Flujo:** F05. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Actividad elegida.
- **Comportamiento exacto:** Construye WidgetPage.aspx con tmpl=chessbattle, mode=classroom, actId, userIdCR, xtUserIdCR, instanceIdCR, course_student y nombre codificados.
- **Estado/salida:** Iframe recibe IDs LMS; no demuestra autorización del servidor por tener parámetros.
- **Evidencia:** [XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:189](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:189>); clase/objeto `LMSCourse (funciones auxiliares)`; método/actividad `lmsCourseBuildClassroomBoardUrl`.
- **Validación candidata:** classroom-board-readiness.cjs/http.cjs; comparar aula y frontoffice normal.

### RN-AUL-008 · Readiness requiere documento actual y configuración del tablero.

**Estado:** Implementada en fuente. **Flujo:** F05. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Aula con acceso, iframe de tablero y documento esperado.
- **Comportamiento exacto:** Sólo ready aplica defaults; el watchdog de 30s intenta completar defaults y si no ofrece recuperación. Roles, coordenadas y restauración son parte del arranque, no sólo load del iframe.
- **Estado/salida:** Capa de carga se retira al completar inicialización; eventos viejos se ignoran.
- **Evidencia:** [XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:3950](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:3950>); clase/objeto `LMSCourse`; método/actividad `ClassroomBoardStateChanged / ApplyClassroomBoardVisualDefaults`.
- **Validación candidata:** classroom-board-readiness.cjs: documento viejo, retry, demora, sin acceso y recurso cacheado.

### RN-AUL-009 · Control de colores determina quién puede jugar en aula.

**Estado:** Implementada en fuente. **Flujo:** F05. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** board.classroom y userData; players disponibles.
- **Comportamiento exacto:** Sin controllers explícitos ambos colores vuelven al docente; antes de playStarted todos esperan como espectadores. Después ambos colores→singlePlayer; uno→playerMe correspondiente; ninguno→espectador. Cambio de control elimina premove incompatible.
- **Estado/salida:** Estado local de movimiento; no ACL de API comprobada.
- **Evidencia:** [XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Board.js:6240](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Board.js:6240>); clase/objeto `Board`; método/actividad `_applyClassroomRoles`.
- **Validación candidata:** classroom-control-stamp.js, classroom-control-revision.js; cesión y recuperación de ambos colores.

### RN-AUL-010 · Alumno reintenta snapshot hasta confirmación de aplicación.

**Estado:** Implementada en fuente. **Flujo:** F05. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Alumno en sesión iniciada y board classroom vigente.
- **Comportamiento exacto:** Crea requestId/token; reenvía con espera exponencial 500ms hasta 5s. Cambio de tablero/token/sesión invalida la tarea; envío RTC por sí solo no confirma aplicación.
- **Estado/salida:** Convergencia por snapshot; número total de reintentos no acotado por esta función.
- **Evidencia:** [XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:4494](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:4494>); clase/objeto `LMSCourse`; método/actividad `ScheduleClassroomGameInfoRequest`.
- **Validación candidata:** classroom-resync-retry.js, classroom-snapshot-playable.js y classroom-move-recovery.js.

### RN-AUL-011 · El docente publica estado autoritativo del tablero de aula.

**Estado:** Implementada en fuente. **Flujo:** F05. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Docente, sesión iniciada, iframe classroom, playStarted y actividad válida.
- **Comportamiento exacto:** Captura runtime y emite game info; recuperación del alumno solicita ese estado. La autoridad es el navegador docente, no un motor de reglas SQL demostrado.
- **Estado/salida:** Snapshot de sesión/actividad para sincronizar alumnos.
- **Evidencia:** [XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:4555](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:4555>); clase/objeto `LMSCourse`; método/actividad `BroadcastClassroomAuthoritativeState`.
- **Validación candidata:** Docente ausente, reconexión y snapshot desfasado; classroom-navigation-ack.js.

### RN-CHT-001 · Chat y comandos tipados se persisten antes del aviso RTC.

**Estado:** Implementada en fuente. **Flujo:** F04. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Texto u objeto; curso y usuario de campos LMS.
- **Comportamiento exacto:** Con type no vacío serializa prefijo [#_#]+JSON; llama AddChatMessage. Sólo tras HandleAjaxResponse válida llama ChatSync.committed.
- **Estado/salida:** true/false de guardado; RTC invalida lectura, no sustituye persistencia.
- **Evidencia:** [XMLModelProvider/Templates/PageTemplates/LMSCourse/common.js:48](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/common.js:48>); clase/objeto `Common`; método/actividad `SendMessge`.
- **Validación candidata:** classroom-chat-sync.js y classroom-chat-outbox.js; fallo SP no debe confirmar.

### RN-CHT-002 · Chat incremental ordena por ID y evita consulta simultánea.

**Estado:** Implementada en fuente. **Flujo:** F04. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Cursor lastMsg y curso.
- **Comportamiento exacto:** Consulta safe_LMS_ChatMessages(InternalId,LastId), ordena IDs ascendentes, omite <=cursor y entrega initialSync cuando cursor=0; libera requestInFlight en éxito/error.
- **Estado/salida:** Cursor avanza sólo para mensajes procesados.
- **Evidencia:** [XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:8781](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:8781>); clase/objeto `LMSCourse (cierre de inicialización)`; método/actividad `CheckMessages`.
- **Validación candidata:** IDs fuera de orden, repetidos y fallo de lectura; no se ha inspeccionado implementación SQL de este SP.

### RN-CHT-003 · RTC de chat sólo dispara relectura y presencia contextual.

**Estado:** Implementada en fuente. **Flujo:** F04. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Coinciden curso, instancia y docente; remitente no propio.
- **Comportamiento exacto:** Changed pide lectura incluso sin igualdad de sesión; presencia exige sesión actual. Agrupa requests con separación mínima 250ms; sondeo siempre cada 5s. IDs son XT y no anuncia online global de Chess.
- **Estado/salida:** Actualización desde servidor; presencia viva registra alumno en marcador.
- **Evidencia:** [XMLModelProvider/Templates/PageTemplates/LMSCourse/ChatSync.js:67](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/ChatSync.js:67>); clase/objeto `ClassroomChatSync`; método/actividad `receive / request / start`.
- **Validación candidata:** classroom-chat-sync.js: aviso de otra instancia/sesión, reconnect y varios avisos seguidos.

### RN-CHT-004 · Ausencia del recurso ChatSync conserva sondeo y resto de inicialización.

**Estado:** Implementada en cambios locales; no prueba de despliegue. **Flujo:** F04. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Recurso independiente ausente o cacheado.
- **Comportamiento exacto:** Detiene sincronizador anterior; si constructor no existe instala intervalo 5s y CheckMessages inmediato en lugar de instanciarlo.
- **Estado/salida:** ChatSync=null con respaldo activo.
- **Evidencia:** [XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:8842](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:8842>); clase/objeto `LMSCourse / inicialización`; método/actividad `bootstrap ChatSync`.
- **Validación candidata:** classroom-chat-bootstrap.cjs sólo comprueba patrones; validar comportamiento futuro en navegador.

### RN-CHT-005 · Burbuja optimista se confirma por texto, usuario e ID posterior.

**Estado:** Implementada en fuente. **Flujo:** F04. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Mensaje propio pendiente con afterId.
- **Comportamiento exacto:** Escapa HTML; busca primer outbox con mismo texto/usuario e id>afterId, retira burbuja optimista cuando llega fila real. Fallo retira burbuja; no hay UUID idempotente mostrado.
- **Estado/salida:** Evita duplicación visual usual, sin garantía de entrega exactamente una vez.
- **Evidencia:** [XMLModelProvider/Templates/PageTemplates/LMSCourse/common.js:91](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/common.js:91>); clase/objeto `Common`; método/actividad `BeginOwnChatMessage / ConfirmOwnChatMessage`.
- **Validación candidata:** Dos mensajes iguales y respuesta ambigua; classroom-chat-outbox.js.

### RN-EST-001 · Detalle permite dueño o estudio público activo.

**Estado:** Implementada en fuente. **Flujo:** F06. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** estudioId y usuarioId recibidos.
- **Comportamiento exacto:** Situacion=-1038 o NULL y (Usuario=usuarioId o Visivilidad=-1053). Campo real se llama Visivilidad.
- **Estado/salida:** Filas de detalle; sin coincidencia no da acceso por esta consulta.
- **Evidencia:** [Environments/Chess/Workflows/Reusable/ESTEstudio_ObtenerDetalle.xml:11](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Workflows/Reusable/ESTEstudio_ObtenerDetalle.xml:11>); clase/objeto `Workflow ESTEstudio_ObtenerDetalle`; método/actividad `GetEstudio`.
- **Validación candidata:** Dueño, tercero público, tercero privado e inactivo; comprobar identidad ligada al token en runtime.

### RN-EST-002 · Invitado accede sólo a estudio privado y vínculo activo.

**Estado:** Implementada en fuente. **Flujo:** F06. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** UsuarioInvitado coincide con usuarioId.
- **Comportamiento exacto:** Exige vínculo Situacion=-1038, Visivilidad=-1054 y estudio activo o NULL.
- **Estado/salida:** Detalle compartido; invitación inactiva no retorna.
- **Evidencia:** [Environments/Chess/Workflows/Reusable/ESTEstudio_ObtenerDetalleInvitado.xml:7](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Workflows/Reusable/ESTEstudio_ObtenerDetalleInvitado.xml:7>); clase/objeto `Workflow ESTEstudio_ObtenerDetalleInvitado`; método/actividad `GetEstudio`.
- **Validación candidata:** Invitado revocado y conversión privado→público.

### RN-EST-003 · Propietario o invitado privado activo puede agregar capítulos.

**Estado:** Implementada en fuente. **Flujo:** F06. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Validación de estudio activo y relación de usuario.
- **Comportamiento exacto:** Guarda ESTEstudio, Nombre, Fen, Pgn, Orientacion y Orden. Rama invitado sólo si no ganó rama propietario; lector público no tiene rama de escritura.
- **Estado/salida:** ESTCapitulo insertado por SXP; no hay validador sintáctico PGN aquí.
- **Evidencia:** [Environments/Chess/Workflows/Reusable/ESTCapitulo_Guardar.xml:15](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Workflows/Reusable/ESTCapitulo_Guardar.xml:15>); clase/objeto `Workflow ESTCapitulo_Guardar`; método/actividad `ValidarPropietario / ValidarInvitado / SaveCapitulo*`.
- **Validación candidata:** Matriz propietario/invitado/visitante y PGN inválido; verificar identidad del llamador.

### RN-EST-004 · Edición resuelve primero el estudio real del capítulo.

**Estado:** Implementada en fuente. **Flujo:** F06. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** capituloId existente; dueño o invitado activo privado.
- **Comportamiento exacto:** Deriva EstudioId de ESTCapitulo y actualiza Fen/Pgn/Orientacion tras validaciones. No se observa condición de versión o ETag.
- **Estado/salida:** Contenido reemplazado; concurrencia entre editores no resuelta aquí.
- **Evidencia:** [Environments/Chess/Workflows/Reusable/ESTCapitulo_ActualizarContenido.xml:6](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Workflows/Reusable/ESTCapitulo_ActualizarContenido.xml:6>); clase/objeto `Workflow ESTCapitulo_ActualizarContenido`; método/actividad `GetCapitulo / UpdateCapituloPropietario / UpdateCapituloInvitado`.
- **Validación candidata:** Intentar capítulo de otro estudio y ediciones simultáneas autorizadas.

### RN-EST-005 · Importación múltiple divide PGN por cabecera Event.

**Estado:** Implementada en fuente. **Flujo:** F06. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Usuario con canEditStudyChapters; PGN ingresado.
- **Comportamiento exacto:** Separa por [Event; si no hay tags trata texto no vacío como una partida. createNewChapter extrae cabecera FEN cuando existe y envía datos al servicio.
- **Estado/salida:** Uno o varios capítulos; no asumir parser PGN universal por esta división.
- **Evidencia:** [XMLModelProvider/Templex/Packages/Chess/Views/StudyDetail/StudyDetail.Client.js:854](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/StudyDetail/StudyDetail.Client.js:854>); clase/objeto `Chess_Views_StudyDetail`; método/actividad `splitPgnGames / createNewChapter`.
- **Validación candidata:** PGN multijuego, sin Event, FEN negro, comentarios y variantes.

### RN-EST-006 · Autoguardado serializa instantáneas locales de PGN.

**Estado:** Implementada en fuente. **Flujo:** F06. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Edición permitida, capítulo y árbol presentes.
- **Comportamiento exacto:** Copia árbol, genera PGN/FEN/orientación y encola promesa; savedVersion sólo limpia pending si coincide con versión actual. Antes de salir/cambiar capítulo se intenta flush.
- **Estado/salida:** Orden preservado dentro de esa vista; no bloqueo entre usuarios.
- **Evidencia:** [XMLModelProvider/Templex/Packages/Chess/Views/StudyDetail/StudyDetail.Client.js:1105](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/StudyDetail/StudyDetail.Client.js:1105>); clase/objeto `Chess_Views_StudyDetail`; método/actividad `scheduleChapterSave / persistCurrentChapter / flushCurrentChapterSave`.
- **Validación candidata:** Cambios rápidos, fallo de guardado, cambio de capítulo y dos editores.

### RN-TRA-001 · Rush exige configuración de tipo reconocible y separa aula.

**Estado:** Implementada en fuente. **Flujo:** F08. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Parámetros URL y localStorage.
- **Comportamiento exacto:** Reconoce tipos individual/rush/battle; configuración residual por sí sola no debe convertir navegación aula en batalla. Se mantiene estado rushConfig y rushStats para recuperación.
- **Estado/salida:** Modo de ejercicios inicializado según contexto.
- **Evidencia:** [XMLModelProvider/Templex/Packages/Chess/Views/Puzzles/Puzzles.Client.js:28](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/Puzzles/Puzzles.Client.js:28>); clase/objeto `Chess_Views_Puzzles`; método/actividad `constructor`.
- **Validación candidata:** training-rush-replay.js; entrada classroom con restos de rushConfig.

### RN-TRA-002 · Rush temporal usa deadline y offset de reloj.

**Estado:** Implementada en fuente. **Flujo:** F08. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** mode=time; timeLimit expresado en minutos.
- **Comportamiento exacto:** Calcula deadline startedAt+timeLimit×60000, compara Date.now+offset, tick cada 200ms; mientras carga ejercicio no procesa tick, pero no reinicia deadline. Sin tiempo muestra elapsed.
- **Estado/salida:** Tiempo cero llama endRushSession; persiste progreso cada cinco segundos observados.
- **Evidencia:** [XMLModelProvider/Templex/Packages/Chess/Views/Puzzles/Puzzles.Client.js:3132](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/Puzzles/Puzzles.Client.js:3132>); clase/objeto `Chess_Views_Puzzles`; método/actividad `startRushTimer`.
- **Validación candidata:** Suspender pestaña/carga lenta; offset fallido usa respaldo local.

### RN-TRA-003 · Resultado de ejercicio gobierna objetivo y errores.

**Estado:** Implementada en fuente. **Flujo:** F08. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Rush en ejecución y resultado recibido.
- **Comportamiento exacto:** ok suma completed y cada cinco aciertos sube level; otro suma errors. Battle termina por objetivo o maxErrors; survival por maxErrors o 3; agotamiento de cola también termina. Espera que se resuelva la promesa del registro del último ejercicio, cuyo error se captura, antes del cierre; esperar no certifica guardado exitoso.
- **Estado/salida:** stopRushSession con razón; métricas/historial actualizados.
- **Evidencia:** [XMLModelProvider/Templex/Packages/Chess/Views/Puzzles/Puzzles.Client.js:3561](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/Puzzles/Puzzles.Client.js:3561>); clase/objeto `Chess_Views_Puzzles`; método/actividad `handleRushResult`.
- **Validación candidata:** Último acierto, tercer fallo survival, cola vacía y fallo de persistencia.

### RN-TRA-004 · Rush individual persiste una batalla consigo mismo.

**Estado:** Implementada en fuente. **Flujo:** F08. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Valores usuarioId, dificultad, duración, objetivos y resultados recibidos.
- **Comportamiento exacto:** Inserta BTLBatalla con Retador=Rival=Ganador=usuario, Estado=-1061, Origen=-1063 y fechas GETDATE; rival con cero aciertos/errores. No recalcula resultados en este XML.
- **Estado/salida:** Fila nueva por invocación; idempotencia no visible.
- **Evidencia:** [Environments/Chess/Workflows/Reusable/RegistrarRushIndividual.xml:9](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Workflows/Reusable/RegistrarRushIndividual.xml:9>); clase/objeto `Workflow RegistrarRushIndividual`; método/actividad `InsertRush`.
- **Validación candidata:** Reenvío y datos fuera de rango; verificar autoridad y deduplicación de resultados.

### RN-TRA-005 · Repetir entrenamiento conserva preferencias, no identidad de batalla.

**Estado:** Implementada en fuente. **Flujo:** F08. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** isRush y rushConfig válidos.
- **Comportamiento exacto:** Copia dificultad, modo, límites y tema; en battle también pestaña, ejercicios, errores y amigo. Omite battleId, puzzleIds y startedAt. Retorna a TrainingTopics si hay tema, si no Training.
- **Estado/salida:** Preferencia limpia para nueva sesión.
- **Evidencia:** [XMLModelProvider/Templex/Packages/Chess/Views/Puzzles/Puzzles.Client.js:4062](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/Puzzles/Puzzles.Client.js:4062>); clase/objeto `Chess_Views_Puzzles`; método/actividad `getRushReplayPreference / getRushResultsUrl`.
- **Validación candidata:** training-rush-replay.js: tema/general, amigo/aleatorio y aislamiento classroom.

### RN-TRA-006 · Cierre Rush usa cerrojo y salida de recuperación.

**Estado:** Implementada en fuente. **Flujo:** F08. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** rushSessionEnding false.
- **Comportamiento exacto:** Fija cerrojo y ejecuta complete; si falla llama recover y si vuelve a fallar libera cerrojo y redirige Training. En battle intenta snapshot RTC final y espera 350ms antes de cierre backend.
- **Estado/salida:** No garantiza persistencia exitosa sólo por salir de pantalla.
- **Evidencia:** [XMLModelProvider/Templex/Packages/Chess/Views/Puzzles/Puzzles.Client.js:4041](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/Puzzles/Puzzles.Client.js:4041>); clase/objeto `Chess_Views_Puzzles`; método/actividad `endRushSession / completeRushSessionEnd`.
- **Validación candidata:** Desconexión RTC y fallo de workflow final; registrar resultado recuperado.

### RN-PAG-001 · Pago único se verifica consultando Mercado Pago.

**Estado:** Implementada en fuente. **Flujo:** F07. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** paymentId recibido; credencial configurada sin documentar valor.
- **Comportamiento exacto:** GET /v1/payments/<id>; extrae external_reference con formato cob_<entero positivo>, transaction_amount y pago.id. PagoAprobado=1 sólo status=approved, currency_id=PEN y referencia válida.
- **Estado/salida:** Invoca ConfirmarPagoYAsignarSesiones; URL de retorno no es prueba suficiente.
- **Evidencia:** [Environments/Chess/Workflows/Reusable/actualizarPago.xml:17](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Workflows/Reusable/actualizarPago.xml:17>); clase/objeto `Workflow actualizarPago / script JS`; método/actividad `verificarPago`.
- **Validación candidata:** Respuesta pending/rejected, moneda distinta, referencia mal formada e ID inexistente.

### RN-PAG-002 · Acreditación exige aprobación, referencia y monto válidos.

**Estado:** Implementada en fuente. **Flujo:** F07. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Datos de verificación recibidos.
- **Comportamiento exacto:** Rechaza PagoAprobado distinto de 1; EsSuscripcion fuera de 0/1, referencia <=0, pago vacío y monto <=0 por las expresiones SQL visibles. No asumir validación de NULL total: NOT IN con NULL conserva semántica SQL.
- **Estado/salida:** Success=0, Error y cero sesiones acreditadas.
- **Evidencia:** [XMLModelProvider/Version/SPs/SP_ConfirmarPagoYAsignarSesiones.sql:25](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_ConfirmarPagoYAsignarSesiones.sql:25>); clase/objeto `Procedimiento SQL (sin clase)`; método/actividad `ConfirmarPagoYAsignarSesiones`.
- **Validación candidata:** Pago no aprobado, monto cero y parámetros NULL; no reproducir silenciosamente semántica de nulos.

### RN-PAG-003 · IdPago serializa e impide doble acreditación registrada.

**Estado:** Implementada en fuente. **Flujo:** F07. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Transacción abierta.
- **Comportamiento exacto:** sp_getapplock exclusivo por ChessPago:+primeros 200 caracteres, timeout 10s. Pago existente debe coincidir con referencia y EstadoPago=-1030; devuelve AlreadyProcessed=1 y cero sesiones nuevas.
- **Estado/salida:** Mismo pago no suma otra vez bajo estas condiciones.
- **Evidencia:** [XMLModelProvider/Version/SPs/SP_ConfirmarPagoYAsignarSesiones.sql:45](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_ConfirmarPagoYAsignarSesiones.sql:45>); clase/objeto `Procedimiento SQL (sin clase)`; método/actividad `ConfirmarPagoYAsignarSesiones`.
- **Validación candidata:** Confirmaciones concurrentes, IdPago en otra referencia y timeout de lock.

### RN-PAG-004 · Monto coincide a dos decimales y sesiones se acreditan transaccionalmente.

**Estado:** Implementada en fuente. **Flujo:** F07. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Cobranza/inscripción válida; cantidad de sesiones no negativa.
- **Comportamiento exacto:** Pago único toma sesiones/monto de cobranza; suscripción de oferta e inscripción y exige TipoPago=-1049. Compara ROUND(monto,2), marca/inserta cobranza pagada y suma sesiones; suscripción activa EstadoSuscripcion=-1052.
- **Estado/salida:** Success=1, SesionesAcreditadas, saldo, cobranza e inscripción.
- **Evidencia:** [XMLModelProvider/Version/SPs/SP_ConfirmarPagoYAsignarSesiones.sql:170](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_ConfirmarPagoYAsignarSesiones.sql:170>); clase/objeto `Procedimiento SQL (sin clase)`; método/actividad `ConfirmarPagoYAsignarSesiones`.
- **Validación candidata:** Monto con tercer decimal, cantidad 0/negativa y reintento después de commit.

### RN-USU-001 · Perfil valida formato y duplicidad de correo/alias desde cliente.

**Estado:** Implementada en fuente. **Flujo:** F09. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Usuario actual y valores editados.
- **Comportamiento exacto:** Rechaza email inválido; alias cambiado consulta USUUsuario; email cambiado consulta USUUsuario.Correo y XTUsuarios.UsuaCodigo, excluyendo fila que helper considera usuario actual.
- **Estado/salida:** ok/message; no prueba índice único ni autorización backend.
- **Evidencia:** [XMLModelProvider/Templex/Packages/Chess/Views/Profile/Profile.Client.js:1294](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/Profile/Profile.Client.js:1294>); clase/objeto `Chess_Views_Profile`; método/actividad `validateProfileUniqueFields`.
- **Validación candidata:** Alias/email duplicados y cambio concurrente; validar dominios distintos de ID en exclusión.

### RN-USU-002 · Vista de perfil actual guarda por forms/upd.

**Estado:** Implementada en fuente. **Flujo:** F09. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** userId no vacío.
- **Comportamiento exacto:** POST /api/forms/USUUsuario/upd con Row.InternalId y Values de nombre, apellidos, alias, correo, país, documento y teléfono. No usa el workflow ActualizarPerfil en este método.
- **Estado/salida:** Actualización delegada a API genérica; semántica del backend no visible.
- **Evidencia:** [XMLModelProvider/Templex/Packages/Chess/Views/Profile/Profile.Client.js:1186](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/Profile/Profile.Client.js:1186>); clase/objeto `Chess_Views_Profile`; método/actividad `saveProfileFields`.
- **Validación candidata:** Contrato de DTO y autorización del ID; distinguir SP legado de ruta consumida.

### RN-USU-003 · Iframe aula prioriza token genérico mediante bandera local.

**Estado:** Implementada en fuente. **Flujo:** F05. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Bandera __xtChessBattleClassroomUseGenericToken===true.
- **Comportamiento exacto:** Devuelve genericToken directamente; fuera de esa bandera la prioridad depende de tokenType, con fallback entre user/generic.
- **Estado/salida:** Selección de credencial cliente; no demuestra permisos sobre registros.
- **Evidencia:** [XMLModelProvider/Templates/PageTemplates/svc/ServiceBase.js:13](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/svc/ServiceBase.js:13>); clase/objeto `ServiceBase`; método/actividad `getToken`.
- **Validación candidata:** Vencimiento de token frontoffice en aula y fuera; revisión backend de scopes sin exponer valores.

### RN-AUL-012 · Grabación PGN comienza desde la posición actual, separada de WebM.

**Estado:** Implementada en fuente. **Flujo:** F05. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Sin _recordingStarted; tablero con restoreBoard, generateOption y startGame.
- **Comportamiento exacto:** Limpia PGN anterior y obtiene FEN con PrepareClassroomRecordingFromCurrentPosition; si falta no inicia. Fija classroomRecording=true y _recordingStarted=true, bloquea UI y selectores de turno. La función no contiene guardia IsTrainer propia; no convertir el contexto de UI en ACL.
- **Estado/salida:** Movimientos del ejercicio se registran en el tablero bajo bandera específica.
- **Evidencia:** [XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:7302](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:7302>); clase/objeto `LMSCourse`; método/actividad `RecordingStart`.
- **Validación candidata:** classroom-recorder.js/capture-recovery.cjs y revisión manual de PGN, FEN inicial y aislamiento de alumnos.

### RN-AUL-013 · Detener PGN libera bloqueo y restaura posición inicial del ejercicio.

**Estado:** Implementada en fuente. **Flujo:** F05. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Grabación PGN iniciada y board.genPGN disponible.
- **Comportamiento exacto:** Genera PGN, libera bloqueo y llama RestoreClassroomAfterRecording; si IsValidRecordingPgn acepta, conserva PGN y descarga automáticamente. Si no, borra PGN. Asignar queda habilitado en ambas ramas; validación posterior decide qué asignar. Finally vuelve a liberar bloqueo.
- **Estado/salida:** PGN descargable o aviso de inválido; fallo de restauración pone gameMode over.
- **Evidencia:** [XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:7364](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:7364>); clase/objeto `LMSCourse`; método/actividad `RecordingStop`.
- **Validación candidata:** PGN vacío, error genPGN, restore fallido y Stop repetido.

### RN-AUL-014 · Ejercicio sincronizado tiene espera máxima de preparación y deadline común.

**Estado:** Implementada en fuente. **Flujo:** F05. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Docente con assignmentId; tiempo no negativo convertido de minutos a segundos.
- **Comportamiento exacto:** Espera docente y todos los alumnos esperados para all-ready; sin alumnos no dispara esa rama. Grace timer inicia a los 15s con alumnos o 5s sin ellos, sin volver a exigir teacherReady en Start. Publica startAt=Date.now+2000 y endAt=startAt+duración.
- **Estado/salida:** started impide segunda salida; todos reciben misma frontera temporal.
- **Evidencia:** [XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:1804](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:1804>); clase/objeto `LMSCourse`; método/actividad `BeginClassroomExerciseSynchronization / TryStartClassroomExerciseSynchronization / StartClassroomExerciseSynchronization`.
- **Validación candidata:** Alumno ausente, docente lento, llegada tardía y duración cero; no confundir reloj docente con reloj servidor.

### RN-AUL-015 · Marcador local deduplica por asignación y alumno, con desempate definido.

**Estado:** Implementada en fuente. **Flujo:** F05. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Scorebook y assignmentId existentes; courseStudent no vacío.
- **Comportamiento exacto:** Ignora segunda finalización del mismo alumno/asignación. Suma max(0,Number(score)||0), sin cap por totalScore en esta función, incrementa ejercicios y guarda timestamp. Ordena score descendente, ejercicios descendente, timestamp ascendente y nombre; asigna puestos consecutivos.
- **Estado/salida:** Marcador persistido localmente; no modifica asistencia mediante este método.
- **Evidencia:** [XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:6829](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:6829>); clase/objeto `LMSCourse`; método/actividad `RegisterClassroomExerciseResult / GetClassroomExerciseResults`.
- **Validación candidata:** Resultado duplicado, score superior al máximo y empates; persistencia por sesión/curso/docente.

### RN-TOR-008 · Suizo prioriza evitar repetición y luego balance de colores.

**Estado:** Implementada en fuente. **Flujo:** F03. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Primer jugador no emparejado por RowNum; candidatos pendientes.
- **Comportamiento exacto:** Ordena candidatos: nunca enfrentado primero, menor número de enfrentamientos, evitar score de color >=10000, menor score entre ambas orientaciones, distancia de RowNum y RowNum. Score penaliza con 10000 repetir color con racha>=3, más desequilibrio de colores×10 y racha repetida.
- **Estado/salida:** Pareja seleccionada; si no hay pareja lanza NO_SE_ENCONTRO_RIVAL_SUIZO.
- **Evidencia:** [XMLModelProvider/Version/SPs/SP_EmparejarTorneoSuizo.sql:461](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_EmparejarTorneoSuizo.sql:461>); clase/objeto `Procedimiento SQL (sin clase)`; método/actividad `EmparejarTorneoSuizo`.
- **Validación candidata:** Historial con repetidos inevitables, rachas de tres y candidatos empatados; no afirmar cumplimiento de reglamento externo.

### RN-TOR-009 · Arena puede rechazar pareja por cuarta repetición de color.

**Estado:** Implementada en fuente. **Flujo:** F03. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** Pareja candidata, historial de colores y total disponible.
- **Comportamiento exacto:** Elige orientación con menos penalizaciones hard (repetir último color tras racha>=3), luego mayor score de alternancia/balance, luego menos blancas previas de B. Si orientación elegida aún tiene hard>0 y hay más de dos disponibles, rollback.
- **Estado/salida:** PartidaId=0 para rechazo; con sólo dos permite continuar pese a esa penalización.
- **Evidencia:** [XMLModelProvider/Version/SPs/SP_CrearPartidaTorneoArena.sql:255](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_CrearPartidaTorneoArena.sql:255>); clase/objeto `Procedimiento SQL (sin clase)`; método/actividad `CrearPartidaTorneoArena`.
- **Validación candidata:** Dos frente a tres disponibles, ambas orientaciones penalizadas y empate de scores.

### RN-TRA-007 · Persistencia Rush individual mezcla unidades potencialmente incompatibles.

**Estado:** Posible defecto observado en cálculo cliente. **Flujo:** F08. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** usuarioId y stats presentes.
- **Comportamiento exacto:** Calcula tiempoMinutos=ceil((timeLimit||rushTimeElapsed)/60), mínimo cero; temporizador multiplica el mismo timeLimit por 60000. Envía erroresMaximo=stats.errors, no maxErrors configurado.
- **Estado/salida:** BTLBatalla puede recibir duración/configuración distintas de las jugadas; discrepancia estática, impacto runtime pendiente.
- **Evidencia:** [XMLModelProvider/Templex/Packages/Chess/Views/Puzzles/Puzzles.Client.js:245](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/Puzzles/Puzzles.Client.js:245>); clase/objeto `Chess_Views_Puzzles`; método/actividad `persistRushIndividualRecord`.
- **Validación candidata:** Configurar timeLimit=5: temporizador usa 5 minutos pero payload tiempoMinutos=1; contrastar elapsed sin timeLimit y límite de errores.

### RN-USU-004 · Perfil carga rating por jugador y comunica fallo en vez de certificar dato.

**Estado:** Implementada en fuente. **Flujo:** F09. **Confianza:** alta sobre fuente estática.

- **Precondiciones:** userId y nodo profileEloStandard presentes.
- **Comportamiento exacto:** Marca carga, invoca ObtenerRatingsJugadorTipoPartida con Jugador=userId, normaliza filas y renderiza; excepción muestra No disponible.
- **Estado/salida:** Rating por modalidad separado de edición de datos personales.
- **Evidencia:** [XMLModelProvider/Templex/Packages/Chess/Views/Profile/Profile.Client.js:143](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/Profile/Profile.Client.js:143>); clase/objeto `Chess_Views_Profile`; método/actividad `loadProfileRatings`.
- **Validación candidata:** Workflow fallido, filas incompletas, jugador sin rating y cuatro modalidades; no inferir Elo general como fuente universal.

## SUPOSICIONES DETECTADAS: intención y discrepancias

1. **Toma atómica de desafío frente a partida única.** `docs/agent-context/05-matchmaking-rtc-rematch.md` describe la creación de una única partida al emparejar. RN-MAT-006/007 y RN-PAR-001 muestran transacción de consumo seguida de llamadas independientes de inserción. Motivo de la inferencia: hay una frontera de red entre ambas. Impacto: diseñar compensación/idempotencia; no declarar ese flujo atómico hoy.
2. **Consumo de saldo por llamada frente a asistencia.** RN-ACA-007 es comportamiento literal. No se afirma que el negocio quiera cobrar cada reingreso; tampoco se corrige en la documentación a «una vez por clase». Impacto: decisión explícita y prueba con recarga antes de portar.
3. **Chat corregido/desplegado.** RN-CHT-004 refleja código presente en un archivo modificado localmente. Las pruebas históricas de agent.md no son evidencia de publicación ni de latencia actual. Impacto: validar recursos publicados y dos identidades reales cuando se autorice.
4. **Autoridad de estado.** En partida el SQL controla secuencia/reloj y acepta varios datos del cliente; en aula el docente distribuye snapshot; en Rush resultados llegan del cliente al workflow. Son autoridades diferentes, no una garantía uniforme de servidor. RN-PAR-004/007, RN-AUL-011 y RN-TRA-004.
5. **Identidad autenticada.** Workflows de estudios comparan `Root!usuarioId`; matrícula cruza XTUsuarios, USUUsuario, ACAAlumno y ALUAlumno; ServiceBase puede usar token genérico. Evidencia RN-EST-001–004 y RN-ACA-004–006/RN-USU-003. Impacto: integrar estas reglas con los caminos de autenticación, formularios y workflows descompilados en [06_APIS_DETECTADAS.md](06_APIS_DETECTADAS.md), y diseñar autorización con identidad del servidor. La asociación efectiva entre identidad, parámetros y permisos de cada operación desplegada sigue sin validación dinámica; no se declara desconocido todo el runtime binario.
6. **Código legado de perfil.** `ActualizarPerfil.xml` llama SP `ActualizarPerfil`, mientras el SQL versionado `SP_USUUsuario_ActualizarPerfil.sql` declara `dbo.USUUsuario_ActualizarPerfil` sobre `USUUsuario`. La vista actual llama forms/upd (RN-USU-002). No se unifican estos nombres ni se supone que el SP legado gobierne la vista.
7. **Esquema y estados.** Códigos numéricos descritos proceden de ramas actuales; no se reconstruye todo el catálogo de estados ni su equivalencia entre bases. Scripts `_chessface` y desarrollo son variantes físicas, no prueba de homologación ni de esquema desplegado. Tipos, FKs, triggers, índices y SP ausentes permanecen pendientes.
8. **Límites de legalidad.** Ausencia de comprobación en un SP no prueba ausencia en toda la aplicación. Los hallazgos de RN-PAR-004 y RN-PAG-002 son límites del cuerpo inspeccionado, no una explotación demostrada. Impacto: validar invariantes en el backend nuevo sin copiar fallos inadvertidamente.

## Cobertura y límites

Se documentan **73 reglas**, con **73/73 IDs únicos y fuentes/anchors existentes**, distribuidas en **9 flujos** y **29 archivos fuente de regla**. Se verificó sólo la estructura de los artefactos generados y resolución de referencias locales. **0 pruebas funcionales ejecutadas**. Esta razón no equivale a cobertura de todas las reglas del producto.

| Flujo | Reglas |
| --- | ---: |
| F01 | 9 |
| F02 | 7 |
| F03 | 9 |
| F04 | 14 |
| F05 | 11 |
| F06 | 6 |
| F07 | 7 |
| F08 | 7 |
| F09 | 3 |

No se asigna score global «95%» ni completitud de reglas: este catálogo no determina el denominador total de reglas ni de APIs efectivas. La fase completa aporta inspección estática de caminos binarios concretos, recogida en [06_APIS_DETECTADAS.md](06_APIS_DETECTADAS.md); su configuración efectiva y ejecución desplegada permanecen sin validación dinámica. El inventario anterior de 7332 archivos/1202 carpetas es cobertura física histórica, no cobertura semántica de 03/08. En los scripts de SP revisados para estos dos documentos, StartSession, EndSession y ChatMessages/AddChatMessage tienen consumidores visibles, pero no se demuestran sus cuerpos SQL de producción. En 03/08 tampoco se validaron dinámicamente pasarela de pagos, conexión RTC/Jitsi, recuperación entre dispositivos ni publicación actual.
