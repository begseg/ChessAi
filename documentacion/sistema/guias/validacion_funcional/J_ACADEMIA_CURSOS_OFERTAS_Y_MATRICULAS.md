# J. Academia, cursos, ofertas y matrículas - guía de desarrollo y QA

**Fuente funcional:** `INVENTARIO_FUNCIONAL_IMPLEMENTACION.md`  
**Corte:** 2026-11-09  
**Estado del grupo:** 100% de implementación local en sus seis capacidades.  
**Ámbito:** backoffice React, API ASP.NET Core y `chess_local`. Legacy y sus bases son sólo lectura.

## Preparación común de QA

1. Usar cuatro cuentas locales aisladas: `Administrator`, `AcademyOwner` de la academia A, `AcademyOwner` de la academia B y alumno/Player.
2. Crear datos sintéticos siguiendo la jerarquía Academia → Curso → Oferta → Matrícula → Sesión/Aula. No usar información personal, cuentas bancarias reales ni comprobantes de producción.
3. Mantener dos sesiones del propietario A para validar edición optimista y, cuando corresponda, dos solicitudes simultáneas para comprobar idempotencia/cupo.
4. Para pagos, usar exclusivamente referencias y comprobantes locales sintéticos. No configurar ni invocar pasarelas, webhooks, bancos o cobros reales.

## Casos por funcionalidad

### BO-ACA-01 - Crear/editar academia (100%)

**Implementado:** `/admin/academias` gestiona perfil institucional con país, contacto, web validada, teléfonos, datos de cuenta cifrados, logo/portada locales, detalle y cursos hijos. Administrador y propietario sólo operan recursos autorizados; edición/publicación tiene revisión optimista. La academia puede publicarse o retirarse sin borrar datos/cursos, y la media local se valida por firma, tipo y tamaño, con reemplazo/eliminación controlados.

**QA:** como propietario A crear academia con todos los campos válidos, logo y portada sintéticos; confirmar detalle, persistencia y visibilidad según estado publicado. Probar país/web/teléfono inválidos, imagen de firma o tipo falsos y exceso de tamaño: deben rechazarse sin perder la versión anterior. En dos sesiones editar el mismo perfil y comprobar conflicto optimista controlado. Publicar, retirar y volver a publicar, verificando que no borra cursos/datos. El propietario B y un Player deben ser denegados al consultar o mutar recursos de A. Reemplazar y eliminar media, validando limpieza sólo de archivos administrados sin referencias.

**Para cerrar 100%:** no requiere desarrollo local. CDN, almacenamiento externo, antimalware y aprobación editorial humana son infraestructura/política externa.

### BO-ACA-02 - Crear/editar cursos (100%)

**Implementado:** desde el contexto de academia, `/admin/aula-virtual` administra Academia → Curso con código único por academia, descripción y árbol inicial módulo → categoría → actividad → hoja. Se publica o retira el curso sin eliminar su contenido; su estado condiciona ofertas públicas, y los permisos se validan por propietario/recurso.

**QA:** crear curso válido bajo academia A, con código único, y comprobar el árbol inicial. Intentar repetir código en la misma academia: debe rechazarse; el mismo código en academia B sigue la regla definida por ámbito. Editar datos, publicar, retirar y comprobar efecto sobre catálogo/ofertas sin pérdida de contenido. Probar curso bajo academia ajena mediante URL o API directa: debe denegarse. Crear una oferta para curso retirado e intentar exponerla públicamente: debe quedar bloqueada hasta reactivar curso y academia.

**Para cerrar 100%:** no requiere desarrollo local del ciclo de curso. Prerrequisitos, especialidades, turnos e importaciones masivas requieren contrato funcional específico.

### BO-ACA-03 - Crear/publicar ofertas (100%)

**Implementado:** una oferta se vincula a curso y docente autorizado, con fechas, horario, sesiones, cupo limitado o ilimitado, precio gratuito/manual o suscripción recurrente. Su publicación pública depende de academia/curso activos y vigencia. El backoffice permite publicar, retirar, cerrar, cancelar o reabrir; cerrar/cancelar bloquea matrículas y nuevas sesiones, preservando historial.

**QA:** crear oferta válida para curso activo, con docente autorizado y cupo limitado; publicar y comprobar visibilidad. Probar fecha inválida, docente no autorizado, cupo no válido y publicación de academia/curso inactivo: deben rechazarse. Crear oferta de cupo ilimitado y verificar comportamiento sin decremento artificial. Cerrar, cancelar y reabrir: verificar catálogo, bloqueo de nueva matrícula/sesión e historial intacto. Tras matrícula o aula existente, intentar modificar campos protegidos y comprobar la restricción. Propietario B no debe administrar ofertas de A.

