# Paridad de rating por ritmo — corte de evidencia 2026-11-03

## Alcance y frontera

Las fuentes bajo `D:\EVOLVER\chess.desa.evolverapps.com` se inspeccionaron exclusivamente en lectura. Este documento no autoriza importación de ratings ni cambia el comportamiento de Elo del sistema nuevo.

## Evidencia legacy

| Evidencia de solo lectura | Hallazgo verificable | Implicación nueva |
| --- | --- | --- |
| `XMLModelProvider/Templex/Packages/Chess/Views/Profile/Profile.Client.js:107-110` | El perfil representa cuatro pools: `bullet`, `blitz`, `rapid`, `classical`, con Elo y partidas. | El rating estándar único no alcanza paridad visual/funcional. |
| `.../Views/Friends/Friends.Client.js:454,511` | La clasificación social consume `ObtenerTopEloBlitz` y presenta Elo Blitz. | La clasificación debe declarar qué pool consulta; no puede reutilizar silenciosamente el estándar. |
| `Environments/Chess/Workflows/Reusable/ObtenerTopEloBlitz.xml` | Existe un flujo explícito de top Blitz. | Se requiere contrato versionado y permisos para cada ranking de ritmo. |
| `Environments/Chess/Workflows/Reusable/ObtenerContextoEloPartida.xml` | Legacy usa un procedimiento para contexto de Elo de partida. | La asignación de ritmo y liquidación deben ser reglas de dominio nuevas y auditables, no procedimiento copiado. |

## Estado del sistema nuevo

`competition.PlayerRatings` contiene un único rating estándar por jugador. Es el único usado hoy para matchmaking, partidas y el endpoint personal. Los controles admitidos actualmente incluyen `3+0`, `5+3`, `10+0` y `15+10`, pero no existe un mapeo aprobado hacia los cuatro pools legacy.

## Matriz obligatoria antes de implementar

| Decisión | Dueño requerido | Estado |
| --- | --- | --- |
| Regla exacta para asociar cada control `minutos+incremento` a Bullet/Blitz/Rapid/Classical | Negocio / responsable de competición | Pendiente |
| Rating inicial, K-factor, provisionalidad y recálculo por pool | Negocio / QA | Pendiente |
| Tratamiento de partidas históricas sin ritmo reconocible | DBA / negocio | Pendiente |
| Ranking público, privacidad y visualización de pools sin partidas | Negocio / UX | Pendiente |
| Importación, conciliación y reversa de ratings legacy | DBA / negocio | Pendiente |

## Diseño objetivo, no implementado

Una implementación posterior debe crear una entidad de rating por `(UserId, Pace)`, movimientos/rating-changes ligados al pool y partida, migración EF reversible, liquidación idempotente en la misma transacción que el resultado, endpoints personales/públicos autorizados, React de perfil/ranking, pruebas SQL concurrentes y matriz de paridad firmada. Hasta contar con la primera decisión, `PlayerRating` estándar permanece como comportamiento explícitamente no equivalente.
