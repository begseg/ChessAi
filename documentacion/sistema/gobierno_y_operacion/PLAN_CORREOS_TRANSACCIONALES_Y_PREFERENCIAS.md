# Plan de correos transaccionales y preferencias

## Estado del documento

- Estado: propuesta aprobada para implementación posterior.
- Fecha de análisis: 3 de diciembre de 2026.
- Alcance: frontoffice, backoffice, identidad, academias, aulas, pagos, torneos, partidas, comunidad, entrenamiento, estudios y operación.
- Este documento no habilita nuevos correos ni modifica la configuración SMTP actual.

## Objetivo

Definir qué sucesos de ChessAI deben generar correo electrónico, cuáles deben permanecer como notificación interna y qué preferencias podrá administrar cada usuario. El correo complementará las notificaciones persistidas y en tiempo real; no debe duplicarlas indiscriminadamente ni bloquear una operación principal si SMTP falla.

## Estado actual verificado

ChessAI ya dispone de:

- configuración SMTP administrable y envío de prueba;
- correo de confirmación de dirección electrónica;
- correo para restablecer contraseña, con enlace de 30 minutos;
- notificaciones internas persistidas y entregadas en tiempo real mediante outbox;
- catálogos de anuncios y transmisiones, actualmente independientes del envío masivo por correo.

Los demás sucesos funcionales, como pagos, aula, tareas, amistades, desafíos, emparejamientos y cambios de cuenta, se notifican principalmente dentro de ChessAI. La implementación futura debe aprovechar esos eventos existentes como origen, pero usar una cola de correo separada.

## Principios

1. Enviar correo cuando el evento sea importante, durable o requiera acción aunque el usuario no esté conectado.
2. Mantener en tiempo real los avisos breves cuya utilidad expira rápidamente.
3. No permitir que una caída de SMTP revierta pagos, matrículas, partidas, torneos ni otras operaciones de negocio.
4. Evitar duplicados mediante identificador de evento, destinatario, plantilla y versión.
5. Respetar idioma, zona horaria y preferencias del destinatario.
6. No incluir contraseñas, tokens en registros, información financiera completa ni datos privados innecesarios.
7. Incluir vínculos profundos a la acción correspondiente y una alternativa textual segura.
8. Separar estrictamente correo transaccional, resumen informativo y comunicación comercial.

## Clasificación de canales

| Clasificación | Notificación interna | Correo | Preferencia del usuario |
|---|---:|---:|---|
| Seguridad crítica | Sí | Siempre | No desactivable |
| Pago o contrato activo | Sí | Siempre | No desactivable mientras exista la operación |
| Operación académica importante | Sí | Por defecto activo | Configurable cuando no sea crítica |
| Recordatorio | Sí | Por defecto activo | Inmediato, resumen o desactivado |
| Social o juego efímero | Sí | Por defecto inactivo | Configurable |
| Marketing y novedades | Opcional | Solo con consentimiento | Totalmente desactivable |
| Alerta técnica | Panel/observabilidad | Solo responsables | Configuración administrativa |

## Inventario recomendado

### Identidad y seguridad

| Evento | Destinatario | Correo | Configuración |
|---|---|---|---|
| Confirmación de correo | Usuario | Inmediato | Obligatorio |
| Reenvío de confirmación | Usuario | Inmediato | Obligatorio, limitado por frecuencia |
| Restablecimiento de contraseña | Usuario | Inmediato | Obligatorio |
| Contraseña modificada | Usuario | Inmediato | Obligatorio |
| Dirección de correo modificada | Dirección anterior y nueva | Inmediato | Obligatorio |
| Cuenta suspendida, reactivada o bloqueada | Usuario | Inmediato | Obligatorio |
| Cambio de rol o retiro de un rol sensible | Usuario | Inmediato | Obligatorio |
| Inicio de sesión de riesgo | Usuario | Inmediato cuando exista detección confiable | Obligatorio |

No se debe revelar si una dirección existe durante recuperación de contraseña. Los vínculos de acción deben ser de un solo uso, expirar y viajar exclusivamente por HTTPS fuera del entorno local.

### Academias, cursos y docentes

| Evento | Destinatario | Correo | Configuración |
|---|---|---|---|
| Asignación como propietario | Propietario | Inmediato | Obligatorio |
| Invitación o asignación como docente | Docente | Inmediato | Por defecto activo |
| Retiro como docente | Docente | Inmediato | Obligatorio |
| Cambio de permisos dentro de academia | Docente o gestor | Inmediato | Obligatorio si reduce acceso |
| Curso u oferta publicado | Docentes asignados | Inmediato o resumen | Configurable |
| Curso u oferta cancelado | Docentes y alumnos afectados | Inmediato | Obligatorio |

