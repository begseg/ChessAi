# Fase 04 — Modelo EF y contratos XML seguros

Fecha: 2026-11-05 (America/Lima)  
Estado: veintitrés cortes locales aplicados y verificados. No constituye paridad legacy ni aprobación de migración de datos.

## Vigésimo tercer corte — recuperación verificable de contratos XML

La auditoría EF detectó una divergencia local entre el historial de migraciones disponible y el esquema físico: el anclaje `TableContractId` ya existía, mientras el ensamblado EF actual no podía reconstruir su antecedente como una migración ejecutable. Además, las revisiones de workflow dependían del tipo `Workflow` sólo en el modelo y las filas de importación no tenían una lista cerrada durable para `Disposition`. La brecha no involucra legacy ni autoriza una importación.

La migración EF `20261105232641_RecoverLegacyXmlContractIntegrity` recupera el contrato físico de forma idempotente en `chess_local`: conserva o crea el anclaje `Table` y su retrorelleno sólo desde `migration.LegacyXmlStaging`, liga las dos revisiones de workflow a `(StagingId, ContentSha256, StagingKind = Workflow)` y restringe las disposiciones de filas País/Academia/Curso a `Imported`, `Skipped` o `Quarantined`. Antes de recrear las FKs, elimina únicamente relaciones de esas tres tablas hacia staging; no lee ni escribe legacy. El `Down` generado restituye el modelo pre-corte para una aplicación limpia. El script de reversa fue generado e inspeccionado, pero no se ejecutó sobre el estado local recuperado.

`Chess.LocalMigrator` aplicó el corte exclusivamente a `chess_local` y confirmó 95 migraciones conocidas, 0 pendientes y 0 diferencias de modelo. Pasaron la guardia Fase 04, `LegacyXmlInspectionTests` 22/22, la negativa SQL Server de disposición inválida 1/1, la negativa SQL Server de revisión Workflow contra staging no Workflow 1/1, build Release y scripts EF forward/rollback inspeccionados. Legacy no fue conectado, leído, ejecutado ni modificado. No cambia porcentaje ni paridad.

El registro histórico del vigésimo segundo corte se conserva abajo como evidencia de la intención funcional; para cualquier ejecución futura se usa exclusivamente la migración de recuperación versionada actual, no ese registro histórico.

## Vigésimo segundo corte — identidad del contrato `Table` staged

La auditoría encontró que `LegacyXmlTableMappingReview` guardaba `TableId`, pero su FK hacia staging sólo verificaba `StagingId + ContentSha256`. El servicio tipado ya parseaba el XML y creaba la revisión con el identificador correcto, pero una escritura SQL local que evitara el servicio podía asociar una revisión de mapeo a un contrato staged de otra tabla o de otro tipo.

La migración EF reversible `20261105221620_AddLegacyTableReviewStagingContractIntegrity` incorpora `TableContractId` a `migration.LegacyXmlStaging`. Para un contrato `Table` conserva el identificador inspeccionado; para los demás XML conserva vacío. El `Up` retrorellena exclusivamente staging local desde su `Identifier`, agrega una clave alternativa `(Id, ContentSha256, TableContractId)`, dos `CHECK` y sustituye la FK de revisión por `(StagingId, ContentSha256, TableId)`. Por ello una revisión `Table` queda ligada al identificador exacto del contrato staged y no puede rotularlo de nuevo. El `Down` retira esta FK, checks, clave y columna, y restaura la relación previa.

El preflight local contó 0 staging `Table` sin identificador y 0 revisiones incompatibles. `Chess.LocalMigrator` aplicó sólo a `chess_local`: 94 migraciones conocidas, 0 pendientes y 0 diferencias de modelo. Pasaron la guardia Fase 04, dominio XML 22/22, la negativa SQL Server `LegacyTableMappingReviewForeignKey_RejectsAMismatchedStagedTableContract` 1/1 y la inspección de scripts EF forward/rollback. Legacy no fue conectado, leído, ejecutado ni modificado.

## Vigésimo primer corte — aprobación durable entre lote y revisión XML

La auditoría del modelo EF y los contratos XML comprobó que los importadores validaban `review.IsApproved` antes de crear un lote, pero la relación durable del lote sólo incluía identificador, huella y tipo `Table`. Una escritura local que evitara el servicio podía, por tanto, relacionar un lote con una revisión no aprobada que coincidiera en los demás datos.

Las migraciones EF reversibles `20261105215123_AddLegacyImportBatchApprovalIntegrity` y `20261105220141_AddLegacyImportBatchApprovalConstraints` incorporan `MappingReviewIsApproved = true` a los lotes locales de País, Academia y Curso, sustituyen la clave alternativa de la revisión por `(Id, ContentSha256, TableId, IsApproved)`, recrean las tres FKs compuestas restrictivas y agregan tres `CHECK` que exigen `[MappingReviewIsApproved] = 1`. La columna no abre un flujo de aprobación ni proyecta una aprobación nueva: la FK más el `CHECK` hacen que el lote únicamente pueda enlazar una revisión aprobada. Sus `Down` revierten en orden seguro los `CHECK`, FKs, índices, columnas y la relación anterior de tres valores.

El preflight local encontró 0 lotes País, Academia y Curso, y 0 vínculos a revisiones no aprobadas. `Chess.LocalMigrator` aplicó exclusivamente a `chess_local` y terminó con 93 migraciones conocidas, 0 pendientes y 0 diferencias de modelo. El modelo de diseño y la negativa SQL Server `LegacyImportBatchApprovalForeignKey_RejectsAnUnapprovedMappingReview` pasaron 2/2; dominio XML 21/21 y la guardia Fase 04 también pasaron. Legacy no fue conectado, leído, ejecutado ni modificado.

