# 03 · Mapa funcional basado en fuentes actuales

Fecha: 2026-10-31. Raíz analizada: `D:/EVOLVER/chess.desa.evolverapps.com`. Responsable de este entregable y `08_REGLAS_NEGOCIO.md`; no sustituye los otros entregables de fase 2. Trabajo estático autorizado por `monoproceso.md`, sin ejecución de app/tests/SQL ni acceso a datos personales o secretos.

## Base y contraste con fase 1

Se usaron los once inventarios `00`–`10` de `D:/EVOLVER/ChessAI` como mapa, especialmente aplicaciones, dependencias, módulos XML, métricas, cobertura e incertidumbres; no se reconstruyó el inventario físico completo. Se leyeron `XMLModelProvider/AGENTS.md`, `agent.md` y contexto de trabajo, mapa, partidas/RTC, aula, academia/perfil, análisis, pruebas y pendientes. Las afirmaciones históricas de correcciones se separan de las ramas actuales.

El HEAD observado coincide con fase 1: `c2d5bae8146a9f50c85939d706c209e7983e35fd`, rama `master`. Hay cambios locales, entre ellos `LMSCourse/script.js`, `common.js`, `Chess.xml`, documentos de aula y pruebas de captura/chat. Se analiza el árbol de trabajo, no sólo HEAD. La ubicación histórica `D:/chessportal` de agent.md no es la raíz actual. Estos hallazgos no prueban publicación de cambios.

La estructura observada mantiene un host ASP.NET/Evolver, PageTemplates, Templex y un laboratorio Python separado. `Global.asax` remite a `Evolver.Application.Global_asax`. La extracción funcional de 03/08 se concentra en JS, workflows y SQL; sus límites de inspección no describen la cobertura de toda la fase. La fase completa incluye descompilación de caminos de `AuthController`, `FormController`, `WorkflowController`, `LoginHandler`, `XMLLoader`, `Table`, `Column`, hub y upload; véase [06_APIS_DETECTADAS.md](06_APIS_DETECTADAS.md) para los caminos y contratos inspeccionados. La inspección estática de esos caminos no demuestra la configuración dinámica efectiva, los permisos efectivos por usuario ni el comportamiento desplegado. La regla de 95% del plan no se convierte en una cifra ficticia de cobertura funcional: el denominador semántico no se conoce. En 03/08 no se ejecutaron aplicación ni consultas de base.

## Superficies, actores y fronteras

| Superficie | Actor y entrada | Responsabilidad demostrada | Frontera pendiente |
| --- | --- | --- | --- |
| Frontoffice PageTemplates | Usuario de portal; WidgetPage.aspx?tmpl=chessbattle y pantallas Academia/Grupo/Torneo | Configuración e invitación de partidas, vistas académicas y pagos | Caminos de API/autenticación inspeccionados en 06; permisos efectivos dependen del contexto dinámico |
| Templex Chess | Usuario/lector; /t/Chess/Views.* | Estudios, capítulos, Training/Puzzles y perfil | Resolución de rutas/autorización del host |
| LMSCourse y tablero iframe | Docente/alumno con IDs LMS/XT y relación de matrícula | Inicio/fin, transmisión, chat, captura, cesión de piezas y ejercicios | SPs LMS no distribuidos completamente y permisos efectivos |
| Backoffice | Operador/docente según configuración del host | Formularios genéricos sobre metadatos; origen de aprobación/mantenimiento | No se deduce ACL completa por visibilidad de botones |
| Espectador | Estado local del Board | Sin control de color asignado o juego sin iniciar | No equivale a permiso de lectura validado en todos los endpoints |

Evidencia de contratos: [XMLModelProvider/Templates/PageTemplates/svc/ServiceBase.js:8](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/svc/ServiceBase.js:8>); `ServiceBase.getToken/postIns` selecciona token y llama `/api/forms/<entidad>/*`; los workflows reciben Values/Root y devuelven tablas/escalars. [XMLModelProvider/Templates/PageTemplates/Chess/Common/Api.js:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/Common/Api.js:1>) incorpora env y tratamiento de respuestas de autorización. [XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Board.js:6240](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Board.js:6240>) aplica roles de aula; [XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:189](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:189>) construye URL classroom. Los nombres de headers/tipos de token son contratos, nunca se incluyen valores.

## Las 21 agrupaciones ModuleName

La siguiente tabla se volvió a extraer de `Environments/Chess/Tables/*.xml`. **ModuleName es una etiqueta de agrupación**, no módulo desplegable ni garantía de responsabilidad. En particular `ALUAlumno` y `TRBTrabajador` están agrupados en USU; `CURCurso` y `CURCursoAbierto` en ACA. No se reclasifican por el prefijo del nombre de la entidad. Los campos XML no demuestran por sí solos procesos ejecutables.

