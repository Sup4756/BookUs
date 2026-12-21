param([string]$SettingsPath)
$ErrorActionPreference='Stop'
$repoRoot=Split-Path $PSScriptRoot -Parent
Push-Location $repoRoot
$processes=@();$previous=@{}
try {
    if(-not $SettingsPath){
        & powershell -NoProfile -ExecutionPolicy Bypass -File Tests/Run-ApiSmoke.ps1
        if($LASTEXITCODE -ne 0){throw 'Baseline49 API checks failed.'}
        $fixture=Get-ChildItem artifacts -Directory -Filter 'api-smoke-*'|Sort-Object Name|Select-Object -Last 1
        $SettingsPath=Join-Path $fixture.FullName 'smoke-settings.json'
    }
    $SettingsPath=(Resolve-Path -LiteralPath $SettingsPath).Path
    $settings=Get-Content -LiteralPath $SettingsPath -Raw|ConvertFrom-Json
    if($settings.database -notmatch '^BookUs_ApiSmoke_[A-Za-z0-9_]+$'){throw 'Refuse non-smoke DB.'}
    foreach($port in @(5286,7286,7386)){if(Get-NetTCPConnection -LocalPort $port -State Listen -ErrorAction SilentlyContinue){throw "Port $port already in use; script will not stop another application."}}
    $outFolder=Join-Path (Split-Path $SettingsPath -Parent) ('remediation-'+(Get-Date -Format 'yyyyMMdd-HHmmss'))
    New-Item -ItemType Directory -Path $outFolder|Out-Null
    $envValues=@{
        ConnectionStrings__DefaultConnection="Server=(localdb)\MSSQLLocalDB;Database=$($settings.database);Trusted_Connection=True;MultipleActiveResultSets=False;TrustServerCertificate=True"
        Jwt__SigningKey=$settings.jwtSigningKey;UseSqlite='false';Database__Initialize='false';ASPNETCORE_ENVIRONMENT='Development'
        Vnpay__TmnCode='SMOKE';Vnpay__HashSecret=$settings.vnpaySecret;Vnpay__ReturnUrl='https://localhost:7286/api/payments/vnpay/return'
        Media__RootPath=(Join-Path $outFolder 'media')
    }
    foreach($name in $envValues.Keys){$previous[$name]=[Environment]::GetEnvironmentVariable($name,'Process');[Environment]::SetEnvironmentVariable($name,$envValues[$name],'Process')}
    & dotnet build BookUs.slnx -c Release --nologo *> (Join-Path $outFolder 'build.log')
    if($LASTEXITCODE -ne 0){throw "Build failed: $outFolder/build.log"}
    foreach($kind in @('api','razor')){
        $contentRoot=if($kind -eq 'api'){Join-Path $repoRoot 'Backend'}else{$repoRoot}
        $dll=if($kind -eq 'api'){Join-Path $repoRoot 'Backend/bin/Release/net10.0/BookUs.Api.dll'}else{Join-Path $repoRoot 'bin/Release/net10.0/BookUs.dll'}
        $urls=if($kind -eq 'api'){'--urls=https://localhost:7286;http://localhost:5286'}else{'--urls=https://localhost:7386'}
        $processes+=Start-Process dotnet -ArgumentList @('"'+$dll+'"','--contentRoot','"'+$contentRoot+'"',$urls) -WorkingDirectory $contentRoot -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $outFolder "$kind.log") -RedirectStandardError (Join-Path $outFolder "$kind-error.log")
    }
    foreach($url in @('https://localhost:7286/health','https://localhost:7386/Account/Login')){
        $ready=$false
        for($attempt=0;$attempt -lt 40;$attempt++){
            if(@($processes|Where-Object HasExited).Count){throw "Host stopped: $outFolder"}
            try {if((Invoke-WebRequest $url -UseBasicParsing -TimeoutSec 2).StatusCode -eq 200){$ready=$true;break}}catch{Start-Sleep -Milliseconds 300}
        }
        if(-not $ready){throw "Host not ready: $url"}
    }
    & python Tests/remediation_smoke.py --settings $SettingsPath --output $outFolder
    if($LASTEXITCODE -ne 0){throw "Remediation checks failed: $outFolder"}
    Write-Host "Remediation evidence: $outFolder"
} finally {
    foreach($process in $processes){if(-not $process.HasExited){Stop-Process -Id $process.Id}}
    foreach($name in $previous.Keys){[Environment]::SetEnvironmentVariable($name,$previous[$name],'Process')}
    Pop-Location
}
