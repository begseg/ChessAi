[CmdletBinding()]
param(
    [string]$ProjectRoot = (Split-Path -Parent $PSScriptRoot),
    [string]$OutputPath
)

$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($OutputPath)) { $OutputPath = Join-Path $ProjectRoot 'evidence\INVENTARIO_WORKFLOWS_LEGACY_FASE_01_20261104.json' }

$resolvedProjectRoot = [System.IO.Path]::GetFullPath($ProjectRoot)
$resolvedOutputPath = [System.IO.Path]::GetFullPath($OutputPath)
$evidenceRoot = [System.IO.Path]::GetFullPath((Join-Path $resolvedProjectRoot 'evidence'))
if (-not $resolvedOutputPath.StartsWith($evidenceRoot + [System.IO.Path]::DirectorySeparatorChar, [System.StringComparison]::OrdinalIgnoreCase)) { throw 'The workflow inventory output must remain under the repository evidence directory.' }

$requirementsPath = Join-Path $resolvedProjectRoot '02_INGENIERIA_INVERSA_Y_MIGRACION_2026-10-31\REQUERIMIENTOS_MIGRACION.json'
if (-not (Test-Path -LiteralPath $requirementsPath -PathType Leaf)) { throw 'Required static workflow source evidence was not found.' }
$requirements = Get-Content -Raw -LiteralPath $requirementsPath | ConvertFrom-Json

function Get-Domains([string]$Text) {
    $value = $Text.ToLowerInvariant(); $domains = [System.Collections.Generic.List[string]]::new()
    if ($value -match 'usu|auth|login|perfil|role') { $domains.Add('identity') }
    if ($value -match 'partida|desafio|chess|fen|pgn|tablero|elo') { $domains.Add('chess') }
    if ($value -match 'torneo|suizo|arena|emparej') { $domains.Add('tournament') }
    if ($value -match 'ejercicio|battle|rush|dificultad') { $domains.Add('training') }
    if ($value -match 'academia|curso|inscri|alumno|oferta') { $domains.Add('academy') }
    if ($value -match 'classroom|lms|sesion|aula|chat') { $domains.Add('classroom') }
    if ($value -match 'pago|cobranza|suscri|mercado') { $domains.Add('payments') }
    if ($value -match 'estudio|capitulo') { $domains.Add('study') }
    if ($value -match 'amigo|mensaje|anuncio|transmi') { $domains.Add('social') }
    if ($value -match 'file|media|upload|video|webm') { $domains.Add('media') }
    if ($domains.Count -eq 0) { $domains.Add('operation') }
    return @($domains | Select-Object -Unique)
}

