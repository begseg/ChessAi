# Fase 08 — Guía de habilitación de ejecución controlada

Fecha: 2026-11-05 (America/Lima)  
Estado: borrador operativo; no constituye aprobación, autorización de escritura ni resultado de prueba.

## Propósito y límites

Esta guía transforma los gates de Fase 08 en solicitudes verificables. Cada responsable responde por escrito con el identificador de gate, alcance, ambiente, fecha, responsable y limitaciones. Una respuesta incompleta mantiene el caso bloqueado.

- Sólo se permite un ambiente local o aislado, URL loopback y aliases `qa-f8-*` aprobados.
- No se permite legacy, producción, pagos reales, correo, Jitsi real, proveedor externo, secretos, credenciales reales ni datos personales.
- Esta guía no autoriza crear fixtures, llamar APIs autenticadas, ejecutar carga, backup, restore, rollback, migraciones, reinicios o replays.
- El resultado futuro debe usar el esquema de `evidence/fase8/RESULTADOS_E2E_TEMPLATE.json`; no se marca `executed` o `approved` antes de la ejecución autorizada.

## QA — runner, fixtures y criterio de aceptación

**Gate:** `F8-QA-001`  
**Debe entregar:** navegador y versión objetivo, URL loopback, commit/artefacto, viewports, alias de fixture autorizado, procedimiento de limpieza aprobado, responsable y formato de captura/a11y.

**Desbloquea para ejecución controlada:** `E2E-PUB-01`, `E2E-GAM-01`, `E2E-ACA-01`, `E2E-AUL-01`, `E2E-ADM-01` y `E2E-ERR-01`; los demás casos P0/P1 que dependan del mismo fixture deben conservar su gate individual.

**Criterio mínimo:** cada caso guarda ID, hora, URL loopback, alias sintético, HTTP/evento observado, resultado, limitación, responsable y evidencia sin secretos. QA no declara paridad legacy mediante esta aprobación.

## Seguridad — identidad, medios, URLs y proveedores

**Gate:** `F8-SEC-001`  
**Debe entregar:** semántica esperada para 401/403/404, política de sesión revocada, reglas de URL/media permitidas, tratamiento de evidencia sensible y decisión explícita sobre MFA/recuperación/proveedores.

**Desbloquea para ejecución controlada:** `NEG-ROLE-403`, `NEG-OWNERSHIP`, `NEG-MEDIA-URL`, `NEG-SESSION-REVOKED`, `NEG-SIGNALR-THIRD-PARTY`, además de los casos `MED-01` y `RT-02` cuando QA aporte fixture.

**Criterio mínimo:** las pruebas negativas no descargan desde proveedores ni usan token, cookie, contraseña, URL externa o archivo real. Cualquier cambio de CSP, middleware, política, hub o servicio pertenece a Fase 5, no a Fase 08.

## DBA — recuperación, RPO/RTO y reversa

**Gate:** `F8-DBA-001`  
**Debe entregar:** aprobación de copia aislada, identificador del backup, método de restore, evidencia de rollback, RPO/RTO medidos, ventana, responsable y resultado en un registro fechado externo. La plantilla `DBA_RESTORE_EVIDENCE_TEMPLATE.json` debe pasar de pendiente sólo con evidencia verificable.

**Desbloquea para ejecución controlada:** `backup-restore-preflight` y `migration-rollback-drill` en ambiente aislado.

**Criterio mínimo:** no se ejecuta backup, restore, rollback, migración ni cambio de datos desde Fase 08. Si falta un campo, el drill queda pendiente.

## Infraestructura — carga, observabilidad y realtime

**Gate:** `F8-INF-001`  
**Debe entregar:** host aislado, límite de VU, ventana, métricas de API/realtime/outbox, alertas, criterio de aborto, estrategia de backplane y responsable de rollback.

**Desbloquea para ejecución controlada:** baseline de carga, `RT-01`, pruebas de reconexión/control de backplane y alertas operativas, siempre tras fixture QA y decisión de Seguridad.

**Criterio mínimo:** no se carga legacy, producción, proveedores, Jitsi real ni una base no aislada. Una desviación o health no listo detiene la ejecución y preserva sólo metadatos no sensibles.

## Producto/Legal — reglas que no pueden inferirse

**Gate:** `F8-BIZ-001`  
**Debe entregar:** regla aprobada de desempate/ranking, privacidad/visibilidad, pago/reembolso, Jitsi/proveedor y, si solicita comparación visual, capturas saneadas autorizadas.

**Desbloquea para ejecución controlada:** `TOR-01`, `PAY-02`, `TRN-02`, `SOC-01`, contratos de proveedor y cualquier evaluación de paridad visual. No autoriza por sí mismo ejecutar proveedor ni acceder a legacy.

## Cierre por solicitud

1. Asociar la respuesta al gate y a los casos exactos del manifiesto.
2. Confirmar que todos los datos son `qa-f8-*`, sintéticos y desechables.
3. Confirmar los límites y el responsable de interrupción.
4. Registrar sólo después de ejecución autorizada en un ledger fechado.
5. Mantener un caso como bloqueado si falta aprobación, fixture, host aislado, decisión funcional o evidencia de recuperación.

