# Análisis consolidado Legacy vs. ChessAI — porcentajes y tareas

**Fecha de corte:** 2026-12-07 (America/Lima)  
**Objetivo:** reunir en un solo documento el estado porcentual y el trabajo pendiente identificado en los inventarios de paridad existentes.  
**Límite:** legacy y sus bases de datos son fuentes de consulta de sólo lectura. Los porcentajes no autorizan escrituras, migraciones ni publicaciones.

## 1. Cómo interpretar los porcentajes

Este documento separa tres mediciones que no deben mezclarse:

1. **Paridad funcional local:** el flujo está implementado y cuenta con evidencia automatizada/local dentro del alcance de su inventario.
2. **Cobertura visual ChessAI:** las superficies, estados y viewports actuales están verificados; legacy sirve como referencia funcional, no como objetivo obligatorio de igualdad.
3. **Preparación de migración/operación:** existen contratos, decisiones, datos saneados, proveedores y procedimientos para migrar o publicar con seguridad.

Una pantalla evolucionada puede diferir deliberadamente de legacy y permanecer al 100% si conserva su función, responde correctamente y supera la regresión vigente.

## 2. Resumen ejecutivo

| Alcance auditado | Funcional local | Visual comprobado | Estado | Brecha principal |
|---|---:|---:|---|---|
| Torneos | 100% | Incluido sólo en la evidencia específica del inventario; no eleva el global visual | Funcionalmente cerrado | Mantener regresiones y ejecutar la matriz visual global con fixtures equivalentes. |
| Análisis de partidas | 100% | Incluido sólo en su E2E específico | Funcionalmente cerrado | Mantener corpus FEN/PGN, Stockfish y responsive; reconciliar futuras actualizaciones del motor. |
| Interacción compartida del tablero | 100% | Evidencia focalizada de estados e interacción | Funcionalmente cerrado | Mantener pruebas al cambiar temas, piezas, bordes, drag/drop o variantes. |
| Partida rápida PvP | 100% | Matriz específica local de 21 combinaciones | Funcionalmente cerrado | Mantener la matriz de siete variantes y tres viewports al cambiar tablero, assets o CSS. |
| Aula virtual | 100% | 100% en su bloque visual interno | Funcionalmente cerrado | CONS-07 validó docente/alumno, tres estados y cuatro viewports sin desbordes; mantener la matriz como regresión. |
| Bots dentro del inventario de partidas | 100% | Evidencia E2E de las variantes activas | Funcionalmente cerrado | Mantener matriz Worker/UCI y benchmark al actualizar Stockfish, perfiles o variantes. Crazyhouse continúa inactivo y fuera del alcance funcional publicado. |
| FrontOffice completo | **99%** según inventario funcional integral | **100% cobertura visual ChessAI** | Puerta técnica cerrada | ChessAI cubre 60/60 superficies y 135/135 combinaciones; la clasificación equivalente/evolucionada es documental y no reduce el avance. |

### Indicador funcional orientativo

El promedio simple de los ocho inventarios especializados cerrados —Torneos, Análisis, Interacción de tablero, PvP, Aula, Partidas, Bots/variantes y Backoffice/permisos— es:

**100% de implementación funcional local en esos ocho alcances.**

Este promedio es orientativo, no es un porcentaje contractual del sistema completo: no pondera tamaño entre módulos, no incluye todos los dominios administrativos, no sustituye QA de usuarios y no incorpora la puerta visual global.

### Indicador visual autoritativo

**100% de cobertura técnica visual de ChessAI**, según el inventario visual vigente. No se publica un porcentaje global de igualdad con legacy porque varias pantallas fueron evolucionadas intencionalmente.

## 3. Porcentajes por bloque y tareas de cierre

