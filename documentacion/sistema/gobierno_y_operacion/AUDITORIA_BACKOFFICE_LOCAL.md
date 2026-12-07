# Auditoría de backoffice: legacy vs. `chess_local`

**Fecha:** 2026-11-02  
**Propósito:** establecer la línea base real de datos y operación administrativa antes de crear los módulos de backoffice restantes.  
**Límites:** `chess_local` se consultó en modo lectura para esta auditoría; las definiciones del legacy se leyeron desde sus XML. No se escribieron datos ni se modificaron archivos o bases legacy.

## Resultado ejecutivo

Al momento de la auditoría inicial, el backoffice nuevo disponía únicamente de un dashboard de lectura y un listado de usuarios. Esa línea base tenía cinco tablas de negocio, todas pertenecientes a identidad y partidas.

Como primer resultado de esta auditoría se implementó la fundación de catálogos `content.CatalogEntries`: categorías/bots, temas/ejercicios, categorías/lecciones y estudios/capítulos. Incluye jerarquía validada, código único por tipo, orden, activación/desactivación y JSON específico; está expuesta en el backoffice para crear y editar. Aún no modela los campos ni los flujos propios de cada dominio, por lo que el backoffice **no es todavía una migración funcional completa de Chess**.

## Evidencia: esquema físico local

Consulta de solo lectura a `chess_local` el 2026-11-02:

| Esquema | Tabla | Filas observadas | Uso actual |
| --- | --- | ---: | --- |
| `identity` | `Users` | 10 | Registro, login y listado administrativo. |
| `identity` | `UserRoles` | 11 | Autorización, incluido acceso al backoffice. |
| `identity` | `RefreshSessions` | 12 | Sesiones y refresh tokens rotatorios. |
| `game` | `Games` | 4 | Partidas y métrica de partidas activas. |
| `game` | `GameMoves` | 2 | Movimientos persistidos. |
| `dbo` | `__EFMigrationsHistory` | 1 | Control técnico de EF Core. |

El dashboard consulta exclusivamente `identity.Users`, `identity.UserRoles` y `game.Games`. El indicador de desafíos abiertos se devuelve fijo en cero; no existe una tabla de desafíos local.

### Actualización posterior a la auditoría — 2026-11-02

La migración EF `AddBackofficeContentCatalog` fue aplicada a `chess_local` y una comprobación SQL confirmó `content.CatalogEntries` (0 filas iniciales). Esta tabla es nueva y no procede de una copia literal del esquema legacy. La pantalla protegida `/admin/configuracion` y la API protegida `/api/v1/admin/content` permiten configurar los primeros catálogos locales.

| Capacidad habilitada | Alcance verificable | Límite intencional actual |
| --- | --- | --- |
| Categorías y bots | Alta/edición, orden, estado y JSON de configuración; un bot exige una categoría válida. | No hay perfil de motor, Elo, país, usuario de bot ni ejecución de partida contra bot. |
| Temas y ejercicios | Alta/edición, orden, estado y JSON; un ejercicio exige un tema válido. | No hay FEN/PGN tipados, solución, pistas, intentos ni puntuación. |
| Categorías y lecciones | Alta/edición, orden, estado y JSON; una lección exige una categoría válida. | No hay secuencia didáctica, FEN, límite de movimientos ni progreso. |
| Estudios y capítulos | Alta/edición, orden, estado y JSON; un capítulo exige un estudio válido. | No hay propietario, invitados, visibilidad, árbol de variantes, FEN/PGN ni visor. |

## Inventario funcional administrativo del legacy

Las tablas siguientes proceden de `D:\EVOLVER\chess.desa.evolverapps.com\Environments\Chess\Tables` y son evidencia de referencia, no destino de migración literal.

