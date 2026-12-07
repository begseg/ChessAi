# Fase 08 — Reuso controlado del corpus de Fase 01

Fuente interna: `evidence/MATRIZ_PARIDAD_LEGACY_NUEVO_20261104.md` y su registro de observaciones públicas. Esta fase reutiliza los siguientes casos como referencias de ejecución, no como evidencia de equivalencia ni autorización de navegar, autenticar o escribir en legacy.

| Referencia Fase 01 | Caso Fase 08 asociado | Reuso permitido | Límite |
| --- | --- | --- | --- |
| Landing pública / marca, hero, CTA y tablero | E2E-PUB-01 | Breakpoints, navegación de teclado, estados de carga/error y captura del sistema nuevo | No comparar píxel a píxel ni concluir paridad sin captura QA autorizada |
| Login, registro y recuperación | IDN-01, IDN-02, E2E-PUB-01 | Fronteras de sesión, términos y recuperación como guion de QA | No usar cuentas, callbacks sociales ni proveedores legacy |
| Landing Train / academias | E2E-ACA-01, TRN-01 | Descubribilidad, CTA y separación entre academia/entrenamiento | Nomenclatura/arquitectura requieren Producto/UX |
| Landing Learn / estudios | TRN-01, E2E-ERR-01 | Estados públicos, accesibilidad y manejo de rutas | No inferir equivalencia de contenidos o progreso |
| Ruta inexistente legacy vs SPA | E2E-ERR-01 | Registrar código HTTP, vista de error y contrato esperado del nuevo | Producto/QA deben decidir contrato de transporte |
| Superficies `RequiresAuthentication=False` | NEG-AUTH-401, NEG-ROLE-403 | Inventario de frontera pública/privada moderno | No acceder rutas sensibles legacy sin autorización |
| Juego, ranking y práctica públicos | GAM-01, GAM-02, E2E-GAM-01 | Captura pasiva de estados vacíos/públicos y exclusión de tercero | No afirmar paridad de Elo, torneo, FEN/PGN o interacción |

Cada resultado nuevo debe enlazar la referencia Fase 01, el identificador Fase 08, la evidencia local y el estado `pendiente`, `pasó` o `falló`. El estado `pasó` sólo demuestra el criterio local; la paridad requiere la matriz y aprobaciones correspondientes.

