[CmdletBinding()]
param(
    [string]$ProjectRoot = (Split-Path -Parent $PSScriptRoot),
    [string]$LegacyRoot = 'D:\EVOLVER\chess.desa.evolverapps.com',
    [string]$OutputPath
)

$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($OutputPath)) {
    $OutputPath = Join-Path $ProjectRoot 'evidence\INVENTARIO_NAVEGACION_LEGACY_FASE_01_20261104.json'
}

$resolvedProjectRoot = [System.IO.Path]::GetFullPath($ProjectRoot)
$resolvedLegacyRoot = [System.IO.Path]::GetFullPath($LegacyRoot)
$resolvedOutputPath = [System.IO.Path]::GetFullPath($OutputPath)
$evidenceRoot = [System.IO.Path]::GetFullPath((Join-Path $resolvedProjectRoot 'evidence'))
if (-not $resolvedOutputPath.StartsWith($evidenceRoot + [System.IO.Path]::DirectorySeparatorChar, [System.StringComparison]::OrdinalIgnoreCase)) {
    throw 'The navigation inventory output must remain under the repository evidence directory.'
}

# The script reads exactly one legacy descriptor. It never writes within this root or invokes its application.
$menuPath = Join-Path $resolvedLegacyRoot 'Environments\Chess\Menu\MenuStruct.xml'
if (-not (Test-Path -LiteralPath $menuPath -PathType Leaf)) {
    throw 'The required legacy Chess menu descriptor was not found.'
}
$routerPath = Join-Path $resolvedProjectRoot 'apps\chess-web\src\app\router.tsx'
if (-not (Test-Path -LiteralPath $routerPath -PathType Leaf)) {
    throw 'The modern React router source was not found.'
}

$settings = [System.Xml.XmlReaderSettings]::new()
$settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
$settings.XmlResolver = $null
$reader = [System.Xml.XmlReader]::Create($menuPath, $settings)
try {
    $menu = [System.Xml.XmlDocument]::new()
    $menu.XmlResolver = $null
    $menu.Load($reader)
}
finally {
    $reader.Dispose()
}

$routerText = Get-Content -Raw -LiteralPath $routerPath
$modernRouteMap = @{
    'ACAAcademia' = '/admin/academias'
    'ACACursoOfertadoView' = '/academias'
    'TORTorneo' = '/admin/torneos'
    'BOTCategoria' = '/admin/bots'
    'EJETema' = '/admin/entrenamiento'
    'BTLConfiguracion' = '/admin/battle-rush'
    'LECCategoria' = '/admin/aprendizaje'
    'USUUsuario' = '/admin/usuarios'
    'XTUsuarios' = '/admin/usuarios'
    'ACAInscripcion' = '/admin/aula-virtual'
    'CTACobranza' = '/admin/pagos'
    'ESTEstudio' = '/admin/estudios'
    '~/wpage/ChessLandingPlay/0' = '/'
    '~/Core/StartPage.aspx' = '/admin/resumen'
}

function Get-NodeLabel([System.Xml.XmlElement]$Node) {
    foreach ($value in @($Node.GetAttribute('Title'), $Node.GetAttribute('Entity'), $Node.GetAttribute('Url'), $Node.GetAttribute('Key'))) {
        if (-not [string]::IsNullOrWhiteSpace($value)) { return $value }
    }
    return '[unnamed-node]'
}

function Get-Domains([System.Xml.XmlElement]$Node, [string]$Trail) {
    $text = "$($Node.GetAttribute('Title')) $($Node.GetAttribute('Entity')) $($Node.GetAttribute('Url')) $Trail".ToLowerInvariant()
    $domains = [System.Collections.Generic.List[string]]::new()
    if ($text -match 'usu|role|acceso|seguridad') { $domains.Add('identity') }
    if ($text -match 'fen|parmodalidad|parvariante|partida|tablero|pieza|coleccion|borde') { $domains.Add('chess') }
    if ($text -match 'torneo') { $domains.Add('tournament') }
    if ($text -match 'eje|entrenar|battle|batalla') { $domains.Add('training') }
    if ($text -match 'aca|curso|inscripci|alumno|academia') { $domains.Add('academy') }
    if ($text -match 'aula|classroom|sesion') { $domains.Add('classroom') }
    if ($text -match 'cobranza|pago|suscri') { $domains.Add('payments') }
    if ($text -match 'estudio') { $domains.Add('study') }
    if ($text -match 'anuncio|transmision') { $domains.Add('social') }
    if ($text -match 'web|landing|aspx|config|catalog|contacto|entidad') { $domains.Add('administration') }
    $domains.Add('frontend')
    if ($domains.Count -eq 1) { $domains.Add('operation') }
    return @($domains | Select-Object -Unique)
}

