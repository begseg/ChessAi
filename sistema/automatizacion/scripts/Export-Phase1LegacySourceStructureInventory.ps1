[CmdletBinding()]
param(
    [string]$ProjectRoot = (Split-Path -Parent $PSScriptRoot),
    [string]$LegacyRoot = 'D:\EVOLVER\chess.desa.evolverapps.com',
    [string]$OutputPath
)

$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($OutputPath)) {
    $OutputPath = Join-Path $ProjectRoot 'evidence\INVENTARIO_ESTRUCTURA_FUENTES_LEGACY_FASE_01_20261104.json'
}

$resolvedProjectRoot = [System.IO.Path]::GetFullPath($ProjectRoot)
$resolvedLegacyRoot = [System.IO.Path]::GetFullPath($LegacyRoot).TrimEnd([System.IO.Path]::DirectorySeparatorChar)
$resolvedOutputPath = [System.IO.Path]::GetFullPath($OutputPath)
$evidenceRoot = [System.IO.Path]::GetFullPath((Join-Path $resolvedProjectRoot 'evidence'))

if (-not (Test-Path -LiteralPath $resolvedLegacyRoot -PathType Container)) { throw "Legacy root was not found: $resolvedLegacyRoot" }
if (-not $resolvedOutputPath.StartsWith($evidenceRoot + [System.IO.Path]::DirectorySeparatorChar, [System.StringComparison]::OrdinalIgnoreCase)) {
    throw 'The legacy source-structure inventory output must remain under the repository evidence directory.'
}

$includedExtensions = @(
    '.aspx', '.ascx', '.master', '.asax', '.ashx', '.asmx', '.wsdl', '.disco', '.svcinfo', '.svcmap',
    '.xml', '.json', '.js', '.cjs', '.css', '.less', '.skin', '.config', '.cs', '.vb', '.sql', '.ps1',
    '.py', '.html', '.htm', '.xslt', '.datasource', '.resx'
)
$excludedPathSegments = @('\\bin\\', '\\obj\\', '\\.git\\', '\\.vs\\', '\\Backups\\', '\\Logs\\', '\\Files\\')

function Get-Domain([string]$RelativePath) {
    $value = $RelativePath.ToLowerInvariant()
    if ($value -match 'login|register|usuario|user|profile|perfil|auth|session|password') { return 'identity' }
    if ($value -match 'tournament|torneo|swiss|pairing') { return 'tournament' }
    if ($value -match 'battle|rush|puzzle|exercise|ejercicio|train|entren') { return 'training' }
    if ($value -match 'academ|curso|course|ofert|inscri|enroll') { return 'academy' }
    if ($value -match 'lms|classroom|aula|sesion|jitsi|activity|actividad|rubric') { return 'classroom' }
    if ($value -match 'payment|pago|cobranza|suscri|mercado') { return 'payments' }
    if ($value -match 'study|estudio|capitulo') { return 'study' }
    if ($value -match 'chat|group|grupo|social|twitch|stream') { return 'social' }
    if ($value -match 'upload|file|media|image|imagen|video|webm') { return 'media' }
    if ($value -match 'admin|backoffice|menu|catalog') { return 'administration' }
    if ($value -match 'api|handler|ws|asmx|soap|service') { return 'api' }
    if ($value -match 'page|template|widget|style|script|theme|css|less|aspx|ascx') { return 'frontend' }
    if ($value -match 'chess|board|fen|pgn|game|partida|elo|bot') { return 'chess' }
    return 'operation'
}

function Get-Layer([string]$Extension, [string]$RelativePath) {
    switch ($Extension.ToLowerInvariant()) {
        '.aspx' { return 'presentation-source' }
        '.ascx' { return 'presentation-source' }
        '.master' { return 'presentation-source' }
        '.asax' { return 'application-bootstrap' }
        '.css' { return 'presentation-style' }
        '.less' { return 'presentation-style' }
        '.skin' { return 'presentation-style' }
        '.js' { return 'client-script' }
        '.cjs' { return 'client-script' }
        '.ashx' { return 'http-handler' }
        '.asmx' { return 'soap-contract' }
        '.wsdl' { return 'soap-contract' }
        '.disco' { return 'soap-contract' }
        '.svcinfo' { return 'soap-contract' }
        '.svcmap' { return 'soap-contract' }
        '.sql' { return 'data-contract' }
        '.datasource' { return 'data-contract' }
        '.xml' { if ($RelativePath -match '(?i)XMLModelProvider|Environments') { return 'model-or-workflow' }; return 'configuration-contract' }
        '.json' { return 'configuration-contract' }
        '.config' { return 'configuration-contract' }
        '.cs' { return 'server-source' }
        '.vb' { return 'server-source' }
        '.ps1' { return 'tooling-source' }
        '.py' { return 'tooling-source' }
        '.html' { return 'presentation-source' }
        '.htm' { return 'presentation-source' }
        '.xslt' { return 'presentation-source' }
        '.resx' { return 'resource-contract' }
        default { return 'other-static-source' }
    }
}

