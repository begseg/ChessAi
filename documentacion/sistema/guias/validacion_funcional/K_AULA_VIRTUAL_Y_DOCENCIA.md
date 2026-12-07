# K. Aula virtual y docencia - guía de desarrollo y QA

**Fuente funcional:** `INVENTARIO_FUNCIONAL_IMPLEMENTACION.md`  
**Corte:** 2026-11-09  
**Estado del grupo:** 90% de implementación local: BO-AUL-01 a BO-AUL-05 están al 100%; BO-AUL-06 permanece en 40%.  
**Ámbito:** backoffice/frontoffice React, API ASP.NET Core, SignalR, outbox y `chess_local`. Legacy y sus bases son sólo lectura.

## Preparación común de QA

1. Crear academia, curso, oferta publicada y matrículas activas sintéticas. Usar cuentas aisladas para `Administrator`, `AcademyOwner`/docente, alumno matriculado y tercero sin matrícula.
2. Tener al menos dos ofertas/docentes cuando se pruebe conflicto de agenda, y dos sesiones de navegador para concurrencia de asistencia, pizarra o revisión.
3. Usar material de prueba no personal: PDF/PNG/JPG/WebP de hasta 5 MB, posiciones FEN y ejercicios autorizados.
4. No usar tenant Jitsi productivo, grabación real, almacenamiento externo, correo/push ni datos de producción. Las pruebas se limitan al comportamiento local implementado.

## Casos por funcionalidad

### BO-AUL-01 - Programar sesiones de aula (100%)

**Implementado:** `/admin/aula-virtual` programa sesiones por oferta, individuales o recurrentes de 2 a 52 sesiones, con intervalo y vigencia validados. Detecta conflictos transaccionales del docente, muestra calendario paginado/seleccionable y zona horaria del navegador, aviso de inicio próximo, exportación iCalendar y ciclo idempotente abrir/cerrar/cancelar con auditoría y outbox.

**QA:** crear sesión individual válida y revisar calendario, zona horaria e iCalendar. Crear serie recurrente dentro de 2–52 sesiones y probar límites inferior/superior e intervalo inválido. Intentar programar fuera de vigencia de la oferta o solapada para el mismo docente desde dos sesiones: debe rechazarse de forma consistente. Abrir, reintentar abrir, cerrar y cancelar; confirmar idempotencia, estado final, auditoría y notificación. Comprobar que alumno matriculado visualiza sólo sus sesiones y tercero no accede. Probar aviso de inicio próximo ajustando datos de prueba.

**Para cerrar 100%:** no requiere desarrollo local. Sincronización bidireccional con calendarios, recordatorios externos y feriados requieren proveedores/contratos/políticas aprobados.

### BO-AUL-02 - Gestionar asistentes (100%)

**Implementado:** el aula lista alumnos autorizados por matrícula activa, permite marcar asistencia de forma idempotente, consume sesiones transaccionalmente, muestra puntualidad/tardanza y entrega reporte CSV.

**QA:** abrir sesión y comprobar que sólo alumnos con matrícula activa aparecen. Marcar presente, repetir la acción/reintentar y verificar una sola asistencia/consumo. Marcar tardanza o ausencia según controles disponibles y revisar indicador. Con dos sesiones concurrentes, intentar registrar el mismo alumno y confirmar consistencia. Exportar CSV y revisar alcance, filas y datos permitidos. Suspender/cancelar matrícula y confirmar exclusión. Docente/propietario autorizado opera; alumno y tercero no pueden alterar asistencia.

**Para cerrar 100%:** no requiere desarrollo local.

### BO-AUL-03 - Gestionar chat y pizarra (100%)

**Implementado:** aula dispone de historial aislado, realtime por recurso, moderación configurable, retención local de 30 días, búsqueda y CSV del chat. Permite adjuntos privados PDF/PNG/JPG/WebP hasta 5 MB, tablero con motor, anotaciones concurrentes y exportación de posición/anotaciones.

