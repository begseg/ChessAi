# A. Identidad, sesión y perfil - guía de desarrollo y QA

**Fuente funcional:** `INVENTARIO_FUNCIONAL_IMPLEMENTACION.md`  
**Corte:** 2026-11-09  
**Ámbito:** React, API ASP.NET Core y `chess_local`. Legacy y sus bases son estrictamente de solo lectura.

## Uso de este archivo

Esta guía registra para cada capacidad del punto A: lo implementado, el recorrido que QA debe ejecutar, el resultado esperado y la condición que falta para cerrar el ítem al 100% local. Un 100% significa flujo local completo y verificable; no declara paridad legacy, aprobación de negocio ni salida a producción.

## Preparación común de QA

1. Levantar el sistema local y abrir `http://localhost:5080`.
2. Trabajar únicamente sobre `chess_local`; no modificar legacy.
3. Usar un correo de QA propio para confirmación y recuperación. SMTP y sus credenciales viven sólo en user-secrets: nunca incluir secretos, enlaces con token, cookies ni contraseñas en capturas o tickets.
4. Para validar roles usar las cuentas locales `qa-player`, `qa-student`, `qa-teacher`, `qa-owner` y `qa-admin` si el seeder está activo. La contraseña debe solicitarse al equipo local; no se documenta aquí.
5. Por caso, QA registra navegador, usuario de prueba, pasos, resultado, evidencia saneada y defecto si corresponde.

## Casos por funcionalidad

### FO-ID-01 - Registrar un usuario (94%)

**Implementado:** `/registro` solicita nombre visible, correo, nombre de usuario, contraseña y aceptación de términos. El servidor normaliza y garantiza unicidad de correo/usuario sin distinguir mayúsculas, almacena contraseña como hash e inicia JWT con refresh HttpOnly. Existe workflow de confirmación de correo con token aleatorio de un uso, hash persistido, vencimiento de 30 minutos, reenvío neutro, SMTP con user-secrets y migración EF `AddEmailVerificationWorkflow` aplicada sólo a `chess_local`.

**QA:**

1. Enviar el registro sin aceptar términos: debe bloquearse sin crear cuenta.
2. Registrar una cuenta nueva con correo de QA, usuario único y contraseña válida; confirmar sesión iniciada y menú de usuario.
3. Reintentar con el mismo correo y con el mismo usuario variando sólo mayúsculas: ambos deben rechazarse.
4. Abrir el correo de confirmación, usar el enlace y solicitar un reenvío; el enlace anterior debe dejar de funcionar.

**Para cerrar 100%:** conectar la pantalla React de confirmación/reenvío al flujo visible, aprobar E2E registro -> correo -> confirmación y publicar el texto/versionado legal definitivo.

### FO-ID-02 - Iniciar sesión con correo y contraseña (100%)

**Implementado:** `/login` valida credenciales en servidor, entrega una respuesta segura que no revela el dato incorrecto, limita intentos por IP/cuenta, emite JWT/refresh HttpOnly, restaura sesión y redirige por rol. Hay pruebas API y E2E de rechazo e ingreso válido.

**QA:**

1. Probar correo válido con contraseña errónea: respuesta genérica, sin revelar si existe la cuenta.
2. Ingresar credenciales correctas y confirmar acceso a `/inicio`.
3. Recargar la página: la sesión debe restaurarse.
4. Repetir con otro rol y verificar opciones correspondientes.

**Para cerrar 100%:** no requiere desarrollo local. QA debe aprobar el recorrido anterior. MFA es una ampliación futura, no un pendiente de este ítem.

### FO-ID-03 - Iniciar sesión con Google/OIDC (100%)

**Implementado:** botones Google en `/login` y `/registro`, challenge/callback OIDC con scopes `openid email profile`, Client ID/secret en user-secrets, validación de correo verificado, creación segura con consentimiento o ingreso a cuenta ya asociada, y emisión de JWT/refresh propios.