| ModuleName | Entidades | IDs observados | Alcance respaldado / límite | Evidencia XML |
| --- | ---: | --- | --- | --- |
| ACA | 8 | ACAAcademia, ACAAlumno, ACACurso, ACACursoOfertado, ACACursoOfertadoView, ACAInscripcion, CURCurso, CURCursoAbierto | F07 matrícula/academia y F04 acceso al aula; evidencia SQL/JS. No inferir contabilidad completa. | [Environments/Chess/Tables/ACAAcademia.xml:8](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Tables/ACAAcademia.xml:8>) |
| ADM | 1 | ADMContacto | ADMContacto: metadato de contacto; flujo integral no profundizado. | [Environments/Chess/Tables/ADMContacto.xml:8](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Tables/ADMContacto.xml:8>) |
| ALE | 1 | ALEAlerta | ALEAlerta: presencia de entidad; no se demuestra motor de alertas. | [Environments/Chess/Tables/ALEAlerta.xml:8](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Tables/ALEAlerta.xml:8>) |
| ALU | 9 | ALUActividad, Alualumnoview, ALUCurso, ALUHoja, Aluhojaview, ALURespuesta, Alurespuestaview, ALUSesion, ALUValidacion | F04 asistencia y relación LMS del alumno; respuestas/validaciones no reconstruidas exhaustivamente. | [Environments/Chess/Tables/ALUActividad.xml:8](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Tables/ALUActividad.xml:8>) |
| BOT | 2 | BOTBot, BOTCategoria | Catálogo BOTBot/BOTCategoria y consumo de bots en ChessBattle; no se reconstruyen todos los algoritmos de dificultad. | [Environments/Chess/Tables/BOTBot.xml:8](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Tables/BOTBot.xml:8>) |
| BTL | 2 | BTLBatalla, BTLConfiguracion | F08 Rush/batallas de ejercicios y configuración, distinto de PARPartida. | [Environments/Chess/Tables/BTLBatalla.xml:8](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Tables/BTLBatalla.xml:8>) |
| CHT | 1 | CHTMensaje | CHTMensaje de portal; no confundir con chat LMS que llama safe_LMS_* y se relaciona con curso. | [Environments/Chess/Tables/CHTMensaje.xml:8](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Tables/CHTMensaje.xml:8>) |
| CTA | 1 | CTACobranza | F07 cobranza, confirmación y saldo; no se demuestra libro contable. | [Environments/Chess/Tables/CTACobranza.xml:8](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Tables/CTACobranza.xml:8>) |
| CUR | 10 | CURActividad, CURCategoria, CURHoja, CURIdioma, CURMensaje, CURModulo, CUROpcion, CURParticipante, CURSesion, CURTipoActividad | F04/F05 currículo, actividad, hoja, sesión, participante; agrupación de contenido LMS. | [Environments/Chess/Tables/CURActividad.xml:8](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Tables/CURActividad.xml:8>) |
| EJE | 2 | EJEEjercicio, EJETema | F08 ejercicios/temas y selección de ejercicios de aula; generación completa de contenido no demostrada. | [Environments/Chess/Tables/EJEEjercicio.xml:8](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Tables/EJEEjercicio.xml:8>) |
| EST | 3 | ESTCapitulo, ESTEstudio, ESTEstudioInvitado | F06 estudio, capítulos e invitación; acceso público/privado implementado en workflows. | [Environments/Chess/Tables/ESTCapitulo.xml:8](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Tables/ESTCapitulo.xml:8>) |
| EVO | 1 | EVOError | EVOError: metadato de error; no se inventa un subsistema operativo. | [Environments/Chess/Tables/EVOError.xml:8](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Tables/EVOError.xml:8>) |
| FEN | 1 | FENPosicion | FENPosicion: catálogo de posiciones; no representa todo el motor de legalidad. | [Environments/Chess/Tables/FENPosicion.xml:8](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Tables/FENPosicion.xml:8>) |
| FOR | 1 | FORMensaje | FORMensaje: entidad observada; foro integral y moderación no profundizados. | [Environments/Chess/Tables/FORMensaje.xml:8](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Tables/FORMensaje.xml:8>) |
| GEN | 3 | GENAnuncio, GENPieza, GENTransmision | GENAnuncio/GENPieza/GENTransmision: entidades heterogéneas; no inferir una responsabilidad única. | [Environments/Chess/Tables/GENAnuncio.xml:8](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Tables/GENAnuncio.xml:8>) |
| JUG | 1 | JUGTipoPartida | F01/F02 rating por tipo de partida (JUGTipoPartida). | [Environments/Chess/Tables/JUGTipoPartida.xml:8](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Tables/JUGTipoPartida.xml:8>) |
| LEC | 2 | LECCategoria, LECLeccion | LECCategoria/LECLeccion y vistas Lessons/LessonDetail; progresión completa no profundizada. | [Environments/Chess/Tables/LECCategoria.xml:8](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Tables/LECCategoria.xml:8>) |
| PAR | 8 | PARDesafio, PARJugador, PARModalidad, PARMovimiento, PARPartida, PARRitmo, PARTipo, PARVariante | F01/F02 partidas, jugadores, movimientos, desafíos y configuración. | [Environments/Chess/Tables/PARDesafio.xml:8](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Tables/PARDesafio.xml:8>) |
| TAB | 5 | TABBorde, TABColeccion, TABPieza, TABTablero, TABVariante | Catálogos de tablero, borde, piezas, colecciones y variantes visuales; no equivalen a variantes de reglas PAR. | [Environments/Chess/Tables/TABBorde.xml:8](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Tables/TABBorde.xml:8>) |
| TOR | 2 | TORJugador, TORTorneo | F03 torneo y participación; Arena/Suizo en SQL versionado. | [Environments/Chess/Tables/TORJugador.xml:8](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Tables/TORJugador.xml:8>) |
| USU | 6 | ALUAlumno, TRBTrabajador, USUAmigo, USUEjercicio, USULeccion, USUUsuario | F09 perfil/identidad y vínculos auxiliares; agrupa también ALUAlumno/TRBTrabajador. No sustituye ACL del host. | [Environments/Chess/Tables/ALUAlumno.xml:8](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Tables/ALUAlumno.xml:8>) |

## Flujos reconstruidos

### F01 · Partida, movimiento, reloj, cierre y revancha

**Origen:** Jugador en ChessBattle; invitación aceptada, configuración local o restauración por ID.

**Destino:** PARPartida/PARJugador/PARMovimiento/JUGTipoPartida y tablero de ambos clientes.

**Servicios:** ServiceBase; PARPartidaService; PARJugadorService; RTCService; workflows RegistrarMovimientoPartida, FinalizarPartidaConElo; SQL versionado.

El cliente configura jugadores/variante/ritmo y revalida disponibilidad humana. La partida y cada jugador se insertan por llamadas separadas; después prepara preferencias y arranca el tablero. El registro de cada movimiento usa ExpectedPly y MoverColor opcionales, devuelve ID/secuencia y snapshot de reloj del servidor. Un reenvío exacto del último movimiento es idempotente; una secuencia vieja solicita reconciliación en vez de añadir otra fila. El SQL visible no es un motor de legalidad ajedrecística.

El cierre comprueba pertenencia de jugadores y colores, puede validar reloj, y evita reaplicar un cierre completo. Para estándar recibe valores Glicko calculados por el cliente; ChessBattle usa `glicko2.Glicko2` alrededor de la línea 12658. No debe documentarse como cálculo íntegramente autoritativo del servidor. La revancha clona modalidad/ritmo/variante, invierte colores y excluye la partida anterior en disponibilidad; abre otra invitación y crea un nuevo ID. Bots, aula y torneo tienen ramas distintas.

**Archivos y ubicación:** [XMLModelProvider/Templates/PageTemplates/Chess/ChessBattle/ChessBattle.js:11907](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/ChessBattle/ChessBattle.js:11907>); [XMLModelProvider/Version/SPs/SP_RegistrarMovimientoPartida.sql:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_RegistrarMovimientoPartida.sql:1>); [XMLModelProvider/Version/SPs/SP_FinalizarPartidaConElo.sql:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_FinalizarPartidaConElo.sql:1>).

**Reglas:** RN-PAR-001, RN-PAR-002, RN-PAR-003, RN-PAR-004, RN-PAR-005, RN-PAR-006, RN-PAR-007, RN-PAR-008, RN-PAR-009; fichas con clase/método y salidas en [08_REGLAS_NEGOCIO.md](08_REGLAS_NEGOCIO.md).

