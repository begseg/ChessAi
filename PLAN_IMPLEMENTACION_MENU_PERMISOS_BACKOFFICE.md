# Plan de implementación — Menú y permisos BackOffice legacy

**Fecha de corte:** 2026-11-10  
**Ámbito:** paridad de navegación y autorización del BackOffice. No mide el avance global de ChessAI ni sustituye `INVENTARIO_BACKOFFICE_PERMISOS_IMPLEMENTACION.md`, que mide las reglas de acceso ya implementadas.  
**Fuente:** `D:\EVOLVER\chess.desa.evolverapps.com\Environments\Chess\Menu\MenuStruct.xml`, tablas XML legacy en modo solo lectura y rutas actuales de ChessAI.  
**Exclusión acordada:** los seis elementos placeholder de **Reportes** quedan fuera de este plan. No se crearán menús ni pantallas vacías para ellos.

## Línea base

**Avance actual: 95% (recalibrado).**

La cifra histórica de 99% no era consistente con los puntos abiertos en ese corte. La métrica actual usa el promedio simple de los 17 estados de esta misma tabla (94.7%, redondeado); no representa una regresión de código.

El porcentaje pondera únicamente que una opción legacy tenga: ruta visible en el árbol correcto, pantalla o grilla funcional, hijos navegables cuando legacy los declara y autorización de lectura/escritura/operación aplicada también en API. Una ruta existente fuera del grupo legacy o una pantalla que mezcle padre e hijo no equivale a paridad completa.

## Inventario y plan

