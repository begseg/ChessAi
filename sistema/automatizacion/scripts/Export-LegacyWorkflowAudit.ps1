[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidateScript({ Test-Path -LiteralPath $_ -PathType Leaf })]
    [string]$LegacyWebConfigPath,

    [Parameter(Mandatory)]
    [string]$ConnectionName,

    [Parameter(Mandatory)]
    [string]$OutputPath
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# The legacy module body is only processed in memory. The output contains hashes and
# extracted metadata, never SQL definitions, business rows, passwords or tokens.
function Get-WorkflowRecords([System.Data.SqlClient.SqlConnection]$Connection) {
    $command = $Connection.CreateCommand()
    $command.CommandText = @'
SELECT s.name AS schemaName, o.name AS routineName, o.type_desc AS routineKind, m.definition
FROM sys.sql_modules AS m
INNER JOIN sys.objects AS o ON o.object_id = m.object_id
INNER JOIN sys.schemas AS s ON s.schema_id = o.schema_id
WHERE o.is_ms_shipped = 0 AND o.type IN ('P', 'TR')
ORDER BY o.type_desc, s.name, o.name;
'@
    $reader = $command.ExecuteReader()
    try {
        while ($reader.Read()) {
            [PSCustomObject]@{
                schemaName = $reader.GetString(0)
                routineName = $reader.GetString(1)
                routineKind = $reader.GetString(2)
                definition = $reader.GetString(3)
            }
        }
    }
    finally {
        $reader.Dispose()
        $command.Dispose()
    }
}

function Get-UniqueMatches([string]$Text, [string]$Pattern, [scriptblock]$Map) {
    @([regex]::Matches($Text, $Pattern, [System.Text.RegularExpressions.RegexOptions]::IgnoreCase) |
        ForEach-Object { & $Map $_ } |
        Where-Object { -not [string]::IsNullOrWhiteSpace($_) } |
        Sort-Object -Unique)
}

[xml]$config = Get-Content -LiteralPath $LegacyWebConfigPath -Raw
$entry = @($config.configuration.connectionStrings.add | Where-Object { $_.name -eq $ConnectionName })
if ($entry.Count -ne 1) { throw 'The requested legacy connection name was not found exactly once.' }

$builder = [System.Data.SqlClient.SqlConnectionStringBuilder]::new($entry[0].connectionString)
$builder['Application Name'] = 'ChessAI Legacy Workflow Audit (read-only)'
$builder['Connect Timeout'] = 15
$connection = [System.Data.SqlClient.SqlConnection]::new($builder.ConnectionString)
$connection.Open()

try {
    $workflows = foreach ($routine in Get-WorkflowRecords $connection) {
        $definition = $routine.definition
        $definitionHash = [System.Security.Cryptography.SHA256]::HashData([System.Text.Encoding]::UTF8.GetBytes($definition))
        $tableReferences = Get-UniqueMatches $definition '\bChess_([A-Za-z0-9_]+)\b' { param($match) "Chess_$($match.Groups[1].Value)" }
        $calledRoutines = Get-UniqueMatches $definition '\bEXEC(?:UTE)?\s+(?:\[?[A-Za-z0-9_]+\]?\.)?\[?([A-Za-z0-9_]+)\]?' { param($match) $match.Groups[1].Value }
        [PSCustomObject][ordered]@{
            schemaName = $routine.schemaName
            routineName = $routine.routineName
            routineKind = $routine.routineKind
            definitionSha256 = ([System.BitConverter]::ToString($definitionHash)).Replace('-', '').ToLowerInvariant()
            operations = [ordered]@{
                insert = [regex]::Matches($definition, '\bINSERT\b', 'IgnoreCase').Count
                update = [regex]::Matches($definition, '\bUPDATE\b', 'IgnoreCase').Count
                delete = [regex]::Matches($definition, '\bDELETE\b', 'IgnoreCase').Count
                merge = [regex]::Matches($definition, '\bMERGE\b', 'IgnoreCase').Count
                execute = [regex]::Matches($definition, '\bEXEC(?:UTE)?\b', 'IgnoreCase').Count
            }
            referencedTables = $tableReferences
            calledRoutines = $calledRoutines
        }
    }

    $manifest = [ordered]@{
        schemaVersion = 1
        generatedAtUtc = [DateTime]::UtcNow.ToString('O')
        accessMode = 'read-only'
        purpose = 'Workflow metadata extracted from legacy routine bodies; source bodies are not emitted.'
        counts = [ordered]@{
            routines = @($workflows).Count
            storedProcedures = @($workflows | Where-Object routineKind -eq 'SQL_STORED_PROCEDURE').Count
            triggers = @($workflows | Where-Object routineKind -eq 'SQL_TRIGGER').Count
        }
        routines = @($workflows)
    }

    $outputDirectory = Split-Path -Parent $OutputPath
    if ($outputDirectory) { [System.IO.Directory]::CreateDirectory($outputDirectory) | Out-Null }
    $manifest | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $OutputPath -Encoding utf8NoBOM
    Write-Output "Workflow audit written to $OutputPath"
}
finally {
    $connection.Dispose()
}