**Límite/confianza:** alta para ramas citadas; media para composición estática. La transacción SQL protege una operación, no toda la secuencia de peticiones. Los SP versionados no prueban versión instalada, identidad autenticada del emisor ni esquema físico. Restauración, eventos RTC y tablero legal requieren validar dos sesiones.

**Pruebas/probes disponibles o candidatos:** Playbook 10-test-playbook.md: humano, bot, torneo, F5, segundo dispositivo, revancha y variantes. No se encontró en la selección una suite integral ejecutada de este flujo; board-selection-priority.js prueba un aspecto de interacción.

```mermaid
flowchart LR
  Jugador --> Configuracion
  Configuracion --> APIForms
  APIForms --> PartidaYJugadores
  PartidaYJugadores --> Board
  Board --> RegistrarMovimientoSQL
  RegistrarMovimientoSQL --> SnapshotReloj
  SnapshotReloj --> CierreConElo
  CierreConElo --> Resultado
  Resultado --> InvitacionRevancha
```

### F02 · Desafíos manuales y matchmaking automático

**Origen:** Panel Jugar con otro jugador / Mis desafíos / Desafíos disponibles.

**Destino:** PARDesafio y PARJugador provisional; después F01.

**Servicios:** PARDesafioService; CrearDesafio; TomarDesafio/TomarDesafioAutomatico; cancelaciones y RTC.

CrearDesafio calcula rating contextual, valida rango y disponibilidad, impide duplicado exacto y crea un jugador provisional sin partida. Manual usa TomarDesafio; automático agrega DesafioPropioId y exige configuración idéntica y rango recíproco. El SP bloquea/consume todos los desafíos de ambos usuarios y devuelve configuración; el cliente crea después la partida con flags de sincronización de tableros listos.

No hay evidencia de que consumir y crear sean una sola transacción. Si falla crearPartida, los desafíos ya se consumieron. El estado documentado por agent-context es intención útil, pero esta frontera real debe preservarse como hallazgo de migración.

**Archivos y ubicación:** [XMLModelProvider/Templates/PageTemplates/svc/services/PARDesafioService.js:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/svc/services/PARDesafioService.js:1>); [XMLModelProvider/Version/SPs/SP_CrearDesafio.sql:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_CrearDesafio.sql:1>); [XMLModelProvider/Version/SPs/SP_TomarDesafio.sql:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_TomarDesafio.sql:1>); [XMLModelProvider/Templates/PageTemplates/Chess/ChessBattle/ChessBattle.js:7725](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/ChessBattle/ChessBattle.js:7725>).

**Reglas:** RN-MAT-001, RN-MAT-002, RN-MAT-003, RN-MAT-004, RN-MAT-005, RN-MAT-006, RN-MAT-007; fichas con clase/método y salidas en [08_REGLAS_NEGOCIO.md](08_REGLAS_NEGOCIO.md).

**Límite/confianza:** alta para ramas citadas; media para composición estática. Los límites de torneo de creación/toma incluyen inicio <= ahora+30 minutos sin límite inferior; no generalizar a una regla universal de disponibilidad porque otros caminos tienen su SP.

**Pruebas/probes disponibles o candidatos:** Playbook de desafíos/RTC: dos desafíos compatibles simultáneos, aceptación doble, F5, cancelación y caída entre toma/creación. Son candidatos, no resultados obtenidos.

```mermaid
flowchart LR
  Panel --> CrearDesafioSQL
  CrearDesafioSQL --> PARDesafio
  PARDesafio --> TomarDesafioSQL
  TomarDesafioSQL --> ConsumoConfirmado
  ConsumoConfirmado --> ClienteCrearPartida
  ClienteCrearPartida --> TablerosListosRTC
```

### F03 · Inscripción, emparejamiento y puntuación de torneo

**Origen:** Usuario en vistas de torneo; petición de inscripción/pareja y cierre de partida de torneo.

**Destino:** TORJugador/TORTorneo, partidas y clasificación.

**Servicios:** UnirseTorneoJugador; CrearPartidaTorneoArena; EmparejarTorneoSuizo; PostProcesarPartidaTorneo; ActualizarPuestosPorTorneo.

Alta existente activa retorna YA_ACTIVO. Aforo considera también filas inactivas; otra participación activa en torneo no finalizado del mismo día bloquea, aunque horarios no se solapen. Arena y Suizo tienen procedimientos distintos: tipo -1036/-1037, mínimos y selección de parejas; Handicap (TipoPartida=6) transmite FEN del torneo. Suizo no abre ronda mientras la actual tenga partidas pendientes/en progreso; al impar seleccionado para descanso le suma 2 puntos.

Postproceso usa vínculo TORJugador.PARPartida como marca consumible; si no queda vínculo retorna YA_PROCESADO. Compara hora de fin de partida con límite del torneo, no simplemente hora de llegada del cliente. Puntúa victoria/empate/derrota 2/1/0; Arena suma bono de racha parametrizado, limpia vínculo y recalcula puestos; Suizo verifica pendientes para avanzar.

**Archivos y ubicación:** [XMLModelProvider/Templates/PageTemplates/Chess/ChessInfoTournament/ChessInfoTournament.js:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/ChessInfoTournament/ChessInfoTournament.js:1>); [XMLModelProvider/Version/SPs/SP_UnirseTorneoJugador.sql:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_UnirseTorneoJugador.sql:1>); [XMLModelProvider/Version/SPs/SP_EmparejarTorneoSuizo.sql:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_EmparejarTorneoSuizo.sql:1>); [XMLModelProvider/Version/SPs/SP_PostProcesarPartidaTorneo.sql:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_PostProcesarPartidaTorneo.sql:1>).

**Reglas:** RN-TOR-001, RN-TOR-002, RN-TOR-003, RN-TOR-004, RN-TOR-005, RN-TOR-006, RN-TOR-007, RN-TOR-008, RN-TOR-009; fichas con clase/método y salidas en [08_REGLAS_NEGOCIO.md](08_REGLAS_NEGOCIO.md).

**Límite/confianza:** alta para ramas citadas; media para composición estática. El algoritmo de emparejamiento tiene más criterios de colores/historial que los invariantes catalogados; no se certifica conformidad FIDE, todos los desempates ni índices/concurrencia del despliegue. ActualizarPuestosPorTorneo llamado no equivale a cuerpo SQL validado.

**Pruebas/probes disponibles o candidatos:** Playbook manual: Arena/Suizo, mínimo, aforo, días distintos, rondas pendientes, impar, FEN blanco/negro, cierre fuera de horario, postproceso duplicado.

```mermaid
flowchart LR
  Usuario --> UnirseTorneoSQL
  UnirseTorneoSQL --> TORJugador
  TORJugador --> ArenaOSuizo
  ArenaOSuizo --> PARPartida
  PARPartida --> Cierre
  Cierre --> PostProceso
  PostProceso --> Clasificacion
```

