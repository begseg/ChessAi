# 13 · Backlog de migración

Fecha: 2026-10-31. Estado: **diseño propuesto; implementación no iniciada**. Backlog estructurado: [REQUERIMIENTOS_MIGRACION.json#/migration_backlog](REQUERIMIENTOS_MIGRACION.json#/migration_backlog).

## Criterios de planificación

Todos los destinos son **PROPUESTAS**, no capacidades detectadas. Las fuentes justifican el origen, no prueban la implementación del destino. P0 bloquea una transición segura; P1 es obligatorio para terminar la migración funcional, aunque puede esperar al primer corte acotado. Complejidad Media: alcance acotado; Alta: varias capas; Muy alta: estado distribuido, variantes o reconciliación. Riesgo Medio: regresión localizada; Alto: interrupción/paridad; Crítico: identidad, dinero, integridad o resultado incorrecto.

Estimaciones en días-persona de 8 horas, rangos de juicio técnico con confianza media-baja. Equipo supuesto: 2 backend (uno con SQL), 2 frontend, 1 QA, 0,5 arquitectura y 0,5 DevOps = 6 FTE. DBA/referente de negocio disponibles para gates, sin disponibilidad garantizada. Cada ítem incluye implementación, documentación y verificación propia; fase 8 añade integración, fallos y aceptación. No incluye compra/licencias, esperas externas, datos irrecuperables ni reconstrucción exhaustiva del runtime cerrado. Reestimar al cerrar MIG-002/015 y al conocer el alcance administrativo efectivo.

Dependencias representan precedencias de terminación y no reemplazan los gates del [plan](12_PLAN_MIGRACION.md). El diseño puede avanzar en paralelo; activación de tráfico/escritura requiere gate aprobado.

| Fase | Ítems | Mínimo días-persona | Máximo días-persona |
| --- | ---: | ---: | ---: |
| 1 | 3 | 16 | 34 |
| 2 | 4 | 21 | 42 |
| 3 | 5 | 60 | 107 |
| 4 | 4 | 42 | 81 |
| 5 | 8 | 112 | 206 |
| 6 | 6 | 86 | 158 |
| 7 | 9 | 150 | 270 |
| 8 | 5 | 64 | 122 |
| 9 | 4 | 28 | 55 |
| **Total** | **48** | **579** | **1075** |

**579–1.075 días-persona** es suma de esfuerzo, no plazo ni presupuesto comprometido. A 65–75% de dedicación productiva, seis FTE aportan aproximadamente 20–23 días-persona/semana. La división simple sugiere un orden de 26–55 semanas, antes de esperas y restricciones de precedencia; no es una fecha de entrega ni una ruta crítica calculada. No se añade un porcentaje de contingencia arbitrario encima del extremo alto.

## Matriz de migración

La primera fuente identifica el componente actual; las fichas completan evidencia, destino y aceptación.

| ID | Componente actual / ubicación | Destino propuesto | Fase / prioridad | Complejidad / riesgo | Días-persona | Dependencias |
| --- | --- | --- | --- | --- | --- | --- |
| MIG-001 | [D:/EVOLVER/ChessAI/01_APLICACIONES_DETECTADAS.md:3](<D:/EVOLVER/ChessAI/01_APLICACIONES_DETECTADAS.md:3>) | Congelar evidencia y delta del inventario (PROPUESTA) | 1 / P0 | Media / Alto | 3–6 | — |
| MIG-002 | [Global.asax:1](<D:/EVOLVER/chess.desa.evolverapps.com/Global.asax:1>) | Resolver contratos binarios y superficie dinámica (PROPUESTA) | 1 / P0 | Alta / Crítico | 8–18 | MIG-001 |
| MIG-003 | [XMLModelProvider/docs/agent-context/10-test-playbook.md:64](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/10-test-playbook.md:64>) | Fijar corpus de paridad y reconciliar requisitos (PROPUESTA) | 1 / P0 | Alta / Alto | 5–10 | MIG-001 |
| MIG-004 | [D:/EVOLVER/ChessAI/monoproceso.md:165](<D:/EVOLVER/ChessAI/monoproceso.md:165>) | Acordar plataforma soportada y versión/licencia AutoMapper (PROPUESTA) | 2 / P0 | Media / Crítico | 3–6 | MIG-001 |
| MIG-005 | [XMLModelProvider/docs/agent-context/01-project-map.md:5](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/01-project-map.md:5>) | Definir módulos y capa anticorrupción (PROPUESTA) | 2 / P0 | Alta / Alto | 6–12 | MIG-002, MIG-003, MIG-004 |
| MIG-006 | [XMLModelProvider/docs/agent-context/01-project-map.md:66](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/01-project-map.md:66>) | Diseñar autoridad SQL y evolución expand-contract (PROPUESTA) | 2 / P0 | Alta / Crítico | 6–12 | MIG-002, MIG-004 |
| MIG-007 | [XMLModelProvider/Templates/PageTemplates/Chess/Common/Auth.js:82](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/Common/Auth.js:82>) | Diseñar identidad, roles y aislamiento (PROPUESTA) | 2 / P0 | Alta / Crítico | 6–12 | MIG-002, MIG-004 |
| MIG-008 | [XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Board.js:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Board.js:1>) | Extraer tablero sin cambiar legalidad (PROPUESTA) | 3 / P0 | Muy alta / Crítico | 20–35 | MIG-003, MIG-005 |
| MIG-009 | [XMLModelProvider/Templex/Packages/Chess/Views/Analysis/Analysis.Client.js:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/Analysis/Analysis.Client.js:1>) | Extraer PGN/FEN, ramas y replay (PROPUESTA) | 3 / P0 | Muy alta / Alto | 15–28 | MIG-003, MIG-005 |
| MIG-010 | [XMLModelProvider/Templates/PageTemplates/Chess/Common/ChessEngine.js:37](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/Common/ChessEngine.js:37>) | Aislar workers y perfiles de análisis/bot (PROPUESTA) | 3 / P1 | Alta / Alto | 10–18 | MIG-003, MIG-005 |
| MIG-011 | [XMLModelProvider/docs/agent-context/04-chessbattle.md:35](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/04-chessbattle.md:35>) | Extraer preferencias y catálogos visuales (PROPUESTA) | 3 / P1 | Media / Medio | 7–12 | MIG-003, MIG-005 |
| MIG-012 | [XMLModelProvider/Templates/PageTemplates/Chess/Common/Api.js:29](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/Common/Api.js:29>) | Tipar transporte y errores de compatibilidad (PROPUESTA) | 3 / P0 | Alta / Alto | 8–14 | MIG-005, MIG-007 |
| MIG-013 | [Environments/Chess/Tables/PARPartida.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Tables/PARPartida.xml:2>) | Especificar esquemas XML estructurales (PROPUESTA) | 4 / P0 | Alta / Alto | 8–15 | MIG-005 |
| MIG-014 | [Environments/Chess/Workflows/Reusable/RegistrarMovimientoPartida.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Workflows/Reusable/RegistrarMovimientoPartida.xml:2>) | Mapear workflows a operaciones explícitas (PROPUESTA) | 4 / P0 | Alta / Crítico | 12–22 | MIG-002, MIG-012, MIG-013 |
| MIG-015 | [Environments/Chess/Tables/PARPartida.xml:17](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Tables/PARPartida.xml:17>) | Reconciliar metamodelo, entidades y SQL (PROPUESTA) | 4 / P0 | Muy alta / Crítico | 12–24 | MIG-006, MIG-013 |
| MIG-016 | [Environments/Chess/Tables/XTPermisos.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Tables/XTPermisos.xml:2>) | Preservar administración low-code (PROPUESTA) | 4 / P1 | Alta / Alto | 10–20 | MIG-013, MIG-014, MIG-015 |
| MIG-017 | [XMLModelProvider/Version/SPs/SP_RegistrarMovimientoPartida.sql:37](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_RegistrarMovimientoPartida.sql:37>) | Preservar movimientos y emparejamiento atómico (PROPUESTA) | 5 / P0 | Muy alta / Crítico | 15–28 | MIG-008, MIG-009, MIG-014, MIG-015 |
| MIG-018 | [XMLModelProvider/Version/SPs/SP_ResolverFinalPorTiempo.sql:57](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_ResolverFinalPorTiempo.sql:57>) | Preservar reloj y cierre transaccional (PROPUESTA) | 5 / P0 | Muy alta / Crítico | 12–22 | MIG-014, MIG-015, MIG-017 |
| MIG-019 | [XMLModelProvider/Version/SPs/SP_FinalizarPartidaConElo.sql:221](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_FinalizarPartidaConElo.sql:221>) | Conservar ratings y torneos (PROPUESTA) | 5 / P0 | Alta / Crítico | 12–22 | MIG-015, MIG-018 |
| MIG-020 | [XMLModelProvider/Version/SPs/safe_LMS_EnterCourse.sql:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/safe_LMS_EnterCourse.sql:1>) | Preservar acceso LMS, asistencia y saldo (PROPUESTA) | 5 / P0 | Alta / Crítico | 10–18 | MIG-007, MIG-014, MIG-015 |
| MIG-021 | [XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Messages.js:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Messages.js:1>) | Preservar sincronización y asignaciones de aula (PROPUESTA) | 5 / P0 | Muy alta / Crítico | 18–32 | MIG-008, MIG-009, MIG-020 |
| MIG-022 | [XMLModelProvider/Version/SPs/SP_ConfirmarPagoYAsignarSesiones.sql:45](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_ConfirmarPagoYAsignarSesiones.sql:45>) | Preservar cobros, suscripciones y créditos (PROPUESTA) | 5 / P0 | Alta / Crítico | 12–24 | MIG-007, MIG-014, MIG-015 |
| MIG-023 | [Environments/Chess/Workflows/Reusable/ESTEstudio_ValidarPropietario.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Workflows/Reusable/ESTEstudio_ValidarPropietario.xml:2>) | Migrar servicios de estudios, entrenamiento y social (PROPUESTA) | 5 / P1 | Alta / Alto | 18–32 | MIG-009, MIG-011, MIG-014, MIG-015 |
| MIG-024 | [XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:1>) | Separar media, grabaciones y recuperación (PROPUESTA) | 5 / P1 | Muy alta / Alto | 15–28 | MIG-007, MIG-020, MIG-021 |
| MIG-025 | [D:/EVOLVER/ChessAI/monoproceso.md:174](<D:/EVOLVER/ChessAI/monoproceso.md:174>) | Crear Controllers y DTOs versionados (PROPUESTA) | 6 / P0 | Alta / Alto | 12–22 | MIG-004, MIG-005, MIG-012, MIG-014 |
| MIG-026 | [D:/EVOLVER/ChessAI/monoproceso.md:179](<D:/EVOLVER/ChessAI/monoproceso.md:179>) | Implementar EF Core y límites de AutoMapper (PROPUESTA) | 6 / P0 | Alta / Crítico | 16–28 | MIG-004, MIG-006, MIG-015, MIG-017, MIG-018, MIG-019, MIG-020, MIG-022, MIG-023 |
| MIG-027 | [D:/EVOLVER/ChessAI/monoproceso.md:182](<D:/EVOLVER/ChessAI/monoproceso.md:182>) | Implementar JWT, refresh y revocación (PROPUESTA) | 6 / P0 | Alta / Crítico | 15–28 | MIG-007, MIG-025 |
| MIG-028 | [XMLModelProvider/Templates/PageTemplates/Chess/Common/RTCService.js:69](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/Common/RTCService.js:69>) | Migrar RTC con protocolo explícito (PROPUESTA) | 6 / P0 | Muy alta / Crítico | 18–32 | MIG-005, MIG-017, MIG-021, MIG-025, MIG-027 |
| MIG-029 | [XMLModelProvider/Version/SPs/SP_RegistrarMovimientoPartida.sql:49](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_RegistrarMovimientoPartida.sql:49>) | Implementar outbox/inbox y concurrencia (PROPUESTA) | 6 / P0 | Muy alta / Crítico | 15–28 | MIG-006, MIG-017, MIG-018, MIG-021, MIG-022, MIG-025, MIG-026 |
| MIG-030 | [XMLModelProvider/docs/agent-context/02-working-rules.md:3](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/02-working-rules.md:3>) | Preparar configuración, observabilidad y despliegue (PROPUESTA) | 6 / P0 | Alta / Alto | 10–20 | MIG-004, MIG-005, MIG-025, MIG-027, MIG-028, MIG-029 |
| MIG-031 | [D:/EVOLVER/ChessAI/monoproceso.md:165](<D:/EVOLVER/ChessAI/monoproceso.md:165>) | Construir shell React, rutas y sesión (PROPUESTA) | 7 / P0 | Alta / Alto | 10–18 | MIG-011, MIG-012, MIG-025, MIG-027 |
| MIG-032 | [XMLModelProvider/Templates/PageTemplates/Chess/ChessBattle/ChessBattle.js:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/ChessBattle/ChessBattle.js:1>) | Migrar lobby y tablero de partidas (PROPUESTA) | 7 / P0 | Muy alta / Crítico | 25–45 | MIG-008, MIG-009, MIG-011, MIG-017, MIG-018, MIG-019, MIG-028, MIG-031 |
| MIG-033 | [XMLModelProvider/Templex/Packages/Chess/Views/Analysis/Analysis.Client.js:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/Analysis/Analysis.Client.js:1>) | Migrar análisis, visor y estudios (PROPUESTA) | 7 / P1 | Alta / Alto | 18–32 | MIG-009, MIG-010, MIG-023, MIG-031 |
| MIG-034 | [XMLModelProvider/Templates/PageTemplates/LMSCourse/common.js:488](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/common.js:488>) | Migrar aula, roles y ejercicios (PROPUESTA) | 7 / P0 | Muy alta / Crítico | 25–45 | MIG-008, MIG-009, MIG-020, MIG-021, MIG-028, MIG-031 |
| MIG-035 | [XMLModelProvider/Templates/PageTemplates/LMSCourse/ChatSync.js:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/ChatSync.js:1>) | Migrar conferencia, chat y grabación UI (PROPUESTA) | 7 / P1 | Alta / Alto | 15–28 | MIG-024, MIG-030, MIG-034 |
| MIG-036 | [XMLModelProvider/Templex/Packages/Chess/Chess.xml:9](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:9>) | Migrar puzzles, Rush y Battle Rush (PROPUESTA) | 7 / P1 | Alta / Alto | 15–26 | MIG-008, MIG-009, MIG-023, MIG-028, MIG-031 |
| MIG-037 | [XMLModelProvider/Templates/PageTemplates/ChessProfile.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessProfile.xml:2>) | Migrar perfil, academias y preferencias (PROPUESTA) | 7 / P1 | Alta / Medio | 12–22 | MIG-011, MIG-020, MIG-023, MIG-026, MIG-031 |
| MIG-038 | [XMLModelProvider/Templates/PageTemplates/ChessInfoTournament.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessInfoTournament.xml:2>) | Migrar torneos y espectadores (PROPUESTA) | 7 / P1 | Alta / Alto | 12–22 | MIG-019, MIG-028, MIG-031, MIG-032 |
| MIG-039 | [XMLModelProvider/Templates/PageTemplates/ChessPayments.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessPayments.xml:2>) | Migrar pagos y administración por capacidad (PROPUESTA) | 7 / P1 | Alta / Alto | 18–32 | MIG-016, MIG-022, MIG-025, MIG-026, MIG-027, MIG-031 |
| MIG-040 | [XMLModelProvider/Templates/PageTemplates/svc/ServiceBase.js:27](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/svc/ServiceBase.js:27>) | Verificar contratos y XML durante convivencia (PROPUESTA) | 8 / P0 | Alta / Alto | 10–18 | MIG-012, MIG-013, MIG-014, MIG-015, MIG-025, MIG-026, MIG-027 |
| MIG-041 | [XMLModelProvider/docs/agent-context/10-test-playbook.md:69](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/10-test-playbook.md:69>) | Verificar legalidad, reloj y resultados (PROPUESTA) | 8 / P0 | Muy alta / Crítico | 15–28 | MIG-032, MIG-033, MIG-036, MIG-038, MIG-040 |
| MIG-042 | [XMLModelProvider/docs/agent-context/10-test-playbook.md:200](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/10-test-playbook.md:200>) | Verificar RTC, aula y media multidispositivo (PROPUESTA) | 8 / P0 | Muy alta / Crítico | 15–28 | MIG-028, MIG-034, MIG-035, MIG-040 |
| MIG-043 | [XMLModelProvider/docs/agent-context/07-classroom.md:32](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/07-classroom.md:32>) | Verificar seguridad, cobros y aislamiento (PROPUESTA) | 8 / P0 | Alta / Crítico | 12–24 | MIG-022, MIG-027, MIG-029, MIG-035, MIG-039, MIG-040 |
| MIG-044 | [XMLModelProvider/docs/agent-context/10-test-playbook.md:118](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/10-test-playbook.md:118>) | Ensayar carga y recuperación operativa (PROPUESTA) | 8 / P0 | Alta / Alto | 12–24 | MIG-030, MIG-032, MIG-033, MIG-034, MIG-035, MIG-039, MIG-041, MIG-042, MIG-043 |
| MIG-045 | [XMLModelProvider/docs/agent-context/03-database-and-versioning.md:10](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/03-database-and-versioning.md:10>) | Preparar release y reconciliación por ambiente (PROPUESTA) | 9 / P0 | Alta / Crítico | 6–12 | MIG-040, MIG-041, MIG-042, MIG-043, MIG-044 |
| MIG-046 | [XMLModelProvider/docs/agent-context/05-matchmaking-rtc-rematch.md:34](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/05-matchmaking-rtc-rematch.md:34>) | Ejecutar piloto por cohorte y sala completa (PROPUESTA) | 9 / P0 | Alta / Crítico | 8–15 | MIG-045 |
| MIG-047 | [XMLModelProvider/docs/agent-context/02-working-rules.md:6](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/02-working-rules.md:6>) | Ampliar tráfico y ensayar reversión (PROPUESTA) | 9 / P0 | Alta / Crítico | 6–12 | MIG-046 |
| MIG-048 | [XMLModelProvider/docs/agent-context/01-project-map.md:25](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/01-project-map.md:25>) | Retirar legacy solo con paridad aceptada (PROPUESTA) | 9 / P1 | Alta / Alto | 8–16 | MIG-047 |

## Fichas y criterios de aceptación

Confianza alta para declaraciones inspeccionadas en código; media sobre alcance de ejecución. Documentos de contexto describen requisitos y estado local; no prueban producción. La descompilación selectiva puede cerrar incógnitas, pero no demuestra semántica exhaustiva ni sustituye validación en ambiente. El símbolo concreto de una evidencia se identifica en el registro del documento 14; cuando se cita una plantilla XML, no existe clase/método equivalente y se usa raíz/Id.

### MIG-001 · Congelar evidencia y delta del inventario

PROPUESTA: Manifiesto de procedencia; reutilizar inventario y verificación de esta fase.

Fase 1 · P0 · Complejidad Media · Riesgo Alto · 3–6 días-persona. Dependencias: ninguna.

Evidencia de origen:

- [D:/EVOLVER/ChessAI/01_APLICACIONES_DETECTADAS.md:3](<D:/EVOLVER/ChessAI/01_APLICACIONES_DETECTADAS.md:3>)
- [D:/EVOLVER/ChessAI/10_INCERTIDUMBRES_DETECTADAS.md:9](<D:/EVOLVER/ChessAI/10_INCERTIDUMBRES_DETECTADAS.md:9>)

Criterios de aceptación:

- Registrar HEAD, archivos fuera de Git y cambios locales sin absorberlos.
- Separar enumeración, lectura, semántica y prueba publicada; enlazar informes API/modelos/reglas al integrarlos.

Incertidumbres:

- Estado publicado y SQL efectivo no verificados.

### MIG-002 · Resolver contratos binarios y superficie dinámica

PROPUESTA: Catálogo Auth/Form/Workflow/Session con procedencia de DLL y contratos comprobables.

Fase 1 · P0 · Complejidad Alta · Riesgo Crítico · 8–18 días-persona. Dependencias: MIG-001.

Evidencia de origen:

- [Global.asax:1](<D:/EVOLVER/chess.desa.evolverapps.com/Global.asax:1>)
- [XMLModelProvider/Templates/PageTemplates/Chess/Common/Auth.js:82](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/Common/Auth.js:82>)
- [XMLModelProvider/Templates/PageTemplates/svc/ServiceBase.js:27](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/svc/ServiceBase.js:27>)

Criterios de aceptación:

- Incorporar descompilación selectiva del catálogo API con DLL/hash/tipo/método sin extrapolar a todas las DLL.
- Cada ruta crítica tiene consumidor, autorización, entradas/salidas y errores; vacíos críticos bloquean su corte.

Incertidumbres:

- Implementaciones internas restantes y comportamiento real de sesión/permisos.

### MIG-003 · Fijar corpus de paridad y reconciliar requisitos

PROPUESTA: Casos de referencia por modo, variante y estado, con decisiones ante contradicciones.

Fase 1 · P0 · Complejidad Alta · Riesgo Alto · 5–10 días-persona. Dependencias: MIG-001.

Evidencia de origen:

- [XMLModelProvider/docs/agent-context/10-test-playbook.md:64](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/10-test-playbook.md:64>)
- [XMLModelProvider/docs/agent-context/11-current-roadmap.md:504](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/11-current-roadmap.md:504>)
- [XMLModelProvider/Templates/PageTemplates/Chess/Common/ChessEngine.js:37](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/Common/ChessEngine.js:37>)

Criterios de aceptación:

- Cubrir partidas, aula, análisis, pagos, estudios y restauración; distinguir local de publicado.
- Resolver MultiPV Classroom código=3 frente a playbook=1 y selector por nombre frente a InternalId antes de fijar expectativas.

Incertidumbres:

- Pruebas publicadas y decisión de producto para contradicciones.

### MIG-004 · Acordar plataforma soportada y versión/licencia AutoMapper

PROPUESTA: ADR mantiene .NET 8 como baseline solicitado; decidir explícitamente LTS soportada antes de implementación y licencia/versiones.

Fase 2 · P0 · Complejidad Media · Riesgo Crítico · 3–6 días-persona. Dependencias: MIG-001.

Evidencia de origen:

- [D:/EVOLVER/ChessAI/monoproceso.md:165](<D:/EVOLVER/ChessAI/monoproceso.md:165>)
- [D:/EVOLVER/ChessAI/monoproceso.md:174](<D:/EVOLVER/ChessAI/monoproceso.md:174>)
- [D:/EVOLVER/ChessAI/monoproceso.md:180](<D:/EVOLVER/ChessAI/monoproceso.md:180>)

Criterios de aceptación:

- Registrar soporte de .NET 8 hasta 2026-11-10 y responsable de decisión sobre LTS soportada, sin retarget silencioso.
- Validar EF Core/proveedor SQL/Swagger/AutoMapper con destino elegido y licencia aplicable, sin asumir gratuidad ni comprar/activar.

Incertidumbres:

- Destino aprobado, licenciamiento y disponibilidad de infraestructura.

### MIG-005 · Definir módulos y capa anticorrupción

PROPUESTA: Monolito modular con Controllers→Services→Repositories y LegacyGateway por operación.

Fase 2 · P0 · Complejidad Alta · Riesgo Alto · 6–12 días-persona. Dependencias: MIG-002, MIG-003, MIG-004.

Evidencia de origen:

- [XMLModelProvider/docs/agent-context/01-project-map.md:5](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/01-project-map.md:5>)
- [XMLModelProvider/Templates/PageTemplates/svc/ServiceBase.js:27](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/svc/ServiceBase.js:27>)
- [D:/EVOLVER/ChessAI/monoproceso.md:175](<D:/EVOLVER/ChessAI/monoproceso.md:175>)

Criterios de aceptación:

- Cada capacidad tiene propietario de escritura, DTO versionado, equivalencia legacy y condición de retirada.
- Definir allowlist y conversiones de transporte sin exponer SQL/workflow arbitrario.

Incertidumbres:

- Contratos definitivos del catálogo API e integraciones de uso no demostrado.

### MIG-006 · Diseñar autoridad SQL y evolución expand-contract

PROPUESTA: Único escritor por agregado, esquema aditivo y migración reversible por capacidad.

Fase 2 · P0 · Complejidad Alta · Riesgo Crítico · 6–12 días-persona. Dependencias: MIG-002, MIG-004.

Evidencia de origen:

- [XMLModelProvider/docs/agent-context/01-project-map.md:66](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/01-project-map.md:66>)
- [XMLModelProvider/docs/agent-context/03-database-and-versioning.md:182](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/03-database-and-versioning.md:182>)
- [XMLModelProvider/Version/SPs/SP_FinalizarPartidaConElo.sql:36](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_FinalizarPartidaConElo.sql:36>)

Criterios de aceptación:

- Separar XML, espejo SQL y objeto activo; preflight de tipos por ambiente.
- Documentar drenaje, reconciliación, compatibilidad inversa y punto sin retorno; no migrar EF al arrancar.

Incertidumbres:

- DDL, índices, constraints, volumen y ventana reales.

### MIG-007 · Diseñar identidad, roles y aislamiento

PROPUESTA: Identidad canónica y correspondencias XTUsuario/USUUsuario/ACAAlumno; JWT y políticas por recurso.

Fase 2 · P0 · Complejidad Alta · Riesgo Crítico · 6–12 días-persona. Dependencias: MIG-002, MIG-004.

Evidencia de origen:

- [XMLModelProvider/Templates/PageTemplates/Chess/Common/Auth.js:82](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/Common/Auth.js:82>)
- [XMLModelProvider/Templates/PageTemplates/svc/ServiceBase.js:8](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/svc/ServiceBase.js:8>)
- [XMLModelProvider/docs/agent-context/07-classroom.md:32](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/07-classroom.md:32>)

Criterios de aceptación:

- Definir refresh rotatorio, revocación y separación de sesión legacy frente a JWT.
- Matriz docente/alumno/espectador/admin por academia/curso/sesión/partida/estudio; no confiar en IDs del cliente.

Incertidumbres:

- Hasher, proveedores sociales, matriz completa de permisos y caducidades.

### MIG-008 · Extraer tablero sin cambiar legalidad

PROPUESTA: Paquete TypeScript chess-core con motor actual adaptado y contrato de legalidad separado de persistencia.

Fase 3 · P0 · Complejidad Muy alta · Riesgo Crítico · 20–35 días-persona. Dependencias: MIG-003, MIG-005.

Evidencia de origen:

- [XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Board.js:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Board.js:1>)
- [XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Piece.js:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Piece.js:1>)
- [XMLModelProvider/docs/agent-context/10-test-playbook.md:69](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/10-test-playbook.md:69>)

Criterios de aceptación:

- Conservar captura, promoción, al paso, jaque/mate, enroque g/c o torre y premove para ambos colores.
- Aislar variantes; endurecimiento servidor se registra como propuesta distinta, nunca como legalidad SQL ya demostrada.

Incertidumbres:

- Motor de legalidad servidor y cobertura de variantes no demostrados.

### MIG-009 · Extraer PGN/FEN, ramas y replay

PROPUESTA: chess-state con snapshots versionados, replay y PGN real separado de representación.

Fase 3 · P0 · Complejidad Muy alta · Riesgo Alto · 15–28 días-persona. Dependencias: MIG-003, MIG-005.

Evidencia de origen:

- [XMLModelProvider/Templex/Packages/Chess/Views/Analysis/Analysis.Client.js:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/Analysis/Analysis.Client.js:1>)
- [XMLModelProvider/Templex/Packages/Chess/Views/GameViewer/GameViewer.Client.js:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/GameViewer/GameViewer.Client.js:1>)
- [XMLModelProvider/docs/agent-context/10-test-playbook.md:191](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/10-test-playbook.md:191>)

Criterios de aceptación:

- Roundtrip conserva turno, enroques, al paso, pockets, ramas y numeración desde negras.
- Restauración repetida no duplica piezas/plies; historia inválida detiene análisis y ciego/fantasma conserva PGN real.

Incertidumbres:

- Históricos incompletos y fixtures de variantes menos usadas.

### MIG-010 · Aislar workers y perfiles de análisis/bot

PROPUESTA: EngineWorkerAdapter por contexto, cancelación y carga única.

Fase 3 · P1 · Complejidad Alta · Riesgo Alto · 10–18 días-persona. Dependencias: MIG-003, MIG-005.

Evidencia de origen:

- [XMLModelProvider/Templates/PageTemplates/Chess/Common/ChessEngine.js:37](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/Common/ChessEngine.js:37>)
- [XMLModelProvider/Templates/PageTemplates/Chess/Common/ChessEngine.js:69](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/Common/ChessEngine.js:69>)
- [XMLModelProvider/docs/agent-context/06-analysis-and-stockfish.md:46](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/06-analysis-and-stockfish.md:46>)

Criterios de aceptación:

- Analysis mantiene MultiPV 5/profundidad 16; Classroom perfil reconciliado; bots conservan dificultad.
- Descartar resultados antiguos, un fallback y destrucción al salir; probar descarga fría y móvil.

Incertidumbres:

- Rendimiento móvil, WASM publicado y licencias de distribución.

### MIG-011 · Extraer preferencias y catálogos visuales

PROPUESTA: PreferencesAdapter y BoardAppearance con caché por usuario.

Fase 3 · P1 · Complejidad Media · Riesgo Medio · 7–12 días-persona. Dependencias: MIG-003, MIG-005.

Evidencia de origen:

- [XMLModelProvider/docs/agent-context/04-chessbattle.md:35](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/04-chessbattle.md:35>)
- [Environments/Chess/Workflows/Reusable/ObtenerTablerosDisponibles.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Workflows/Reusable/ObtenerTablerosDisponibles.xml:2>)

Criterios de aceptación:

- Persistir/releer servidor; Classic/Classic2/Classic3 siguen locales por usuario con referencias vacías.
- Ciego/fantasma no sobrescriben preferencia; invalidar catálogo al abrir y respetar situación activa y tamaño por modo.

Incertidumbres:

- Homologación de catálogos y recursos por ambiente.

### MIG-012 · Tipar transporte y errores de compatibilidad

PROPUESTA: Axios tipado, LegacyEnvelopeAdapter y contratos TypeScript sin dependencia UI.

Fase 3 · P0 · Complejidad Alta · Riesgo Alto · 8–14 días-persona. Dependencias: MIG-005, MIG-007.

Evidencia de origen:

- [XMLModelProvider/Templates/PageTemplates/Chess/Common/Api.js:29](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/Common/Api.js:29>)
- [XMLModelProvider/Templates/PageTemplates/svc/ServiceBase.js:27](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/svc/ServiceBase.js:27>)

Criterios de aceptación:

- Traducir Success/Messages/ReturnValue/DataTable, aliases y códigos distinguiendo HTTP de error de negocio.
- Refresh compartido single-flight; no repetir escrituras sin idempotencia ni convertir 403 en login genérico.

Incertidumbres:

- Capitalización y serialización reales según controlador.

### MIG-013 · Especificar esquemas XML estructurales

PROPUESTA: XSD propuestos Table/Workflow/Template/Environment y validación semántica independiente.

Fase 4 · P0 · Complejidad Alta · Riesgo Alto · 8–15 días-persona. Dependencias: MIG-005.

Evidencia de origen:

- [Environments/Chess/Tables/PARPartida.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Tables/PARPartida.xml:2>)
- [D:/EVOLVER/ChessAI/07_INVENTARIO_XMLMODELPROVIDER.md:415](<D:/EVOLVER/ChessAI/07_INVENTARIO_XMLMODELPROVIDER.md:415>)

Criterios de aceptación:

- Distinguir bien formado/válido; parser sin DTD/entidades externas y límites de tamaño/profundidad.
- Preservar CDATA, expresiones y orden significativo; nodos desconocidos en cuarentena con fixtures positivos/negativos.

Incertidumbres:

- No se encontró XSD original; extensiones privadas del runtime.

### MIG-014 · Mapear workflows a operaciones explícitas

PROPUESTA: WorkflowContract→Service/LegacyGateway identificado por ruta además de Id.

Fase 4 · P0 · Complejidad Alta · Riesgo Crítico · 12–22 días-persona. Dependencias: MIG-002, MIG-012, MIG-013.

Evidencia de origen:

- [Environments/Chess/Workflows/Reusable/RegistrarMovimientoPartida.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Workflows/Reusable/RegistrarMovimientoPartida.xml:2>)
- [Environments/Chess/Workflows/Reusable/RegistrarMovimientoPartida.xml:9](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Workflows/Reusable/RegistrarMovimientoPartida.xml:9>)
- [XMLModelProvider/docs/agent-context/03-database-and-versioning.md:25](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/03-database-and-versioning.md:25>)

Criterios de aceptación:

- Cotejar cliente/parámetros XML/SP/salidas, incluyendo 0/null/cadena y esquema.
- Comparar Environments, Version/Wfs y copias; resolver IDs duplicados sin asumir que Version sea activo.

Incertidumbres:

- Resolución de duplicados y workflows de fuente incompleta.

### MIG-015 · Reconciliar metamodelo, entidades y SQL

PROPUESTA: Diccionario DTO/Entity/View/Expression y matriz de tipos tras inspección de metadatos autorizada.

Fase 4 · P0 · Complejidad Muy alta · Riesgo Crítico · 12–24 días-persona. Dependencias: MIG-006, MIG-013.

Evidencia de origen:

- [Environments/Chess/Tables/PARPartida.xml:17](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Tables/PARPartida.xml:17>)
- [Environments/Chess/Tables/PARPartida.xml:81](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Tables/PARPartida.xml:81>)
- [Environments/Chess/Tables/ALUCurso.xml:109](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Tables/ALUCurso.xml:109>)
- [XMLModelProvider/docs/agent-context/03-database-and-versioning.md:182](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/03-database-and-versioning.md:182>)

Criterios de aceptación:

- 81 entidades del inventario con decisión individual: física, virtual, expresión, compatibilidad o aplazamiento explícito.
- Resolver ACATurno/CUREspecialidad y epoch BIGINT/VariacionElo por ambiente; no inventar FK/cardinalidad desde referencia XML.

Incertidumbres:

- DDL efectivo, nulabilidad, claves y huérfanos; requieren acceso posterior.

### MIG-016 · Preservar administración low-code

PROPUESTA: Catálogo de formularios/permisos/reglas y React Admin gradual con backoffice coexistente.

Fase 4 · P1 · Complejidad Alta · Riesgo Alto · 10–20 días-persona. Dependencias: MIG-013, MIG-014, MIG-015.

Evidencia de origen:

- [Environments/Chess/Tables/XTPermisos.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Tables/XTPermisos.xml:2>)
- [Core/Main.aspx:1](<D:/EVOLVER/chess.desa.evolverapps.com/Core/Main.aspx:1>)
- [DataForms/Browse/Browse.aspx:120](<D:/EVOLVER/chess.desa.evolverapps.com/DataForms/Browse/Browse.aspx:120>)

Criterios de aceptación:

- Cada mantenimiento/lookup/reporte usado tiene aceptación y destino.
- No retirar pantalla dinámica sin equivalente o continuidad; fórmulas XML no se ejecutan arbitrariamente.

Incertidumbres:

- Uso efectivo de formularios/reportes y generación cerrada.

### MIG-017 · Preservar movimientos y emparejamiento atómico

PROPUESTA: MatchService/ChallengeService delegan a SP autoritativos hasta demostrar reemplazo equivalente.

Fase 5 · P0 · Complejidad Muy alta · Riesgo Crítico · 15–28 días-persona. Dependencias: MIG-008, MIG-009, MIG-014, MIG-015.

Evidencia de origen:

- [XMLModelProvider/Version/SPs/SP_RegistrarMovimientoPartida.sql:37](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_RegistrarMovimientoPartida.sql:37>)
- [XMLModelProvider/Version/SPs/SP_TomarDesafio.sql:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_TomarDesafio.sql:1>)
- [XMLModelProvider/docs/agent-context/05-matchmaking-rtc-rematch.md:25](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/05-matchmaking-rtc-rematch.md:25>)

Criterios de aceptación:

- Dos aceptaciones generan una partida y cancelan desafíos incompatibles; conservar F5/revancha/colores.
- ExpectedPly, turno e idempotencia resuelven retrasos; no permitir escritura EF paralela sobre agregado.

Incertidumbres:

- Legalidad profunda servidor y arbitraje jugada/timeout en frontera.

### MIG-018 · Preservar reloj y cierre transaccional

PROPUESTA: ClockService/MatchFinalizationService con epoch servidor y cierre único.

Fase 5 · P0 · Complejidad Muy alta · Riesgo Crítico · 12–22 días-persona. Dependencias: MIG-014, MIG-015, MIG-017.

Evidencia de origen:

- [XMLModelProvider/Version/SPs/SP_ResolverFinalPorTiempo.sql:57](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_ResolverFinalPorTiempo.sql:57>)
- [XMLModelProvider/Version/SPs/SP_ActualizarSnapshotPartida.sql:29](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_ActualizarSnapshotPartida.sql:29>)
- [XMLModelProvider/Version/SPs/SP_FinalizarPartidaConElo.sql:36](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_FinalizarPartidaConElo.sql:36>)

Criterios de aceptación:

- Expiración de cada color declara al oponente ganador; TIEMPO_AUN_VIGENTE recupera estado y reintento acotado.
- Carrera movimiento/snapshot/fin no reabre partida ni duplica Elo; excluir Classroom/Analysis/Puzzle/Review.

Incertidumbres:

- Frontera de recepción, reloj host y atomicidad entre procedimientos.

### MIG-019 · Conservar ratings y torneos

PROPUESTA: RatingService/TournamentService con contexto y redondeo persistido.

Fase 5 · P0 · Complejidad Alta · Riesgo Crítico · 12–22 días-persona. Dependencias: MIG-015, MIG-018.

Evidencia de origen:

- [XMLModelProvider/Version/SPs/SP_FinalizarPartidaConElo.sql:221](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_FinalizarPartidaConElo.sql:221>)
- [XMLModelProvider/Version/SPs/SP_PostProcesarPartidaTorneo.sql:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_PostProcesarPartidaTorneo.sql:1>)
- [XMLModelProvider/Version/SPs/SP_CrearPartidaTorneoArena.sql:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_CrearPartidaTorneoArena.sql:1>)
- [XMLModelProvider/Version/SPs/SP_EmparejarTorneoSuizo.sql:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_EmparejarTorneoSuizo.sql:1>)

Criterios de aceptación:

- Fixtures prueban resultado exacto y cierre único para ambos jugadores/ratings.
- Cierre después del torneo conserva Elo y excluye clasificación; FEN Handicap solo tipo 6, validado al guardar y propagado sin redefinir reglas.

Incertidumbres:

- Algoritmos y despliegue completos; reconstrucción histórica requiere alcance separado.

### MIG-020 · Preservar acceso LMS, asistencia y saldo

PROPUESTA: ClassroomAccessService con autorización servidor y correspondencia de identidades.

Fase 5 · P0 · Complejidad Alta · Riesgo Crítico · 10–18 días-persona. Dependencias: MIG-007, MIG-014, MIG-015.

Evidencia de origen:

- [XMLModelProvider/Version/SPs/safe_LMS_EnterCourse.sql:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/safe_LMS_EnterCourse.sql:1>)
- [XMLModelProvider/Version/SPs/safe_LMS_JoinSession.sql:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/safe_LMS_JoinSession.sql:1>)
- [XMLModelProvider/docs/agent-context/07-classroom.md:32](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/07-classroom.md:32>)

Criterios de aceptación:

- Matrícula aprobada y asistencia; monto exactamente cero no consume, NULL conserva protección y docente no consume.
- Sin autorización no hay contenido/chat/video/RTC; doble aceptación no duplica descuento.

Incertidumbres:

- Transacciones efectivas de asistencia y roles por oferta.

### MIG-021 · Preservar sincronización y asignaciones de aula

PROPUESTA: ClassroomSessionService con revision/moveId/assignmentId y acuse posterior a aplicación.

Fase 5 · P0 · Complejidad Muy alta · Riesgo Crítico · 18–32 días-persona. Dependencias: MIG-008, MIG-009, MIG-020.

Evidencia de origen:

- [XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Messages.js:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Messages.js:1>)
- [XMLModelProvider/Templates/PageTemplates/LMSCourse/common.js:488](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/common.js:488>)
- [XMLModelProvider/docs/agent-context/11-current-roadmap.md:539](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/11-current-roadmap.md:539>)

Criterios de aceptación:

- FEN base/rama discordantes solicitan snapshot; duplicado se descarta y nuevo moveId permite repetir enroque.
- Tres asignaciones y dos alumnos conservan deadlines absolutos, roles/PGN y retorno previo; caída pausa jugadas y reconexión recupera sin F5.

Incertidumbres:

- Durabilidad de estado docente/marcador local y contrato hub efectivo.

### MIG-022 · Preservar cobros, suscripciones y créditos

PROPUESTA: PaymentService/SubscriptionService con adaptador Mercado Pago, inbox y conciliación.

Fase 5 · P0 · Complejidad Alta · Riesgo Crítico · 12–24 días-persona. Dependencias: MIG-007, MIG-014, MIG-015.

Evidencia de origen:

- [XMLModelProvider/Version/SPs/SP_ConfirmarPagoYAsignarSesiones.sql:45](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_ConfirmarPagoYAsignarSesiones.sql:45>)
- [XMLModelProvider/docs/agent-context/03-database-and-versioning.md:48](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/03-database-and-versioning.md:48>)
- [Environments/Chess/Workflows/Reusable/GenerarSuscripcion.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Workflows/Reusable/GenerarSuscripcion.xml:2>)

Criterios de aceptación:

- IdPago duplicado entre payment/subscription acredita una vez; cob_/ins_ mantienen asociación y validación servidor de estado/monto/moneda.
- Sesiones NULL=0, negativo rechazado; secretos fuera del navegador y recuperación sin repetir débito.

Incertidumbres:

- Firma webhook efectiva, sandbox, renovación y compensación.

### MIG-023 · Migrar servicios de estudios, entrenamiento y social

PROPUESTA: StudyService/TrainingService/ProfileService/SocialService.

Fase 5 · P1 · Complejidad Alta · Riesgo Alto · 18–32 días-persona. Dependencias: MIG-009, MIG-011, MIG-014, MIG-015.

Evidencia de origen:

- [Environments/Chess/Workflows/Reusable/ESTEstudio_ValidarPropietario.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Workflows/Reusable/ESTEstudio_ValidarPropietario.xml:2>)
- [Environments/Chess/Workflows/Reusable/RegistrarEjercicioUsuario.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Workflows/Reusable/RegistrarEjercicioUsuario.xml:2>)
- [Environments/Chess/Workflows/Reusable/EnviarMensaje.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Workflows/Reusable/EnviarMensaje.xml:2>)
- [XMLModelProvider/Templates/PageTemplates/svc/services/USUUsuarioService.js:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/svc/services/USUUsuarioService.js:1>)

Criterios de aceptación:

- Conservar permisos propietario/invitado/público, capítulos y PGN sin exponer privados por ID.
- Puzzles/Rush/Battle, progreso, preferencias y chat conservan retorno/tema y deduplicación por ID; nueva batalla obtiene nuevo identificador.

Incertidumbres:

- Retención/históricos y selección/puntaje de ejercicios.

### MIG-024 · Separar media, grabaciones y recuperación

PROPUESTA: MediaService/RecordingService, JitsiAdapter y carga recuperable separados del RTC del tablero.

Fase 5 · P1 · Complejidad Muy alta · Riesgo Alto · 15–28 días-persona. Dependencias: MIG-007, MIG-020, MIG-021.

Evidencia de origen:

- [XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:1>)
- [XMLModelProvider/docs/agent-context/07-classroom.md:350](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/07-classroom.md:350>)
- [XMLModelProvider/docs/agent-context/11-current-roadmap.md:377](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/11-current-roadmap.md:377>)

Criterios de aceptación:

- Conferencia solo para sesión autorizada; micrófono después de videoConferenceJoined; retry se cancela al finalizar.
- Captura/carga fallida conserva recuperación por sesión/docente; verificar formatos/almacenamiento/limpieza antes de sustituir implementación.

Incertidumbres:

- Cambios locales de grabación, endpoints y límites efectivos; política de retención.

### MIG-025 · Crear Controllers y DTOs versionados

PROPUESTA: Chess.Api Controllers/DTOs/Swagger/ProblemDetails y /api/v1.

Fase 6 · P0 · Complejidad Alta · Riesgo Alto · 12–22 días-persona. Dependencias: MIG-004, MIG-005, MIG-012, MIG-014.

Evidencia de origen:

- [D:/EVOLVER/ChessAI/monoproceso.md:174](<D:/EVOLVER/ChessAI/monoproceso.md:174>)
- [D:/EVOLVER/ChessAI/monoproceso.md:175](<D:/EVOLVER/ChessAI/monoproceso.md:175>)
- [XMLModelProvider/Templates/PageTemplates/Chess/Common/Api.js:29](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/Common/Api.js:29>)

Criterios de aceptación:

- Swagger documenta auth, paginación, errores, idempotencia y ejemplos anonimizados; no serializa entidades/tokens legacy.
- Compatibilidad de aliases/códigos solo en borde; no aceptar SQL o nombres arbitrarios de tabla/workflow.

Incertidumbres:

- Contrato del catálogo API y versiones elegidas.

### MIG-026 · Implementar EF Core y límites de AutoMapper

PROPUESTA: ChessDbContext y repositorios por agregado; AutoMapper en proyecciones simples.

Fase 6 · P0 · Complejidad Alta · Riesgo Crítico · 16–28 días-persona. Dependencias: MIG-004, MIG-006, MIG-015, MIG-017, MIG-018, MIG-019, MIG-020, MIG-022, MIG-023.

Evidencia de origen:

- [D:/EVOLVER/ChessAI/monoproceso.md:179](<D:/EVOLVER/ChessAI/monoproceso.md:179>)
- [D:/EVOLVER/ChessAI/monoproceso.md:180](<D:/EVOLVER/ChessAI/monoproceso.md:180>)
- [XMLModelProvider/Version/SPs/SP_FinalizarPartidaConElo.sql:36](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_FinalizarPartidaConElo.sql:36>)

Criterios de aceptación:

- Configurar tablas/esquemas/tipos reales y scopes; no duplicar SP transaccional con SaveChanges.
- Mapear manualmente identidad, permisos, dinero, reloj, variantes, XML y null/0; validar perfiles sin ReverseMap de comandos sensibles.

Incertidumbres:

- DDL aprobado, licencia/versión AutoMapper y constraints nuevos.

### MIG-027 · Implementar JWT, refresh y revocación

PROPUESTA: AuthController/AuthService/RefreshSessionRepository con refresh rotatorio.

Fase 6 · P0 · Complejidad Alta · Riesgo Crítico · 15–28 días-persona. Dependencias: MIG-007, MIG-025.

Evidencia de origen:

- [D:/EVOLVER/ChessAI/monoproceso.md:182](<D:/EVOLVER/ChessAI/monoproceso.md:182>)
- [XMLModelProvider/Templates/PageTemplates/Chess/Common/Auth.js:82](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/Common/Auth.js:82>)
- [Environments/Chess/Tables/XTUsuarioExterno.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Tables/XTUsuarioExterno.xml:2>)
- [Environments/Chess/Tables/XTUsuarioRol.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Tables/XTUsuarioRol.xml:2>)

Criterios de aceptación:

- Validar issuer/audience/firma/algoritmo/expiración; access en memoria, hash refresh servidor y cookie HttpOnly/Secure con CSRF.
- Reuse revoca familia; logout/bloqueo/retiro de rol revocan HTTP/RTC según SLA; token genérico no concede privilegios.

Incertidumbres:

- Hasher, federación, sesiones concurrentes y duración acordada.

### MIG-028 · Migrar RTC con protocolo explícito

PROPUESTA: LegacyRealtimeGateway aislado y Core GameHub/ClassroomHub; migrar salas completas.

Fase 6 · P0 · Complejidad Muy alta · Riesgo Crítico · 18–32 días-persona. Dependencias: MIG-005, MIG-017, MIG-021, MIG-025, MIG-027.

Evidencia de origen:

- [XMLModelProvider/Templates/PageTemplates/Chess/Common/RTCService.js:69](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/Common/RTCService.js:69>)
- [packages.config:11](<D:/EVOLVER/chess.desa.evolverapps.com/packages.config:11>)
- [XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Messages.js:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Messages.js:1>)

Criterios de aceptación:

- Old/old y new/new probados; old/new solo mediante puente explícito, nunca sustitución de paquete in situ.
- Verificar pertenencia/remitente, evitar ecos, deduplicar/reconciliar y reautorizar al reconectar; canal no sustituye autoridad SQL.

Incertidumbres:

- Contrato hub descompilado y viabilidad de puente/sesiones mixtas.

### MIG-029 · Implementar outbox/inbox y concurrencia

PROPUESTA: Outbox SQL e inbox con eventId/aggregateVersion y claves idempotentes.

Fase 6 · P0 · Complejidad Muy alta · Riesgo Crítico · 15–28 días-persona. Dependencias: MIG-006, MIG-017, MIG-018, MIG-021, MIG-022, MIG-025, MIG-026.

Evidencia de origen:

- [XMLModelProvider/Version/SPs/SP_RegistrarMovimientoPartida.sql:49](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_RegistrarMovimientoPartida.sql:49>)
- [XMLModelProvider/Version/SPs/SP_FinalizarPartidaConElo.sql:221](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_FinalizarPartidaConElo.sql:221>)
- [XMLModelProvider/Version/SPs/SP_ConfirmarPagoYAsignarSesiones.sql:45](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_ConfirmarPagoYAsignarSesiones.sql:45>)

Criterios de aceptación:

- Estado y evento en misma transacción autorizada; si SP no lo permite, bloquear corte o usar reconciliación probada sin prometer atomicidad.
- Caída postcommit/prepublicación y duplicado postpublicación no pierden estado ni duplican efectos; retry/errores tienen responsable.

Incertidumbres:

- Cambios autorizables de esquema/SP, volumen y retención.

### MIG-030 · Preparar configuración, observabilidad y despliegue

PROPUESTA: Artefactos inmutables React/API, opciones por ambiente y trazas correlacionadas.

Fase 6 · P0 · Complejidad Alta · Riesgo Alto · 10–20 días-persona. Dependencias: MIG-004, MIG-005, MIG-025, MIG-027, MIG-028, MIG-029.

Evidencia de origen:

- [XMLModelProvider/docs/agent-context/02-working-rules.md:3](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/02-working-rules.md:3>)
- [XMLModelProvider/docs/agent-context/03-database-and-versioning.md:10](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/03-database-and-versioning.md:10>)
- [XMLModelProvider/EvolverConfig.xml:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:1>)

Criterios de aceptación:

- Secretos fuera de Vite/logs y catálogo público/servidor por ambientes propuestos con procedencia.
- Manifiesto JS/WASM/XML/SP/API compatible; probes/métricas/alertas verificables y publicación manual según proceso actual.

Incertidumbres:

- Hosting/certificados/capacidad reales; CI/CD nuevo no existente demostrado.

### MIG-031 · Construir shell React, rutas y sesión

PROPUESTA: Vite/TypeScript/React Router/Axios/Redux Toolkit; Context para dependencias/tema.

Fase 7 · P0 · Complejidad Alta · Riesgo Alto · 10–18 días-persona. Dependencias: MIG-011, MIG-012, MIG-025, MIG-027.

Evidencia de origen:

- [D:/EVOLVER/ChessAI/monoproceso.md:165](<D:/EVOLVER/ChessAI/monoproceso.md:165>)
- [XMLModelProvider/Templex/Packages/Chess/Chess.xml:5](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:5>)
- [XMLModelProvider/Templates/PageTemplates/Chess/Common/Auth.js:153](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/Common/Auth.js:153>)

Criterios de aceptación:

- Deep links, retorno seguro, guards UX y autorización API funcionan tras recarga; limpiar estado al cambiar usuario.
- Preservar URLs legacy con traducción de parámetros; no duplicar conexiones/workers ni guardar credenciales en localStorage.

Incertidumbres:

- URLs externas definitivas y navegadores mínimos.

### MIG-032 · Migrar lobby y tablero de partidas

PROPUESTA: GamePage/LobbyPage/BoardViewport/ClockPanel/ChallengeList.

Fase 7 · P0 · Complejidad Muy alta · Riesgo Crítico · 25–45 días-persona. Dependencias: MIG-008, MIG-009, MIG-011, MIG-017, MIG-018, MIG-019, MIG-028, MIG-031.

Evidencia de origen:

- [XMLModelProvider/Templates/PageTemplates/Chess/ChessBattle/ChessBattle.js:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/ChessBattle/ChessBattle.js:1>)
- [XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Board.js:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Board.js:1>)
- [XMLModelProvider/docs/agent-context/10-test-playbook.md:92](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/10-test-playbook.md:92>)

Criterios de aceptación:

- F5 y segunda sesión restauran servidor; errores de secuencia/timeout recuperan snapshot.
- Conservar invitaciones, revancha humana, bots, variantes y espectador sin mezclar Classroom ni mostrar análisis privado a rivales.

Incertidumbres:

- Paridad visual y comportamiento táctil por variante.

### MIG-033 · Migrar análisis, visor y estudios

PROPUESTA: AnalysisPage/GameViewerPage/StudyDetailPage, MoveTree y EvaluationPanel.

Fase 7 · P1 · Complejidad Alta · Riesgo Alto · 18–32 días-persona. Dependencias: MIG-009, MIG-010, MIG-023, MIG-031.

Evidencia de origen:

- [XMLModelProvider/Templex/Packages/Chess/Views/Analysis/Analysis.Client.js:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/Analysis/Analysis.Client.js:1>)
- [XMLModelProvider/Templex/Packages/Chess/Views/GameViewer/GameViewer.Client.js:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/GameViewer/GameViewer.Client.js:1>)
- [Environments/Chess/Workflows/Reusable/ESTCapitulo_Guardar.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Workflows/Reusable/ESTCapitulo_Guardar.xml:2>)

Criterios de aceptación:

- Ramas/exportar/importar mantienen FEN y capturas sin duplicación; acceso invitado/propietario correcto.
- Un worker por función; cinco PV si existen, caché acotada y profundidad 16 sin alterar bot/Classroom.

Incertidumbres:

- UX de editor, tamaño real de estudios y recursos.

### MIG-034 · Migrar aula, roles y ejercicios

PROPUESTA: ClassroomPage/SessionGate/TeacherToolbar/StudentToolbar/AssignmentPanel.

Fase 7 · P0 · Complejidad Muy alta · Riesgo Crítico · 25–45 días-persona. Dependencias: MIG-008, MIG-009, MIG-020, MIG-021, MIG-028, MIG-031.

Evidencia de origen:

- [XMLModelProvider/Templates/PageTemplates/LMSCourse/common.js:488](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/common.js:488>)
- [XMLModelProvider/docs/agent-context/10-test-playbook.md:177](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/10-test-playbook.md:177>)

Criterios de aceptación:

- Docente y dos alumnos conservan colores/premove/anotaciones tras editar, reconectar y cambiar rama.
- AssignmentId, ack de carga, deadline absoluto, acumulado y retorno previo sobreviven reentrada sin alterar partidas normales.

Incertidumbres:

- Selector reconciliado en MIG-003; correcciones locales aún no publicadas.

### MIG-035 · Migrar conferencia, chat y grabación UI

PROPUESTA: ConferencePanel/ChatPanel/RecordingControls con lifecycle independiente.

Fase 7 · P1 · Complejidad Alta · Riesgo Alto · 15–28 días-persona. Dependencias: MIG-024, MIG-030, MIG-034.

Evidencia de origen:

- [XMLModelProvider/Templates/PageTemplates/LMSCourse/ChatSync.js:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/ChatSync.js:1>)
- [XMLModelProvider/docs/agent-context/11-current-roadmap.md:377](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/11-current-roadmap.md:377>)
- [XMLModelProvider/docs/agent-context/11-current-roadmap.md:590](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/11-current-roadmap.md:590>)

Criterios de aceptación:

- PC/Android/iPhone cubren ingreso temprano/tardío, permiso micrófono y audio bidireccional; fallo media no cierra partida.
- Chat por InternalId y petición única; carga bloqueada/reintento conserva recuperación y limpieza final.

Incertidumbres:

- Captura móvil, almacenamiento y cambios locales.

### MIG-036 · Migrar puzzles, Rush y Battle Rush

PROPUESTA: TrainingPage/PuzzlePage/RushPage/BattleRushPage con estado por modo/tema.

Fase 7 · P1 · Complejidad Alta · Riesgo Alto · 15–26 días-persona. Dependencias: MIG-008, MIG-009, MIG-023, MIG-028, MIG-031.

Evidencia de origen:

- [XMLModelProvider/Templex/Packages/Chess/Chess.xml:9](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Chess.xml:9>)
- [XMLModelProvider/docs/agent-context/11-current-roadmap.md:576](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/11-current-roadmap.md:576>)
- [XMLModelProvider/docs/agent-context/10-test-playbook.md:136](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/10-test-playbook.md:136>)

Criterios de aceptación:

- Volver mantiene tema/dificultad y repetir Rush conserva preferencias sin alterar aula.
- Battle Rush exige nuevo clic/búsqueda y nuevo ID; progreso/plazos no se duplican en reconexión.

Incertidumbres:

- Algoritmos de selección, dificultad y puntaje.

### MIG-037 · Migrar perfil, academias y preferencias

PROPUESTA: ProfilePage/AcademyPage/CoursePage/BoardSettingsDialog.

Fase 7 · P1 · Complejidad Alta · Riesgo Medio · 12–22 días-persona. Dependencias: MIG-011, MIG-020, MIG-023, MIG-026, MIG-031.

Evidencia de origen:

- [XMLModelProvider/Templates/PageTemplates/ChessProfile.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessProfile.xml:2>)
- [XMLModelProvider/Templates/PageTemplates/ChessAcademia.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessAcademia.xml:2>)
- [XMLModelProvider/Templates/PageTemplates/ChessGrupo.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessGrupo.xml:2>)

Criterios de aceptación:

- Elo por modalidad y preferencias confirmadas coinciden con servidor; actualización no pisa otros campos.
- Inscripciones/ofertas mantienen aislamiento y UX móvil; acceso monto cero/NULL se representa correctamente.

Incertidumbres:

- Reglas administrativas restantes e identidad visual aceptada.

### MIG-038 · Migrar torneos y espectadores

PROPUESTA: TournamentListPage/TournamentPage/TournamentEditor.

Fase 7 · P1 · Complejidad Alta · Riesgo Alto · 12–22 días-persona. Dependencias: MIG-019, MIG-028, MIG-031, MIG-032.

Evidencia de origen:

- [XMLModelProvider/Templates/PageTemplates/ChessInfoTournament.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessInfoTournament.xml:2>)
- [XMLModelProvider/Templates/PageTemplates/ChessCreateTournament.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessCreateTournament.xml:2>)
- [XMLModelProvider/docs/agent-context/10-test-playbook.md:284](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/10-test-playbook.md:284>)

Criterios de aceptación:

- Podio/rachas/clasificación y Elo por ritmo comparten snapshot; espectador no mueve.
- FEN Handicap se valida al guardar torneo; finales tardíos excluyen puntaje sin omitir Elo.

Incertidumbres:

- Desempates, escala de espectadores y calendario.

### MIG-039 · Migrar pagos y administración por capacidad

PROPUESTA: PaymentsPage/SubscriptionsPage/AdminRoutes y continuidad del backoffice pendiente.

Fase 7 · P1 · Complejidad Alta · Riesgo Alto · 18–32 días-persona. Dependencias: MIG-016, MIG-022, MIG-025, MIG-026, MIG-027, MIG-031.

Evidencia de origen:

- [XMLModelProvider/Templates/PageTemplates/ChessPayments.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessPayments.xml:2>)
- [XMLModelProvider/Templates/PageTemplates/ChessSubscriptions.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/ChessSubscriptions.xml:2>)
- [Environments/Chess/Tables/XTPermisos.xml:2](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Tables/XTPermisos.xml:2>)

Criterios de aceptación:

- UI muestra pago confirmado, no acredita por retorno del navegador; duplicado conserva idempotencia.
- Permisos por entidad/operación y formularios aceptados; capacidad sin paridad sigue legacy y bloquea retiro total.

Incertidumbres:

- Reportes/CRUD usados e integraciones administrativas.

### MIG-040 · Verificar contratos y XML durante convivencia

PROPUESTA: Fixtures y comparación normalizada legacy/nuevo con escrituras aisladas.

Fase 8 · P0 · Complejidad Alta · Riesgo Alto · 10–18 días-persona. Dependencias: MIG-012, MIG-013, MIG-014, MIG-015, MIG-025, MIG-026, MIG-027.

Evidencia de origen:

- [XMLModelProvider/Templates/PageTemplates/svc/ServiceBase.js:27](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/svc/ServiceBase.js:27>)
- [Environments/Chess/Workflows/Reusable/RegistrarMovimientoPartida.xml:9](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Workflows/Reusable/RegistrarMovimientoPartida.xml:9>)
- [D:/EVOLVER/ChessAI/07_INVENTARIO_XMLMODELPROVIDER.md:415](<D:/EVOLVER/ChessAI/07_INVENTARIO_XMLMODELPROVIDER.md:415>)

Criterios de aceptación:

- Cubrir nulos, aliases, enums negativos, errores/paginación/permisos con expected explícito.
- Shadow solo de lecturas sin efectos: nunca duplicar pago, asistencia, movimiento ni workflow de escritura.

Incertidumbres:

- Fixtures y entorno de pruebas autorizados.

### MIG-041 · Verificar legalidad, reloj y resultados

PROPUESTA: Suite diferencial por variante y carreras de movimiento/fin/Elo.

Fase 8 · P0 · Complejidad Muy alta · Riesgo Crítico · 15–28 días-persona. Dependencias: MIG-032, MIG-033, MIG-036, MIG-038, MIG-040.

Evidencia de origen:

- [XMLModelProvider/docs/agent-context/10-test-playbook.md:69](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/10-test-playbook.md:69>)
- [XMLModelProvider/docs/agent-context/10-test-playbook.md:284](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/10-test-playbook.md:284>)
- [XMLModelProvider/Version/SPs/SP_FinalizarPartidaConElo.sql:226](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_FinalizarPartidaConElo.sql:226>)

Criterios de aceptación:

- Cubrir enroque/al paso/promoción/drops/ocultación/replay/PGN inválido sin alterar legalidad conocida.
- Dos cierres, jugada tardía y snapshot obsoleto conservan resultado/ratings únicos; frontera temporal probada.

Incertidumbres:

- Corpus de variantes y publicación de casos pendientes.

### MIG-042 · Verificar RTC, aula y media multidispositivo

PROPUESTA: Pruebas con cuentas independientes, pérdida/reordenamiento/duplicación y móviles.

Fase 8 · P0 · Complejidad Muy alta · Riesgo Crítico · 15–28 días-persona. Dependencias: MIG-028, MIG-034, MIG-035, MIG-040.

Evidencia de origen:

- [XMLModelProvider/docs/agent-context/10-test-playbook.md:200](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/10-test-playbook.md:200>)
- [XMLModelProvider/docs/agent-context/10-test-playbook.md:266](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/10-test-playbook.md:266>)
- [XMLModelProvider/docs/agent-context/02-working-rules.md:94](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/02-working-rules.md:94>)

Criterios de aceptación:

- Docente y dos alumnos prueban enroque repetido, ramas, pérdida RTC, snapshot inválido y movimiento efectivo posterior.
- Old/old, new/new y puente si elegido; fallos Jitsi/worker/grabación se aíslan del RTC y de sesiones ajenas.

Incertidumbres:

- Dispositivos, red y publicación manual disponibles.

### MIG-043 · Verificar seguridad, cobros y aislamiento

PROPUESTA: Pruebas de autorización por recurso y efectos externos.

Fase 8 · P0 · Complejidad Alta · Riesgo Crítico · 12–24 días-persona. Dependencias: MIG-022, MIG-027, MIG-029, MIG-035, MIG-039, MIG-040.

Evidencia de origen:

- [XMLModelProvider/docs/agent-context/07-classroom.md:32](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/07-classroom.md:32>)
- [XMLModelProvider/Version/SPs/SP_ConfirmarPagoYAsignarSesiones.sql:45](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_ConfirmarPagoYAsignarSesiones.sql:45>)
- [XMLModelProvider/Templates/PageTemplates/Chess/Common/Auth.js:82](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/Common/Auth.js:82>)

Criterios de aceptación:

- Manipular identidad/rol/sala/estudio o reusar refresh no concede acceso; revocación afecta RTC según SLA.
- Firma inválida, duplicado y desorden de webhook no acreditan; asistencia repetida/monto cero/NULL mantienen saldo.

Incertidumbres:

- Sandbox, aprobación de pruebas y política de revocación.

### MIG-044 · Ensayar carga y recuperación operativa

PROPUESTA: Ensayo backup/restauración, outbox, soak y presupuesto de rendimiento.

Fase 8 · P0 · Complejidad Alta · Riesgo Alto · 12–24 días-persona. Dependencias: MIG-030, MIG-032, MIG-033, MIG-034, MIG-035, MIG-039, MIG-041, MIG-042, MIG-043.

Evidencia de origen:

- [XMLModelProvider/docs/agent-context/10-test-playbook.md:118](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/10-test-playbook.md:118>)
- [XMLModelProvider/docs/agent-context/11-current-roadmap.md:391](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/11-current-roadmap.md:391>)
- [XMLModelProvider/docs/agent-context/03-database-and-versioning.md:10](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/03-database-and-versioning.md:10>)

Criterios de aceptación:

- Acordar SLO/RTO/RPO desde baseline medido y probar caída API/hub/proveedor/worker.
- Fallo alrededor de commit/outbox preserva contadores/saldos/plies; rollback no pierde escrituras confirmadas.

Incertidumbres:

- Carga, infraestructura y objetivos de recuperación reales.

### MIG-045 · Preparar release y reconciliación por ambiente

PROPUESTA: Paquete de release/preflight con respaldos probados.

Fase 9 · P0 · Complejidad Alta · Riesgo Crítico · 6–12 días-persona. Dependencias: MIG-040, MIG-041, MIG-042, MIG-043, MIG-044.

Evidencia de origen:

- [XMLModelProvider/docs/agent-context/03-database-and-versioning.md:10](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/03-database-and-versioning.md:10>)
- [XMLModelProvider/docs/agent-context/02-working-rules.md:64](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/02-working-rules.md:64>)

Criterios de aceptación:

- Verificar plataforma soportada, licencia, secretos y compatibilidad SP/XML/cliente por ambiente.
- Reconciliar claves/conteos/saldos/ratings/snapshots; diferencia no explicada bloquea publicación.

Incertidumbres:

- Acceso autorizado, ventana y metadatos reales.

### MIG-046 · Ejecutar piloto por cohorte y sala completa

PROPUESTA: Canary lectura/perfil y luego nuevas partidas/aulas con ownerEpoch por agregado.

Fase 9 · P0 · Complejidad Alta · Riesgo Crítico · 8–15 días-persona. Dependencias: MIG-045.

Evidencia de origen:

- [XMLModelProvider/docs/agent-context/05-matchmaking-rtc-rematch.md:34](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/05-matchmaking-rtc-rematch.md:34>)
- [XMLModelProvider/docs/agent-context/07-classroom.md:14](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/07-classroom.md:14>)
- [XMLModelProvider/Templates/PageTemplates/Chess/Common/RTCService.js:69](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/Common/RTCService.js:69>)

Criterios de aceptación:

- Matchmaking no divide protocolos; salas activas siguen versión hasta cerrar.
- Comparar métricas/divergencia/saldos/cierres durante ventana acordada; corrupción detiene altas nuevas.

Incertidumbres:

- Cohorte/ventana y soporte humano.

### MIG-047 · Ampliar tráfico y ensayar reversión

PROPUESTA: Incrementos de cohortes y rollback de rutas preservando datos.

Fase 9 · P0 · Complejidad Alta · Riesgo Crítico · 6–12 días-persona. Dependencias: MIG-046.

Evidencia de origen:

- [XMLModelProvider/docs/agent-context/02-working-rules.md:6](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/02-working-rules.md:6>)
- [XMLModelProvider/docs/agent-context/03-database-and-versioning.md:10](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/03-database-and-versioning.md:10>)
- [XMLModelProvider/Version/SPs/SP_ActualizarSnapshotPartida.sql:31](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_ActualizarSnapshotPartida.sql:31>)

Criterios de aceptación:

- Cada incremento tiene responsable/gate/métricas; reversión suspende altas, drena salas y mantiene un escritor.
- Si legacy no interpreta nuevas escrituras, roll-forward/reparación aprobada; no restaurar backup sobre transacciones nuevas.

Incertidumbres:

- Tiempo de drenaje y ventana de compatibilidad.

### MIG-048 · Retirar legacy solo con paridad aceptada

PROPUESTA: Retiro por ruta/workflow/DLL/reporte con archivo de evidencia.

Fase 9 · P1 · Complejidad Alta · Riesgo Alto · 8–16 días-persona. Dependencias: MIG-047.

Evidencia de origen:

- [XMLModelProvider/docs/agent-context/01-project-map.md:25](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/docs/agent-context/01-project-map.md:25>)
- [D:/EVOLVER/ChessAI/10_INCERTIDUMBRES_DETECTADAS.md:9](<D:/EVOLVER/ChessAI/10_INCERTIDUMBRES_DETECTADAS.md:9>)
- [D:/EVOLVER/ChessAI/monoproceso.md:212](<D:/EVOLVER/ChessAI/monoproceso.md:212>)

Criterios de aceptación:

- Cero consumidores en ventana acordada, todas las capacidades aceptadas incluidas administración/media, sin incógnitas críticas.
- Conservar exportaciones/runbooks/procedencia; PythonChessAnalysisTest sigue laboratorio/oráculo salvo decisión separada.

Incertidumbres:

- Consumo dinámico desconocido, integraciones cerradas y retención.

## Suposiciones detectadas

| Suposición / motivo | Evidencia | Impacto |
| --- | --- | --- |
| Seis FTE y apoyo de negocio/DBA para dimensionar | monoproceso.md define tecnología, no personal | Reestimar al asignar equipo |
| Conservar SP como autoridad reduce cambio simultáneo | SP_FinalizarPartidaConElo.sql:36, 221; 01-project-map.md:66 | La definición desplegada sigue pendiente de verificar |
| Compatibilidad de transporte no exige reproducir permisos débiles | ServiceBase.js:8; RegistrarMovimientoPartida.xml:2 | Revisar acceso genérico y autorización explícita sin declarar explotación demostrada |
| Administración/media pueden superar rangos | 10_INCERTIDUMBRES_DETECTADAS.md:9; LMSCourse/script.js:1 | Reestimar antes de retirar plataforma completa |

## Gates de plataforma verificados el 2026-10-31

- .NET 8 permanece baseline solicitado. Soporte termina el 2026-11-10: [Microsoft .NET Blog](https://devblogs.microsoft.com/dotnet/dotnet-8-9-end-of-support/). MIG-004 exige decisión explícita sobre una LTS soportada antes de implementar.
- SignalR Core no es compatible con clientes/servidores ASP.NET SignalR: [Microsoft Learn](https://learn.microsoft.com/en-us/aspnet/core/signalr/version-differences?view=aspnetcore-10.0). MIG-028 exige migrar ambos extremos o un puente probado.
- AutoMapper sigue requerido. Fijar versión y licencia aplicable: [documentación oficial](https://docs.automapper.io/en/latest/index.html), [licencia](https://docs.automapper.io/en/latest/License-configuration.html). No se presume gratuidad, no se emite juicio legal ni se compra/activa licencia.

## Estado

48 ítems propuestos, ninguno declarado implementado. Se verifican JSON, dependencias y referencias locales como control documental; no se ejecutan builds, bases de datos ni pruebas funcionales. Enumeración completa no significa migración ejecutable completa.