**QA:**

1. Seleccionar ingreso Google desde `/login`.
2. Autorizar con una cuenta Google de QA de correo verificado.
3. Confirmar retorno a ChessFace, sesión activa y perfil esperado.
4. Repetir con la misma cuenta: no debe duplicar usuario.
5. Cancelar en Google: no debe quedar sesión parcial.

**Cierre:** el usuario confirmó el 2026-12-07 la autorización interactiva y el retorno correcto con una cuenta autorizada. Mantener esta validación al cambiar credenciales, redirect URI o proveedor; no automatizar ni usar cuentas de terceros sin autorización.

### FO-ID-04 - Cerrar sesión (100%)

**Implementado:** la opción del menú global revoca la familia refresh actual, borra cookie HttpOnly, limpia estado React, redirige a inicio y no restaura sesión tras recarga. Hay E2E del menú global.

**QA:** iniciar sesión, elegir **Cerrar sesión**, comprobar regreso a vista pública, recargar y navegar a `/perfil`; debe pedir autenticación.

**Para cerrar 100%:** no requiere desarrollo adicional; aprobar el caso. Telemetría avanzada multi-pestaña es mejora operativa futura.

### FO-ID-05 - Renovar sesión (100%)

**Implementado:** refresh HttpOnly con rotación por uso, rechazo de token reutilizado/revocado, 401 uniforme, limpieza de cliente y restauración tras recarga. API/navegador cubren rotación, rechazo del token anterior y recuperación.

**QA:** iniciar sesión y recargar `/inicio` o `/perfil`; debe continuar. Desde segundo navegador, revocar la familia del primero; al recargar el primero debe ir a login sin bucle ni detalle técnico.

**Para cerrar 100%:** no requiere desarrollo adicional; QA aprueba continuidad y revocación usando dos sesiones separadas.

### FO-ID-06 - Gestionar sesiones/dispositivos (100%)

**Implementado:** `/perfil` lista familias activas con agente, IP, inicio y expiración; permite revocar una sesión. La API aísla cuentas y revocar una familia no afecta la sesión que administra.

**QA:** abrir la misma cuenta en dos navegadores, verificar ambas sesiones en `/perfil`, revocar la segunda y comprobar que sólo el segundo navegador vuelve a login.

**Para cerrar 100%:** no requiere desarrollo adicional; aprobar aislamiento y revocación selectiva.

### FO-ID-07 - Recuperar contraseña (100%)

**Implementado:** `/recuperar-cuenta` responde de forma neutra, usa token aleatorio de un uso almacenado sólo como hash por 30 minutos, entrega enlace SMTP local a `/restablecer-contrasena`, revoca sesiones al cambiar contraseña y muestra modales React. API prueba entrega exclusiva, vencimiento/reuso; navegador prueba solicitud neutra.

**QA:**

1. Solicitar recuperación para cuenta existente y comprobar modal genérico/correo recibido.
2. Solicitar para correo inexistente: mismo modal y ningún correo.
3. Usar el enlace, establecer contraseña válida e iniciar sesión con ella.
4. Reusar enlace: debe rechazarse.
5. Confirmar que una sesión previa no puede renovarse.

**Para cerrar 100%:** no requiere desarrollo local; aprobar correo real, reuso/vencimiento y revocación. Cola/observabilidad son mejoras futuras.

### FO-ID-08 - Cambiar contraseña (100%)

**Implementado:** formulario de perfil con confirmación y validación preventiva; el servidor aplica política, invalida refresh/sesiones, muestra modal y exige reautenticación con la nueva clave.

**QA:** cambiar contraseña válida desde `/perfil`, confirmar redirección a login, validar que la anterior falla y la nueva ingresa. Repetir con contraseña actual errónea y nueva contraseña inválida; no debe producir cambios.

**Para cerrar 100%:** no requiere desarrollo adicional; aprobar recorrido válido y rechazos. MFA/notificaciones son extensiones futuras.