### F04 · Acceso académico, inicio/fin de aula, chat y captura

**Origen:** Docente o alumno abre LMSCourse con CURCursoAbierto.

**Destino:** CURParticipante/ALUCurso/ALUSesion por SQL; SessionId local; chat LMS; archivo ses_<id>.webm.

**Servicios:** ExecuteSP de WidgetPage.aspx; safe_LMS_EnterCourse, JoinSession, StartSession, EndSession, AddChatMessage, ChatMessages; ClassroomChatSync/RTC; Recorder; FUHandler; Jitsi.

Entrada docente depende de la relación de docente con la oferta; alumno necesita identidades enlazadas, matrícula aprobada y saldo salvo Monto=0 explícito. JoinSession requiere CURSesion iniciada (53) y ALUCurso del mismo curso. Registra asistencia si falta, pero en pagado descuenta saldo en cada llamada admitida, incluso si la asistencia ya existe.

El docente inicia con safe_LMS_StartSession y obtiene sesid antes de permisos de pantalla/micrófono. Captura rechazada deja la clase activa. Finalizar llama EndSession, detiene captura, limpia estado PGN/transmisión/ejercicios/tablero y SessionId antes de esperar el último upload. El callback de captura mantiene el ID de sesión original. Captura audiovisual WebM y grabación de movimientos PGN son estados distintos: `Recorder.Recording` frente a `_recordingStarted`.

Chat escribe vía AddChatMessage y luego emite invalidación RTC; lectura incremental ordena IDs, deduplica y mantiene cursor. Polling cada 5 segundos permanece con o sin RTC; ausencia de ChatSync tiene respaldo explícito en código local. Los comandos tipados usan el prefijo literal `[#_#]`. La burbuja optimista es sólo presentación, no acuse durable. Recorder encadena fragmentos de 5s, conserva copia local y evita reintentar append ambiguo.

**Archivos y ubicación:** [XMLModelProvider/Version/SPs/safe_LMS_EnterCourse.sql:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/safe_LMS_EnterCourse.sql:1>); [XMLModelProvider/Version/SPs/safe_LMS_JoinSession.sql:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/safe_LMS_JoinSession.sql:1>); [XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:9118](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:9118>); [XMLModelProvider/Templates/PageTemplates/LMSCourse/common.js:910](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/common.js:910>); [XMLModelProvider/Templates/PageTemplates/LMSCourse/ChatSync.js:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/ChatSync.js:1>).

**Reglas:** RN-ACA-004, RN-ACA-005, RN-ACA-006, RN-ACA-007, RN-AUL-001, RN-AUL-002, RN-AUL-003, RN-AUL-004, RN-AUL-005, RN-CHT-001, RN-CHT-002, RN-CHT-003, RN-CHT-004, RN-CHT-005; fichas con clase/método y salidas en [08_REGLAS_NEGOCIO.md](08_REGLAS_NEGOCIO.md).

**Límite/confianza:** alta para ramas citadas; media para composición estática. En el alcance de 03/08 no se ha obtenido cuerpo SQL de StartSession/EndSession/AddChatMessage/ChatMessages en los SP versionados seleccionados. La fase completa sí inspecciona por descompilación caminos de hub y upload, documentados en [06_APIS_DETECTADAS.md](06_APIS_DETECTADAS.md); no se consideran íntegramente desconocidos por estar en ensamblados. La configuración efectiva, los permisos aplicados a una sesión concreta y la integridad de una captura desplegada no se validaron dinámicamente. No confundir chat LMS con CHTMensaje del portal.

**Pruebas/probes disponibles o candidatos:** classroom-recorder.js, capture-recovery.cjs, chat-sync.js, chat-outbox.js y chat-bootstrap.cjs. Probes HTTP/PowerShell también existen pero requieren infraestructura y algunos escriben: no ejecutados.

```mermaid
flowchart LR
  DocenteAlumno --> EnterCourse
  EnterCourse --> Acceso
  Acceso --> StartOJoinSession
  StartOJoinSession --> ChatPersistido
  ChatPersistido --> AvisoRTC
  AvisoRTC --> RelecturaSQL
  StartOJoinSession --> CapturaWebM
  CapturaWebM --> ColaUploads
  CapturaWebM --> CopiaLocal
  StartOJoinSession --> EndSession
  EndSession --> LimpiezaYEsperarUltimoFragmento
```

### F05 · Bootstrap del tablero de alumno y sincronización docente

**Origen:** Actividad LMS seleccionada o restauración tras volver de ejercicio.

**Destino:** Iframe ChessBattle mode=classroom; Board; snapshots y control de colores.

**Servicios:** LMSCourse, Board, RTCService, ServiceBase, localStorage de sesión/actividad.

La primera actividad se abre sólo después de acceso y visibilidad, sin sobrescribir selección. La URL lleva IDs de contexto LMS y modo classroom. La capa de carga permanece hasta recibir readiness del documento actual y aplicar defaults; timeout/retry no debe aceptar callbacks del iframe anterior. El alumno solicita snapshot del docente, con backoff hasta confirmación; el docente restaura estado de sesión y actividad.

El controlador de cada color define movimiento: antes de playStarted todos esperan; luego uno, ambos o ningún color activan jugador, modo ambos o espectador. El docente es emisor de snapshot autoritativo del aula. El cierre limpia control, premove/estado transitorio y pone waiting. La bandera específica del iframe hace usar token genérico; esto separa caducidad frontoffice del contexto aula, pero no demuestra autorización backend.

**Archivos y ubicación:** [XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:315](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:315>); [XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:3950](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:3950>); [XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:4494](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:4494>); [XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Board.js:6240](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Board.js:6240>); [XMLModelProvider/Templates/PageTemplates/svc/ServiceBase.js:8](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/svc/ServiceBase.js:8>).

**Reglas:** RN-AUL-006, RN-AUL-007, RN-AUL-008, RN-AUL-009, RN-AUL-010, RN-AUL-011, RN-USU-003, RN-AUL-012, RN-AUL-013, RN-AUL-014, RN-AUL-015; fichas con clase/método y salidas en [08_REGLAS_NEGOCIO.md](08_REGLAS_NEGOCIO.md).

**Límite/confianza:** alta para ramas citadas; media para composición estática. Rutas de URL e IDs suministrados por cliente no son frontera de seguridad suficiente. El estado docente persistido en navegador no es una base central ni prueba de recuperación sin docente. No transportar reglas de aula automáticamente a partida normal.

**Pruebas/probes disponibles o candidatos:** classroom-board-readiness.cjs/http.cjs, snapshot-playable.js, control-stamp.js, control-revision.js, resync-retry.js, move-ack.js, move-dedup.js, move-recovery.js, navigation-ack.js y en-passant-history.js.

