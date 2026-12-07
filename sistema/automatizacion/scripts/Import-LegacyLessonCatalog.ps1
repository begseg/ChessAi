[CmdletBinding()]
param(
    [string] $SourceConfigPath = 'D:\EVOLVER\chess.desa.evolverapps.com\Web.config',
    [string] $SourceUploadsPath = 'D:\EVOLVER\chess.desa.evolverapps.com\Files\Uploads',
    [string] $TargetConnectionString = 'Server=localhost;Database=chess_local;Integrated Security=True;TrustServerCertificate=True;',
    [string] $AudioOutput = 'D:\EVOLVER\ChessAI\sistema\codigo\backend\server\Chess.Api\wwwroot\content\learning\category-audio'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# Source is opened read-only. The only write target is chess_local.
$legacyConfig = $SourceConfigPath
$legacyUploads = $SourceUploadsPath
$targetConnectionString = $TargetConnectionString
$audioOutput = $AudioOutput

function Read-LegacyRows([string] $query) {
    $config = [xml](Get-Content -LiteralPath $legacyConfig -Raw)
    $connectionString = $config.configuration.connectionStrings.add | Where-Object { $_.connectionString -match '(?i)(data source|server)=' } | Select-Object -First 1 -ExpandProperty connectionString
    if ([string]::IsNullOrWhiteSpace($connectionString)) { throw 'No legacy SQL connection is configured.' }
    $connection = [System.Data.SqlClient.SqlConnection]::new($connectionString)
    try {
        $connection.Open(); $command = $connection.CreateCommand(); $command.CommandText = $query
        $reader = $command.ExecuteReader(); $table = [System.Data.DataTable]::new(); $table.Load($reader)
        Write-Output -NoEnumerate $table
    }
    finally { $connection.Dispose() }
}

function Text([object] $value, [int] $maximum) {
    if ($null -eq $value -or $value -is [System.DBNull]) { return '' }
    $normalized = ([string] $value).Trim()
    if ($normalized.Length -gt $maximum) { return $normalized.Substring(0, $maximum) }
    return $normalized
}

function FirstFen([object] $value, [int] $legacyId) {
    $candidate = Text $value 500
    if ($candidate -match '^[prnbqkPRNBQK1-8]+(?:/[prnbqkPRNBQK1-8]+){7}\s+[wb]\s+(?:-|[KQkq]+)\s+(?:-|[a-h][36])\s+\d+\s+\d+$') { return $candidate }
    $attachment = Join-Path $legacyUploads ("LECLeccion_ArchivoFEN_{0}" -f $legacyId)
    if (-not (Test-Path -LiteralPath $attachment)) { return '' }
    $content = Get-Content -LiteralPath $attachment -Raw
    $match = [regex]::Match($content, '(?m)^\s*([prnbqkPRNBQK1-8]+(?:/[prnbqkPRNBQK1-8]+){7}\s+[wb]\s+(?:-|[KQkq]+)\s+(?:-|[a-h][36])\s+\d+\s+\d+)\s*$')
    if ($match.Success) { return $match.Groups[1].Value }
    return ''
}

function Add-Parameter([System.Data.SqlClient.SqlCommand] $command, [string] $name, [System.Data.SqlDbType] $type, [object] $value) {
    $parameter = $command.Parameters.Add($name, $type); $parameter.Value = if ($null -eq $value) { [System.DBNull]::Value } else { $value }; $parameter
}

$categories = Read-LegacyRows @'
SELECT InternalId, Codigo, Nombre, Descripcion, ImagenIcono, Sonido, Situacion
FROM Chess_LECCategoria ORDER BY InternalId;
'@
$lessons = Read-LegacyRows @'
SELECT InternalId, Codigo, Nombre, Descripcion, LECCategoria, ImagenIcono, MaximoMovimientos, ImagenPieza, FEN, Situacion
FROM Chess_LECLeccion ORDER BY InternalId;
'@

$target = [System.Data.SqlClient.SqlConnection]::new($targetConnectionString)
try {
    $target.Open(); $now = [DateTimeOffset]::UtcNow
    $query = $target.CreateCommand(); $query.CommandText = 'SELECT Id, Code FROM learning.LessonCategories;'
    $reader = $query.ExecuteReader(); $categoryIds = @{}
    while ($reader.Read()) { $categoryIds[[string] $reader['Code']] = [Guid] $reader['Id'] }; $reader.Close()

    $media = [System.Collections.Generic.List[object]]::new()
    $transaction = $target.BeginTransaction()
    try {
        foreach ($category in $categories.Rows) {
            $legacyId = [int] $category.InternalId; $code = "LEGACY-LEC-C-$legacyId"
            if ($categoryIds.ContainsKey($code)) { continue }
            $id = [Guid]::NewGuid(); $categoryIds[$code] = $id
            $sourceAudio = Join-Path $legacyUploads ("LECCategoria_Sonido_{0}" -f $legacyId)
            $extension = [IO.Path]::GetExtension((Text $category.Sonido 1000))
            $audioUrl = $null
            if ((Test-Path -LiteralPath $sourceAudio) -and -not [string]::IsNullOrWhiteSpace($extension)) {
                $fileName = "$code$extension"; $audioUrl = "/content/learning/category-audio/$fileName"
                $media.Add([pscustomobject]@{ Source=$sourceAudio; Destination=(Join-Path $audioOutput $fileName) })
            }
            $command = $target.CreateCommand(); $command.Transaction = $transaction; $command.CommandText = @'
INSERT INTO learning.LessonCategories (Id, IconUrl, AudioUrl, SortOrder, Code, Name, Description, Status, CreatedAtUtc, UpdatedAtUtc)
VALUES (@Id, NULL, @AudioUrl, @SortOrder, @Code, @Name, @Description, @Status, @CreatedAtUtc, @UpdatedAtUtc);
'@
            Add-Parameter $command '@Id' ([System.Data.SqlDbType]::UniqueIdentifier) $id | Out-Null; Add-Parameter $command '@AudioUrl' ([System.Data.SqlDbType]::NVarChar) $audioUrl | Out-Null
            Add-Parameter $command '@SortOrder' ([System.Data.SqlDbType]::Int) $legacyId | Out-Null; Add-Parameter $command '@Code' ([System.Data.SqlDbType]::NVarChar) $code | Out-Null
            Add-Parameter $command '@Name' ([System.Data.SqlDbType]::NVarChar) (Text $category.Nombre 160) | Out-Null; Add-Parameter $command '@Description' ([System.Data.SqlDbType]::NVarChar) (Text $category.Descripcion 2000) | Out-Null
            $status = if ($category.Situacion -eq -1038 -or $category.Situacion -is [System.DBNull]) { 'Active' } else { 'Archived' }; Add-Parameter $command '@Status' ([System.Data.SqlDbType]::NVarChar) $status | Out-Null
            Add-Parameter $command '@CreatedAtUtc' ([System.Data.SqlDbType]::DateTimeOffset) $now | Out-Null; Add-Parameter $command '@UpdatedAtUtc' ([System.Data.SqlDbType]::DateTimeOffset) $now | Out-Null; [void] $command.ExecuteNonQuery()
        }
        $transaction.Commit()
    } catch { $transaction.Rollback(); throw }

    $query = $target.CreateCommand(); $query.CommandText = 'SELECT Id, Code FROM learning.LessonCategories;'; $reader = $query.ExecuteReader()
    while ($reader.Read()) { $categoryIds[[string] $reader['Code']] = [Guid] $reader['Id'] }; $reader.Close()
    $query = $target.CreateCommand(); $query.CommandText = 'SELECT Code FROM learning.Lessons;'; $reader = $query.ExecuteReader(); $existing = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
    while ($reader.Read()) { [void] $existing.Add([string] $reader['Code']) }; $reader.Close()

    $imported = 0; $skipped = 0; $transaction = $target.BeginTransaction()
    try {
        foreach ($lesson in $lessons.Rows) {
            $legacyId = [int] $lesson.InternalId; $code = "LEGACY-LEC-L-$legacyId"; if ($existing.Contains($code)) { continue }
            if ($lesson.LECCategoria -is [System.DBNull]) { $skipped++; continue }; $categoryCode = "LEGACY-LEC-C-$([int] $lesson.LECCategoria)"
            if (-not $categoryIds.ContainsKey($categoryCode)) { $skipped++; continue }; $fen = FirstFen $lesson.FEN $legacyId
            if ([string]::IsNullOrWhiteSpace($fen)) { $skipped++; continue }
            $maximumMoves = if ($lesson.MaximoMovimientos -is [System.DBNull] -or [int] $lesson.MaximoMovimientos -lt 1) { 1 } else { [int] $lesson.MaximoMovimientos }
            $command = $target.CreateCommand(); $command.Transaction = $transaction; $command.CommandText = @'
INSERT INTO learning.Lessons (Id, CategoryId, MaximumMoves, Fen, Code, Name, Description, Status, CreatedAtUtc, UpdatedAtUtc)
VALUES (@Id, @CategoryId, @MaximumMoves, @Fen, @Code, @Name, @Description, @Status, @CreatedAtUtc, @UpdatedAtUtc);
'@
            Add-Parameter $command '@Id' ([System.Data.SqlDbType]::UniqueIdentifier) ([Guid]::NewGuid()) | Out-Null; Add-Parameter $command '@CategoryId' ([System.Data.SqlDbType]::UniqueIdentifier) $categoryIds[$categoryCode] | Out-Null
            Add-Parameter $command '@MaximumMoves' ([System.Data.SqlDbType]::Int) $maximumMoves | Out-Null; Add-Parameter $command '@Fen' ([System.Data.SqlDbType]::NVarChar) $fen | Out-Null
            Add-Parameter $command '@Code' ([System.Data.SqlDbType]::NVarChar) $code | Out-Null; Add-Parameter $command '@Name' ([System.Data.SqlDbType]::NVarChar) (Text $lesson.Nombre 160) | Out-Null; Add-Parameter $command '@Description' ([System.Data.SqlDbType]::NVarChar) (Text $lesson.Descripcion 2000) | Out-Null
            $status = if ($lesson.Situacion -eq -1038) { 'Active' } else { 'Archived' }; Add-Parameter $command '@Status' ([System.Data.SqlDbType]::NVarChar) $status | Out-Null
            Add-Parameter $command '@CreatedAtUtc' ([System.Data.SqlDbType]::DateTimeOffset) $now | Out-Null; Add-Parameter $command '@UpdatedAtUtc' ([System.Data.SqlDbType]::DateTimeOffset) $now | Out-Null; [void] $command.ExecuteNonQuery(); $imported++
        }
        $transaction.Commit()
    } catch { $transaction.Rollback(); throw }

    if ($media.Count) { New-Item -ItemType Directory -Force -Path $audioOutput | Out-Null; foreach ($file in $media) { if (-not (Test-Path -LiteralPath $file.Destination)) { Copy-Item -LiteralPath $file.Source -Destination $file.Destination } } }
    [pscustomobject]@{ CategoriesRead=$categories.Rows.Count; LessonsRead=$lessons.Rows.Count; LessonsImported=$imported; LessonsSkipped=$skipped; AudioFilesCopied=$media.Count }
}
finally { $target.Dispose() }
