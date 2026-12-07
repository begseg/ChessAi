# F. Academia, matrícula, aula y aprendizaje - guía de desarrollo y QA

**Fuente funcional:** `INVENTARIO_FUNCIONAL_IMPLEMENTACION.md`  
**Corte:** 2026-11-09  
**Estado del grupo:** 100% de implementación local en sus trece capacidades.  
**Ámbito:** React, API ASP.NET Core, SignalR, workers y `chess_local`. Legacy y sus bases son sólo lectura.

## Preparación común de QA

1. Crear o usar en `chess_local` una academia activa, propietario, docente, alumno, curso, oferta gratuita, oferta manual, matrícula y sesiones de aula.
2. Probar en perfiles separados: visitante, alumno, docente, owner y administrador. Nunca reutilizar datos/credenciales legacy.
3. Para media/pagos/grabaciones usar únicamente archivos sintéticos de prueba, sin datos personales ni comprobantes reales.
4. Registrar rol, recurso, URL, estado previo/final, evidencia saneada y resultado por caso.

## Casos por funcionalidad

### FO-ACA-01 - Descubrir ofertas de academia (100%)

**Implementado:** directorio anónimo/paginado de academias activas, búsqueda por academia/descripción, filtro por curso/tema, opción sólo con cupos, orden por nombre u ofertas abiertas, contadores de ofertas/cupos, detalle público y enlaces a inscripción. Servidor excluye inactivas y ofertas cerradas, privadas, vencidas o llenas cuando aplica filtro.

**QA:** como visitante buscar academia, curso y tema; cambiar orden y filtro de cupos; validar paginación, contadores y detalle. Comprobar que academia inactiva, oferta privada/cerrada/vencida y llena no se exponen según el filtro. Abrir enlace de oferta disponible.

**Para cerrar 100%:** no requiere desarrollo local. Geolocalización, favoritos, reseñas y recomendaciones son capacidades futuras.

### FO-ACA-02 - Inscribirse a oferta gratuita (100%)

**Implementado:** matrícula autenticada, durable e idempotente de oferta pública gratuita. Valida academia/curso/oferta activos, vigencia, cupo y exclusión de propietario/docente; asigna rol estudiante, preserva acceso y notifica al propietario mediante outbox transaccional.

**QA:** alumno elegible se inscribe y recibe acceso posterior; repetir envío/recargar y validar una matrícula. Probar cupo lleno, oferta vencida/inactiva, propietario/docente y visitante: deben rechazarse. Confirmar rol estudiante y notificación de propietario.

**Para cerrar 100%:** no requiere desarrollo local. Pagos, reembolsos y suscripciones son flujos separados.

### FO-ACA-03 - Cancelar matrícula propia (100%)

**Implementado:** confirmación explícita, historial durable y política transaccional: sólo antes de iniciar, sin asistencias ni pago enviado/aprobado. Cancela intención local de suscripción sin proveedor, es idempotente y notifica al propietario por outbox.

**QA:** cancelar matrícula elegible y confirmar baja/historial/notificación. Repetir solicitud y validar idempotencia. Probar matrícula iniciada, con asistencia y con pago enviado/aprobado; deben bloquearse con motivo comprensible.

**Para cerrar 100%:** no requiere desarrollo local. Reembolsos/cancelación de proveedores reales son integraciones externas.

### FO-ACA-04 - Presentar pago manual (100%)

**Implementado:** `/pagos` recibe referencia manual, comprobante privado PDF/PNG/JPG hasta 5 MB y enlace HTTPS opcional. Archivo se almacena fuera de `wwwroot`, sólo alumno/revisor autorizado puede abrirlo. Incluye reenvío tras observación, revisión, activación y notificaciones.

**QA:** alumno presenta pago con cada formato permitido y referencia HTTPS; comprobar visibilidad privada. Probar tipo/extensión falsa, más de 5 MB y enlace no HTTPS: rechazar. Como revisor aprobar/observar, alumno reenviar y verificar activación/notificaciones. Tercero no autorizado no puede descargar comprobante.