```mermaid
flowchart LR
  Acceso --> ActividadVisible
  ActividadVisible --> IframeClassroom
  IframeClassroom --> ReadinessDocumentoActual
  ReadinessDocumentoActual --> DefaultsYRoles
  DefaultsYRoles --> SolicitudSnapshotAlumno
  Docente --> Snapshot
  Snapshot --> SolicitudSnapshotAlumno
  SolicitudSnapshotAlumno --> ConfirmacionAplicacion
```

### F06 · Estudios, invitados, capítulos y PGN

**Origen:** Usuario en StudiesDashboard/StudyDetail; dueño, invitado privado o lector público.

**Destino:** ESTEstudio/ESTEstudioInvitado/ESTCapitulo y árbol local PGN/FEN.

**Servicios:** ESTEstudioService; ESTCapituloService; workflows ESTEstudio_* y ESTCapitulo_*; BoardComponent.

Detalle consulta dueño/público activo y tiene fallback de invitado privado activo. Lector público no es editor; invitado activo de estudio privado sí puede editar capítulos junto al propietario. El workflow de edición obtiene el estudio desde el capítulo, no confía sólo en estudioId remitido. Debe conservarse el nombre real Visivilidad y los códigos -1053/-1054.

Importar PGN divide partidas por cabecera Event, obtiene FEN inicial si existe y guarda capítulos con orden/orientación. Navegación conserva árbol y variaciones en memoria; guardar reconstruye snapshot y serializa PGN, FEN y orientación. La cola de promesas y contador de versión impiden respuestas locales fuera de orden; no hay control optimista de concurrencia entre dos editores en el XML inspeccionado.

**Archivos y ubicación:** [XMLModelProvider/Templex/Packages/Chess/Views/StudyDetail/StudyDetail.Client.js:119](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/StudyDetail/StudyDetail.Client.js:119>); [XMLModelProvider/Templex/Packages/Chess/Views/StudyDetail/StudyDetail.Client.js:834](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/StudyDetail/StudyDetail.Client.js:834>); [XMLModelProvider/Templex/Packages/Chess/Views/StudyDetail/StudyDetail.Client.js:1105](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/StudyDetail/StudyDetail.Client.js:1105>); [Environments/Chess/Workflows/Reusable/ESTCapitulo_Guardar.xml:1](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Workflows/Reusable/ESTCapitulo_Guardar.xml:1>); [Environments/Chess/Workflows/Reusable/ESTCapitulo_ActualizarContenido.xml:1](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Workflows/Reusable/ESTCapitulo_ActualizarContenido.xml:1>).

**Reglas:** RN-EST-001, RN-EST-002, RN-EST-003, RN-EST-004, RN-EST-005, RN-EST-006; fichas con clase/método y salidas en [08_REGLAS_NEGOCIO.md](08_REGLAS_NEGOCIO.md).

**Límite/confianza:** alta para ramas citadas; media para composición estática. La API recibe usuarioId; falta probar asociación a identidad autenticada. ESTCapituloService.inactivar llama ESTCapitulo_Inactivar: su presencia/resolución debe verificarse antes de considerar baja completa. No asumir semántica PGN universal ni validador backend por un importador cliente.

**Pruebas/probes disponibles o candidatos:** Playbook incluye visualización/navegación de capturas y variantes; proponer matriz dueño/invitado/público/revocado, PGN multijuego, ramas, FEN y guardado concurrente. No suite integral de estudios ejecutada.

```mermaid
flowchart LR
  Dashboard --> DetalleAccesible
  DetalleAccesible --> PublicoLectura
  DetalleAccesible --> PropietarioInvitado
  PropietarioInvitado --> ImportarPGN
  ImportarPGN --> Capitulo
  Capitulo --> ArbolLocal
  ArbolLocal --> ColaGuardado
  ColaGuardado --> ValidarRelacionWorkflow
  ValidarRelacionWorkflow --> ESTCapitulo
```

### F07 · Academia, matrícula, cobranza y sesiones

**Origen:** Usuario en Academia/Grupo; mantenimiento/validación de oferta; retorno de pago.

**Destino:** ACAAlumno/ACAInscripcion/CTACobranza, estructura CUR y saldo para F04.

**Servicios:** ACAAlumnoService; ConsultarInscripcionGrupo/InscribirGrupo; ValidarInscripcion; trigger de curso; Mercado Pago; actualizarPago; ConfirmarPagoYAsignarSesiones.

El cliente consulta estado de inscripción; SQL devuelve códigos separados para propietario, docente, pendiente y aprobada. InscribirGrupo excluye docente/propietario y crea inscripción pendiente distinguiendo pago único/suscripción; no contiene guardia de duplicidad dentro de la inserción. Crear ACACurso dispara estructura Tablero por safe_LMS_AddModule sólo si no hay módulo y sin resultset auxiliar.

Pago único consulta Mercado Pago por ID y valida status approved, PEN y external_reference cob_<id>; sólo entonces llama acreditación. El SP serializa por IdPago, verifica referencia y monto a dos decimales, registra pago y suma sesiones en la misma transacción. Ruta de suscripción usa inscripción como referencia, cantidad de oferta y tipo -1049; el SP activa EstadoSuscripcion=-1052. Esto no prueba todos los eventos/webhooks de suscripción ni su firma. Saldo obtenido habilita acceso pagado de F04.

**Archivos y ubicación:** [XMLModelProvider/Templates/PageTemplates/Chess/ChessGrupo/ChessGrupo.js:275](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/ChessGrupo/ChessGrupo.js:275>); [Environments/Chess/Workflows/Reusable/InscribirGrupo.xml:1](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Workflows/Reusable/InscribirGrupo.xml:1>); [XMLModelProvider/Version/SPs/SP_ValidarInscripcion.sql:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_ValidarInscripcion.sql:1>); [Environments/Chess/Workflows/Reusable/actualizarPago.xml:1](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Workflows/Reusable/actualizarPago.xml:1>); [XMLModelProvider/Version/SPs/SP_ConfirmarPagoYAsignarSesiones.sql:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_ConfirmarPagoYAsignarSesiones.sql:1>).

**Reglas:** RN-ACA-001, RN-ACA-002, RN-ACA-003, RN-PAG-001, RN-PAG-002, RN-PAG-003, RN-PAG-004; fichas con clase/método y salidas en [08_REGLAS_NEGOCIO.md](08_REGLAS_NEGOCIO.md).

**Límite/confianza:** alta para ramas citadas; media para composición estática. Aprobación de matrícula backoffice y acreditación de pago son estados diferentes. No inventar una aprobación automática de matrícula a partir del pago. El esquema de base y restricciones únicas no se consultaron. Configuración sensible de pasarela queda excluida.

