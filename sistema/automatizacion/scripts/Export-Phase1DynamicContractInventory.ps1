[CmdletBinding()]
param(
    [string]$ProjectRoot = (Split-Path -Parent $PSScriptRoot),
    [string]$OutputPath
)

$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($OutputPath)) {
    $OutputPath = Join-Path $ProjectRoot 'evidence\INVENTARIO_CONTRATOS_DINAMICOS_FASE_01_20261104.json'
}

$resolvedProjectRoot = [System.IO.Path]::GetFullPath($ProjectRoot)
$resolvedOutputPath = [System.IO.Path]::GetFullPath($OutputPath)
$evidenceRoot = [System.IO.Path]::GetFullPath((Join-Path $resolvedProjectRoot 'evidence'))
if (-not $resolvedOutputPath.StartsWith($evidenceRoot + [System.IO.Path]::DirectorySeparatorChar, [System.StringComparison]::OrdinalIgnoreCase)) {
    throw 'The dynamic contract inventory output must remain under the repository evidence directory.'
}

$requirementsPath = Join-Path $resolvedProjectRoot '02_INGENIERIA_INVERSA_Y_MIGRACION_2026-10-31\REQUERIMIENTOS_MIGRACION.json'
$dispositionPath = Join-Path $resolvedProjectRoot 'evidence\MAPA_DESTINO_CONTRATOS_LEGACY_20261104.json'
@($requirementsPath, $dispositionPath) | ForEach-Object {
    if (-not (Test-Path -LiteralPath $_ -PathType Leaf)) { throw "Required static source evidence was not found: $_" }
}

$requirements = Get-Content -Raw -LiteralPath $requirementsPath | ConvertFrom-Json
$dispositions = Get-Content -Raw -LiteralPath $dispositionPath | ConvertFrom-Json
if ($requirements.api_contracts.validation.runtime_calls_executed -ne 0 -or $dispositions.accessMode -ne 'legacy-read-only') {
    throw 'Dynamic contract sources must remain static-only and legacy read-only.'
}

$dispositionById = @{}
foreach ($disposition in $dispositions.contracts) { $dispositionById[$disposition.apiId] = $disposition }

$validDomains = @('identity', 'chess', 'tournament', 'training', 'academy', 'classroom', 'payments', 'study', 'social', 'media', 'administration', 'api', 'frontend', 'operation')
$domainsByApiId = @{
    'API-01' = @('identity'); 'API-02' = @('identity'); 'API-03' = @('identity'); 'API-04' = @('identity')
    'API-05' = @('api', 'administration'); 'API-06' = @('api', 'administration'); 'API-07' = @('api', 'operation'); 'API-08' = @('api', 'operation')
    'API-09' = @('identity', 'administration'); 'API-10' = @('identity'); 'API-11' = @('classroom'); 'API-12' = @('media')
    'API-13' = @('api', 'chess', 'classroom'); 'API-14' = @('identity'); 'API-15' = @('payments'); 'API-16' = @('payments')
    'API-17' = @('payments'); 'API-18' = @('classroom'); 'API-19' = @('operation'); 'API-20' = @('api')
    'API-21' = @('payments'); 'API-22' = @('operation'); 'API-23' = @('operation'); 'API-24' = @('administration')
    'API-25' = @('chess', 'study'); 'API-26' = @('api'); 'API-27' = @('api'); 'API-28' = @('api')
}
if (($domainsByApiId.Keys | Sort-Object) -join '|' -ne (($requirements.api_contracts.apis.id | Sort-Object) -join '|')) { throw 'Every dynamic API family requires one conservative domain classification.' }
$operationFamilyById = @{
    'OP-001' = 'API-01'; 'OP-002' = 'API-04'; 'OP-003' = 'API-02'; 'OP-004' = 'API-03'
    'OP-005' = 'API-24'; 'OP-006' = 'API-24'; 'OP-007' = 'API-24'
    'OP-008' = 'API-05'; 'OP-009' = 'API-05'; 'OP-010' = 'API-05'; 'OP-011' = 'API-05'; 'OP-012' = 'API-05'; 'OP-013' = 'API-05'; 'OP-014' = 'API-05'; 'OP-015' = 'API-05'; 'OP-016' = 'API-05'; 'OP-017' = 'API-05'; 'OP-018' = 'API-05'; 'OP-019' = 'API-05'
    'OP-020' = 'API-06'; 'OP-021' = 'API-24'
    'OP-022' = 'API-24'; 'OP-023' = 'API-24'; 'OP-024' = 'API-24'; 'OP-025' = 'API-24'; 'OP-026' = 'API-24'; 'OP-027' = 'API-24'
    'OP-028' = 'API-28'; 'OP-029' = 'API-27'; 'OP-030' = 'API-07'; 'OP-031' = 'API-08'; 'OP-032' = 'API-24'
    'OP-033' = 'API-23'; 'OP-034' = 'API-23'; 'OP-035' = 'API-23'; 'OP-036' = 'API-23'; 'OP-037' = 'API-23'; 'OP-038' = 'API-23'
}
if (($operationFamilyById.Keys | Sort-Object) -join '|' -ne (($requirements.api_contracts.attribute_operations.id | Sort-Object) -join '|')) { throw 'Every dynamic operation requires one static family mapping.' }
$soapDomainsByName = @{
    'HttpSistemasService' = @('api'); 'HttpSistemasService1' = @('api'); 'HttpSistemasService2' = @('api')
    'ValidatorSoap' = @('api'); 'MessageServiceSoap' = @('operation')
}
$asmxFamilyByPath = @{ 'WS/CustomWS.asmx' = 'API-26'; 'WS/MessageService.asmx' = 'API-19' }
if (($soapDomainsByName.Keys | Sort-Object) -join '|' -ne (($requirements.api_contracts.configured_soap_clients.name | Sort-Object) -join '|')) { throw 'Every configured SOAP client requires one conservative domain classification.' }
if (($asmxFamilyByPath.Keys | Sort-Object) -join '|' -ne (($requirements.api_contracts.asmx_directives.path | Sort-Object) -join '|')) { throw 'Every ASMX directive requires one static family mapping.' }