$records = [System.Collections.Generic.List[object]]::new()
$allFiles = Get-ChildItem -LiteralPath $resolvedLegacyRoot -Recurse -File -Force | Where-Object {
    $fullName = $_.FullName
    $_.Extension.ToLowerInvariant() -in $includedExtensions -and -not (@($excludedPathSegments | Where-Object { $fullName.IndexOf($_, [System.StringComparison]::OrdinalIgnoreCase) -ge 0 }).Count -gt 0)
}

foreach ($file in ($allFiles | Sort-Object FullName)) {
    $relativePath = $file.FullName.Substring($resolvedLegacyRoot.Length).TrimStart('\', '/') -replace '\\', '/'
    $firstSeparator = $relativePath.IndexOf('/')
    $root = if ($firstSeparator -ge 0) { $relativePath.Substring(0, $firstSeparator) } else { '_root' }
    $hash = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
    $layer = Get-Layer $file.Extension $relativePath
    $domain = Get-Domain $relativePath

    $records.Add([pscustomobject]@{
        id = "legacy-source:$relativePath"
        type = 'legacy-static-source-file'
        legacySource = [pscustomobject]@{
            path = $relativePath
            sha256 = $hash
            sizeBytes = $file.Length
            extension = $file.Extension.ToLowerInvariant()
            root = $root
        }
        purpose = "Static $layer artifact; behavior is not executed or inferred from this inventory."
        actorsRoles = 'not-observed-in-static-source-structure'
        inputsOutputs = 'not-observed-in-static-source-structure; only path, type, size and SHA-256 are cataloged'
        dependencies = @("root:$root", "layer:$layer")
        legacyData = [pscustomobject]@{ domain = $domain; layer = $layer }
        modernState = 'not-assessed-by-source-structure-inventory; consult specialized Phase 01 contracts before asserting a modern replacement'
        evidence = [pscustomobject]@{
            sourceMode = 'direct-static-read-only'
            runtimeExecuted = $false
            contentCopied = $false
            hashAlgorithm = 'SHA-256'
        }
        gap = 'Characterize only through authorized fixtures/captures or the specialized static inventories; do not infer functional parity from filename or hash.'
        status = 'static-source-cataloged-not-parity'
    })
}

if ($records.Count -eq 0) { throw 'No eligible static legacy source files were found.' }
if (($records.id | Sort-Object -Unique).Count -ne $records.Count) { throw 'Legacy source-structure inventory has duplicate identities.' }

$result = [pscustomobject]@{
    schemaVersion = 1
    phase = '01'
    status = 'direct-static-read-only-source-structure-catalog'
    legacyAccessMode = 'read-only'
    legacyRoot = $resolvedLegacyRoot
    includedExtensions = $includedExtensions
    excludedPathSegments = $excludedPathSegments
    counts = [pscustomobject]@{
        sourceFiles = $records.Count
        roots = @($records.legacySource.root | Sort-Object -Unique).Count
        extensions = @($records | Group-Object { $_.legacySource.extension } | Sort-Object Name | ForEach-Object { [pscustomobject]@{ extension = $_.Name; count = $_.Count } })
        layers = @($records | Group-Object { $_.legacyData.layer } | Sort-Object Name | ForEach-Object { [pscustomobject]@{ layer = $_.Name; count = $_.Count } })
        domains = @($records | Group-Object { $_.legacyData.domain } | Sort-Object Name | ForEach-Object { [pscustomobject]@{ domain = $_.Name; count = $_.Count } })
    }
    records = @($records)
    verification = [pscustomobject]@{
        runtimeExecuted = $false
        legacyWritesPerformed = $false
        contentsCopied = $false
        generatedFrom = 'direct filesystem metadata and SHA-256 hashes only'
    }
}

$result | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $resolvedOutputPath -Encoding utf8

[pscustomobject]@{
    phase = '01'
    legacyAccessMode = 'read-only'
    legacyFilesRead = $records.Count
    runtimeExecuted = $false
    legacyWritesPerformed = $false
    contentsCopied = $false
    output = $resolvedOutputPath
    counts = $result.counts
} | ConvertTo-Json -Depth 6
