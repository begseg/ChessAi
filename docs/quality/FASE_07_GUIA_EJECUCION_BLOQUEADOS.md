# Fase 07 — Guiones preparados para casos autenticados o mutables

**Estado:** `prepared-not-executed`  
**Alcance:** preparación de QA; no otorga autorización de acceso, creación de datos, envío de formularios, pago, aula, Jitsi, ni cambio en legacy o `chess_local`.

## Reglas de ejecución

1. Legacy se consulta en sesión separada y estrictamente de solo lectura.
2. Cada ejecución requiere cuenta temporal nominada por QA, fixture anonimizado, dueño del dataset, vigencia y mecanismo de eliminación/rollback en ambiente nuevo.
3. Toda captura debe ocultar credenciales, identificadores técnicos, correo, tokens, URLs firmadas y filas que no pertenezcan al fixture.
4. Se detiene el caso ante una escritura no prevista, información sensible expuesta o diferencia que no tenga decisión aprobada.
5. Un resultado sólo puede pasar a `verified` con evidencia de ambos sistemas, resultado esperado aprobado y responsable QA/Producto indicado.

## Casos de identidad

| Caso | Rol / datos requeridos | Guion no ejecutado | Evidencia esperada | Aprobación necesaria |
| --- | --- | --- | --- | --- |
| `F7-ID-01` login válido, inválido y recuperación | visitante y cuenta temporal; fixture de contraseña/recuperación administrado por QA | Abrir login, capturar foco/labels/error; ejecutar credenciales sólo en nuevo desechable y legacy bajo cuenta autorizada; nunca registrar la contraseña. | Estado inicial, error seguro, éxito/redirección y recuperación sin datos sensibles. | QA + Seguridad + Producto para flujos y proveedor. |
| `F7-ID-02` registro, consentimiento y unicidad | dataset desechable, correo de prueba bajo control QA, regla de clave aprobada | Verificar contrato; para envío usar sólo ambiente nuevo desechable y reversa probada; legacy no se registra sin permiso específico. | Campos, consentimiento, política, errores y resultado de reversa. | QA + Legal + Seguridad + Producto. |
| `F7-ID-03` navegación de sesión y logout | jugador temporal, instructor temporal, administrador temporal | Abrir menú y navegar sin crear datos; comprobar frontera antes/después de inicio y cierre. | Capturas saneadas por rol, rutas, denegación y foco. | QA + Seguridad. |

## Casos funcionales de frontoffice

| Caso | Rol / fixture | Guion no ejecutado | Evidencia esperada | Aprobación necesaria |
| --- | --- | --- | --- | --- |
| `F7-GAME-01` juego, reto y reconexión | dos jugadores temporales, partida aislada, reloj y variante definidos | Ejecutar partida en ambiente nuevo aislado; legacy sólo si dueño lo autoriza. Capturar lobby, reloj, reconexión y cierre. | Resultado, Elo, error/reintento y limpieza de fixture. | QA + Producto + Arquitectura/Realtime. |
| `F7-TOURN-01` torneo/ranking | organizador, jugador, espectador; torneo y rondas de fixture | Abrir grilla, filtros, inscripción, pairing y ranking sólo en fixture; evitar torneos reales. | Estados vacío/carga/error, permisos, ranking y rollback. | QA + Producto + DBA. |
| `F7-TRAIN-01` ejercicio, Rush y Battle | jugador temporal, ejercicio/tema y rival de fixture | Resolver intento y capturar feedback/progreso; no usar datos compartidos. | Secuencia, validación, progreso, intento y estado reconexión. | QA + Producto + Arquitectura/Realtime. |
| `F7-ACA-01` catálogo, matrícula y aula | visitante, estudiante, docente y administrador de academia; academia→curso→oferta→matrícula→sesión/Jitsi fixture | Comparar catálogo y gestión por rol; entrar a aula sólo con sesión/Jitsi de prueba aprobada. | Grillas, detalle, acciones, permisos, asistencia, medios y limpieza. | QA + Producto + Seguridad + Infraestructura. |
| `F7-PAY-01` cobro, crédito y reembolso | sandbox de proveedor y lote de conciliación sintético | Mantener diferido hasta proveedor aprobado; webhook sólo firmado y con idempotencia. | Evento firmado, conciliación, auditoría y reversa. | Finanzas + Seguridad + DBA + QA. |

## Casos de backoffice

| Caso | Rol / fixture | Guion no ejecutado | Evidencia esperada | Aprobación necesaria |
| --- | --- | --- | --- | --- |
| `F7-ADM-01` shell, menú y permisos | administrador, gestor de contenido, gestor de torneos, soporte y usuario denegado | Capturar menú legacy por cada rol y el menú nuevo equivalente; no crear/editar/eliminar en la primera pasada. | Matriz rol→menú→ruta→denegación, foco y responsive. | Seguridad + QA + Producto. |
| `F7-ADM-02` catálogos y grillas | gestor de contenido; fixture de bot/tema/ejercicio/capítulo/curso | Ver lista, filtro, paginación, detalle y edición por separado; sólo usar dataset reversible. | Estado de grilla, detalle, formularios, mensajes y auditoría. | QA + Producto + DBA. |
| `F7-ADM-03` academia, cursos y aula | administrador de academia; árbol de fixture completo | Validar el orden padre→hijo sin usar entidad real: academia, curso, oferta, matrícula, sesión. | Dependencias de formulario, permisos, grillas y trazabilidad. | QA + Producto + DBA + Seguridad. |

## Capturas legacy pendientes que no requieren escritura

| Solicitud | Rol mínimo | Captura saneada requerida | Uso en Fase 07 |
| --- | --- | --- | --- |
| Responsive 320/768 | visitante | landing, login, registro, juego, estudio y academia, con viewport visible | Comparar diseño aprobado por breakpoint. |
| Menú de backoffice | cada rol citado | menú expandido, ruta destino, estado vacío/error y denegación | Inventario de permisos y navegación. |
| Detalle/grilla | administrador y lector | lista, filtros, paginación, ver/editar separados, modal/mensaje | Paridad de patrones operativos. |

No existe una aprobación implícita por la existencia de este guion. Cada fila sigue bloqueada hasta que los insumos y las aprobaciones enumeradas se entreguen explícitamente.