$replacementActivities = @('StoredProcedure', 'ExecuteJS', 'SXPExecuteSQL')
$records = [System.Collections.Generic.List[object]]::new()
foreach ($workflow in @($requirements.workflows.workflows)) {
    $activities = @($workflow.activity_contracts)
    $activityKinds = @($activities | ForEach-Object { $_.handler_kind } | Where-Object { -not [string]::IsNullOrWhiteSpace($_) } | Select-Object -Unique)
    $procedures = @($workflow.sp_calls | ForEach-Object { $_.name } | Where-Object { -not [string]::IsNullOrWhiteSpace($_) } | Select-Object -Unique)
    $consumers = @($workflow.consumer_evidence | ForEach-Object { $_.path } | Where-Object { -not [string]::IsNullOrWhiteSpace($_) } | Select-Object -Unique)
    $inputNames = @($workflow.inferred_inputs | ForEach-Object { $_.name } | Where-Object { -not [string]::IsNullOrWhiteSpace($_) } | Select-Object -Unique)
    $outputNames = @($workflow.declared_outputs | ForEach-Object { $_.name } | Where-Object { -not [string]::IsNullOrWhiteSpace($_) } | Select-Object -Unique)
    $riskActivityCount = @($activities | Where-Object { $_.handler_kind -in $replacementActivities }).Count
    $domainText = "$($workflow.id) $($workflow.category) $procedures $consumers $activityKinds"
    $dependencies = @($procedures | ForEach-Object { "procedure:$_" }) + @($consumers | ForEach-Object { "consumer:$_" }) + @($activityKinds | ForEach-Object { "activity:$_" })
    if ($dependencies.Count -eq 0) { $dependencies = @('none-observed-in-static-workflow-metadata') }
    $records.Add([pscustomobject]@{
        id = "workflow-contract:$($workflow.path)"
        workflowId = $workflow.id
        category = $workflow.category
        legacySource = [pscustomobject]@{ path = $workflow.path; sha256 = $workflow.sha256; scope = $workflow.scope }
        purpose = "Static workflow contract $($workflow.id); activities and callers are not executed."
        actorsRoles = if ([string]::IsNullOrWhiteSpace($workflow.allowed_invokers)) { 'declared invoker unavailable; runtime authorization not observed' } else { "declaredInvokers=$($workflow.allowed_invokers); runtime authorization not observed" }
        inputsOutputs = [pscustomobject]@{ inferredInputs = $inputNames; declaredOutputs = $outputNames; inputCount = $inputNames.Count; outputCount = $outputNames.Count }
        dependencies = @($dependencies | Select-Object -Unique)
        legacyData = [pscustomobject]@{ activityKinds = $activityKinds; activityCount = $activities.Count; storedProcedureReferences = $procedures; staticConsumerPaths = $consumers; replacementRequiredActivityCount = $riskActivityCount }
        domains = Get-Domains $domainText
        modernState = if ($riskActivityCount -gt 0) { 'typed replacement required; do not execute or port legacy SQL/script activity' } else { 'explicit modern use-case and authorization mapping required' }
        evidence = [pscustomobject]@{ runtimeExecuted = $false; sourceMode = 'static-read-only'; consumerBehaviorExecuted = $false }
        gap = 'Confirm active caller, inputs, outputs, permissions, transaction/idempotency and failure behavior with approved fixture/QA before replacement or retirement.'
        status = 'static-workflow-contract-cataloged-not-parity'
    })
}

if (($records.id | Sort-Object -Unique).Count -ne $records.Count) { throw 'Workflow contract inventory has duplicate workflow paths.' }
$allActivities = @($requirements.workflows.workflows | ForEach-Object { $_.activity_contracts })
$result = [pscustomobject]@{
    schemaVersion = 1; phase = '01'; status = 'static-read-only-workflow-contract-catalog'; legacyAccessMode = 'read-only'
    source = '02_INGENIERIA_INVERSA_Y_MIGRACION_2026-10-31/REQUERIMIENTOS_MIGRACION.json'
    counts = [pscustomobject]@{
        workflows = $records.Count
        inPlace = @($records | Where-Object { $_.category -eq 'InPlace' }).Count
        reusable = @($records | Where-Object { $_.category -eq 'Reusable' }).Count
        withInputs = @($records | Where-Object { $_.inputsOutputs.inputCount -gt 0 }).Count
        withOutputs = @($records | Where-Object { $_.inputsOutputs.outputCount -gt 0 }).Count
        withProcedureReference = @($records | Where-Object { $_.legacyData.storedProcedureReferences.Count -gt 0 }).Count
        withStaticConsumer = @($records | Where-Object { $_.legacyData.staticConsumerPaths.Count -gt 0 }).Count
        activityContracts = $allActivities.Count
        replacementRequiredActivities = @($allActivities | Where-Object { $_.handler_kind -in $replacementActivities }).Count
    }
    records = @($records)
}
$result | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $resolvedOutputPath -Encoding utf8
[pscustomobject]@{ phase = '01'; legacyAccessed = $false; runtimeExecuted = $false; writesPerformed = $true; output = $resolvedOutputPath; counts = $result.counts } | ConvertTo-Json -Depth 4