## Vigésimo corte — evidencia importada con destino obligatorio

La auditoría del modelo EF y los contratos XML detectó la contraparte de la regla de cuarentena: las tres fábricas de fila ya rechazaban `Imported` sin destino, pero SQL Server no lo impedía si una escritura local evitaba el dominio. Eso podía dejar una evidencia declarada como importada sin País, Academia o Curso local que pudiera reconciliarse o revertirse.

La migración EF reversible `20261105204558_AddLegacyImportImportedTargetConstraints` agrega un `CHECK` por familia: cuando `Disposition = 'Imported'`, el destino concreto debe ser no nulo. Conserva el `CHECK` anterior de cuarentena y no restringe `Skipped`, porque el importador registra allí el destino local existente. `Down` elimina solamente las tres restricciones nuevas.

`Chess.LocalMigrator` aplicó exclusivamente a `chess_local`: 90 migraciones conocidas, 0 pendientes y 0 diferencias de modelo. `LegacyXmlInspectionTests` pasó 21/21; el modelo de diseño y la negativa SQL Server pasaron 2/2, comprobando que tanto una cuarentena con destino como un importado sin destino son rechazados. La guardia Fase 04 pasó. Legacy no fue conectado, leído, ejecutado ni modificado.

## Decimonoveno corte — cuarentena sin destino local

La auditoría EF detectó que `LegacyCountryImportRow`, `LegacyAcademyImportRow` y `LegacyCourseImportRow` exigían un destino para una fila `Imported`, pero no impedían que una fila `Quarantined` conservara uno mediante una escritura que evitara el servicio. Eso contradice la semántica de cuarentena: la evidencia queda pendiente de resolución y no debe adjudicar una entidad local.

La migración reversible `20261105200234_AddLegacyImportQuarantineTargetConstraints` añade tres `CHECK`: cuando `Disposition = 'Quarantined'`, el destino específico de cada familia debe ser `NULL`. El dominio aplica la misma regla al construir una fila. Antes de aplicarla se consultaron sólo los tres conteos locales incompatibles; fueron 0 para País, Academia y Curso. La reversa elimina exclusivamente los tres `CHECK`.

Durante la preparación se detectó un uso de un ensamblado EF desactualizado que produjo una migración vacía; no se aplicó. Se restauró la migración de cronología de finalización bajo su identificador ya registrado, se verificó modelo sin diferencias y sólo después se generó este corte desde un build Release actual. `Chess.LocalMigrator` aplicó exclusivamente a `chess_local`: 89 conocidas, 0 pendientes y 0 diferencias. Dominio XML 132/132, modelo EF 1/1, negativa SQL Server 1/1 y guardia Fase 04 pasaron. Legacy no fue conectado, leído, ejecutado ni modificado.

## Decimoctavo corte — integridad del contrato XML saneado en staging

La auditoría del modelo EF y de los contratos XML distinguió dos huellas: `ContentSha256` identifica el XML original inspeccionado, mientras que el servicio analiza el XML saneado que persiste para no conservar secretos. Esa segunda representación no tenía huella durable propia; una alteración local posterior podía cambiar el contrato revisado sin que la cadena de evidencia la detectara.

La migración EF reversible `20261105195455_AddLegacyXmlSanitizedContentIntegrity` agrega `SanitizedContentSha256` a `migration.LegacyXmlStaging`, retrorellena exclusivamente staging local mediante `SHA2_256` sobre la representación `nvarchar`, exige 64 caracteres hexadecimales y permite `Down` retirando sólo la restricción y la columna. El dominio calcula la misma huella UTF-16LE al crear el staging y `LegacyXmlStagingService` la valida antes de exponer un contrato Table/Workflow o registrar cualquier revisión. Una discrepancia falla cerrada con `legacy_xml.staged_content_integrity_failed`; no intenta recuperar ni releer legacy.

La migración se generó y aplicó desde un build EF aislado exclusivamente a `chess_local`. La comprobación final reportó 89 migraciones aplicadas, cero pendientes y cero diferencias de modelo; `LegacyXmlStaging` contenía 0 filas, 0 hashes con formato inválido y 0 discrepancias. Pasaron las pruebas XML de dominio 20/20, las pruebas de integración focalizadas 7/7 y la guardia Fase 04. Legacy no fue conectado, leído, ejecutado ni modificado.

## Decimoséptimo corte — finalización posterior a la creación del lote XML

El dominio ya rechazaba `Complete()` antes de `CreatedAtUtc`, pero los `CHECK` de SQL Server sólo exigían una conciliación y `CompletedAtUtc` no nulo. Por tanto, una escritura local fuera del servicio podía persistir una finalización anterior a la creación del lote.

La migración EF reversible `20261105193846_AddLegacyImportBatchCompletionChronologyConstraints` sustituye únicamente los tres `CHECK` `ReconciledCounts` de País, Academia y Curso para exigir también `CompletedAtUtc >= CreatedAtUtc`; `Down` restituye las expresiones previas. Se generó mediante un build EF aislado para no detener ni alterar el host local que mantiene sus binarios bloqueados.

El preflight verificó 87 migraciones conocidas, una pendiente y cero diferencias de modelo. `Chess.LocalMigrator` aplicó exclusivamente a `chess_local` y finalizó sin pendientes. Pasaron la guardia Fase 04, dominio XML 18/18, modelo EF 1/1 y la negativa SQL Server 1/1, que comprueba el rechazo de una finalización anterior a creación y de una reversa anterior a conciliación. Legacy no fue conectado, leído, ejecutado ni modificado.

## Decimosexto corte — cronología estricta de reversa

