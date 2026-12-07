# G. Social, notificaciones y media - guía de desarrollo y QA

**Fuente funcional:** `INVENTARIO_FUNCIONAL_IMPLEMENTACION.md`  
**Corte:** 2026-11-09  
**Estado del grupo:** 100% de implementación local en sus cuatro capacidades.  
**Ámbito:** React, API ASP.NET Core, SignalR, outbox y `chess_local`. Legacy y sus bases son sólo lectura.

## Preparación común de QA

1. Usar al menos tres cuentas locales activas en perfiles de navegador separados: actor, destino y tercero no autorizado.
2. Para bloqueo, usar dos jugadores que tengan relación de bloqueo de desafío en uno o ambos sentidos.
3. Para media utilizar sólo imágenes/archivos sintéticos autorizados; no usar información personal ni adjuntos de producción.
4. Registrar solicitudes directas denegadas y reconexiones realtime, además de la prueba visual.

## Casos por funcionalidad

### FO-SOC-01 - Buscar candidatos de amistad (100%)

**Implementado:** búsqueda privada explícita de 2–80 caracteres, sin enumeración inicial ni exposición de correo/sesión. API paginada y acotada (5–20 resultados, 10 por defecto), ordenada y navegable desde perfil. Excluye actor, inactivos, amistades existentes y bloqueos de ambos sentidos; sólo proyecta nombre visible y avatar público.

**QA:** abrir perfil sin término y confirmar que no lista usuarios. Buscar texto de 1 carácter, vacío y más de 80: rechazar/validar. Buscar término válido y comprobar paginación, orden y sólo datos permitidos. Confirmar exclusión de usuario actual, cuenta inactiva, amistad existente y bloqueos en ambos sentidos. Manipular página/tamaño de consulta y validar límites seguros.

**Para cerrar 100%:** no requiere desarrollo local. Solicitudes mutuas, presencia, mensajería directa y administración social ampliada son funcionalidades independientes.

### FO-SOC-02 - Agregar/eliminar amistad (100%)

**Implementado:** amistad direccional privada compatible con legacy: alta sólo entre actor/destino activos, sin autoamistad, durable e idempotente ante concurrencia. Baja idempotente afecta sólo la lista del actor. API rechaza llamadas directas si uno bloqueó al otro; perfil actualiza lista/búsqueda mediante mensajes centrales.

**QA:** con dos cuentas activas agregar amistad y comprobar lista del actor; repetir solicitud/reintento y validar una sola relación. Eliminar y repetir baja: no debe fallar ni afectar relaciones del destino. Intentar autoamistad, destino inactivo y bloqueos en ambos sentidos: denegar. Usar petición API directa para confirmar que no se elude bloqueo desde UI.

**Para cerrar 100%:** no requiere desarrollo local para amistad direccional. Solicitudes mutuas, presencia y chat directo son capacidades sociales nuevas.

### FO-SOC-03 - Notificaciones privadas (100%)

**Implementado:** bandeja privada global en header autenticado con contador de no leídas, lista durable del destinatario, fecha/hora, diferenciación visual, marcado leído y destino seguro. Usa SignalR, evita reentregas duplicadas y recupera historial tras reconexión; servidor conserva outbox transaccional, propiedad y autorización.

**QA:** generar una acción que notifique a otra cuenta (matrícula, desafío o aula), comprobar contador/elemento realtime y navegar al destino. Marcar leído y validar contador/estado. Desconectar/reconectar receptor, generar notificación durante desconexión y comprobar recuperación una sola vez. Tercero intenta consultar/marcar notificación ajena: denegar. Probar destino eliminado/no autorizado y confirmar navegación segura.

**Para cerrar 100%:** no requiere desarrollo local de notificación in-app. Preferencias multicanal, correo/push y backplane multiinstancia son integraciones de proveedor/infraestructura.

### FO-MED-01 - Mostrar media gestionada (100%)

**Implementado:** avatar, logos y portadas usan almacenamiento local controlado: validación tipo/firma/tamaño, rate limit, rutas por propietario, reemplazo con limpieza y eliminación selectiva autorizada. Frontoffice/backoffice proyectan sólo patrones locales válidos; pagos y grabaciones ofrecen descarga privada autorizada.

**QA:** cargar avatar/logo/portada válida y comprobar proyección correcta en pantallas autorizadas. Intentar tipo no permitido, firma falsa, archivo excedido y exceso de solicitudes: rechazar sin reemplazar recurso previo. Reemplazar/eliminar y comprobar limpieza/persistencia. Probar URL histórica/externa manipulada: no debe proyectarse. Con tercero, intentar acceder a comprobante de pago/grabación privada: debe denegarse; usuario autorizado puede usar descarga temporal válida.

**Para cerrar 100%:** no requiere desarrollo local. CDN, almacenamiento externo y antimalware son evoluciones de infraestructura/proveedor independientes.

## Cierre del punto G

QA registra los cuatro IDs como **Aprobado**, **Fallido** o **Bloqueado** con evidencia saneada. El punto G queda cerrado localmente al aprobar privacidad de búsqueda, idempotencia/bloqueo de amistad, entrega/reconexión/propiedad de notificaciones y validación/autorización de media, sin enumeración de usuarios, acceso cruzado ni filtración de recursos privados.