function Get-CandidateRoute([System.Xml.XmlElement]$Node) {
    $entity = $Node.GetAttribute('Entity')
    $url = $Node.GetAttribute('Url')
    if (-not [string]::IsNullOrWhiteSpace($entity) -and $modernRouteMap.ContainsKey($entity)) { return $modernRouteMap[$entity] }
    if (-not [string]::IsNullOrWhiteSpace($url) -and $modernRouteMap.ContainsKey($url)) { return $modernRouteMap[$url] }
    return $null
}

function Test-CandidateRouteInRouter([string]$Route) {
    if ([string]::IsNullOrWhiteSpace($Route)) { return $false }
    switch ($Route) {
        '/' { return $routerText.Contains("path: '/',") }
        '/academias' { return $routerText.Contains("path: '/academias'") }
        '/admin/academias' { return $routerText.Contains("path: 'academias'") }
        '/admin/torneos' { return $routerText.Contains("path: 'torneos'") }
        '/admin/bots' { return $routerText.Contains("path: 'bots'") }
        '/admin/entrenamiento' { return $routerText.Contains("path: 'entrenamiento'") }
        '/admin/battle-rush' { return $routerText.Contains("path: 'battle-rush'") }
        '/admin/aprendizaje' { return $routerText.Contains("path: 'aprendizaje'") }
        '/admin/usuarios' { return $routerText.Contains("path: 'usuarios'") }
        '/admin/aula-virtual' { return $routerText.Contains("path: 'aula-virtual'") }
        '/admin/pagos' { return $routerText.Contains("path: 'pagos'") }
        '/admin/estudios' { return $routerText.Contains("path: 'estudios'") }
        '/admin/resumen' { return $routerText.Contains("path: 'resumen'") }
        default { return $false }
    }
}