La auditoría del modelo EF y de los contratos de lote comprobó una brecha local: las restricciones previas exigían actor y fechas de reversa/restauración, pero no que `RevertedAtUtc` fuera posterior a la conciliación durable. El dominio prohíbe completar fuera de orden o dos veces, revertir antes de `CompletedAtUtc` y restaurar antes de la reversa. `20261105192525_AddLegacyImportBatchChronologyConstraints` sustituye los tres `CHECK` de ciclo de vida para País, Academia y Curso; `Down` restituye las expresiones anteriores.

La corrección del snapshot se regeneró desde el último diseñador EF verificado, sin SQL manual. El build Release terminó sin advertencias ni errores; las pruebas focalizadas de dominio XML (18/18), modelo EF/contrato (3/3), negativa SQL Server (1/1) y la guardia estructural pasaron. Los scripts EF forward/rollback se inspeccionaron: cada uno elimina y vuelve a crear los tres `CHECK`, y sólo el forward exige `RevertedAtUtc >= CompletedAtUtc`. `Chess.LocalMigrator` aplicó el corte exclusivamente a `chess_local`: 86 conocidas, 0 pendientes y 0 diferencias de modelo. No se conectó, leyó, ejecutó ni modificó legacy.

## Hallazgo prioritario y corte realizado

La auditoría del modelo encontró una brecha de trazabilidad: el sistema podía inspeccionar un contrato XML de workflow sin ejecutar sus actividades, pero no conservaba una revisión tipada, inmutable y vinculada a su huella. El corte agrega esa evidencia, no un ejecutor de workflows.

La migración EF `20261105111429_AddLegacyWorkflowDispositionReviews` crea únicamente `migration.LegacyWorkflowDispositionReviews`. Mantiene el hash del contenido saneado, workflow, actividad declarada, sugerencia técnica, responsable de la decisión, nota, revisor, fecha y `rowversion`. Sus claves foráneas hacia staging y usuarios son restrictivas; los índices permiten buscar por hash/workflow y recuperar la última revisión. `Down` elimina exclusivamente esa tabla.

La comprobación local posterior informó 68 migraciones conocidas, 0 pendientes y 0 diferencias modelo–snapshot. Sólo se aplicó a `chess_local`; legacy no fue escrito, ejecutado ni usado como origen de datos en este corte.

## Segundo corte — revisión por actividad declarada

La lectura estática de los XML de workflow, sin ejecutarlos ni modificarlos, mostró workflows con múltiples actividades declaradas (hasta 16). Una disposición única por workflow no permite atribuir responsable y evidencia a una actividad concreta ni permite inferir que todas comparten un reemplazo moderno. La brecha se resolvió con `LegacyWorkflowActivityDispositionReview`: una evidencia inmutable por actividad, vinculada al `stagingId`, a la huella SHA-256 saneada, al revisor, al identificador/nombre/tipo declarado, responsable, nota y `rowversion`.

La migración EF reversible `20261105121839_AddLegacyWorkflowActivityDispositionReviews` crea solamente `migration.LegacyWorkflowActivityDispositionReviews` con claves foráneas restrictivas a staging y usuario, más índices por huella/workflow/actividad y por orden de revisión. Su `Down` elimina únicamente esa tabla. `POST /api/v1/admin/migration/xml/staging/{stagingId}/workflow-contract/activities/{activityId}/reviews` exige la misma política administrativa, comprueba que `activityId` pertenezca al contrato staged y registra siempre `PendingDecision`; no propone, aprueba ni ejecuta un reemplazo. La grilla Backoffice muestra la última revisión de cada actividad y permite registrar una revisión separada.

`Chess.LocalMigrator` comprobó 70 migraciones conocidas, una pendiente y cero diferencias de modelo; aplicó el corte sólo a `chess_local`; la comprobación posterior informó 70 conocidas, cero pendientes y cero diferencias. Ninguna escritura ocurrió en legacy.

## Tercer corte — orden determinista de evidencia de revisión

La nueva auditoría del modelo EF y los contratos encontró que la consulta de la “última” revisión ordenaba únicamente por `CreatedAtUtc`. Dos revisiones persistidas en la misma marca temporal podían devolver un resultado no determinista, tanto para el workflow global como para una actividad. Es una brecha de trazabilidad local: no afecta ni autoriza ejecución de un workflow legacy.

La migración reversible `20261105124250_AddDeterministicWorkflowReviewOrdering` agrega la secuencia SQL Server aislada `migration.LegacyWorkflowReviewOrder`, la columna generada por base `ReviewOrder` a las dos tablas de revisión, y sus índices de consulta. `LegacyXmlStagingService` selecciona y agrupa la revisión más reciente por ese orden monotónico; los DTOs y Backoffice muestran el número resultante. `Down` restaura los índices por fecha y elimina columnas y secuencia. La migración no crea un ejecutor, no copia payloads y no cambia una sugerencia por una aprobación.

El migrador encontró dos predecesoras pendientes en el modelo local —la reserva de participante de partida ya versionada y este corte— con cero diferencias de modelo. Tras validar ambos cortes locales, aplicó únicamente esas migraciones en `chess_local`; el resultado posterior fue 72 conocidas, 0 pendientes y 0 diferencias. Legacy no fue conectado, leído ni escrito durante la aplicación.

## Cuarto corte — orden determinista de revisión de mapeos `Table`

La misma auditoría comprobó que `LegacyXmlTableMappingReview` aún proyectaba la última revisión con `CreatedAtUtc`. Esto podía escoger de forma no determinista entre dos revisiones de mapeo creadas en la misma marca temporal, aun cuando la UI pudiera habilitar un lote local conforme a esa revisión. No es un flujo legacy ni habilita la importación automática.

