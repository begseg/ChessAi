[CmdletBinding()]
param(
    [string]$ProjectRoot = (Split-Path -Parent $PSScriptRoot),
    [string]$OutputPath
)

$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($OutputPath)) {
    $OutputPath = Join-Path $ProjectRoot 'evidence\INVENTARIO_ELEMENTOS_LEGACY_FASE_01_20261104.json'
}

$resolvedProjectRoot = [System.IO.Path]::GetFullPath($ProjectRoot)
$resolvedOutputPath = [System.IO.Path]::GetFullPath($OutputPath)
$evidenceRoot = [System.IO.Path]::GetFullPath((Join-Path $resolvedProjectRoot 'evidence'))
if (-not $resolvedOutputPath.StartsWith($evidenceRoot + [System.IO.Path]::DirectorySeparatorChar, [System.StringComparison]::OrdinalIgnoreCase)) {
    throw 'The legacy element inventory output must remain under the repository evidence directory.'
}

$requirementsPath = Join-Path $resolvedProjectRoot '02_INGENIERIA_INVERSA_Y_MIGRACION_2026-10-31\REQUERIMIENTOS_MIGRACION.json'
$schemaPath = Join-Path $resolvedProjectRoot 'evidence\legacy-db-schema-20261104.json'
@($requirementsPath, $schemaPath) | ForEach-Object {
    if (-not (Test-Path -LiteralPath $_ -PathType Leaf)) { throw "Required read-only source evidence was not found: $_" }
}

$requirements = Get-Content -Raw -LiteralPath $requirementsPath | ConvertFrom-Json
$schema = Get-Content -Raw -LiteralPath $schemaPath | ConvertFrom-Json
if ($schema.accessMode -ne 'read-only') { throw 'Schema evidence must be read-only.' }

$common = @{
    actorsRoles = 'not-observed-at-element-level; resolve only through an approved fixture or static consumer evidence'
    modernState = 'unclassified-for-modern-equivalence'
    evidence = [pscustomobject]@{ runtimeExecuted = $false; sourceMode = 'static-read-only' }
    gap = 'Requires authorized characterization, explicit modern disposition and QA comparison or approved retirement.'
    status = 'static-cataloged-not-parity'
}

function Get-Domains([string]$SourceText) {
    $text = $SourceText.ToLowerInvariant()
    $domains = [System.Collections.Generic.List[string]]::new()
    if ($text -match 'usu|auth|login|role|xtrol|session') { $domains.Add('identity') }
    if ($text -match 'fen|pgn|chess|partida|parjug|desafio|tablero|pieza|game') { $domains.Add('chess') }
    if ($text -match 'torneo|\btor|arena|suizo') { $domains.Add('tournament') }
    if ($text -match 'ejercicio|puzzle|rush|battle|btl') { $domains.Add('training') }
    if ($text -match 'academia|acaa|acacurso|inscripcion|alumno') { $domains.Add('academy') }
    if ($text -match 'classroom|lms|sesion|cursesion|aula|chat') { $domains.Add('classroom') }
    if ($text -match 'cobranza|pago|mercadopago|suscri|cta') { $domains.Add('payments') }
    if ($text -match 'estudio|estcapitulo|study|pgn') { $domains.Add('study') }
    if ($text -match 'amigo|social|friend') { $domains.Add('social') }
    if ($text -match 'media|file|upload|webm|video|grabacion|imagen') { $domains.Add('media') }
    if ($text -match 'menu|admin|evo|config|form|catalog') { $domains.Add('administration') }
    if ($text -match 'api|controller|asmx|soap|svc') { $domains.Add('api') }
    if ($text -match 'pagetemplates|templex|\.js$|\.aspx') { $domains.Add('frontend') }
    if ($text -match 'signalr|owin|task|sync|environment|environment') { $domains.Add('operation') }
    if ($domains.Count -eq 0) { $domains.Add('operation') }
    return @($domains | Select-Object -Unique)
}

$elements = [System.Collections.Generic.List[object]]::new()

foreach ($model in $requirements.data_models.models) {
    $elements.Add([pscustomobject]@{
        id = "xml-model:$($model.path)"
        type = 'xml-model'
        domains = Get-Domains "$($model.id) $($model.module) $($model.description)"
        legacySource = [pscustomobject]@{ path = $model.path; sha256 = $model.sha256; scope = $model.scope }
        purpose = if ([string]::IsNullOrWhiteSpace($model.description)) { "Legacy XML model $($model.id)" } else { $model.description }
        actorsRoles = $common.actorsRoles
        inputsOutputs = "fields=$($model.fields.Count); constraints=$($model.constraints.Count); filters=$($model.filters.Count); formRules=$($model.form_rules.Count)"
        dependencies = @($model.relations | ForEach-Object { "relation:$($_.target)" }) + @($model.related_workflows | ForEach-Object { "workflow:$($_.id)" }) | Select-Object -Unique
        legacyData = "modelId=$($model.id); module=$($model.module); implementation=$($model.implementation); fields=$($model.fields.Count)"
        modernState = $common.modernState
        evidence = $common.evidence
        gap = $common.gap
        status = $common.status
    })
}

