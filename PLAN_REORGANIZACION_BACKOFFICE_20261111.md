# Plan de reorganización funcional de BackOffice — 2026-11-11

**Ámbito:** organización del BackOffice, catálogos, torneos, consultas, roles, datos locales y configuración de correo. No mide la migración global ni autoriza cambios en legacy.

## Reglas de ejecución

- `D:\EVOLVER\chess.desa.evolverapps.com` y sus bases siguen en solo lectura.
- Todo cambio de datos se limita a `chess_local` y se ejecuta mediante una operación local trazable, transaccional y con preflight de dependencias.
- La limpieza nunca elimina cuentas registradas reales. Sólo puede eliminar cuentas de prueba identificadas por prefijo/semilla técnica y una lista explícita revisada antes de confirmar.
- Los secretos SMTP son de escritura única: el BackOffice puede actualizar o probar una configuración, pero jamás devolverá ni mostrará su contraseña, token o cadena de conexión.

## Línea base y avance

**Avance estimado de este plan: 88%.** Es una estimación ponderada del código local existente y no del inventario maestro ni de paridad certificada con legacy.

| Código | Vertical | Peso | Actual | Evidencia actual | Falta para 100% |
|---|---|---:|---:|---|---|
| RBO-01 | Limpieza segura de datos locales | 12% | 100% | Herramienta local con vista previa, confirmación explícita, guardia `chess_local`, transacción y orden de dependencias; ejecutada el 2026-11-11. | Cerrar sólo si se requiere una nueva limpieza futura: ejecutar primero la vista previa y conservar su salida con el ticket operativo. |
| RBO-02 | Jerarquías de catálogos | 12% | 100% | Entrada padre, detalle con grilla hija, alta contextual, archivado protegido y menú alineado para Bots, Entrenar y Aprender. | Mantener pruebas de regresión al incorporar nuevos catálogos padre→hijo. |
| RBO-03 | Tableros, colecciones, variantes y piezas | 10% | 100% | Colección muestra sus dos hijos legacy: Variantes y Piezas; recursos visuales se administran sólo dentro de una Variante; Piezas es el catálogo canónico de seis identidades. API impide activar hijos bajo padres inactivos. | Mantener la regresión al añadir nuevos temas o recursos visuales. |
| RBO-04 | Torneos BackOffice → FrontOffice | 18% | 100% | Catálogos activos de modalidad/ritmo/variante, FEN para Handicap, ciclo operativo Suizo/Arena, inscripción, rondas, tabla, espectador y restricciones de publicación/administración verificados localmente. | Mantener pruebas de regresión al ampliar políticas competitivas o variantes. |
| RBO-05 | Desafíos como consulta administrativa | 6% | 100% | Menú bajo Consultas; grilla/detalle de sólo lectura con filtros por texto, estado, variante y fecha. Las acciones competitivas quedan exclusivamente en FrontOffice. | Mantener regresión de aislamiento de acciones competitivas. |
| RBO-06 | Contacto administrativo consumido por academia | 10% | 100% | Catálogo ADMContacto, estado, contacto global preferido único y proyección por lectura en detalle público/administrativo de academias. | Mantener regresión al extender los canales de contacto. |
| RBO-07 | Roles y autorización | 14% | 100% | Roles de negocio consolidados, matriz servidor/UI, alcance por recurso y compatibilidad de Admin Dev → Arquitecto verificados. | Mantener regresión al añadir una nueva superficie o rol. |
| RBO-08 | Simplificación del menú técnico | 5% | 100% | Entidades, Operación técnica y Migración XML ya no existen en el menú ni en rutas React de usuario. Los diagnósticos internos conservados requieren Arquitecto/Administrador, no aparecen en API Explorer y sólo devuelven agregados seguros. | Mantener las guardas de API y la regresión de navegación al ampliar diagnósticos internos. |
| RBO-09 | Configuración SMTP segura | 8% | 0% | El correo transaccional usa opciones seguras por ambiente, sin panel de administración. | Configuración local administrable, secreto cifrado/escritura única, prueba controlada, auditoría y máscara de valores. |
| RBO-10 | Pruebas y aceptación local | 5% | 10% | Hay pruebas puntuales de menú, academia y torneos. | Matriz de regresión por jerarquía, rol, limpieza, torneo, contacto y SMTP; build y smoke local. |