La migración reversible `20261105131058_AddDeterministicTableMappingReviewOrdering` añade `ReviewOrder` generado por SQL Server mediante la secuencia aislada existente `migration.LegacyWorkflowReviewOrder`, sustituye el índice `StagingId, CreatedAtUtc` por `StagingId, ReviewOrder` y su `Down` restaura exactamente el índice y elimina la columna. `LegacyXmlStagingService` obtiene la última revisión Table por el orden persistido; el contrato y Backoffice muestran `#ReviewOrder` para que la evidencia visible no dependa de precisión temporal.

La aplicación se limitó a `chess_local`: antes, el migrador reportó 74 conocidas, una pendiente y cero diferencias; después informó 74 conocidas, cero pendientes y cero diferencias. La prueba SQL Server `LegacyTableMappingReviews_UseDatabaseOrderingWhenTimestampsMatch` insertó dos revisiones locales con el mismo `CreatedAtUtc` y confirmó órdenes positivos, distintos y crecientes. No se leyó, ejecutó ni escribió legacy.

## Quinto corte — orden determinista de lotes de importación XML

La auditoría posterior encontró que los lotes locales de importación de País, Academia y Curso se listaban sólo por `CreatedAtUtc`. Cuando dos lotes de conciliación se crean en el mismo instante, la grilla administrativa no dispone de una secuencia de evidencia persistida para establecer cuál es el más reciente. El hallazgo no cambia el contenido, la aprobación ni la ejecución de un XML.

La migración reversible `20261105133041_AddDeterministicLegacyImportBatchOrdering` crea la secuencia aislada `migration.LegacyImportBatchOrder`, agrega `BatchOrder` generado por base a `LegacyCountryImportBatches`, `LegacyAcademyImportBatches` y `LegacyCourseImportBatches`, y sustituye sus índices de fecha por índices de orden. El servicio lista por esa secuencia y los tres contratos/grillas Backoffice exponen `#BatchOrder`. `Down` restaura los índices de fecha y elimina las tres columnas y la secuencia.

El migrador pasó de 75 conocidas, una pendiente y cero diferencias a 75 conocidas, cero pendientes y cero diferencias, sólo sobre `chess_local`. `LegacyCountryImportBatches_UseDatabaseOrderingWhenTimestampsMatch` guardó dos lotes locales con la misma fecha y confirmó órdenes positivos, distintos y crecientes. No se conectó, leyó, ejecutó ni escribió legacy.

## Sexto corte — orden determinista de staging XML

La auditoría del modelo EF, snapshot y contratos comprobó que el primer límite durable de evidencia —`LegacyXmlStaging`— seguía listándose solamente por `CreatedAtUtc`. Dos contratos almacenados en la misma marca temporal podían aparecer con un orden no persistido en la cola Backoffice, aun cuando sus revisiones y lotes posteriores ya tenían orden determinista. La brecha afecta trazabilidad local, no interpreta ni habilita XML legacy.

La migración reversible `20261105135214_AddDeterministicLegacyXmlStagingOrdering` crea la secuencia aislada `migration.LegacyXmlStagingOrder`, agrega `StagingOrder` generado por base a `migration.LegacyXmlStaging` y reemplaza el índice temporal por el índice de orden. El servicio lista por ese valor, el contrato lo transporta y la grilla Backoffice expone `#StagingOrder`. `Down` restaura el índice de fecha y elimina columna y secuencia.

El migrador pasó de 76 conocidas, una pendiente y cero diferencias a 76 conocidas, cero pendientes y cero diferencias, sólo sobre `chess_local`. Las pruebas focalizadas comprueban la configuración EF de la secuencia y que dos filas con igual `CreatedAtUtc` se proyectan por `StagingOrder`; no se ejecutó, leyó ni escribió legacy.

## Séptimo corte — orden determinista de filas de conciliación XML

La auditoría final del corte detectó que el encabezado de cada lote ya tenía `BatchOrder`, pero las filas de conciliación de País, Academia y Curso aún se recuperaban únicamente por `CreatedAtUtc`. Dos filas creadas en la misma marca temporal podían aparecer en un orden no demostrable en el detalle Backoffice, en una repetición idempotente o durante la operación de reversa/restauración. La brecha es local de trazabilidad: no lee, importa ni interpreta datos de legacy.

La migración EF reversible `20261105143439_AddDeterministicLegacyImportRowOrdering` crea la secuencia aislada `migration.LegacyImportRowOrder`, agrega `RowOrder` generado por SQL Server a `LegacyCountryImportRows`, `LegacyAcademyImportRows` y `LegacyCourseImportRows`, e incorpora índices `(BatchId, RowOrder)`. El servicio recupera cada familia por ese orden persistido; los tres contratos exponen `rowOrder` y la grilla Backoffice lo muestra en el detalle de cada lote. `Down` elimina los tres índices y columnas antes de quitar la secuencia.

El migrador pasó de 77 conocidas, una pendiente y cero diferencias a 77 conocidas, cero pendientes y cero diferencias, exclusivamente contra `chess_local`. La integración HTTP verifica que dos filas con igual `CreatedAtUtc` se proyectan por el `RowOrder` persistido, y la prueba SQL Server confirma que la base asigna valores positivos, distintos y crecientes. No se conectó, leyó, ejecutó ni escribió legacy.

## Octavo corte — integridad referencial de los actores de evidencia XML

La auditoría EF posterior halló una asimetría de responsabilidad: `LegacyXmlStagingRecord.UploadedByUserId` y `LegacyXmlTableMappingReview.ReviewedByUserId` se guardaban como GUID, pero no estaban respaldados por una FK a `identity.Users`. Las revisiones de workflow ya tenían ese límite. Sin la restricción, una eliminación de cuenta podía dejar staging o un mapeo técnico sin un actor durable que pudiera ser auditado.

