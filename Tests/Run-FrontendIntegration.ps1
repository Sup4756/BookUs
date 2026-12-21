param([string]$SettingsPath)
$ErrorActionPreference='Stop'
$repoRoot=Split-Path $PSScriptRoot -Parent
Push-Location $repoRoot
$processes=@();$previous=@{}
try {
    if(-not $SettingsPath){
        & powershell -NoProfile -ExecutionPolicy Bypass -File Tests/Run-BackendRemediation.ps1
        if($LASTEXITCODE -ne 0){throw 'Baseline API/remediation checks failed.'}
        $fixture=Get-ChildItem artifacts -Directory -Filter 'api-smoke-*'|Sort-Object Name|Select-Object -Last 1
        $SettingsPath=Join-Path $fixture.FullName 'smoke-settings.json'
    }
    $SettingsPath=(Resolve-Path -LiteralPath $SettingsPath).Path;$settings=Get-Content -LiteralPath $SettingsPath -Raw|ConvertFrom-Json
    if($settings.database -notmatch '^BookUs_ApiSmoke_[A-Za-z0-9_]+$'){throw 'Refuse non-smoke database.'}
    foreach($port in @(7286,7486)){if(Get-NetTCPConnection -LocalPort $port -State Listen -ErrorAction SilentlyContinue){throw "Port $port occupied; not stopping another app."}}
    $outFolder=Join-Path (Split-Path $SettingsPath -Parent) ('frontend-'+(Get-Date -Format 'yyyyMMdd-HHmmss'));New-Item -ItemType Directory -Path $outFolder|Out-Null
    $mediaImages=Join-Path $outFolder 'media/images';New-Item -ItemType Directory -Path $mediaImages -Force|Out-Null
    Get-ChildItem -LiteralPath wwwroot/images | Copy-Item -Destination $mediaImages -Recurse
    $envValues=@{
        ConnectionStrings__DefaultConnection="Server=(localdb)\MSSQLLocalDB;Database=$($settings.database);Trusted_Connection=True;MultipleActiveResultSets=False;TrustServerCertificate=True"
        Jwt__SigningKey=$settings.jwtSigningKey;Jwt__AccessMinutes='1';UseSqlite='false';Database__Initialize='false';ASPNETCORE_ENVIRONMENT='Development'
        Backend__BaseUrl='https://localhost:7286/';Backend__PublicOrigin='https://localhost:7286/';NodeTrail__WebUrl='https://nodetrail.example.test/'
        Vnpay__TmnCode='SMOKE';Vnpay__HashSecret=$settings.vnpaySecret;Vnpay__ReturnUrl='https://localhost:7486/Orders/PaymentReturn'
        Media__RootPath=(Join-Path $outFolder 'media');DataProtection__KeyPath=(Join-Path $outFolder 'frontend-keys')
    }
    foreach($name in $envValues.Keys){$previous[$name]=[Environment]::GetEnvironmentVariable($name,'Process');[Environment]::SetEnvironmentVariable($name,$envValues[$name],'Process')}
    & dotnet build BookUs.slnx -c Release --nologo *> (Join-Path $outFolder 'build.log');if($LASTEXITCODE -ne 0){throw 'Build failed.'}
    foreach($kind in @('Backend','Frontend')){
        if($kind -eq 'Frontend'){
            foreach($name in @('ConnectionStrings__DefaultConnection','Jwt__SigningKey','Jwt__AccessMinutes','UseSqlite','Database__Initialize','Vnpay__TmnCode','Vnpay__HashSecret','Vnpay__ReturnUrl','Media__RootPath')){[Environment]::SetEnvironmentVariable($name,$null,'Process')}
        }
        $contentRoot=Join-Path $repoRoot $kind;$assembly=if($kind -eq 'Backend'){'BookUs.Api.dll'}else{'BookUs.Frontend.dll'};$port=if($kind -eq 'Backend'){7286}else{7486}
        $dll=Join-Path $contentRoot "bin/Release/net10.0/$assembly"
        $processes+=Start-Process dotnet -ArgumentList @('"'+$dll+'"','--contentRoot','"'+$contentRoot+'"',"--urls=https://localhost:$port") -WorkingDirectory $contentRoot -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $outFolder "$kind.log") -RedirectStandardError (Join-Path $outFolder "$kind-error.log")
    }
    foreach($port in @(7286,7486)){
        $ready=$false;for($attempt=0;$attempt -lt 50;$attempt++){
            if(@($processes|Where-Object HasExited).Count){throw "Host stopped: $outFolder"}
            try {if((Invoke-WebRequest "https://localhost:$port/health" -UseBasicParsing -TimeoutSec 2).StatusCode -eq 200){$ready=$true;break}}catch{Start-Sleep -Milliseconds 300}
        };if(-not $ready){throw "Host not ready: $port"}
    }
    & python Tests/frontend_integration.py --settings $SettingsPath --output $outFolder
    if($LASTEXITCODE -ne 0){throw "Frontend checks failed: $outFolder"}
    Write-Host "Frontend evidence: $outFolder"
} finally {
    foreach($process in $processes){if(-not $process.HasExited){Stop-Process -Id $process.Id}}
    foreach($name in $previous.Keys){[Environment]::SetEnvironmentVariable($name,$previous[$name],'Process')}
    Pop-Location
}