## Orden de desarrollo

### 1. RBO-01 — Limpieza local segura (100% — completado el 2026-11-11)

1. Inventariar en `chess_local` los registros y relaciones: Academias, cursos, ofertas, matrículas, cobranzas/pagos, suscripciones, sesiones/aula, tareas, mensajes, notificaciones, torneos vinculados y usuarios de prueba.
2. Generar una vista previa con conteos y claves afectadas, sin borrar datos.
3. Conservar catálogos, configuraciones, cuentas reales y el usuario administrador indicado por el usuario.
4. Eliminar, en una única transacción local, el árbol académico de prueba y sus dependencias; luego las cobranzas asociadas. No se ejecutará SQL destructivo libre ni se tocará legacy.
5. Eliminar únicamente cuentas marcadas como semilla/prueba (`qa-*`, smoke/e2e u otra marca técnica verificada), revocando sesiones y borrando dependencias antes de la cuenta.
6. Registrar conteos antes/después y probar que el BackOffice y el registro público siguen operativos.

**Criterio aplicado:** se limpiaron exclusivamente cuentas con prefijos técnicos `qa-`, `e2e-` o `smoke-`; las cuentas reales, entre ellas `begseg100@gmail.com`, no forman parte del criterio.

### 2. RBO-02 — Catálogos padre→hijo (100% — completado el 2026-11-11)

- **Bots:** menú abre **Categorías de bots**; cada detalle presenta la grilla de Bots hijos y el botón “Nuevo bot”. El listado global de bots queda como búsqueda secundaria, no como entrada principal.
- **Entrenar:** **Temas** es padre y cada detalle muestra Ejercicios. La configuración de batallas queda separada.
- **Aprender:** **Categorías** es padre y cada detalle muestra Lecciones.
- **Tableros:** `GENPieza` representa las piezas canónicas; **Colecciones** es el padre de **Variantes**; la variante contiene los seis recursos de pieza por color. La grilla de Piezas muestra colección/variante contextual, sin duplicar padres.
- Aplicar el mismo patrón de grilla → detalle → hijos → edición y filtrar siempre registros archivados/inactivos de las proyecciones públicas.

**Corte aplicado:** el menú sólo inicia por Categorías de bots, Temas y Categorías de lecciones. Las rutas de hijos se mantienen para consultas con enlaces existentes, pero no son entrada primaria. El detalle del padre contiene la grilla, acciones y alta contextual de sus hijos; los selectores de alta sólo exponen padres activos.

### 3. RBO-03 — Tableros, colecciones, variantes y piezas (100% — completado el 2026-11-11)

- La referencia de solo lectura confirma que `GENPieza` es el catálogo canónico y que `TABColeccion` relaciona tanto `TABVariante` como `TABPieza`.
- El detalle de una Colección presenta ambas relaciones: su grilla de **Variantes de piezas** y su grilla agregada de **Piezas** (recurso, variante y color).
- El alta de recursos visuales se realiza desde el detalle de una Variante, por lo que no queda una pantalla raíz que mezcle colecciones, variantes y piezas. Los recursos mantienen el vínculo explícito colección → variante → pieza/color.
- La ruta **Piezas** es ahora un catálogo de consulta de las seis piezas que reconoce el motor —peón, caballo, alfil, torre, dama y rey— con el conteo y detalle de sus recursos. No permite crear piezas arbitrarias que invalidarían FEN, PGN y la validación de jugadas.
- La API bloquea activar una Variante si su Colección está inactiva, activar una Colección con variantes activas y crear recursos bajo una Variante o Colección inactiva. Las relaciones padre de registros existentes no se pueden mover mediante edición.