La migración EF reversible `20261105152211_AddLegacyXmlAuditActorIntegrity` agrega los índices por actor y las FKs restrictivas `LegacyXmlStaging.UploadedByUserId → identity.Users.Id` y `LegacyXmlTableMappingReviews.ReviewedByUserId → identity.Users.Id`. El `Down` elimina ambas FKs antes de sus índices. El contrato HTTP y las proyecciones no cambiaron: el corte sólo completa la integridad local de la cadena de evidencia y no habilita la ejecución de XML.

El migrador Release verificó 78 conocidas, una pendiente y cero diferencias de modelo; aplicó el corte exclusivamente a `chess_local` y terminó con 78 conocidas, cero pendientes y cero diferencias. La prueba SQL Server `LegacyXmlAuditActors_RequirePersistedUsers` persiste staging y revisión con usuarios distintos y prueba que SQL Server rechaza eliminar cualquiera de los dos mientras existe la evidencia. No se conectó, leyó, ejecutó ni escribió legacy.

## Noveno corte — actores durables de reversa/restauración de lotes locales

La auditoría de los tres agregados de importación confirmó que una reversa persistía actor y fecha, pero `Restore()` borraba ambos valores y no retenía quién ni cuándo restableció el lote. Eso impedía reconstruir el último ciclo operativo local de País, Academia o Curso.

La migración reversible `20261105155238_AddLegacyImportRestoreAuditActors` agrega `RestoredByUserId` y `RestoredAtUtc` a los tres lotes, con índices y FKs restrictivas hacia `identity.Users`. El dominio conserva la última reversa, exige un actor para restaurar y calcula el estado vigente desde las marcas de reversa/restauración. API, contrato y Backoffice exponen ambos hitos sin ejecutar ni importar contenido legacy. `Down` retira FKs, índices y columnas en orden seguro.

El migrador verificó 79 conocidas, una pendiente y cero diferencias; aplicó únicamente este corte a `chess_local`; después reportó 79 conocidas, cero pendientes y cero diferencias. Dominio XML 15/15, modelo/API 2/2, React de Migración 9/9 y `Test-Phase4DataWorkflow.ps1` pasaron. No se conectó, leyó, ejecutó ni escribió legacy.

## Décimo corte — estado de ciclo de vida no ambiguo para reversa/restauración

La auditoría siguiente detectó que `IsReverted` se infería comparando `RevertedAtUtc` y `RestoredAtUtc`. Dos comandos válidos en la misma precisión de reloj podían dejar un lote restaurado con un estado actual ambiguo. Esto afectaba por igual los tres agregados locales de importación y el Backoffice que determina su acción siguiente; no involucra ni ejecuta un XML ni un dato de legacy.

La migración EF reversible `20261105161306_AddLegacyImportBatchLifecycleState` agrega `LifecycleState` a `LegacyCountryImportBatches`, `LegacyAcademyImportBatches` y `LegacyCourseImportBatches`, con valor `Active`, conversión tipada e índice por estado. Conserva como `Reverted` únicamente el histórico que ya era inequívocamente revertido bajo la regla anterior; marcas iguales se mantienen `Active`, que era también el resultado histórico. `Revert` y `Restore` actualizan el estado durable dentro de la misma transacción que activa/desactiva destinos; los DTOs y la grilla consumen la proyección explícita, con compatibilidad sólo de lectura para respuestas anteriores.

El migrador Release verificó 80 migraciones conocidas, una pendiente y cero diferencias de modelo; aplicó exclusivamente este corte a `chess_local` y terminó con 80 conocidas, cero pendientes y cero diferencias. Dominio XML 16/16 incluye reversa/restauración con fecha idéntica; modelo/API focalizado 4/4, React Migración XML 9/9, build Release API/Vite y `Test-Phase4DataWorkflow.ps1` pasaron. Legacy no fue leído, ejecutado ni escrito.

## Undécimo corte — integridad de huella entre staging y revisiones XML

La auditoría del modelo EF y los contratos existentes identificó que las revisiones Table, workflow y actividad guardaban tanto `StagingId` como `ContentSha256`, pero SQL Server sólo exigía que existiera el staging por identificador. El servicio siempre copiaba la huella del staging, aunque una escritura fuera de ese servicio podía vincular una revisión a la huella de otro contrato. Esta brecha no ejecuta ni importa XML legacy, pero debilita la cadena de evidencia local.

La migración reversible `20261105163552_AddLegacyXmlReviewFingerprintIntegrity` crea la clave alternativa `LegacyXmlStaging(Id, ContentSha256)`, reemplaza las tres FKs simples por FKs compuestas restrictivas y agrega los índices de soporte sobre `(StagingId, ContentSha256)`. `Down` restaura las FKs simples después de quitar las compuestas, índices y clave alternativa. Los DTOs y rutas HTTP no cambian: la huella ya era parte del contrato observable, y ahora SQL Server fuerza que corresponda al contrato staged exacto.

Antes de aplicar se consultaron sólo conteos locales: Table, workflow y actividad tenían 0 desajustes de huella. El migrador Release aplicó únicamente el corte a `chess_local` y reportó 81 conocidas, 0 pendientes y 0 diferencias de modelo. La prueba SQL Server `LegacyXmlReviewFingerprintForeignKey_RejectsMismatchedStagingHash` confirma que una revisión Table con la huella de otro contenido es rechazada. Legacy no fue conectado, leído, ejecutado ni escrito.

## Duodécimo corte — cadena durable de lote hacia contrato revisado

La auditoría EF y de los contratos XML detectó que cada lote local de País, Academia o Curso sólo conservaba `MappingReviewId`. Su `ContentSha256` identifica las filas del lote, no el XML Table revisado; por tanto, la base no podía demostrar por sí sola la huella exacta del contrato que autorizó el lote. El servicio la comprobaba en memoria, pero una escritura ajena al servicio podía perder esa procedencia.

