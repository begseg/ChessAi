[CmdletBinding()]
param([switch]$Apply)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$expectedDatabase = 'javierd2_chessai_desa'
$connectionString = $env:CHESSAI_DEV_DB_CONNECTION
if ([string]::IsNullOrWhiteSpace($connectionString)) { throw 'Set CHESSAI_DEV_DB_CONNECTION before validating DEV migrations.' }

$connection = [System.Data.SqlClient.SqlConnection]::new($connectionString)
$connection.Open()
try {
    $command = $connection.CreateCommand(); $command.CommandText = 'SELECT DB_NAME();'
    $database = [string]$command.ExecuteScalar()
    if ($database -ne $expectedDatabase) { throw "Refusing migration: expected $expectedDatabase, received $database." }
} finally { $connection.Dispose() }

$root = Split-Path -Parent $PSScriptRoot
$arguments = @('tool','run','dotnet-ef','database','update','--configuration','Release','--project','server/Chess.Infrastructure','--startup-project','server/Chess.Api','--connection',$connectionString)
if (-not $Apply) {
    Write-Output 'DEV database validated. No migration was applied. Re-run with -Apply only after backup approval.'
    exit 0
}
& dotnet @arguments
if ($LASTEXITCODE -ne 0) { throw 'DEV migration failed.' }
Write-Output 'DEV database migrations applied.'
