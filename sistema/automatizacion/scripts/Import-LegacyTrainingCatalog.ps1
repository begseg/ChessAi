[CmdletBinding()]
param(
    [ValidateRange(1, 5000)]
    [int] $BatchSize = 500,
    [string] $SourceConfigPath = 'D:\EVOLVER\chess.desa.evolverapps.com\Web.config',
    [string] $SourceUploadsPath = 'D:\EVOLVER\chess.desa.evolverapps.com\Files\Uploads',
    [string] $TargetConnectionString = 'Server=localhost;Database=chess_local;Integrated Security=True;TrustServerCertificate=True;',
    [string] $PgnOutputDirectory = 'D:\EVOLVER\ChessAI\sistema\datos\entrenamiento\pgn',
    [string] $NodeExecutable = 'node',
    [switch] $SkipPgnOutput,
    [switch] $WhatIf
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# The legacy source and its database are opened strictly for read operations.
$legacyConfig = $SourceConfigPath
$legacyUploads = $SourceUploadsPath
$parser = Join-Path $PSScriptRoot 'parse-legacy-training-pgn.cjs'
$targetConnectionString = $TargetConnectionString
$localPgnDirectory = $PgnOutputDirectory

if (-not (Test-Path -LiteralPath $legacyConfig) -or -not (Test-Path -LiteralPath $legacyUploads)) {
    throw 'The read-only legacy source is not available at the expected local path.'
}
if (-not (Test-Path -LiteralPath $parser)) { throw 'The PGN parser script is missing.' }

function Read-LegacyRows {
    param([string] $Query)
    $config = [xml](Get-Content -LiteralPath $legacyConfig -Raw)
    $connectionString = $config.configuration.connectionStrings.add |
        Where-Object { $_.connectionString -match '(?i)(data source|server)=' } |
        Select-Object -First 1 -ExpandProperty connectionString
    if ([string]::IsNullOrWhiteSpace($connectionString)) { throw 'No legacy SQL connection is configured.' }

    $connection = [System.Data.SqlClient.SqlConnection]::new($connectionString)
    try {
        $connection.Open()
        $command = $connection.CreateCommand()
        $command.CommandText = $Query
        $reader = $command.ExecuteReader()
        $table = [System.Data.DataTable]::new()
        $table.Load($reader)
        Write-Output -NoEnumerate $table
    }
    finally { $connection.Dispose() }
}

function Limit([object] $value, [int] $maximum) {
    if ($null -eq $value -or $value -is [System.DBNull]) { return '' }
    $text = ([string] $value).Trim()
    if ($text.Length -gt $maximum) { return $text.Substring(0, $maximum) }
    return $text
}

function Add-Parameter([System.Data.SqlClient.SqlCommand] $Command, [string] $Name, [System.Data.SqlDbType] $Type, [object] $Value) {
    $parameter = $Command.Parameters.Add($Name, $Type)
    $parameter.Value = if ($null -eq $Value) { [System.DBNull]::Value } else { $Value }
    return $parameter
}

$topics = Read-LegacyRows @'
SELECT InternalId, Codigo, Nombre, Descripcion, Situacion
FROM Chess_EJETema
ORDER BY InternalId;
'@
$exercises = Read-LegacyRows @'
SELECT InternalId, Codigo, Nombre, Descripcion, Orden, ArchivoPGN, MovimientoInicial,
       MovimientoFinal, Modo, Tema, Pista, Situacion
FROM Chess_EJEEjercicio
ORDER BY InternalId;
'@
Write-Host ("Legacy rows read: {0} topics, {1} exercises." -f $topics.Rows.Count, $exercises.Rows.Count)

$stagingRoot = Join-Path ([System.IO.Path]::GetTempPath()) ("chessface-training-import-" + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $stagingRoot | Out-Null
try {
    $parserInput = Join-Path $stagingRoot 'source.json'
    $parserOutput = Join-Path $stagingRoot 'parsed.json'
    $parserSource = foreach ($exercise in $exercises.Rows) {
        $id = [int] $exercise.InternalId
        [pscustomobject]@{
            id = $id
            path = Join-Path $legacyUploads ("EJEEjercicio_ArchivoPGN_{0}" -f $id)
        }
    }
    $parserSource | ConvertTo-Json -Depth 3 -Compress | Set-Content -LiteralPath $parserInput -Encoding utf8NoBOM
    & $NodeExecutable $parser $parserInput $parserOutput
    $parserExitCode = if (Test-Path Variable:LASTEXITCODE) { $LASTEXITCODE } else { 0 }
    if ($parserExitCode -ne 0 -or -not (Test-Path -LiteralPath $parserOutput)) { throw 'The local PGN parser failed.' }
    $parseResult = Get-Content -LiteralPath $parserOutput -Raw | ConvertFrom-Json -Depth 8
    $parsedById = @{}
    foreach ($parsed in $parseResult.parsed) { $parsedById[[int] $parsed.id] = $parsed }
    Write-Host ("PGN files parsed: {0}; rejected: {1}." -f $parsedById.Count, @($parseResult.rejected).Count)

    $target = [System.Data.SqlClient.SqlConnection]::new($targetConnectionString)
    try {
        Write-Host 'Opening writable target connection.'
        $target.Open()
        Write-Host ("Connected to target database {0}." -f $target.Database)
        $targetCommand = $target.CreateCommand()
        $targetCommand.CommandText = 'SELECT Id, Code FROM training.PuzzleTopics;'
        $targetReader = $targetCommand.ExecuteReader()
        $existingTopics = @{}
        while ($targetReader.Read()) { $existingTopics[[string] $targetReader['Code']] = [Guid] $targetReader['Id'] }
        $targetReader.Close()
        Write-Host ("Existing target topics: {0}." -f $existingTopics.Count)

        $topicIds = @{}
        $now = [DateTimeOffset]::UtcNow
        $topicTransaction = $target.BeginTransaction()
        try {
            foreach ($topic in $topics.Rows) {
                $legacyId = [int] $topic.InternalId
                $code = "LEGACY-EJE-T-$legacyId"
                if ($existingTopics.ContainsKey($code)) { $topicIds[$legacyId] = $existingTopics[$code]; continue }
                $topicId = [Guid]::NewGuid()
                $topicIds[$legacyId] = $topicId
                if ($WhatIf) { continue }
                $command = $target.CreateCommand(); $command.Transaction = $topicTransaction
                $command.CommandText = @'
INSERT INTO training.PuzzleTopics (Id, Code, Name, Description, Status, CreatedAtUtc, UpdatedAtUtc, SortOrder, IconUrl)
VALUES (@Id, @Code, @Name, @Description, @Status, @CreatedAtUtc, @UpdatedAtUtc, @SortOrder, NULL);
'@
                Add-Parameter $command '@Id' ([System.Data.SqlDbType]::UniqueIdentifier) $topicId | Out-Null
                Add-Parameter $command '@Code' ([System.Data.SqlDbType]::NVarChar) $code | Out-Null
                Add-Parameter $command '@Name' ([System.Data.SqlDbType]::NVarChar) (Limit $topic.Nombre 160) | Out-Null
                Add-Parameter $command '@Description' ([System.Data.SqlDbType]::NVarChar) (Limit $topic.Descripcion 2000) | Out-Null
                $status = if ($topic.Situacion -eq -1038 -or $topic.Situacion -is [System.DBNull]) { 'Active' } else { 'Archived' }
                Add-Parameter $command '@Status' ([System.Data.SqlDbType]::NVarChar) $status | Out-Null
                Add-Parameter $command '@CreatedAtUtc' ([System.Data.SqlDbType]::DateTimeOffset) $now | Out-Null
                Add-Parameter $command '@UpdatedAtUtc' ([System.Data.SqlDbType]::DateTimeOffset) $now | Out-Null
                Add-Parameter $command '@SortOrder' ([System.Data.SqlDbType]::Int) $legacyId | Out-Null
                [void] $command.ExecuteNonQuery()
            }
            if ($WhatIf) { $topicTransaction.Rollback() } else { $topicTransaction.Commit() }
            Write-Host ("Puzzle topics {0}." -f $(if ($WhatIf) { 'validated without changes' } else { 'imported' }))
        }
        catch { $topicTransaction.Rollback(); throw }

        if ($WhatIf) {
            [pscustomobject]@{ TopicsAvailable = $topics.Rows.Count; ExercisesAvailable = $exercises.Rows.Count; ParsedExercises = $parsedById.Count; RejectedExercises = @($parseResult.rejected).Count; Imported = $false }
            return
        }

        $targetCommand = $target.CreateCommand(); $targetCommand.CommandText = 'SELECT Id, Code FROM training.PuzzleTopics;'
        $targetReader = $targetCommand.ExecuteReader()
        while ($targetReader.Read()) { $existingTopics[[string] $targetReader['Code']] = [Guid] $targetReader['Id'] }
        $targetReader.Close()
        foreach ($topic in $topics.Rows) { $topicIds[[int] $topic.InternalId] = $existingTopics["LEGACY-EJE-T-$([int] $topic.InternalId)"] }

        $targetCommand = $target.CreateCommand(); $targetCommand.CommandText = 'SELECT Code FROM training.Puzzles;'
        $targetReader = $targetCommand.ExecuteReader(); $existingPuzzles = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::OrdinalIgnoreCase)
        while ($targetReader.Read()) { [void] $existingPuzzles.Add([string] $targetReader['Code']) }
        $targetReader.Close()
        Write-Host ("Existing target exercises: {0}." -f $existingPuzzles.Count)

        $imported = 0; $skippedExisting = 0; $skippedInvalid = 0
        $filesToCopy = [System.Collections.Generic.List[object]]::new()
        $bulkRows = [System.Data.DataTable]::new()
        foreach ($column in @(
            @{ Name='Id'; Type=[Guid] }, @{ Name='TopicId'; Type=[Guid] }, @{ Name='SortOrder'; Type=[int] },
            @{ Name='Pgn'; Type=[string] }, @{ Name='InitialMove'; Type=[string] }, @{ Name='FinalMove'; Type=[string] },
            @{ Name='Mode'; Type=[string] }, @{ Name='Hint'; Type=[string] }, @{ Name='Code'; Type=[string] },
            @{ Name='Name'; Type=[string] }, @{ Name='Description'; Type=[string] }, @{ Name='Status'; Type=[string] },
            @{ Name='CreatedAtUtc'; Type=[DateTimeOffset] }, @{ Name='UpdatedAtUtc'; Type=[DateTimeOffset] },
            @{ Name='Fen'; Type=[string] }, @{ Name='SolutionMoves'; Type=[string] },
            @{ Name='MaximumAttempts'; Type=[int] }, @{ Name='Difficulty'; Type=[string] }
        )) { [void] $bulkRows.Columns.Add($column.Name, $column.Type) }

        try {
            foreach ($exercise in $exercises.Rows) {
                $legacyId = [int] $exercise.InternalId
                $code = "LEGACY-EJE-P-$legacyId"
                if ($existingPuzzles.Contains($code)) { $skippedExisting++; continue }
                if ($exercise.Tema -is [System.DBNull] -or -not $parsedById.ContainsKey($legacyId)) { $skippedInvalid++; continue }
                $legacyTopicId = [int] $exercise.Tema
                if (-not $topicIds.ContainsKey($legacyTopicId)) { $skippedInvalid++; continue }
                $parsed = $parsedById[$legacyId]
                $difficulty = switch ([int] $exercise.Modo) { -1042 { 'Easy' } -1044 { 'Hard' } default { 'Normal' } }
                $status = if ($exercise.Situacion -eq -1038) { 'Active' } else { 'Archived' }
                $initialMove = Limit $exercise.MovimientoInicial 50
                if ([string]::IsNullOrWhiteSpace($initialMove)) { $initialMove = Limit $parsed.firstSan 50 }
                $finalMove = Limit $exercise.MovimientoFinal 50
                if ([string]::IsNullOrWhiteSpace($finalMove)) { $finalMove = Limit $parsed.lastSan 50 }
                $sortOrder = if ($exercise.Orden -is [System.DBNull] -or [int] $exercise.Orden -lt 0) { $legacyId } else { [int] $exercise.Orden }

                $row = $bulkRows.NewRow()
                $row['Id'] = [Guid]::NewGuid(); $row['TopicId'] = $topicIds[$legacyTopicId]; $row['SortOrder'] = $sortOrder
                $row['Pgn'] = [string] $parsed.pgn; $row['InitialMove'] = $initialMove; $row['FinalMove'] = $finalMove
                $row['Mode'] = 'Normal'; $row['Hint'] = Limit $exercise.Pista 2000; $row['Code'] = $code
                $row['Name'] = Limit $exercise.Nombre 160; $row['Description'] = Limit $exercise.Descripcion 2000; $row['Status'] = $status
                $row['CreatedAtUtc'] = $now; $row['UpdatedAtUtc'] = $now; $row['Fen'] = [string] $parsed.fen
                $row['SolutionMoves'] = [string] $parsed.solutionMoves; $row['MaximumAttempts'] = 3; $row['Difficulty'] = $difficulty
                $bulkRows.Rows.Add($row); $imported++
                if (-not $SkipPgnOutput) {
                    $filesToCopy.Add([pscustomobject]@{ Source = Join-Path $legacyUploads ("EJEEjercicio_ArchivoPGN_{0}" -f $legacyId); Destination = Join-Path $localPgnDirectory ($code + '.pgn') })
                }
            }

            if ($bulkRows.Rows.Count -gt 0) {
                $transaction = $target.BeginTransaction()
                try {
                    $options = [System.Data.SqlClient.SqlBulkCopyOptions]::CheckConstraints -bor [System.Data.SqlClient.SqlBulkCopyOptions]::KeepNulls
                    $bulk = [System.Data.SqlClient.SqlBulkCopy]::new($target, $options, $transaction)
                    try {
                        $bulk.DestinationTableName = 'training.Puzzles'; $bulk.BatchSize = $BatchSize; $bulk.BulkCopyTimeout = 0
                        foreach ($column in $bulkRows.Columns) { [void] $bulk.ColumnMappings.Add($column.ColumnName, $column.ColumnName) }
                        $bulk.WriteToServer($bulkRows)
                        $transaction.Commit()
                    }
                    finally { $bulk.Dispose() }
                }
                catch { try { if ($null -ne $transaction.Connection) { $transaction.Rollback() } } catch { }; throw }
                finally { $transaction.Dispose() }
            }
        }
        catch {
            throw
        }

        if ($filesToCopy.Count -gt 0) {
            New-Item -ItemType Directory -Force -Path $localPgnDirectory | Out-Null
            foreach ($file in $filesToCopy) {
                if (-not (Test-Path -LiteralPath $file.Destination)) { Copy-Item -LiteralPath $file.Source -Destination $file.Destination }
            }
        }
        [pscustomobject]@{ TopicsRead = $topics.Rows.Count; ExercisesRead = $exercises.Rows.Count; ExercisesImported = $imported; ExistingExercisesSkipped = $skippedExisting; RejectedExercises = $skippedInvalid; LocalPgnFilesCopied = $filesToCopy.Count; Imported = $true }
    }
    finally { $target.Dispose() }
}
catch {
    Write-Host ("Import failed: " + $_.Exception.Message)
    throw
}
finally {
    Remove-Item -LiteralPath $stagingRoot -Recurse -Force -ErrorAction SilentlyContinue
}