El corte persiste `MappingReviewContentSha256` de forma separada del hash del lote y lo expone como campo aditivo de los tres DTOs de lote. `20261105170043_AddLegacyXmlReviewFingerprintIntegrity` recompone la integridad staging→revisión después de la recuperación local controlada y agrega la nueva columna de procedencia. `20261105170409_AddLegacyImportBatchReviewFingerprintForeignKeys` retrorellena la columna exclusivamente desde `migration.LegacyXmlTableMappingReviews` ya existente en `chess_local`, limita su longitud, crea la clave alternativa `(Id, ContentSha256)` en la revisión Table y reemplaza las tres FKs simples por FKs compuestas restrictivas. Nunca consulta ni escribe legacy. Su `Down` elimina las FKs/índices/clave alternativa y recupera las FKs simples y columnas anteriores.

La negativa SQL Server `LegacyImportBatchFingerprintForeignKey_RejectsMismatchedReviewedContractHash` confirmó que un lote País con el mismo `MappingReviewId` pero la huella de otro contrato es rechazado. `LegacyXmlInspectionTests` pasó 16/16, la guardia estructural Fase 04 pasó, el build Release API e integración no tuvo advertencias ni errores, y el migrador reportó 82 conocidas, 0 pendientes y 0 diferencias. Este corte sigue sin aprobar mapeos ni datos, sin ejecutar XML/workflows y sin acreditar paridad.

## Decimotercer corte — tipo Table durable entre lote y revisión

La auditoría EF posterior verificó que cada lote ya conservaba el identificador y la huella de su revisión Table, pero no el `TableId` de esa revisión. El servicio valida `Pais`, `ACAAcademia` o `ACACurso` en memoria; sin embargo, una escritura local ajena al servicio todavía podía enlazar un lote de un agregado a una revisión de otro Table que compartiera la misma huella. La brecha afecta únicamente la cadena de procedencia local y no interpreta, ejecuta ni importa XML legacy.

La migración EF reversible `20261105173147_AddLegacyImportBatchContractTypeIntegrity` agrega `MappingReviewTableId` a los lotes País, Academia y Curso, con valores por defecto propios de cada agregado para el histórico local. Añade la clave alternativa `LegacyXmlTableMappingReviews(Id, ContentSha256, TableId)` y sustituye las tres FKs de lote por FKs compuestas restrictivas de esos tres campos. El contrato HTTP expone el tipo revisado como dato aditivo. `Down` retira primero las FKs y la clave alternativa, elimina columnas e índices nuevos y reconstruye las tres FKs anteriores de dos campos.

`Chess.LocalMigrator` pasó de 83 conocidas, una pendiente y cero diferencias de modelo a 83 conocidas, cero pendientes y cero diferencias, exclusivamente en `chess_local`. `LegacyXmlInspectionTests` pasó 17/17; los contratos HTTP de importación País/Academia/Curso pasaron 3/3 al proyectar el tipo; el test de modelo `XmlImportBatches_RequireTheReviewedContractFingerprintAndTableType` y la negativa SQL Server `LegacyImportBatchContractForeignKey_RejectsWrongReviewedTableType` pasaron 1/1 cada uno. La prueba SQL persiste sólo datos locales desechables y demuestra que SQL Server rechaza un lote País ligado a una revisión `ACACurso` con la misma huella. Legacy no fue conectado, leído, ejecutado ni escrito.

## Decimocuarto corte — conciliación durable de conteos de lote

La auditoría del modelo EF y de los contratos XML confirmó que `Complete` valida en dominio que las filas importadas, omitidas y en cuarentena sumen el total. Sin embargo, esos campos aún no tenían una restricción equivalente en SQL Server: una escritura local ajena al servicio podía dejar un lote terminado con conteos imposibles o sin marca de finalización. La brecha está limitada a la trazabilidad local; no interpreta ni ejecuta XML legacy.

La migración EF reversible `20261105181237_AddLegacyImportBatchReconciliationConstraints` agrega un `CHECK` a cada lote País, Academia y Curso. Exige total de 1 a 10.000, conteos no negativos, suma exacta y `CompletedAtUtc` no nulo. `Down` elimina exclusivamente esos tres `CHECK`; no cambia los DTOs ni las rutas porque el contrato observable ya proyectaba los conteos y la fecha.

`Chess.LocalMigrator` aplicó el corte exclusivamente a `chess_local`: 84 migraciones conocidas, 0 pendientes y 0 diferencias de modelo. `XmlImportBatches_RequireDurableReconciledCounts` pasó 1/1 contra el modelo de diseño, `LegacyImportBatchReconciliationConstraint_RejectsAnIncompleteCountryBatch` pasó 1/1 contra SQL Server y confirmó que no puede persistirse un lote País sin conciliación/finalización. La guardia Fase 04 y el build Release de integración pasaron. La prueba SQL creó y limpió únicamente datos desechables de `chess_local`; legacy no fue conectado, leído, ejecutado ni escrito.

## Decimoquinto corte — coherencia durable del ciclo de vida de lote

La auditoría posterior comprobó que los tres lotes ya guardan estado `Active`/`Reverted`, actores y fechas de reversa/restauración, pero SQL Server sólo imponía sus FKs individuales. Una escritura local ajena al dominio podía declarar `Reverted` sin actor/fecha, conservar una restauración parcial o registrar una restauración anterior a la reversa. La brecha es de evidencia local: no lee, interpreta ni ejecuta XML/workflows legacy.