foreach ($template in $requirements.data_models.page_templates) {
    $templateName = [System.IO.Path]::GetFileNameWithoutExtension($template.path)
    $elements.Add([pscustomobject]@{
        id = "page-template:$($template.path)"
        type = 'page-template'
        domains = @('frontend') + @(Get-Domains "$templateName") | Select-Object -Unique
        legacySource = [pscustomobject]@{ path = $template.path; sha256 = $template.sha256; scope = $template.scope }
        purpose = "Legacy page template $templateName"
        actorsRoles = 'not-observed-at-template-level; authentication declaration and runtime role checks require approved capture'
        inputsOutputs = "widgets=$($template.widgets.Count); libraries=$($template.libraries.Count); properties=$($template.properties.Count); literalContracts=$($template.literal_contracts.Count)"
        dependencies = @($template.libraries | ForEach-Object { "library:$($_.attributes.Url)" } | Where-Object { $_ -ne 'library:' }) + @($template.properties | ForEach-Object { "property:$($_.attributes.Name)" }) | Select-Object -Unique
        legacyData = "template=$templateName; literalContracts=$($template.literal_contracts.Count); no literal body or personal data is cataloged"
        modernState = 'visual-parity-and-route-mapping-required'
        evidence = $common.evidence
        gap = 'Map visual route, role visibility, loading/error behavior and API/workflow contracts through approved parity fixtures; do not recreate dynamic template execution.'
        status = $common.status
    })
}

foreach ($workflow in $requirements.workflows.workflows) {
    $elements.Add([pscustomobject]@{
        id = "workflow:$($workflow.path)"
        type = 'workflow'
        domains = Get-Domains "$($workflow.id) $($workflow.category)"
        legacySource = [pscustomobject]@{ path = $workflow.path; sha256 = $workflow.sha256; scope = $workflow.scope }
        purpose = if ([string]::IsNullOrWhiteSpace($workflow.id)) { 'Legacy workflow document' } else { "Legacy workflow $($workflow.id)" }
        actorsRoles = if ([string]::IsNullOrWhiteSpace($workflow.allowed_invokers)) { $common.actorsRoles } else { "declaredInvokers=$($workflow.allowed_invokers); runtime authorization not executed" }
        inputsOutputs = "declaredInputs=$($workflow.inferred_inputs.Count); declaredOutputs=$($workflow.declared_outputs.Count); activities=$($workflow.activity_contracts.Count)"
        dependencies = @($workflow.consumer_evidence | ForEach-Object { "consumer:$($_.path)" }) + @($workflow.sp_calls | ForEach-Object { "procedure:$($_.name)" }) | Select-Object -Unique
        legacyData = "workflowId=$($workflow.id); category=$($workflow.category); parameters=$($workflow.parameters.Count)"
        modernState = 'manual-typed-replacement-required'
        evidence = $common.evidence
        gap = 'Do not execute script, SXP or stored procedure. Define explicit authorization, effects, idempotency and QA case before replacement.'
        status = $common.status
    })
}

foreach ($declaration in $requirements.workflows.sql_declarations) {
    $elements.Add([pscustomobject]@{
        id = "sql-declaration:$($declaration.path)"
        type = 'sql-declaration'
        domains = Get-Domains "$($declaration.name) $($declaration.short)"
        legacySource = [pscustomobject]@{ path = $declaration.path; line = $declaration.line; name = $declaration.name; kind = $declaration.kind }
        purpose = "Declared legacy $($declaration.kind): $($declaration.short)"
        actorsRoles = $common.actorsRoles
        inputsOutputs = "declaredParameters=$($declaration.parameters.Count); body not executed or reproduced"
        dependencies = @("declaredName:$($declaration.name)")
        legacyData = 'No procedure body, credential or runtime result is carried into this catalog.'
        modernState = 'manual-typed-replacement-required'
        evidence = $common.evidence
        gap = 'Confirm deployed procedure, callers, effects and transaction semantics with DBA before any replacement.'
        status = $common.status
    })
}

