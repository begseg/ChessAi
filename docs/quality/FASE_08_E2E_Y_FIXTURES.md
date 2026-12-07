# Fase 08 — E2E, regresión y fixtures sintéticos

## Límites de ejecución

Los E2E sólo usan un host loopback y cuentas/entidades con prefijo `qa-f8-`. No pueden llamar legacy, Jitsi, correo, pagos, almacenamiento externo ni URLs no locales. Si un escenario precisa alterar un contrato o componente funcional, se registra como brecha de Fase 5 y no se implementa aquí.

## Conjuntos sintéticos

| Fixture | Contenido | Uso | Limpieza |
| --- | --- | --- | --- |
| `qa-f8-admin` | Administrator temporal de proceso | Backoffice y auditoría | Sólo registros de `chess_local`; borrar sólo mediante procedimiento aprobado |
| `qa-f8-owner-a/b` | Dos propietarios de academia aislados | Ownership y datos cruzados | Marcar como desechable; no usar correos reales |
| `qa-f8-teacher/student/outsider` | Docente, alumno matriculado y tercero | Aula, asistencia, chat y SignalR | Sesión/cursos sintéticos locales |
| `qa-f8-player-a/b/c` | Dos participantes y un tercero | Juego, desafío, torneo, Battle y privacidad | Partidas de prueba locales |
| `qa-f8-media.png` | PNG mínimo permitido y texto con extensión falsa | Carga/validación de medios | Archivo temporal fuera de legacy |

## Escenarios Playwright propuestos

| ID | Superficie | Recorrido | Aserciones visuales y accesibles | Estado |
| --- | --- | --- | --- | --- |
| E2E-PUB-01 | Frontoffice público | `/` → CTA → `/registro` → `/login` | Header con `BrandLogo`, foco visible, título único, navegación por teclado, sin error de consola | Preparado; ejecutar contra host listo |
| E2E-GAM-01 | Juego | login → desafío → aceptación → `e2-e4` → replay | Tablero anuncia turno/estado; botones deshabilitados durante envío; replay no abre hub terminado | Preparado; reutiliza cuentas sintéticas |
| E2E-ACA-01 | Academia | admin → academia → curso → oferta → matrícula | Grilla, detalle y edición no coexisten indebidamente; etiquetas/formularios accesibles | Preparado; no incluye pago externo |
| E2E-AUL-01 | Aula | docente abre sesión; alumno asiste; ambos chat/pizarra | Estados Open/Closed legibles, chat no expone tercero, iframe Jitsi no se carga sin sala válida | Preparado; Jitsi real excluido |
| E2E-ADM-01 | Backoffice | Player visita deep link admin; admin opera catálogo | Redirección o error controlado; acciones etiquetadas; modal de resultado anunciado | Preparado |
| E2E-ERR-01 | Errores y responsive | 320/768/1440 px, API 401/403/409 simuladas y ruta API inexistente | Sin scroll horizontal crítico, foco retenido, mensaje claro sin secreto y contrato de error API definido | Responsive público verificado localmente por Fase 5 (320 px sin overflow); ruta API inexistente responde actualmente fallback SPA 200/HTML (`F8-API-001`) y el mock de red aislado sigue pendiente |

Los smokes Playwright aislados `scripts/fase8/e2e/public-safety.spec.ts`, `public-accessibility.spec.ts` y `public-runtime.spec.ts` ejecutan actualmente la parte anónima de `E2E-PUB-01`, el deep link no autenticado de `E2E-ADM-01`, el salto de teclado a `main`, el título semántico de registro y la inspección de errores de consola/página en landing y registro. El criterio responsive público ya fue observado sin overflow a 320 px en el corte local de Fase 5; no acredita paridad visual legacy. La ausencia total de errores runtime permanece como `fixme`: `ui-icons` intenta un estilo inline bloqueado por CSP (`F8-RUN-001`) y el refresh anónimo 401 aparece en consola (`F8-RUN-002`). Las fronteras autenticadas y errores simulados permanecen pendientes de fixtures aprobados.

`Invoke-Fase8PublicRuntimeObservation.ps1` permite volver a observar esos dos hallazgos mediante navegación anónima a `/` y `/registro`, sin acciones de formulario. La observación vigente devolvió 200 en ambas rutas y cuatro errores de consola: dos ocurrencias de cada hallazgo. Es un diagnóstico, no un cambio de CSP, autenticación o contrato.

Antes de registrar cualquier ejecución autenticada, QA debe copiar el esquema de `evidence/fase8/RESULTADOS_E2E_TEMPLATE.json` a un artefacto fechado y conservar un único resultado por caso, con URL loopback, alias de fixture, resultado HTTP/evento, limitación y ruta de evidencia. La plantilla queda intencionalmente sin ejecuciones; `Test-Fase8EvidenceLedger.ps1` comprueba su correspondencia uno a uno con los 22 casos P0/P1, sin crear datos ni iniciar un navegador.

El diagnóstico anónimo `Invoke-Fase8ResponsiveDiagnostics.ps1` confirmó históricamente el bloqueo de `E2E-ERR-01` y localizó el header (`cf-header-actions` y `mobile-menu`). El corte Fase 5 posterior conservó logotipo, registro y menú, y verificó viewport 320 px con `scrollWidth` 320 y sin ofensores. No acredita paridad visual legacy ni reemplaza capturas QA.

## Evidencia visual y a11y

1. Captura por breakpoint antes/después de la acción, con viewport y navegador anotados.
2. Recorrido de teclado: `Tab`, `Shift+Tab`, `Enter`, `Escape`; no debe existir trampa de foco.
3. Auditoría automatizada a11y cuando el runner aprobado esté disponible; registrar versión, reglas y excepciones justificadas.
4. La comparación con legacy requiere fixture/captura autorizada de Fase 1; estas pruebas no la sustituyen.

## Criterios de regresión

- Playwright/Vitest no deben depender de orden de ejecución ni de identificadores fijos.
- Los selectores deben privilegiar rol, etiqueta y texto visible; `data-testid` sólo para estados sin semántica.
- Un fallo debe conservar traza, screenshot y video local; nunca token, contraseña, conexión SQL ni payload sensible.