### FO-ID-09 - Política de contraseña (100%)

**Implementado:** regla de servidor: mínimo 3 caracteres, una mayúscula, 3 dígitos y 2 símbolos. Registro, recuperación y cambio muestran la regla; servidor responde 422 aunque se manipule el cliente.

**QA:** en las tres pantallas probar incumplimiento individual de cada condición y una contraseña válida. Con herramientas de navegador enviar una inválida a API: debe responder 422 sin cambiar datos.

**Para cerrar 100%:** no requiere desarrollo adicional; aprobar validación visible y barrera de servidor en los tres flujos.

### FO-ID-10 - Consultar/editar perfil (75%)

**Implementado:** `/perfil` muestra nombre visible, usuario, avatar, dashboard y datos locales; permite editar atributos hoy soportados de la propia cuenta.

**QA:** abrir perfil, actualizar un campo permitido, recargar y confirmar persistencia. Ingresar con segunda cuenta y comprobar que no ve ni modifica el perfil de la primera.

**Para cerrar 100%:** implementar cambio de correo con verificación de propiedad, definir atributos restantes/visibilidad por rol y aprobar edición, persistencia, aislamiento y cambio de correo confirmado.

### FO-ID-11 - Cargar avatar (100%)

**Implementado:** carga/retiro autenticados de PNG, JPEG y WebP de hasta 2 MB, validación de MIME/firma, control React, reemplazo/limpieza compensable, auditoría y raíz exclusiva `server/Chess.Api/wwwroot/uploads/avatars/{usuario}`.

**QA:** cargar una imagen válida, recargar, reemplazarla, probar archivo no permitido/extensión falsa/más de 2 MB y finalmente retirar avatar. Sólo los formatos y tamaño válidos deben cambiar la imagen.

**Para cerrar 100%:** no requiere desarrollo local; aprobar tipos, límite, reemplazo y retiro. CDN/antimalware/storage son infraestructura futura.

### FO-ID-12 - Preferencias de tablero/interfaz (100%)

**Implementado:** perfil persiste orientación, movimiento reducido, tema, borde, colección/variante de piezas, tamaño, coordenadas, promoción automática y rival. La API permite sólo catálogos activos/compatibles; caché visual aislada por usuario y aplicada a tableros compartidos.

**QA:** guardar varias preferencias, abrir tablero y comprobarlas, recargar, cambiar de cuenta y verificar aislamiento. Intentar por API catálogo inactivo o incompatible: debe rechazarse.

**Para cerrar 100%:** no requiere desarrollo local; aprobar persistencia, aislamiento y validación de catálogo.

### FO-ID-13 - Ver rating personal (100%)

**Implementado:** perfil privado con rating estándar, partidas puntuadas, fecha, rating inicial, factor K e historial de hasta 25 cambios con resultado, Elo anterior/nuevo, delta y fecha. API aísla datos por jugador y explica Elo estándar local.

**QA:** con cuenta de historial, validar los datos frente a registros de prueba autorizados; confirmar máximo de 25 filas y aislamiento. Con cuenta sin partidas, validar estado vacío comprensible sin error técnico.

**Para cerrar 100%:** no requiere desarrollo local para estándar; aprobar ambos estados y aislamiento. Ratings de variantes dependen de FO-GAM-12.

## Cierre del punto A

QA debe registrar cada ID como **Aprobado**, **Fallido** o **Bloqueado** con evidencia saneada. El callback Google real de FO-ID-03 fue aceptado el 2026-12-07. El grupo A queda cerrado cuando los trece casos estén aprobados o exista bloqueo externo aceptado formalmente, y además se complete: confirmación React/E2E/legal de FO-ID-01 y cambio de correo verificado con atributos/visibilidad aprobados de FO-ID-10. No deben quedar regresiones abiertas en identidad, sesión, perfil, avatar, preferencias ni rating.
