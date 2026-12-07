# Fase 05 — corte local y límites de continuación

Fecha: 2026-11-06 (America/Lima)  
Ámbito: servicios de negocio del sistema nuevo. Legacy, sus bases y `http://localhost:8085` no se ejecutaron ni modificaron. Las únicas migraciones de este corte se aplicaron a `chess_local`.

## Resultado

La cobertura local verificable de Fase 05 es **85%**. Es un cálculo ponderado de implementación, persistencia, autorización y pruebas locales; no es paridad legacy, aceptación de negocio ni preparación de corte.

| Vertical | Peso | Cobertura local | Evidencia disponible | Límite que impide aumentar el porcentaje |
| --- | ---: | ---: | --- | --- |
| Juego, bots, matchmaking y realtime | 25% | 90% | partidas, desafíos, cola, reloj, replay, reservas y SignalR privados; carreras SQL e idempotencia | Producto/QA debe decidir variantes, ritmos, Elo/Arena y coexistencia con torneo (`CON-007`, `CON-020`). |
| Academia y aula | 25% | 87% | cadena Academia→Curso→Oferta→Matrícula→Aula, asistencia, tareas, tablero, chat replay-safe, grabación local y realtime | contrato Jitsi: ACL/JWT, grabación y retención administradas (`CON-017`). |
| Pagos manuales y suscripciones locales | 15% | 80% | referencia manual, revisión, cancelación serializada y suscripción pendiente local | proveedor, checkout, webhooks firmados, reembolso, crédito y conciliación (`CON-010`). |
| Entrenamiento, Rush y Battle | 15% | 92% | catálogo, intentos, Rush y Battle con comandos idempotentes, selección congelada y carreras SQL | reglas pedagógicas, ranking y terminación final de Battle (`CON-021`). |
| Perfil y social | 10% | 70% | perfil/medios seguros, amistad direccional, búsqueda acotada, revocación de sesión y auditoría | política de privacidad, bloqueo, presencia, mensajería y consentimiento. |
| Media y grabaciones | 10% | 78% | upload gestionado local, proyección segura, reemplazo, fragmentos y retención/auditoría local | storage administrado, antimalware, cuotas y política aprobada de retención. |

**Cálculo:** `(25×90 + 25×87 + 15×80 + 15×92 + 10×70 + 10×78) / 100 = 84.85`, redondeado a **85%**.

## Último avance verificable

El Corte 05.46 incorpora idempotencia de creación de Rush mediante `CommandId` opcional, índice único filtrado y migración reversible `20261106054157_AddRushSessionCommandId`. La API devuelve la sesión original ante replay y React conserva la clave ante una respuesta incierta. Pasaron `RushSessionTests` 3/3, API 1/1, `TrainingPage` 6/6, carrera SQL Server 1/1, build Release, Vite, guardia Fase 05 y comprobación EF sin diferencias. La migración se aplicó únicamente a `chess_local`.

## Decisión de continuación

No queda un incremento técnicamente defendible dentro de Fase 05 sin inventar una política o integrar un proveedor no autorizado. En particular, implementar bloqueo/presencia/mensajería social, webhooks/cobros/reembolsos, ACL/JWT de Jitsi o almacenamiento/antimalware cambiaría reglas funcionales o requeriría secretos, sandbox, contratos y aprobaciones externos.

La fase **no está cerrada como paridad o go-live**. Para reanudar y superar 85%, el insumo mínimo es una decisión aprobada por Producto/Seguridad/Arquitectura según la fila anterior y, para pagos/Jitsi/media, el contrato técnico del proveedor y un entorno sandbox autorizado. Las decisiones se deben convertir en historias verticales con pruebas antes de elevar el porcentaje.
