[CmdletBinding()]
param(
    [string]$ProjectRoot = (Split-Path -Parent $PSScriptRoot),
    [string]$OutputPath
)

$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($OutputPath)) { $OutputPath = Join-Path $ProjectRoot 'evidence\INVENTARIO_RELACIONES_LEGACY_FASE_01_20261104.json' }
$resolvedProjectRoot = [System.IO.Path]::GetFullPath($ProjectRoot); $resolvedOutputPath = [System.IO.Path]::GetFullPath($OutputPath); $evidenceRoot = [System.IO.Path]::GetFullPath((Join-Path $resolvedProjectRoot 'evidence'))
if (-not $resolvedOutputPath.StartsWith($evidenceRoot + [System.IO.Path]::DirectorySeparatorChar, [System.StringComparison]::OrdinalIgnoreCase)) { throw 'The relation inventory output must remain under the repository evidence directory.' }
$requirementsPath = Join-Path $resolvedProjectRoot '02_INGENIERIA_INVERSA_Y_MIGRACION_2026-10-31\REQUERIMIENTOS_MIGRACION.json'; $schemaPath = Join-Path $resolvedProjectRoot 'evidence\legacy-db-schema-20261104.json'
@($requirementsPath,$schemaPath) | ForEach-Object { if (-not (Test-Path -LiteralPath $_ -PathType Leaf)) { throw "Required read-only source evidence was not found: $_" } }
$requirements = Get-Content -Raw -LiteralPath $requirementsPath | ConvertFrom-Json; $schema = Get-Content -Raw -LiteralPath $schemaPath | ConvertFrom-Json
if ($schema.accessMode -ne 'read-only') { throw 'Schema evidence must remain read-only.' }

function Get-CanonicalName([string]$Name) { if ($Name -match '^Chess_(.+)$') { return $Matches[1] }; return $Name }
function Get-Domains([string]$Text) { $value=$Text.ToLowerInvariant(); $domains=[System.Collections.Generic.List[string]]::new(); if($value -match 'usu|usuario|role'){ $domains.Add('identity') }; if($value -match 'par|partida|fen|tablero|elo|desafio'){ $domains.Add('chess') }; if($value -match 'torneo|tor'){ $domains.Add('tournament') }; if($value -match 'eje|battle|rush'){ $domains.Add('training') }; if($value -match 'aca|curso|alumno|inscri|ofert'){ $domains.Add('academy') }; if($value -match 'cur|lms|sesion|aula|chat'){ $domains.Add('classroom') }; if($value -match 'cta|pago|cobranza|suscri'){ $domains.Add('payments') }; if($value -match 'estudio|estcapitulo'){ $domains.Add('study') }; if($value -match 'media|file|video|webm'){ $domains.Add('media') }; if($domains.Count -eq 0){$domains.Add('operation')}; return @($domains|Select-Object -Unique) }

$relations = @{}
foreach($model in @($requirements.data_models.models)) {
    foreach($relation in @($model.relations)) {
        $key = "$($model.id)|$($relation.column)|$($relation.target)"
        if(-not $relations.ContainsKey($key)) { $relations[$key] = [ordered]@{ origin=$model.id; column=$relation.column; target=$relation.target; xmlEvidence=@(); physicalEvidence=@() } }
        $relations[$key].xmlEvidence += [pscustomobject]@{ path=$model.path; line=$relation.line; required=$relation.required; deleteRule=$relation.delete_rule; dataType=$relation.data_type; targetExists=$relation.target_exists }
    }
}
foreach($foreignKey in @($schema.foreignKeys)) {
    $origin=Get-CanonicalName $foreignKey.parentTable; $target=Get-CanonicalName $foreignKey.referencedTable; $key="$origin|$($foreignKey.parentColumn)|$target"
    if(-not $relations.ContainsKey($key)) { $relations[$key] = [ordered]@{ origin=$origin; column=$foreignKey.parentColumn; target=$target; xmlEvidence=@(); physicalEvidence=@() } }
    $relations[$key].physicalEvidence += [pscustomobject]@{ constraint=$foreignKey.constraintName; parent="$($foreignKey.parentSchema).$($foreignKey.parentTable)"; referenced="$($foreignKey.referencedSchema).$($foreignKey.referencedTable)"; referencedColumn=$foreignKey.referencedColumn; onDelete=$foreignKey.onDelete; onUpdate=$foreignKey.onUpdate; isDisabled=$foreignKey.isDisabled }
}

