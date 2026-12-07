[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidateScript({ Test-Path -LiteralPath $_ -PathType Leaf })]
    [string]$LegacyWebConfigPath,

    [Parameter(Mandatory)]
    [string]$ConnectionName,

    [Parameter(Mandatory)]
    [string]$OutputPath,

    [Parameter(Mandatory)]
    [ValidateScript({ Test-Path -LiteralPath $_ -PathType Container })]
    [string]$LegacyTablesPath
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# Read-only schema exporter. It deliberately collects metadata only: no table data,
# no module bodies and no connection-string values are emitted to the output.
function Invoke-MetadataQuery([System.Data.SqlClient.SqlConnection]$Connection, [string]$Sql) {
    $command = $Connection.CreateCommand()
    $command.CommandText = $Sql
    $command.CommandTimeout = 30
    $reader = $command.ExecuteReader()
    try {
        $records = [System.Collections.Generic.List[object]]::new()
        while ($reader.Read()) {
            $record = [ordered]@{}
            for ($index = 0; $index -lt $reader.FieldCount; $index++) {
                $value = $reader.GetValue($index)
                $record[$reader.GetName($index)] = if ($value -is [System.DBNull]) { $null } else { $value }
            }
            $records.Add([PSCustomObject]$record)
        }
        return @($records)
    }
    finally {
        $reader.Dispose()
        $command.Dispose()
    }
}

[xml]$config = Get-Content -LiteralPath $LegacyWebConfigPath -Raw
$entry = @($config.configuration.connectionStrings.add | Where-Object { $_.name -eq $ConnectionName })
if ($entry.Count -ne 1) {
    throw "The requested legacy connection name was not found exactly once."
}

$builder = [System.Data.SqlClient.SqlConnectionStringBuilder]::new($entry[0].connectionString)
$builder['Application Name'] = 'ChessAI Legacy Schema Audit (read-only)'
$builder['Connect Timeout'] = 15
$connection = [System.Data.SqlClient.SqlConnection]::new($builder.ConnectionString)
$connection.Open()