| Código | Grupo / función legacy | Avance | Ya existe | Falta para 100% |
|---|---|---:|---|---|
| MEN-01 | Árbol de menú central | 100% | Registro único con `id`, padre, orden, ruta, capacidad y modo de acceso; sidebar derivado del árbol, con ramas Catálogos → Tableros → hijos y poda de nodos no autorizados. | Completado. Los permisos granulares de acción continúan en MEN-16. |
| MEN-02 | Inicio y Operaciones | 100% | Rama **Operaciones → Mis cursos / Academias / Cobranzas / Aula virtual / Torneos / Desafíos**. Mis cursos es un recorrido personal autenticado que sólo consulta las matrículas activas del usuario y enlaza al aula/contenido existente; no expone altas ni gestión de academias. Academias y Torneos permanecen como operaciones separadas y protegidas por capacidad; Volver al sitio se conserva como salida global del BackOffice. | Completado. La referencia legacy `ACACursoOfertadoView`, `ACAAcademia` y `TORTorneo` permanece sólo lectura. |
| MEN-03 | Catálogos → Configuración de juego | 100% | Rama **Catálogos → Configuración de juego → Posiciones / Modalidades / Variantes**. Posiciones conserva el catálogo legado `FENPosicion` como metadatos Top/Bottom, sin inventar un FEN que legacy no almacena; el FEN personalizado sigue en Handicap/torneos. Modalidades muestra sus Ritmos hijos en un recorrido padre→hijo; cada ritmo se administra como minutos+incremento. Variantes sólo admite reglas que el motor servidor implementa y la proyección pública omite las archivadas. | Completado. Los ritmos requieren padre activo; una modalidad no se archiva mientras tenga ritmos activos, y los datos semilla se aplican por migración EF sólo a `chess_local`. |
| MEN-04 | Catálogos → Bots | 100% | Rama **Catálogos → Bots → Categorías / Bots**. Categorías mantiene código, nombre, descripción, imagen, orden y estado; su detalle separa los Bots hijos. La ruta Bots conserva categoría padre, código, nombre, descripción, imagen, dificultad, Elo, configuración de motor, tiempos de espera y estado, con grilla, detalle y edición separados. | Completado. Rutas y API requieren Administración global; no se publica un bot o categoría inactivos para práctica. |
| MEN-05 | Catálogos → Datos → Países | 100% | Ruta **Catálogos → Datos → Países**, grilla filtrable/paginada, detalle separado, alta y edición, estado, código inmutable, bandera administrada en almacenamiento local y contador de academias relacionadas. La API aplica administración global y las banderas sólo admiten PNG/JPEG/WebP validados bajo `/uploads/countries/{id}`. | Completado. Legacy `Pais.xml` se conserva estrictamente como fuente de consulta. |
| MEN-06 | Catálogos → Tableros | 100% | Rutas y grillas separadas para Tableros, Colecciones, Piezas/colores y Bordes. Las Colecciones muestran sus Variantes y cada Variante sus recursos de pieza; Piezas expone directamente los recursos concretos con su Colección y Variante padre. La API aplica administración global y la proyección pública sólo incluye temas, colecciones, variantes y recursos cuyos ancestros estén activos. | Completado. El catálogo genérico `GENPieza` de legacy se representa de forma segura por las piezas canónicas del motor; se administra su imagen/color por colección y variante, sin permitir piezas arbitrarias incompatibles con las reglas. |
| MEN-07 | Catálogos → Entrenar | 100% | Rama **Entrenar → Temas / Ejercicios / Configuración de batallas**. Los Temas exponen exclusivamente sus Ejercicios hijos; la ruta directa de Ejercicios conserva y muestra el Tema padre. Tema y Ejercicio incluyen código, nombre, descripción, orden, icono/PGN/FEN/configuración, estado y flujos separados de grilla, detalle y edición. Battle Rush conserva su configuración única versionada y la operación de batallas en una pantalla distinta. Rutas y API requieren Administración global; la API protege padre activo, archivado reversible y edición/lectura administrativa. | Completado. La referencia legacy `EJETema`, `EJEEjercicio` y `BTLConfiguracion` se mantiene sólo lectura. |
| MEN-08 | Catálogos → Aprender | 100% | Rama **Aprender → Categorías / Lecciones**. Las Categorías muestran exclusivamente sus Lecciones hijas; la ruta directa de Lecciones conserva y muestra su Categoría padre. Categorías incluyen código, nombre, descripción, orden, ícono, audio y estado; Lecciones incluyen código, nombre, descripción, categoría, FEN, máximo de movimientos y estado, en grilla, detalle y edición separados. Rutas y API aplican Administración global, validación de FEN, padre activo y archivado reversible. | Completado. La referencia legacy `LECCategoria` y `LECLeccion` se mantiene sólo lectura. |
| MEN-09 | Catálogos → Mensajes | 100% | Rama **Configuración de mensajes → Anuncios / Transmisiones**, con grillas, búsqueda, detalle separado, alta/edición, estado, vigencia e imagen administrada localmente. Los anuncios conservan título, descripción corta, descripción e inicio/fin de `GENAnuncio`; las transmisiones conservan título, descripción, vínculo, inicio e imagen de `GENTransmision`, con fin opcional moderno. API pública sólo proyecta registros activos dentro de su vigencia. | Completado. |
| MEN-10 | Catálogos → Administración → Contactos | 100% | Rama **Administración → Contactos**, grilla, búsqueda, detalle y alta/edición con Nombre, Apellidos, Celular, Correo y Situación de `ADMContacto`. El acceso queda limitado a Administración global; no hay proyección pública de datos personales. | Completado. |
| MEN-11 | Consultas | 100% | **Consultas → Inscripciones / Cobranzas / Partidas / Estudios**. Inscripciones tiene grilla, filtros, paginación y detalle separado de sólo lectura con el hijo Cobranzas; Cobranzas usa el mismo catálogo de pagos y suscripciones en modo exclusivo de consulta. Partidas y Estudios mantienen sus rutas administrativas existentes. | Completado. La operación de cobros continúa separada en Operaciones → Cobranzas; no se habilitan escrituras desde Consultas. |
| MEN-12 | Configuración técnica de aplicación | 100% | **Técnico → Configuración técnica → Entidades / Aplicación**. Entidades ofrece un catálogo limitado de módulos y sus recorridos autorizados; Aplicación expone entorno, versión y runtime sanitizados. La operación técnica existente mantiene salud, esquema, outbox, métricas y recuperación en sólo lectura. | Completado. No se replica el navegador genérico de tablas ni el editor de ambiente legacy: no se exponen SQL, XML, conexiones, secretos, rutas físicas o cambios arbitrarios de esquema. |
| MEN-13 | Seguridad → Usuarios | 100% | Grilla y detalle respetan los campos seguros de `XTUsuarios`: nombre, correo, estado, registro y roles; búsqueda, filtros, paginación y exportación. `users_select` queda como política explícita de lectura para Administrador/Asistente operativo; cambios de estado y roles se mantienen en política exclusiva de Administrador y la UI de consulta no presenta acciones de escritura. | Completado. El mantenimiento independiente de Roles y Accesos pertenece a MEN-14/MEN-15. |
| MEN-14 | Seguridad → Roles | 100% | Catálogo propio de roles del sistema, grilla, detalle separado, usuarios miembros y accesos efectivos. Permite asignar/retirar roles no base; los roles base y los códigos de políticas quedan protegidos. Cada cambio reaprovecha la revocación de sesión/realtime y auditoría de identidad. | Completado. La edición granular de permisos y visibilidad de opciones continúa en MEN-15. |
| MEN-15 | Seguridad → Accesos y Accesos de menú | 10% | Matriz de código por recurso/acción. | Administración de permisos, asignación Rol → Permiso y visibilidad de opción de menú; migrar de roles amplios a derechos consultables. |
| MEN-16 | Permisos por acción y por hijo | 100% | Matriz explícita por recurso/acción, snapshot autorizado, alcance de academia/docente y proyección de acciones de Academia en grilla/detalle. El servidor sigue siendo autoritativo y la UI oculta controles que no pueden ejecutarse. | Completado. La administración editable de permisos y asignaciones corresponde a MEN-15. |
| MEN-17 | Validación de navegación y autorización | 100% | Matriz automatizada de menú y roles (jugador, propietario, asistente, Admin Dev, Arquitecto y administrador), guardas de rutas React y políticas HTTP administrativas. Cubre hijos técnicos, consultas de inscripción/cobranza de sólo lectura, aislamiento de operaciones y rutas API directas. | Completado. Los resultados comprueban autorización técnica, lectura global, rechazo de roles no autorizados y ausencia de acciones de escritura en consultas. |

