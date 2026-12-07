# Evaluación de Stockfish 18 y candidato Stockfish 19

Fecha: 2026-12-02  
Alcance: frontend ChessAI, motor WebAssembly local, sin cambios en legacy ni bases de datos.

## Conclusión ejecutiva

Se recomienda actualizar a **Stockfish.js 19.0.1 / Stockfish 19 Lite single-threaded** mediante una migración controlada. La versión oficial 19 aporta hasta 44 Elo frente a Stockfish 18 y el artefacto Lite usado por ChessAI se reduce aproximadamente 74%. Sin embargo, no debe cambiarse únicamente la dependencia: el perfil Difícil actual alcanza menor profundidad en una de las posiciones al agotar su límite de 1.5 segundos. Además, el benchmark confirmó una opción UCI obsoleta que debe limpiarse en la integración actual y en la candidata.

La actualización se aplicó después de crear un respaldo verificable. ChessAI local ejecuta ahora Stockfish.js 19.0.1 Lite single-threaded; no se publicó en DEV, QA ni producción.

## Migración local aplicada

- Respaldo previo: `.artifacts/stockfish19-preupgrade-20261202-210633.zip`.
- SHA-256: `6B2A2CFB29CC928C4B2828D56B48642800EB663CC5D2FA72E6AE2FF5BE8004DD`.
- Dependencia y lockfile actualizados a 19.0.1.
- Worker, etiquetas y assets públicos actualizados a Stockfish 19.
- `UCI_AnalyseMode` retirado; el benchmark y el Worker real terminan sin diagnósticos UCI.
- FEN inválido rechazado antes de iniciar el Worker.
- Perfil Difícil recalibrado a profundidad objetivo 13, 1,500 ms y MultiPV 6. El tiempo es la restricción autoritativa: si vence antes, se usa la mejor línea válida disponible.
- Los binarios 18 obsoletos fueron retirados tanto de `public` como del `wwwroot` local.

## Inventario real de ChessAI

- Dependencia instalada: `stockfish` 19.0.1.
- Motor publicado y utilizado: `stockfish-19-lite-single.js` + `stockfish-19-lite-single.wasm`.
- Ejecución: Web Worker local, un hilo, 32 MB de hash, MultiPV.
- No hay varias versiones de Stockfish activas. Los nombres Fácil, Normal, Difícil y Análisis son perfiles del mismo motor.
- Las distribuciones Full, Full single-threaded, Lite multi-threaded y ASM están dentro del paquete npm, pero ChessAI no las copia ni las publica.

## Metodología

Equipo de prueba:

- Intel Core i5-6500, 4 núcleos / 4 hilos, 3.20 GHz.
- 15.4 GB RAM.
- Windows 10 Pro.
- Node.js 24.18.0.

Configuración común:

- Distribución Lite single-threaded.
- `Threads=1`, `Hash=32` MB.
- Cuatro posiciones: inicial, medio juego, táctica y final.
- Tres repeticiones por posición y perfil: 12 muestras por perfil, 48 búsquedas por motor, 96 búsquedas comparadas.
- Los comandos reproducen el contrato productivo `go depth N movetime M` y los valores MultiPV vigentes.

Perfiles medidos:

| Perfil | Skill | Profundidad | Tiempo máximo | MultiPV |
|---|---:|---:|---:|---:|
| Fácil | 2 | 6 | 150 ms | 10 |
| Normal | 10 | 10 | 600 ms | 8 |
| Difícil | 18 | 14 | 1,500 ms | 6 |
| Análisis | 20 | 12 | 900 ms | 3 |

## Resultados locales

### Peso y memoria del proceso de prueba

| Métrica | Stockfish 18 Lite | Stockfish 19 Lite | Variación |
|---|---:|---:|---:|
| JS + WASM | 7,316,840 bytes (6.98 MiB) | 1,874,201 bytes (1.79 MiB) | **-74.4%** |
| Memoria RSS al finalizar | 140.41 MB | 115.26 MB | **-17.9%** |

La memoria corresponde al proceso Node del arnés y sirve sólo como comparación relativa. La descarga y memoria reales deben confirmarse en Edge/Chrome con el Worker de producción.

### Latencia y profundidad

| Perfil | SF18 media | SF19 media | Cambio | SF18 p95 | SF19 p95 | Profundidad SF18 / SF19 |
|---|---:|---:|---:|---:|---:|---:|
| Fácil | 50.12 ms | 47.76 ms | **-4.7%** | 103.19 ms | 114.96 ms | 6.00 / 6.00 |
| Normal | 173.67 ms | 197.20 ms | **+13.5%** | 273.14 ms | 378.84 ms | 10.00 / 10.00 |
| Difícil | 913.78 ms | 1,400.87 ms | **+53.3%** | 1,223.60 ms | 1,516.07 ms | 14.00 / 13.75 |
| Análisis | 160.47 ms | 201.78 ms | **+25.7%** | 241.82 ms | 326.37 ms | 12.00 / 12.00 |

Stockfish 19 calcula con una arquitectura y red distintas. Comparar NPS entre versiones no mide directamente la calidad: SF19 puede visitar más o menos nodos y aun así producir una evaluación mejor. El dato operativo relevante es que los perfiles Normal y Análisis continúan dentro de sus presupuestos, mientras que Difícil puede agotar 1.5 segundos antes de completar profundidad 14.

