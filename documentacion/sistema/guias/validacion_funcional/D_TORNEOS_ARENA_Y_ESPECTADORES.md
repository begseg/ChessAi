# D. Torneos, arena y espectadores - guía de desarrollo y QA

**Fuente funcional:** `INVENTARIO_FUNCIONAL_IMPLEMENTACION.md`  
**Corte:** 2026-11-09  
**Estado del grupo:** 100% de implementación local en sus cinco capacidades.  
**Ámbito:** React, API ASP.NET Core, SignalR y `chess_local`. Legacy permanece sólo lectura.

## Preparación común de QA

1. Abrir `http://localhost:5080`; utilizar perfiles de navegador distintos para administrador, jugadores y espectador.
2. Preparar en `chess_local` un torneo público Swiss, un torneo Arena, un torneo privado y suficientes jugadores con Elo diferente. No usar datos de legacy.
3. Para pruebas Swiss y Arena, registrar emparejamientos, colores, resultados y standings. Para espectación, registrar hora real de cada movimiento para comprobar el retraso de 15 segundos.
4. No exponer cookies, tokens, correos ni datos personales en capturas.

## Casos por funcionalidad

### FO-TOR-01 - Descubrir torneos (100%)

**Implementado:** `/jugar` y `/torneos/:id` muestran catálogo público filtrable por nombre/código, tipo y fecha; calendario, estados Programado/En curso, cupos, ritmo, rondas y rango Elo. API filtra parámetros y bloquea torneos privados tanto en listado como detalle. El estado vacío es explícito.

**QA:** crear o identificar torneos públicos de ambos tipos/fechas. Buscar por nombre y código, filtrar Swiss/Arena y fecha, y comprobar que URL/resultado se corresponden. Abrir detalle y validar cupo, ritmo, rondas, rango y estado. Buscar cuando no haya coincidencias: debe ser vacío, no error. Intentar abrir torneo privado como visitante: debe denegarse.

**Para cerrar 100%:** no requiere desarrollo local adicional. QA aprueba catálogo, filtros, detalle, vacío y ocultamiento de privados. La carga cotidiana desde Backoffice no es una brecha de descubrimiento.

### FO-TOR-02 - Inscribirse/desinscribirse (100%)

**Implementado:** el detalle ejecuta prevalidación autenticada de inscripción, Elo y cupo; alta idempotente, retiro, liberación de cupo y mensajes centrales. La inscripción local se declara sin pago porque el modelo actual no define precio ni proveedor.

**QA:** con cuenta elegible, inscribirse y confirmar cupo/estado. Repetir envío o recargar durante la acción: debe existir una sola inscripción. Retirarse y comprobar liberación de cupo. Probar Elo fuera de rango, torneo lleno, torneo iniciado/cerrado y usuario no autenticado: todos deben rechazar con mensaje comprensible. Verificar explícitamente que el flujo no simula cobro.

**Para cerrar 100%:** no requiere desarrollo local adicional para inscripción sin pago. Una inscripción pagada requiere contrato de precio y proveedor aprobados como capacidad nueva.

### FO-TOR-03 - Competir en torneo Swiss (100%)

**Implementado:** ciclo Swiss local con inicio administrativo, emparejamientos que evitan rival repetido y bye repetido cuando hay alternativa, balance de colores, partida autoritativa, resultado durable, siguiente ronda idempotente y cierre. Standings ordenados por puntos, Buchholz, victorias, Elo y nombre en frontoffice/backoffice.

**QA:**

1. Inscribir número par e impar de jugadores y comenzar el torneo como administrador.
2. Validar pares de ronda: sin rival repetido si existe alternativa, colores balanceados y bye no repetido si existe alternativa.
3. Jugar/registrar resultados de una ronda; comprobar standings y criterios de orden visibles.
4. Generar siguiente ronda dos veces o recargar durante la acción: no debe duplicar rondas/partidas.
5. Completar rondas, cerrar torneo y comprobar clasificación final consistente en frontoffice y backoffice.

**Para cerrar 100%:** no requiere desarrollo local adicional para Swiss local. Homologación FIDE, arbitraje externo o desempates federativos requieren política/aprobación independientes.

### FO-TOR-04 - Arena (100%)

**Implementado:** Arena local completo: inicio/fin administrativo, lobby con renovación automática y salida, expiración de presencia, limitación de pulsos, un juego activo por jugador, pairing sin rival repetido si hay alternativa, balance de colores, partida autoritativa, puntuación 1/.5/0 y posición visible.

**QA:** iniciar Arena con al menos cuatro jugadores. Entrar a lobby, verificar presencia/renovación y salida. Confirmar que un jugador no recibe dos partidas activas ni rival repetido cuando hay alternativa. Finalizar partidas con victoria, tablas y derrota; validar puntos/posición. Detener Arena y comprobar que no acepta nuevos emparejamientos. Probar cliente que deja de enviar presencia y confirmar expiración.

**Para cerrar 100%:** no requiere desarrollo local adicional. Carga de producción y reglas competitivas externas son una capacidad/política separada.

### FO-TOR-05 - Espectar partida de torneo (100%)

**Implementado:** `/torneos/:id/partidas/:gameId` permite espectación sólo de partidas ligadas a torneos públicos. El servidor filtra snapshot, aplica retraso anti-cheat de 15 segundos durante partidas activas, SignalR emite sólo señal de cambio sin posición, React consulta snapshot recuperable, reingresa tras reconexión y ofrece replay. Privados o partidas no vinculadas se rechazan.

**QA:**

1. Crear una partida activa de torneo público y abrir como espectador no participante.
2. Registrar un movimiento y confirmar que no se muestra FEN/PGN/movimiento antes de 15 segundos; luego comprobar visibilidad correcta.
3. Desconectar/reconectar red del espectador y confirmar reingreso/reconciliación sin mostrar información adelantada.
4. Usar controles de replay sobre movimientos ya visibles.
5. Intentar la ruta/hub de una partida privada o fuera de torneo: debe denegarse.

**Para cerrar 100%:** no requiere desarrollo local adicional. Un ejercicio de carga de producción es una validación de capacidad posterior, no una brecha del flujo local.

## Cierre del punto D

QA marca cada ID como **Aprobado**, **Fallido** o **Bloqueado** y adjunta evidencia saneada. El punto D queda cerrado para local cuando catálogo, inscripciones, Swiss, Arena y espectación pública superen sus recorridos sin duplicados, cruces de autorización, emparejamientos inconsistentes ni filtración anti-cheat. No se debe declarar homologación federativa, arbitraje externo ni capacidad de producción sin sus validaciones específicas.