foreach ($table in $schema.tables) {
    $qualifiedName = "$($table.schemaName).$($table.tableName)"
    $columnCount = @($schema.columns | Where-Object { $_.schemaName -eq $table.schemaName -and $_.tableName -eq $table.tableName }).Count
    $foreignKeyCount = @($schema.foreignKeys | Where-Object { $_.schemaName -eq $table.schemaName -and $_.tableName -eq $table.tableName }).Count
    $elements.Add([pscustomobject]@{
        id = "physical-table:$qualifiedName"
        type = 'physical-table'
        domains = Get-Domains "$qualifiedName"
        legacySource = [pscustomobject]@{ schema = $table.schemaName; table = $table.tableName; objectId = $table.objectId; schemaEvidence = 'evidence/legacy-db-schema-20261104.json' }
        purpose = "Physical SQL table observed in read-only metadata: $qualifiedName"
        actorsRoles = $common.actorsRoles
        inputsOutputs = "columns=$columnCount; outboundForeignKeys=$foreignKeyCount; runtime operations not executed"
        dependencies = @($schema.foreignKeys | Where-Object { $_.schemaName -eq $table.schemaName -and $_.tableName -eq $table.tableName } | ForEach-Object { "foreignKey:$($_.referencedSchemaName).$($_.referencedTableName)" })
        legacyData = "objectId=$($table.objectId); columnCount=$columnCount"
        modernState = $common.modernState
        evidence = $common.evidence
        gap = 'Map only through an approved aggregate and data migration plan; physical metadata does not prove business behavior.'
        status = $common.status
    })
}

foreach ($procedure in $schema.storedProcedures) {
    $qualifiedName = "$($procedure.schemaName).$($procedure.procedureName)"
    $elements.Add([pscustomobject]@{
        id = "physical-procedure:$qualifiedName"
        type = 'physical-procedure'
        domains = Get-Domains "$qualifiedName"
        legacySource = [pscustomobject]@{ schema = $procedure.schemaName; procedure = $procedure.procedureName; autoExecuted = $procedure.isAutoExecuted; schemaEvidence = 'evidence/legacy-db-schema-20261104.json' }
        purpose = "Physical SQL procedure observed in read-only metadata: $qualifiedName"
        actorsRoles = $common.actorsRoles
        inputsOutputs = 'Metadata-only observation; body, parameters and runtime effects are not executed by this catalog.'
        dependencies = @($schema.procedureDependencies | Where-Object { $_.schemaName -eq $procedure.schemaName -and $_.procedureName -eq $procedure.procedureName } | ForEach-Object { "dependency:$($_.referencedSchemaName).$($_.referencedEntityName)" })
        legacyData = "autoExecuted=$($procedure.isAutoExecuted)"
        modernState = 'manual-typed-replacement-required'
        evidence = $common.evidence
        gap = 'DBA and Product must confirm active caller, effect and transaction contract; never expose generic procedure execution.'
        status = $common.status
    })
}

foreach ($element in $elements) {
    if (@($element.dependencies).Count -eq 0) {
        $element.dependencies = @('none-observed-in-static-source')
    }
}

$result = [pscustomobject]@{
    schemaVersion = 1
    phase = '01'
    status = 'static-read-only-element-catalog'
    legacyAccessMode = 'read-only'
    source = @('02_INGENIERIA_INVERSA_Y_MIGRACION_2026-10-31/REQUERIMIENTOS_MIGRACION.json', 'evidence/legacy-db-schema-20261104.json')
    counts = [pscustomobject]@{
        xmlModels = $requirements.data_models.models.Count
        pageTemplates = $requirements.data_models.page_templates.Count
        workflows = $requirements.workflows.workflows.Count
        sqlDeclarations = $requirements.workflows.sql_declarations.Count
        physicalTables = $schema.tables.Count
        physicalProcedures = $schema.storedProcedures.Count
        totalElements = $elements.Count
    }
    domainCounts = [ordered]@{
        identity = @($elements | Where-Object { $_.domains -contains 'identity' }).Count
        chess = @($elements | Where-Object { $_.domains -contains 'chess' }).Count
        tournament = @($elements | Where-Object { $_.domains -contains 'tournament' }).Count
        training = @($elements | Where-Object { $_.domains -contains 'training' }).Count
        academy = @($elements | Where-Object { $_.domains -contains 'academy' }).Count
        classroom = @($elements | Where-Object { $_.domains -contains 'classroom' }).Count
        payments = @($elements | Where-Object { $_.domains -contains 'payments' }).Count
        study = @($elements | Where-Object { $_.domains -contains 'study' }).Count
        social = @($elements | Where-Object { $_.domains -contains 'social' }).Count
        media = @($elements | Where-Object { $_.domains -contains 'media' }).Count
        administration = @($elements | Where-Object { $_.domains -contains 'administration' }).Count
        api = @($elements | Where-Object { $_.domains -contains 'api' }).Count
        frontend = @($elements | Where-Object { $_.domains -contains 'frontend' }).Count
        operation = @($elements | Where-Object { $_.domains -contains 'operation' }).Count
    }
    requiredFields = @('legacySource', 'purpose', 'actorsRoles', 'inputsOutputs', 'dependencies', 'legacyData', 'modernState', 'evidence', 'gap', 'status')
    elements = @($elements)
}

$result | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $resolvedOutputPath -Encoding utf8

[pscustomobject]@{
    phase = '01'
    legacyAccessed = $false
    writesPerformed = $true
    output = $resolvedOutputPath
    counts = $result.counts
} | ConvertTo-Json -Depth 4