**Para cerrar 100%:** no requiere desarrollo local. Impuestos, aprobación editorial o publicación programada son políticas de producto/operación independientes.

### BO-ACA-04 - Gestionar matrículas (100%)

**Implementado:** la matrícula tiene alta idempotente, listado paginado, cupo transaccional, estados `Pending`, `Active`, `Suspended`, `Completed` y `Cancelled`, sesiones disponibles, pago pendiente protegido, acciones administrativas y exportación CSV. Suspender/reactivar/finalizar/cancelar conservan auditoría; la cancelación libera cupo cuando corresponde.

**QA:** matricular el mismo alumno dos veces mediante reintento y confirmar una sola matrícula. Con cupo 1, ejecutar dos solicitudes de alumnos diferentes en paralelo y comprobar máximo una matrícula activa. Recorrer estados permitidos: pendiente → activa → suspendida/reactivada → completada o cancelada; validar transiciones denegadas. Cancelar y comprobar liberación de cupo, auditoría y listado. Intentar activar acceso/sesión para matrícula pendiente de pago manual: debe bloquearse. Exportar un conjunto filtrado y comprobar CSV, aislamiento por academia y paginación. Propietario B no puede ver/alterar matrículas de A.

**Para cerrar 100%:** no requiere desarrollo local. Becas, descuentos, facturación y reglas de reembolso son productos financieros independientes.

### BO-ACA-05 - Revisar pagos manuales (100%)

**Implementado:** `/admin/pagos` lista pagos aislados por academia/rol, con búsqueda, filtros, paginación, detalle, comprobante local privado autorizado y referencia segura. Aprobar/rechazar exige observación y es idempotente; aprobar activa matrícula en una transacción, entrega notificación/outbox, conserva revisor/fecha y permite exportación CSV filtrada.

**QA:** crear pago manual sintético ligado a matrícula pendiente. Como propietario A, buscarlo, abrir detalle y descargar comprobante sólo si está autorizado. Aprobar con observación válida y verificar matrícula activa, cupo, revisor, fecha, auditoría y notificación. Reintentar aprobación y confirmar que no duplica transiciones/avisos. Rechazar otro pago con observación obligatoria y validar estado y bloqueo de matrícula. Intentar aprobar con observación vacía, comprobante ajeno o como propietario B/Player: debe denegarse. Exportar resultado filtrado y validar datos permitidos/aislamiento.

**Para cerrar 100%:** no requiere desarrollo local del ciclo manual. Pasarela, webhook firmado, conciliación bancaria, reembolsos y segregación financiera formal requieren proveedor y contrato aprobados.

### BO-ACA-06 - Gestionar suscripciones (100%)

**Implementado:** las ofertas recurrentes generan suscripción durable `PendingProvider`, con búsqueda, filtros, paginación, detalle de monto/periodicidad/estado y exportación aislada por academia/rol. La cancelación local transaccional exige motivo; cancela matrícula pendiente, libera cupo, registra actor/fecha/motivo, notifica con outbox y audita la operación.

**QA:** crear oferta recurrente y alta de suscripción local; comprobar detalle, estado `PendingProvider` y matrícula asociada. Buscar, filtrar, paginar y exportar como propietario A; propietario B no debe ver registros de A. Cancelar con motivo válido y comprobar en una misma verificación cancelación de suscripción, cancelación de matrícula pendiente, liberación de cupo, actor/fecha/motivo, auditoría y notificación. Reintentar cancelación y confirmar idempotencia. Intentar cancelar sin motivo o una suscripción ajena: debe rechazarse.

**Para cerrar 100%:** no requiere desarrollo local segura. Proveedor, renovaciones/cancelaciones externas, cobros, webhooks, créditos, facturación y reembolsos requieren sandbox, contratos y aprobación financiera.

## Cierre del punto J

QA registra cada ID como **Aprobado**, **Fallido** o **Bloqueado** con evidencia saneada. El punto J queda cerrado localmente al aprobar autorización por academia/rol, la jerarquía completa, publicación/retirada sin pérdida, controles de concurrencia/idempotencia/cupo, transiciones de matrícula y la trazabilidad transaccional de pagos manuales y cancelaciones de suscripción, sin invocar proveedores externos.
