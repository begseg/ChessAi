# Fase 07 — Backlog de correcciones propuesto (sin implementación)

**Estado:** `proposed-from-verified-observations`  
**Uso:** entrada para Fase 5/Producto/QA. Ningún ítem autoriza por sí mismo cambios de React, API, datos, configuración o legacy.

| Prioridad | Backlog | Evidencia | Criterio de aceptación verificable | Dependencias |
| --- | --- | --- | --- | --- |
| P0 | Eliminar desborde de identidad móvil | `F7-VIS-003`, `F7-VIS-004` | A 320/768/1440, `/login` y `/registro` no tienen desborde del documento; logo, campos, error y acción permanecen legibles y alcanzables. | Frontend, QA visual y aprobación UX. |
| P0 | Eliminar desborde de recuperación y restablecimiento móvil | `F7-VIS-019` | A 320/768/1440, `/recuperar-cuenta` y `/restablecer-contrasena` no desbordan el documento; los campos, ayuda y acción siguen legibles y alcanzables. | Frontend y QA visual. |
| P0 | Decidir y alinear contrato público de registro | `F7-UX-005` | Producto/Legal/Seguridad aprueban explícitamente usuario visible/único, consentimiento, proveedor social, recuperación y regla de clave; UI, API y pruebas quedan coherentes. | Producto, Legal, Seguridad, identidad, QA. |
| P0 | Alinear el destino de la tarjeta de estudios del hub | `F7-UX-020` | La tarjeta “Estudiar — Crea estudios y capítulos” de `/inicio` apunta a `/estudios`, conserva nombre accesible coherente y se comprueba en 320/768/1440. | Frontend, Producto/UX y QA visual. |
| P1 | Recuperar fidelidad aprobada de landing y navegación | `F7-VIS-001`, `F7-VIS-002` | Capturas aprobadas 320/768/1440 comparan header, logo, destinos, CTA, tokens y jerarquía contra una referencia aprobada; toda diferencia queda aceptada por Producto/UX. | Producto, UX, QA y capturas legacy autorizadas. |
| P1 | Aumentar y completar teclado del menú | `F7-A11Y-013`, `F7-A11Y-017` | Menú cumple objetivo táctil definido por UX (mínimo recomendado 44×44), foco visible, `aria-expanded` correcto, Escape y Tab/Shift+Tab comprobados en 320/768. | Frontend, UX, QA accesibilidad. |
| P1 | Definir correspondencia de juego, academia y entrenamiento | `F7-VIS-008`, `F7-VIS-010`, `F7-UX-012` | Matriz Producto aprueba cada ruta legacy→nueva como equivalente, diferencia aceptada, reemplazo o retiro; QA dispone de fixture/rol para verificarlas. | Producto, QA, Seguridad, DBA. |
| P1 | No reproducir divulgación de error legacy | `F7-ERR-009` | Error moderno no expone rutas físicas, ids técnicos, sesión, stack ni detalles internos; se registra correlación segura y mensaje de usuario. | Seguridad, backend, observabilidad, QA. |
| P2 | Mejorar descubribilidad de tabla responsive | `F7-UX-014` | Ranking conserva cabeceras/orden, anuncia o indica desplazamiento horizontal y permite teclado/lector de pantalla sin desbordar documento a 320. | Frontend, UX, QA accesibilidad. |
| P2 | Revisar objetivos táctiles del tablero de práctica | `F7-A11Y-022` | UX define objetivo para casillas y controles; en 320/768 se validan tap, teclado, zoom y lector de pantalla con mediciones documentadas. | Frontend, UX y QA accesibilidad. |
| P2 | Validar semántica de grilla del tablero | `F7-A11Y-023` | QA comprueba con lector de pantalla Tab/flechas, orden y anuncio de casilla; cualquier cambio conserva la operación de tablero y se respalda con prueba accesible. | Frontend, Arquitectura y QA accesibilidad. |
| P2 | Ejecutar matriz WCAG y estados UI | `F7-A11Y-007` | Por ruta/viewport: contraste, foco, zoom, semántica, carga, vacío, error y éxito documentados con resultado y evidencia saneada. | QA accesibilidad, UX, fixtures. |
| P2 | Normalizar landmarks de landing y 404 | `F7-A11Y-018` | Cada documento público tiene un único `<main>` y estado 404 mantiene salto al contenido; lector de pantalla identifica los landmarks de forma consistente. | Frontend, QA accesibilidad. |

## No planificable sin insumos externos

- Detalle/edición/grillas de administración: requiere rol, fixture y captura legacy por menú efectivo.
- Éxito/error de formularios, torneo, aula, Jitsi, pago y operaciones mutables: requiere ambiente reversible, dueño de datos y aprobación QA/Seguridad/DBA/Producto según el caso.
- Paridad responsive legacy a 320/768: requiere capturas autorizadas o sesión aislada con emulación controlable.
