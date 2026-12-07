[CmdletBinding()]
param(
    [string] $SourceConfigPath = 'D:\EVOLVER\chess.desa.evolverapps.com\Web.config',
    [string] $SourceImagesPath = 'D:\EVOLVER\chess.desa.evolverapps.com\Files\Images',
    [string] $TargetConnectionString,
    [string] $WebRoot,
    [switch] $WhatIf
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# Legacy is opened for SELECT operations only. chess_local is the sole write target.
$legacyConfig = $SourceConfigPath
$legacyImages = $SourceImagesPath
$apiProject = Join-Path $PSScriptRoot '..\server\Chess.Api'
$webRoot = if ([string]::IsNullOrWhiteSpace($WebRoot)) { Join-Path $apiProject 'wwwroot' } else { $WebRoot }

function Get-ConnectionStringFromUserSecrets {
    $line = @(& dotnet user-secrets list --project $apiProject 2>$null) |
        Where-Object { $_ -match '^ConnectionStrings:ChessDatabase\s*=\s*' } |
        Select-Object -First 1
    if ([string]::IsNullOrWhiteSpace($line)) { throw 'No se encontró ConnectionStrings:ChessDatabase en los user-secrets locales.' }
    return ($line -replace '^ConnectionStrings:ChessDatabase\s*=\s*', '').Trim()
}

function Read-LegacyRows([string] $query) {
    $config = [xml](Get-Content -LiteralPath $legacyConfig -Raw)
    $connectionString = $config.configuration.connectionStrings.add |
        Where-Object { $_.name -eq 'Evolver.Core.My.MySettings.CnString' } |
        Select-Object -First 1 -ExpandProperty connectionString
    if ([string]::IsNullOrWhiteSpace($connectionString)) { throw 'No se encontró la conexión de lectura legacy.' }
    $connection = [System.Data.SqlClient.SqlConnection]::new($connectionString)
    try {
        $connection.Open()
        $command = $connection.CreateCommand()
        $command.CommandText = $query
        $reader = $command.ExecuteReader()
        $table = [System.Data.DataTable]::new()
        $table.Load($reader)
        Write-Output -NoEnumerate $table
    }
    finally { $connection.Dispose() }
}

function Limit([object] $value, [int] $maximum) {
    if ($null -eq $value -or $value -is [System.DBNull]) { return '' }
    $text = ([string]$value).Trim()
    if ($text.Length -gt $maximum) { return $text.Substring(0, $maximum) }
    return $text
}

function LocalDate([object] $value) {
    if ($null -eq $value -or $value -is [System.DBNull]) { return $null }
    return ([DateTimeOffset]::new(([DateTime]$value), [TimeSpan]::FromHours(-5))).ToUniversalTime()
}

function Add-Parameter([System.Data.SqlClient.SqlCommand] $command, [string] $name, [System.Data.SqlDbType] $type, [object] $value) {
    $parameter = $command.Parameters.Add($name, $type)
    $parameter.Value = if ($null -eq $value) { [System.DBNull]::Value } else { $value }
    return $parameter
}

function Get-LegacyImage([string] $table, [int] $legacyId, [string] $legacyName) {
    $extensions = [Collections.Generic.List[string]]::new()
    $extension = [IO.Path]::GetExtension($legacyName)
    if (-not [string]::IsNullOrWhiteSpace($extension)) { $extensions.Add($extension.ToLowerInvariant()) }
    foreach ($candidate in '.jpg', '.jpeg', '.png', '.webp') { if (-not $extensions.Contains($candidate)) { $extensions.Add($candidate) } }
    foreach ($candidateExtension in $extensions) {
        $path = Join-Path $legacyImages ("{0}_Imagen_{1}{2}" -f $table, $legacyId, $candidateExtension)
        if (Test-Path -LiteralPath $path -PathType Leaf) { return [IO.FileInfo]$path }
    }
    return $null
}

if (-not (Test-Path -LiteralPath $legacyConfig) -or -not (Test-Path -LiteralPath $legacyImages)) {
    throw 'No está disponible la fuente legacy de solo lectura esperada.'
}

$announcements = Read-LegacyRows @'
SELECT InternalId, Descripcion, Imagen, Titulo, DescripcionCorta, FechaInicio, FechaFin
FROM [Chess_GENAnuncio]
ORDER BY InternalId;
'@
$broadcasts = Read-LegacyRows @'
SELECT InternalId, Descripcion, Vinculo, FechaInicio, Imagen, Titulo
FROM [Chess_GENTransmision]
ORDER BY InternalId;
'@

$effectiveTargetConnectionString = if ([string]::IsNullOrWhiteSpace($TargetConnectionString)) { Get-ConnectionStringFromUserSecrets } else { $TargetConnectionString }
$target = [System.Data.SqlClient.SqlConnection]::new($effectiveTargetConnectionString)
try {
    $target.Open()
    $existingCommand = $target.CreateCommand()
    $existingCommand.CommandText = 'SELECT Title, Description, Id FROM content.Announcements; SELECT Title, LinkUrl, Id FROM content.Broadcasts;'
    $reader = $existingCommand.ExecuteReader()
    $existingAnnouncements = @{}
    while ($reader.Read()) { $existingAnnouncements["$($reader['Title'])`n$($reader['Description'])"] = [Guid]$reader['Id'] }
    [void]$reader.NextResult()
    $existingBroadcasts = @{}
    while ($reader.Read()) { $existingBroadcasts["$($reader['Title'])`n$($reader['LinkUrl'])"] = [Guid]$reader['Id'] }
    $reader.Close()

    $createdAnnouncements = [Collections.Generic.List[object]]::new()
    $createdBroadcasts = [Collections.Generic.List[object]]::new()
    $skippedAnnouncements = 0; $skippedBroadcasts = 0
    $transaction = $target.BeginTransaction()
    try {
        $now = [DateTimeOffset]::UtcNow
        foreach ($row in $announcements.Rows) {
            $legacyId = [int]$row.InternalId
            $title = Limit $row.Titulo 200
            $description = Limit $row.Descripcion 4000
            $shortDescription = Limit $row.DescripcionCorta 500
            if ([string]::IsNullOrWhiteSpace($title) -or [string]::IsNullOrWhiteSpace($shortDescription)) { continue }
            $identity = "$title`n$description"
            if ($existingAnnouncements.ContainsKey($identity)) { $skippedAnnouncements++; continue }
            $startsAt = LocalDate $row.FechaInicio; $endsAt = LocalDate $row.FechaFin
            if ($null -eq $startsAt) { $startsAt = $now }
            if ($null -eq $endsAt -or $endsAt -lt $startsAt) { $endsAt = $startsAt }
            $id = [Guid]::NewGuid()
            if (-not $WhatIf) {
                $command = $target.CreateCommand(); $command.Transaction = $transaction
                $command.CommandText = @'
INSERT INTO content.Announcements (Id, Title, ShortDescription, Description, ImagePath, StartsAtUtc, EndsAtUtc, Status, CreatedAtUtc, UpdatedAtUtc)
VALUES (@Id, @Title, @ShortDescription, @Description, NULL, @StartsAtUtc, @EndsAtUtc, 'Active', @Now, @Now);
'@
                Add-Parameter $command '@Id' ([System.Data.SqlDbType]::UniqueIdentifier) $id | Out-Null
                Add-Parameter $command '@Title' ([System.Data.SqlDbType]::NVarChar) $title | Out-Null
                Add-Parameter $command '@ShortDescription' ([System.Data.SqlDbType]::NVarChar) $shortDescription | Out-Null
                Add-Parameter $command '@Description' ([System.Data.SqlDbType]::NVarChar) $description | Out-Null
                Add-Parameter $command '@StartsAtUtc' ([System.Data.SqlDbType]::DateTimeOffset) $startsAt | Out-Null
                Add-Parameter $command '@EndsAtUtc' ([System.Data.SqlDbType]::DateTimeOffset) $endsAt | Out-Null
                Add-Parameter $command '@Now' ([System.Data.SqlDbType]::DateTimeOffset) $now | Out-Null
                [void]$command.ExecuteNonQuery()
            }
            $legacyImageName = Limit $row.Imagen 1000
            $createdAnnouncements.Add([pscustomobject]@{ Id=$id; LegacyId=$legacyId; Image=$(if ([string]::IsNullOrWhiteSpace($legacyImageName)) { $null } else { Get-LegacyImage 'GENAnuncio' $legacyId $legacyImageName }) })
        }
        foreach ($row in $broadcasts.Rows) {
            $legacyId = [int]$row.InternalId
            $title = Limit $row.Titulo 200
            $link = Limit $row.Vinculo 1000
            if ([string]::IsNullOrWhiteSpace($title) -or -not [Uri]::TryCreate($link, [UriKind]::Absolute, [ref]([Uri]$null))) { continue }
            $uri = [Uri]$link
            if ($uri.Scheme -notin @('http', 'https') -or -not [string]::IsNullOrWhiteSpace($uri.UserInfo)) { continue }
            $identity = "$title`n$link"
            if ($existingBroadcasts.ContainsKey($identity)) { $skippedBroadcasts++; continue }
            $id = [Guid]::NewGuid(); $startsAt = LocalDate $row.FechaInicio; if ($null -eq $startsAt) { $startsAt = $now }
            if (-not $WhatIf) {
                $command = $target.CreateCommand(); $command.Transaction = $transaction
                $command.CommandText = @'
INSERT INTO content.Broadcasts (Id, Title, Description, LinkUrl, ImagePath, StartsAtUtc, EndsAtUtc, Status, CreatedAtUtc, UpdatedAtUtc)
VALUES (@Id, @Title, @Description, @LinkUrl, NULL, @StartsAtUtc, NULL, 'Active', @Now, @Now);
'@
                Add-Parameter $command '@Id' ([System.Data.SqlDbType]::UniqueIdentifier) $id | Out-Null
                Add-Parameter $command '@Title' ([System.Data.SqlDbType]::NVarChar) $title | Out-Null
                Add-Parameter $command '@Description' ([System.Data.SqlDbType]::NVarChar) (Limit $row.Descripcion 4000) | Out-Null
                Add-Parameter $command '@LinkUrl' ([System.Data.SqlDbType]::NVarChar) $link | Out-Null
                Add-Parameter $command '@StartsAtUtc' ([System.Data.SqlDbType]::DateTimeOffset) $startsAt | Out-Null
                Add-Parameter $command '@Now' ([System.Data.SqlDbType]::DateTimeOffset) $now | Out-Null
                [void]$command.ExecuteNonQuery()
            }
            $legacyImageName = Limit $row.Imagen 1000
            $createdBroadcasts.Add([pscustomobject]@{ Id=$id; LegacyId=$legacyId; Image=$(if ([string]::IsNullOrWhiteSpace($legacyImageName)) { $null } else { Get-LegacyImage 'GENTransmision' $legacyId $legacyImageName }) })
        }
        if ($WhatIf) { $transaction.Rollback() } else { $transaction.Commit() }
    }
    catch { $transaction.Rollback(); throw }

    $imagesCopied = 0
    if (-not $WhatIf) {
        foreach ($item in $createdAnnouncements + $createdBroadcasts) {
            if ($null -eq $item.Image) { continue }
            $kind = if ($createdAnnouncements.Id -contains $item.Id) { 'announcements' } else { 'broadcasts' }
            $extension = $item.Image.Extension.ToLowerInvariant()
            if ($extension -notin @('.jpg', '.jpeg', '.png', '.webp')) { continue }
            $directory = Join-Path $webRoot ("uploads\messages\{0}\{1}" -f $kind, $item.Id.ToString('D'))
            New-Item -ItemType Directory -Path $directory -Force | Out-Null
            $destination = Join-Path $directory ("image{0}" -f $extension)
            Copy-Item -LiteralPath $item.Image.FullName -Destination $destination -Force
            $path = "/uploads/messages/$kind/$($item.Id.ToString('D'))/image$extension"
            $command = $target.CreateCommand(); $command.CommandText = if ($kind -eq 'announcements') { 'UPDATE content.Announcements SET ImagePath=@Path, UpdatedAtUtc=@Now WHERE Id=@Id;' } else { 'UPDATE content.Broadcasts SET ImagePath=@Path, UpdatedAtUtc=@Now WHERE Id=@Id;' }
            Add-Parameter $command '@Path' ([System.Data.SqlDbType]::NVarChar) $path | Out-Null
            Add-Parameter $command '@Now' ([System.Data.SqlDbType]::DateTimeOffset) ([DateTimeOffset]::UtcNow) | Out-Null
            Add-Parameter $command '@Id' ([System.Data.SqlDbType]::UniqueIdentifier) $item.Id | Out-Null
            [void]$command.ExecuteNonQuery(); $imagesCopied++
        }
    }
    [pscustomobject]@{ AnnouncementsRead=$announcements.Rows.Count; AnnouncementsImported=$createdAnnouncements.Count; AnnouncementsSkipped=$skippedAnnouncements; BroadcastsRead=$broadcasts.Rows.Count; BroadcastsImported=$createdBroadcasts.Count; BroadcastsSkipped=$skippedBroadcasts; ImagesCopied=$imagesCopied; Applied=(-not $WhatIf) }
}
finally { $target.Dispose() }