**Para cerrar 100%:** no requiere desarrollo local. Pasarela, conciliación bancaria y reembolsos son integraciones posteriores.

### FO-ACA-05 - Ver pagos y suscripciones (100%)

**Implementado:** `/pagos` y `/suscripciones` muestran pagos manuales, adjuntos, observaciones, aprobaciones y suscripciones por matrícula. Estados cancelados quedan como historial sólo lectura; distingue intención local pendiente de proveedor y guía a gestión autorizada.

**QA:** con alumno revisar pagos en cada estado, adjunto/observación y suscripción pendiente/cancelada. Confirmar que historial cancelado no se edita y que sólo se ven matrículas propias. Con owner/admin validar únicamente datos de academia autorizada.

**Para cerrar 100%:** no requiere desarrollo local. Cobro recurrente, proveedor, crédito, reembolso y conciliación son integraciones externas.

### FO-AUL-01 - Ver mis aulas/sesiones (100%)

**Implementado:** alumno/docente ven sólo sesiones autorizadas, calendario cronológico con hora local y recordatorio local único 15 minutos antes. Backoffice detecta cruces dentro de oferta; servidor bloquea transaccionalmente solapamientos activos del mismo docente incluso entre ofertas con `409 classroom.schedule_conflict`.

**QA:** con alumno/docente validar sólo sesiones propias, orden y hora local. Probar recordatorio dentro de 15 minutos una sola vez. Como administrador intentar crear sesión solapada para mismo docente dentro y entre ofertas: debe devolver 409; crear no solapada debe funcionar.

**Para cerrar 100%:** sin brecha local. Push, calendario externo o correo son integraciones opcionales.

### FO-AUL-02 - Abrir/cerrar/participar en aula (100%)

**Implementado:** docente abre/cierra sus aulas; API conserva estado/notificaciones/control de acceso. Alumno activo registra ingreso/salida sólo con aula abierta. Ventana configurable: 15 min antes y hasta 15 min tras fin; llegada después de 15 min desde inicio se marca tardía; fuera de ventana devuelve 409.

**QA:** docente abre/cierra aula y alumno autorizado entra/sale. Probar antes/después de ventana, alumno sin matrícula y docente ajeno: denegar. Probar llegada tardía y validar etiqueta/registro. Confirmar notificaciones y que cerrar bloquea ingreso nuevo.

**Para cerrar 100%:** sin brecha local. Jitsi externo no condiciona acceso/asistencia local.

### FO-AUL-03 - Chat de aula (100%)

**Implementado:** chat de texto durable, idempotente y realtime para alumno/docente/backoffice autorizados; reconexión, rechazo de terceros, búsqueda por autor/contenido y términos bloqueados configurables. No admite adjuntos hasta contrato antimalware/retención aprobado.

**QA:** enviar/recibir mensajes entre roles autorizados, recargar/reconectar y validar historial sin duplicados. Buscar por autor/texto; enviar término bloqueado y validar política. Tercero no entra al chat. Intentar adjunto: debe no estar habilitado.

**Para cerrar 100%:** sin brecha local del chat de texto. Adjuntos son un alcance de seguridad independiente.

### FO-AUL-04 - Tablero colaborativo de aula (100%)

**Implementado:** docente/backoffice mueven/anotan estado FEN autoritativo; alumno revisa tablero autorizado; realtime y control de concurrencia. Exporta JSON pedagógico versionado con FEN, revisión/anotaciones, sin datos personales.

**QA:** con docente mover/anotar y comprobar actualización inmediata en alumno/backoffice. Provocar edición concurrente y validar revisión/conflicto seguro. Alumno intenta mover/anotar: debe denegarse. Exportar estado y comprobar FEN, revisión, anotaciones y ausencia de datos personales.

