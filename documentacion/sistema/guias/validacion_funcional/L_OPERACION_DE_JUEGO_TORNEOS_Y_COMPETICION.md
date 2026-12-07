# L. Operación de juego, torneos y competición - guía de desarrollo y QA

**Fuente funcional:** `INVENTARIO_FUNCIONAL_IMPLEMENTACION.md`  
**Corte:** 2026-11-09  
**Estado del grupo:** 100% de implementación local en sus cuatro capacidades.  
**Ámbito:** backoffice React, API ASP.NET Core, SignalR, motor de juego local y `chess_local`. Legacy y sus bases son sólo lectura.

## Preparación común de QA

1. Usar una cuenta `Administrator`, cuatro o más jugadores de prueba activos y un usuario sin privilegio administrativo en sesiones separadas.
2. Crear desafíos, partidas directas, torneo suizo, torneo Arena y resultados sintéticos. No usar ELO ni historiales de personas reales.
3. Conservar identificadores de correlación y capturas saneadas de cambios de estado, pero no exponer tokens, direcciones ni información personal.
4. Para concurrencia, enviar acciones equivalentes en dos sesiones contra el mismo desafío, ronda, lobby o partida y verificar un único resultado durable.

## Casos por funcionalidad

### BO-GAM-01 - Revisar/cancelar desafíos (100%)

**Implementado:** `/admin/desafios` ofrece grilla con búsqueda y filtros por estado, ritmo, variante y vencimiento, detalle de participantes/fechas/partida/revancha/respuesta, cancelación idempotente con motivo obligatorio y actor durable, materialización masiva segura de pendientes vencidos y auditoría HTTP.

**QA:** crear desafíos pendientes, aceptados, vencidos y con revancha; probar filtros, búsqueda, paginación y detalle. Cancelar desafío pendiente con motivo válido, reintentar la misma solicitud y confirmar estado único, historial y auditoría. Intentar cancelar sin motivo, desafío terminal o desde rol no administrador: debe denegarse o mantener estado seguro. Ejecutar materialización de vencidos y comprobar que sólo cambia pendientes expirados, sin alterar vigentes/terminales. Confirmar que la grilla no entrega información a usuarios sin permiso.

**Para cerrar 100%:** no requiere desarrollo local. Arbitraje de partidas ya iniciadas, sanciones y disputas pertenecen a BO-GAM-04.

### BO-GAM-02 - Configurar/operar torneos (100%)

**Implementado:** `/admin/torneos` administra catálogo/publicación y ciclos separados Suizo/Arena. Para Suizo aporta preflight de cupos, participantes, rondas, emparejamientos y bloqueos, historial de rondas, pairing determinista por puntos/Elo, prevención de rivales/byes repetidos si existe alternativa, equilibrio de colores, creación/liquidación de partidas, Buchholz, W/D/L, clasificación y avance idempotente.

**QA:** crear torneo Suizo con parámetros válidos, publicar y registrar participantes de prueba. Ejecutar preflight y validar conteos/bloqueos. Iniciar primera ronda, comprobar que los pares siguen puntos/Elo, no repiten rival/bye cuando hay alternativa y equilibran colores. Registrar resultados, validar standings, Buchholz, W/D/L y ranking. Avanzar la siguiente ronda y reintentar acción: no debe duplicar emparejamientos/rondas. Intentar inicio con cupo, estado o participantes insuficientes, y como no administrador: debe rechazarse. Confirmar que un operador de torneo no usa la consola de arbitraje como atajo para alterar resultados.

**Para cerrar 100%:** no requiere desarrollo local. Arbitraje, pausas, fallos y sanciones de partidas activas se validan en BO-GAM-04.

### BO-GAM-03 - Operar Arena (100%)

**Implementado:** `/admin/torneos` incorpora consola Arena en vivo con estado de lobby, partidas activas, plazo, puntuación y refresco; inicio/finalización segura; lobby de heartbeat renovable, espera/partida, prevención de rival repetido cuando hay alternativa, equilibrio de colores, creación transaccional, notificación, clasificación y expiración/limpieza de presencia.

**QA:** crear/publicar Arena y abrir lobby con varios jugadores. Enviar heartbeats, comprobar presencia/espera y expirar uno de ellos para validar limpieza. Iniciar Arena y verificar creación de partidas, color equilibrado y exclusión de rival repetido cuando hay alternativa. Registrar resultados y comprobar puntos/clasificación/refresco de consola. Reintentar inicio, heartbeat y finalización para validar idempotencia. Finalizar y confirmar que no nacen nuevas partidas. Un usuario no administrador no puede operar el torneo ni acceder a consola de control.

**Para cerrar 100%:** no requiere desarrollo local. Carga a escala productiva requiere capacidad y observabilidad del ambiente destino.

### BO-GAM-04 - Administrar partidas en curso (100%)

**Implementado:** `/admin/partidas` ofrece consola de árbitro con grilla/filtros y detalle de participantes, relojes, FEN, PGN y jugadas. Permite pausa/reanudación durable que excluye el tiempo pausado, resolución administrativa, derrota por sanción y anulación de partidas directas con motivo, actor e historial inmutable. La resolución liquida Elo y torneo; no se permite anular un torneo sin resultado.

**QA:** abrir partidas activas y confirmar grilla, filtros y evidencia completa de tablero/reloj/PGN. Pausar, esperar un intervalo de prueba y reanudar: el reloj no debe consumir tiempo durante la pausa; reintentar acciones y confirmar estado consistente. Resolver una partida con motivo, revisar resultado, Elo y efectos de torneo cuando aplique. Registrar derrota por sanción y revisar actor/motivo/historial. En una partida directa, anular con motivo y comprobar trazabilidad; intentar lo mismo en torneo sin resultado: debe rechazarse. Tercero y jugador participante no pueden ejecutar acciones de árbitro mediante UI ni API.

**Para cerrar 100%:** no requiere desarrollo local. Reglamentos federativos, apelaciones externas y pruebas de carga productiva son decisiones/entorno posteriores.

## Cierre del punto L

QA registra cada ID como **Aprobado**, **Fallido** o **Bloqueado** con evidencia saneada. El punto L queda cerrado localmente al aprobar permisos de administrador, filtros/detalles, materialización de vencidos, idempotencia de desafíos/rondas/lobby, pairing y standings consistentes, y arbitraje durable con auditoría, ELO y restricciones de torneo correctas.