La migración reversible `20261105183256_AddLegacyImportBatchLifecycleAuditConstraints` agrega `CK_Legacy*ImportBatches_LifecycleAudit` a País, Academia y Curso. Cada restricción sólo acepta: estado inicial `Active` sin hitos; estado `Reverted` con actor y fecha de reversa, sin restauración; o estado `Active` restaurado con los cuatro hitos y `RestoredAtUtc >= RevertedAtUtc`. `Down` retira únicamente esos tres `CHECK`; no cambia contratos ni endpoints porque el ciclo ya era observable.

`Chess.LocalMigrator` aplicó el corte sólo a `chess_local`: 85 migraciones conocidas, 0 pendientes y 0 diferencias de modelo. `XmlImportBatches_RequireCoherentLifecycleAuditTransitions` pasó 1/1 contra el modelo de diseño y `LegacyImportBatchLifecycleAuditConstraint_RejectsARevertedStateWithoutRollbackEvidence` pasó 1/1 contra SQL Server al intentar cambiar directamente el estado de un lote completo a `Reverted` sin evidencia de reversa. La guardia Fase 04, build Release de integración y los scripts EF forward/rollback inspeccionados pasaron. La prueba creó y limpió datos desechables locales; legacy no fue conectado, leído, ejecutado ni escrito.

## Fronteras del modelo auditado

| Área | Modelo nuevo observable | Estado del corte | Límite de evidencia |
| --- | --- | --- | --- |
| Academia | Academia → Curso → Oferta → Matrícula → Sesión/Aula, tareas y asistencia | Relaciones EF ya modeladas | No demuestra reglas ni datos legacy. |
| Pagos | Pagos de matrícula y suscripciones | Entidades y migraciones separadas | Sandbox, firma y conciliación siguen pendientes. |
| Ajedrez/competición | Juego, retos, rating, torneo/rondas/participantes | Modelo EF existente | No prueba pairing, reloj o reglas legacy. |
| Entrenamiento/estudios | Puzzles, intentos, Rush/Battle, estudios/variaciones | Modelo EF existente | No prueba corpus PGN/SAN ni motor externo. |
| XML Table | Staging, contrato, revisión de mapeo y lotes reversibles de País/Academia/Curso | Sin cambio funcional en este corte | Oferta, matrícula y cobranza no se importan automáticamente. |
| XML Workflow | Contrato estático y disposición persistida | Nuevo registro de revisión | Nunca interpreta SQL, scripts, expresiones o parámetros de valor. |

## Contrato XML de workflow

El parser devuelve sólo metadatos permitidos: id/nombre, invocadores, actividades, tipo/modo, nombre declarado de procedimiento, nombres de entrada/salida y señal de reemplazo manual. El contenido peligroso permanece fuera del contrato: no se devuelve ni ejecuta SQL, JavaScript, expresiones SXP ni valores de parámetros.

`POST /api/v1/admin/migration/xml/staging/{stagingId}/workflow-contract/reviews` exige la política administrativa de migración y registra una **sugerencia**, nunca una aprobación. Las sugerencias actuales son `PendingDecision`, `ReplaceWithTypedUseCase`, `Retire` o `Defer`; el último valor persiste en la consulta de contrato para revisión humana.

| Workflow estático conocido | Destino moderno sugerido | Estado técnico | Decisión que sigue pendiente |
| --- | --- | --- | --- |
| `CrearDesafio` | `POST /api/v1/game-challenges` | Caso tipado implementado | Producto y QA validan equivalencia. |
| Flujos de matrícula | Caso de uso de inscripción/baja | Reemplazo manual requerido | Producto, DBA y QA validan reglas/datos. |
| Cobranza/pagos | Flujo de pago tipado | Diferido | Finanzas, Seguridad y proveedor aprueban sandbox/webhook. |

No se declaró equivalencia, retiro ni aprobación de ninguno de estos flujos. `CON-006`, `CON-011` y `CON-022` continúan abiertos: requieren evidencia autorizada, precedente de copias cuando aplique y decisión formal.

## Diseño para migraciones reproducibles

`ChessDbContextDesignTimeFactory` crea el contexto EF de diseño sin iniciar el host HTTP, hubs ni workers. Lee configuración local/secretos de usuario o variables de entorno; no persiste, imprime ni incorpora secretos al código o a las migraciones. Esto permite generar y verificar migraciones aun cuando el API local de Debug esté en ejecución.

Antes de aplicar, `Chess.LocalMigrator` exige explícitamente una conexión cuyo catálogo sea `chess_local`, compara el último modelo de migración con el modelo EF actual y rechaza cualquier diferencia. La secuencia verificable es:

```powershell
dotnet build server/Chess.Api/Chess.Api.csproj -c Release --no-restore
dotnet tool run dotnet-ef migrations has-pending-model-changes --project server/Chess.Infrastructure --startup-project server/Chess.Api --context ChessDbContext -c Release --no-build
pwsh ./scripts/Test-Phase4DataWorkflow.ps1
```

La aplicación local se hace sólo con `Chess.LocalMigrator` y una conexión suministrada por secreto de usuario; no se documenta una cadena de conexión en este repositorio.

## Verificación del corte

