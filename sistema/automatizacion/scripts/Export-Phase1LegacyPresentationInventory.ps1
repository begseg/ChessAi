[CmdletBinding()]
param(
    [string]$ProjectRoot = (Split-Path -Parent $PSScriptRoot),
    [string]$OutputPath
)

$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($OutputPath)) {
    $OutputPath = Join-Path $ProjectRoot 'evidence\INVENTARIO_PRESENTACION_LEGACY_FASE_01_20261104.json'
}

$resolvedProjectRoot = [System.IO.Path]::GetFullPath($ProjectRoot)
$resolvedOutputPath = [System.IO.Path]::GetFullPath($OutputPath)
$evidenceRoot = [System.IO.Path]::GetFullPath((Join-Path $resolvedProjectRoot 'evidence'))
if (-not $resolvedOutputPath.StartsWith($evidenceRoot + [System.IO.Path]::DirectorySeparatorChar, [System.StringComparison]::OrdinalIgnoreCase)) {
    throw 'The presentation inventory output must remain under the repository evidence directory.'
}

$requirementsPath = Join-Path $resolvedProjectRoot '02_INGENIERIA_INVERSA_Y_MIGRACION_2026-10-31\REQUERIMIENTOS_MIGRACION.json'
$routerPath = Join-Path $resolvedProjectRoot 'apps\chess-web\src\app\router.tsx'
@($requirementsPath, $routerPath) | ForEach-Object {
    if (-not (Test-Path -LiteralPath $_ -PathType Leaf)) { throw "Required static source was not found: $_" }
}

$requirements = Get-Content -Raw -LiteralPath $requirementsPath | ConvertFrom-Json
$routerText = Get-Content -Raw -LiteralPath $routerPath

$candidateMap = @{
    'ChessAcademia' = [pscustomobject]@{ component = 'AcademyPage'; route = '/academias' }
    'ChessBattle' = [pscustomobject]@{ component = 'TrainingPage'; route = '/entrenar' }
    'ChessBoardEloTest' = [pscustomobject]@{ component = 'PracticeGamePage'; route = '/jugar/practica' }
    'ChessBoardEloTestExterno' = [pscustomobject]@{ component = 'PracticeGamePage'; route = '/jugar/practica' }
    'ChessBoardTest' = [pscustomobject]@{ component = 'PracticeGamePage'; route = '/jugar/practica' }
    'ChessCreateTournament' = [pscustomobject]@{ component = 'AdminTournamentOperationsPage'; route = '/admin/torneos' }
    'ChessGrupo' = [pscustomobject]@{ component = 'AdminClassroomPage'; route = '/admin/aula-virtual' }
    'ChessInfoTournament' = [pscustomobject]@{ component = 'TournamentDetailsPage'; route = '/torneos/:tournamentId' }
    'ChessInicio' = [pscustomobject]@{ component = 'HomePage'; route = '/inicio' }
    'ChessJugar' = [pscustomobject]@{ component = 'GamePage'; route = '/jugar' }
    'ChessLandingPlay' = [pscustomobject]@{ component = 'LandingPage'; route = '/' }
    'ChessLogin' = [pscustomobject]@{ component = 'LoginPage'; route = '/login' }
    'ChessMisAcademias' = [pscustomobject]@{ component = 'AcademyPage'; route = '/academias' }
    'ChessPaymentApprov' = [pscustomobject]@{ component = 'AdminPaymentsPage'; route = '/admin/pagos' }
    'ChessPaymentRef' = [pscustomobject]@{ component = 'PaymentsPage'; route = '/pagos' }
    'ChessPayments' = [pscustomobject]@{ component = 'PaymentsPage'; route = '/pagos' }
    'ChessProfile' = [pscustomobject]@{ component = 'ProfilePage'; route = '/perfil' }
    'ChessRegister' = [pscustomobject]@{ component = 'RegisterPage'; route = '/registro' }
    'ChessSubscriptions' = [pscustomobject]@{ component = 'PaymentsPage'; route = '/pagos' }
}