$records = [System.Collections.Generic.List[object]]::new()
function Add-MenuRecord([System.Xml.XmlElement]$Node, [string[]]$Parents) {
    $label = Get-NodeLabel $Node
    $trail = @($Parents + $label) -join ' > '
    $children = @($Node.SelectNodes('./MenuNodes/MenuNode'))
    $entity = $Node.GetAttribute('Entity')
    $url = $Node.GetAttribute('Url')
    $isLeaf = $children.Count -eq 0
    $isActionable = $isLeaf -and (-not [string]::IsNullOrWhiteSpace($entity) -or -not [string]::IsNullOrWhiteSpace($url))
    $candidateRoute = if ($isActionable) { Get-CandidateRoute $Node } else { $null }
    $candidateVerified = Test-CandidateRouteInRouter $candidateRoute
    $legacyPermission = $Node.GetAttribute('PermissionKey')
    $records.Add([pscustomobject]@{
        id = "menu-node:$($Node.GetAttribute('Key'))"
        type = if ($isLeaf) { 'menu-leaf' } else { 'menu-group' }
        key = $Node.GetAttribute('Key')
        navigationPath = $trail
        title = $Node.GetAttribute('Title')
        entity = if ([string]::IsNullOrWhiteSpace($entity)) { $null } else { $entity }
        url = if ([string]::IsNullOrWhiteSpace($url)) { $null } else { $url }
        target = if ([string]::IsNullOrWhiteSpace($Node.GetAttribute('Target'))) { $null } else { $Node.GetAttribute('Target') }
        permissionKey = if ([string]::IsNullOrWhiteSpace($legacyPermission)) { $null } else { $legacyPermission }
        domains = Get-Domains $Node $trail
        legacySource = [pscustomobject]@{ path = 'Environments/Chess/Menu/MenuStruct.xml'; sha256 = (Get-FileHash -LiteralPath $menuPath -Algorithm SHA256).Hash; key = $Node.GetAttribute('Key') }
        purpose = if ($isActionable) { 'Legacy menu endpoint that resolves to an entity or URL through the legacy menu runtime.' } else { 'Legacy navigation grouping or unresolved placeholder; runtime expansion was not executed.' }
        actorsRoles = if ($legacyPermission) { "declaredPermissionKey=$legacyPermission; effective role evaluation not executed" } else { 'no PermissionKey declared; effective role visibility not observed' }
        inputsOutputs = "entity=$entity; url=$url; target=$($Node.GetAttribute('Target')); childCount=$($children.Count)"
        dependencies = if ($entity) { @("entity:$entity") } elseif ($url) { @("url:$url") } else { @('none-observed-in-static-menu') }
        legacyData = "menuKey=$($Node.GetAttribute('Key')); isActionable=$isActionable; isLeaf=$isLeaf"
        modernState = if ($candidateVerified) { "candidateRoute=$candidateRoute; static router declaration verified; not a functional-equivalence claim" } elseif ($candidateRoute) { "candidateRoute=$candidateRoute; declaration not verified; not a functional-equivalence claim" } else { 'no direct modern route candidate is asserted from this static menu descriptor' }
        evidence = [pscustomobject]@{ runtimeExecuted = $false; sourceMode = 'static-read-only'; modernRouterSource = 'apps/chess-web/src/app/router.tsx'; candidateRouteVerifiedInRouter = $candidateVerified }
        gap = 'Require role-specific menu capture, entity resolution, route behavior and QA comparison before declaring visibility, authorization or parity.'
        status = if ($isActionable -and $candidateVerified) { 'static-navigation-cataloged-candidate-modern-route-not-parity' } elseif ($isActionable) { 'static-navigation-cataloged-unmapped-not-parity' } else { 'static-navigation-cataloged-group-or-placeholder-not-parity' }
    })
    foreach ($child in $children) { Add-MenuRecord $child @($Parents + $label) }
}

foreach ($rootNode in @($menu.SelectNodes('/MenuStruct/MenuNodes/MenuNode'))) {
    Add-MenuRecord $rootNode @()
}

if (($records.id | Sort-Object -Unique).Count -ne $records.Count) { throw 'Legacy menu contains duplicate node keys; inventory would be ambiguous.' }

$result = [pscustomobject]@{
    schemaVersion = 1
    phase = '01'
    status = 'static-read-only-navigation-catalog'
    legacyAccessMode = 'read-only'
    source = [pscustomobject]@{ path = 'Environments/Chess/Menu/MenuStruct.xml'; sha256 = (Get-FileHash -LiteralPath $menuPath -Algorithm SHA256).Hash; runtimeExecuted = $false }
    modernRouterSource = 'apps/chess-web/src/app/router.tsx'
    counts = [pscustomobject]@{
        nodes = $records.Count
        leaves = @($records | Where-Object { $_.type -eq 'menu-leaf' }).Count
        actionableLeaves = @($records | Where-Object { $_.type -eq 'menu-leaf' -and ($_.entity -or $_.url) }).Count
        entityLeaves = @($records | Where-Object { $_.type -eq 'menu-leaf' -and $_.entity }).Count
        urlLeaves = @($records | Where-Object { $_.type -eq 'menu-leaf' -and $_.url }).Count
        candidateModernRoutes = @($records | Where-Object { $_.evidence.candidateRouteVerifiedInRouter }).Count
    }
    records = @($records)
}

$result | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $resolvedOutputPath -Encoding utf8

[pscustomobject]@{
    phase = '01'
    legacyAccessMode = 'read-only'
    runtimeExecuted = $false
    writesPerformed = $true
    output = $resolvedOutputPath
    counts = $result.counts
} | ConvertTo-Json -Depth 4
