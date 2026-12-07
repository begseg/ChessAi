[CmdletBinding()]
param(
    [string]$ConnectionString,
    [string]$BackupDirectory = (Join-Path ([Environment]::GetFolderPath([Environment+SpecialFolder]::CommonDocuments)) 'ChessFaceBackupSmoke'),
    [switch]$PreflightOnly,
    [switch]$RunRecoveryDrill
)

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$sourceDatabase = 'chess_local'
$restoreDatabase = "chess_local_restore_smoke_$([Guid]::NewGuid().ToString('N'))"
$backupPath = $null
$restoreCreated = $false

function Invoke-DatabaseNonQuery([System.Data.SqlClient.SqlConnection]$connection, [string]$sql, [hashtable]$parameters = @{}) {
    $command = $connection.CreateCommand()
    try {
        $command.CommandTimeout = 180
        $command.CommandText = $sql
        foreach ($entry in $parameters.GetEnumerator()) { [void]$command.Parameters.AddWithValue($entry.Key, $entry.Value) }
        [void]$command.ExecuteNonQuery()
    }
    finally { $command.Dispose() }
}

function Invoke-DatabaseScalar([System.Data.SqlClient.SqlConnection]$connection, [string]$sql, [hashtable]$parameters = @{}) {
    $command = $connection.CreateCommand()
    try {
        $command.CommandTimeout = 180
        $command.CommandText = $sql
        foreach ($entry in $parameters.GetEnumerator()) { [void]$command.Parameters.AddWithValue($entry.Key, $entry.Value) }
        return $command.ExecuteScalar()
    }
    finally { $command.Dispose() }
}

function Get-DatabaseTable([System.Data.SqlClient.SqlConnection]$connection, [string]$sql, [hashtable]$parameters = @{}) {
    $command = $connection.CreateCommand()
    try {
        $command.CommandTimeout = 180
        $command.CommandText = $sql
        foreach ($entry in $parameters.GetEnumerator()) { [void]$command.Parameters.AddWithValue($entry.Key, $entry.Value) }
        $reader = $command.ExecuteReader()
        try {
            $table = [System.Data.DataTable]::new()
            $table.Load($reader)
            return $table
        }
        finally { $reader.Dispose() }
    }
    finally { $command.Dispose() }
}

function Quote-SqlIdentifier([string]$name) {
    if ([string]::IsNullOrWhiteSpace($name) -or $name -notmatch '^[A-Za-z0-9_]+$') { throw 'El nombre SQL temporal no es seguro.' }
    return "[$name]"
}

function Quote-SqlLiteral([string]$value) {
    return "N'$($value.Replace("'", "''"))'"
}

if ([string]::IsNullOrWhiteSpace($ConnectionString)) {
    $secretLine = @(dotnet user-secrets list --project (Join-Path $projectRoot 'server/Chess.Api') 2>$null) |
        Where-Object { $_ -match '^ConnectionStrings:ChessDatabase\s*=\s*' } |
        Select-Object -First 1
    if ([string]::IsNullOrWhiteSpace($secretLine)) { throw 'No se encontró la conexión local de chess_local en user-secrets.' }
    $ConnectionString = $secretLine -replace '^ConnectionStrings:ChessDatabase\s*=\s*', ''
}

if ($PreflightOnly -and $RunRecoveryDrill) { throw 'Use solamente uno de los modos: PreflightOnly o RunRecoveryDrill.' }