## Orden de ejecución

1. **MEN-01 y MEN-16:** registro de navegación y derechos por acción. Es la base para no volver a mezclar pantallas, hijos y permisos.
2. **MEN-13 a MEN-15:** Seguridad: Usuarios, Roles y Accesos. El menú debe derivarse de permisos efectivos, no sólo de nombres de roles.
3. **MEN-03 (completado):** configuración de juego con Posiciones Top/Bottom, Modalidades → Ritmos y Variantes respaldadas por el motor.
4. **MEN-04 (completado):** la jerarquía **Bots → Categorías / Bots** y sus permisos explícitos ya está disponible.
5. **MEN-11 (completado):** Consultas, incluyendo Inscripciones y sus relaciones de sólo lectura.
6. **MEN-12 y MEN-17 (completados):** configuración segura y batería de autorización/navegación.

## Criterios de terminado

Un punto llega a 100% cuando:

- su opción aparece únicamente al rol con permiso efectivo;
- la ruta directa aplica la misma autorización en API;
- las pantallas de consulta no exponen crear/editar/eliminar si sólo corresponde lectura;
- las entidades padre muestran a sus hijos en recorrido separado y consistente;
- grilla, detalle, edición e imágenes respetan la distribución administrativa definida;
- cuenta con prueba focalizada de rol, acción permitida y acción denegada.

## Nota sobre permisos legacy

El XML de menú declara explícitamente `entities_select`, `users_select`, `roles_select` y `access_select`. Las tablas principales revisadas se identifican como transaccionales, mientras que varios enlaces hijos restringen sus acciones; por ejemplo, Inscripción → Cobranzas y Estudio → Capítulos son de consulta en el vínculo. La asignación efectiva por usuario debe validarse en ejecución con cuentas legacy autorizadas, sin modificar legacy.
