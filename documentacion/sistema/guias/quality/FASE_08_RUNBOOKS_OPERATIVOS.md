# Fase 08 — Runbooks operativos no destructivos

Fecha: 2026-11-05 (America/Lima)  
Estado: preparados para revisión y ejecución controlada; no autorizan cambios de aplicación, base, proveedor ni legacy.

## Reglas comunes

1. Abrir un incidente con hora, ambiente, responsable, correlación y caso P0/P1 afectado.
2. Preservar únicamente metadatos: código HTTP, identificador sintético, ruta, evento, versión y ventana horaria. No adjuntar token, cookie, contraseña, conexión, payload personal o evidencia legacy.
3. No reiniciar servicios, reprocesar mensajes, modificar filas, limpiar medios, ejecutar `Down`, backup o restore desde estos runbooks.
4. Si se requiere escritura, proveedor, credencial, carga o copia de base, detenerse y escalar al dueño indicado.

## SignalR — evento no recibido o reconexión fallida

| Paso | Acción permitida | Evidencia | Escalamiento |
| --- | --- | --- | --- |
| 1 | Confirmar health/readiness y versión pública del host con GET loopback | Estado, hora y host | Infra si health no está listo |
| 2 | Reproducir sólo con cuenta `qa-f8-*` aprobada en ambiente aislado | Caso, sala sintética, conexión/reconexión y resultado | QA si no existe fixture autorizado |
| 3 | Comparar evento recibido contra recuperación HTTP autorizada | Nombre de evento, correlación y respuesta sin payload sensible | Fase 5 si la recuperación o el permiso difieren |
| 4 | No reintentar publicación ni modificar memberships | Registro de decisión | Infra/Seguridad para backplane, límites o revocación |

## Outbox — retraso o entrega duplicada

| Paso | Acción permitida | Evidencia | Escalamiento |
| --- | --- | --- | --- |
| 1 | Consultar telemetría o panel autorizado de profundidad/antigüedad | Métrica, ventana y ambiente | Infra si no hay observabilidad |
| 2 | Correlacionar el evento con auditoría sin extraer contenido sensible | Correlation ID y estado observable | Seguridad si la evidencia expone datos |
| 3 | Clasificar como retraso, duplicado o destino no disponible | Código/resultado, sin reenvío | Fase 5 para semántica/idempotencia |
| 4 | No reprocesar ni borrar mensajes manualmente | Registro de no intervención | Operación/DBA según runbook aprobado |

## Medios — archivo no disponible, URL inesperada o sospecha de tipo

| Paso | Acción permitida | Evidencia | Escalamiento |
| --- | --- | --- | --- |
| 1 | Comprobar ruta proyectada y código HTTP sin descargar desde proveedor externo | Ruta gestionada, código y actor sintético | Fase 5 si la proyección viola ownership |
| 2 | Comparar checksum/manifest sólo si almacenamiento y corpus fueron aprobados | Identificador de manifiesto y discrepancia | Infra/Seguridad para almacenamiento o antivirus |
| 3 | Mantener el objeto en cuarentena lógica; no borrar ni sustituir archivos | Decisión y retención aplicable | Seguridad/Legal para retención |

## Rollback de aplicación o migración

| Paso | Acción permitida | Evidencia | Escalamiento |
| --- | --- | --- | --- |
| 1 | Confirmar artefacto desplegado, hash, versión y alerta que motivó la decisión | Identificador de build y ventana | Infra/Release manager |
| 2 | Revisar plan de rollback aprobado, compatibilidad de datos y `Down` sin ejecutarlo | Referencia de plan y revisión | DBA para cualquier cambio de esquema/datos |
| 3 | Confirmar backup/restauración aislada y RPO/RTO sólo mediante evidencia DBA firmada | Ruta de evidencia, no copia de base | DBA/Negocio |
| 4 | Ejecutar rollback únicamente en ventana autorizada y registrar resultado en ledger fechado | Caso, responsable, duración y decisión | Infra, DBA, QA, Seguridad y Producto |

## Criterio de salida y evidencia

Un incidente sólo puede cerrarse cuando el dueño registra en un resultado fechado: caso, ambiente, responsable, timestamps, observaciones no sensibles, mitigación aprobada, limitación residual y referencia de evidencia. La ejecución de recuperación, replay, backup, restore o rollback requiere artefacto externo aprobado; su ausencia mantiene el caso bloqueado, no fallado ni aprobado.
