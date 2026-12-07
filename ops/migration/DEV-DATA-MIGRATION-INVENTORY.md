# Inventario de migración de datos a DEV

Fecha de inventario: 2026-11-19 (America/Lima)  
Origen operativo: producción legacy `planb2_chessface`, obtenida del `Web.config` remoto descargado por FTPS (FTP y SQL Server en modo **sólo lectura**)  
Destino: `javierd2_chessai_desa` / ambiente `dev`  
Legacy: sólo lectura; no es destino ni se modifica.

## Estado comprobado

| Conjunto | Producción legacy | Último DEV comprobado | Regla de idempotencia / disposición |
| --- | ---: | ---: | --- |
| Temas de ejercicios | 60 | 60 | Código `LEGACY-EJE-T-<InternalId>`; conciliado e idempotente. |
| Ejercicios | 21,602 | 21,602 | Código `LEGACY-EJE-P-<InternalId>`; conciliado e idempotente. |
| Categorías de lecciones | 9 | 9 | Código `LEGACY-LEC-C-<InternalId>`; conciliado e idempotente. |
| Lecciones | 11 | 11 | Código `LEGACY-LEC-L-<InternalId>`; conciliado e idempotente. |
| Anuncios | 1 | 1 | Identidad normalizada `Title + Description`; conciliado e idempotente. |
| Transmisiones | 1 | 1 | Identidad normalizada `Title + LinkUrl`; conciliado e idempotente. |
| Categorías de bots | 4 | 4 | Código `LEGACY-BOT-C-<InternalId>`; conciliado e idempotente. |
| Bots | 13 | 13 | Código `LEGACY-BOT-B-<InternalId>`; conserva categoría, dificultad, configuración Stockfish y tiempos; conciliado e idempotente. |
| Academias | 18 | 0 | Requiere resolver `OwnerUserId`, países y media antes de insertar. |
| Cursos | 20 | 0 | Depende de la academia propietaria ya resuelta. |
| Ofertas de curso | Pendiente de conteo relacional | 0 | Depende de curso, docente y academia ya resueltos. |

Los conteos de origen se obtuvieron mediante `SELECT` sobre la conexión contenida en el
`Web.config` remoto de producción el 2026-11-18. La copia temporal remota quedó identificada
por SHA-256 `44a98bf5e885d4827387457e41b8af130a4970bb7349b8f5f36b3536a828aa63`.
Los conteos DEV fueron conciliados después de la importación y publicación DXT del
2026-11-18. La segunda ejecución informó 21,602 ejercicios omitidos por existencia, 0
insertados y 0 rechazados; categorías/lecciones y mensajería también quedaron sin nuevas
inserciones.

## Lote público completado

- Entrenamiento: 60 temas y 21,602 ejercicios; 0 códigos duplicados, 0 FEN vacíos y 0 soluciones vacías.
- Aprender: 9 categorías y 11 lecciones; 0 FEN vacíos.
- Inicio: 1 anuncio y 1 transmisión.
- Media vinculada: dos audios y una imagen de anuncio copiados desde el FTP de producción y verificados por HTTP 200.
- Despliegue: `dev-prod-public-catalog-20261118`, artefacto validado, DXT correcto y `/health/ready` HTTP 200.

## Lote de bots completado

- Se consultaron en modo sólo lectura `Chess_BOTCategoria`, `Chess_BOTBot` y el usuario-bot vinculado de producción.
- Se migraron 4 categorías y 13 bots a DEV, preservando la relación de categoría, dificultad, configuración Stockfish, espera mínima/máxima y ELO disponible. Cuando `BOTBot.Elo` está vacío se usa `USUUsuario.Elo`, que es la relación consultada por la pantalla legacy; si ambos están vacíos el destino conserva `0` sin inventar un rating.
- Se copiaron desde el FTP de producción 4 imágenes de categorías y 12 imágenes de bots. `PruebaBot` no declara imagen en producción y permanece sin imagen.
- Conciliación: 4/4 categorías, 13/13 bots, 0 huérfanos, 0 códigos duplicados y 0 configuraciones vacías. La repetición del importador insertó 0 y omitió 4/13 existentes.
- Despliegue DXT: `dev-prod-bot-catalog-20261119`; `/health/ready` y muestras de media de categoría/bot respondieron HTTP 200.

## Lotes públicos migrados

1. **Entrenamiento**: temas y ejercicios públicos, con sus FEN/PGN y solución.
2. **Aprender**: categorías, lecciones y el media administrado asociado.
3. **Inicio**: anuncios y transmisiones públicas, incluyendo únicamente las imágenes declaradas por cada registro.
4. **Bots**: categorías y perfiles de bots con dificultad, configuración Stockfish, tiempos de espera y media declarada.

Estos lotes usan importadores con origen/destino explícitos, claves de idempotencia y conteos de leído, insertado, omitido y rechazado. La media administrada quedó incluida en el artefacto DXT.

## Lotes bloqueados hasta decisión explícita

| Lote | Motivo | Decisión requerida |
| --- | --- | --- |
| Academias y cursos | Las 18 academias y 20 cursos de producción dependen de propietarios y otras relaciones; DEV tiene una población de identidad distinta. | Indicar si se migran sólo academias públicas y a qué usuario DEV se asigna cada propietario, o autorizar una migración de usuarios con política de privacidad/credenciales. |
| Ofertas, aula y docencia | Referencian academias, cursos y usuarios docentes. | Definir el mapeo de docentes/propietarios DEV y qué datos históricos se excluyen. |
| Inscripciones, pagos, sesiones, partidas y progreso | Son datos personales, financieros o históricos. | Aprobar un alcance separado, reglas de anonimización/retención y reconciliación. |

## Secuencia de ejecución cuando se autorice el lote

1. Ejecutar inventario y modo simulación contra producción/DEV, registrando la versión de origen y las claves que se insertarían.
2. Tomar una copia de seguridad o export lógico del destino DEV y registrar la referencia.
3. Ejecutar el importador idempotente en DEV, sin tocar legacy.
4. Conciliar conteos, claves, FKs, medios y muestras funcionales autenticadas/anónimas.
5. Construir y validar el artefacto DEV; publicar con `Publish-DevWithDxt.ps1`.
6. Verificar `/health/ready`, rutas públicas afectadas y registrar el despliegue en `dbo.DatabaseDeploymentHistory`.

## Criterio de cierre

No se considerará migrado ningún lote sin conteos de conciliación, evidencia de idempotencia, verificación de media y smoke test posterior a la publicación.