| ID | Bloque | Actual | Meta | Tarea para cerrar | Prioridad | Evidencia de cierre |
|---|---|---:|---:|---|---|---|
| CONS-01 | Torneos | 100% | 100% | Mantener pruebas de creación, elegibilidad, Arena/Suizo, emparejamiento, espectador, rating y recuperación ante cada cambio. | P1 | Suite focalizada, E2E por dos participantes y build reproducible. |
| CONS-02 | Análisis | 100% | 100% | Mantener el corpus FEN/PGN, MultiPV, árbol de variantes, exportación y responsive al actualizar Stockfish o el tablero. | P1 | Corpus completo, pruebas E2E desktop/móvil y benchmark del motor. |
| CONS-03 | Interacción de tablero | 100% | 100% | Proteger clic, drag/drop, pointer táctil, destinos, jaque, última jugada, premove, anotaciones y orientación contra regresiones. | P0 | Suite compartida aprobada en cada consumidor del tablero. |
| CONS-04 | PvP — variantes/apariencia | **100% del bloque; 100% total** | 100% | Cerrado el 2026-12-07. Mantener la matriz automática al modificar variantes, apariencia o responsive. | Cerrado | 7 variantes × 3 viewports; 21 capturas, 21 JSON DOM, orientación de ambos colores, tema/piezas/borde y `PVP-VAR-01 = 100%`. |
| CONS-05 | Aula — moderación | **100% del bloque; 100% total** | 100% | Cerrado el 2026-12-07. Mantener la regresión de persistencia, transferencia, desconexión/reingreso y confirmación de audio al modificar aula, SignalR o Jitsi. | Cerrado | Estado durable en `ClassroomAttendance`, snapshot autoritativo, limpieza de ciclo de vida, integración SignalR **1/1** y React docente/alumno/Jitsi **93/93**. |
| CONS-06 | Aula — tablero básico | **100% del bloque; 100% total** | 100% | Cerrado el 2026-12-07. Mantener la regresión de movimientos, FEN/PGN, anotaciones, variantes, roles y sincronización al modificar el tablero del aula. | Cerrado | `AV-BRD-01..04 = 100%`; fórmula `(100+100+100+100)/4`; web **143/143**, dominio **16/16**, integración realtime **26/26** y concurrencia SQL **2/2**. |
| CONS-07 | Aula — visual/responsive | **100% del bloque; 100% total** | 100% | Cerrado el 2026-12-07. Mantener la matriz autenticada al modificar aula, tablero, chat, video, toolbar o breakpoints. | Cerrado | Docente/alumno × Scheduled/Open/Closed × 1440×900, 768×1024, 390×844 y 960×500: **24/24 combinaciones**, capturas PNG, geometría DOM y cero overflow horizontal. |
| CONS-08 | Bots | **100% del bloque** | 100% | Cerrado el 2026-12-07. Mantener el E2E de Worker real, perfiles, variantes activas, reingreso y análisis al modificar motor o práctica. | Cerrado | Stockfish 19.0.1 Lite WASM; 3 perfiles × 7 variantes = **21/21 prácticas**; reloj, jugada legal revalidada, reingreso, análisis local, Chess960 **2/2**, frontend **68/68** y benchmark sin diagnósticos. |
| CONS-09 | Cobertura y evolución visual FrontOffice | **100%** | 100% | Cerrado el 2026-12-07: 60/60 IDs, 45 rutas × 3 viewports y 15 grupos de modales. Las futuras consultas a legacy clasificarán decisiones como equivalentes o evolucionadas sin imponer una copia literal. | Cerrado | ChessAI: 135/135 capturas y geometrías, 192/192 pruebas de modales, build/lint/health. |

## 4. Backlog ejecutable

### P0 — cobertura funcional y visual local

- [x] **P0-01 — Reconciliar Aula:** tablero básico calculado desde `AV-BRD-01..04` al 100%, separado del bloque avanzado `AV-BRD-05..14`, también al 100%.
- [x] **P0-02 — Completar moderación del aula:** mano levantada durable, autorización de micrófono confirmada, presencia de audio y reconexión.
- [x] **P0-03 — Cerrar visual del aula:** docente/alumno, tres estados de sesión y cuatro tamaños de viewport validados en 24/24 combinaciones.
- [x] **P0-04 — Validar PvP por variante:** estándar, Chess960, Handicap, Rey de la Colina, Tres Jaques, Ciego y Fantasma comprobadas en escritorio, tablet y móvil.
- [x] **P0-05 — Cerrar bots:** Worker/UCI real, siete variantes autorizadas, tres perfiles, Chess960 y documentación alineada con Stockfish 19.
- [x] **P0-06 — Ejecutar la puerta visual FrontOffice:** cobertura técnica ChessAI completa (60/60 IDs y 135/135 combinaciones). La comparación con legacy queda como clasificación documental de equivalencia/evolución, no como condición de cierre.
- [ ] **P0-07 — QA con usuarios:** ejecutar recorridos con dos cuentas donde aplique y registrar aceptación, fallo, navegador, viewport y datos utilizados.

### P1 — proveedores, datos y operación externa

- [x] **P1-01 — OAuth real:** cerrado el 2026-12-07 con aceptación interactiva del usuario, contratos automatizados verdes y build reproducible.
- [x] **P1-02 — Pago Mercado Pago funcional:** cerrado el 2026-12-07 con prueba informada por el usuario y cobertura automatizada de dominio, frontend y API. La operación financiera de producción se controla por separado en P1-08.
- [ ] **P1-03 — Jitsi y grabaciones:** aprobar tenant, ACL/JWT, retención, almacenamiento administrado, cuotas, borrado y tratamiento de audio/video.
- [ ] **P1-04 — Medios:** aprobar almacenamiento administrado, antivirus/antimalware, CDN, metadatos y retención legal.
- [ ] **P1-05 — Datos legacy:** conseguir extractos anonimizados aprobados y construir importadores reversibles con staging, conciliación y rollback; nunca ejecutar workflows o SQL legacy directamente.
- [ ] **P1-06 — Carga y concurrencia de destino:** ejecutar torneo, aula, partida, Battle Rush, notificaciones y chat con concurrencia representativa del ambiente final.
- [ ] **P1-07 — Recuperación operativa:** ejecutar y aprobar backup/restore, rollback de publicación, métricas, alertas y runbook de incidentes.
- [ ] **P1-08 — Operación financiera de producción:** aprobar HTTPS estable, conciliación, reversa, crédito/reembolso, disputas, segregación de credenciales y responsabilidad financiera.