El propietario no necesita un correo por cada edición menor del catálogo. Los cambios sin impacto de acceso deben quedar en auditoría y, si corresponde, en un resumen.

### Matrículas, pagos y suscripciones

| Evento | Destinatario | Correo | Configuración |
|---|---|---|---|
| Inscripción creada | Alumno | Inmediato | Obligatorio |
| Nueva inscripción | Propietario o gestor | Inmediato o resumen | Configurable |
| Inscripción activada, suspendida, rechazada o cancelada | Alumno | Inmediato | Obligatorio |
| Pago recibido y pendiente de revisión | Alumno | Inmediato | Obligatorio |
| Nuevo pago por revisar | Gestor de academia | Inmediato o resumen | Configurable |
| Pago aprobado, observado o rechazado | Alumno | Inmediato | Obligatorio |
| Reembolso iniciado o completado | Alumno | Inmediato | Obligatorio |
| Próximo cobro de suscripción | Alumno | Anticipado | Obligatorio cuando aplique |
| Cobro fallido | Alumno y responsable operativo | Inmediato | Obligatorio |
| Suscripción cancelada o vencida | Alumno | Inmediato | Obligatorio |

El correo debe mostrar academia, curso o grupo, importe, moneda, estado, fecha y vínculo de consulta. No debe contener credenciales del proveedor ni información completa del medio de pago.

### Aula virtual, sesiones y aprendizaje

| Evento | Destinatario | Correo | Configuración |
|---|---|---|---|
| Sesión programada | Alumnos y docente | Inmediato | Por defecto activo |
| Sesión reprogramada | Alumnos y docente | Inmediato | Obligatorio |
| Sesión cancelada | Alumnos y docente | Inmediato | Obligatorio |
| Recordatorio 24 horas antes | Alumnos y docente | Programado | Configurable |
| Recordatorio 1 hora antes | Alumnos y docente | Programado | Configurable |
| Nueva actividad, ejercicio o tarea | Alumno | Inmediato o resumen | Configurable |
| Actividad próxima a vencer | Alumno | Programado | Configurable |
| Tarea o ejercicio revisado | Alumno | Inmediato o resumen | Configurable |
| Calificación o retroalimentación publicada | Alumno | Inmediato | Por defecto activo |
| Material importante publicado | Alumnos | Inmediato o resumen | Configurable |

Regla especial: las aulas de acceso libre no deben enviar avisos de “la sesión comienza pronto”. El alumno puede acordar un horario con el docente e ingresar cuando corresponda. Solo se informará la creación del acceso, un cambio de vigencia o condiciones y las actividades con fecha límite.

Abrir el aula, solicitar participación, habilitar micrófono, marcar asistencia o autorizar a hablar son eventos inmediatos y deben permanecer como notificación interna o tiempo real.

### Torneos y competición

| Evento | Destinatario | Correo | Configuración |
|---|---|---|---|
| Inscripción confirmada | Participante | Inmediato | Por defecto activo |
| Inscripción retirada o rechazada | Participante | Inmediato | Obligatorio |
| Cambio de horario, reglas o modalidad | Participantes | Inmediato | Obligatorio |
| Torneo cancelado | Participantes | Inmediato | Obligatorio |
| Recordatorio 24 horas antes | Participantes | Programado | Configurable |
| Recordatorio 1 hora antes | Participantes | Programado | Configurable |
| Emparejamiento listo | Participante | Tiempo real; correo de respaldo opcional | Por defecto inactivo |
| Resultado de ronda | Participante | Resumen | Configurable |
| Torneo finalizado, posición y premio | Participante | Inmediato o resumen | Por defecto activo |

El emparejamiento y la entrada a una partida no deben depender del correo. La redirección, presencia, reloj y notificación en tiempo real siguen siendo autoritativos.

### Partidas, desafíos y entrenamiento

| Evento | Canal principal | Correo recomendado |
|---|---|---|
| Desafío o revancha | Notificación interna en tiempo real | Opcional y por defecto inactivo |
| Desafío aceptado o rechazado | Notificación interna | Opcional y por defecto inactivo |
| Rival encontrado | Notificación interna y redirección | No, salvo respaldo configurable |
| Invitación Battle Rush | Notificación interna en tiempo real | No por defecto |
| Resultado de partida | Modal e historial | Resumen opcional |
| Resultado Battle Rush | Pantalla del reto | Resumen opcional |
| Nuevo Elo o cambio de Elo | Resultado e historial | Resumen opcional |

No se enviarán correos por movimientos, premoves, análisis de posiciones, movimientos de bots, cambios del tablero, inicio de un Worker de Stockfish ni configuración visual.

### Comunidad y amistades

