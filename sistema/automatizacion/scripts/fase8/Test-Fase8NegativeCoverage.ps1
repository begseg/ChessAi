[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$fixturePath = Join-Path $root 'evidence/fase8/fixtures/SINTETICOS_E2E_Y_SEGURIDAD.json'
$matrixPath = Join-Path $root 'docs/quality/FASE_08_MATRIZ_CALIDAD.md'
$negativePlanPath = Join-Path $root 'docs/quality/FASE_08_AUTOMATIZACION_NEGATIVA.md'
$securityPath = Join-Path $root 'docs/quality/FASE_08_SEGURIDAD_Y_RECUPERACION.md'
$dependenciesPath = Join-Path $root 'evidence/fase8/BRECHAS_Y_DEPENDENCIAS_20261105.json'

$fixtures = Get-Content -LiteralPath $fixturePath -Raw | ConvertFrom-Json
$matrix = Get-Content -LiteralPath $matrixPath -Raw
$negativePlan = Get-Content -LiteralPath $negativePlanPath -Raw
$security = Get-Content -LiteralPath $securityPath -Raw
$dependencies = Get-Content -LiteralPath $dependenciesPath -Raw | ConvertFrom-Json

$expectedVectors = @{
    'NEG-AUTH-401' = @{ matrix = 'IDN-01'; security = 'sesión'; requirement = 'local host only' }
    'NEG-ROLE-403' = @{ matrix = 'ADM-02'; security = 'rol'; requirement = 'approved disposable account' }
    'NEG-OWNERSHIP' = @{ matrix = 'ACA-01'; security = 'ownership'; requirement = 'two isolated academies' }
    'NEG-MEDIA-URL' = @{ matrix = 'MED-01'; security = 'URL'; requirement = 'synthetic URL only' }
    'NEG-SESSION-REVOKED' = @{ matrix = 'RT-02'; security = 'JWT'; requirement = 'approved revocation fixture' }
    'NEG-SIGNALR-THIRD-PARTY' = @{ matrix = 'RT-01'; security = 'SignalR'; requirement = 'active synthetic resource' }
}

$vectors = @($fixtures.negativeVectors)
if ($vectors.Count -ne $expectedVectors.Count) { throw 'The Fase 08 negative fixture set must contain exactly the approved security vectors.' }
if (($vectors.id | Sort-Object -Unique).Count -ne $vectors.Count) { throw 'Fase 08 negative vector identifiers must be unique.' }

foreach ($id in $expectedVectors.Keys) {
    $vector = @($vectors | Where-Object { $_.id -eq $id })
    if ($vector.Count -ne 1) { throw "Missing negative vector: $id" }
    if ([string]::IsNullOrWhiteSpace($vector[0].actor) -or [string]::IsNullOrWhiteSpace($vector[0].action) -or [string]::IsNullOrWhiteSpace($vector[0].expected)) {
        throw "Negative vector $id must declare actor, action and expected result."
    }
    if ($vector[0].requires -ne $expectedVectors[$id].requirement) { throw "Negative vector $id has an unsafe or incomplete fixture requirement." }
    if ($matrix -notmatch [regex]::Escape($expectedVectors[$id].matrix)) { throw "Negative vector $id is not linked to its matrix case." }
    if ($security -notmatch [regex]::Escape($expectedVectors[$id].security)) { throw "Negative vector $id is not represented in the security plan." }
}

if ($fixtures.prohibited -notcontains 'legacy' -or $fixtures.prohibited -notcontains 'payment provider' -or $fixtures.prohibited -notcontains 'Jitsi provider') {
    throw 'Negative fixtures must prohibit legacy and external providers.'
}

foreach ($term in @('rol, ownership, URL/media, sesión revocada y SignalR', 'No registra usuarios', 'GET')) {
    if ($negativePlan -notmatch [regex]::Escape($term)) { throw "The negative-automation plan is missing required safe-execution limit: $term" }
}

foreach ($dependencyId in @('F8-QA-001', 'F8-SEC-001', 'F8-INF-001')) {
    if (-not ($dependencies.items | Where-Object { $_.id -eq $dependencyId })) { throw "Missing dependency gate for authenticated negative coverage: $dependencyId" }
}

Write-Output 'Fase 08 negative-security coverage is complete as a non-executing fixture plan. No API, database, provider, or legacy path was accessed.'
