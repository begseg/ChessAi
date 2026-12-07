param(
    [Parameter(Mandatory = $true)][string]$LegacyConnectionString,
    [Parameter(Mandatory = $true)][string]$LegacyFtpHost,
    [Parameter(Mandatory = $true)][string]$LegacyFtpUser,
    [Parameter(Mandatory = $true)][string]$LegacyFtpPassword,
    [string]$AssetsRoot = (Join-Path $PSScriptRoot '..\sistema\codigo\aplicaciones\apps\chess-web\public\assets\chess\legacy'),
    [string]$SqlOutputPath = (Join-Path $PSScriptRoot '..\sistema\codigo\backend\server\Chess.Infrastructure\Persistence\Migrations\BoardAppearanceLegacyImport.sql')
)

$ErrorActionPreference = 'Stop'

function Invoke-TableQuery([System.Data.SqlClient.SqlConnection]$Connection, [string]$Sql) {
    $command = $Connection.CreateCommand()
    $command.CommandTimeout = 120
    $command.CommandText = $Sql
    $adapter = [System.Data.SqlClient.SqlDataAdapter]::new($command)
    $table = [System.Data.DataTable]::new()
    [void]$adapter.Fill($table)
    return ,$table
}

function Sql-N([object]$Value, [int]$MaximumLength = 0) {
    if ($null -eq $Value -or $Value -is [DBNull]) { return 'NULL' }
    $text = [string]$Value
    if ($MaximumLength -gt 0 -and $text.Length -gt $MaximumLength) { $text = $text.Substring(0, $MaximumLength) }
    return "N'$($text.Replace("'", "''"))'"
}

function Sql-NNotNull([object]$Value, [int]$MaximumLength = 0) {
    if ($null -eq $Value -or $Value -is [DBNull]) { return "N''" }
    return Sql-N $Value $MaximumLength
}

function Stable-Guid([string]$Value) {
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try {
        $hash = $sha.ComputeHash([Text.Encoding]::UTF8.GetBytes("ChessAI.LegacyBoardAppearance:$Value"))
        $bytes = [byte[]]$hash[0..15]
        $bytes[6] = ($bytes[6] -band 0x0f) -bor 0x40
        $bytes[8] = ($bytes[8] -band 0x3f) -bor 0x80
        return [Guid]::new($bytes)
    }
    finally { $sha.Dispose() }
}

function Resolve-Extension([object]$OriginalName) {
    if ($null -eq $OriginalName -or $OriginalName -is [DBNull]) { return $null }
    $extension = [IO.Path]::GetExtension([string]$OriginalName).ToLowerInvariant()
    if ($extension -notin @('.png', '.jpg', '.jpeg', '.webp')) {
        throw "Unsupported production image extension '$extension' for '$OriginalName'."
    }
    return $extension
}

function Test-ProductionImage([string]$Path) {
    if (-not (Test-Path -LiteralPath $Path) -or (Get-Item -LiteralPath $Path).Length -lt 12) { return $false }
    $bytes = [IO.File]::ReadAllBytes($Path)
    $isPng = $bytes[0] -eq 0x89 -and $bytes[1] -eq 0x50 -and $bytes[2] -eq 0x4e -and $bytes[3] -eq 0x47 -and
        $bytes[4] -eq 0x0d -and $bytes[5] -eq 0x0a -and $bytes[6] -eq 0x1a -and $bytes[7] -eq 0x0a
    $isJpeg = $bytes[0] -eq 0xff -and $bytes[1] -eq 0xd8 -and $bytes[$bytes.Length - 2] -eq 0xff -and $bytes[$bytes.Length - 1] -eq 0xd9
    $isWebp = [Text.Encoding]::ASCII.GetString($bytes, 0, 4) -eq 'RIFF' -and [Text.Encoding]::ASCII.GetString($bytes, 8, 4) -eq 'WEBP'
    return $isPng -or $isJpeg -or $isWebp
}