| Evento | Canal principal | Correo recomendado |
|---|---|---|
| Solicitud de amistad | Notificación interna | Opcional y por defecto inactivo |
| Solicitud aceptada o rechazada | Notificación interna | Resumen opcional |
| Mensaje directo o de aula | Bandeja o chat en tiempo real | Nunca uno por mensaje |
| Mensajes pendientes | Resumen | Diario o semanal, configurable |

Los correos no deben exponer el contenido completo de conversaciones privadas. Como máximo indicarán remitente, contexto y vínculo a la bandeja.

### Estudios y colaboración

| Evento | Destinatario | Correo | Configuración |
|---|---|---|---|
| Invitación como colaborador | Invitado | Inmediato | Por defecto activo |
| Invitación aceptada o rechazada | Propietario | Inmediato o resumen | Configurable |
| Permiso cambiado | Colaborador | Inmediato | Obligatorio si reduce acceso |
| Colaboración revocada | Colaborador | Inmediato | Obligatorio |
| Estudio compartido actualizado | Colaboradores | Resumen | Configurable |

No se enviará un correo por cada capítulo, variante o movimiento editado.

### Administración y operación

Los siguientes avisos se destinan solo a administradores u operadores autorizados:

- fallo repetido de SMTP o crecimiento anormal de la cola;
- rechazo permanente de destinatarios y tasa elevada de rebotes;
- fallos de conciliación de pagos o webhooks;
- errores reiterados de inicio automático de torneos;
- fallos de procesos programados de recordatorios;
- suspensión de integraciones críticas;
- volumen anómalo de solicitudes de recuperación o envío.

Los errores rutinarios deben permanecer en métricas y registros. Solo se enviará correo cuando se supere un umbral y exista una acción concreta.

### Anuncios, transmisiones y comunicaciones comerciales

Los catálogos actuales de anuncios y transmisiones no implican automáticamente distribución por correo. Si se habilita esa función, debe existir:

- selección explícita de audiencia;
- vista previa y envío de prueba;
- programación por fecha y zona horaria;
- consentimiento independiente para novedades o promociones;
- enlace de cancelación de suscripción;
- límite de frecuencia y prevención de reenvíos;
- auditoría de quién creó, aprobó y ejecutó la campaña.

## Preferencias del usuario

Se propone una pantalla `Configuración > Notificaciones` con controles separados por canal y categoría.

| Categoría | Interna | Correo | Frecuencia disponible |
|---|---:|---:|---|
| Seguridad | Siempre | Siempre | Inmediata |
| Pagos y matrículas | Siempre | Siempre | Inmediata |
| Academias y docencia | Sí | Configurable | Inmediata, diaria o desactivada |
| Aula y actividades | Sí | Configurable | Inmediata, diaria o desactivada |
| Torneos | Sí | Configurable | Inmediata, diaria o desactivada |
| Partidas y desafíos | Sí | Configurable | Inmediata, diaria o desactivada |
| Comunidad | Sí | Configurable | Diaria, semanal o desactivada |
| Estudios | Sí | Configurable | Inmediata, diaria o desactivada |
| Novedades y promociones | Opcional | Consentimiento expreso | Semanal o desactivada |

Reglas:

- desactivar correo no elimina notificaciones internas necesarias;
- cada correo configurable ofrece un vínculo para ajustar esa categoría;
- cancelar marketing no cancela seguridad, pagos ni servicio contratado;
- una preferencia nueva debe tener valores predeterminados conservadores;
- cambios de preferencia deben guardar fecha, origen y versión de política;
- el usuario puede suspender temporalmente recordatorios no críticos.

## Contenido mínimo de una plantilla

1. Remitente reconocible y asunto específico.
2. Saludo con nombre visible, sin revelar datos innecesarios.
3. Explicación breve del evento y por qué se recibió.
4. Datos relevantes: academia, curso, sesión, torneo, estudio o pago.
5. Acción principal con vínculo profundo y alternativa textual.
6. Fecha y hora en la zona del usuario, indicando zona cuando sea necesario.
7. Vigencia del enlace o fecha límite.
8. Aviso de seguridad cuando corresponda.
9. Vínculo a preferencias para categorías configurables.
10. Identificador de seguimiento no sensible para soporte.

Las plantillas deben tener versión HTML y texto plano, diseño responsive, accesibilidad, español inicial y capacidad de internacionalización.

## Arquitectura propuesta

### Flujo

1. El caso de uso confirma y persiste la operación de negocio.
2. En la misma transacción registra un evento de notificación o evento de dominio.
3. Un proyector decide si corresponde notificación interna, correo o ambos.
4. Se evalúan obligatoriedad, preferencia, consentimiento, idioma, zona horaria y frecuencia.
5. Se crea una entrada de `EmailOutbox` con plantilla, versión, destinatario y datos ya validados.
6. Un trabajador independiente envía por SMTP, registra resultado y aplica reintentos.
7. Los fallos permanentes quedan visibles para operación sin revertir la operación original.

