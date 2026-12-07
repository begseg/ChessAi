# Runbook operativo de torneos

Fecha de corte: 2026-11-24 (America/Lima)  
Alcance: ChessAI `local` y ambientes nuevos autorizados. Legacy permanece sólo lectura.

## 1. Señales y acceso

El diagnóstico de torneos es de sólo lectura y requiere `Administrator` o `Architect`:

- `GET /health/ready`: disponibilidad general.
- `GET /api/v1/admin/operations/metrics`: volumen, latencia y errores por plantilla de ruta; nunca incluye identificadores ni query strings.
- `GET /api/v1/admin/operations/tournaments/readiness`: estado consolidado de Suizo y Arena, con alertas y acción de recuperación.

Estados esperados:

- `Healthy`: no existe evidencia de trabajo operativo pendiente.
- `Warning`: hay un vencimiento o una conciliación idempotente pendiente.
- `Critical`: existe una referencia inconsistente o un Suizo en ejecución sin ronda activa.

## 2. Alertas

| Código | Significado | Primera acción segura |
| --- | --- | --- |
| `tournament.arena_lobby_stale` | Participante esperando con heartbeat vencido | Ejecutar el vencimiento idempotente de lobbies y volver a consultar. |
| `tournament.arena_game_reference_orphaned` | Participante apunta a una partida ausente o terminal | Detener nuevos emparejamientos, conservar evidencia y revisar partida/participante antes de una reparación versionada. |
| `tournament.swiss_round_missing` | Torneo Suizo `Running` sin ronda activa | Reintentar `Pair`; la operación recupera una ronda existente o crea exactamente la que falta. |
| `tournament.round_completion_pending` | Ronda activa sin emparejamientos abiertos | Reintentar conciliación de ronda; no insertar manualmente otra ronda. |

## 3. Recuperación por escenario

### Suizo sin ronda activa

1. Capturar el diagnóstico y los buckets de `metrics`.
2. Confirmar que el torneo sigue `Running` y que no existe otra operación concurrente.
3. Ejecutar una sola vez `POST /api/v1/admin/tournaments/{id}/pair` con Administrador/Arquitecto.
4. Aceptar `RondaActivaRecuperada` como éxito idempotente; no repetir si ya existe una ronda activa.
5. Consultar rondas, clasificación, estado en vivo y readiness.

### Arena con lobby vencido

1. El dispatcher ejecuta el vencimiento idempotente; no borrar participantes.
2. Confirmar que sólo los heartbeats vencidos quedaron fuera del lobby.
3. Los participantes con partida activa no deben ser expulsados.
4. Consultar readiness hasta eliminar la advertencia.

### Referencia Arena huérfana

1. Suspender emparejamientos del torneo afectado.
2. Conservar IDs y timestamps en un incidente restringido; no exponerlos en métricas.
3. Verificar el estado durable de partida, participante, pairing y ronda.
4. Preparar una reparación versionada, transaccional y repetible con prueba sobre copia aislada.
5. No ejecutar SQL ad hoc ni limpiar `ActiveArenaGameId` sin reconciliar resultado, puntos, rating y outbox.

### Desconexión de espectador o chat

1. El cliente vuelve a consultar snapshot/historial HTTP durable.
2. Reconecta al hub y vuelve a unir el grupo exacto torneo/partida.
3. La revisión/event ID evita interpretar un replay como estado nuevo.
4. No reiniciar API ni eliminar mensajes para resolver una desconexión individual.

## 4. Gate reproducible TOR-TST

Ejecutar desde la raíz:

```powershell
pwsh -File .\scripts\Test-TournamentOperationalGate.ps1
```

El gate ejecuta dominio, la regresión API/SignalR completa, la regresión React completa y builds Release/Vite. Incluye 150 lecturas concurrentes verificadas contra métricas acotadas, persistencia entre scopes independientes, recuperación tras desconexión, dos ciclos Arena, cupo concurrente, retiro/reingreso, invitación privada, histórico finalizado, bye/impares/empate y prevención de rival repetido.

Un fallo bloquea el cierre. El gate no migra, no publica, no modifica legacy y no realiza una reparación.

## 5. Reversa

- Los cambios de este corte no agregan esquema ni migración.
- La reversa de código consiste en restaurar el artefacto anterior validado.
- Antes de una reversa compartida se conserva backup y evidencia de partidas/rondas en curso.
- La reversa nunca convierte ratings, borra chats o elimina inscripciones.
- Restaurar una base requiere el procedimiento aprobado de copia aislada, RPO/RTO y validación posterior; este runbook no autoriza por sí mismo esa operación.

## 6. Criterio de cierre

TOR-TST sólo está cerrado cuando el gate completo queda verde, los endpoints de diagnóstico no exponen datos personales, las alertas incluyen una acción segura, el runbook está validado y no existen fixtures desactualizados ocultos.