function Receive-ProductionAsset([string]$RemoteName, [string]$Destination) {
    if (Test-ProductionImage $Destination) {
        return
    }
    $remoteUri = "ftp://$LegacyFtpHost/Files/Images/$([Uri]::EscapeDataString($RemoteName))"
    $temporary = "$Destination.download"
    New-Item -ItemType Directory -Force -Path (Split-Path $Destination -Parent) | Out-Null
    for ($attempt = 1; $attempt -le 3; $attempt++) {
        try {
            $request = [System.Net.FtpWebRequest]::Create($remoteUri)
            $request.Method = [System.Net.WebRequestMethods+Ftp]::DownloadFile
            $request.Credentials = [System.Net.NetworkCredential]::new($LegacyFtpUser, $LegacyFtpPassword)
            # This legacy endpoint exposes an explicit FTP data channel. With
            # FtpWebRequest.EnableSsl the response stream contains raw TLS
            # records instead of the decoded image, so only the compatible
            # read-only channel may be used for this one-time catalogue import.
            $request.EnableSsl = $false
            $request.UsePassive = $true
            $request.KeepAlive = $false
            $request.Timeout = 120000
            $response = $request.GetResponse()
            try {
                $file = [IO.File]::Create($temporary)
                try { $response.GetResponseStream().CopyTo($file) }
                finally { $file.Dispose() }
            }
            finally { $response.Dispose() }
            if (-not (Test-ProductionImage $temporary)) { throw "Production asset is not a valid image: $RemoteName" }
            Move-Item -Force -LiteralPath $temporary -Destination $Destination
            return
        }
        catch {
            if (Test-Path $temporary) { Remove-Item -Force -LiteralPath $temporary }
            if ($attempt -eq 3) { throw }
            Start-Sleep -Seconds (2 * $attempt)
        }
    }
}

function Asset-Path([string]$Category, [int]$LegacyId, [string]$Extension) {
    return "/assets/chess/legacy/$Category/$LegacyId$Extension"
}

function Upsert-ThemeSql($Row, [int]$Order, [string]$WebPath) {
    $id = Stable-Guid "board:$($Row.InternalId)"
    $code = Sql-N $Row.Codigo 80
    $name = Sql-N $Row.Nombre 160
    $description = Sql-NNotNull $Row.Descripcion 2000
    $light = if (([string]$Row.FondoClaro).Trim().ToLowerInvariant() -eq 'trasparent') { "N'transparent'" } else { Sql-N $Row.FondoClaro 20 }
    $dark = Sql-N $Row.FondoOscuro 20
    $path = Sql-N $WebPath 1000
    return @"
IF EXISTS (SELECT 1 FROM [board].[BoardThemes] WHERE UPPER([Code]) = UPPER($code))
    UPDATE [board].[BoardThemes] SET [Name]=$name,[Description]=$description,[BackgroundImagePath]=$path,[LightSquareColor]=$light,[DarkSquareColor]=$dark,[SortOrder]=$Order,[Status]=N'Active' WHERE UPPER([Code])=UPPER($code);
ELSE
    INSERT INTO [board].[BoardThemes] ([Id],[Code],[Name],[Description],[BackgroundImagePath],[LightSquareColor],[DarkSquareColor],[SortOrder],[Status]) VALUES ('$id',$code,$name,$description,$path,$light,$dark,$Order,N'Active');
"@
}

function Upsert-BorderSql($Row, [int]$Order, [string]$WebPath) {
    $id = Stable-Guid "border:$($Row.InternalId)"
    $code = Sql-N $Row.Codigo 80
    $name = Sql-N $Row.Nombre 160
    $path = Sql-N $WebPath 1000
    return @"
IF EXISTS (SELECT 1 FROM [board].[BoardBorderThemes] WHERE UPPER([Code]) = UPPER($code))
    UPDATE [board].[BoardBorderThemes] SET [Name]=$name,[ImagePath]=$path,[SortOrder]=$Order,[Status]=N'Active' WHERE UPPER([Code])=UPPER($code);
ELSE
    INSERT INTO [board].[BoardBorderThemes] ([Id],[Code],[Name],[ImagePath],[SortOrder],[Status]) VALUES ('$id',$code,$name,$path,$Order,N'Active');
"@
}

function Collection-IdSql($Row) {
    $code = Sql-N $Row.Codigo 80
    return "(SELECT TOP (1) [Id] FROM [board].[PieceCollections] WHERE UPPER([Code])=UPPER($code))"
}

function Variant-IdSql($CollectionRow, $VariantRow) {
    $collectionId = Collection-IdSql $CollectionRow
    $code = Sql-N $VariantRow.Codigo 80
    return "(SELECT TOP (1) [Id] FROM [board].[PieceVariants] WHERE [PieceCollectionId]=$collectionId AND UPPER([Code])=UPPER($code))"
}

