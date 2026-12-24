param(
 [ValidateSet('Check','DryRun','Apply')][string]$Mode='Check',
 [string]$PlanPath='docs/catalog-update/CATALOG_UPDATE_PLAN.json',
 [string]$Database,
 [switch]$RollbackAfterApply
)
$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
. (Join-Path $PSScriptRoot 'CatalogDatabase.ps1')
$plan=Get-Content (Join-Path $repo $PlanPath) -Raw|ConvertFrom-Json
if(-not $Database){$Database=$plan.TargetDatabase}
# No override switch permits primary or payment Sandbox writes in this preparation tool.
if($Database -notmatch '^BookUs_CatalogUAT_[0-9_]+$' -or $Database -cne $plan.TargetDatabase){throw 'Only the exact approved catalog clone may be used; primary/Sandbox are forbidden.'}
if($plan.Version -ne 1 -or $plan.MainDatabaseWriteAllowed -ne $false){throw 'Unsupported preparation plan'}
$mappingHash=(Get-FileHash (Join-Path $repo 'BOOKUS_CATALOG_MAPPING_57.csv') -Algorithm SHA256).Hash
if($mappingHash -ine $plan.SourceMappingSHA256){throw 'Source mapping changed; rebuild and review the dry-run plan.'}
if(@($plan.Rows).Count -ne 57 -or @($plan.Rows.BookId|Sort-Object -Unique).Count -ne 57){throw 'Plan must preserve all57 distinct source IDs'}
$planHash=(Get-FileHash (Join-Path $repo $PlanPath)).Hash
$receiptPath=Join-Path $repo ('artifacts/catalog-update-20261224/apply-'+$Database+'.json')
function Assert-CatalogAsset($Row) {
    if(-not $Row.Asset -or $Row.Fields.CoverImageUrl -cne $Row.Asset.CoverPath){throw 'Prepared cover is missing or differs'}
    $assetPath=[IO.Path]::GetFullPath((Join-Path $repo $Row.Asset.PreparedFile))
    $folder=[IO.Path]::GetFullPath((Join-Path (Join-Path $repo $plan.MediaRoot) 'images/books'))+[IO.Path]::DirectorySeparatorChar
    $filename=[IO.Path]::GetFileName($assetPath)
    if(-not $assetPath.StartsWith($folder,[StringComparison]::OrdinalIgnoreCase) -or
       $filename -cnotmatch '^approved-[0-9]{2}-[a-f0-9]{12}\.(jpg|jpeg|png|webp)$' -or
       $Row.Asset.CoverPath -cne ('/images/books/'+$filename) -or
       (Get-Item -LiteralPath $assetPath).Length -gt 5MB -or
       (Get-FileHash -LiteralPath $assetPath).Hash -ine $Row.Asset.PreparedSHA256){throw 'Asset path, URL, size or checksum mismatch'}
}
$c=Open-CatalogDatabase $Database
$transaction=$null
try {
    $actual=Get-CatalogFingerprint $c
    $actualText=$actual|ConvertTo-Json -Depth 14 -Compress
    if(Test-Path -LiteralPath $receiptPath){
        $receipt=Get-Content $receiptPath -Raw|ConvertFrom-Json
        if($receipt.PlanHash -cne $planHash){throw 'Applied plan differs; do not replay a changed plan'}
        if((Get-CatalogHash $actualText) -cne $receipt.AfterHash){throw 'Clone changed after apply; inspect before replay'}
        foreach($row in $plan.Rows|Where-Object Status -eq 'READY'){Assert-CatalogAsset $row}
        Write-Output 'NO_CHANGE: exact plan already applied; all table fingerprints match receipt.';return
    }
    $baseline=Get-Content (Join-Path $repo $plan.BaselineFingerprint) -Raw|ConvertFrom-Json
    if($actualText -cne ($baseline|ConvertTo-Json -Depth 14 -Compress)){throw 'Clone data/schema drifted from dry-run snapshot; no update performed'}
    $ready=@($plan.Rows|Where-Object Status -eq 'READY')
    foreach($row in $ready){
        if($row.Action -cne 'UPDATE' -or $row.TargetBookId -ne $row.BookId){throw 'INSERT/archive requires a separate approved commercial/ID plan'}
        if($row.BookId -ge 9 -and @($row.Dependencies.PSObject.Properties).Count){throw 'Replacement has business dependencies'}
        Assert-CatalogAsset $row
        if($row.Fields.Title.Length -notin 1..500 -or $row.Fields.Description.Length -gt 5000){throw 'Invalid title/description length'}
        if(-not @($row.Fields.AuthorNames).Count -or @($row.Fields.AuthorNames|Where-Object {$_.Length -eq 0 -or $_.Length -gt 200}).Count){throw 'Invalid authors'}
        if($row.Fields.PublisherName -and $row.Fields.PublisherName.Length -gt 200){throw 'Invalid publisher'}
        if($null -ne $row.Fields.Pages -and ($row.Fields.Pages -lt 1 -or $row.Fields.Pages -gt 10000)){throw 'Invalid page count'}
        if($null -ne $row.Fields.PublishYear -and ($row.Fields.PublishYear -lt 1800 -or $row.Fields.PublishYear -gt 2100)){throw 'Invalid year'}
        if($row.Fields.ISBN){
            $isbn=[string]$row.Fields.ISBN
            if($isbn -notmatch '^97[89][0-9]{10}$'){throw 'Invalid ISBN format'}
            $sum=0;for($i=0;$i -lt 13;$i++){$sum+=([int]::Parse([string]$isbn[$i]))*$(if($i%2){3}else{1})};if($sum%10){throw 'Invalid ISBN checksum'}
        }
    }
    Write-Output "${Mode}: $($ready.Count) UPDATE ready; $(@($plan.Rows|Where-Object Status -eq 'BLOCKED').Count) blocked. DB=$Database"
    if($Mode -ne 'Apply'){return}
    $transaction=$c.BeginTransaction([Data.IsolationLevel]::Serializable)
    if((Get-CatalogFingerprint $c $transaction|ConvertTo-Json -Depth 14 -Compress) -cne $actualText){throw 'Snapshot changed before transaction'}
    $protectedSql='SELECT (SELECT Id,SKU,OriginalPrice,SalePrice,StockQuantity,IsDeleted,IsForSale,AverageRating,ReviewCount,CreatedAt FROM dbo.Books ORDER BY Id FOR JSON PATH,INCLUDE_NULL_VALUES) AS Value'
    $protectedBefore=[string](Invoke-CatalogTable $c $protectedSql $transaction).Rows[0].Value
    foreach($row in $ready){
        $id=[int]$row.BookId;$fields=$row.Fields
        $current=(Invoke-CatalogTable $c 'SELECT Id,Title,ISBN,SKU,CoverImageUrl,IsDeleted FROM dbo.Books WITH(UPDLOCK,HOLDLOCK) WHERE Id=@id' $transaction @{id=$id}).Rows
        if($current.Count -ne 1 -or $current[0].Title -cne $row.Old.Title -or $current[0].SKU -cne $row.Old.SKU -or $current[0].CoverImageUrl -cne $row.Old.CoverImageUrl){throw "Source identity changed for ID$id"}
        if($row.VisibilityPolicy -eq 'KEEP_HIDDEN' -and -not $current[0].IsDeleted){throw 'Hidden policy no longer matches snapshot'}
        # All BookId-bearing tables are rechecked, including tables without an EF-declared FK.
        if($id -ge 9){
            foreach($entry in (Invoke-CatalogTable $c "SELECT s.name AS S,t.name AS T FROM sys.columns c JOIN sys.tables t ON t.object_id=c.object_id JOIN sys.schemas s ON s.schema_id=t.schema_id WHERE c.name='BookId' AND t.name NOT IN ('BookAuthors','BookCategories')" $transaction).Rows){
                $table='['+$entry.S.Replace(']',']]')+'].['+$entry.T.Replace(']',']]')+']'
                if((Invoke-CatalogTable $c "SELECT COUNT_BIG(*) AS C FROM $table WHERE BookId=@id" $transaction @{id=$id}).Rows[0].C){throw "Business reference appeared for ID$id"}
            }
        }
        $publisherId=$null
        if($fields.PublisherName){
            $publisher=(Invoke-CatalogTable $c 'SELECT Id FROM dbo.Publishers WHERE Name=@name' $transaction @{name=$fields.PublisherName}).Rows
            if(-not $publisher.Count){[void](Invoke-CatalogNonQuery $c 'INSERT dbo.Publishers(Name) VALUES(@name)' $transaction @{name=$fields.PublisherName});$publisher=(Invoke-CatalogTable $c 'SELECT Id FROM dbo.Publishers WHERE Name=@name' $transaction @{name=$fields.PublisherName}).Rows}
            $publisherId=[int]$publisher[0].Id
        }
        $parameters=@{id=$id;title=$fields.Title;isbn=$fields.ISBN;description=$fields.Description;pages=$fields.Pages;year=$fields.PublishYear;publisher=$publisherId;cover=$fields.CoverImageUrl}
        $changed=Invoke-CatalogNonQuery $c 'UPDATE dbo.Books SET Title=@title,ISBN=@isbn,Description=@description,Pages=@pages,PublishYear=@year,PublisherId=@publisher,CoverImageUrl=@cover WHERE Id=@id' $transaction $parameters
        if($changed -ne 1){throw 'Unexpected update row count'}
        [void](Invoke-CatalogNonQuery $c 'DELETE dbo.BookAuthors WHERE BookId=@id' $transaction @{id=$id})
        foreach($name in @($fields.AuthorNames|Select-Object -Unique)){
            $author=(Invoke-CatalogTable $c 'SELECT Id FROM dbo.Authors WHERE FullName=@name' $transaction @{name=$name}).Rows
            if($author.Count -gt 1){throw "Ambiguous author match: $name"}
            if(-not $author.Count){[void](Invoke-CatalogNonQuery $c 'INSERT dbo.Authors(FullName) VALUES(@name)' $transaction @{name=$name});$author=(Invoke-CatalogTable $c 'SELECT Id FROM dbo.Authors WHERE FullName=@name' $transaction @{name=$name}).Rows}
            [void](Invoke-CatalogNonQuery $c 'INSERT dbo.BookAuthors(BookId,AuthorId) VALUES(@id,@author)' $transaction @{id=$id;author=[int]$author[0].Id})
        }
    }
    $after=Get-CatalogFingerprint $c $transaction
    $mutable=@('Books','Authors','Publishers','BookAuthors')
    foreach($entry in $baseline.Data|Where-Object Name -notin $mutable){$other=$after.Data|Where-Object Name -eq $entry.Name;if($other.DataHash -cne $entry.DataHash -or $other.Rows -ne $entry.Rows){throw "Protected table changed: $($entry.Name)"}}
    if(($after.Schema|ConvertTo-Json -Depth 12 -Compress) -cne ($baseline.Schema|ConvertTo-Json -Depth 12 -Compress)){throw 'Schema changed'}
    $commercial=Invoke-CatalogTable $c 'SELECT Id,SKU,OriginalPrice,SalePrice,StockQuantity,IsDeleted,IsForSale,AverageRating,ReviewCount,CreatedAt FROM dbo.Books ORDER BY Id' $transaction
    if($commercial.Rows.Count -ne 57){throw 'Unexpected total book count'}
    foreach($book in $commercial.Rows){
        $old=($plan.Rows|Where-Object BookId -eq $book.Id).Old
        foreach($key in @('SKU','OriginalPrice','SalePrice','StockQuantity','IsDeleted','IsForSale','AverageRating','ReviewCount')){if($book[$key] -cne $old.$key){throw "Protected book field changed: ID$($book.Id) $key"}}
    }
    if([string](Invoke-CatalogTable $c $protectedSql $transaction).Rows[0].Value -cne $protectedBefore){throw 'Protected book projection changed, including creation timestamps'}
    if($RollbackAfterApply){$transaction.Rollback();$transaction.Dispose();$transaction=$null;if((Get-CatalogFingerprint $c|ConvertTo-Json -Depth 14 -Compress) -cne $actualText){throw 'Rollback fingerprint mismatch'};Write-Output 'REHEARSAL PASS: all updates rolled back, full clone fingerprint restored.';return}
    $transaction.Commit();$transaction.Dispose();$transaction=$null
    $receipt=@{Database=$Database;PlanHash=$planHash;BeforeHash=(Get-CatalogHash $actualText);AfterHash=(Get-CatalogHash ($after|ConvertTo-Json -Depth 14 -Compress));UpdatedIds=@($ready.BookId);CommittedAt=(Get-Date -Format o)}
    $receipt|ConvertTo-Json -Depth 7|Set-Content $receiptPath -Encoding UTF8
    $after|ConvertTo-Json -Depth 14 -Compress|Set-Content (Join-Path (Split-Path $receiptPath -Parent) 'clone-after.json') -Encoding UTF8
    Write-Output "APPLIED: $($ready.Count) clone-only catalog updates; protected tables, commercial fields, IDs, visibility and schema preserved."
}finally{if($transaction){$transaction.Rollback();$transaction.Dispose()};$c.Dispose()}