function Test-CandidateRouteInRouter([string]$Route) {
    if ([string]::IsNullOrWhiteSpace($Route)) { return $false }
    switch ($Route) {
        '/' { return $routerText.Contains("path: '/',") }
        '/academias' { return $routerText.Contains("path: '/academias'") }
        '/entrenar' { return $routerText.Contains("path: '/entrenar'") }
        '/jugar/practica' { return $routerText.Contains("path: '/jugar/practica'") }
        '/admin/torneos' { return $routerText.Contains("path: 'torneos'") }
        '/admin/aula-virtual' { return $routerText.Contains("path: 'aula-virtual'") }
        '/torneos/:tournamentId' { return $routerText.Contains("path: '/torneos/:tournamentId'") }
        '/inicio' { return $routerText.Contains("path: '/inicio'") }
        '/jugar' { return $routerText.Contains("path: '/jugar'") }
        '/login' { return $routerText.Contains("path: '/login'") }
        '/admin/pagos' { return $routerText.Contains("path: 'pagos'") }
        '/pagos' { return $routerText.Contains("path: '/pagos'") }
        '/perfil' { return $routerText.Contains("path: '/perfil'") }
        '/registro' { return $routerText.Contains("path: '/registro'") }
        default { return $false }
    }
}

function Get-Domains([string]$TemplateId, [object[]]$Libraries, [object[]]$Properties) {
    $text = "$TemplateId $($Libraries | ForEach-Object { $_.attributes.Url }) $($Properties | ForEach-Object { $_.attributes.Expression })".ToLowerInvariant()
    $domains = [System.Collections.Generic.List[string]]::new()
    if ($text -match 'auth|login|register|profile|storage|sec') { $domains.Add('identity') }
    if ($text -match 'board|fen|pgn|partida|pieza|chessengine|chess-rules') { $domains.Add('chess') }
    if ($text -match 'tournament|torneo') { $domains.Add('tournament') }
    if ($text -match 'battle|rush|eje|train') { $domains.Add('training') }
    if ($text -match 'academ|curso|grupo|alumno|ofert') { $domains.Add('academy') }
    if ($text -match 'lms|classroom|sesion|jitsi|chat|rtc') { $domains.Add('classroom') }
    if ($text -match 'payment|pago|cobranza|suscri|mercado') { $domains.Add('payments') }
    if ($text -match 'study|estudio') { $domains.Add('study') }
    if ($text -match 'twitch|transmi|anuncio') { $domains.Add('social') }
    if ($text -match 'file|upload|video|webm|imagen') { $domains.Add('media') }
    $domains.Add('frontend')
    return @($domains | Select-Object -Unique)
}

function Get-SafeDependencies([object[]]$Properties) {
    $dependencies = [System.Collections.Generic.List[string]]::new()
    foreach ($property in $Properties) {
        $name = [string]$property.attributes.Name
        $expression = [string]$property.attributes.Expression
        if (-not [string]::IsNullOrWhiteSpace($name)) { $dependencies.Add("property:$name") }
        foreach ($match in [regex]::Matches($expression, '\b[A-Z]{2,}[A-Za-z]+\b')) {
            $dependencies.Add("symbol:$($match.Value)")
        }
    }
    if ($dependencies.Count -eq 0) { $dependencies.Add('none-observed-in-static-template-metadata') }
    return @($dependencies | Select-Object -Unique)
}

