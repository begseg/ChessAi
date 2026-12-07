# Handoff - reorganización y estado de ChessAI

**Fecha:** 2026-11-10 (America/Lima)  
**Propósito:** permitir que otro chat continúe el trabajo sin reconstruir la estructura, límites ni estado operativo.

## Límites no negociables

- `D:\EVOLVER\chess.desa.evolverapps.com` y toda base legacy son estrictamente de **solo lectura**.
- `chess_local` es la única base de datos escribible del sistema nuevo.
- No copiar credenciales legacy ni secretos a código, documentación, evidencias o bitácoras.
- La documentación funcional e inventario se evalúan como implementación local; no equivalen a paridad aprobada, go-live ni aceptación de proveedores externos.

## Reorganización realizada

### Documentación

La fuente física de documentación ahora está dentro de `documentacion`:

| Ubicación canónica | Contenido |
|---|---|
| `documentacion/sistema/guias` | Arquitectura, calidad y guías QA funcionales A-M y plataforma. |
| `documentacion/sistema/gobierno_y_operacion` | Bitácora, inventario funcional, plan/estado de migración, DXT, guías locales y este handoff. |
| `documentacion/legacy/inventario_y_analisis` | Inventarios, mapas, dependencias, diccionario, paridad y workflows del ambiente de referencia. |
| `documentacion/legacy/ingenieria_inversa_migracion_2026_10_31` | Ingeniería inversa y plan de migración extraído del legacy. |

Las rutas históricas de documentación en raíz y `docs` son enlaces de compatibilidad. No duplican el contenido. Deben conservarse mientras scripts, enlaces y documentación existente las sigan usando.

### Sistema, artefactos y código

| Ubicación canónica | Contenido |
|---|---|
| `sistema/codigo/aplicaciones/apps` | Frontoffice/backoffice React. |
| `sistema/codigo/backend/server` | API ASP.NET Core, Domain, Application, Infrastructure y Contracts. |
| `sistema/codigo/pruebas/tests` | Pruebas de dominio e integración. |
| `sistema/automatizacion/scripts` | Scripts locales, smokes y utilidades de operación. |
| `sistema/automatizacion/tools` | Herramientas auxiliares, incluido el migrador local. |
| `sistema/dependencias/node_modules` | Dependencias locales de Node. |
| `sistema/temporal/tmp` | Temporales de trabajo. |
| `sistema/operacion/compilacion` | Binarios/outputs de build y verificación. |
| `sistema/operacion/evidencia` | Artifacts, evidence y output, incluidos PDFs. |
| `sistema/artefactos/ChessAI-build-verification` | Artefacto de verificación que antes estaba fuera de `ChessAI`. |
| `sistema/referencias_generadas` | `Chess.Application` y `Chess.Contracts` que antes estaban fuera de `ChessAI`. |

Las rutas de raíz `apps`, `server`, `tests`, `scripts`, `tools`, `node_modules`, `tmp`, `artifacts`, `evidence`, `output`, `build-*` y directorios de verificación son enlaces de compatibilidad. Mantenerlas evita romper `ChessModern.sln`, scripts y comandos existentes.

`AGENT.md`, `AGENTS.md`, `.gitignore`, `.editorconfig`, `ChessModern.sln`, `Directory.Build.props`, `global.json`, `dotnet-tools.json` y los archivos de configuración local permanecen en la raíz porque son puntos de entrada convencionales del repositorio y de .NET.

## Estado de servicios al cierre

- `Chess.Api` que escuchaba en `http://localhost:5080` fue detenido por solicitud del usuario antes de mover las carpetas.
- No se detuvo IIS Express/legacy ni procesos ajenos a ChessAI.
- No hubo servidor Vite escuchando en `http://localhost:5173` durante el cierre.

Para volver a levantar el ambiente local, desde la raíz de `ChessAI`:

```powershell
dotnet run --project server/Chess.Api
npm run dev --prefix apps/chess-web
```

Los enlaces de compatibilidad permiten usar esos comandos sin cambiar rutas. Los servicios usan `chess_local`; confirmar user-secrets locales antes de iniciarlos. No incluir secretos en salidas de consola o documentos.

## Verificación posterior a la organización

Ejecutado con el API detenido:

```powershell
dotnet build ChessModern.sln --no-restore --nologo
```

Resultado: **correcto, 0 advertencias y 0 errores**. Se verificó además que las rutas de compatibilidad para código, artefactos y documentación resuelven correctamente.

## Estado funcional registrado

- El inventario funcional vigente se encuentra en `documentacion/sistema/gobierno_y_operacion/INVENTARIO_FUNCIONAL_IMPLEMENTACION.md`.
- El último resumen PDF se encuentra bajo `sistema/operacion/evidencia/output/pdf`.
- Las guías QA por grupo están en `documentacion/sistema/guias/validacion_funcional`.
- El inventario reportaba **99% de implementación local**, 103 capacidades inventariadas y 98 al 100% en el último PDF. Revisar el inventario antes de repetir el porcentaje: el código puede haber cambiado después de ese corte.
- Las integraciones reales con proveedores, la paridad legacy formal, backups aprobados, producción y go-live continúan siendo gates externos aunque el flujo local esté implementado.

## Cómo continuar de forma segura

1. Leer `AGENT.md` desde la raíz; sus rutas históricas funcionan mediante enlaces de compatibilidad.
2. Consultar la bitácora e inventario en `documentacion/sistema/gobierno_y_operacion`.
3. Mantener legacy en solo lectura y usar sólo `chess_local` para escrituras/migraciones EF.
4. Antes de reorganizar más, comprobar procesos locales y puertos. Si la API o Vite están activos, detener únicamente los procesos de ChessAI con autorización del usuario.
5. Si se eliminan los enlaces de compatibilidad en el futuro, actualizar primero solución, scripts, documentación y automatizaciones; no borrarlos de forma masiva.