### P2 — cierre documental y gobierno

- [ ] **P2-01 — Resolver contradicciones:** cerrar con responsables las decisiones `CON-*` todavía abiertas; una matriz preparada no equivale a aprobación.
- [ ] **P2-02 — Ejecutar corpus:** completar los casos `PAR-*` actualmente `not-run` con fixtures y capturas autorizadas.
- [ ] **P2-03 — Revalidar baseline legacy:** resolver formalmente la deriva de huellas antes de adoptar una nueva línea base.
- [x] **P2-04 — Unificar porcentajes:** cerrado; el consolidado separa funcional local, cobertura visual ChessAI y preparación operativa, sin sumarlas como una sola métrica.
- [x] **P2-05 — Mantener este consolidado:** corte 2026-12-07 sincronizado con inventario funcional, listado de inventarios y bitácora; continúa como control permanente en futuros cambios.

## 5. Orden recomendado de ejecución

1. Mantener CONS-09 en cada cambio de rutas, modales o breakpoints.
2. Mantener la regresión de OAuth y Mercado Pago, ya aceptados funcionalmente.
3. Ejecutar carga, QA/UAT, recuperación, piloto y aprobación del ambiente destino, junto con las compuertas financieras de producción.
4. Ejecutar QA multiusuario y performance con datos controlados.
5. Resolver decisiones externas de identidad, pagos, Jitsi, medios y privacidad.
6. Preparar migración de datos, recuperación y publicación sólo después de contar con aprobaciones y evidencia.

## 6. Criterio de terminado por tarea

Una tarea puede marcarse como completada únicamente cuando reúne:

- referencia legacy exacta revisada en sólo lectura;
- regla o diferencia aprobada;
- implementación en ChessAI cuando corresponda;
- prueba automatizada proporcional al riesgo;
- validación de permisos, error, vacío y reconexión cuando aplique;
- comparación responsive para cambios visibles;
- evidencia local reproducible;
- actualización del inventario fuente, este consolidado y `BITACORA_DESARROLLO.md`.

## 7. Fuentes consolidadas

- [`INVENTARIO_PARIDAD_TORNEOS_LEGACY_CHESSAI.md`](INVENTARIO_PARIDAD_TORNEOS_LEGACY_CHESSAI.md)
- [`INVENTARIO_PARIDAD_PARTIDA_PVP_LEGACY_CHESSAI.md`](INVENTARIO_PARIDAD_PARTIDA_PVP_LEGACY_CHESSAI.md)
- [`INVENTARIO_PARIDAD_AULA_VIRTUAL_LEGACY_CHESSAI.md`](INVENTARIO_PARIDAD_AULA_VIRTUAL_LEGACY_CHESSAI.md)
- [`INVENTARIO_PARIDAD_ANALISIS_PARTIDAS_LEGACY_CHESSAI.md`](INVENTARIO_PARIDAD_ANALISIS_PARTIDAS_LEGACY_CHESSAI.md)
- [`INVENTARIO_IMPLEMENTACION_INTERACCION_TABLERO_LEGACY_CHESSAI.md`](INVENTARIO_IMPLEMENTACION_INTERACCION_TABLERO_LEGACY_CHESSAI.md)
- [`INVENTARIO_PARTIDAS_LEGACY_IMPLEMENTACION.md`](INVENTARIO_PARTIDAS_LEGACY_IMPLEMENTACION.md)
- [`INVENTARIO_PARIDAD_VISUAL_FRONT_LEGACY_CHESSAI.md`](INVENTARIO_PARIDAD_VISUAL_FRONT_LEGACY_CHESSAI.md)
- [`ISSUES.md`](ISSUES.md)
- [`MIGRACION_ESTADO.json`](MIGRACION_ESTADO.json)
- [`BITACORA_DESARROLLO.md`](BITACORA_DESARROLLO.md)

## 8. Regla de actualización

No elevar un porcentaje por intención, presencia de un botón, build exitoso o prueba unitaria aislada. Cada cambio debe modificar la fila correspondiente, enlazar evidencia y conservar separados los indicadores funcional, visual y operativo.
