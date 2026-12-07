[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot

function Require-Text([string] $Path, [string] $Pattern, [string] $Message) {
    $content = Get-Content -Raw -LiteralPath $Path
    if ($content -notmatch $Pattern) { throw $Message }
}

$sharedBoard = Join-Path $root 'apps/chess-web/src/features/chess/SharedChessBoard.tsx'
$notation = Join-Path $root 'apps/chess-web/src/features/chess/chessNotation.ts'
$preferences = Join-Path $root 'apps/chess-web/src/features/auth/preferences.ts'
$transport = Join-Path $root 'apps/chess-web/src/infrastructure/realtime/realtimeClient.ts'
$engine = Join-Path $root 'server/Chess.Application/Games/IChessRulesEngine.cs'
$analysis = Join-Path $root 'server/Chess.Infrastructure/Games/ChessAnalysisService.cs'

foreach ($path in @($sharedBoard, $notation, $preferences, $transport, $engine, $analysis)) {
    if (-not (Test-Path -LiteralPath $path)) { throw "Falta el artefacto compartido requerido: $path" }
}

Require-Text $sharedBoard "ChessBoardMode = 'read' \| 'practice' \| 'game' \| 'analysis' \| 'classroom' \| 'exercise'" 'Faltan modos explícitos del tablero compartido.'
Require-Text $sharedBoard 'role="grid"' 'El tablero compartido perdió el contrato accesible de grid.'
Require-Text $notation 'applyChessMove' 'Falta la operación centralizada de movimiento FEN/PGN.'
Require-Text $notation 'normalizePgn' 'Falta la normalización centralizada de PGN.'
Require-Text $preferences 'access tokens, roles and account data never use browser storage' 'La política de preferencias seguras no está declarada.'
Require-Text $transport 'withAutomaticReconnect\(\)' 'El transporte SignalR compartido perdió reconexión automática.'
Require-Text $transport 'createPublicHubConnection' 'Falta el transporte común de hubs públicos.'
Require-Text $engine 'IChessAnalysisService' 'Falta la abstracción autoritativa de análisis.'
Require-Text $analysis 'CancelAfter' 'El análisis no conserva su límite de tiempo cooperativo.'

$priorityConsumers = @{
    'apps/chess-web/src/features/chess/PracticeChessBoard.tsx' = 'mode="practice"'
    'apps/chess-web/src/routes/GameReplayPage.tsx' = 'mode="game"'
    'apps/chess-web/src/routes/StudyVariationsPage.tsx' = 'mode="analysis"'
    'apps/chess-web/src/routes/AcademyPage.tsx' = 'mode="classroom"'
    'apps/chess-web/src/routes/TrainingPage.tsx' = 'mode="exercise"'
}
foreach ($consumer in $priorityConsumers.GetEnumerator()) {
    Require-Text (Join-Path $root $consumer.Key) $consumer.Value "El consumidor prioritario $($consumer.Key) no declara el modo $($consumer.Value)."
}

$boardMarkupFiles = @(Get-ChildItem (Join-Path $root 'apps/chess-web/src/features/chess') -Filter '*.tsx' | Where-Object { (Get-Content -Raw $_.FullName) -match 'practice-board' })
if ($boardMarkupFiles.Count -ne 1 -or $boardMarkupFiles.Name -ne 'SharedChessBoard.tsx') { throw 'La cuadrícula de tablero aún está duplicada fuera de SharedChessBoard.' }

$directHubBuilderFiles = @(Get-ChildItem (Join-Path $root 'apps/chess-web/src') -Recurse -Filter '*.ts*' | Where-Object { (Get-Content -Raw $_.FullName) -match 'new HubConnectionBuilder\(' })
if ($directHubBuilderFiles.Count -ne 1 -or $directHubBuilderFiles.Name -ne 'realtimeClient.ts') { throw 'La construcción de SignalR sigue duplicada fuera de realtimeClient.' }

Write-Host 'Fase 03: bibliotecas compartidas verificadas estructuralmente.'
