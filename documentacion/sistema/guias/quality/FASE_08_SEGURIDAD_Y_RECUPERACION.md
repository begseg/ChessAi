# Fase 08 — Seguridad, recuperación y operación

## Amenazas, controles y brechas

| Amenaza | Control observable actual | Prueba negativa preparada | Brecha / dueño |
| --- | --- | --- | --- |
| Robo/reuso de sesión | Versión de sesión y revocación de hubs privados | JWT viejo no negocia ni reingresa a hub | MFA y correo de recuperación: Producto/Seguridad |
| Escalada de rol/ownership | Políticas API y consultas por academia/recurso | Player/owner ajeno recibe 403/404 | Matriz funcional por rol: QA/Producto |
| Movimiento o reloj no autoritativo | Validación servidor, `expectedPly`, idempotencia | Jugada ilegal/desfasada/ajena rechazada | Carga, variantes y timing: QA/Infra |
| Fuga realtime | Autorización de recurso y recuperación HTTP | Tercero/no matriculado/JWT revocado no recibe evento | Backplane distribuido: Infra/Seguridad |
| SSRF/XSS por URL o medio | Proyección de rutas gestionadas y HTTPS validado | URL externa, credenciales, tipo/extensión falsos rechazados | Antivirus y almacenamiento administrado: Infra |
| Pago duplicado o ajeno | Estados, serialización e idempotencia manual | Reintento/revisor ajeno/cancelación concurrente | Webhook firmado, proveedor, reembolso: Negocio/Seguridad |
| Pérdida de auditoría | FKs restrictivas, `rowversion`, outbox y batches locales | Actor/revisión/lote inconsistente debe rechazar | Backup/restore certificado: DBA |

## Runbook no destructivo

### Health y diagnóstico

1. Ejecutar `scripts/fase8/Invoke-Fase8SafePreflight.ps1 -ApiBaseUrl http://127.0.0.1:5080` para las guardias, GETs locales, E2E anónimo y preflight DBA pendiente. Usar `-SkipBrowser` si el navegador local no está disponible; no omite ningún gate funcional.
2. Para diagnóstico mínimo, ejecutar `scripts/fase8/Invoke-Fase8ReadinessProbe.ps1 -ApiBaseUrl http://localhost:5080`.
3. Registrar sólo estados HTTP, versiones públicas y hora. No enviar credenciales ni comandos de escritura.
4. Si `/health/ready` falla, preservar logs estructurados y escalar a Infra; no reiniciar ni cambiar configuración desde este runbook.
5. `scripts/fase8/Invoke-Fase8PublicHeaderProbe.ps1` realiza GET loopback de `/` y `/api/v1/public/bootstrap`, y sólo observa `X-Content-Type-Options`, `Referrer-Policy` y `Content-Security-Policy`. La ausencia es un hallazgo de Seguridad/Infra o del responsable funcional; el script no altera cabeceras, middleware ni configuración.

### Recuperación de SignalR y outbox

1. Confirmar por API autorizada/telemetría que el evento durable existe.
2. Desconectar/reconectar sólo cuentas sintéticas en un ambiente de prueba y verificar recuperación HTTP antes de un nuevo evento.
3. Si falta un evento, congelar evidencia de correlación, destinatario y horario; no reprocesar manualmente sin procedimiento de operación aprobado.

### Media, rollback y base de datos

1. Antes de una migración o piloto, DBA debe aprobar backup, restauración aislada, RPO y RTO medidos.
2. El rollback de aplicación exige artefacto con hash verificado, migración `Down` revisada y ventana aprobada; no ejecutar aquí.
3. Para medios, conservar manifest/checksum y probar restauración sólo sobre copia autorizada, nunca sobre legacy ni producción.

### Preflight DBA no destructivo

`scripts/fase8/Invoke-Fase8RecoveryPreflight.ps1` sólo lee una evidencia JSON. La plantilla `evidence/fase8/DBA_RESTORE_EVIDENCE_TEMPLATE.json` inicia en `PendingApproval`; con `-AllowPending` permite validar la plantilla sin convertirla en aprobación. Para habilitar un drill futuro, DBA debe aportar evidencia de copia aislada, backup restaurado, rollback verificado, RPO, RTO y hora de ejecución. El script nunca inicia backup, restore, rollback, crea base ni toca `chess_local`.

## SLO/RTO/RPO propuestos — sin aprobación

| Área | Propuesta | Aprobación requerida |
| --- | --- | --- |
| Disponibilidad API | 99.5% mensual local/piloto | Infra/Negocio |
| Lectura API p95 | ≤ 500 ms sin proveedor externo | Infra/QA |
| Evento realtime p95 | ≤ 2 s en nodo único | Infra/QA |
| RPO datos transaccionales | ≤ 15 min | DBA/Negocio |
| RTO servicio | ≤ 60 min | Infra/Negocio |
| Alertas | health no listo, 5xx, 429, outbox atrasado, fallo de backup | Infra/Seguridad |

No son compromisos operativos ni autorización para instrumentar, publicar, restaurar, cambiar secretos o activar proveedores.

## Plan de carga — no ejecutado

| Etapa | Objetivo | Tráfico sintético | Métrica y criterio | Bloqueo |
| --- | --- | --- | --- | --- |
| Baseline | Medir API sin proveedores | GET de health, landing y OpenAPI; 1–5 VU | p50/p95, 5xx y saturación documentados | Host de carga aislado: Infra |
| Juego | Medir creación/movimiento/replay | Dos jugadores sintéticos por partida, sin torneo real | Idempotencia, conflictos y p95 de comando | QA aprueba volumen y observabilidad |
| Realtime | Medir conectar/desconectar/recuperar | Salas de juego/aula sintéticas, tercero negativo | Tasa de conexión, entrega/recovery y memoria | Backplane/limites: Infra/Seguridad |
| Academia | Medir lecturas owner/alumno | Listas, detalle y progreso de fixtures locales | p95, 401/403/404 correctos y ausencia de fugas | Corpus y retención: QA/Negocio |
| Resistencia | Fallas controladas de red en clientes sintéticos | Desconexión cliente, no caída de host/base | Recuperación HTTP y outbox sin doble entrega | Runbook y ambiente autorizado |

Antes de cualquier ejecución se requiere un plan firmado de carga, límite de VU, ventana, observabilidad, criterio de aborto y dueño de rollback. No se ejecutará contra legacy, producción, proveedor ni base no aislada.

## Runbooks de incidente

Los pasos operativos específicos, su evidencia mínima y dueños de escalamiento para SignalR, outbox, medios y rollback están en [FASE_08_RUNBOOKS_OPERATIVOS.md](FASE_08_RUNBOOKS_OPERATIVOS.md). Son guías de diagnóstico y preservación de evidencia; no autorizan reinicio, replay, modificación de datos, backup, restore ni rollback.

