param(
    [ValidateSet('Check','Prepare','Backend','Frontend','Ngrok','All','Stop')][string]$Mode='Check',
    [ValidateSet('Sandbox','Main')][string]$TargetEnvironment='Sandbox',
    [switch]$ConfigurationConfirmed,
    [switch]$NoBrowser
)
$ErrorActionPreference='Stop'
Set-StrictMode -Version 2
$repoRoot=Split-Path $PSScriptRoot -Parent
$taskRoot=Join-Path $repoRoot 'artifacts/vnpay-sandbox-20261222'
if($TargetEnvironment -eq 'Main'){$taskRoot=Join-Path $repoRoot 'artifacts/vnpay-main'}
$backendPort=if($TargetEnvironment -eq 'Main'){7286}else{7296}
$backendUrl="https://localhost:$backendPort"
$stopCommand=if($TargetEnvironment -eq 'Main'){'Stop-BookUs.bat'}else{'Stop-Sandbox.bat'}
$settingsPath=Join-Path $taskRoot 'appsettings.Local.json'
$statePath=Join-Path $taskRoot 'launcher-state.json'
$previous=@{};$ownedApi=$null;$operationLock=$null;$allOwned=$false;$runFolder=$null;$secrets=@();$allReady=$false
. (Join-Path $PSScriptRoot 'SandboxProcess.ps1')
Push-Location $repoRoot
function RandomSecret {
    $bytes=New-Object byte[] 48;$rng=[Security.Cryptography.RandomNumberGenerator]::Create()
    try {$rng.GetBytes($bytes);return [Convert]::ToBase64String($bytes)} finally {$rng.Dispose()}
}
function SetLocalEnvironment($values) {
    foreach($name in $values.Keys){
        if(-not $previous.ContainsKey($name)){$previous[$name]=[Environment]::GetEnvironmentVariable($name,'Process')}
        [Environment]::SetEnvironmentVariable($name,[string]$values[$name],'Process')
    }
}
function RequireFreePort([int]$port) {
    if(Get-NetTCPConnection -LocalPort $port -State Listen -ErrorAction SilentlyContinue){throw "Port $port is occupied. Stop that app yourself; this script will not stop other processes."}
}
function SqlScalar([string]$sql) {
    $connection=New-Object System.Data.SqlClient.SqlConnection($settings.ConnectionStrings.DefaultConnection)
    try {$connection.Open();$command=$connection.CreateCommand();$command.CommandText=$sql;return $command.ExecuteScalar()}finally{$connection.Dispose()}
}
function ReadMainSettings {
    # Match the API's JSON precedence without importing any Sandbox database or JWT settings.
    $result=[pscustomobject]@{
        ConnectionStrings=[pscustomobject]@{};Jwt=[pscustomobject]@{SigningKey=''}
        Vnpay=[pscustomobject]@{TmnCode='';HashSecret='';PaymentUrl='';ReturnUrl='';IpnUrl=''};Bootstrap=[pscustomobject]@{AdminEmail='';AdminPassword=''}
        SandboxCustomer=[pscustomobject]@{Password=''};Sandbox=[pscustomobject]@{IpnUrl=''}
    }
    foreach($file in @('Backend/appsettings.json','appsettings.Local.json','Backend/appsettings.Local.json')){
        $path=Join-Path $repoRoot $file
        if(-not (Test-Path -LiteralPath $path)){continue}
        $json=Get-Content -LiteralPath $path -Raw|ConvertFrom-Json
        foreach($section in @('ConnectionStrings','Jwt','Vnpay','Bootstrap')){
            $value=$json.PSObject.Properties[$section]
            if($null -eq $value){continue}
            foreach($property in $value.Value.PSObject.Properties){
                $result.$section|Add-Member -NotePropertyName $property.Name -NotePropertyValue $property.Value -Force
            }
        }
    }
    $result.Sandbox.IpnUrl=$result.Vnpay.IpnUrl
    return $result
}
function GetApprovedPolicy {
    $path=Join-Path $PSScriptRoot 'vnpay-ipn-policy.json'
    $text=[IO.File]::ReadAllText($path).Replace("`r`n","`n").Trim()
    $sha=[Security.Cryptography.SHA256]::Create()
    try {$hash=[BitConverter]::ToString($sha.ComputeHash([Text.Encoding]::UTF8.GetBytes($text))).Replace('-','')}finally{$sha.Dispose()}
    if($hash -ne 'B4EE5E18A18005492A138F1DE1B23648A69365F1AC0D28E76570F121216855C6'){throw 'IPN traffic policy differs from the reviewed allowlist. Refusing to open any tunnel.'}
    if($TargetEnvironment -eq 'Main'){
        # Preserve every deny rule; only the loopback upstream Host changes.
        $path=Join-Path $taskRoot 'ipn-policy.json'
        [IO.File]::WriteAllText($path,$text.Replace('localhost:7296','localhost:7286'),[Text.UTF8Encoding]::new($false))
    }
    return $path
}
function SetBackendEnvironment {
    SetLocalEnvironment @{
        ConnectionStrings__DefaultConnection=$settings.ConnectionStrings.DefaultConnection;UseSqlite='false';Database__Initialize='false'
        Jwt__SigningKey=$settings.Jwt.SigningKey;Bootstrap__AdminEmail=$settings.Bootstrap.AdminEmail;Bootstrap__AdminPassword=$settings.Bootstrap.AdminPassword
        Vnpay__TmnCode=$settings.Vnpay.TmnCode;Vnpay__HashSecret=$settings.Vnpay.HashSecret;Vnpay__PaymentUrl=$settings.Vnpay.PaymentUrl;Vnpay__ReturnUrl=$settings.Vnpay.ReturnUrl
        Media__RootPath=$(if($TargetEnvironment -eq 'Main'){Join-Path $repoRoot 'wwwroot'}else{Join-Path $taskRoot 'media'});ASPNETCORE_ENVIRONMENT='Development';Logging__LogLevel__Default='Warning'
        'Logging__LogLevel__Microsoft.AspNetCore.Hosting.Diagnostics'='Warning';'Logging__LogLevel__Microsoft.EntityFrameworkCore.Database.Command'='Warning'
    }
}
function SetFrontendEnvironment {
    SetLocalEnvironment @{ConnectionStrings__DefaultConnection='';Jwt__SigningKey='';Bootstrap__AdminPassword='';Vnpay__HashSecret='';Backend__BaseUrl="$backendUrl/";Backend__PublicOrigin="$backendUrl/";ASPNETCORE_ENVIRONMENT='Development';Logging__LogLevel__Default='Warning';'Logging__LogLevel__System.Net.Http.HttpClient'='Warning'}
}
try {
    if($TargetEnvironment -eq 'Main' -and $Mode -eq 'Prepare'){throw 'Prepare is forbidden for BookUs_Demo. No migration or seed was run.'}
    if($Mode -in @('All','Stop','Ngrok')){
        New-Item -ItemType Directory -Path $taskRoot -Force|Out-Null
        try {$operationLock=[IO.File]::Open((Join-Path $taskRoot 'launcher.lock'),[IO.FileMode]::OpenOrCreate,[IO.FileAccess]::ReadWrite,[IO.FileShare]::None)}catch{throw 'Another Start/Stop operation for this environment is running. No services were changed.'}
    }
    if($Mode -eq 'Stop'){
        Stop-SandboxProcesses $statePath $repoRoot
        return
    }
    if($Mode -eq 'Prepare' -and -not (Test-Path -LiteralPath $settingsPath)){
        New-Item -ItemType Directory -Path $taskRoot -Force|Out-Null
        & git check-ignore --quiet -- artifacts/vnpay-sandbox-20261222/appsettings.Local.json
        if($LASTEXITCODE -ne 0){throw 'Private settings must be Git-ignored before writing.'}
        $database='BookUs_VnpaySandbox_'+(Get-Date -Format 'yyyyMMdd_HHmmss')
        $initial=[ordered]@{
            ConnectionStrings=@{DefaultConnection="Server=(localdb)\MSSQLLocalDB;Database=$database;Trusted_Connection=True;MultipleActiveResultSets=False;TrustServerCertificate=True"}
            Jwt=@{SigningKey=(RandomSecret)}
            Bootstrap=@{AdminEmail='admin@vnpay-sandbox.test';AdminPassword=('Aa1!'+[Guid]::NewGuid().ToString('N'))}
            SandboxCustomer=@{Email='customer@vnpay-sandbox.test';Password=('Aa1!'+[Guid]::NewGuid().ToString('N'))}
            Vnpay=@{TmnCode='E1I886RM';HashSecret='';PaymentUrl='https://sandbox.vnpaytest.vn/paymentv2/vpcpay.html';ReturnUrl='https://localhost:7486/Orders/PaymentReturn'}
            Sandbox=@{IpnUrl='https://footprint-shorty-drove.ngrok-free.dev/api/payments/vnpay/ipn'}
        }
        $initial|ConvertTo-Json -Depth 8|Set-Content -LiteralPath $settingsPath -Encoding UTF8
    }
    if($TargetEnvironment -eq 'Main'){
        $settingsPath=Join-Path $repoRoot 'Backend/appsettings.Local.json'
        $settings=ReadMainSettings
    }else{
        if(-not (Test-Path -LiteralPath $settingsPath)){throw 'Run -Mode Prepare first.'}
        $settings=Get-Content -LiteralPath $settingsPath -Raw|ConvertFrom-Json
    }
    Add-Type -AssemblyName System.Data
    $connectionInfo=New-Object System.Data.SqlClient.SqlConnectionStringBuilder($settings.ConnectionStrings.DefaultConnection)
    $databaseAllowed=if($TargetEnvironment -eq 'Main'){$connectionInfo.InitialCatalog -eq 'BookUs_Demo'}else{$connectionInfo.InitialCatalog -match '^BookUs_VnpaySandbox_[0-9]{8}_[0-9]{6}$'}
    if($connectionInfo.DataSource -ne '(localdb)\MSSQLLocalDB' -or -not $databaseAllowed){
        throw 'Database does not match the explicitly selected Main/Sandbox environment.'
    }
    & git check-ignore --quiet -- $settingsPath
    if($LASTEXITCODE -ne 0){throw 'Private settings are not ignored by Git.'}
    $secretPresent=-not [string]::IsNullOrWhiteSpace($settings.Vnpay.HashSecret)
    $secrets=@($settings.Vnpay.HashSecret,$settings.Jwt.SigningKey,$settings.Bootstrap.AdminPassword,$settings.SandboxCustomer.Password,$settings.ConnectionStrings.DefaultConnection)
    if($Mode -eq 'Check'){
        [pscustomobject]@{Environment=$TargetEnvironment;Database=$connectionInfo.InitialCatalog;BackendUrl="$backendUrl/";FrontendUrl='https://localhost:7486/';TmnCode=$settings.Vnpay.TmnCode;HashSecretConfigured=$secretPresent;PaymentUrl=$settings.Vnpay.PaymentUrl;ReturnUrl=$settings.Vnpay.ReturnUrl;IpnUrl=$settings.Sandbox.IpnUrl;PrivateSettingsIgnored=$true}|Format-List
        return
    }
    if($Mode -in @('Backend','Ngrok','All')){
        if(-not $ConfigurationConfirmed -or -not $secretPresent){throw 'Enter HashSecret locally, review -Mode Check, then explicitly pass -ConfigurationConfirmed. Nothing started.'}
        if($settings.Vnpay.TmnCode -ne 'E1I886RM' -or $settings.Vnpay.PaymentUrl -ne 'https://sandbox.vnpaytest.vn/paymentv2/vpcpay.html' -or $settings.Vnpay.ReturnUrl -ne 'https://localhost:7486/Orders/PaymentReturn' -or $settings.Sandbox.IpnUrl -ne 'https://footprint-shorty-drove.ngrok-free.dev/api/payments/vnpay/ipn'){
            throw 'Merchant/URL differs from the reviewed Sandbox configuration. Review the change before starting.'
        }
        if([int](SqlScalar 'SELECT COUNT(*) FROM dbo.__EFMigrationsHistory') -lt 1){throw 'The selected database schema is missing.'}
    }
    if($Mode -in @('All','Ngrok')){
        if((Test-Path -LiteralPath $statePath)){
            $existing=Get-Content -LiteralPath $statePath -Raw|ConvertFrom-Json
            if(@($existing.Processes).Count){throw "A managed $TargetEnvironment receipt already exists. Run $stopCommand first; no existing processes will be adopted or killed."}
        }
        RequireFreePort 4040
        if($Mode -eq 'All'){
            foreach($port in @($backendPort,7486)){RequireFreePort $port}
        }elseif((Invoke-RestMethod "$backendUrl/health" -TimeoutSec 3).status -ne 'ok'){
            throw "Start the selected Backend on $backendUrl before starting its IPN tunnel."
        }
        foreach($tool in @('dotnet','python','ngrok','curl.exe')){Get-Command $tool -ErrorAction Stop|Out-Null}
        $policy=GetApprovedPolicy
        if([Text.Encoding]::UTF8.GetByteCount([string]$settings.Jwt.SigningKey) -lt 32 -or $settings.Jwt.SigningKey.StartsWith('<')){throw 'JWT signing key is missing/invalid; keep a random private key of at least32 bytes.'}
        foreach($migration in Get-ChildItem (Join-Path $repoRoot 'Data/Migrations') -File -Filter '*.cs'|Where-Object {$_.BaseName -match '^[0-9]{14}_' -and $_.Name -notlike '*.Designer.cs'}){
            if([int](SqlScalar ("SELECT COUNT(*) FROM dbo.__EFMigrationsHistory WHERE MigrationId='"+$migration.BaseName.Replace("'","''")+"'")) -ne 1){throw 'The selected database is behind the source migrations. Review its upgrade separately; startup never migrates/seeds.'}
        }
        & git check-ignore --quiet -- $statePath
        if($LASTEXITCODE -ne 0){throw 'Launcher receipt/log directory must be Git-ignored.'}
        $runFolder=Join-Path $taskRoot ('runs/'+(Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
        New-Item -ItemType Directory -Path $runFolder -Force|Out-Null
        $state=[pscustomobject]@{Version=1;Workspace=$repoRoot;Status='Starting';RunDirectory=$runFolder;Processes=@()}
        Save-SandboxState $state $statePath;$allOwned=$true
        Write-Host "$TargetEnvironment database: $($connectionInfo.InitialCatalog). VNPAY gateway: Sandbox. Logs: $runFolder"
        $secrets+=@(Get-SandboxNgrokSecrets (Join-Path $env:LOCALAPPDATA 'ngrok/ngrok.yml'))
        & ngrok config check *> (Join-Path $runFolder 'ngrok-config.log')
        if($LASTEXITCODE -ne 0){throw 'ngrok local configuration is invalid. See ngrok-config.log; no services started.'}
        # ngrok may echo a malformed authtoken on authentication errors; include it in redaction without logging its value.
        $configMatch=[regex]::Match([IO.File]::ReadAllText((Join-Path $runFolder 'ngrok-config.log')),'Valid configuration file at ([^\r\n]+)')
        if($configMatch.Success){$secrets+=@(Get-SandboxNgrokSecrets $configMatch.Groups[1].Value.Trim())}
        if($Mode -eq 'All'){
            foreach($kind in @('Backend','Frontend')){
                $output=Join-Path $runFolder $kind
                & dotnet build (Join-Path $repoRoot "$kind/BookUs.$(if($kind -eq 'Backend'){'Api'}else{'Frontend'}).csproj") -c Release -o $output --nologo *> (Join-Path $runFolder "$kind-build.log")
                if($LASTEXITCODE -ne 0){throw "$kind build failed. See $kind-build.log."}
            }
            SetBackendEnvironment
            $backendRoot=Join-Path $repoRoot 'Backend';$backendDll=Join-Path $runFolder 'Backend/BookUs.Api.dll'
            $process=Start-Process dotnet -ArgumentList @('"'+$backendDll+'"','--contentRoot','"'+$backendRoot+'"',"--urls=$backendUrl",'--Database:Initialize=false') -WorkingDirectory $backendRoot -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $runFolder 'Backend.log') -RedirectStandardError (Join-Path $runFolder 'Backend-error.log')
            $entry=Register-SandboxProcess $state $statePath 'Backend' $process
            Wait-SandboxHealth $entry $backendPort;Write-Host 'Backend HTTPS ready.'
            SetFrontendEnvironment
            $frontendRoot=Join-Path $repoRoot 'Frontend';$frontendDll=Join-Path $runFolder 'Frontend/BookUs.Frontend.dll'
            $process=Start-Process dotnet -ArgumentList @('"'+$frontendDll+'"','--contentRoot','"'+$frontendRoot+'"','--urls=https://localhost:7486') -WorkingDirectory $frontendRoot -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $runFolder 'Frontend.log') -RedirectStandardError (Join-Path $runFolder 'Frontend-error.log')
            $entry=Register-SandboxProcess $state $statePath 'Frontend' $process
            Wait-SandboxHealth $entry 7486;Write-Host 'Frontend HTTPS ready.'
        }
        # Clear API credentials before starting the public tunnel, including when attaching to Visual Studio.
        SetFrontendEnvironment
        $publicUrl=([Uri]$settings.Sandbox.IpnUrl).GetLeftPart([UriPartial]::Authority)
        $process=Start-Process ngrok -ArgumentList @('http',$backendUrl,"--url=$publicUrl",'--traffic-policy-file',('"'+$policy+'"'),'--upstream-tls-verify','--inspect=false','--log=stdout','--log-format=json','--log-level=warn') -WorkingDirectory $repoRoot -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $runFolder 'Ngrok.log') -RedirectStandardError (Join-Path $runFolder 'Ngrok-error.log')
        $entry=Register-SandboxProcess $state $statePath 'Ngrok' $process
        Wait-SandboxTunnel $entry $publicUrl -Upstream $backendUrl;Write-Host 'Restricted ngrok endpoint ready. Checking public boundary...'
        $probe=Start-Process python -ArgumentList @('Tests/vnpay_public_boundary.py','--confirm-tunnel','--transport','curl','--output',('"'+(Join-Path $runFolder 'boundary-results.json')+'"')) -WorkingDirectory $repoRoot -WindowStyle Hidden -PassThru -Wait -RedirectStandardOutput (Join-Path $runFolder 'boundary.log') -RedirectStandardError (Join-Path $runFolder 'boundary-error.log')
        if($probe.ExitCode -ne 0){throw "Public boundary checks failed. See $runFolder/boundary-error.log and boundary.log. The browser will not open."}
        $boundary=Get-Content (Join-Path $runFolder 'boundary-results.json') -Raw|ConvertFrom-Json
        if($boundary.checksPassed -ne 13 -or $boundary.unsignedIpnCode -ne '97'){throw 'Public boundary evidence is incomplete; expected13 PASS and unsigned IPN97.'}
        if(Protect-SandboxLogs $runFolder $secrets){throw 'A private value was detected in service logs. Services will stop and logs will be redacted.'}
        $state.Status='Running';Save-SandboxState $state $statePath
        if($Mode -eq 'All' -and -not $NoBrowser){Start-Process 'https://localhost:7486'}
        $allReady=$true
        Write-Host 'READY:13/13 public checks PASS; unsigned IPN97. Frontend https://localhost:7486'
        Write-Host "Use $stopCommand to stop only this managed session. No transaction has been created."
        return
    }
    if($Mode -eq 'Frontend'){
        RequireFreePort 7486
        # Never inherit API/store/merchant secrets into the frontend process.
        SetFrontendEnvironment
        & dotnet run --project Frontend/BookUs.Frontend.csproj --no-launch-profile --urls=https://localhost:7486
        if($LASTEXITCODE -ne 0){throw 'Frontend exited with an error.'};return
    }
    RequireFreePort $backendPort
    SetBackendEnvironment
    if($Mode -eq 'Backend'){
        Write-Host "$TargetEnvironment database: $($connectionInfo.InitialCatalog). VNPAY gateway: Sandbox."
        & dotnet run --project Backend/BookUs.Api.csproj --no-launch-profile "--urls=$backendUrl"
        if($LASTEXITCODE -ne 0){throw 'Backend exited with an error.'};return
    }
    # Prepare never starts a payment, and deliberately disables merchant credentials even if already entered.
    SetLocalEnvironment @{Vnpay__HashSecret=''}
    & dotnet build Backend/BookUs.Api.csproj -c Release --nologo *> (Join-Path $taskRoot 'build.log')
    if($LASTEXITCODE -ne 0){throw 'Build failed; see the private build.log.'}
    $dll=Join-Path $repoRoot 'Backend/bin/Release/net10.0/BookUs.Api.dll';$backendRoot=Join-Path $repoRoot 'Backend'
    & dotnet $dll --contentRoot $backendRoot --Database:Initialize=true *> (Join-Path $taskRoot 'initialize.log')
    if($LASTEXITCODE -ne 0){throw 'Isolated database initialization failed; see initialize.log.'}
    $images=Join-Path $taskRoot 'media/images';New-Item -ItemType Directory -Path $images -Force|Out-Null
    Get-ChildItem -LiteralPath wwwroot/images|Copy-Item -Destination $images -Recurse -Force
    $ownedApi=Start-Process dotnet -ArgumentList @('"'+$dll+'"','--contentRoot','"'+$backendRoot+'"','--urls=https://localhost:7296') -WorkingDirectory $backendRoot -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $taskRoot 'prepare-api.log') -RedirectStandardError (Join-Path $taskRoot 'prepare-api-error.log')
    $ready=$false
    for($i=0;$i -lt 50;$i++){
        if($ownedApi.HasExited){throw 'Preparation API stopped.'}
        try {if((Invoke-WebRequest https://localhost:7296/health -UseBasicParsing -TimeoutSec 2).StatusCode -eq 200){$ready=$true;break}}catch{Start-Sleep -Milliseconds 300}
    }
    if(-not $ready){throw 'Preparation API unavailable; check dev certificate trust.'}
    & python scripts/prepare_vnpay_catalog.py --settings $settingsPath
    if($LASTEXITCODE -ne 0){throw 'Sandbox catalog preparation failed.'}
    $summary=[ordered]@{Database=$connectionInfo.InitialCatalog;Migrations=[int](SqlScalar 'SELECT COUNT(*) FROM dbo.__EFMigrationsHistory');Books=[int](SqlScalar 'SELECT COUNT(*) FROM dbo.Books');Orders=[int](SqlScalar 'SELECT COUNT(*) FROM dbo.Orders');PaymentTransactions=[int](SqlScalar 'SELECT COUNT(*) FROM dbo.PaymentTransactions');HashSecretNotUsed=$true;GatewayCalled=$false}
    $summary|ConvertTo-Json|Set-Content (Join-Path $taskRoot 'prepared.json') -Encoding UTF8
    $summary|ConvertTo-Json
    Write-Host 'Prepared. Enter HashSecret only in artifacts/vnpay-sandbox-20261222/appsettings.Local.json. No tunnel or transaction has been started.'
}catch{
    $message=$_.Exception.Message
    foreach($secret in $secrets){if(-not [string]::IsNullOrEmpty($secret)){$message=$message.Replace($secret,'[REDACTED]')}}
    [Console]::Error.WriteLine("$TargetEnvironment $Mode failed: $message")
    exit 1
}finally{
    if($allOwned -and -not $allReady){
        try {Stop-SandboxProcesses $statePath $repoRoot}catch{[Console]::Error.WriteLine("Cleanup incomplete. Use $stopCommand; inspect the retained process receipt.")}
        if($runFolder){[void](Protect-SandboxLogs $runFolder $secrets -Redact)}
    }
    if($ownedApi -and -not $ownedApi.HasExited){Stop-Process -Id $ownedApi.Id}
    foreach($name in $previous.Keys){[Environment]::SetEnvironmentVariable($name,$previous[$name],'Process')}
    Pop-Location
    if($operationLock){$operationLock.Dispose()}
}
