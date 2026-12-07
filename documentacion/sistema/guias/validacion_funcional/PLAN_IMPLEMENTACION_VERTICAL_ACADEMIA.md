# Plan de implementación — vertical Academia

**Corte:** 2026-11-11  
**Fuente de referencia:** legacy de sólo lectura, especialmente `ACAAcademia.xml`, `ACACurso.xml`, `ACACursoOfertado.xml`, `ACAAlumno.xml`, `ACAInscripcion.xml`, `CTACobranza.xml`, `TORTorneo.xml`, `CURSesion.xml` y el template `ChessAcademia`.  
**Ámbito de escritura:** únicamente React, API ASP.NET Core y `chess_local`.

## Diagnóstico honesto

La nueva aplicación ya tiene una parte relevante del dominio y de los endpoints: perfil de academia, cursos, ofertas, matrícula, cobro manual, aula, asistencia, tareas, chat, tablero y torneos. Sin embargo, la experiencia administrativa no sigue aún la jerarquía operativa de legacy.

Actualmente la academia muestra un detalle y una lista simple de cursos; las demás capacidades están dispersas en rutas independientes (`/admin/aula-virtual`, `/admin/inscripciones`, `/admin/consultas/cobranzas` y `/admin/torneos`). Por ello, los porcentajes de este plan miden **la vertical completa y operable desde la academia**, no sólo la existencia aislada de tablas, endpoints o pantallas.

## Modelo funcional confirmado en legacy

```text
Academia (ACAAcademia)
├── Cursos (ACACurso)
│   └── Grupos / ofertas (ACACursoOfertado)
│       ├── Inscripciones (ACAInscripcion)
│       │   └── Cobranzas (CTACobranza)
│       └── Sesiones de aula (CURSesion)
│           └── asistencia, actividad, tablero, ejercicios, chat y transmisión
├── Alumnos (ACAAlumno)
│   └── Inscripciones
└── Torneos (TORTorneo)
    ├── Jugadores (TORJugador)
    └── Partidas (PARPartida)

Curso
└── Módulo → Categoría → Actividad → Hoja → Opciones
```

En legacy, el detalle de una academia presenta las pestañas **Información general**, **Cursos**, **Alumnos** y **Torneos**. Cursos contiene sus grupos/ofertas; una oferta contiene inscripciones y sesiones. La cobranza se consulta desde la inscripción y el aula se habilita con inscripción aprobada y saldo de sesiones.

## Inventario de implementación y porcentaje real