| Dominio | Tablas legacy identificadas | Relaciones/operación relevante | Estado local |
| --- | --- | --- | --- |
| Bots | `BOTCategoria`, `BOTBot` | Categoría → bots; bot asociado a usuario, país, Elo, dificultad, configuración y tiempos de espera. | No iniciado. |
| Ejercicios/puzzles | `EJETema`, `EJEEjercicio`, `USUEjercicio` | Tema → ejercicio; PGN, movimientos, modo, pista y estado; progreso por usuario. | No iniciado. |
| Lecciones | `LECCategoria`, `LECLeccion`, `USULeccion` | Categoría → lección; FEN, máximo de movimientos, estado y progreso por usuario. | No iniciado. |
| Estudios y capítulos | `ESTEstudio`, `ESTCapitulo`, `ESTEstudioInvitado` | Estudio de un usuario → capítulos ordenados con FEN, PGN y orientación; visibilidad e invitados. | No iniciado. |
| Academias | `ACAAcademia`, `ACAAlumno` | Academia → propietario, datos de contacto y alumnos. | No iniciado. |
| Cursos académicos | `ACACurso`, `ACACursoOfertado`, `ACAInscripcion`, `CURCurso`, `CURModulo`, `CURCategoria`, `CURActividad`, `CURCursoAbierto`, `CURSesion` | Academia → curso → oferta/sesiones/inscripciones; docente, horarios, precio, sesiones y progreso académico. | No iniciado. |
| Torneos | `TORTorneo`, `TORJugador` | Torneo → jugadores y partidas; emparejamiento, rondas, ritmo, modalidad, Elo y estados. | No iniciado. |
| Desafíos y juego | `PARDesafio`, `PARJugador`, `PARPartida`, `PARMovimiento`, `PARVariante`, `PARModalidad`, `PARRitmo`, `PARTipo` | Desafío y parámetros de partida; la nueva base solo cubre una parte de partida/movimientos. | Parcial: `game.Games` y `game.GameMoves`. |
| Battle/ejercicios competitivos | `BTLConfiguracion`, `BTLBatalla` | Configuración, ejercicios objetivo y ejecución competitiva. | No iniciado. |

## Decisión de diseño para la migración

No se copiarán las tablas legacy una a una. Se crearán agregados y tablas nuevas normalizadas, con nombres y contratos propios, conservando solo las reglas funcionales aprobadas.

| Fase propuesta | Agregados/tablas de destino a diseñar | Capacidades administrativas |
| --- | --- | --- |
| 1. Catálogos de juego y aprendizaje | Base común `content.CatalogEntries` implementada; luego agregados tipados `BotProfile`, `Puzzle`, `Lesson`, `Study` y `StudyChapter`. | CRUD básico, activación/desactivación y orden ya disponibles; FEN/PGN, media, validación del motor y los campos especializados siguen pendientes. |
| 2. Progreso y asignación | `UserPuzzleProgress`, `UserLessonProgress`, invitaciones/visibilidad de estudio | Seguimiento por usuario, reinicios de ciclo, asignaciones y reportes. |
| 3. Academia | `Academy`, `AcademyMember`, `Course`, `CourseOffering`, `Enrollment`, `CourseModule`, `CourseSession` | Propietarios/docentes, catálogo, precios, inscripciones, sesiones, asistencia y media. |
| 4. Competición | `Tournament`, `TournamentParticipant`, `Challenge`, catálogos de ritmo/modalidad/variante | Configuración, inscripción, pairing, rondas, resultados, visibilidad y auditoría. |
| 5. Battle y operación avanzada | Configuración Battle y ejecuciones | Parámetros, ejercicios objetivo, resultados y monitoreo. |

Cada fase requiere antes: contrato de casos de uso, migración EF aditiva, autorización por rol, endpoints, pantallas de backoffice, pruebas unitarias/integración y smoke local. Los estados y catálogos del legacy se extraerán como fixtures documentados, no mediante dependencias en vivo.

## Bloqueos y próximos pasos

1. Levantar el inventario de campos, constraints, estados y workflows por cada familia, empezando por bots, ejercicios, lecciones y capítulos.
2. Reemplazar el JSON genérico por agregados tipados y validaciones propias: FEN/PGN, solución de ejercicio, parámetros de bot y visibilidad/colaboradores de estudios.
3. Validar con negocio cuáles campos heredados siguen vigentes, en especial cobros, datos de contacto y reglas de torneo.
4. Continuar con academia, cursos, torneos, desafíos y Battle como módulos separados, con sus propias migraciones, permisos y pruebas.

## Fuentes de evidencia

- Esquema local: consulta SQL de solo lectura sobre `sys.tables`, `sys.columns` y `sys.partitions` en `chess_local`.
- Implementación actual: `server/Chess.Infrastructure/Persistence/AdminQueryService.cs` y migración `InitialIdentityAndGames`.
- Referencia legacy: XML de tablas y relaciones bajo `Environments/Chess/Tables`.
