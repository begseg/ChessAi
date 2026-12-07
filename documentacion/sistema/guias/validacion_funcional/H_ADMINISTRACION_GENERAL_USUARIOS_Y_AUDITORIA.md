# H. Administración general, usuarios y auditoría - guía de desarrollo y QA

**Fuente funcional:** `INVENTARIO_FUNCIONAL_IMPLEMENTACION.md`  
**Corte:** 2026-11-09  
**Estado del grupo:** 100% de implementación local en sus seis capacidades.  
**Ámbito:** backoffice React, API ASP.NET Core y `chess_local`. Legacy y sus bases son sólo lectura.

## Preparación común de QA

1. Usar tres cuentas locales en sesiones de navegador aisladas: dos `Administrator` activos y una cuenta con otro rol (Player, Teacher o AcademyOwner).
2. Disponer de una cuenta de prueba adicional para consulta, cambio de rol y suspensión; no utilizar cuentas personales.
3. Registrar solicitudes directas a API con cuenta no administradora para comprobar que los permisos se cumplen en servidor, no sólo en el menú.
4. Generar operaciones administrativas de prueba identificables y verificar su correlación en auditoría, sin incluir contraseñas, tokens, correo ni datos sensibles en las evidencias.

## Casos por funcionalidad

### BO-ADM-01 - Resumen operativo (100%)

**Implementado:** `/admin/resumen` está limitado a `Administrator` y muestra usuarios activos/totales, partidas activas y desafíos pendientes no vencidos. Permite actualización manual, consulta de métricas por plantilla de ruta sin PII, filtros por método/estado/falla, paginación y alertas locales por respuestas 5xx o lentitud.

**QA:** iniciar como administrador, abrir el resumen y actualizarlo; contrastar los conteos con la actividad local creada para prueba. Aplicar los filtros de método, estado y falla, navegar páginas y verificar que las métricas se presenten por plantilla, sin identificadores de usuario ni consultas SQL. Generar una condición de prueba registrada como lenta o fallida y comprobar la alerta. Con una cuenta no administradora, intentar la ruta y su API: debe denegarse.

**Para cerrar 100%:** no requiere desarrollo local. Alertamiento externo, series históricas de producción y observabilidad de terceros pertenecen a infraestructura operativa independiente.

### BO-ADM-02 - Listar usuarios (100%)

**Implementado:** `/admin/usuarios` presenta grilla y detalle administrativo con búsqueda, filtros por rol/estado, ordenamiento, paginación procesada en servidor, total y exportación CSV UTF-8 del resultado filtrado con máximo de 1,000 filas bajo `SystemAdministration`.

**QA:** buscar cuentas de prueba por nombre, filtrar por cada rol y estado, cambiar orden y página, y comprobar total y resultados consistentes. Exportar un conjunto filtrado pequeño y revisar codificación UTF-8, encabezados, columnas permitidas y que no exceda el máximo. Solicitar manualmente un tamaño o página inválidos y confirmar validación. Repetir como no administrador: grilla, detalle y exportación deben denegarse.

**Para cerrar 100%:** no requiere desarrollo local de consulta/exportación protegida. Procesos masivos de producción o destinos externos son una operación independiente.

### BO-ADM-03 - Cambiar roles de usuario (100%)

**Implementado:** el detalle administrativo permite roles `Player`, `Teacher`, `AcademyOwner` y `Administrator`, con confirmación explícita. Conserva `Player`, impide autoedición y desprotección del último administrador activo, revoca sesiones/refresh y accesos realtime del afectado, y registra auditoría.

**QA:** con dos administradores activos, promover y degradar una cuenta de prueba y comprobar sus opciones de menú/rutas después de volver a iniciar sesión. Confirmar que sus sesiones previas dejan de funcionar y que se crea auditoría. Intentar quitar `Player`, cambiar el rol del administrador conectado y degradar al último administrador activo: todas deben denegarse. Probar la operación mediante API directa y validar que no se eluda la regla desde fuera de React.

**Para cerrar 100%:** no requiere desarrollo local. Doble aprobación humana o una matriz corporativa de privilegios requiere política operativa aprobada.

### BO-ADM-04 - Activar/desactivar usuario (100%)

**Implementado:** la suspensión exige motivo y admite fecha de reactivación opcional; conserva última causa/fecha, permite activación manual o automática, revoca refresh y conexiones realtime, y entrega notificación durable mediante outbox. El usuario no puede autoeditar su estado.

**QA:** suspender una cuenta de prueba con motivo; verificar que no puede acceder ni renovar sesión y que sus conexiones privadas se cierran. Confirmar motivo, fecha y auditoría desde el detalle. Reactivar manualmente y validar acceso posterior. Repetir con fecha futura/pasada según el flujo local y validar estado resultante. Intentar suspensión sin motivo, autoedición y llamada directa sin permiso: deben rechazarse. Revisar que el aviso se entregue sólo a su destinatario autorizado.

**Para cerrar 100%:** no requiere desarrollo local. Retención legal adicional de auditoría se gobierna como operación, no mediante una simulación de interfaz.

### BO-ADM-05 - Consultar auditoría (100%)

**Implementado:** `/admin/auditoria` ofrece consulta paginada de escrituras auditadas, búsqueda por usuario/ruta/correlación, filtros por método y estado, trazabilidad por correlationId y una vista separada de retención técnica; no expone payloads sensibles.

**QA:** ejecutar una modificación administrativa de prueba, copiar su correlationId si está disponible y encontrarla por correlación, ruta y actor. Probar filtros por método/estado y paginación. Revisar cada fila/detalle para asegurar que no aparezcan contraseñas, tokens, payloads ni datos personales innecesarios. Intentar acceder como AcademyOwner u otro rol: debe denegarse tanto en ruta como API. Probar filtros inválidos y confirmar respuesta segura.

**Para cerrar 100%:** no requiere desarrollo local de consulta segura. Retención legal, WORM y exportación a terceros son infraestructura y operación externa.

### BO-ADM-06 - Módulos configurables/low-code (100%)

**Implementado:** los catálogos tipados de bots, ejercicios, lecciones, estudios y torneos tienen relaciones padre→hijo, detalle completo, creación, edición, archivado reversible, validación de dominio y permisos administrativos. Los formularios validan FEN/PGN, jerarquías, fechas, cupos y variante; no interpretan ni ejecutan XML, SQL ni scripts dinámicos.

**QA:** como administrador, crear un registro de prueba de cada catálogo y sus hijos permitidos; abrir detalle, editar, archivar y restaurar, verificando los listados y el orden. Probar FEN/PGN, jerarquía, fecha, cupo o variante inválidos y confirmar rechazo claro sin persistencia parcial. Intentar archivar un padre con hijo activo si la dependencia lo impide. Enviar texto con apariencia de XML, SQL o script por los campos disponibles: debe tratarse como dato validado, nunca ejecutarse. Como rol no administrador, confirmar denegación de escritura.

**Para cerrar 100%:** no requiere desarrollo local del catálogo seguro. Cualquier tipo nuevo de contenido debe tener contrato y validación explícitos; no se habilitará un intérprete dinámico.

## Cierre del punto H

QA registra cada ID como **Aprobado**, **Fallido** o **Bloqueado** junto con evidencia saneada. El punto H queda cerrado localmente al aprobar la restricción de administrador en todas las APIs, la consistencia de grillas/exportación, las protecciones de último administrador y autoedición, la revocación efectiva tras cambios de rol/estado, la trazabilidad sin datos sensibles y la validación tipada sin ejecución de contenido dinámico.