| ID | Capacidad | Estado actual verificable | Avance |
|---|---|---|---:|
| ACA-01 | Espacio de trabajo de academia por pestañas | Implementado: `Ver` abre el workspace padre con las pestañas legacy Información general, Cursos, Alumnos y Torneos; conserva el contexto por URL profunda `/admin/academias/:academyId/:tab`, navegación entre pestañas y regreso a la grilla. Las operaciones de cada hijo permanecen en sus puntos ACA-03, ACA-05 y ACA-08. | 100% |
| ACA-02 | Información general de academia | Implementado: la pestaña replica la información funcional de `ACAAcademia.xml`: código y fecha generados, propietario de sólo lectura, nombre, país, enlace, celulares, logo, portada, cuenta bancaria y contacto ChessFace. El contrato administrativo proyecta el propietario sin permitir modificarlo y el formulario conserva validaciones de nombre, URL, correo, teléfono, país e imágenes gestionadas. | 100% |
| ACA-03 | Cursos hijos de academia | Implementado: la pestaña Cursos muestra la grilla hija de la academia, estado, detalle, edición y publicación/retiro con acciones iconográficas y tooltip. Desde la misma pestaña se crea el curso y el servidor conserva la creación de su árbol inicial Tablero. Las ofertas y el contenido detallado permanecen en ACA-04. | 100% |
| ACA-04 | Grupos/ofertas y contenido del curso | Implementado: el detalle del curso incorpora subpestañas Información, Grupos y ofertas y Contenido. El grupo ofertado conserva Fecha de inicio/fin, Nombre, Horario, Descripción, Monto, Docente, Tipo de pago, frecuencia condicionada para pagos recurrentes, Enlace informativo, Cantidad de sesiones y Cupo; se valida en cliente y servidor, puede editarse y se publica/retira o cierra/reabre. Estado de sesión es sólo lectura y se proyecta desde las sesiones de Aula realmente abiertas, evitando una duplicación desincronizada. También muestra y amplía el árbol Módulo→Categoría→Actividad→Hoja subordinado al padre seleccionado. | 100% |
| ACA-05 | Alumnos e inscripciones de academia | Implementado: la pestaña Alumnos consulta sólo las matrículas autorizadas de la academia y agrupa la grilla por identidad de alumno. Filtra por curso, oferta y estado; la ficha contextual muestra cada inscripción, monto, sesiones y fecha, sin duplicar el perfil de usuario. Las transiciones permitidas (suspender, reanudar, completar o cancelar) se ejecutan por API sobre la oferta hija correspondiente. | 100% |
| ACA-06 | Cobranza de inscripciones | Implementado: desde la ficha de Alumno se consulta la cobranza hija de cada inscripción con importe, referencia, estado, comprobante privado y saldo de sesiones. La revisión contextual aprueba u observa el pago usando la misma transacción, autorización y notificación existentes; al aprobar acredita sesiones y activa la matrícula. No se creó un proveedor externo, webhook ni cobro real. | 100% |
| ACA-07 | Aula virtual desde una oferta | Implementado: cada oferta de Curso incorpora el acceso contextual Aula. Abre la agenda con Academia, Curso y Oferta ya seleccionados; muestra matrículas, saldo de sesiones, agenda, asistencia, sesiones, tablero, chat, tareas y Jitsi local, y permite volver al mismo Curso de la Academia. Las restricciones de acceso continúan siendo verificadas por el servidor. | 100% |
| ACA-08 | Torneos propios de academia | Implementado: la pestaña Torneos crea registros ligados de manera persistente a la academia, con configuración Suizo/Arena, variante, FEN, calendario, ritmo, Elo, cupos, rondas y visibilidad. El propietario de la academia o administrador sólo puede listar, consultar y operar sus propios torneos mediante rutas con alcance de academia. La ficha muestra participantes/clasificación, rondas, emparejamientos y partidas asociadas; las rutas dedicadas permiten iniciar/cancelar Suizo, generar rondas y arrancar/finalizar Arena. | 100% |
| ACA-09 | Frontoffice de academia y aprendizaje | Implementado: el directorio dirige a la ficha pública de cada academia, que muestra cursos, ofertas abiertas y torneos públicos propios. La oferta conserva su academia al abrir inscripción; el resultado conduce a Mis academias, pago si aplica y aula de la matrícula. Los torneos de la ficha enlazan a su detalle, inscripción, rondas y espectador existentes. Los datos privados, ofertas cerradas, torneos privados/cancelados y aulas sin matrícula permanecen excluidos por API. | 100% |
| ACA-10 | Autorización por academia, curso y actor | Implementado: la matriz de servidor separa Administrador, propietario de academia, docente, alumno inscrito y tercero. Academia, curso, oferta, inscripción, cobranza y aula comprueban el padre y el actor antes de leer u operar. Las operaciones de torneo contextual exigen además capacidad `Operate` y la relación durable academia→torneo, por lo que un propietario ajeno, una academia distinta o un tercero reciben `not_found` sin alterar el recurso. La prueba HTTP cubre propietario A, propietario B, administrador y relación incorrecta; los flujos de aula/inscripción conservan sus controles de docente y matrícula activa. | 100% |
| ACA-11 | Pruebas de recorrido vertical | Implementado: dos pruebas HTTP de recorrido continuo cubren Academia→Curso→Oferta→Inscripción pública→Pago manual→Revisión→Aula abierta, y Academia→Torneo→Registro de dos jugadores→Ronda Suiza→Partida. Comprueban los estados durables, saldo de sesiones y origen de partida, además de negativas para propietario ajeno, visitante y jugador sin privilegios. La matriz focal previa completa los límites de administrador, propietario, docente, alumno y tercero. | 100% |

**Avance ponderado de la vertical Academia:** **100% local verificable**. ACA-01 a ACA-11 tienen implementación y recorridos automatizados locales; esto no declara paridad legacy aprobada, proveedor de pago real, Jitsi productivo ni aceptación externa.

## Plan de desarrollo

### Fase A — Academia como contenedor padre (ACA-01 y ACA-02)

1. Convertir `Administración → Academias → Ver` en un workspace de academia con las cuatro pestañas de legacy: Información general, Cursos, Alumnos y Torneos.
2. Mantener la ruta profunda: `/admin/academias/:academyId/:tab`.
3. Mover el formulario actual a Información general, conservando todos los campos y separando visualmente: general, medios, cuenta bancaria y contacto ChessFace.
4. Mostrar claramente los campos generados o de sólo lectura: código, propietario y fecha de inscripción/creación.
5. Añadir cabecera contextual con logo, nombre, estado, país y acciones Guardar / Guardar y cerrar cuando corresponda.

**Salida:** una academia se administra sin saltar a otra pantalla para ver sus secciones.  
**Meta:** ACA-01 100%; ACA-02 100%.

### Fase B — Cursos, grupos y contenido bajo la academia (ACA-03 y ACA-04)

1. Pestaña Cursos: grilla de cursos hijos, crear, ver, editar, publicar/retirar y acciones con icono/tooltip.
2. Detalle de Curso con subpestañas: Información, Grupos/Ofertas y Contenido.
3. Subpestaña Grupos/Ofertas: crear, editar, publicar, retirar/cerrar/cancelar, ver docente, precio, modalidad de pago, horario, cupo, fechas y sesiones.
4. Subpestaña Contenido: usar el árbol existente, organizado como Módulo → Categoría → Actividad → Hoja, sin perder las validaciones ni contenido inicial Tablero.
5. Desde cada oferta, enlazar de forma contextual a Inscripciones y Aula virtual.

