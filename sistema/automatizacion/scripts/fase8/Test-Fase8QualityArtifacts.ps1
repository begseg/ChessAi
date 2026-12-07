[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$required = @(
    'docs/quality/FASE_08_MATRIZ_CALIDAD.md',
    'docs/quality/FASE_08_E2E_Y_FIXTURES.md',
    'docs/quality/FASE_08_SEGURIDAD_Y_RECUPERACION.md',
    'docs/quality/FASE_08_AUTOMATIZACION_NEGATIVA.md',
    'docs/quality/FASE_08_REUSO_CORPUS_FASE_01.md',
    'docs/quality/FASE_08_RUNBOOKS_OPERATIVOS.md',
    'docs/quality/FASE_08_GUIA_HABILITACION_EJECUCION.md',
    'evidence/fase8/README.md',
    'evidence/fase8/MANIFIESTO_EJECUCION_CASOS_20261105.json',
    'evidence/fase8/MATRIZ_GATES_CIERRE_20261105.json',
    'evidence/fase8/RESULTADOS_E2E_TEMPLATE.json',
    'evidence/fase8/BRECHAS_Y_DEPENDENCIAS_20261105.json',
    'evidence/fase8/AUDITORIA_CIERRE_PREPARACION_20261105.md',
    'evidence/fase8/DBA_RESTORE_EVIDENCE_TEMPLATE.json',
    'evidence/fase8/fixtures/SINTETICOS_E2E_Y_SEGURIDAD.json',
    'scripts/fase8/Invoke-Fase8AnonymousAuthorizationProbe.ps1',
    'scripts/fase8/Invoke-Fase8PublicHeaderProbe.ps1',
    'scripts/fase8/Invoke-Fase8PublicErrorProbe.ps1',
    'scripts/fase8/Invoke-Fase8PublicRuntimeObservation.ps1',
    'scripts/fase8/Test-Fase8NegativeCoverage.ps1',
    'scripts/fase8/Test-Fase8ExecutionManifest.ps1',
    'scripts/fase8/Test-Fase8ExecutionEnablementGuide.ps1',
    'scripts/fase8/Test-Fase8LoadAndRecoveryReadiness.ps1',
    'scripts/fase8/Test-Fase8EvidenceLedger.ps1',
    'scripts/fase8/Test-Fase8OperationalRunbooks.ps1',
    'scripts/fase8/Test-Fase8ClosureGateMatrix.ps1',
    'scripts/fase8/Test-Fase8ClosureAudit.ps1',
    'scripts/fase8/Invoke-Fase8RecoveryPreflight.ps1',
    'scripts/fase8/Invoke-Fase8PublicE2E.ps1',
    'scripts/fase8/playwright.config.ts',
    'scripts/fase8/e2e/public-safety.spec.ts',
    'scripts/fase8/e2e/public-accessibility.spec.ts',
    'scripts/fase8/e2e/public-runtime.spec.ts',
    'scripts/fase8/diagnose-responsive-overflow.mjs',
    'scripts/fase8/diagnose-public-runtime.mjs',
    'scripts/fase8/Invoke-Fase8ResponsiveDiagnostics.ps1',
    'scripts/fase8/Invoke-Fase8ReadinessProbe.ps1'
    ,'scripts/fase8/Invoke-Fase8SafePreflight.ps1'
)

foreach ($relativePath in $required) {
    if (-not (Test-Path (Join-Path $root $relativePath))) { throw "Missing Fase 08 artifact: $relativePath" }
}

$matrix = Get-Content -Raw (Join-Path $root 'docs/quality/FASE_08_MATRIZ_CALIDAD.md')
foreach ($domain in @('Identidad', 'Juego', 'Torneos', 'Academia', 'Aula', 'Pagos', 'Entrenamiento', 'Social', 'Medios', 'Backoffice', 'Realtime')) {
    if ($matrix -notmatch [regex]::Escape($domain)) { throw "The quality matrix does not cover: $domain" }
}
if ($matrix -notmatch 'P0' -or $matrix -notmatch 'P1' -or $matrix -notmatch 'legacy') { throw 'The matrix must declare P0/P1 scope and legacy limitation.' }

$phaseOneReuse = Get-Content -Raw (Join-Path $root 'docs/quality/FASE_08_REUSO_CORPUS_FASE_01.md')
if ($phaseOneReuse -notmatch 'MATRIZ_PARIDAD_LEGACY_NUEVO_20261104.md' -or $phaseOneReuse -notmatch 'no como evidencia de equivalencia') { throw 'Fase 08 must reuse the Phase 01 corpus without claiming legacy parity.' }

$security = Get-Content -Raw (Join-Path $root 'docs/quality/FASE_08_SEGURIDAD_Y_RECUPERACION.md')
foreach ($topic in @('SignalR', 'backup', 'rollback', 'RPO', 'RTO')) {
    if ($security -notmatch [regex]::Escape($topic)) { throw "The security/recovery plan does not cover: $topic" }
}

$fixtures = Get-Content -Raw (Join-Path $root 'evidence/fase8/fixtures/SINTETICOS_E2E_Y_SEGURIDAD.json') | ConvertFrom-Json
if ($fixtures.identities.Count -lt 6 -or $fixtures.negativeVectors.Count -lt 6) { throw 'Fase 08 fixtures must cover isolated roles and all negative-security vectors.' }
if ($fixtures.prohibited -notcontains 'legacy' -or $fixtures.prohibited -notcontains 'payment provider') { throw 'Fase 08 fixtures must explicitly prohibit legacy and external payment access.' }

$dependencies = Get-Content -Raw (Join-Path $root 'evidence/fase8/BRECHAS_Y_DEPENDENCIAS_20261105.json') | ConvertFrom-Json
foreach ($owner in @('QA', 'DBA', 'Seguridad', 'Infraestructura')) {
    if (-not ($dependencies.items | Where-Object { $_.owner -eq $owner })) { throw "The dependency register does not assign an item to: $owner" }
}

$dbaTemplate = Get-Content -Raw (Join-Path $root 'evidence/fase8/DBA_RESTORE_EVIDENCE_TEMPLATE.json') | ConvertFrom-Json
if ($dbaTemplate.status -ne 'PendingApproval' -or $dbaTemplate.backupRestored -or $dbaTemplate.rollbackVerified) { throw 'The Fase 08 DBA template must remain an unapproved, non-executed recovery record.' }

$publicE2E = Get-Content -Raw (Join-Path $root 'scripts/fase8/e2e/public-safety.spec.ts')
if ($publicE2E -notmatch 'Fase 08' -or $publicE2E -notmatch "page.goto\('/admin'" -or $publicE2E -match "fill\(|click\(\).*crear cuenta") { throw 'Fase 08 public E2E must cover anonymous surfaces without account creation.' }

$publicAccessibility = Get-Content -Raw (Join-Path $root 'scripts/fase8/e2e/public-accessibility.spec.ts')
if ($publicAccessibility -notmatch 'Saltar al contenido principal' -or $publicAccessibility -notmatch 'toBeFocused' -or $publicAccessibility -match 'fill\(|check\(|selectOption\(') { throw 'Fase 08 public accessibility E2E must remain navigation-only and verify semantic focus.' }

$publicRuntime = Get-Content -Raw (Join-Path $root 'scripts/fase8/e2e/public-runtime.spec.ts')
if ($publicRuntime -notmatch 'pageerror' -or $publicRuntime -notmatch "message.type\(\) === 'error'" -or $publicRuntime -notmatch 'test\.fixme' -or $publicRuntime -match 'fill\(|check\(|selectOption\(') { throw 'Fase 08 public runtime E2E must observe client errors without form or state actions.' }

$runtimeObservation = Get-Content -Raw (Join-Path $root 'scripts/fase8/diagnose-public-runtime.mjs')
if ($runtimeObservation -notmatch 'loopback HTTP URL' -or $runtimeObservation -notmatch "\['/', '/registro'\]" -or $runtimeObservation -notmatch "message.type\(\) === 'error'" -or $runtimeObservation -match 'fill\(|click\(|check\(|selectOption\(') { throw 'Fase 08 runtime observation must remain anonymous loopback navigation without form or state actions.' }

$publicErrorProbe = Get-Content -Raw (Join-Path $root 'scripts/fase8/Invoke-Fase8PublicErrorProbe.ps1')
if ($publicErrorProbe -notmatch 'fase8-route-does-not-exist' -or $publicErrorProbe -notmatch 'ApiNotFound' -or $publicErrorProbe -notmatch 'SpaFallbackFinding') { throw 'Fase 08 must preserve the non-destructive public error-route diagnostic.' }

$safePreflight = Get-Content -Raw (Join-Path $root 'scripts/fase8/Invoke-Fase8SafePreflight.ps1')
foreach ($commandName in @('Test-Fase8QualityArtifacts', 'Test-Fase8NegativeCoverage', 'Test-Fase8ExecutionManifest', 'Test-Fase8ExecutionEnablementGuide', 'Test-Fase8LoadAndRecoveryReadiness', 'Test-Fase8EvidenceLedger', 'Test-Fase8OperationalRunbooks', 'Test-Fase8ClosureGateMatrix', 'Test-Fase8ClosureAudit', 'Invoke-Fase8ReadinessProbe', 'Invoke-Fase8AnonymousAuthorizationProbe', 'Invoke-Fase8PublicHeaderProbe', 'Invoke-Fase8PublicErrorProbe', 'Invoke-Fase8RecoveryPreflight')) {
    if ($safePreflight -notmatch [regex]::Escape($commandName)) { throw "Fase 08 safe preflight is missing: $commandName" }
}
if ($safePreflight -match 'sqlcmd|Database\.Migrate|(?i:legacy\s*(path|database|write|root))') { throw 'Fase 08 safe preflight must not include database migration or legacy access.' }

$closureAudit = Get-Content -Raw (Join-Path $root 'evidence/fase8/AUDITORIA_CIERRE_PREPARACION_20261105.md')
if ($closureAudit -notmatch 'No verde' -or $closureAudit -notmatch 'No está cerrada') { throw 'Fase 08 closure audit must explicitly preserve unresolved regression and external gates.' }

Write-Output 'Fase 08 quality artifacts are structurally complete. No API, database, provider, or legacy path was accessed.'