- Dominio XML: 13 pruebas correctas.
- API: 2 pruebas de workflow (administrador y acceso anónimo) correctas, incluida persistencia y recarga del último registro.
- React: 6 pruebas de Migración XML correctas, incluido el mensaje explícito de que registrar no aprueba ni ejecuta.
- Producción React: `tsc -b` y Vite correctos.
- EF en `chess_local`: migración aplicada, 0 pendientes, 0 diferencias de modelo.
- Dominio XML tras el segundo corte: 14 pruebas correctas.
- API workflow tras el segundo corte: 3 pruebas correctas, incluidas denegación anónima y recarga de revisión por actividad.
- React de Migración XML tras el segundo corte: 7 pruebas correctas y compilación `tsc -b`/Vite correcta.
- Tercer corte: las 3 integraciones de workflow incluyen el modelo EF que exige la secuencia SQL para ambas revisiones; dominio XML 14/14, React Migración XML 7/7 y el build Release API pasaron.
- Cuarto corte: dominio XML 14/14, API Fase 04 4/4, React Migración XML 8/8, build Release API, Vite y la prueba SQL Server de timestamp igual pasaron.
- Quinto corte: dominio XML 14/14, API Fase 04 centrada en XML, React Migración XML 8/8, build Release API, Vite y la prueba SQL Server de lotes con timestamp igual pasaron.
- Sexto corte: dominio XML 14/14, 3 integraciones Fase 04 (modelo/configuración, orden del staging y workflow), React Migración XML 8/8 y build Release API pasaron. El migrador aplicó la migración sólo a `chess_local` y terminó sin pendientes ni diferencias.
- Séptimo corte: dominio XML 14/14, integración HTTP de proyección de filas 1/1, integración SQL Server de orden generado por base 1/1, React Migración XML 8/8, build Release API y Vite pasaron. El migrador aplicó `20261105143439_AddDeterministicLegacyImportRowOrdering` sólo a `chess_local`: 77 conocidas, cero pendientes y cero diferencias.
- Octavo corte: dominio XML 14/14, integración de modelo EF 2/2, integración SQL Server de FKs restrictivas 1/1, build Release API y `Test-Phase4DataWorkflow.ps1` pasaron. El migrador aplicó `20261105152211_AddLegacyXmlAuditActorIntegrity` sólo a `chess_local`: 78 conocidas, cero pendientes y cero diferencias.
- Noveno corte: dominio XML 15/15, modelo/API 2/2, React Migración XML 9/9 y `Test-Phase4DataWorkflow.ps1` pasaron. El migrador aplicó `20261105155238_AddLegacyImportRestoreAuditActors` sólo a `chess_local`: 79 conocidas, cero pendientes y cero diferencias.
- Décimo corte: dominio XML 16/16, modelo/API focalizado 4/4, React Migración XML 9/9, build Release API/Vite y `Test-Phase4DataWorkflow.ps1` pasaron. El migrador aplicó `20261105161306_AddLegacyImportBatchLifecycleState` sólo a `chess_local`: 80 conocidas, cero pendientes y cero diferencias.
- Undécimo corte: dominio XML 16/16, API XML focalizada 7/7, React Migración XML 9/9, modelo EF 1/1 y SQL Server 1/1 pasaron; build Release API y de integración correctos. El script EF de reversa se generó sin aplicarse y contiene la restauración de las tres FKs simples y la eliminación de la clave alternativa. El migrador aplicó `20261105163552_AddLegacyXmlReviewFingerprintIntegrity` sólo a `chess_local`: 81 conocidas, cero pendientes y cero diferencias.
- Duodécimo corte: dominio XML 16/16, guardia `Test-Phase4DataWorkflow.ps1`, build Release API/integración y la negativa SQL Server de lote→contrato revisado 1/1 pasaron. Tras la recuperación local de la migración de huella, `20261105170043_AddLegacyXmlReviewFingerprintIntegrity` y `20261105170409_AddLegacyImportBatchReviewFingerprintForeignKeys` quedaron aplicadas sólo a `chess_local`: 82 conocidas, cero pendientes y cero diferencias.
- Decimotercer corte: dominio XML 17/17, contratos HTTP de importación 3/3, modelo EF 1/1, negativa SQL Server lote→tipo Table 1/1, build Release API/integración y guardia Fase 04 pasaron. `20261105173147_AddLegacyImportBatchContractTypeIntegrity` quedó aplicada sólo a `chess_local`: 83 conocidas, cero pendientes y cero diferencias.
- Decimocuarto corte: modelo EF de conciliación 1/1, negativa SQL Server contra lote País incompleto 1/1, build Release de integración y guardia Fase 04 pasaron. `20261105181237_AddLegacyImportBatchReconciliationConstraints` quedó aplicada sólo a `chess_local`: 84 conocidas, cero pendientes y cero diferencias.
- Decimoquinto corte: modelo EF del ciclo de vida 1/1, negativa SQL Server contra estado `Reverted` sin actor/fecha 1/1, build Release de integración, scripts EF forward/rollback inspeccionados y guardia Fase 04 pasaron. `20261105183256_AddLegacyImportBatchLifecycleAuditConstraints` quedó aplicada sólo a `chess_local`: 85 conocidas, cero pendientes y cero diferencias.
- Decimosexto corte: modelo EF/contrato 3/3, dominio XML 18/18, negativa SQL Server contra reversa anterior a conciliación 1/1, build Release, scripts EF forward/rollback inspeccionados y guardia Fase 04 pasaron. `20261105192525_AddLegacyImportBatchChronologyConstraints` quedó aplicada sólo a `chess_local`: 86 conocidas, cero pendientes y cero diferencias.
- `Test-Phase4DataWorkflow.ps1` comprueba las catorce migraciones, sus reversiones, la integridad de actores/huella, la conciliación durable y que staging/revisión/lotes/filas conservan orden y estado durable.

## Pendientes que este corte no oculta

- Fixture/extracto legacy anonimizado y aprobado para importación real y conciliación por agregado.
- Decisión formal por cada workflow/copia divergente, y caso de uso tipado antes de cualquier sustitución.
- Importadores reversibles y conciliables de oferta, matrícula y cobranza.
- Política de retención/propiedad de evidencia y autorización granular del backoffice.
- Sandbox de pagos, proveedores, webhook firmado/idempotente y aprobación de Finanzas/Seguridad.