$records = @($relations.GetEnumerator() | Sort-Object Key | ForEach-Object { $item=$_.Value; $xmlCount=@($item.xmlEvidence).Count; $physicalCount=@($item.physicalEvidence).Count; [pscustomobject]@{ id="relation:$($_.Key)"; legacySource=[pscustomobject]@{ xmlCount=$xmlCount; physicalForeignKeyCount=$physicalCount; schemaEvidence='evidence/legacy-db-schema-20261104.json' }; origin=$item.origin; column=$item.column; target=$item.target; domains=Get-Domains "$($item.origin) $($item.column) $($item.target)"; purpose='Static parent/reference relation extracted from XML metadata and/or physical foreign-key metadata.'; actorsRoles='not observed at relation level; authorization is not inferred from schema/XML'; inputsOutputs="origin=$($item.origin); column=$($item.column); target=$($item.target)"; dependencies=@("origin:$($item.origin)","target:$($item.target)"); legacyData=[pscustomobject]@{ xmlEvidence=$item.xmlEvidence; physicalEvidence=$item.physicalEvidence }; modernState=if($xmlCount -gt 0 -and $physicalCount -gt 0){'static XML and physical FK corroborate relation; not a migration mapping'}else{'XML-declared relation lacks corresponding physical FK in audited metadata; decision required'}; evidence=[pscustomobject]@{runtimeExecuted=$false;sourceMode='static-read-only'}; gap='Confirm cardinality, optionality, active data, lifecycle, deletion behavior and modern aggregate ownership before migration.'; status=if($xmlCount -gt 0 -and $physicalCount -gt 0){'static-relation-corroborated-not-parity'}else{'static-relation-xml-only-not-parity'} } })

$academyChain = @('ACAAcademia','ACACurso','ACACursoOfertado','ACAInscripcion','CURCursoAbierto','CURSesion')
$result=[pscustomobject]@{schemaVersion=1;phase='01';status='static-read-only-relation-catalog';legacyAccessMode='read-only';source=@('02_INGENIERIA_INVERSA_Y_MIGRACION_2026-10-31/REQUERIMIENTOS_MIGRACION.json','evidence/legacy-db-schema-20261104.json');counts=[pscustomobject]@{uniqueRelations=$records.Count;xmlDeclaredRelations=139;physicalForeignKeys=$schema.foreignKeys.Count;corroboratedRelations=@($records|Where-Object{$_.status -eq 'static-relation-corroborated-not-parity'}).Count;xmlOnlyRelations=@($records|Where-Object{$_.status -eq 'static-relation-xml-only-not-parity'}).Count;academyChainNodes=$academyChain.Count;academyChainRelations=@($records|Where-Object{$_.origin -in $academyChain -or $_.target -in $academyChain}).Count};academyParentChildRequirement=[pscustomobject]@{chain=$academyChain;note='The legacy relationships are evidence only. Modern configuration must preserve parent-to-child separation and not merge these concerns into one screen.'};records=$records}
$result|ConvertTo-Json -Depth 10|Set-Content -LiteralPath $resolvedOutputPath -Encoding utf8
[pscustomobject]@{phase='01';legacyAccessed=$false;runtimeExecuted=$false;writesPerformed=$true;output=$resolvedOutputPath;counts=$result.counts}|ConvertTo-Json -Depth 4