## Beneficio de calidad

El release oficial de Stockfish 19 informa hasta **44 Elo adicionales** frente a Stockfish 18 y más de tres pares ganados por cada par perdido. Stockfish 19 incorpora SFNNv16, entrenamiento actualizado, mejoras de plataforma WebAssembly y validación más estricta de posiciones y comandos.

Fuentes primarias:

- [Release oficial Stockfish 19](https://github.com/official-stockfish/Stockfish/releases/tag/sf_19)
- [Stockfish.js 19.0.1](https://github.com/nmrugg/stockfish.js/releases/tag/v19.0.1)
- [Release oficial Stockfish 18](https://stockfishchess.org/blog/2026/stockfish-18/)

## Compatibilidad y cambios requeridos

1. Actualizado `stockfish` de 18.0.8 a 19.0.1 y su lockfile.
2. Copiados y publicados localmente `stockfish-19-lite-single.js/.wasm`; actualizadas la URL del Worker y las etiquetas visibles.
3. Retirado `setoption name UCI_AnalyseMode value true`. Tanto Stockfish.js 18.0.8 como 19.0.1 respondían `No such option: UCI_AnalyseMode`.
4. Conservar `UCI_LimitStrength`, `Skill Level`, `MultiPV`, `UCI_Chess960`, `UCI_ShowWDL`, `Hash` y `Threads`; están disponibles en el candidato probado.
5. Reforzar la validación previa de FEN/UCI. Stockfish 19 puede terminar el proceso ante posiciones o comandos críticos inválidos.
6. Difícil quedó recalibrado a profundidad 13 con 1,500 ms. También se probó profundidad 13 con 2,000 ms y no garantizó completar la profundidad en todas las posiciones; por ello se mantiene 1.5 s como límite autoritativo.
7. Validar partidas estándar y Chess960, análisis MultiPV, cancelación/reinicio del Worker, caché, WDL y fallback material.
8. Medir en navegador carga fría, tiempo hasta `readyok`, memoria del Worker y respuesta bajo dos análisis consecutivos.

## Criterio de aceptación propuesto

- Sin regresiones en jugadas legales, Chess960, WDL, MultiPV ni cancelación.
- p95 de Fácil menor de 150 ms, Normal menor de 650 ms y Análisis menor de 900 ms.
- Difícil debe alcanzar su profundidad objetivo o documentar explícitamente que el tiempo es la restricción autoritativa.
- Worker listo y primera evaluación dentro del presupuesto actual de 15 segundos.
- Ningún diagnóstico UCI desconocido o crítico en consola.
- Pruebas web focalizadas y build de producción aprobados.

## Validación posterior al cambio

- Pruebas focalizadas: **70/70** aprobadas; suite web completa: **900/900** aprobadas en **143 archivos**.
- Prueba Playwright con Worker real en Chrome: **1/1** aprobada; identidad `Stockfish 19 Lite WASM`, jugada UCI válida y cero diagnósticos.
- Benchmark recalibrado: 48 búsquedas más calentamiento, cero diagnósticos UCI.
- Build web de producción: **307 módulos**.
- `health/ready`, JavaScript y WASM de Stockfish 19: HTTP 200 en localhost.
- No se modificaron bases de datos ni fuentes legacy.

### Revalidación CONS-08 — 2026-12-07

- E2E de navegador con el Worker productivo: **21/21 prácticas** correctas, resultado de `3 perfiles × 7 variantes activas` (Estándar, Rey de la Colina, Chess960, Tres Jaques, Handicap, Ciego y Fantasma).
- Cada escenario ejecutó `e4`, obtuvo una respuesta UCI real de Stockfish 19, revalidó ambas jugadas por el contrato HTTP, mantuvo relojes y terminó con turno de blancas. No apareció el fallback “Reintentar jugada del bot”.
- La última práctica se recuperó tras recargar y el análisis Stockfish 19 se abrió en la misma pantalla después de cerrar la práctica.
- Chess960 conserva su prueba autoritativa de enroque **2/2**. Crazyhouse continúa fuera del catálogo activo: requiere reservas/drops y un motor específico, por lo que no se contó como defecto de una función publicada.
- Benchmark de confirmación, una repetición sobre cuatro posiciones: inicialización **749.63 ms**, memoria **115.13 MB**, p95 Fácil **51.87 ms**, Normal **275.80 ms**, Difícil **1472.94 ms** y Análisis **241.48 ms**; profundidad media objetivo `6/10/13/12` y cero diagnósticos UCI.

## Reproducción

El arnés quedó en `apps/chess-web/scripts/benchmark-stockfish.mjs` y se expone como `npm run benchmark:stockfish`.

Ejemplo para la versión instalada:

```powershell
npm run benchmark:stockfish -- --package-root node_modules/stockfish --label "Stockfish 19 Lite" --repetitions 3 --summary-only true
```

El mismo comando acepta la raíz de otro paquete Stockfish instalado de forma aislada para comparar candidatos sin modificar la dependencia productiva.