$connection = [System.Data.SqlClient.SqlConnection]::new($LegacyConnectionString)
$connection.Open()
try {
    $schema = 'planb2_chessface'
    $boards = Invoke-TableQuery $connection "SELECT InternalId,Codigo,Nombre,Descripcion,ImagenFondo,FondoClaro,FondoOscuro FROM [$schema].[Chess_TABTablero] WHERE Situacion=-1038 ORDER BY Nombre,InternalId"
    $borders = Invoke-TableQuery $connection "SELECT InternalId,Codigo,Nombre,Descripcion,Imagen FROM [$schema].[Chess_TABBorde] WHERE Situacion=-1038 ORDER BY Nombre,InternalId"
    $collections = Invoke-TableQuery $connection "SELECT InternalId,Codigo,Nombre,Descripcion,Orden FROM [$schema].[Chess_TABColeccion] WHERE Situacion=-1038 ORDER BY ISNULL(Orden,2147483647),Nombre,InternalId"
    $variants = Invoke-TableQuery $connection "SELECT InternalId,Codigo,Nombre,Descripcion,Filtro,Coleccion,Tonalidad FROM [$schema].[Chess_TABVariante] ORDER BY Coleccion,InternalId"
    $pieces = Invoke-TableQuery $connection "SELECT tp.InternalId,tp.TABColeccion,tp.Imagen,p.Codigo PiezaCodigo,p.Nombre PiezaNombre FROM [$schema].[Chess_TABPieza] tp JOIN [$schema].[Chess_GENPieza] p ON p.InternalId=tp.Pieza ORDER BY tp.TABColeccion,p.Codigo,tp.InternalId"
}
finally { $connection.Dispose() }

if ($boards.Rows.Count -ne 98 -or $borders.Rows.Count -ne 89 -or $collections.Rows.Count -ne 54) {
    throw "Production catalogue changed during preparation. Expected 98 boards, 89 borders and 54 collections; got $($boards.Rows.Count), $($borders.Rows.Count), $($collections.Rows.Count). Review before importing."
}

$sql = [Text.StringBuilder]::new()
[void]$sql.AppendLine('SET NOCOUNT ON;')
[void]$sql.AppendLine('SET XACT_ABORT ON;')
[void]$sql.AppendLine('-- Generated from the production legacy database in read-only mode. Production is never mutated.')

$downloaded = 0
$order = 10
foreach ($row in $boards.Rows) {
    $extension = Resolve-Extension $row.ImagenFondo
    $webPath = $null
    if ($extension) {
        $remoteName = "TABTablero_ImagenFondo_$($row.InternalId)$extension"
        $destination = Join-Path $AssetsRoot "boards\$($row.InternalId)$extension"
        Receive-ProductionAsset $remoteName $destination
        $downloaded++
        $webPath = Asset-Path 'boards' $row.InternalId $extension
    }
    [void]$sql.AppendLine((Upsert-ThemeSql $row $order $webPath))
    $order += 10
}

$order = 10
foreach ($row in $borders.Rows) {
    $extension = Resolve-Extension $row.Imagen
    $webPath = $null
    if ($extension) {
        $remoteName = "TABBorde_Imagen_$($row.InternalId)$extension"
        $destination = Join-Path $AssetsRoot "borders\$($row.InternalId)$extension"
        Receive-ProductionAsset $remoteName $destination
        $downloaded++
        $webPath = Asset-Path 'borders' $row.InternalId $extension
    }
    [void]$sql.AppendLine((Upsert-BorderSql $row $order $webPath))
    $order += 10
}

