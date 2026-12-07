# ADR-002 — Identidad, sesión y autorización por recurso

Estado: **decidido con dependencias externas** — 2026-11-05.

## Contexto

El sistema nuevo tiene cuentas locales, hash de contraseña, JWT de vida corta, refresh token en cookie `HttpOnly`, `RefreshSessions`, `SessionVersion`, revocación y roles `Player`, `Teacher`, `AcademyOwner`, `Administrator`. La API impone fallback autenticado y políticas de backoffice. Fase 01 confirmó que la sesión legacy no es intercambiable y que su flujo social contiene una señal insegura (`CON-005`, `CON-013`, `CON-016`).

## Decisión

La identidad canónica es exclusivamente la del sistema nuevo. El access token se mantiene sólo en memoria del cliente; el refresh token rotado se conserva en cookie `HttpOnly`, `Secure` fuera de desarrollo, `SameSite=Strict`, con hash persistido, familia, expiración, revocación y auditoría. El `session_version` se valida en cada bearer y hub; la modificación de roles, estado o cierre de sesión invalida sesiones vigentes.

La autorización se evalúa en servidor por rol **y recurso**. Roles globales habilitan capacidades; la pertenencia a Academia, Oferta, Matrícula, Aula, Partida o Torneo decide acceso al recurso. React `RequireRole` es sólo UX. Backoffice queda bajo políticas separadas y toda escritura autenticada produce auditoría. MFA, login social, consentimiento/versionado y correo transaccional quedan fuera hasta aprobación formal.

## Alternativas rechazadas

- Reutilizar cookie, token, contraseña o sincronización legacy.
- Autorizar sólo por ruta o sólo desde el guard de React.
- Emitir refresh token en almacenamiento web accesible a JavaScript.
- Incorporar proveedor social o MFA sin decisiones de Producto, Legal y Seguridad.

## Consecuencias

No habrá migración de sesión. Un futuro vínculo de cuenta será un caso de uso nuevo, revocable, auditado y con consentimiento; nunca un puente de secretos. Las decisiones de rol/recurso se concentran en servicios Application antes de acceso a datos. La matriz de permisos deberá enumerar acción, rol, propiedad, condición y denegación esperada.

## Dependencias

`F2-P0-IDENTITY-BOUNDARY`: aprobación Seguridad/Producto/Legal/QA para proveedor, consentimiento, recuperación de correo, vínculo/cohorte y matriz de rutas. MFA requiere decisión de negocio y threat model; no se presume requisito.

## Evidencia

`server/Chess.Api/Program.cs`; `server/Chess.Api/Controllers/AuthController.cs`; `server/Chess.Application/Identity/AuthenticationService.cs`; `server/Chess.Infrastructure/Persistence/Configurations/UserAccountConfiguration.cs`; `server/Chess.Infrastructure/Persistence/Configurations/RefreshSessionConfiguration.cs`; `evidence/FASE_02_IDENTIDAD_AUTORIZACION_20261104.md`; `evidence/CONTRATO_PUENTE_IDENTIDAD_LEGACY_20261104.md`.
