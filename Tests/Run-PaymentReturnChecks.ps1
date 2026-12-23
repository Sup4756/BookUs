param([Parameter(Mandatory=$true)][string]$SettingsPath)
$ErrorActionPreference='Stop'
$repoRoot=Split-Path $PSScriptRoot -Parent
$settingsPath=(Resolve-Path -LiteralPath $SettingsPath).Path
$settings=Get-Content -LiteralPath $settingsPath -Raw|ConvertFrom-Json
if($settings.database -notmatch '^BookUs_ApiSmoke_[A-Za-z0-9_]+$'){throw 'Refuse non-smoke database.'}
$outFolder=Join-Path $repoRoot ('artifacts/payment-return-checks-'+(Get-Date -Format 'yyyyMMdd-HHmmss'))
New-Item -ItemType Directory -Path $outFolder|Out-Null
$processes=@();$previous=@{}
Push-Location $repoRoot
try {
    foreach($port in @(7286,7497,9228)){if(Get-NetTCPConnection -LocalPort $port -State Listen -ErrorAction SilentlyContinue){throw "Port $port occupied; not stopping another app."}}
    $values=@{
        ConnectionStrings__DefaultConnection="Server=(localdb)\MSSQLLocalDB;Database=$($settings.database);Trusted_Connection=True;MultipleActiveResultSets=False;TrustServerCertificate=True"
        Jwt__SigningKey=$settings.jwtSigningKey;UseSqlite='false';Database__Initialize='false';ASPNETCORE_ENVIRONMENT='Development'
        Vnpay__TmnCode='SMOKE';Vnpay__HashSecret=$settings.vnpaySecret;Vnpay__PaymentUrl='https://sandbox.vnpaytest.vn/paymentv2/vpcpay.html';Vnpay__ReturnUrl='https://localhost:7497/Orders/PaymentReturn'
        Backend__BaseUrl='https://localhost:7286/';Backend__PublicOrigin='https://localhost:7286/';Logging__LogLevel__Default='Warning';Media__RootPath=(Join-Path $outFolder 'media')
    }
    foreach($name in $values.Keys){$previous[$name]=[Environment]::GetEnvironmentVariable($name,'Process');[Environment]::SetEnvironmentVariable($name,$values[$name],'Process')}
    & dotnet build Backend/BookUs.Api.csproj -c Release --nologo *> (Join-Path $outFolder 'backend-build.log');if($LASTEXITCODE -ne 0){throw 'Backend build failed.'}
    $frontendOutput=Join-Path $outFolder 'frontend-host'
    & dotnet build Frontend/BookUs.Frontend.csproj -c Release -o $frontendOutput --nologo *> (Join-Path $outFolder 'frontend-build.log');if($LASTEXITCODE -ne 0){throw 'Frontend build failed.'}
    foreach($kind in @('Backend','Frontend')){
        if($kind -eq 'Frontend'){foreach($name in @('ConnectionStrings__DefaultConnection','Jwt__SigningKey','Vnpay__HashSecret','Vnpay__TmnCode','Media__RootPath')){[Environment]::SetEnvironmentVariable($name,$null,'Process')}}
        $contentRoot=Join-Path $repoRoot $kind
        $dll=if($kind -eq 'Backend'){Join-Path $contentRoot 'bin/Release/net10.0/BookUs.Api.dll'}else{Join-Path $frontendOutput 'BookUs.Frontend.dll'}
        $port=if($kind -eq 'Backend'){7286}else{7497}
        $processes+=Start-Process dotnet -ArgumentList @('"'+$dll+'"','--contentRoot','"'+$contentRoot+'"',"--urls=https://localhost:$port") -WorkingDirectory $contentRoot -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $outFolder "$kind.log") -RedirectStandardError (Join-Path $outFolder "$kind-error.log")
    }
    foreach($port in @(7286,7497)){
        $ready=$false
        for($i=0;$i -lt 50;$i++){
            if(@($processes|Where-Object HasExited).Count){throw 'Owned test host stopped.'}
            try {if((Invoke-WebRequest "https://localhost:$port/health" -UseBasicParsing -TimeoutSec 2).StatusCode -eq 200){$ready=$true;break}}catch{Start-Sleep -Milliseconds 250}
        }
        if(-not $ready){throw 'Test host unavailable.'}
    }
    & python Tests/payment_return_checks.py --settings $settingsPath --output $outFolder
    if($LASTEXITCODE -ne 0){throw "PaymentReturn checks failed: $outFolder"}
    Write-Host "Evidence: $outFolder"
}finally{
    foreach($p in $processes){if(-not $p.HasExited){Stop-Process -Id $p.Id}}
    foreach($name in $previous.Keys){[Environment]::SetEnvironmentVariable($name,$previous[$name],'Process')}
    Pop-Location
}
