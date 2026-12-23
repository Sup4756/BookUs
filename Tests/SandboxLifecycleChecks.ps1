$ErrorActionPreference='Stop'
Set-StrictMode -Version 2
$repoRoot=Split-Path $PSScriptRoot -Parent
. (Join-Path $repoRoot 'scripts/SandboxProcess.ps1')
$outFolder=Join-Path $repoRoot ('artifacts/sandbox-lifecycle-checks-'+(Get-Date -Format 'yyyyMMdd-HHmmss'))
New-Item -ItemType Directory -Path $outFolder|Out-Null
$receipt=Join-Path $outFolder 'state.json';$owned=@();$checks=0
function Check([bool]$Condition,[string]$Name){if(-not $Condition){throw "FAILED: $Name"};$script:checks++;Write-Host "PASS $Name"}
function Sleeper {$p=Start-Process powershell -ArgumentList @('-NoProfile','-Command','Start-Sleep -Seconds 120') -WindowStyle Hidden -PassThru;return $p}
try {
    $first=Sleeper;$owned+=@($first)
    $unrelated=Sleeper;$owned+=@($unrelated)
    $state=[pscustomobject]@{Version=1;Workspace=$repoRoot;Status='Starting';Processes=@()}
    $entry=Register-SandboxProcess $state $receipt 'Backend' $first
    Check (Test-SandboxIdentity $entry) 'receipt matches exact PID/start time/executable'
    $foreignIdentity=Get-SandboxIdentity $unrelated.Id
    $stale=[pscustomobject]@{Service='Frontend';Pid=$unrelated.Id;StartTimeUtcTicks='0';ExecutablePath=$foreignIdentity.ExecutablePath}
    $state.Processes+=@($stale);Save-SandboxState $state $receipt
    Stop-SandboxProcesses $receipt $repoRoot
    Check ($first.HasExited) 'owned process is stopped'
    Check (-not $unrelated.HasExited) 'stale/reused PID metadata never kills an unrelated process'
    Check (@((Get-Content $receipt -Raw|ConvertFrom-Json).Processes).Count -eq 0) 'stopped receipt has no active process records'
    Stop-SandboxProcesses $receipt $repoRoot
    Check (-not $unrelated.HasExited) 'Stop is idempotent and leaves unrelated process alive'
    $state=[pscustomobject]@{Version=1;Workspace=(Join-Path $outFolder 'another-workspace');Status='Running';Processes=@([pscustomobject]@{Service='Backend';Pid=$unrelated.Id;StartTimeUtcTicks=$foreignIdentity.StartTimeUtcTicks;ExecutablePath=$foreignIdentity.ExecutablePath})}
    Save-SandboxState $state $receipt
    $rejected=$false;try {Stop-SandboxProcesses $receipt $repoRoot}catch{$rejected=$true}
    Check ($rejected -and -not $unrelated.HasExited) 'receipt from another workspace is rejected before termination'
    $state.Workspace=$repoRoot;Save-SandboxState $state $receipt
    $originalIdentity=(Get-Item Function:\Get-SandboxIdentity).ScriptBlock
    try {
        Set-Item Function:\Get-SandboxIdentity -Value {param([int]$ProcessId) throw 'Simulated identity query denied.'}
        $denied=$false;try {Stop-SandboxProcesses $receipt $repoRoot}catch{$denied=$true}
        $retained=Get-Content $receipt -Raw|ConvertFrom-Json
        Check ($denied -and -not $unrelated.HasExited -and @($retained.Processes).Count -eq 1) 'unverifiable identity is not killed and receipt remains for a later authorized Stop'
    }finally{Set-Item Function:\Get-SandboxIdentity -Value $originalIdentity}
    $entry=[pscustomobject]@{Service='Backend';Pid=$unrelated.Id;StartTimeUtcTicks=$foreignIdentity.StartTimeUtcTicks;ExecutablePath=$foreignIdentity.ExecutablePath}
    $timeout=$false;try {Wait-SandboxHealth $entry 19086 1}catch{$timeout=$_.Exception.Message.Contains('did not become ready')}
    Check ($timeout -and -not $unrelated.HasExited) 'readiness uses a deadline and does not stop other processes itself'
    $log=Join-Path $outFolder 'test.log';$fake='FAKE-SECRET-LOCAL-TEST-ONLY'
    [IO.File]::WriteAllText($log,"An example private value $fake")
    Check (Protect-SandboxLogs $outFolder @($fake)) 'known secret detection catches a private value in logs'
    [void](Protect-SandboxLogs $outFolder @($fake) -Redact)
    Check (-not [IO.File]::ReadAllText($log).Contains($fake)) 'closed logs can be redacted without exposing the value'
    $ngrokConfig=Join-Path $outFolder 'ngrok-test.yml'
    [IO.File]::WriteAllText($ngrokConfig,"version: 3`nagent:`n  authtoken: '$fake'`n")
    $privateValues=@(Get-SandboxNgrokSecrets $ngrokConfig)
    Check ($privateValues -contains $fake) 'ngrok credential literals are collected for redaction without printing them'
    @{checksPassed=$checks;unrelatedProcessPreserved=$true;noGatewayCalled=$true}|ConvertTo-Json|Set-Content (Join-Path $outFolder 'results.json') -Encoding UTF8
    Write-Host "LIFECYCLE CHECKS PASSED:$checks"
}finally{
    foreach($p in $owned){if(-not $p.HasExited){$p.Kill();[void]$p.WaitForExit(5000)}}
}