try {
    $database = Invoke-MetadataQuery $connection @'
SELECT DB_NAME() AS databaseName, CAST(DATABASEPROPERTYEX(DB_NAME(), 'Version') AS nvarchar(128)) AS databaseVersion;
'@
    $tables = Invoke-MetadataQuery $connection @'
SELECT s.name AS schemaName, t.name AS tableName, t.object_id AS objectId
FROM sys.tables AS t
INNER JOIN sys.schemas AS s ON s.schema_id = t.schema_id
WHERE t.is_ms_shipped = 0
ORDER BY s.name, t.name;
'@
    $columns = Invoke-MetadataQuery $connection @'
SELECT s.name AS schemaName, t.name AS tableName, c.column_id AS ordinal, c.name AS columnName,
       ty.name AS dataType, c.max_length AS maxLength, c.precision, c.scale,
       c.is_nullable AS isNullable, c.is_identity AS isIdentity, c.is_computed AS isComputed,
       CAST(CASE WHEN dc.object_id IS NULL THEN 0 ELSE 1 END AS bit) AS hasDefault
FROM sys.columns AS c
INNER JOIN sys.tables AS t ON t.object_id = c.object_id
INNER JOIN sys.schemas AS s ON s.schema_id = t.schema_id
INNER JOIN sys.types AS ty ON ty.user_type_id = c.user_type_id
LEFT JOIN sys.default_constraints AS dc ON dc.parent_object_id = c.object_id AND dc.parent_column_id = c.column_id
WHERE t.is_ms_shipped = 0
ORDER BY s.name, t.name, c.column_id;
'@
    $primaryKeys = Invoke-MetadataQuery $connection @'
SELECT s.name AS schemaName, t.name AS tableName, kc.name AS constraintName,
       ic.key_ordinal AS ordinal, c.name AS columnName
FROM sys.key_constraints AS kc
INNER JOIN sys.tables AS t ON t.object_id = kc.parent_object_id
INNER JOIN sys.schemas AS s ON s.schema_id = t.schema_id
INNER JOIN sys.index_columns AS ic ON ic.object_id = t.object_id AND ic.index_id = kc.unique_index_id
INNER JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
WHERE kc.type = 'PK'
ORDER BY s.name, t.name, ic.key_ordinal;
'@
    $foreignKeys = Invoke-MetadataQuery $connection @'
SELECT ps.name AS parentSchema, pt.name AS parentTable, fk.name AS constraintName,
       fkc.constraint_column_id AS ordinal, pc.name AS parentColumn,
       rs.name AS referencedSchema, rt.name AS referencedTable, rc.name AS referencedColumn,
       fk.delete_referential_action_desc AS onDelete, fk.update_referential_action_desc AS onUpdate,
       fk.is_disabled AS isDisabled
FROM sys.foreign_keys AS fk
INNER JOIN sys.foreign_key_columns AS fkc ON fkc.constraint_object_id = fk.object_id
INNER JOIN sys.tables AS pt ON pt.object_id = fk.parent_object_id
INNER JOIN sys.schemas AS ps ON ps.schema_id = pt.schema_id
INNER JOIN sys.columns AS pc ON pc.object_id = pt.object_id AND pc.column_id = fkc.parent_column_id
INNER JOIN sys.tables AS rt ON rt.object_id = fk.referenced_object_id
INNER JOIN sys.schemas AS rs ON rs.schema_id = rt.schema_id
INNER JOIN sys.columns AS rc ON rc.object_id = rt.object_id AND rc.column_id = fkc.referenced_column_id
WHERE pt.is_ms_shipped = 0
ORDER BY ps.name, pt.name, fk.name, fkc.constraint_column_id;
'@
    $indexes = Invoke-MetadataQuery $connection @'
SELECT s.name AS schemaName, t.name AS tableName, i.name AS indexName, i.index_id AS indexId,
       i.type_desc AS indexType, i.is_unique AS isUnique, i.is_primary_key AS isPrimaryKey,
       i.has_filter AS hasFilter, ic.key_ordinal AS ordinal, c.name AS columnName,
       ic.is_included_column AS isIncludedColumn, ic.is_descending_key AS isDescending
FROM sys.indexes AS i
INNER JOIN sys.tables AS t ON t.object_id = i.object_id
INNER JOIN sys.schemas AS s ON s.schema_id = t.schema_id
INNER JOIN sys.index_columns AS ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
INNER JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
WHERE t.is_ms_shipped = 0 AND i.index_id > 0
ORDER BY s.name, t.name, i.index_id, ic.key_ordinal, ic.index_column_id;
'@
    $triggers = Invoke-MetadataQuery $connection @'
SELECT s.name AS schemaName, t.name AS tableName, tr.name AS triggerName,
       tr.is_instead_of_trigger AS isInsteadOf, tr.is_disabled AS isDisabled
FROM sys.triggers AS tr
INNER JOIN sys.tables AS t ON t.object_id = tr.parent_id
INNER JOIN sys.schemas AS s ON s.schema_id = t.schema_id
WHERE tr.parent_class_desc = 'OBJECT_OR_COLUMN' AND t.is_ms_shipped = 0
ORDER BY s.name, t.name, tr.name;
'@
    $storedProcedures = Invoke-MetadataQuery $connection @'
SELECT s.name AS schemaName, p.name AS procedureName, p.is_auto_executed AS isAutoExecuted
FROM sys.procedures AS p
INNER JOIN sys.schemas AS s ON s.schema_id = p.schema_id
WHERE p.is_ms_shipped = 0
ORDER BY s.name, p.name;
'@
    $permissionSummary = Invoke-MetadataQuery $connection @'
SELECT principal.type_desc AS principalType, permission.state_desc AS state,
       permission.permission_name AS permissionName, permission.class_desc AS scope,
       COUNT_BIG(*) AS assignmentCount
FROM sys.database_permissions AS permission
INNER JOIN sys.database_principals AS principal ON principal.principal_id = permission.grantee_principal_id
GROUP BY principal.type_desc, permission.state_desc, permission.permission_name, permission.class_desc
ORDER BY principal.type_desc, permission.class_desc, permission.permission_name, permission.state_desc;
'@
    $procedureDependencies = Invoke-MetadataQuery $connection @'
SELECT ss.name AS procedureSchema, p.name AS procedureName,
       ts.name AS tableSchema, t.name AS tableName
FROM sys.sql_expression_dependencies AS d
INNER JOIN sys.procedures AS p ON p.object_id = d.referencing_id
INNER JOIN sys.schemas AS ss ON ss.schema_id = p.schema_id
INNER JOIN sys.tables AS t ON t.object_id = d.referenced_id
INNER JOIN sys.schemas AS ts ON ts.schema_id = t.schema_id
WHERE t.is_ms_shipped = 0
ORDER BY ss.name, p.name, ts.name, t.name;
'@

    $legacyModels = foreach ($modelFile in Get-ChildItem -LiteralPath $LegacyTablesPath -Filter '*.xml' -File | Sort-Object Name) {
        [xml]$model = Get-Content -LiteralPath $modelFile.FullName -Raw
        $modelId = [string]$model.Table.Id
        if ([string]::IsNullOrWhiteSpace($modelId)) { continue }
        $physicalName = "Chess_$modelId"
        $physicalColumns = @($columns | Where-Object { $_.tableName -eq $physicalName } | ForEach-Object columnName)
        $modelColumns = @($model.Table.Columns.Column | ForEach-Object { [string]$_.Id } | Where-Object { -not [string]::IsNullOrWhiteSpace($_) })
        [PSCustomObject][ordered]@{
            modelId = $modelId
            physicalTableName = $physicalName
            physicalTablePresent = @($tables | Where-Object { $_.tableName -eq $physicalName }).Count -eq 1
            modelColumnCount = $modelColumns.Count
            physicalColumnCount = $physicalColumns.Count
            fieldsMissingInDatabase = @($modelColumns | Where-Object { $_ -notin $physicalColumns })
            physicalColumnsNotInModel = @($physicalColumns | Where-Object { $_ -notin $modelColumns })
        }
    }
    $modelTableNames = @($legacyModels | ForEach-Object physicalTableName)
    $unmodelledPhysicalTables = @($tables | Where-Object { $_.tableName -notin $modelTableNames } | Select-Object schemaName, tableName)

    $manifest = [ordered]@{
        schemaVersion = 1
        generatedAtUtc = [DateTime]::UtcNow.ToString('O')
        accessMode = 'read-only'
        database = $database[0]
        purpose = 'Physical legacy schema dictionary for migration analysis. Contains metadata only.'
        counts = [ordered]@{
            tables = @($tables).Count
            columns = @($columns).Count
            primaryKeyColumns = @($primaryKeys).Count
            foreignKeyColumns = @($foreignKeys).Count
            indexColumns = @($indexes).Count
            triggers = @($triggers).Count
            storedProcedures = @($storedProcedures).Count
            permissionSummaries = @($permissionSummary).Count
            procedureDependencies = @($procedureDependencies).Count
            xmlModels = @($legacyModels).Count
            mappedXmlModels = @($legacyModels | Where-Object physicalTablePresent).Count
            unmodelledPhysicalTables = @($unmodelledPhysicalTables).Count
        }
        tables = @($tables)
        columns = @($columns)
        primaryKeys = @($primaryKeys)
        foreignKeys = @($foreignKeys)
        indexes = @($indexes)
        triggers = @($triggers)
        storedProcedures = @($storedProcedures)
        permissionSummary = @($permissionSummary)
        procedureDependencies = @($procedureDependencies)
        xmlModels = @($legacyModels)
        unmodelledPhysicalTables = @($unmodelledPhysicalTables)
    }

    $outputDirectory = Split-Path -Parent $OutputPath
    if ($outputDirectory) {
        [System.IO.Directory]::CreateDirectory($outputDirectory) | Out-Null
    }
    $manifest | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $OutputPath -Encoding utf8NoBOM
    Write-Output "Schema audit written to $OutputPath"
}
finally {
    $connection.Dispose()
}