### Componentes sugeridos

- catálogo tipado de eventos notificables;
- registro versionado de plantillas;
- preferencias de notificación por usuario y categoría;
- consentimiento separado para comunicaciones comerciales;
- outbox de correo independiente de la outbox de SignalR;
- trabajador de entrega con reintentos y backoff;
- programador de recordatorios y resúmenes;
- historial de entregas y panel operativo;
- servicio para vínculos firmados de un solo uso;
- mecanismo de idempotencia y supresión de duplicados.

### Datos mínimos sugeridos

- `NotificationPreferences`: usuario, categoría, canal, frecuencia, habilitado, fecha y versión.
- `EmailTemplates`: código, versión, idioma, asunto, HTML, texto, estado y auditoría.
- `EmailOutbox`: evento, destinatario, plantilla, variables protegidas, fecha programada, intentos y estado.
- `EmailDeliveries`: proveedor, resultado, código de respuesta, fechas y referencia de soporte.
- `EmailConsents`: usuario, finalidad, origen, versión, aceptación y revocación.

Las direcciones y variables sensibles no deben aparecer en logs de aplicación. La retención del historial debe definirse antes de producción.

## Entrega, reintentos y límites

- reintentos escalonados para errores temporales;
- no reintentar direcciones rechazadas permanentemente sin corrección;
- límite por usuario, dirección, plantilla y ventana temporal;
- deduplicación por evento, destinatario y plantilla;
- prioridad superior para seguridad y pagos;
- expiración de correos efímeros antes de enviarlos tarde;
- agrupación diaria o semanal para eventos informativos;
- métricas de cola, latencia, entregados, fallidos, rebotes y supresiones.

## Fases propuestas

### Fase 1 — Transaccionales críticos

- conservar confirmación y recuperación existentes;
- agregar contraseña modificada y estado de cuenta;
- inscripción y cancelación;
- estados de pago y suscripción;
- asignación o retiro de docente;
- sesión reprogramada o cancelada;
- invitación y revocación de colaboradores.

### Fase 2 — Académicos y torneos

- sesiones programadas;
- actividades, vencimientos y revisiones;
- inscripción, cambios y finalización de torneos;
- recordatorios con zona horaria;
- preferencias por categoría.

### Fase 3 — Resúmenes y respaldo social

- resúmenes diarios o semanales;
- correo de respaldo para eventos sociales seleccionados;
- métricas, rebotes y panel operativo ampliado.

### Fase 4 — Comunicaciones comerciales

- campañas con consentimiento;
- audiencias, programación, pruebas y cancelación de suscripción;
- revisión de normativa aplicable antes de habilitar producción.

## Criterios de aceptación futura

- ninguna operación de negocio falla porque SMTP no está disponible;
- un evento no genera correos duplicados aunque el trabajador se reinicie;
- los correos obligatorios ignoran únicamente preferencias que legal y funcionalmente no correspondan;
- las preferencias configurables se respetan antes de crear el envío;
- las aulas libres no generan recordatorios horarios;
- los eventos efímeros siguen funcionando sin correo;
- fechas y horas se muestran correctamente para el usuario;
- existen pruebas de plantilla, preferencia, idempotencia, reintento y expiración;
- el administrador puede enviar una prueba sin exponer la contraseña SMTP;
- soporte puede rastrear un envío mediante un identificador no sensible;
- el flujo cuenta con auditoría, métricas y procedimiento de recuperación.

## Casos excluidos del correo

- movimientos y premoves;
- mensajes individuales de chat;
- conexiones o desconexiones;
- movimientos de bots;
- resultados parciales de Stockfish;
- cambios visuales del tablero;
- aperturas de pantalla o modales;
- solicitudes de micrófono, giro o control del tablero;
- eventos que ya expiraron antes de llegar a la cola;
- mensajes duplicados que el destinatario ya atendió y cuya entrega puede suprimirse con seguridad.

## Decisión pendiente antes de implementar

Antes de desarrollar se debe aprobar:

1. proveedor SMTP o servicio transaccional de producción;
2. dominio remitente y configuración SPF, DKIM y DMARC;
3. identidad visual y contenido de las plantillas;
4. matriz definitiva de eventos obligatorios y configurables;
5. valores predeterminados de las preferencias;
6. política de retención y tratamiento de rebotes;
7. zonas horarias e idiomas soportados;
8. normativa aplicable a comunicaciones comerciales y consentimiento;
9. responsables operativos y umbrales de alertas;
10. plan de pruebas, despliegue gradual y reversión.