### 4. RBO-04 — Torneos completos (100% — completado el 2026-11-11)

1. El BackOffice crea y edita torneos con fechas, Arena/Suizo, visibilidad, rondas, cupos y rango Elo. Variante, Modalidad y Ritmo se seleccionan desde catálogos activos; el ritmo depende de la modalidad.
2. El servidor valida esos tres catálogos antes de persistir. No permite publicar/configurar un torneo con modalidad, ritmo o variante archivados, ni una variante sin reglas completas.
3. Handicap incorpora FEN inicial validado por el motor, persistido mediante la migración EF reversible `20261111130915_AddTournamentInitialFenRbo04` y usado al crear las partidas del torneo. Las demás variantes rechazan FEN arbitrario.
4. El operador dispone de preflight, inicio/cancelación, rondas sucesivas, clasificación, historial y consola Arena. Las acciones siguen el ciclo de vida y no permiten reconfigurar un evento iniciado, finalizado o cancelado.
5. El FrontOffice conserva listado/filtros públicos, detalle, inscripción/retiro idempotentes, lobby Arena, tabla, rondas y espectador público de partidas vinculadas; torneos privados se mantienen fuera de rutas públicas.

1. Reemplazar el alta genérica por una pantalla de torneo con código, nombre, visibilidad, modalidad, variante disponible, ritmo, periodo de inscripción, fechas, rango Elo, cupos, tipo Arena/Suizo y rondas.
2. Validar desde API que modalidad, ritmo y variante estén activos; un torneo no podrá publicar una opción archivada.
3. Detalle operativo con participantes, cupos, estado, rondas, emparejamientos, resultados, posiciones y acciones permitidas por estado: borrar borrador, publicar/programar, iniciar, siguiente ronda, finalizar/cancelar.
4. FrontOffice: listado público, filtros, detalle, inscripción/retiro, lobby, clasificación, partidas en vivo y espectador. Sólo se verá un torneo público programado/en curso.
5. Probar Arena y Suizo, cupo/Elo, concurrencia de inscripción, cambios de estado y aislamiento de acciones administrativas.

### 5. RBO-05 — Desafíos en Consultas (100% — completado el 2026-11-11)

- **Desafíos** se movió de Operaciones a **Consultas**.
- La consulta ofrece búsqueda por participantes/configuración, filtros de estado, variante y fecha de creación, grilla paginada y detalle íntegro de sólo lectura, incluido FEN cuando corresponde e historial administrativo existente.
- BackOffice no crea, acepta, rechaza, vence ni cancela desafíos. Crear/aceptar/rechazar/cancelar como jugador permanece exclusivamente en FrontOffice.

### 6. RBO-06 — Contactos y academias (100% — completado el 2026-11-11)

Legacy define `ADMContacto` como catálogo de contacto global activo; `ACAAcademia` proyecta nombre, celular y correo del primer contacto activo. No es una tabla hija por academia.

- La grilla, detalle y edición presentan los campos legacy: nombre, apellidos, celular, correo y situación, más la marca de contacto global preferido.
- La regla es explícita: sólo un contacto activo puede ser preferido; al sustituirlo se desmarca el anterior de forma transaccional y se impide la duplicidad con un índice filtrado.
- El detalle público y el administrativo de academia obtienen nombre, celular y correo por proyección de `ADMContacto`; no se copian ni se escriben esos datos en la academia.
- La migración EF reversible `AddPreferredAdministrativeContactProjectionRbo06` se aplicó exclusivamente en `chess_local`.

### 7. RBO-07 — Modelo de roles (100% — completado el 2026-11-11)