$collectionOrder = 10
$pieceNames = @{
    pawn = 'Pawn'; knight = 'Knight'; bishop = 'Bishop'; rook = 'Rook'; queen = 'Queen'; king = 'King'
}
foreach ($collection in $collections.Rows) {
    $collectionGuid = Stable-Guid "collection:$($collection.InternalId)"
    $collectionCode = Sql-N $collection.Codigo 80
    $collectionName = Sql-N $collection.Nombre 160
    $collectionDescription = Sql-NNotNull $collection.Descripcion 2000
    [void]$sql.AppendLine(@"
IF EXISTS (SELECT 1 FROM [board].[PieceCollections] WHERE UPPER([Code])=UPPER($collectionCode))
    UPDATE [board].[PieceCollections] SET [Name]=$collectionName,[Description]=$collectionDescription,[SortOrder]=$collectionOrder,[Status]=N'Active' WHERE UPPER([Code])=UPPER($collectionCode);
ELSE
    INSERT INTO [board].[PieceCollections] ([Id],[Code],[Name],[Description],[SortOrder],[Status]) VALUES ('$collectionGuid',$collectionCode,$collectionName,$collectionDescription,$collectionOrder,N'Active');
"@)
    $collectionVariants = @($variants.Rows | Where-Object { [int]$_.Coleccion -eq [int]$collection.InternalId })
    if ($collectionVariants.Count -eq 0) {
        $collectionVariants = @([pscustomobject]@{ InternalId = -[int]$collection.InternalId; Codigo = 'DEFAULT'; Nombre = 'Color estándar'; Descripcion = ''; Filtro = '' })
    }
    $variantOrder = 10
    $collectionIdSql = Collection-IdSql $collection
    $collectionPieces = @($pieces.Rows | Where-Object { [int]$_.TABColeccion -eq [int]$collection.InternalId })
    foreach ($variant in $collectionVariants) {
        $variantGuid = Stable-Guid "variant:$($collection.InternalId):$($variant.InternalId)"
        $variantCode = Sql-N $variant.Codigo 80
        $variantName = Sql-N $variant.Nombre 160
        $variantDescription = Sql-NNotNull $variant.Descripcion 2000
        $variantFilter = Sql-NNotNull $variant.Filtro 500
        [void]$sql.AppendLine(@"
IF EXISTS (SELECT 1 FROM [board].[PieceVariants] WHERE [PieceCollectionId]=$collectionIdSql AND UPPER([Code])=UPPER($variantCode))
    UPDATE [board].[PieceVariants] SET [Name]=$variantName,[Description]=$variantDescription,[CssFilter]=$variantFilter,[SortOrder]=$variantOrder,[Status]=N'Active' WHERE [PieceCollectionId]=$collectionIdSql AND UPPER([Code])=UPPER($variantCode);
ELSE
    INSERT INTO [board].[PieceVariants] ([Id],[PieceCollectionId],[Code],[Name],[Description],[CssFilter],[SortOrder],[Status]) VALUES ('$variantGuid',$collectionIdSql,$variantCode,$variantName,$variantDescription,$variantFilter,$variantOrder,N'Active');
"@)
        $variantIdSql = Variant-IdSql $collection $variant
        foreach ($piece in $collectionPieces) {
            $pieceCode = ([string]$piece['PiezaCodigo']).Trim().ToLowerInvariant()
            if (-not $pieceNames.ContainsKey($pieceCode)) { throw "Unknown production piece code '$pieceCode' (TABPieza $($piece['InternalId']))." }
            $pieceName = $pieceNames[$pieceCode]
            $extension = Resolve-Extension $piece.Imagen
            if (-not $extension) { continue }
            $destination = Join-Path $AssetsRoot "pieces\$($piece.InternalId)$extension"
            if (-not (Test-Path $destination)) {
                Receive-ProductionAsset "TABPieza_Imagen_$($piece.InternalId)$extension" $destination
                $downloaded++
            }
            $webPath = Sql-N (Asset-Path 'pieces' $piece.InternalId $extension) 1000
            foreach ($color in @('White', 'Black')) {
                $assetGuid = Stable-Guid "asset:$($collection.InternalId):$($variant.InternalId):$color`:$pieceName"
                [void]$sql.AppendLine(@"
IF EXISTS (SELECT 1 FROM [board].[PieceAssets] WHERE [PieceVariantId]=$variantIdSql AND [Color]=N'$color' AND [Piece]=N'$pieceName')
    UPDATE [board].[PieceAssets] SET [ImagePath]=$webPath WHERE [PieceVariantId]=$variantIdSql AND [Color]=N'$color' AND [Piece]=N'$pieceName';
ELSE
    INSERT INTO [board].[PieceAssets] ([Id],[PieceVariantId],[Color],[Piece],[ImagePath]) VALUES ('$assetGuid',$variantIdSql,N'$color',N'$pieceName',$webPath);
"@)
            }
        }
        $variantOrder += 10
    }
    $collectionOrder += 10
}

$sqlDirectory = Split-Path $SqlOutputPath -Parent
New-Item -ItemType Directory -Force -Path $sqlDirectory | Out-Null
[IO.File]::WriteAllText($SqlOutputPath, $sql.ToString(), [Text.UTF8Encoding]::new($false))

[pscustomobject]@{
    Boards = $boards.Rows.Count
    Borders = $borders.Rows.Count
    Collections = $collections.Rows.Count
    Variants = $variants.Rows.Count
    PieceDefinitions = $pieces.Rows.Count
    DownloadedFiles = $downloaded
    SqlBytes = (Get-Item $SqlOutputPath).Length
    AssetsRoot = (Resolve-Path $AssetsRoot).Path
    SqlOutputPath = (Resolve-Path $SqlOutputPath).Path
} | Format-List