**Pruebas/probes disponibles o candidatos:** Candidatos: inscripción repetida, docente/propietario, pago repetido/concurrente, moneda/referencia/monto inválidos, saldo cero y reingreso. No se realizaron cobros, llamadas externas ni SQL.

```mermaid
flowchart LR
  Grupo --> ConsultaInscripcion
  ConsultaInscripcion --> InscripcionPendiente
  InscripcionPendiente --> AprobacionAcademica
  Cobranza --> ConsultaMercadoPago
  ConsultaMercadoPago --> ConfirmacionSQL
  ConfirmacionSQL --> SaldoSesiones
  AprobacionAcademica --> AccesoLMS
  SaldoSesiones --> AccesoLMS
```

### F08 · Entrenamiento, puzzles, Rush y Battle Rush

**Origen:** Training/TrainingTopics configura sesión; Puzzles ejecuta ejercicio.

**Destino:** USUEjercicio y BTLBatalla mediante workflows; resultados/preferencias locales.

**Servicios:** ChessUtils; InitUsuarioPuzzle, ObtenerEjercicioActual/Detalle, ObtenerEjerciciosPuzzleSesion/Batalla; RegistrarEjercicioUsuario; RegistrarRushIndividual; FinalizarBatalla; RTC de batalla.

Configuración y colas seleccionan tipo, dificultad/tema, límite temporal o supervivencia. El reloj usa startedAt y offset servidor, con respaldo local; el deadline no se basa sólo en contar intervalos. Acierto suma completado, cada cinco sube nivel; error acumula. Battle termina por objetivo/límite de errores; survival por límite o 3; también por tiempo o cola agotada.

Se espera el registro del último ejercicio antes de cierre, pero fallos atrapados no equivalen a persistencia confirmada. Rush individual inserta una BTLBatalla con el mismo retador/rival/ganador y resultados recibidos. Battle intercambia snapshot final y ejecuta FinalizarBatalla; la implementación SQL de todos esos workflows no está completa en este alcance. Al repetir se conservan preferencias y tema, no IDs/cola/startedAt de la ejecución anterior. Aula con ejercicio constituye un contexto diferente.

**Archivos y ubicación:** [XMLModelProvider/Templex/Packages/Chess/Views/Training/Training.Client.js:763](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/Training/Training.Client.js:763>); [XMLModelProvider/Templex/Packages/Chess/Views/Puzzles/Puzzles.Client.js:3132](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/Puzzles/Puzzles.Client.js:3132>); [XMLModelProvider/Templex/Packages/Chess/Views/Puzzles/Puzzles.Client.js:3558](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/Puzzles/Puzzles.Client.js:3558>); [Environments/Chess/Workflows/Reusable/RegistrarRushIndividual.xml:1](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Workflows/Reusable/RegistrarRushIndividual.xml:1>); [XMLModelProvider/Templex/Packages/Chess/Views/Puzzles/Puzzles.Client.js:4062](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/Puzzles/Puzzles.Client.js:4062>).

**Reglas:** RN-TRA-001, RN-TRA-002, RN-TRA-003, RN-TRA-004, RN-TRA-005, RN-TRA-006, RN-TRA-007; fichas con clase/método y salidas en [08_REGLAS_NEGOCIO.md](08_REGLAS_NEGOCIO.md).

**Límite/confianza:** alta para ramas citadas; media para composición estática. No se demuestran antitrampa ni cálculo totalmente servidor de puntuación. El paso de timeLimit a distintas unidades debe contrastarse: temporizador usa minutos, persistRushIndividualRecord divide por 60 en su cálculo de tiempoMinutos (líneas 249–251); candidato a discrepancia de unidades, no corregido.

**Pruebas/probes disponibles o candidatos:** training-rush-replay.js; pruebas de ejercicio aula en snapshot/control. Candidatos de límite de errores, plazo, cola agotada, reconexión y cierre fallido. No runtime.

```mermaid
flowchart LR
  TrainingOTema --> Configuracion
  Configuracion --> ColaEjercicios
  ColaEjercicios --> Puzzles
  Puzzles --> MetricasYDeadline
  MetricasYDeadline --> Cierre
  Cierre --> BTLBatalla
  Cierre --> Resultados
  Resultados --> PreferenciasNuevaSesion
```

### F09 · Perfil, identidad y ratings visibles

**Origen:** Usuario edita Profile o consulta ratings.

**Destino:** USUUsuario por API forms y JUGTipoPartida consultado por workflow.

**Servicios:** Chess_Views_Profile; ChessUtils; forms/USUUsuario/upd; ObtenerRatingsJugadorTipoPartida; catálogos visuales.

Vista actual valida formato de correo y consulta duplicados de alias/email antes de guardar. saveProfileFields usa Row.InternalId y Values por forms/upd. Consulta ratings por tipo y mantiene preferencias visuales separadas. No es correcto atribuir automáticamente el flujo a SP_USUUsuario_ActualizarPerfil: ese archivo y ActualizarPerfil.xml tienen nombres de procedimiento distintos y la vista usa otra ruta.

Usuario de portal USUUsuario, usuario Evolver/XT y alumno académico/LMS tienen identificadores diferentes; las relaciones explícitas SQL son parte del contrato. No convertirlos en un único userId durante migración sin un mapa de identidad.

**Archivos y ubicación:** [XMLModelProvider/Templex/Packages/Chess/Views/Profile/Profile.Client.js:143](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/Profile/Profile.Client.js:143>); [XMLModelProvider/Templex/Packages/Chess/Views/Profile/Profile.Client.js:1186](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/Profile/Profile.Client.js:1186>); [XMLModelProvider/Templex/Packages/Chess/Views/Profile/Profile.Client.js:1294](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/Profile/Profile.Client.js:1294>); [XMLModelProvider/Version/SPs/SP_USUUsuario_ActualizarPerfil.sql:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_USUUsuario_ActualizarPerfil.sql:1>); [Environments/Chess/Workflows/Reusable/ActualizarPerfil.xml:1](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Workflows/Reusable/ActualizarPerfil.xml:1>).

**Reglas:** RN-USU-001, RN-USU-002, RN-USU-004; fichas con clase/método y salidas en [08_REGLAS_NEGOCIO.md](08_REGLAS_NEGOCIO.md).

**Límite/confianza:** alta para ramas citadas; media para composición estática. Validación cliente de unicidad no elimina carreras ni demuestra índice único. Autorización de Row.InternalId y sincronización de credenciales no se resuelven leyendo sólo la vista.

**Pruebas/probes disponibles o candidatos:** Playbook de perfil/alias y cuatro modalidades; candidatos correo/alias duplicado, referencias XT frente a USU, actualización propia/ajena y fallback visual.