$builder = [System.Data.SqlClient.SqlConnectionStringBuilder]::new($ConnectionString)
if ($builder.InitialCatalog -ne $sourceDatabase) { throw 'Este smoke solo admite la base local chess_local.' }
$BackupDirectory = [System.IO.Path]::GetFullPath($BackupDirectory)
if ([System.IO.Path]::GetPathRoot($BackupDirectory).TrimEnd('\') -eq $BackupDirectory.TrimEnd('\')) { throw 'El directorio de backup temporal no puede ser una raíz.' }

$connection = [System.Data.SqlClient.SqlConnection]::new($builder.ConnectionString)
$connection.Open()

try {
    $dataDirectory = [string](Invoke-DatabaseScalar $connection "SELECT CONVERT(nvarchar(4000), SERVERPROPERTY('InstanceDefaultDataPath'))")
    $logDirectory = [string](Invoke-DatabaseScalar $connection "SELECT CONVERT(nvarchar(4000), SERVERPROPERTY('InstanceDefaultLogPath'))")
    if ([string]::IsNullOrWhiteSpace($dataDirectory) -or [string]::IsNullOrWhiteSpace($logDirectory)) { throw 'SQL Server no expone directorios predeterminados de datos y log para el smoke local.' }

    $backupPath = Join-Path $BackupDirectory "$restoreDatabase.bak"
    $quotedSource = Quote-SqlIdentifier $sourceDatabase
    $quotedRestore = Quote-SqlIdentifier $restoreDatabase
    $canRestore = [int](Invoke-DatabaseScalar $connection "SELECT ISNULL(HAS_PERMS_BY_NAME(NULL, NULL, 'CREATE ANY DATABASE'), 0)")
    if ($PreflightOnly) {
        [pscustomobject][ordered]@{
            scope = 'chess_local backup/restore smoke preflight'
            sourceDatabase = $sourceDatabase
            createAnyDatabase = ($canRestore -eq 1)
            restoreSmokeReady = ($canRestore -eq 1)
            legacyAccessed = $false
            writesPerformed = $false
        } | ConvertTo-Json -Compress
        return
    }
    if (-not $RunRecoveryDrill) {
        [pscustomobject][ordered]@{
            scope = 'chess_local backup/restore smoke'
            recoveryDrillExecuted = $false
            reason = 'Se requiere -RunRecoveryDrill para crear backup y restauración temporal.'
            legacyAccessed = $false
            writesPerformed = $false
        } | ConvertTo-Json -Compress
        return
    }
    if ($canRestore -ne 1) { throw 'La cuenta local no tiene CREATE ANY DATABASE; el smoke no genera backup porque no puede completar y limpiar la restauración temporal.' }

    New-Item -ItemType Directory -Force -Path $BackupDirectory | Out-Null
    $quotedBackup = Quote-SqlLiteral $backupPath

    Invoke-DatabaseNonQuery $connection "BACKUP DATABASE $quotedSource TO DISK = $quotedBackup WITH COPY_ONLY, CHECKSUM, INIT"
    Invoke-DatabaseNonQuery $connection "RESTORE VERIFYONLY FROM DISK = $quotedBackup WITH CHECKSUM"
    $files = Get-DatabaseTable $connection "RESTORE FILELISTONLY FROM DISK = $quotedBackup"
    if ($files.Rows.Count -lt 2) { throw 'El backup no contiene los archivos de datos y log esperados.' }

    $moves = [System.Collections.Generic.List[string]]::new()
    $dataIndex = 0
    $logIndex = 0
    foreach ($file in $files.Rows) {
        $logicalName = [string]$file['LogicalName']
        $type = [string]$file['Type']
        if ($type -eq 'D') { $dataIndex++; $target = Join-Path $dataDirectory "$restoreDatabase-data-$dataIndex$(if ($dataIndex -eq 1) { '.mdf' } else { '.ndf' })" }
        elseif ($type -eq 'L') { $logIndex++; $target = Join-Path $logDirectory "$restoreDatabase-log-$logIndex.ldf" }
        else { throw 'El backup contiene un tipo de archivo SQL no admitido por el smoke.' }
        $moves.Add("MOVE $(Quote-SqlLiteral $logicalName) TO $(Quote-SqlLiteral $target)")
    }
    if ($dataIndex -eq 0 -or $logIndex -eq 0) { throw 'El backup no contiene al menos un archivo de datos y uno de log.' }

    Invoke-DatabaseNonQuery $connection "RESTORE DATABASE $quotedRestore FROM DISK = $quotedBackup WITH $($moves -join ', '), RECOVERY, CHECKSUM"
    $restoreCreated = $true

    $restoreBuilder = [System.Data.SqlClient.SqlConnectionStringBuilder]::new($builder.ConnectionString)
    $restoreBuilder.InitialCatalog = $restoreDatabase
    $restoreConnection = [System.Data.SqlClient.SqlConnection]::new($restoreBuilder.ConnectionString)
    try {
        $restoreConnection.Open()
        $migrationCount = [int](Invoke-DatabaseScalar $restoreConnection "SELECT COUNT(*) FROM [__EFMigrationsHistory]")
        if ($migrationCount -lt 1) { throw 'La base restaurada no contiene el historial EF esperado.' }
        Write-Output "Backup/restore local comprobado; migraciones EF recuperadas: $migrationCount."
    }
    finally { $restoreConnection.Dispose() }
}
finally {
    if ($restoreCreated) {
        $quotedRestore = Quote-SqlIdentifier $restoreDatabase
        Invoke-DatabaseNonQuery $connection "IF DB_ID(N'$restoreDatabase') IS NOT NULL BEGIN ALTER DATABASE $quotedRestore SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE $quotedRestore; END"
    }
    if (-not [string]::IsNullOrWhiteSpace($backupPath)) {
        if ((Split-Path -Parent $backupPath) -ne $BackupDirectory) { throw 'La ruta de backup temporal salió del directorio aprobado.' }
        Remove-Item -LiteralPath $backupPath -Force -ErrorAction SilentlyContinue
        if (Test-Path -LiteralPath $backupPath) { throw 'No se pudo borrar el artefacto temporal del backup local.' }
    }
    $connection.Dispose()
}
