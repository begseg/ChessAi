# Listado consolidado de inventarios con porcentaje

**Fecha de corte:** 2026-12-07 (America/Lima)  
**Ámbito:** inventarios vivos de implementación y paridad de ChessAI. Legacy y sus bases permanecieron en solo lectura.

## Inventarios vigentes

| # | Archivo | Alcance | Porcentaje vigente | Estado |
|---:|---|---|---:|---|
| 1 | `ANALISIS_CONSOLIDADO_LEGACY_CHESSAI_PORCENTAJES_Y_TAREAS.md` | Consolidado CONS-01 a CONS-09 | CONS-01..09 **100%** en sus alcances especializados | Funcional y técnicamente cerrado; legacy queda como referencia histórica. |
| 2 | `INVENTARIO_PARIDAD_TORNEOS_LEGACY_CHESSAI.md` | Torneos | **100%** | Implementación local cerrada. |
| 3 | `INVENTARIO_PARIDAD_ANALISIS_PARTIDAS_LEGACY_CHESSAI.md` | Análisis de partidas | **100%** | ANL-FLW a ANL-TST cerrados; Stockfish 19 Lite. |
| 4 | `INVENTARIO_IMPLEMENTACION_INTERACCION_TABLERO_LEGACY_CHESSAI.md` | Interacción de tablero | **100%** | Selección, drag & drop, estados visuales, atajos y premovimiento cerrados. |
| 5 | `INVENTARIO_PARIDAD_PARTIDA_PVP_LEGACY_CHESSAI.md` | Partida PvP | **100%** | CONS-04 y sus variantes activas cerrados. |
| 6 | `INVENTARIO_PARIDAD_AULA_VIRTUAL_LEGACY_CHESSAI.md` | Aula virtual | **100%** | Flujo funcional, tablero, moderación y presentación cerrados. |
| 7 | `INVENTARIO_PARTIDAS_LEGACY_IMPLEMENTACION.md` | Partidas, bots y variantes | **100%** | Doce familias cerradas; siete variantes activas y Stockfish 19. |
| 8 | `INVENTARIO_PARIDAD_VISUAL_FRONT_LEGACY_CHESSAI.md` | Cobertura y evolución visual Frontoffice | **100%** | 60/60 superficies y 135/135 combinaciones ruta×viewport; diferencias intencionales se clasifican como evolución, no como brecha. |
| 9 | `INVENTARIO_BACKOFFICE_PERMISOS_IMPLEMENTACION.md` | Backoffice, roles y permisos | **100%** | Matriz de acceso y alcance cerrada localmente. |
| 10 | `documentacion/sistema/gobierno_y_operacion/INVENTARIO_FUNCIONAL_IMPLEMENTACION.md` | Inventario funcional integral | **99%** | Google y Mercado Pago cerrados funcionalmente; permanece FO-ID-01 y la preparación operativa externa. |

## Lectura correcta de los porcentajes

- **100% local** significa flujo implementado y verificado con evidencia proporcional; no significa go-live ni aprobación de negocio.
- CONS-09 mide **cobertura visual de ChessAI**, no igualdad literal con legacy. Las pantallas rediseñadas permanecen cerradas si conservan la función y superan responsive, accesibilidad y regresión.
- El **99% funcional global** conserva abierta FO-ID-01 (confirmación de correo/legal) y no debe confundirse con preparación para producción. Google, Mercado Pago, bots, variantes, Stockfish 19, perfil y avatar ya no figuran como ausentes.
- Los inventarios de evidencia histórica, ingeniería inversa o fases anteriores no se reescribieron: sirven como trazabilidad del estado que existía en su fecha de corte.

## Inventarios históricos de referencia

Estos archivos también contienen porcentajes, pero pertenecen al árbol documental de legacy y conservan su corte original. Se incluyen para que el listado sea exhaustivo, no para mezclarlos con el estado vigente de ChessAI.

| # | Archivo | Naturaleza | Tratamiento |
|---:|---|---|---|
| 11 | `documentacion/legacy/inventario_y_analisis/09_COBERTURA_INVENTARIO.md` | Cobertura histórica del inventario de ingeniería inversa | Sólo lectura documental; porcentaje histórico no recalibrado. |
| 12 | `documentacion/legacy/inventario_y_analisis/inventario _ mapa monorepo.md` | Mapa e inventario histórico del monorepo legacy | Sólo lectura documental; porcentaje histórico no recalibrado. |

## Pendientes consolidados

1. Mantener CONS-09 al modificar rutas, modales o breakpoints y registrar si cada decisión es equivalente o evolucionada.
2. Completar FO-ID-01: pantalla React de confirmación/reenvío, recorrido E2E correo y versión legal aprobada.
3. Cerrar HTTPS, conciliación, reembolsos/disputas y segregación de credenciales como operación financiera de producción; el pago funcional ya está cerrado.
4. Ejecutar carga, QA/UAT, recuperación, piloto, monitoreo y aprobación de publicación en el ambiente destino.
