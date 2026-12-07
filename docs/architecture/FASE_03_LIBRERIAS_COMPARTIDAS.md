# Fase 03 — Librerías compartidas ChessFace

Fecha: 2026-11-05 (America/Lima)  
Estado: implementación local verificada; no equivale a paridad legacy ni a cierre funcional.

## Propósito y límite

Esta fase reduce duplicación de cliente sin cambiar la presentación aprobada de frontoffice ni mover reglas autoritativas al navegador. El árbol legacy no se modifica ni se usa como dependencia de ejecución. Las utilidades descritas aquí son del sistema nuevo y no prueban una equivalencia con legacy.

## Inventario antes y después

| Área | Antes de este corte | Después de este corte | Límite |
| --- | --- | --- | --- |
| Marcado HTML de cuadrícula | `PracticeChessBoard` y `ClassroomChessBoard` producían su propia cuadrícula. | Un único `SharedChessBoard` produce `practice-board`/casillas/coordenadas/piezas/anotaciones. | Los contenedores siguen siendo dueños de reglas y persistencia. |
| Modos de consumo | El propósito se infería del componente que envolvía el tablero. | Modo explícito `read`, `practice`, `game`, `analysis`, `classroom` o `exercise`. | El modo describe intención de UI; no otorga permisos. |
| FEN/PGN local | Varias rutas creaban directamente instancias de `chess.js`. | `chessNotation.ts` centraliza creación validada, FEN, PGN, SAN y UCI para previsualización local. | La aceptación y persistencia siguen pasando por API/motor .NET. |
| SignalR | Cada consumidor construía su propio builder/autenticación/reconexión base. | `createAuthenticatedHubConnection` y `createPublicHubConnection` concentran URL, token en memoria cuando corresponde, reconexión y nivel de log. | Los eventos, grupos, recuperación e idempotencia continúan perteneciendo al flujo. |
| Preferencias de presentación | Valores duplicados por defecto y sin fallback explícito de almacenamiento. | Contrato normalizado y fallback local de orientación/reducir movimiento. | Tema, idioma y sonido no se inventaron: requieren decisión de Producto/UX/Accesibilidad. |

La auditoría posterior encuentra una sola producción de la clase `practice-board` en `SharedChessBoard` y una sola ubicación que construye `HubConnectionBuilder`: `realtimeClient`. Los consumidores siguen siendo responsables de sus suscripciones, grupos, recuperaciones y comandos.

## Tablero compartido

`SharedChessBoard` es presentacional y accesible: conserva el grid, foco nativo por botón, etiquetas de pieza/casilla, coordenadas, orientación, promociones manejadas por el contenedor y anotaciones visibles. No llama HTTP, SignalR ni modifica una posición.

| Consumidor prioritario | Modo | Dueño de interacción y autoridad |
| --- | --- | --- |
| Práctica | `practice` | `PracticeChessBoard`; valida la jugada por API antes de conservarla. |
| Partida/replay | `game` | `GameReplayPage`; juego, reloj y persistencia son autoritativos en servidor. |
| Variantes de estudio | `analysis` | `StudyVariationsPage`; la línea propuesta se revisa por contrato de estudios al guardar. |
| Aula docente/alumno | `classroom` | `AcademyPage`, `TeacherPage`, `AdminClassroomPage`; revisión y anotaciones pasan por API/hub autorizados. |
| Puzzles/Rush/Battle/actividad | `exercise` | `TrainingPage` y tareas de academia; puntaje e intentos los decide servidor. |

## Notación y motor

`chessNotation.ts` normaliza la previsualización del cliente y expone `createChessPosition`, `isValidFen`, `applyChessMove` y `normalizePgn`. La salida de movimiento contiene `fen`, `pgn`, `san` y `uci`. La versión actual de `chess.js` conserva cabeceras PGN estándar y resultado `*`; se documenta para evitar que una comparación textual pierda metadatos.

La frontera autoritativa ya es `IChessRulesEngine` e `IChessAnalysisService` en .NET. `ChessAnalysisService` limita concurrencia, timeout y líneas y usa el perfil determinista configurado; no arranca Stockfish ni un proveedor externo. Cualquier proveedor, profundidad objetivo, variantes y corpus PGN histórico requiere aprobación y prueba específica.

`CON-009` permanece abierto: las diferencias de importación/normalización de PGN/SAN de legacy no se resolvieron ni se declararon equivalentes. Requiere fixture anonimizado autorizado, capturas por caso y decisión Producto/QA/Arquitectura.

## Preferencias y transporte

Las preferencias locales sólo almacenan `boardOrientation` y `reducedMotion` bajo `chessface.preferences.v1`; no almacenan token, rol, identidad, permisos ni secreto. Al existir sesión, el contrato de `/session/preferences` sigue siendo fuente sincronizada; si no está disponible, el cliente usa únicamente el fallback no sensible. Al expirar sesión, la identidad/tokens se limpian y se conserva sólo esa preferencia de presentación normalizada.

`apiClient` continúa siendo el punto HTTP único, con token sólo en memoria y limpieza ante 401. `createAuthenticatedHubConnection` aplica el mismo principio para SignalR. Esta fase no declara completo un protocolo global de correlación, reintentos de escritura o claves de idempotencia: cada comando debe seguir usando su protección servidor y esas mejoras siguen en el backlog de calidad/operación.

## Verificación reproducible

Ejecutar desde la raíz:

```powershell
pwsh ./scripts/Test-Phase3SharedLibraries.ps1
npm run test --prefix apps/chess-web -- --reporter=dot
npm run build --prefix apps/chess-web
```

El verificador estructural prueba la existencia de las fronteras, de los cinco consumidores prioritarios y de la abstracción de motor. Las pruebas React cubren FEN/PGN, modo/etiquetas/orientación del tablero y fallback seguro de preferencias. Ninguna de estas pruebas carga, modifica o ejecuta legacy.

## Pendientes deliberados

- Acordar tema, idioma, sonido y variantes de tablero con Producto/UX/Accesibilidad.
- Definir proveedor de motor si se aprueba; conservar límites, cancelación y fallback determinista.
- Ejecutar el corpus de paridad PGN/FEN sólo con fixtures/capturas legacy autorizados y QA.
- Completar errores tipados, correlación, reintentos seguros e idempotencia transversal bajo Fase 19.