**Salida:** Academia → Curso → Oferta se opera en una sola jerarquía visible.  
**Meta:** ACA-03 100%; ACA-04 100%.

### Fase C — Alumnos, inscripciones y cobranzas (ACA-05 y ACA-06)

1. Pestaña Alumnos: grilla por academia con identidad, contacto, estado, cursos/ofertas vigentes, sesiones disponibles y acceso a ficha.
2. Ficha de alumno: historial de inscripciones y estado por oferta; no duplicar datos de usuario.
3. Detalle de Inscripción: estado, monto, sesiones acreditadas, historial de cambios y acciones permitidas por rol.
4. Subgrilla Cobranzas desde inscripción: concepto, monto, inicio, vencimiento, estado, pago, referencia y comprobante seguro.
5. Mantener pago manual actual e historial; no crear proveedor externo, webhook ni cobro real sin contrato aprobado.

**Salida:** el propietario puede explicar por qué un alumno tiene o no acceso al aula y de dónde proviene su saldo.  
**Meta:** ACA-05 100%; ACA-06 85% local (el 15% restante corresponde a proveedor/conciliación financiera externa).

### Fase D — Aula virtual integrada a la oferta (ACA-07)

1. Añadir pestaña/acción Aula dentro de cada oferta con agenda de sesiones, estado, docente, inscritos, saldo y asistencia.
2. Reutilizar las capacidades existentes de abrir/cerrar/cancelar sesión, tablero, chat, tarea, asistencia y Jitsi; no duplicar lógica.
3. Hacer que volver de Aula regrese a la oferta y luego al curso/academia correctos.
4. Aplicar acceso servidor: docente, propietario autorizado, alumno con inscripción aprobada y saldo; visitante bloqueado.
5. Mostrar acceso gratuito sin descontar sesiones sólo cuando la oferta tenga monto exactamente cero, como legacy.

**Salida:** una sesión se administra y se consume desde su grupo/oferta, no como una pantalla desconectada.  
**Meta:** ACA-07 100% local; videoconferencia productiva/JWT de Jitsi continúa como configuración externa.

### Fase E — Torneos de academia (ACA-08)

1. Pestaña Torneos de academia con creación preasignada a la academia seleccionada.
2. Mostrar campos legacy: código, nombre, fechas/horas, tipo, variante, posición/FEN, modalidad, ritmo, Elo, participantes, rondas, visibilidad y reglas de racha/Arena cuando aplique.
3. Detalle de torneo con subpestañas Jugadores, Rondas/Clasificación y Partidas.
4. Permitir al propietario de academia operar sólo sus torneos; el administrador conserva alcance global.
5. Respetar transiciones: pendiente → en progreso → finalizado/cancelado; preservar partidas e inscripciones históricas.

**Salida:** una academia puede publicar y operar sus propios torneos sin utilizar el catálogo global como atajo.  
**Meta:** ACA-08 100% para Suizo/Arena ya soportados; otros formatos sólo se activarán si la referencia legacy los tiene activos.

### Fase F — Frontoffice y pruebas de aceptación local (ACA-09 a ACA-11)

1. Reflejar cursos/ofertas/torneos publicados de una academia en su detalle público, conservando diseño aprobado de legacy.
2. Encadenar las rutas de usuario: descubrir academia → ver oferta/torneo → inscribirse → pagar o acceso gratuito → Mis academias → Aula/Torneo.
3. Crear pruebas verticales locales de roles: Administrador, Propietario A, Propietario B, Docente, Alumno inscrito y visitante.
4. Cubrir negativas: academia ajena, oferta cerrada, cupo agotado, inscripción duplicada, pago no aprobado, saldo cero y alumno/tercero sin acceso al aula.
5. Añadir un smoke local por vertical y actualizar los porcentajes sólo tras pasar las pruebas objetivas.

**Salida:** recorrido operable de punta a punta y sin fugas entre academias.  
**Meta:** ACA-09 100%; ACA-10 100%; ACA-11 100% para entorno local.

## Orden obligatorio de ejecución

1. Fase A.
2. Fase B.
3. Fase C.
4. Fase D.
5. Fase E.
6. Fase F.

Este orden evita construir aula, cobranza o torneo sobre una academia sin contexto padre y evita mezclar hijos de distintas academias.

## Límites explícitos

- Legacy y sus bases permanecen estrictamente en sólo lectura.
- No se implementará una pasarela de pago, webhook, banco, ni tenant productivo de Jitsi sin sandbox, contrato y aprobación.
- No se borrará físicamente información histórica de matrícula, pago, aula, torneo o partida. Sus políticas se tratarán por ciclo de vida y dependencias.
