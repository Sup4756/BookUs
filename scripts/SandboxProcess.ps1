# Local Sandbox process receipts. No process-name/port-based termination.
function Get-SandboxNgrokSecrets([string]$ConfigPath) {
    $values=@()
    foreach($name in @('NGROK_AUTHTOKEN','NGROK_API_KEY')){
        $value=[Environment]::GetEnvironmentVariable($name,'Process')
        if(-not [string]::IsNullOrEmpty($value)){$values+=@($value)}
    }
    if(Test-Path -LiteralPath $ConfigPath){
        $text=[IO.File]::ReadAllText($ConfigPath)
        foreach($match in [regex]::Matches($text,'(?m)^\s*(?:authtoken|api_key):\s*["'']?([^\s"''#]+)')){$values+=@($match.Groups[1].Value)}
    }
    return $values
}
function Get-SandboxIdentity([int]$ProcessId) {
    $process=Get-Process -Id $ProcessId -ErrorAction SilentlyContinue
    if(-not $process){return $null}
    return [pscustomobject]@{Pid=$process.Id;StartTimeUtcTicks=[string]$process.StartTime.ToUniversalTime().Ticks;ExecutablePath=[IO.Path]::GetFullPath($process.Path)}
}
function Save-SandboxState($State,[string]$Path) {
    [IO.File]::WriteAllText($Path,($State|ConvertTo-Json -Depth 8),[Text.UTF8Encoding]::new($false))
}
function Register-SandboxProcess($State,[string]$StatePath,[string]$Service,$Process) {
    try {
        $identity=Get-SandboxIdentity $Process.Id
        if(-not $identity){throw "$Service exited before its process identity could be saved."}
        $entry=[pscustomobject]@{Service=$Service;Pid=$identity.Pid;StartTimeUtcTicks=$identity.StartTimeUtcTicks;ExecutablePath=$identity.ExecutablePath}
        $State.Processes=@($State.Processes)+@($entry)
        Save-SandboxState $State $StatePath
        return $entry
    }catch{
        if(-not $Process.HasExited){$Process.Kill();[void]$Process.WaitForExit(5000)}
        throw
    }
}
function Test-SandboxIdentity($Entry) {
    $actual=Get-SandboxIdentity ([int]$Entry.Pid)
    return $actual -and $actual.StartTimeUtcTicks -ceq [string]$Entry.StartTimeUtcTicks -and
        [string]::Equals($actual.ExecutablePath,[string]$Entry.ExecutablePath,[StringComparison]::OrdinalIgnoreCase)
}
function Stop-SandboxProcesses([string]$StatePath,[string]$Workspace) {
    if(-not (Test-Path -LiteralPath $StatePath)){Write-Host 'No managed BookUs session for this environment. No process was stopped.';return}
    $state=Get-Content -LiteralPath $StatePath -Raw|ConvertFrom-Json
    if($state.Version -ne 1 -or -not [string]::Equals([IO.Path]::GetFullPath($state.Workspace),[IO.Path]::GetFullPath($Workspace),[StringComparison]::OrdinalIgnoreCase)){
        throw 'Launcher receipt belongs to another workspace or has an unsupported format. No process was stopped.'
    }
    $remaining=@();$entries=@($state.Processes);[array]::Reverse($entries)
    if($entries.Count -eq 0){Write-Host 'Managed BookUs session is already stopped. No process was stopped.'}
    foreach($entry in $entries){
        if($entry.Service -notin @('Backend','Frontend','Ngrok')){throw 'Unknown service in launcher receipt. Refusing to stop it.'}
        try {$matches=Test-SandboxIdentity $entry}
        catch{$remaining+=@($entry);Write-Warning "Cannot verify $($entry.Service) PID $($entry.Pid); not stopped, receipt retained.";continue}
        if(-not $matches){
            Write-Host "Skip $($entry.Service) PID $($entry.Pid): exited, stale or reused; no matching process was stopped."
            continue
        }
        try {
            $process=Get-Process -Id $entry.Pid -ErrorAction Stop
            Stop-Process -Id $entry.Pid -ErrorAction Stop
            if(-not $process.WaitForExit(5000)){throw 'Process did not exit.'}
            Write-Host "Stopped $($entry.Service) PID $($entry.Pid)."
        }catch{$remaining+=@($entry);Write-Warning "Could not stop $($entry.Service) PID $($entry.Pid); receipt retained."}
    }
    $state.Processes=@($remaining);$state.Status=if($remaining.Count){'StopIncomplete'}else{'Stopped'}
    Save-SandboxState $state $StatePath
    if($remaining.Count){throw 'Some owned services could not be stopped. Check the retained receipt; unrelated processes were not stopped.'}
}
function Test-SandboxListener($Entry,[int]$Port) {
    $listeners=@(Get-NetTCPConnection -LocalPort $Port -State Listen -ErrorAction SilentlyContinue)
    return $listeners.Count -gt 0 -and @($listeners|Where-Object { $_.OwningProcess -ne $Entry.Pid -or $_.LocalAddress -notin @('127.0.0.1','::1') }).Count -eq 0
}
function Wait-SandboxHealth($Entry,[int]$Port,[int]$TimeoutSeconds=60) {
    $deadline=[DateTime]::UtcNow.AddSeconds($TimeoutSeconds)
    while([DateTime]::UtcNow -lt $deadline){
        if(-not (Test-SandboxIdentity $Entry)){throw "$($Entry.Service) exited during startup. See its service logs."}
        try {
            if((Test-SandboxListener $Entry $Port) -and (Invoke-RestMethod "https://localhost:$Port/health" -TimeoutSec 2).status -eq 'ok'){return}
        }catch{ }
        Start-Sleep -Milliseconds 250
    }
    throw "$($Entry.Service) HTTPS health did not become ready on loopback port $Port. Check service logs, port ownership and trusted development certificate."
}
function Wait-SandboxTunnel($Entry,[string]$PublicUrl,[int]$TimeoutSeconds=60,[string]$Upstream='https://localhost:7296') {
    $deadline=[DateTime]::UtcNow.AddSeconds($TimeoutSeconds)
    while([DateTime]::UtcNow -lt $deadline){
        if(-not (Test-SandboxIdentity $Entry)){throw 'Ngrok exited during startup. See ngrok logs; check account/domain/policy/TLS, never remove the policy to retry.'}
        try {
            if(Test-SandboxListener $Entry 4040){
                $response=Invoke-RestMethod http://127.0.0.1:4040/api/tunnels -TimeoutSec 2
                $matches=@($response.tunnels|Where-Object {$_.public_url.TrimEnd('/') -eq $PublicUrl.TrimEnd('/') -and $_.config.addr.TrimEnd('/') -eq $Upstream.TrimEnd('/') -and $_.config.inspect -eq $false})
                if($matches.Count -eq 1){return}
            }
        }catch{ }
        Start-Sleep -Milliseconds 250
    }
    throw 'Ngrok endpoint did not become ready with the expected HTTPS upstream/inspect=false. Local ngrok API must listen on loopback4040. Check logs/account/domain.'
}
function Protect-SandboxLogs([string]$Directory,[string[]]$Secrets,[switch]$Redact) {
    $found=$false
    foreach($file in Get-ChildItem -LiteralPath $Directory -File -Filter '*.log'){
        $stream=[IO.File]::Open($file.FullName,[IO.FileMode]::Open,[IO.FileAccess]::Read,[IO.FileShare]::ReadWrite)
        $reader=[IO.StreamReader]::new($stream)
        try {$text=$reader.ReadToEnd()}finally{$reader.Dispose()}
        $changed=$false
        foreach($secret in $Secrets){
            if(-not [string]::IsNullOrEmpty($secret) -and $text.Contains($secret)){$found=$true;$changed=$true;$text=$text.Replace($secret,'[REDACTED]')}
        }
        if($Redact -and $changed){[IO.File]::WriteAllText($file.FullName,$text,[Text.UTF8Encoding]::new($false))}
    }
    return $found
}