$records = [System.Collections.Generic.List[object]]::new()
foreach ($template in $requirements.data_models.page_templates) {
    $templateId = [System.IO.Path]::GetFileNameWithoutExtension($template.path)
    $libraries = @($template.libraries)
    $properties = @($template.properties)
    $literalContracts = @($template.literal_contracts)
    $urls = @($libraries | ForEach-Object { [string]$_.attributes.Url } | Where-Object { -not [string]::IsNullOrWhiteSpace($_) })
    $validators = @($literalContracts | ForEach-Object { @($_.validator_attributes) } | Where-Object { -not [string]::IsNullOrWhiteSpace($_) } | Select-Object -Unique)
    $candidate = if ($candidateMap.ContainsKey($templateId)) { $candidateMap[$templateId] } else { $null }
    $candidateVerified = if ($candidate) { Test-CandidateRouteInRouter $candidate.route } else { $false }
    $records.Add([pscustomobject]@{
        id = "presentation-template:$($template.path)"
        type = 'legacy-page-template'
        templateId = $templateId
        legacySource = [pscustomobject]@{ path = $template.path; sha256 = $template.sha256; scope = $template.scope }
        purpose = "Legacy presentation template $templateId; literal body is represented only by pre-existing hashes/contracts."
        actorsRoles = if ($template.tree.attributes.RequiresAuthentication) { "declaredRequiresAuthentication=$($template.tree.attributes.RequiresAuthentication); runtime identity/role enforcement not observed" } else { 'authentication declaration not observed in static template metadata' }
        inputsOutputs = "widgets=$($template.widgets.Count); libraries=$($libraries.Count); properties=$($properties.Count); literalContracts=$($literalContracts.Count); validators=$($validators.Count)"
        dependencies = Get-SafeDependencies $properties
        legacyData = [pscustomobject]@{
            requiresAuthentication = $template.tree.attributes.RequiresAuthentication
            features = [pscustomobject]@{
                signalR = (@($urls | Where-Object { $_ -match '(?i)signalr' }).Count -gt 0)
                jitsi = (@($urls | Where-Object { $_ -match '(?i)jitsi' }).Count -gt 0)
                rtc = (@($urls | Where-Object { $_ -match '(?i)rtc' }).Count -gt 0)
                payment = (@($urls | Where-Object { $_ -match '(?i)payment|mercado' }).Count -gt 0)
                chessEngine = (@($urls | Where-Object { $_ -match '(?i)chessengine|chess-rules' }).Count -gt 0)
                mediaInput = (@($validators | Where-Object { $_ -match 'type="file"' }).Count -gt 0)
            }
            literalContractHashes = @($literalContracts | ForEach-Object { $_.sha256 })
        }
        domains = Get-Domains $templateId $libraries $properties
        modernState = if ($candidateVerified) { "candidateComponent=$($candidate.component); candidateRoute=$($candidate.route); static router declaration verified; not a visual or functional-equivalence claim" } elseif ($candidate) { "candidateComponent=$($candidate.component); candidateRoute=$($candidate.route); declaration not verified; not an equivalence claim" } else { 'no direct React component/route candidate is asserted from this template metadata' }
        evidence = [pscustomobject]@{ runtimeExecuted = $false; sourceMode = 'static-read-only'; modernRouterSource = 'apps/chess-web/src/app/router.tsx'; candidateRouteVerifiedInRouter = $candidateVerified }
        gap = 'Compare approved visual states, responsive layout, role visibility, loading/error states and safe replacement of dynamic template expressions through authorized fixtures before parity.'
        status = if ($candidateVerified) { 'static-presentation-cataloged-candidate-react-route-not-parity' } else { 'static-presentation-cataloged-unmapped-not-parity' }
    })
}

if (($records.id | Sort-Object -Unique).Count -ne $records.Count) { throw 'Presentation inventory has duplicate template identities.' }

$result = [pscustomobject]@{
    schemaVersion = 1
    phase = '01'
    status = 'static-read-only-presentation-catalog'
    legacyAccessMode = 'read-only'
    source = '02_INGENIERIA_INVERSA_Y_MIGRACION_2026-10-31/REQUERIMIENTOS_MIGRACION.json'
    modernRouterSource = 'apps/chess-web/src/app/router.tsx'
    counts = [pscustomobject]@{
        templates = $records.Count
        candidateReactRoutes = @($records | Where-Object { $_.evidence.candidateRouteVerifiedInRouter }).Count
        unmappedTemplates = @($records | Where-Object { -not $_.evidence.candidateRouteVerifiedInRouter }).Count
        jitsiTemplates = @($records | Where-Object { $_.legacyData.features.jitsi }).Count
        signalRTemplates = @($records | Where-Object { $_.legacyData.features.signalR }).Count
        paymentTemplates = @($records | Where-Object { $_.legacyData.features.payment }).Count
        mediaInputTemplates = @($records | Where-Object { $_.legacyData.features.mediaInput }).Count
    }
    records = @($records)
}

$result | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $resolvedOutputPath -Encoding utf8

[pscustomobject]@{
    phase = '01'
    legacyAccessed = $false
    runtimeExecuted = $false
    writesPerformed = $true
    output = $resolvedOutputPath
    counts = $result.counts
} | ConvertTo-Json -Depth 4
