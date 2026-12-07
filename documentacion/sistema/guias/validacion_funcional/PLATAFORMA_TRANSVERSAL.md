# Plataforma transversal - guía de desarrollo y QA

**Fuente funcional:** `INVENTARIO_FUNCIONAL_IMPLEMENTACION.md`  
**Corte:** 2026-11-09  
**Estado del grupo:** 100% de implementación local en sus nueve capacidades.  
**Ámbito:** API ASP.NET Core, EF Core, SignalR, workers, scripts controlados, React administrativo y `chess_local`. Legacy y sus bases son estrictamente de sólo lectura.

## Preparación común de QA

1. Contar con cuentas locales aisladas para `Administrator`, `AcademyOwner`, `Teacher`, `Player` y un usuario sin relación de propiedad con los recursos de prueba.
2. Ejecutar pruebas sólo contra ambiente local, API local y `chess_local`. No usar legacy, proveedores externos, secretos reales ni datos personales.
3. Conservar `correlationId`, estado HTTP, cabeceras relevantes y resultados de base local como evidencia saneada; no registrar tokens, cookies ni cadenas de conexión.
4. Antes de acciones de backup/recovery/release, usar rutas temporales vacías y el flag explícito indicado. Nunca apuntar scripts al repositorio, legacy, directorios compartidos ni instancias productivas.

## Casos por funcionalidad

### PLT-01 - Autorización por rol, propiedad y recurso (100%)

**Implementado:** políticas canónicas compartidas, fallback autenticado, matriz rol→superficie probada, ownership de academia/aula/partida y hubs privados con sesión vigente.

**QA:** recorrer rutas administrativas como `Administrator`, `AcademyOwner`, `Teacher` y `Player`, confirmando sólo las superficies autorizadas. Acceder por URL/API directa a academia, aula y partida ajenas: debe denegarse incluso si React no muestra el enlace. Con token/sesión revocados, intentar APIs y hubs privados: debe rechazarse o cerrar conexión. Validar que endpoints sin política explícita quedan autenticados por fallback y que las operaciones de propietario no escalan a administración global.

**Para cerrar 100%:** no requiere desarrollo local. La aprobación formal de Seguridad es un gate externo.

### PLT-02 - Errores HTTP tipados (100%)

**Implementado:** contrato RFC 7807 uniforme para 400, 401, 403, 409, 422, 429 y 500, con código estable, `correlationId`, `application/problem+json`, y cabeceras `WWW-Authenticate` o `Retry-After` cuando aplican. Las respuestas 500 no revelan detalle interno.

**QA:** provocar cada estado con datos inválidos, token ausente/inválido, rol insuficiente, conflicto de concurrencia, regla de negocio, rate limit y falla controlada. Verificar content-type, código estable, correlationId y cabeceras. Revisar que 500 no muestre SQL, stack trace, secretos o PII. Probar parámetros de paginación/filtro/orden inválidos. Registrar que hubs SignalR usan su propio contrato de transporte y no se evalúan como RFC 7807 HTTP.

**Para cerrar 100%:** no requiere desarrollo local. Carga y revisión externa de seguridad son gates operativos.

### PLT-03 - Concurrencia e idempotencia (100%)

**Implementado:** `CommandId`, índices únicos, `rowversion`, transacciones y recuperación de reintentos cubren partidas directas, jugadas, aula, Rush, Battle, matchmaking y pagos manuales.

**QA:** enviar dos veces el mismo comando con igual `CommandId` y comprobar una sola mutación/resultado. Desde dos sesiones modificar recurso versionado y validar conflicto controlado, sin pérdida silenciosa. Ejecutar en paralelo una jugada, matrícula/cupo, asistencia, matchmaking y aprobación de pago de prueba; comprobar consistencia transaccional, sin duplicados ni sobrecupo. Reintentar después de falla simulada y verificar recuperación segura. No interpretar métricas de carga distribuida como requisito del flujo local.

**Para cerrar 100%:** no requiere desarrollo local. Métricas y carga distribuida pertenecen a observabilidad operativa.

### PLT-04 - EF Core y esquema local (100%)

**Implementado:** modelo EF y migraciones versionadas/reversibles se aplican sólo a `chess_local`, con validación modelo–snapshot y consulta administrativa de conectividad y migraciones aplicadas/pendientes.

**QA:** ejecutar validación EF de cambios pendientes y verificar que modelo/snapshot coinciden. Consultar estado administrativo de conectividad/migraciones como administrador; rol no autorizado debe ser denegado. Aplicar sólo migración de prueba autorizada a `chess_local`, validar `Up`/`Down` de forma reversible y confirmar historial EF. Confirmar que ninguna cadena/ruta apunta a legacy y que no se usa `EnsureCreated` ni scripts destructivos manuales.

**Para cerrar 100%:** no requiere desarrollo local. Drill de backup/restauración y aprobación DBA pertenecen a PLT-08/operación.

### PLT-05 - Outbox y notificaciones realtime (100%)

