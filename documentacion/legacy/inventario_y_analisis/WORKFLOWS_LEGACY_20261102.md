# Inventario de workflows legacy — 2026-11-02

## Alcance seguro

La evidencia proviene de los cuerpos de 87 procedimientos y un trigger leídos en memoria desde la base legacy. No se ejecutó ninguna rutina, no se exportaron cuerpos SQL ni datos, y el artefacto persistido conserva únicamente nombre, tipo, contador de operaciones, referencias extraídas y hash SHA-256 de cada definición: [evidence/legacy-workflows-20261102.json](evidence/legacy-workflows-20261102.json).

La extracción no convierte SQL heredado en especificación aprobada. Sirve para identificar efectos que deben transformarse en casos de uso con transacción, autorización, idempotencia y pruebas en el sistema nuevo.

## Superficie detectada

| Elemento | Cantidad |
| --- | ---: |
| Rutinas analizadas | 88 |
| Procedimientos almacenados | 87 |
| Triggers | 1 |

## Contratos de migración prioritarios

| Evidencia legacy | Efecto estático observado | Contrato moderno requerido | Estado nuevo |
| --- | --- | --- | --- |
| `TR_Chess_ACACurso_CrearTableroInicial` | Tras insertar curso, verifica que no tenga módulos y llama `safe_LMS_AddModule` con el bootstrap **Tablero**. La rutina crea la cadena `Curso → Módulo → Categoría → Actividad (tipo board) → Hoja`. | `CreateCourse` crea la cadena inicial Tablero en una única confirmación; el efecto no será un trigger SQL. | Parcial: la cadena persistente existe; faltan administración detallada, prueba transaccional dedicada y tablero sincronizado. |
| `ValidationACACursoOfertado` | Consulta la oferta académica antes de operar. | Validar la oferta, su rango de fechas, docente, estado y disponibilidad antes de exponer inscripción o sesión. | Parcial: oferta se crea, reglas de disponibilidad pendientes. |
| `ValidarInscripcion` | Consulta academia, alumno, curso, oferta e inscripción. | `ValidateEnrollment` debe comprobar pertenencia, estado, cupo, vigencia y duplicidad antes de crear una matrícula. | Pendiente. |
| `ConfirmarPagoYAsignarSesiones` | Inserta y actualiza alumno, oferta, inscripción y cobranza. | `ConfirmEnrollmentPayment` con proveedor verificado, transacción e inbox/idempotencia; asigna sesiones una vez. | Pendiente; no se copia la cobranza legacy. |
| `ActualizarSiguienteEjercicio` | Actualiza usuario y ejercicio. | `RecordPuzzleAttempt` calcula resultado y progreso desde una solución validada. | Pendiente. |
| `CrearDesafio`, `TomarDesafio`, cancelaciones | Inserta/elimina desafío y referencias de jugador/modalidad/ritmo. | Ciclo de vida de desafío: crear, listar, tomar, expirar/cancelar, con reserva atómica. | Pendiente. |
| `RegistrarMovimientoPartida`, snapshots y Elo | Inserta movimiento y actualiza partida; rutinas de cierre afectan juego/Elo. | Comandos de partida autoritativos con reloj, cierre único y cálculo de rating separado. | Parcial: movimiento persistido; faltan reloj, cierre y rating. |
| Emparejamiento/estado de torneo | Inserta/actualiza participantes, partidas y torneo; `PostProcesarPartidaTorneo` llama rutinas de posiciones/emparejamiento. | `JoinTournament`, pairing Arena/Suizo, resultados y estado de ronda con ejecución transaccional. | Pendiente. |

## Decisiones de implementación

1. Los triggers y procedimientos legacy no se invocarán desde React ni desde la API nueva.
2. Cada contrato tendrá una entidad/agregado propietario, endpoint autorizado, evento de dominio u outbox cuando corresponda y pruebas de repetición/concurrencia.
3. Las operaciones monetarias requieren confirmación del proveedor, no una llamada desde cliente; la asignación de sesiones será idempotente.
4. Las relaciones detectadas se validan contra el diccionario físico antes de crear una migración EF. Los nombres `Chess_*` no se copian al esquema nuevo.

## Próxima implementación concreta

Modelar `CourseCategory`, `CourseActivity` y `CourseSheet` como hijos de `CourseModule`, y ampliar `CreateCourse` para generar la cadena inicial **Tablero** de forma explícita. Después se habilitará su administración padre → hijo en Backoffice y se cubrirá con pruebas de transacción e idempotencia.
