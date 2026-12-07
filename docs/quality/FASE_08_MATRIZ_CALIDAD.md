# Fase 08 — Matriz de calidad P0/P1

Fecha: 2026-11-05 (America/Lima)  
Estado: preparada para ejecución local con datos sintéticos; no acredita paridad legacy ni aceptación de QA.

## Convenciones

- **P0**: impide prueba de usuarios, expone datos, dinero o integridad de partida.
- **P1**: bloquea la aceptación del dominio, sin autorizar tráfico real ni cutover.
- Los identificadores, cuentas, archivos y referencias son sintéticos y desechables en `chess_local` cuando un runner aprobado los cree.
- Ningún caso requiere escribir en legacy, usar Jitsi real, enviar correo, ejecutar un pago o llamar a un proveedor externo.

| ID | Pri. | Dominio / actor | Precondición y datos sintéticos | Pasos reproducibles | Resultado y error esperado | Evidencia / dependencia |
| --- | --- | --- | --- | --- | --- | --- |
| IDN-01 | P0 | Identidad / visitante | Cuenta `qa-player-a`; contraseña de fixture local | Registro, login, refresh y logout en un origen loopback | Sesión nueva sólo para la cuenta; token revocado tras logout; 401 para refresh revocado | Traza HTTP sin token; runner local. Sin proveedor de correo |
| IDN-02 | P0 | Identidad / usuario revocado | Dos sesiones de una cuenta y una cuenta ajena | Restablecer/invalidar sesión en fixture y reintentar API/hub | Sesión vieja rechazada 401; cuenta ajena permanece aislada | Prueba negativa API/SignalR; requiere endpoint/fixture existente |
| IDN-03 | P1 | Identidad / administrador | Player y Administrator sintéticos | Abrir ruta/API administrativa con ambos roles | Player 403 o 404 según contrato; Administrator recibe sólo datos autorizados | Captura de red y rol; QA confirma semántica 403/404 |
| GAM-01 | P0 | Juego / dos jugadores | Dos jugadores disponibles; partida estándar sintética | Crear/aceptar partida, enviar jugada legal con `expectedPly`, repetir `commandId` | Una jugada durable; reintento idempotente; FEN y turno autoritativos | API + evento realtime; sin fixture legacy |
| GAM-02 | P0 | Juego / jugador y tercero | Partida activa y tercer usuario | Intentar movimiento, lectura privada o JoinGame desde tercero | 403/404 o rechazo de hub; sin fuga de posición privada | API/SignalR negativa; contrato de visibilidad QA |
| GAM-03 | P1 | Juego / participante | Partida finalizada sintética | Obtener replay y solicitar suscripción realtime | Replay HTTP autorizado; hub rechaza nueva sala terminada | `GameRealtimeTests`; sin proveedor |
| TOR-01 | P0 | Torneos / administrador | Torneo Swiss de cuatro jugadores sintéticos | Registrar, iniciar ronda y reportar resultado | Pairings y ranking consistentes; operación duplicada no duplica ronda | API y base local; reglas/desempates requieren Producto |
| TOR-02 | P1 | Torneos / espectador | Torneo público y privado sintéticos | Consultar/listen como anónimo y no participante | Público permitido según contrato; privado no se filtra | Captura de red/SignalR; QA define visibilidad legacy |
| ACA-01 | P0 | Academia / owner A y owner B | Dos academias y cursos sintéticos | Owner A solicita/modifica recursos de B | 404/403 sin fuga de metadatos; A conserva su propio recurso | API negativa; ownership ya existente |
| ACA-02 | P0 | Matrícula / alumno | Oferta gratuita y oferta manual sintéticas | Inscribirse, cancelar sin actividad; intentar cancelar con referencia enviada | Transición válida; 409 de cancelación cuando hay pago enviado | API/transacción; pago externo fuera de alcance |
| AUL-01 | P0 | Aula / docente, alumno, tercero | Sesión Open, alumno matriculado, tercero | Unirse a chat/pizarra y enviar evento; tercero intenta unirse | Docente/alumno reciben evento durable; tercero rechazado | Smoke SignalR local; no Jitsi real |
| AUL-02 | P1 | Aula / docente | Sesión Closed con registro previo | Solicitar nueva membresía, tarea y grabación | Rechazo por estado cerrado; historial HTTP sólo si está autorizado | API/SignalR negativa; retención requiere Seguridad |
| PAY-01 | P0 | Pagos / alumno y revisor | Matrícula Pending con comprobante HTTPS sintético | Enviar referencia; otro owner revisa; revisor autorizado aprueba/rechaza | Owner ajeno no accede; una aprobación activa matrícula una vez | API y auditoría; sandbox/webhook excluidos |
| PAY-02 | P1 | Pagos / operador | Referencias corruptas, duplicadas y reintento | Validar URL, replay de revisión y conciliación local | URL insegura rechazada; idempotencia sin doble crédito | Prueba negativa; proveedor y reembolso requieren negocio |
| TRN-01 | P0 | Entrenamiento / jugador | Puzzle visible con respuesta sintética | Resolver, repetir intento y consultar progreso | Límite de intentos y progreso durables; puzzle no visible no se expone | API/UI; scoring final requiere Producto |
| TRN-02 | P1 | Rush/Battle / dos jugadores | Configuración local activa y puzzles sintéticos | Crear, aceptar/cancelar concurrentemente, consultar historial | Un único estado terminal; suscripción sólo en ciclo vivo | SQL concurrency/SignalR; ranking pendiente |
| SOC-01 | P1 | Social / cuenta A y B | Perfiles activos sintéticos | Buscar con cadena corta/vacía, solicitar amistad y revocar | No enumeración; permisos y sesiones aislados | API/UI; reglas de privacidad QA |
| MED-01 | P0 | Medios / owner y tercero | Archivo PNG sintético permitido y URL externa | Cargar medio gestionado; pedir ruta ajena; proyectar URL externa histórica | Sólo ruta gestionada autorizada; externa no se renderiza | Prueba de carga/proyección; antivirus/storage requieren Infra |
| ADM-01 | P0 | Backoffice / Administrator | Catálogo, academia y torneo sintéticos | Alta, consulta de grilla, detalle, edición y baja lógica | Acción deja auditoría; no hay eliminación física no autorizada | E2E administrador; negocio define retención |
| ADM-02 | P1 | Backoffice / operador sin rol | Cuenta Player sintética | Navegar deep links y llamar APIs admin | Redirección UX/403 API; no expone formularios ni datos | E2E + API negativa |
| RT-01 | P0 | Realtime / participante y tercero | Partida, aula, Battle y notificación sintéticas | Conectar, desconectar, recuperar HTTP y reconectar | Sólo destinatarios reciben; evento perdido se recupera durablemente | Smokes locales; backplane requiere Infra |
| RT-02 | P1 | Realtime / sesión revocada | JWT viejo y sesión invalidada | Conectar/reconectar a cada hub privado | Negociación o join rechazado; no quedan memberships activas | Integración hubs; carga/distribución pendiente |

## Criterio mínimo de ejecución

Cada ejecución debe guardar: identificador del caso, commit/artefacto, URL loopback, hora, datos sintéticos no sensibles, resultado, código HTTP/evento, captura opcional y responsable. Un caso no ejecutable conserva estado **pendiente**, no aprobado.

El manifiesto [`MANIFIESTO_EJECUCION_CASOS_20261105.json`](../../evidence/fase8/MANIFIESTO_EJECUCION_CASOS_20261105.json) conserva los 22 casos con su fixture, gate y evidencia esperada. Su estado sólo prepara la ejecución: no declara que QA, Producto, Seguridad, DBA o legacy hayan validado el caso.

