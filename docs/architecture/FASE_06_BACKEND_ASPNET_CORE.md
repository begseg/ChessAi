# Fase 06 — Backend ASP.NET Core

Fecha: 2026-11-06 (America/Lima)  
Estado: en ejecución. Los cortes de esta fase fortalecen contratos y operaciones locales; no declaran paridad legacy, proveedor externo ni go-live.

## Corte 06.01 — contrato uniforme de rate limiting

La API ya limitaba operaciones de autenticación por IP y por identidad normalizada. Sin embargo, las dos fronteras producían cuerpos `429` distintos y no ambos contenían código estable ni correlación. Eso impedía a clientes, telemetría y soporte tratar el rechazo como una respuesta tipada.

El callback de ASP.NET Core Rate Limiting y `AccountRateLimitFilter` ahora devuelven `application/problem+json` con el mismo contrato: estado `429`, encabezado `Retry-After`, `code = rate_limit.exceeded` y el `correlationId` ya validado por el middleware. El valor de la identidad de autenticación sigue siendo un hash en caché y nunca se expone en la respuesta.

Verificación: Release API e integración correctos; tres pruebas cubren límite por cuenta normalizada, límite por IP y aceptación segura de `X-Correlation-Id`. La guardia `scripts/Test-Phase6Backend.ps1` confirma las fronteras estructurales. No hubo migración EF, cambios de React, acceso legacy ni escritura fuera de `chess_local`.

## Corte 06.02 — autorización HTTP con errores tipados

Las rutas API protegidas respondían `401` o `403` mediante la infraestructura de autenticación/autorización, pero no garantizaban el mismo código estable y correlación que los errores de dominio. Los clientes no tenían una forma uniforme de distinguir credenciales ausentes de autorización denegada.

`AuditForbiddenWriteAuthorizationHandler` conserva el desafío Bearer y la auditoría de escrituras denegadas. Para rutas bajo `/api` agrega un `application/problem+json` seguro: `identity.authentication_required` para `401` e `identity.access_denied` para `403`, ambos con el `correlationId` validado. Las negociaciones SignalR no se interceptan, por lo que mantienen su protocolo de transporte.

Verificación: cinco integraciones Release cubren `401` API con `WWW-Authenticate`, `403` de rol, auditoría de escritura denegada y dos negociaciones de hub. No hubo migración EF, cambio de React, acceso legacy ni proveedor externo.

## Corte 06.03 — validación automática con contrato API

Los errores de modelo de `[ApiController]` podían finalizar antes del controlador con un `400` estructuralmente distinto de los errores de dominio, rate limiting y autorización. La configuración de `InvalidModelStateResponseFactory` ahora emite `ValidationProblemDetails` con `application/problem+json`, `request.validation_failed` y el `correlationId` validado, sin alterar las reglas de validación ni revelar datos de cuenta.

Verificación: tres integraciones Release cubren validación automática, correlación y la frontera de credenciales inválidas. No hubo migración EF, cambio de React, acceso legacy ni proveedor externo.
