param()
$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path $PSScriptRoot -Parent
Push-Location $repoRoot
$apiProcess = $null
$previousEnvironment = @{}
try {
    Get-Command dotnet, python -ErrorAction Stop | Out-Null
    if (Get-NetTCPConnection -LocalPort 7286 -State Listen -ErrorAction SilentlyContinue) {
        throw 'Port 7286 đang được sử dụng. Dừng API trước khi chạy smoke; script không dừng ứng dụng khác.'
    }
    $stamp = Get-Date -Format 'yyyyMMdd_HHmmss_fff'
    $taskFolder = Join-Path $repoRoot "artifacts/api-smoke-$stamp"
    New-Item -ItemType Directory -Path $taskFolder | Out-Null
    $randomBytes = New-Object byte[] 48
    $rng = [Security.Cryptography.RandomNumberGenerator]::Create()
    try { $rng.GetBytes($randomBytes) } finally { $rng.Dispose() }
    $settings = @{
        database = "BookUs_ApiSmoke_$stamp"
        email = 'bootstrap@api-smoke.test'
        password = 'Aa1!' + [Guid]::NewGuid().ToString('N')
        jwtSigningKey = [Convert]::ToBase64String($randomBytes)
        vnpaySecret = [Guid]::NewGuid().ToString('N')
    }
    $settingsPath = Join-Path $taskFolder 'smoke-settings.json'
    $settings | ConvertTo-Json | Set-Content -LiteralPath $settingsPath -Encoding UTF8
    $environment = @{
        ConnectionStrings__DefaultConnection = "Server=(localdb)\MSSQLLocalDB;Database=$($settings.database);Trusted_Connection=True;MultipleActiveResultSets=False;TrustServerCertificate=True"
        Bootstrap__AdminEmail = $settings.email
        Bootstrap__AdminPassword = $settings.password
        Jwt__SigningKey = $settings.jwtSigningKey
        ASPNETCORE_ENVIRONMENT = 'Development'
        Vnpay__TmnCode = 'SMOKE'
        Vnpay__HashSecret = $settings.vnpaySecret
        Vnpay__ReturnUrl = 'https://localhost:7286/api/payments/vnpay/return'
    }
    foreach ($name in $environment.Keys) {
        $previousEnvironment[$name] = [Environment]::GetEnvironmentVariable($name, 'Process')
        [Environment]::SetEnvironmentVariable($name, $environment[$name], 'Process')
    }
    & dotnet build Backend/BookUs.Api.csproj -c Release --nologo *> (Join-Path $taskFolder 'build.log')
    if ($LASTEXITCODE -ne 0) { throw "Build thất bại: $taskFolder/build.log" }
    $apiDll = Join-Path $repoRoot 'Backend/bin/Release/net10.0/BookUs.Api.dll'
    $backendRoot = Join-Path $repoRoot 'Backend'
    & dotnet $apiDll --contentRoot $backendRoot --Database:Initialize=true *> (Join-Path $taskFolder 'initialize.log')
    if ($LASTEXITCODE -ne 0) { throw "Initialize test DB thất bại: $taskFolder/initialize.log" }
    $apiProcess = Start-Process dotnet -ArgumentList @('"' + $apiDll + '"', '--contentRoot', '"' + $backendRoot + '"', '--urls=https://localhost:7286') `
        -WorkingDirectory $backendRoot -WindowStyle Hidden -PassThru `
        -RedirectStandardOutput (Join-Path $taskFolder 'runtime.log') -RedirectStandardError (Join-Path $taskFolder 'runtime-error.log')
    $ready = $false
    for ($attempt = 0; $attempt -lt 30; $attempt++) {
        if ($apiProcess.HasExited) { throw "API dừng sớm: $taskFolder/runtime-error.log" }
        try {
            $response = Invoke-WebRequest https://localhost:7286/health -UseBasicParsing -TimeoutSec 2
            if ($response.StatusCode -eq 200) { $ready = $true; break }
        } catch { Start-Sleep -Milliseconds 500 }
    }
    if (-not $ready) { throw 'API chưa sẵn sàng. Kiểm tra HTTPS dev certificate và log runtime.' }
    foreach ($phase in @('core', 'payment', 'edges')) {
        & python Tests/api_smoke.py --settings $settingsPath --phase $phase
        if ($LASTEXITCODE -ne 0) { throw "Smoke $phase thất bại. Bằng chứng: $taskFolder" }
    }
    Write-Host "PASS: 49 API checks. Isolated SQL Server database: $($settings.database)"
    Write-Host "Bằng chứng: $taskFolder. Không gọi VNPAY thật; không xóa DB kiểm thử."
} finally {
    if ($apiProcess -and -not $apiProcess.HasExited) { Stop-Process -Id $apiProcess.Id }
    foreach ($name in $previousEnvironment.Keys) {
        [Environment]::SetEnvironmentVariable($name, $previousEnvironment[$name], 'Process')
    }
    Pop-Location
}
