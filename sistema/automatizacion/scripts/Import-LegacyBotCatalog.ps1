[CmdletBinding()]
param(
    [string] $SourceConfigPath = 'D:\EVOLVER\chess.desa.evolverapps.com\Web.config',
    [string] $SourceImagesPath = 'D:\EVOLVER\chess.desa.evolverapps.com\Files\Images',
    [string] $TargetConnectionString = 'Server=localhost;Database=chess_local;Integrated Security=True;TrustServerCertificate=True;',
    [string] $MediaOutputDirectory = 'D:\EVOLVER\ChessAI\server\Chess.Api\wwwroot\uploads\bots',
    [switch] $WhatIf
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

if (-not (Test-Path -LiteralPath $SourceConfigPath)) { throw 'The read-only legacy source configuration is unavailable.' }
if (-not (Test-Path -LiteralPath $SourceImagesPath)) { throw 'The read-only legacy image source is unavailable.' }

function Read-LegacyRows {
    param([string] $Query)
    $config = [xml](Get-Content -LiteralPath $SourceConfigPath -Raw)
    $connectionString = $config.configuration.connectionStrings.add |
        Where-Object { $_.connectionString -match '(?i)(data source|server)=' } |
        Select-Object -First 1 -ExpandProperty connectionString
    if ([string]::IsNullOrWhiteSpace($connectionString)) { throw 'No legacy SQL connection is configured.' }

    $connection = [System.Data.SqlClient.SqlConnection]::new($connectionString)
    try {
        $connection.Open()
        $command = $connection.CreateCommand()
        $command.CommandText = $Query
        $adapter = [System.Data.SqlClient.SqlDataAdapter]::new($command)
        $table = [System.Data.DataTable]::new()
        [void] $adapter.Fill($table)
        Write-Output -NoEnumerate $table
    }
    finally { $connection.Dispose() }
}

function Limit([object] $Value, [int] $Maximum) {
    if ($null -eq $Value -or $Value -is [System.DBNull]) { return '' }
    $text = ([string] $Value).Trim()
    if ($text.Length -gt $Maximum) { return $text.Substring(0, $Maximum) }
    return $text
}

function DbValue([object] $Value) {
    if ($null -eq $Value) { return [System.DBNull]::Value }
    return $Value
}

function Add-Parameter([System.Data.SqlClient.SqlCommand] $Command, [string] $Name, [System.Data.SqlDbType] $Type, [object] $Value) {
    $parameter = $Command.Parameters.Add($Name, $Type)
    $parameter.Value = DbValue $Value
    return $parameter
}

function Resolve-LegacyImage {
    param([string] $Entity, [int] $LegacyId, [object] $DeclaredName)
    if ($null -eq $DeclaredName -or $DeclaredName -is [System.DBNull] -or [string]::IsNullOrWhiteSpace([string] $DeclaredName)) { return $null }
    $declaredExtension = [System.IO.Path]::GetExtension(([string] $DeclaredName).Trim()).ToLowerInvariant()
    $extensions = @($declaredExtension, '.png', '.jpg', '.jpeg', '.webp') | Where-Object { $_ } | Select-Object -Unique
    foreach ($extension in $extensions) {
        $candidate = Join-Path $SourceImagesPath ("{0}_Imagen_{1}{2}" -f $Entity, $LegacyId, $extension)
        if ((Test-Path -LiteralPath $candidate) -and (Get-Item -LiteralPath $candidate).Length -gt 0) { return Get-Item -LiteralPath $candidate }
    }
    throw "The declared legacy image for $Entity $LegacyId is missing."
}

$categories = Read-LegacyRows @'
SELECT InternalId, Codigo, Nombre, Descripcion, Imagen
FROM Chess_BOTCategoria
ORDER BY InternalId;
'@
$bots = Read-LegacyRows @'
SELECT b.InternalId, b.Codigo, b.Nombre, b.Descripcion, b.BOTCategoria, b.Imagen,
       b.Dificultad, COALESCE(b.Elo, CONVERT(int, u.Elo), 0) AS Rating,
       b.Configuracion, b.TiempoEsperaMinimo, b.TiempoEsperaMaximo
FROM Chess_BOTBot b
LEFT JOIN Chess_USUUsuario u ON u.InternalId = b.Jugador
ORDER BY b.InternalId;
'@

$categoryMedia = @{}
foreach ($row in $categories.Rows) { $categoryMedia[[int] $row.InternalId] = Resolve-LegacyImage 'BOTCategoria' ([int] $row.InternalId) $row.Imagen }
$botMedia = @{}
foreach ($row in $bots.Rows) { $botMedia[[int] $row.InternalId] = Resolve-LegacyImage 'BOTBot' ([int] $row.InternalId) $row.Imagen }

Write-Host ("Legacy rows read: {0} bot categories, {1} bots, {2} associated images." -f $categories.Rows.Count, $bots.Rows.Count, ($categoryMedia.Values + $botMedia.Values | Where-Object { $null -ne $_ }).Count)

$target = [System.Data.SqlClient.SqlConnection]::new($TargetConnectionString)
try {
    $target.Open()
    Write-Host ("Connected to writable target database {0}." -f $target.Database)
    $transaction = $target.BeginTransaction()
    try {
        $command = $target.CreateCommand(); $command.Transaction = $transaction
        $command.CommandText = 'SELECT Id, Code FROM bot.BotCategories;'
        $reader = $command.ExecuteReader()
        $existingCategories = @{}
        while ($reader.Read()) { $existingCategories[[string] $reader['Code']] = [Guid] $reader['Id'] }
        $reader.Close()

        $categoryIds = @{}
        $insertedCategories = 0; $skippedCategories = 0
        $now = [DateTimeOffset]::UtcNow
        foreach ($row in $categories.Rows) {
            $legacyId = [int] $row.InternalId
            $code = "LEGACY-BOT-C-$legacyId"
            if ($existingCategories.ContainsKey($code)) {
                $categoryIds[$legacyId] = $existingCategories[$code]
                $skippedCategories++
                continue
            }
            $id = [Guid]::NewGuid(); $categoryIds[$legacyId] = $id
            $image = $categoryMedia[$legacyId]
            $imageUrl = if ($null -eq $image) { $null } else { "/uploads/bots/categories/$legacyId$($image.Extension.ToLowerInvariant())" }
            $insert = $target.CreateCommand(); $insert.Transaction = $transaction
            $insert.CommandText = @'
INSERT INTO bot.BotCategories (Id, ImageUrl, SortOrder, Code, Name, Description, Status, CreatedAtUtc, UpdatedAtUtc)
VALUES (@Id, @ImageUrl, @SortOrder, @Code, @Name, @Description, 'Active', @Now, @Now);
'@
            Add-Parameter $insert '@Id' ([System.Data.SqlDbType]::UniqueIdentifier) $id | Out-Null
            Add-Parameter $insert '@ImageUrl' ([System.Data.SqlDbType]::NVarChar) $imageUrl | Out-Null
            Add-Parameter $insert '@SortOrder' ([System.Data.SqlDbType]::Int) $legacyId | Out-Null
            Add-Parameter $insert '@Code' ([System.Data.SqlDbType]::NVarChar) $code | Out-Null
            Add-Parameter $insert '@Name' ([System.Data.SqlDbType]::NVarChar) (Limit $row.Nombre 160) | Out-Null
            Add-Parameter $insert '@Description' ([System.Data.SqlDbType]::NVarChar) (Limit $row.Descripcion 2000) | Out-Null
            Add-Parameter $insert '@Now' ([System.Data.SqlDbType]::DateTimeOffset) $now | Out-Null
            [void] $insert.ExecuteNonQuery(); $insertedCategories++
        }

        $command = $target.CreateCommand(); $command.Transaction = $transaction
        $command.CommandText = 'SELECT Code FROM bot.BotProfiles;'
        $reader = $command.ExecuteReader()
        $existingBots = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::OrdinalIgnoreCase)
        while ($reader.Read()) { [void] $existingBots.Add([string] $reader['Code']) }
        $reader.Close()

        $insertedBots = 0; $skippedBots = 0
        foreach ($row in $bots.Rows) {
            $legacyId = [int] $row.InternalId
            $code = "LEGACY-BOT-B-$legacyId"
            if ($existingBots.Contains($code)) { $skippedBots++; continue }
            $legacyCategoryId = [int] $row.BOTCategoria
            if (-not $categoryIds.ContainsKey($legacyCategoryId)) { throw "Bot $legacyId references an unavailable category $legacyCategoryId." }
            $image = $botMedia[$legacyId]
            $imageUrl = if ($null -eq $image) { $null } else { "/uploads/bots/profiles/$legacyId$($image.Extension.ToLowerInvariant())" }
            $insert = $target.CreateCommand(); $insert.Transaction = $transaction
            $insert.CommandText = @'
INSERT INTO bot.BotProfiles
(Id, CategoryId, ImageUrl, Difficulty, Rating, EngineConfiguration, MinThinkTimeSeconds, MaxThinkTimeSeconds,
 Code, Name, Description, Status, CreatedAtUtc, UpdatedAtUtc)
VALUES
(@Id, @CategoryId, @ImageUrl, @Difficulty, @Rating, @EngineConfiguration, @MinWait, @MaxWait,
 @Code, @Name, @Description, 'Active', @Now, @Now);
'@
            Add-Parameter $insert '@Id' ([System.Data.SqlDbType]::UniqueIdentifier) ([Guid]::NewGuid()) | Out-Null
            Add-Parameter $insert '@CategoryId' ([System.Data.SqlDbType]::UniqueIdentifier) $categoryIds[$legacyCategoryId] | Out-Null
            Add-Parameter $insert '@ImageUrl' ([System.Data.SqlDbType]::NVarChar) $imageUrl | Out-Null
            Add-Parameter $insert '@Difficulty' ([System.Data.SqlDbType]::Int) ([int] $row.Dificultad) | Out-Null
            Add-Parameter $insert '@Rating' ([System.Data.SqlDbType]::Int) ([int] $row.Rating) | Out-Null
            Add-Parameter $insert '@EngineConfiguration' ([System.Data.SqlDbType]::NVarChar) (Limit $row.Configuracion 1000) | Out-Null
            Add-Parameter $insert '@MinWait' ([System.Data.SqlDbType]::Decimal) ([decimal] $row.TiempoEsperaMinimo) | Out-Null
            Add-Parameter $insert '@MaxWait' ([System.Data.SqlDbType]::Decimal) ([decimal] $row.TiempoEsperaMaximo) | Out-Null
            Add-Parameter $insert '@Code' ([System.Data.SqlDbType]::NVarChar) $code | Out-Null
            Add-Parameter $insert '@Name' ([System.Data.SqlDbType]::NVarChar) (Limit $row.Nombre 160) | Out-Null
            Add-Parameter $insert '@Description' ([System.Data.SqlDbType]::NVarChar) (Limit $row.Descripcion 2000) | Out-Null
            Add-Parameter $insert '@Now' ([System.Data.SqlDbType]::DateTimeOffset) $now | Out-Null
            [void] $insert.ExecuteNonQuery(); $insertedBots++
        }

        if ($WhatIf) { $transaction.Rollback() } else { $transaction.Commit() }

        if (-not $WhatIf) {
            $categoryOutput = Join-Path $MediaOutputDirectory 'categories'
            $botOutput = Join-Path $MediaOutputDirectory 'profiles'
            New-Item -ItemType Directory -Force -Path $categoryOutput, $botOutput | Out-Null
            foreach ($legacyId in $categoryMedia.Keys) {
                $image = $categoryMedia[$legacyId]
                if ($null -ne $image) { Copy-Item -LiteralPath $image.FullName -Destination (Join-Path $categoryOutput ("$legacyId$($image.Extension.ToLowerInvariant())")) -Force }
            }
            foreach ($legacyId in $botMedia.Keys) {
                $image = $botMedia[$legacyId]
                if ($null -ne $image) { Copy-Item -LiteralPath $image.FullName -Destination (Join-Path $botOutput ("$legacyId$($image.Extension.ToLowerInvariant())")) -Force }
            }
        }

        [pscustomobject]@{
            SourceCategories = $categories.Rows.Count
            SourceBots = $bots.Rows.Count
            InsertedCategories = $insertedCategories
            SkippedCategories = $skippedCategories
            InsertedBots = $insertedBots
            SkippedBots = $skippedBots
            AssociatedImages = ($categoryMedia.Values + $botMedia.Values | Where-Object { $null -ne $_ }).Count
            Applied = -not $WhatIf
        }
    }
    catch { try { $transaction.Rollback() } catch { } ; throw }
}
finally { $target.Dispose() }
