# Fase 08 — Automatización negativa segura

El script `Invoke-Fase8AnonymousAuthorizationProbe.ps1` ejecuta únicamente solicitudes `GET` anónimas contra el host loopback indicado. No registra usuarios, no persiste datos, no usa token, no llama legacy y no prueba proveedores.

| Vector automatizado | Ruta | Resultado exigido |
| --- | --- | --- |
| Sesión privada | `/api/v1/session` | 401 |
| Historial de partidas | `/api/v1/games/mine` | 401 |
| Aprendizaje del alumno | `/api/v1/learning/mine` | 401 |
| Resumen administrativo | `/api/v1/admin/summary` | 401 |
| Batches XML administrativos | `/api/v1/admin/migration/xml/staging` | 401 |
| Pagos administrativos | `/api/v1/admin/payments` | 401 |
| Bootstrap público | `/api/v1/public/bootstrap` | 200 |
| Ranking público | `/api/v1/public/rankings/standard` | 200 |

Los vectores de rol, ownership, URL/media, sesión revocada y SignalR requieren un fixture autenticado desechable y se conservan como casos `NEG-*` en el corpus. Se ejecutarán sólo cuando QA apruebe los datos sintéticos y el runner de Fase 5 esté estable. No se los reemplaza con resultados anónimos.

`scripts/fase8/Test-Fase8NegativeCoverage.ps1` valida sin ejecutar HTTP que cada vector `NEG-*` tenga actor, acción, resultado, requisito de fixture, caso P0/P1 asociado, amenaza cubierta y gate QA/Seguridad/Infraestructura. No desbloquea ni simula los casos autenticados.

`scripts/fase8/Invoke-Fase8PublicErrorProbe.ps1` realiza un único `GET` loopback a una ruta API inexistente. Acepta como observación verificable un `404` API o el fallback SPA `200`/HTML; el segundo resultado es el hallazgo `F8-API-001`, no una aprobación del contrato de errores y requiere decisión/corrección fuera de Fase 8.