$families = @(
    $requirements.api_contracts.apis | ForEach-Object {
        $disposition = $dispositionById[$_.id]
        if ($null -eq $disposition) { throw "No disposition found for $($_.id)." }
        $domains = @($domainsByApiId[$_.id])
        if ($domains.Count -eq 0 -or @($domains | Where-Object { $_ -notin $validDomains }).Count -ne 0) { throw "Dynamic API family has an invalid domain classification: $($_.id)." }
        [pscustomobject]@{
            id = $_.id
            name = $_.name
            domains = $domains
            classificationBasis = 'Conservative static classification from endpoint/name, producer/consumer evidence and documented technical disposition; it does not assert runtime ownership or active traffic.'
            purpose = $_.name
            actorsRoles = 'not-observed-at-family-level; authorization must be confirmed by approved capture and role matrix'
            transport = $_.type
            declaredEndpoint = $_.endpoint
            requestContract = $_.request
            responseContract = $_.response
            authenticationBoundary = $_.authentication
            observedRisk = $_.risk
            producerEvidence = $_.producer_evidence
            consumerEvidence = $_.consumer_evidence
            staticConfidence = $_.confidence
            dependencies = @($_.producer_evidence | ForEach-Object { $_.path }) + @($_.consumer_evidence | ForEach-Object { $_.path })
            legacyData = "Static risk/confidence: $($_.risk) / $($_.confidence)"
            modernDisposition = $disposition.disposition
            modernEvidence = $disposition.modernEvidence
            decisionRequired = $disposition.decisionRequired
            evidence = [pscustomobject]@{
                sourceMode = 'static-read-only-source-and-decompiled-metadata'
                runtimeExecuted = $false
                contentsCopied = $false
            }
            gap = 'Confirm active consumer, role, request/response/error behavior and disposition through approved evidence; no static classification is an equivalence claim.'
            runtimeExecuted = $false
            status = 'static-cataloged-not-parity'
        }
    }
)

$operations = @(
    $requirements.api_contracts.attribute_operations | ForEach-Object {
        $familyId = $operationFamilyById[$_.id]
        $family = @($requirements.api_contracts.apis | Where-Object { $_.id -eq $familyId })
        if ($family.Count -ne 1) { throw "Dynamic operation family was not found: $($_.id) -> $familyId" }
        $domains = @($domainsByApiId[$familyId])
        [pscustomobject]@{
            id = $_.id
            familyId = $familyId
            domains = $domains
            classificationBasis = 'Exact static route-to-family mapping; domains inherit only the conservative family classification and do not prove runtime ownership or authorization.'
            purpose = "$($family[0].name): $($_.signature)"
            actorsRoles = 'not-observed-at-operation-level; authorization must be confirmed by approved capture and role matrix'
            method = $_.http_method
            route = $_.route
            signature = $_.signature
            requestContract = $_.request
            responseContract = $_.response_type
            authenticationBoundary = $_.authentication_status
            producerEvidence = $_.producer
            consumerEvidence = $_.consumer_status
            dependencies = @($_.producer.path)
            legacyData = "Static operation signature: $($_.signature)"
            errorBoundary = 'not-observed-at-operation-level; use approved capture and family risk before asserting errors'
            signalRBoundary = 'not-observed-at-operation-level'
            mediaFenPgnJitsiBoundary = 'not-observed-at-operation-level'
            evidence = [pscustomobject]@{
                sourceMode = 'static-read-only-source-and-decompiled-metadata'
                runtimeExecuted = $false
                contentsCopied = $false
            }
            gap = 'Confirm active consumer, role, request/response/error behavior and family disposition through approved evidence; this static mapping is not an equivalence claim.'
            runtimeExecuted = $false
            status = 'static-cataloged-not-parity'
        }
    }
)

