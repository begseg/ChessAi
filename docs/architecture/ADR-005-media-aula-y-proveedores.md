# ADR-005 — Media, aula virtual, Jitsi y pagos

Estado: **parcialmente bloqueado por decisiones de proveedor** — 2026-11-05.

## Contexto

Academia/Aula ya posee agregados de Academia, Curso, Oferta, Matrícula, Sesión, asistencia, mensajes, tareas, rúbricas, grabaciones y retención. Las imágenes y avatares se validan antes de escritura local. Jitsi se configura por opciones y la sala moderna se expone después de autorización/estado, pero Fase 01 no demuestra autorización del proveedor (`CON-017`). Los pagos actuales representan referencia/revisión manual, no un proveedor aprobado (`CON-010`).

## Decisión

Academy es dueño de Academia→Curso→Oferta→Matrícula→Aula; Media es un servicio técnico con metadatos, propietario, clasificación, hash, tamaño/tipo permitido, autorización de descarga y política de retención. La referencia de archivo no se considera prueba de autorización. Jitsi será un adaptador con sala opaca, JWT/ACL, ciclo de vida, rotación y auditoría aprobados; no se deriva una sala pública predecible desde datos de negocio.

Pagos se modelan como dominio separado: intención/referencia, estado, importe/moneda, idempotency key, proveedor, webhook firmado, consulta autoritativa, conciliación, crédito/reembolso y auditoría. La revisión manual existente no se presenta como gateway ni como paridad.

## Alternativas rechazadas

- Guardar archivos como rutas públicas sin propietario/política.
- Confiar en un parámetro cliente de Jitsi para rol de moderador.
- Conectar sandbox/gateway sin firma, secreto gestionado, reversa y conciliación.
- Portar carga de aula legacy sin límites y autorización probados.

## Consecuencias

La API no debe ampliar media/pagos hacia proveedor externo hasta aprobación. Grabaciones y chunks conservan retención auditable, pero requieren límites de cuota/antimalware/almacenamiento de producción. Las capacidades de aula deben probarse por docente, alumno matriculado, propietario y denegado.

## Dependencias

`F2-P0-EXTERNAL-OPERATIONS`: Seguridad, Infraestructura, Producto, Finanzas, DBA y QA deben aprobar proveedor, secretos, datos, ACL/JWT, retención, sandbox, webhook y fixture. Ninguna decisión se infiere desde legacy.

## Evidencia

`server/Chess.Api/Controllers/AcademiesController.cs`; `server/Chess.Api/Controllers/ClassroomRecordingsController.cs`; `server/Chess.Infrastructure/Integrations/JitsiOptions.cs`; `server/Chess.Application/Abstractions/IAcademyPaymentService.cs`; `evidence/AUDITORIA_JITSI_ESTATICA_FASE_01_20261104.md`; `evidence/PRIORIDADES_FASE_02_20261104.json`.