```mermaid
flowchart LR
  Perfil --> ValidacionCliente
  ValidacionCliente --> ConsultarDuplicados
  ConsultarDuplicados --> FormsUpd
  FormsUpd --> USUUsuario
  Perfil --> RatingsWorkflow
  RatingsWorkflow --> JUGTipoPartida
```

## Límites docente/alumno que deben permanecer explícitos

| Acción | Docente | Alumno | Evidencia y límite |
| --- | --- | --- | --- |
| Entrar al curso | Relación de docente; sin saldo alumno | Matrícula aprobada, identidades correctas, saldo salvo gratuito | RN-ACA-004/005; SQL versionado |
| Iniciar/finalizar/capturar clase | Handler exige IsTrainer y exclusión de operación pendiente | Handler bloquea | RN-AUL-001/002; autorización del SP real pendiente |
| Mover en tablero compartido | Por defecto controla ambos; puede ceder | Sólo color asignado durante playStarted | RN-AUL-009; control de Board cliente |
| Recuperar estado | Restaura/publica snapshot de sesión/actividad | Solicita y espera aplicación, con reintento | RN-AUL-010/011 |
| Enviar chat | Guardado por contexto curso/usuario | Mismo mecanismo en aula | RN-CHT-001/005; permisos efectivos del SP no inspeccionados |
| PGN de ejercicio y WebM | Estados separados y cierre coordinado | Consumo de ejercicio/snapshot; no inferir permiso de captura | LMSCourse._recordingStarted y Recorder.Recording |
| Editar estudio privado | No depende del rol LMS | No depende del rol LMS | Se decide por propietario/invitación de EST, RN-EST-001–004 |

## Inventario de pruebas y probes, sin ejecución

Los archivos `tests/*.js` y `*.cjs` no equivalen a pruebas integrales aprobadas. Varios extraen funciones por texto y usan `vm` con mocks; `classroom-chat-bootstrap.cjs` comprueba patrones de fuente. Los probes HTTP y PowerShell pueden requerir servidor, sesión o SQL y algunos insertan datos. Su presencia se cataloga; no se lanzaron ni se asumen inocuos por su nombre.

| Archivo | Alcance inferido del nombre/código seleccionado | Estado |
| --- | --- | --- |
| [board-selection-priority.js](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/tests/board-selection-priority.js:1>) | Prueba focalizada de lógica/bootstrap; no evidencia de despliegue | Presente; no ejecutado |
| [classroom-board-readiness-http.cjs](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/tests/classroom-board-readiness-http.cjs:1>) | Probe de infraestructura HTTP/SQL; revisar efectos antes de uso | Presente; no ejecutado |
| [classroom-board-readiness.cjs](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/tests/classroom-board-readiness.cjs:1>) | Prueba focalizada de lógica/bootstrap; no evidencia de despliegue | Presente; no ejecutado |
| [classroom-capture-locked-upload.cjs](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/tests/classroom-capture-locked-upload.cjs:1>) | Probe de infraestructura HTTP/SQL; revisar efectos antes de uso | Presente; no ejecutado |
| [classroom-capture-locked-upload.ps1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/tests/classroom-capture-locked-upload.ps1:1>) | Probe de infraestructura HTTP/SQL; revisar efectos antes de uso | Presente; no ejecutado |
| [classroom-capture-recovery.cjs](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/tests/classroom-capture-recovery.cjs:1>) | Prueba focalizada de lógica/bootstrap; no evidencia de despliegue | Presente; no ejecutado |
| [classroom-chat-bootstrap.cjs](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/tests/classroom-chat-bootstrap.cjs:1>) | Prueba focalizada de lógica/bootstrap; no evidencia de despliegue | Presente; no ejecutado |
| [classroom-chat-outbox.js](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/tests/classroom-chat-outbox.js:1>) | Prueba focalizada de lógica/bootstrap; no evidencia de despliegue | Presente; no ejecutado |
| [classroom-chat-sync.js](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/tests/classroom-chat-sync.js:1>) | Prueba focalizada de lógica/bootstrap; no evidencia de despliegue | Presente; no ejecutado |
| [classroom-control-revision.js](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/tests/classroom-control-revision.js:1>) | Prueba focalizada de lógica/bootstrap; no evidencia de despliegue | Presente; no ejecutado |
| [classroom-control-stamp.js](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/tests/classroom-control-stamp.js:1>) | Prueba focalizada de lógica/bootstrap; no evidencia de despliegue | Presente; no ejecutado |
| [classroom-edit-turn.js](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/tests/classroom-edit-turn.js:1>) | Prueba focalizada de lógica/bootstrap; no evidencia de despliegue | Presente; no ejecutado |
| [classroom-en-passant-history.js](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/tests/classroom-en-passant-history.js:1>) | Prueba focalizada de lógica/bootstrap; no evidencia de despliegue | Presente; no ejecutado |
| [classroom-move-ack.js](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/tests/classroom-move-ack.js:1>) | Prueba focalizada de lógica/bootstrap; no evidencia de despliegue | Presente; no ejecutado |
| [classroom-move-dedup.js](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/tests/classroom-move-dedup.js:1>) | Prueba focalizada de lógica/bootstrap; no evidencia de despliegue | Presente; no ejecutado |
| [classroom-move-numbering.js](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/tests/classroom-move-numbering.js:1>) | Prueba focalizada de lógica/bootstrap; no evidencia de despliegue | Presente; no ejecutado |
| [classroom-move-recovery.js](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/tests/classroom-move-recovery.js:1>) | Prueba focalizada de lógica/bootstrap; no evidencia de despliegue | Presente; no ejecutado |
| [classroom-navigation-ack.js](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/tests/classroom-navigation-ack.js:1>) | Prueba focalizada de lógica/bootstrap; no evidencia de despliegue | Presente; no ejecutado |
| [classroom-recorder-http.cjs](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/tests/classroom-recorder-http.cjs:1>) | Probe de infraestructura HTTP/SQL; revisar efectos antes de uso | Presente; no ejecutado |
| [classroom-recorder.js](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/tests/classroom-recorder.js:1>) | Prueba focalizada de lógica/bootstrap; no evidencia de despliegue | Presente; no ejecutado |
| [classroom-resync-retry.js](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/tests/classroom-resync-retry.js:1>) | Prueba focalizada de lógica/bootstrap; no evidencia de despliegue | Presente; no ejecutado |
| [classroom-session-lifecycle.ps1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/tests/classroom-session-lifecycle.ps1:1>) | Probe de infraestructura HTTP/SQL; revisar efectos antes de uso | Presente; no ejecutado |
| [classroom-snapshot-playable.js](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/tests/classroom-snapshot-playable.js:1>) | Prueba focalizada de lógica/bootstrap; no evidencia de despliegue | Presente; no ejecutado |
| [inspect-chat-session-metadata.ps1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/tests/inspect-chat-session-metadata.ps1:1>) | Probe de infraestructura HTTP/SQL; revisar efectos antes de uso | Presente; no ejecutado |
| [measure-local-chat-delivery.cjs](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/tests/measure-local-chat-delivery.cjs:1>) | Probe de infraestructura HTTP/SQL; revisar efectos antes de uso | Presente; no ejecutado |
| [measure-local-chat-delivery.ps1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/tests/measure-local-chat-delivery.ps1:1>) | Probe de infraestructura HTTP/SQL; revisar efectos antes de uso | Presente; no ejecutado |
| [measure-local-chat-http.cjs](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/tests/measure-local-chat-http.cjs:1>) | Probe de infraestructura HTTP/SQL; revisar efectos antes de uso | Presente; no ejecutado |
| [measure-local-chat-sql.ps1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/tests/measure-local-chat-sql.ps1:1>) | Probe de infraestructura HTTP/SQL; revisar efectos antes de uso | Presente; no ejecutado |
| [training-rush-replay.js](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/tests/training-rush-replay.js:1>) | Prueba focalizada de lógica/bootstrap; no evidencia de despliegue | Presente; no ejecutado |