$configuredSoapClients = @(
    $requirements.api_contracts.configured_soap_clients | ForEach-Object {
        $domains = @($soapDomainsByName[$_.name])
        [pscustomobject]@{
            id = "soap:$($_.name)"
            name = $_.name
            domains = $domains
            classificationBasis = 'Conservative static classification from configured contract/name only; the business consumer, remote behavior and traffic are not observed.'
            purpose = "Configured SOAP client $($_.contract)"
            actorsRoles = 'not-observed-in-static-configuration'
            endpoint = $_.endpoint
            contract = $_.contract
            binding = $_.binding
            requestContract = 'not-observed-from-static-client-configuration'
            responseContract = 'not-observed-from-static-client-configuration'
            dependencies = @($_.evidence.path)
            legacyData = 'Configured endpoint and binding are static configuration evidence only.'
            familyId = 'API-20'
            modernDisposition = $dispositionById['API-20'].disposition
            decisionRequired = $dispositionById['API-20'].decisionRequired
            evidence = [pscustomobject]@{
                sourceMode = 'static-read-only-configuration'
                path = $_.evidence.path
                line = $_.evidence.line
                runtimeExecuted = $false
                contentsCopied = $false
            }
            gap = 'Confirm active consumer, business owner, permitted provider, request/response/error contract and retirement/replacement decision through approved evidence.'
            runtimeExecuted = $false
            status = 'static-configured-soap-client-not-parity'
        }
    }
)

$asmxDirectives = @(
    $requirements.api_contracts.asmx_directives | ForEach-Object {
        $familyId = $asmxFamilyByPath[$_.path]
        [pscustomobject]@{
            id = "asmx:$($_.path)"
            path = $_.path
            familyId = $familyId
            domains = @($domainsByApiId[$familyId])
            classificationBasis = 'Exact static directive-to-family mapping; domains inherit only the conservative family classification and do not prove service methods or traffic.'
            purpose = "ASMX service directive for $familyId"
            actorsRoles = 'not-observed-in-static-directive'
            directive = $_.directive
            requestContract = 'not-observed-from-static-directive'
            responseContract = 'not-observed-from-static-directive'
            dependencies = @($_.path)
            legacyData = 'ASMX directive/class declaration only; code-behind presence does not prove active behavior.'
            modernDisposition = $dispositionById[$familyId].disposition
            decisionRequired = $dispositionById[$familyId].decisionRequired
            evidence = [pscustomobject]@{
                sourceMode = 'static-read-only-directive'
                runtimeExecuted = $false
                contentsCopied = $false
            }
            gap = 'Confirm service methods, active consumer, authorization, request/response/error contract and retirement/replacement decision through approved evidence.'
            runtimeExecuted = $false
            status = 'static-asmx-directive-cataloged-not-parity'
        }
    }
)

$result = [pscustomobject]@{
    schemaVersion = 4
    phase = '01'
    status = 'static-read-only-dynamic-contract-catalog'
    legacyAccessMode = 'read-only'
    source = @('02_INGENIERIA_INVERSA_Y_MIGRACION_2026-10-31/REQUERIMIENTOS_MIGRACION.json:api_contracts', 'evidence/MAPA_DESTINO_CONTRATOS_LEGACY_20261104.json')
    counts = [pscustomobject]@{
        apiFamilies = $families.Count
        attributeOperations = $operations.Count
        configuredSoapClients = $configuredSoapClients.Count
        asmxDirectives = $asmxDirectives.Count
    }
    families = $families
    operations = $operations
    configuredSoapClients = $configuredSoapClients
    asmxDirectives = $asmxDirectives
}

$result | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $resolvedOutputPath -Encoding utf8

[pscustomobject]@{
    phase = '01'
    legacyAccessed = $false
    writesPerformed = $true
    output = $resolvedOutputPath
    counts = $result.counts
} | ConvertTo-Json -Depth 4