**Para cerrar 100%:** sin brecha local. Motor externo/análisis profundo no son parte de aula.

### FO-AUL-05 - Asistencia (100%)

**Implementado:** ingreso/salida protegidos de alumno; docente/backoffice registran/consultan. Reporte muestra registrados, presentes, tardíos/ausentes y exporta CSV con ingreso/salida y estado puntual/tardío/ausente.

**QA:** registrar asistentes puntuales/tardíos, salida y ausencia; validar totales/reporte. Descargar CSV, confirmar columnas/valores y sólo datos autorizados. Alumno no autorizado no registra asistencia ni consulta reporte global.

**Para cerrar 100%:** sin brecha local. Exportación usa datos autorizados del aula.

### FO-AUL-06 - Tareas y ejercicios de aula (100%)

**Implementado:** docente/backoffice crean ejercicios activos con instrucciones, puntaje, intentos, plazo y rúbrica hasta 10 criterios; servidor rechaza fechas presentes/pasadas. Alumno resuelve en tablero, reinicia/envía, recibe puntaje/feedback por criterio; vencimiento/límite/resolución se imponen en servidor. Outbox notifica y UI presenta plazo.

**QA:** crear tarea válida con rúbrica y plazo; intentar fecha presente/pasada y más de diez criterios: rechazar. Alumno resuelve, reinicia y envía; validar intento, puntaje/feedback, límite y vencimiento. Validar notificaciones, estado próximo/vigente/vencido y aislamiento entre alumnos.

**Para cerrar 100%:** sin brecha local de tarea texto/posición. Adjuntos requieren alcance seguro separado.

### FO-AUL-07 - Videollamada Jitsi (100%)

**Implementado:** sala embebida para alumno con asistencia activa, docente autorizado y backoffice; conserva ruta legacy por oferta/sesión. URL de servidor validada: HTTPS, host configurado, sin parámetros/credenciales y sesión coincidente; sólo aula abierta, con estado conexión/error y liberación de adaptador al cerrar.

**QA:** abrir aula en roles autorizados y comprobar sala/ruta. Probar alumno sin asistencia, docente ajeno, aula cerrada y URL inválida/manipulada: denegar. Cerrar aula/adaptador y confirmar liberación/estado. Verificar que URL no contiene credenciales ni parámetros inesperados.

**Para cerrar 100%:** sin brecha local. Moderación, ACL/proveedor y disponibilidad Jitsi son operación externa, no inventar JWT/secretos.

### FO-AUL-08 - Grabación/fragmentos de aula (100%)

**Implementado:** captura WebM real de pantalla/audio por operador autorizado con consentimiento, fragmentos ordenados/idempotentes, tamaño máximo, SHA-256, reintentos acotados, único capturador, cierre/aborto seguro y realtime. Sólo manifiesto íntegro permite descarga/previsualización temporal; retención local 30 días, worker de purga y auditoría de eliminación.

**QA:** docente/backoffice inicia captura aceptando permiso de navegador; comprobar único capturador. Generar varios fragmentos, reintentar uno y validar orden/checksum sin duplicado. Completar y abrir previsualización/descarga autorizada; abortar otra captura y confirmar que no es accesible. Tercero no descarga. Verificar auditoría/purga con datos de prueba controlados.

**Para cerrar 100%:** sin brecha local de captura. Política institucional/proveedor externo de conservación puede sustituir storage local posteriormente.

## Cierre del punto F

QA marca los trece IDs como **Aprobado**, **Fallido** o **Bloqueado** con evidencia saneada. El punto F queda cerrado localmente al aprobar descubrimiento, matrícula/cancelación, pagos manuales, sesiones, control de acceso, chat, tablero, asistencia, tareas, Jitsi y grabación sin cruces de rol, fuga de adjuntos/comprobantes, duplicidad transaccional ni acceso a legacy.
