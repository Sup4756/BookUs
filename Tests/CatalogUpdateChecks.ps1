param([string]$WorkDirectory='artifacts/catalog-update-20261224')
$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
. (Join-Path $repo 'scripts/CatalogDatabase.ps1')
$work=Join-Path $repo $WorkDirectory
$plan=Get-Content (Join-Path $repo 'docs/catalog-update/CATALOG_UPDATE_PLAN.json') -Raw|ConvertFrom-Json
$probe=Get-Content (Join-Path $work 'probe-settings.json') -Raw|ConvertFrom-Json
$results=@()
function Fingerprint([string]$Name){$connection=Open-CatalogDatabase $Name;try{return Get-CatalogHash (Get-CatalogFingerprint $connection|ConvertTo-Json -Depth 14 -Compress)}finally{$connection.Dispose()}}
function Reject([string]$Name,[string[]]$Arguments){
    $log=Join-Path $work ($Name+'.log')
    $previous=$ErrorActionPreference
    try{$ErrorActionPreference='Continue';& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $repo 'scripts/Update-BookUsCatalog.ps1') @Arguments *> $log;$code=$LASTEXITCODE}finally{$ErrorActionPreference=$previous}
    if($code -eq 0){throw "Unsafe operation was accepted: $Name"}
    $script:results+=@($Name)
}
$mainBefore=Fingerprint 'BookUs_Demo';$cloneBefore=Fingerprint $plan.TargetDatabase;$probeBefore=Fingerprint $probe.Database
Reject 'deny-primary-write' @('-Mode','Apply','-Database','BookUs_Demo')
Reject 'deny-payment-sandbox-write' @('-Mode','Apply','-Database','BookUs_VnpaySandbox_20261222_222428')
Reject 'deny-other-clone' @('-Mode','Apply','-Database',($plan.TargetDatabase+'_999'))
$receipt=Join-Path $work ('apply-'+$plan.TargetDatabase+'.json')
if(-not (Test-Path -LiteralPath $receipt)){throw 'A successfully applied catalog clone is required'}
$replay=& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $repo 'scripts/Update-BookUsCatalog.ps1') -Mode Apply
if($LASTEXITCODE -ne 0 -or ($replay -join '') -notmatch '^NO_CHANGE:'){throw 'Idempotent replay failed'}
$results+=@('idempotent-exact-plan')
$negative=$plan|ConvertTo-Json -Depth 30|ConvertFrom-Json;$negative.TargetDatabase=$probe.Database
$negativePath=Join-Path $work 'negative-plan.json';$negativeRelative=$WorkDirectory+'/negative-plan.json'
$negative|ConvertTo-Json -Depth 30|Set-Content $negativePath -Encoding UTF8
Reject 'deny-snapshot-drift' @('-Mode','Apply','-PlanPath',$negativeRelative)
$connection=Open-CatalogDatabase $probe.Database
try{Get-CatalogFingerprint $connection|ConvertTo-Json -Depth 14 -Compress|Set-Content (Join-Path $work 'probe-guard-before.json') -Encoding UTF8}finally{$connection.Dispose()}
$negative.BaselineFingerprint=$WorkDirectory+'/probe-guard-before.json'
$ready=@($negative.Rows|Where-Object Status -eq 'READY')[0];$saved=$ready.Asset.PreparedSHA256;$ready.Asset.PreparedSHA256=('0'*64)
$negative|ConvertTo-Json -Depth 30|Set-Content $negativePath -Encoding UTF8
Reject 'deny-tampered-asset' @('-Mode','Apply','-PlanPath',$negativeRelative)
$ready.Asset.PreparedSHA256=$saved;$ready.Fields.Title=('X'*501)
$negative|ConvertTo-Json -Depth 30|Set-Content $negativePath -Encoding UTF8
Reject 'deny-invalid-field' @('-Mode','Apply','-PlanPath',$negativeRelative)
if((Fingerprint 'BookUs_Demo') -cne $mainBefore -or (Fingerprint $plan.TargetDatabase) -cne $cloneBefore -or (Fingerprint $probe.Database) -cne $probeBefore){throw 'Rejected commands or replay changed a database'}
$results+=@('all-rejections-and-replay-preserve-full-database-fingerprints')
@{Passed=$results.Count;Checks=$results}|ConvertTo-Json -Depth 5|Set-Content (Join-Path $work 'guard-checks.json') -Encoding UTF8
Write-Output "Catalog preparation safeguards: $($results.Count) PASS."