**QA:** como docente y alumno matriculado enviar mensajes y comprobar entrega realtime sólo dentro de la sesión; tercero no puede leer ni publicar. Buscar historial y exportar CSV verificando aislamiento. Activar/desactivar moderación y comprobar que las restricciones se aplican en servidor. Cargar adjunto válido y luego tipo/firma/tamaño inválido: el segundo debe rechazarse. Con dos sesiones editar anotaciones simultáneamente, comprobar estado coherente y exportar posición/anotaciones. Forzar datos de prueba con antigüedad para verificar retención local sin afectar mensajes vigentes.

**Para cerrar 100%:** no requiere desarrollo local.

### BO-AUL-04 - Crear tareas y revisar intentos (100%)

**Implementado:** docente/propietario crea tareas de ajedrez con instrucciones, material privado de aula, plazo y límite de intentos. El alumno conserva progreso de tablero; la revisión admite rúbricas, concurrencia, retroalimentación, notificación y calificación agregada por tarea.

**QA:** crear tarea con plazo/límite válidos y material privado; confirmar visibilidad sólo para matrículas autorizadas. Como alumno iniciar/guardar/enviar intentos hasta el límite y validar bloqueo del excedente o fuera de plazo. Como docente abrir dos sesiones de revisión sobre el mismo intento y comprobar manejo seguro de concurrencia. Asignar rúbrica y feedback, revisar nota agregada y notificación al alumno. Tercero sin matrícula no puede consultar material, intento ni evaluación. Probar adjunto/material no permitido y campos incompletos: deben rechazarse.

**Para cerrar 100%:** no requiere desarrollo local.

### BO-AUL-05 - Configurar/acceder a videollamada (100%)

**Implementado:** cada sesión abierta expone sala HTTPS determinística sólo al actor autorizado por la ruta de aula. La integración Jitsi local usa nombre del actor, inicia con audio/cámara silenciados, permite micrófono/cámara/pantalla, apertura externa, estado de conexión y cierre limpio. La URL acepta únicamente dominio/patrón configurados, nunca enlaces arbitrarios.

**QA:** abrir sesión como docente y alumno matriculado, obtener sala y confirmar que su URL usa HTTPS, patrón configurado e identidad esperada. Intentar obtener sala antes de abrir, tras cerrar/cancelar o como tercero: debe denegarse. Verificar inicio silenciado, controles permitidos, apertura externa y limpieza del adaptador al salir. Probar URL/configuración manipulada hacia dominio ajeno y confirmar rechazo. Registrar que no se evalúa ACL/JWT centralizado de Jitsi como funcionalidad local.

**Para cerrar 100%:** no requiere desarrollo local de acceso. ACL/JWT, moderación centralizada y tenant Jitsi productivo son configuración externa que exige contrato aprobado.

### BO-AUL-06 - Gestionar grabaciones (40%)

**Implementado:** el sistema local permite iniciar, fragmentar, completar, abortar y consultar artefactos de grabación asociados al aula; conserva el ciclo de estado local para operación y auditoría.

**QA:** crear una sesión de prueba, iniciar artefacto, registrar fragmento, completar y consultar el estado/historial. Repetir llamadas críticas y comprobar transiciones/idempotencia; iniciar y abortar otro artefacto y validar que no aparece como completado. Tercero no autorizado no debe consultar ni modificar registros. Registrar evidencia sólo de metadatos y estados locales, no de audio/video real.

**Para cerrar 100%:** falta captura real, almacenamiento seguro, reproductor, descarga autorizada y política de retención legal. QA no debe aprobar esta capacidad como grabación de videollamada real hasta contar con proveedor/infraestructura aprobados y pruebas de autorización/retención.

## Cierre del punto K

QA registra cada ID como **Aprobado**, **Fallido** o **Bloqueado** con evidencia saneada. BO-AUL-01 a BO-AUL-05 pueden cerrarse localmente tras aprobar autorización por matrícula/recurso, agenda sin conflictos, idempotencia, realtime aislado, tareas y acceso seguro a sala. El punto K completo permanece **abierto en 90%** hasta implementar y validar BO-AUL-06 con captura, almacenamiento, reproducción, descarga y retención autorizados.