**Implementado:** outbox durable local con lease, reintento acotado, entrega única, recuperación y hubs privados por recurso; vista administrativa agregada sin datos de destinatarios.

**QA:** provocar evento que emita notificación local y comprobar fila outbox, entrega única y recepción sólo del destinatario autorizado. Desconectar/reconectar receptor y confirmar recuperación sin duplicado. Forzar fallo transitorio controlado y verificar reintento acotado/estado final. Consultar la vista agregada como administrador y confirmar que no expone destinatarios ni payloads sensibles. Tercero no relacionado intenta negociar/escuchar hub: debe denegarse.

**Para cerrar 100%:** no requiere desarrollo local. Backplane y carga multinodo son infraestructura productiva.

### PLT-06 - Workers locales (100%)

**Implementado:** workers locales de reloj, expiración, retención, reactivación y outbox cuentan con recuperación al inicio, cancelación cooperativa, scopes efímeros, fallos controlados y reintentos acotados.

**QA:** preparar entidad próxima a expirar/reactivar/retener y verificar que el worker aplica sólo la transición autorizada. Simular reinicio controlado y comprobar recuperación sin duplicar efectos. Provocar fallo local aislado y verificar registro seguro/reintento acotado; solicitar cancelación y comprobar cierre cooperativo. Revisar que los workers no consumen secretos ni operan sobre legacy. Confirmar que cada ejecución no reutiliza contexto EF indebidamente.

**Para cerrar 100%:** no requiere desarrollo local. Dashboard centralizado y telemetría distribuida son observabilidad/operación.

### PLT-07 - Observabilidad (100%)

**Implementado:** correlación, logs estructurados sin datos sensibles, métricas HTTP/outbox, health liveness/readiness y vista administrativa agregada de métricas, esquema, outbox y health checks.

**QA:** emitir solicitud normal, denegada y fallida controlada; comprobar correlationId consistente entre respuesta, log y métrica. Consultar liveness/readiness y validar diferencia esperada ante dependencia local simulada. Abrir vista administrativa y verificar agregados de HTTP/outbox/esquema/health sin PII, tokens o payloads. Confirmar que usuario no administrador no accede a métricas. Revisar campos de log para ausencia de contraseñas, refresh tokens, cookies y cadenas de conexión.

**Para cerrar 100%:** no requiere desarrollo local. Centralización externa, alertas y SLO son parte del despliegue/operación.

### PLT-08 - Backup, restore y recuperación (100%)

**Implementado:** existe drill automatizado y acotado sólo a `chess_local`: preflight de permisos, backup `COPY_ONLY` con checksum, `VERIFYONLY`, restauración temporal, validación de historial EF y limpieza. Requiere `-RunRecoveryDrill` explícito; el estado agregado administrativo no inicia backups por HTTP.

**QA:** revisar preflight sin flag y confirmar que no inicia backup. En copia/instancia local autorizada, ejecutar con `-RunRecoveryDrill`, ruta temporal vacía y permisos controlados; validar `COPY_ONLY`, checksum, `VERIFYONLY`, restauración temporal, historial EF y limpieza final. Confirmar que HTTP sólo muestra estado agregado y no inicia el drill. Intentar ruta legacy, repositorio o destino no vacío: debe rechazarse. Documentar duración real sólo como referencia técnica, no como RTO/RPO aprobado.

**Para cerrar 100%:** no requiere desarrollo local. Ejecución aprobada en copia aislada, RTO/RPO y aprobación DBA son controles operativos externos.

### PLT-09 - Publicación/go-live (100%)

**Implementado:** compuerta local reproducible y no publicadora que genera artefacto Release, valida hashes, SPA y configuración sin secretos, ejecuta preflight y genera reporte. Rechaza rutas legacy, repositorio y directorios no vacíos; no migra, reinicia ni publica.

**QA:** ejecutar compuerta hacia directorio temporal vacío y validar artefacto Release, hashes, configuración saneada, preflight y reporte. Intentar destino repositorio, legacy o directorio no vacío: debe rechazarse antes de escribir. Inspeccionar resultado y confirmar que no expone cadenas de conexión/secretos. Comprobar que no aplica migraciones, reinicia servicios ni cambia ambiente. Registrar que la compuerta no equivale a publicación, piloto o go-live.

**Para cerrar 100%:** no requiere desarrollo local. Ambientes reales, secretos administrados, CI/CD, piloto, rollback productivo, monitoreo y retiro legacy requieren decisión y ejecución externas.

## Cierre de plataforma

QA registra cada ID como **Aprobado**, **Fallido** o **Bloqueado** con evidencia saneada. La plataforma queda cerrada localmente al aprobar autorización de servidor, contratos de error, semántica transaccional/idempotente, EF local, outbox/realtime, workers, observabilidad, drill controlado y compuerta no publicadora. Ningún resultado local debe declararse go-live, paridad legacy, recuperación certificada o aprobación de Seguridad/DBA/Infraestructura sin sus gates externos.
