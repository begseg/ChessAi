# Diccionario físico efectivo del legacy — 2026-11-02

## Propósito y límite

Este documento contrasta la definición XML con los metadatos realmente expuestos por la base legacy. Se obtuvo únicamente con consultas de catálogo SQL de lectura; no contiene filas de negocio, definiciones de módulos, credenciales ni secretos. El detalle verificable y completo está en [evidence/legacy-db-schema-20261102.json](evidence/legacy-db-schema-20261102.json).

La fuente no es el destino de migración: las entidades locales mantienen nombres, claves GUID, estados y reglas nuevas. Las relaciones mostradas abajo son evidencia para conservar comportamiento, no una instrucción de copiar tablas, procedimientos o triggers.

## Resultado de la instantánea física

| Elemento | Resultado |
| --- | ---: |
| Tablas de usuario físicas | 86 |
| Columnas físicas | 745 |
| Columnas participantes de PK | 82 |
| Columnas participantes de FK | 81 |
| Columnas indexadas | 84 |
| Triggers activos/inactivos | 1 / 0 |
| Procedimientos almacenados | 87 |
| Modelos XML de tablas | 81 |
| Modelos XML con tabla `Chess_*` correspondiente | 72 |
| Tablas físicas sin modelo XML equivalente | 14 |

La consulta de dependencias estáticas entre procedimientos y tablas devolvió cero resultados. No se interpreta como ausencia de comportamiento: puede existir SQL dinámico, dependencias no resueltas o llamadas indirectas. Los 87 procedimientos quedan como superficie a analizar por casos de uso, no para reproducirlos automáticamente.

## Diferencias XML ↔ base efectiva

Nueve modelos XML no tienen una tabla física con el patrón `Chess_{modelo}`: `ACACursoOfertadoView`, `ALUAlumno`, `Alualumnoview`, `Aluhojaview`, `Alurespuestaview`, `CURCurso`, `CURCursoAbierto`, `TRBTrabajador` y `XTUsuarios`. Son candidatos a vista, proyección, módulo externo o tabla de sistema; su comportamiento debe verificarse antes de modelarlo.

Las 14 tablas físicas sin modelo XML correspondiente son seis tablas de identidad/sesión `XT*`, cuatro tablas de auditoría `*_AUDT` y cuatro respaldos fechados. No se migrarán como entidades funcionales sin un caso de uso explícito.

## Relaciones funcionales que condicionan la migración

| Familia | Relación física verificada | Destino moderno / brecha que obliga a completar |
| --- | --- | --- |
| Academia | `ACAAcademia` referencia país y propietario; `ACAAlumno` referencia academia y usuario. | `academy.Academies`, contactos y perfil de cuenta existen. Falta `AcademyMember`/alumno con ciclo de vida y aislamiento por academia. |
| Cursos y ofertas | `ACACurso → ACAAcademia`; `ACACursoOfertado → ACACurso` y docente; `ACAInscripcion → ACAAlumno` y oferta; cobranza referencia inscripción. | Cursos, ofertas y matrículas locales existen; faltan suscripción, saldo, docente asignable y reglas de cobro. |
| Aula y progreso académico | `ALUSesion → CURSesion` y `ALUCurso`; sesión contiene inicio, fin, puntaje y presencia. | Sesión de aula, asistencia y tarea existen como fundación. Faltan los estados, progreso y flujos alumno/docente. |
| Ejercicios | `EJEEjercicio → EJETema`; `USUEjercicio → usuario` y ejercicio. | Tema y ejercicio locales existen. Falta progreso/intentos por usuario, solución y puntuación. |
| Lecciones | `LECLeccion → LECCategoria`; `USULeccion → usuario` y lección. | Categoría y lección locales existen. Falta progreso y recorrido didáctico. |
| Estudios | `ESTCapitulo → ESTEstudio`; estudio referencia usuario; invitación enlaza estudio y usuario. | Estudio y capítulo locales existen. Faltan invitados, visibilidad autorizada y árbol de variantes. |
| Torneos | Torneo referencia entrenador, academia, variante, posición, modalidad y ritmo; `TORJugador → torneo`, jugador y partida. | Torneo y participante locales existen. Faltan emparejamiento, rondas, resultados y conexión con partidas. |
| Juego | Desafío referencia jugador, Elo, variante, modalidad y ritmo; partida referencia torneo; movimiento referencia partida. | Partida/movimiento locales existen. Faltan desafío, reloj, cierre/Elo y tiempo real. |
| Battle | Configuración y batalla relacionan ejercicios, rivales, duración, errores y resultado. | Sin agregado local; permanece pendiente como módulo independiente. |

> Nota: las etiquetas resumidas en esta tabla no sustituyen los nombres exactos. El JSON de evidencia conserva cada columna, tipo, nulabilidad, FK, PK e índice.

## Comportamientos físicos a convertir en casos de uso

- Existe el trigger `TR_Chess_ACACurso_CrearTableroInicial` sobre `Chess_ACACurso`. No se trasladará como trigger: se debe analizar en lectura y convertir su efecto a un caso de uso transaccional explícito antes de habilitar la operación equivalente local.
- Existen 87 procedimientos, incluidos operaciones sobre desafíos, perfil, partidas, torneo, pago y ejercicios. Se migrarán solo si la capacidad correspondiente sigue vigente y mediante contratos de aplicación; nunca como ejecución SQL libre desde el cliente.
- El resumen de permisos expone roles de base de datos y grants/denies de conexión, ejecución, lectura y metadatos. La autorización de producto se mantiene en la API nueva; no se copiarán usuarios ni permisos de SQL legacy.

## Evidencia y reproducibilidad

La extracción se puede repetir con [scripts/Export-LegacySchemaAudit.ps1](scripts/Export-LegacySchemaAudit.ps1). El script usa exclusivamente `SELECT` sobre catálogos `sys.*`, guarda solo metadatos y registra el modo `read-only` en el resultado. La huella SHA-256 de la instantánea actual es `0099d983bd55f7540ee21299108c73ea4cab52c93ae1b67a59b9ebb4885ba171`.

## Siguiente corte obligatorio

Analizar por separado el trigger de curso y las rutinas de curso/oferta/inscripción/aula para traducir sus efectos a casos de uso .NET con transacciones, autorización y pruebas. No se implementará una pantalla adicional de esas entidades hasta cerrar esa semántica.