| Rol | Definición y alcance |
|---|---|
| **Administrador** | Dueño del sistema. Gestiona configuración global, usuarios, roles, catálogos, academias, cobros y torneos. Debe mantenerse al menos uno activo. |
| **General** | Rol automático de toda cuenta registrada. Acceso a FrontOffice, perfil, juego y recursos públicos/propios; no concede BackOffice global. |
| **Arquitecto** | Equipo desarrollador. Acceso a diagnósticos técnicos seguros en local, sin gestión de usuarios, roles, cobros ni secretos. |
| **Propietario de academia** | Necesario para administrar exclusivamente su academia, cursos, ofertas, aula e inscripciones; no es administrador global. |
| **Docente** | Necesario para operar sus clases, asistencia, tareas y evaluación dentro de su alcance. |
| **Estudiante** | Necesario para aula y contenido de las matrículas activas. |
| **Asistente operativo** | Opcional y recomendado sólo si habrá personal de soporte: lectura de usuarios/consultas y operación acotada, sin roles, secretos ni configuración global. |

`Player` se mantiene como capacidad interna de juego, no como rol de BackOffice visible. `DeveloperAdministrator` se consolidó en **Arquitecto**: no es asignable ni visible; las asignaciones históricas se normalizan a Arquitecto al emitir sesión, consultar roles o permisos, y quedan reemplazadas por Arquitecto en la siguiente actualización de roles.

- La matriz de servidor y la proyección React aplican el mismo mínimo privilegio: General/Alumno no reciben administración global; Docente opera sólo docencia/aula asignada; Propietario queda acotado a su academia; Asistente sólo consulta usuarios; Arquitecto sólo consulta diagnóstico técnico; Administrador conserva la administración global.
- La asignación y retiro de roles invalida sesiones y accesos realtime. Jugador y General se conservan como roles base y se mantiene la guarda del último Administrador activo.
- Se verificaron explícitamente las denegaciones de rutas globales y el acceso técnico de Arquitecto; no se introdujo migración ni cambio en legacy.

### 8. RBO-08 — Ocultar superficies técnicas (100% — completado el 2026-11-11)

- Se retiraron del árbol operativo y del enrutador React **Entidades**, **Operación técnica** y **Migración XML**. Ya no son accesibles como pantallas de BackOffice para ningún rol.
- Los diagnósticos que deben conservarse quedan únicamente como endpoints internos protegidos por la política técnica de Arquitecto/Administrador y se excluyen de API Explorer. No exponen XML legacy, SQL, secretos, cadenas de conexión, proveedor, nombres de migración ni estructura de tablas.
- Salud y esquema sólo entregan estados y conteos agregados. Auditoría, salud, backups y migraciones EF no se eliminaron: se mantienen fuera del menú funcional y no otorgan edición de infraestructura.

### 9. RBO-09 — SMTP administrable y seguro (0% → 100%)

1. Crear configuración local de correo: host, puerto, SSL/TLS, usuario, remitente, alias, habilitado y versión.
2. Contraseña/token sólo mediante campo de reemplazo; al leer se devuelve máscara y estado de “secreto configurado”. Nunca se muestra ni se exporta.
3. Guardar secreto con protección de datos local, no en XML, código fuente ni bitácora.
4. Añadir “Enviar correo de prueba” al correo indicado por el administrador, con rate limit, auditoría y mensajes sin secreto.
5. Separar configuración local de cualquier proveedor productivo; no copiar credenciales legacy.

### 10. RBO-10 — Cierre de calidad (10% → 100%)

- Pruebas de API, dominio y React para cada padre/hijo, estado activo, roles, torneo y contacto.
- Smoke local de creación de torneo → publicación → inscripción → operación → espectador.
- Smoke de SMTP contra configuración local y receptor explícito.
- Build Release, EF sin cambios pendientes y revisión visual de grillas, detalle, edición e imágenes.

## Hitos porcentuales

| Hito | Alcance | Avance estimado del plan |
|---|---|---:|
| H1 | Preflight y limpieza local segura | 15% |
| H2 | Jerarquías de Bots, Entrenar, Aprender y Tableros | 38% |
| H3 | Contacto global de academias, Desafíos en Consultas y simplificación de menú | 55% |
| H4 | Torneos BackOffice/FrontOffice completos | 82% |
| H5 | Roles consolidados, SMTP seguro y regresión | 100% |