La guía `docs/agent-context/10-test-playbook.md` aporta escenarios manuales de partidas, RTC, tablero, análisis, aula y perfil. Los resultados narrados en documentos históricos no se revalidaron. Para futura validación integrada se necesitan dos identidades/sesiones independientes, esquema y SP efectivos, pasarela de prueba y autorización específica si se van a generar datos.

## Proyección funcional para reconstrucción (propuesta, no código existente)

| Fuente actual | Frontera propuesta React | Frontera propuesta ASP.NET Core | Invariante o decisión pendiente |
| --- | --- | --- | --- |
| ChessBattle + Board + RTC | Vista de partida, estado/transportes separados | Servicio de partida y reloj; repositorio transaccional | RN-PAR-002–008; definir legalidad servidor y cierre idempotente |
| PARDesafioService + workflows | Lista y configuración de desafíos | Servicio de emparejamiento con operación única o compensación | RN-MAT-006/007; consumo y creación hoy separados |
| Torneos | Lobby/partidas/clasificación | Servicio de torneo, estrategias Arena/Suizo | Aforo, fechas, rondas y puntos no reemplazados por reglamento supuesto |
| LMSCourse/common/ChatSync | Aula con estado explícito de acceso, sesión, captura y tablero | Acceso/matrícula, sesión, chat, almacenamiento audiovisual | Aclarar cobro por reingreso y cuerpos SP no disponibles |
| StudyDetail + workflows EST | Editor PGN y árbol de variantes | Servicio de estudios con autorización por recurso | Invitado privado editor y concurrencia multiusuario |
| Training/Puzzles | Sesión de ejercicios y reloj | Servicio de ejercicios y resultados | Unidades de tiempo, autoridad de score e idempotencia |
| Grupo/pagos/perfil | Matrícula/cobranza/perfil | Servicios de academia, pagos e identidad | Separar pago aprobado, matrícula aprobada y saldo |

## SUPOSICIONES DETECTADAS y deuda de evidencia

- **Disponibilidad de SP activos:** se conocen consumidores y archivos versionados, no la definición instalada. Motivo: no se consultó base. Impacto: el contrato de Start/End/Chat y otros SP llamados necesita exportación autorizada; confianza de implementación remota desconocida.
- **Resolución de workflows:** carpeta Reusable y Category no siempre coinciden; algunas rutas se construyen por servicio. Los caminos de `WorkflowController` y carga de modelos se inspeccionan en la fase completa; véase [06_APIS_DETECTADAS.md](06_APIS_DETECTADAS.md). El límite de 03/08 es su extracción desde consumidores y metadatos, y el límite integrado restante es la resolución/configuración efectiva en ejecución. Impacto: no afirmar que cada XML sea invocable sólo por existir; contrastar IDs duplicados y precedencia con esos caminos y con el contexto desplegado.
- **Pagos y suscripción:** sólo se detalla verificación de pago único y contrato SQL de acreditación; no se certifica ciclo completo de webhooks/cancelación/reintentos. Impacto: faltan eventos/contratos externos y evidencia de autenticación del callback.
- **Tablero y variantes:** existen Board/Piece/CUtils/motores; esta tarea prioriza las fronteras funcionales solicitadas y no demuestra todas las reglas de cada variante. Impacto: pruebas de legalidad y PGN por variante pendientes.
- **Responsabilidad de prefijos:** ADM/ALE/EVO/FEN/FOR/GEN/LEC/TAB/BOT se describen sólo hasta la evidencia disponible. Metadatos, vistas y nombres no autorizan inventar workflows de negocio completos.
- **Cobertura de binarios y estado efectivo:** la fase completa inspecciona caminos concretos de controladores, autenticación, carga XML, entidades/columnas, hub y upload; 03/08 no vuelven a auditar esos cuerpos. Permanecen sin validación dinámica el esquema instalado, ACL efectiva, índices, triggers no versionados, configuración de publicación y datos del backoffice. No se infiere desconocimiento de todo el runtime a partir de los límites de este mapa.

## Cobertura medible

- **21/21 agrupaciones ModuleName** contrastadas con XML actual; **70 declaraciones de entidad con ModuleName no vacío**. Todas aparecen en la tabla; no son 21 aplicaciones.
- **9 flujos** documentados con origen, destino, servicios, evidencia, reglas, límite y diagrama. **73 reglas** en el documento 08, con representación estructurada en `business_rules` de [REQUERIMIENTOS_MIGRACION.json](REQUERIMIENTOS_MIGRACION.json); **29 archivos** sostienen directamente esas reglas.
- **29 archivos de tests/probes** presentes enumerados; **0 ejecutados**. Los no leídos íntegramente sólo tienen clasificación nominal, no auditoría de resultados.
- **Archivos/carpetas físicos:** se reutilizan 7332/1202 de fase 1 como referencia histórica, sin reclamar reenumeración ni análisis semántico total en 03/08. **Porcentajes globales de reglas, APIs, XML y dependencias: no calculados en estos dos documentos**; consultar los entregables especializados y la validación integrada de la fase. **Pruebas dinámicas ejecutadas para 03/08: 0**; esto no descuenta la inspección estática de caminos del runtime realizada en la fase completa.
- **Confianza global:** parcial, alta sobre ramas citadas y media sobre composición; no se asigna una puntuación numérica no sustentada. La meta de reconstrucción total requiere resolver la deuda de evidencia indicada.
