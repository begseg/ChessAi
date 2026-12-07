# ADR-001 — Plataforma, frontend y API versionada

Estado: **decidido** — 2026-11-05.

## Contexto

La solución actual compila una SPA React 19/Vite/TypeScript y una API ASP.NET Core .NET 10 con Controllers, contratos `Chess.Contracts.V1`, EF Core 10 y SQL Server. `Program.cs` sirve la SPA compilada, expone `/api/v1`, hubs `/hubs/*`, health checks y OpenAPI sólo en desarrollo. El inventario Fase 01 identifica 548 elementos legacy y 22 contradicciones sin resolución; por ello el árbol legacy no es una arquitectura importable.

## Decisión

Mantener un **monolito modular** con un único origen para SPA, API y hubs. La API conserva Controllers y DTOs versionados bajo `/api/v1`; no expone entidades EF ni `IQueryable`. React se organiza por rutas y features, Redux sólo para estado de sesión/preferencias compartidas y Axios como borde HTTP. La fidelidad visual aprobada del frontoffice se preserva en componentes/rutas React; no se reutiliza Templex, JavaScript legacy ni HTML de legacy como dependencia runtime.

Cada endpoint público o autenticado debe tener contrato tipado, validación, error `ProblemDetails`, pruebas de integración y una decisión explícita si deriva de un contrato legacy ambiguo. Las rutas legacy no son aliases automáticos: `CON-014` y `CON-015` requieren aprobación Producto/QA/UX/Seguridad.

## Alternativas rechazadas

- Microservicios por entidad: aumenta despliegue, consistencia y observabilidad sin evidencia de necesidad.
- SPA y API en orígenes distintos en producción: introduce CORS/cookies innecesarios.
- Exponer EF/consultas genéricas: rompe contratos, autorización y control de datos.
- Portar PageTemplates/Templex: traslada acoplamiento, vulnerabilidades y contratos sin aprobar.

## Consecuencias

Los módulos se comunican mediante Application/Contracts y eventos internos, no mediante llamadas HTTP locales. La capa API puede componer Infrastructure en el arranque, pero Controllers/Hubs no deben consultar tablas directamente salvo adaptadores de infraestructura documentados transitorios. Las rutas públicas conservan comparación visual y accesibilidad antes de ser declaradas equivalentes.

## Dependencias

Producto/QA/UX deben resolver `CON-014`; Seguridad/Producto/QA deben aprobar matriz de rutas/roles de `CON-015`. Las versiones de paquetes se actualizan sólo con revisión de compatibilidad y pruebas completas.

## Evidencia

`ChessModern.sln`; `apps/chess-web/package.json`; `apps/chess-web/src/app/router.tsx`; `server/Chess.Api/Program.cs`; `CODEX-DEVELOPER.md`; `evidence/PRIORIDADES_FASE_02_20261104.json`.
