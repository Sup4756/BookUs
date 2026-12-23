param([Parameter(Mandatory=$true)][string]$ContextPath)
$ErrorActionPreference='Stop'
$context=Get-Content -LiteralPath $ContextPath -Raw|ConvertFrom-Json
$outFolder=Split-Path (Resolve-Path -LiteralPath $ContextPath).Path -Parent
$edgePath='C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe'
if(-not (Test-Path -LiteralPath $edgePath)){throw 'Edge is required for this local visual probe.'}
if(Get-NetTCPConnection -LocalPort 9228 -State Listen -ErrorAction SilentlyContinue){throw 'CDP port occupied; not touching another browser.'}
$browser=$null;$socket=$null;$script:sequence=0
function Cdp([string]$method,[hashtable]$parameters=@{}){
    $script:sequence++;$id=$script:sequence
    $message=@{id=$id;method=$method;params=$parameters}|ConvertTo-Json -Depth 15 -Compress
    $bytes=[Text.Encoding]::UTF8.GetBytes($message)
    $cancel=[Threading.CancellationTokenSource]::new(30000)
    try {
        $socket.SendAsync([ArraySegment[byte]]::new($bytes),[Net.WebSockets.WebSocketMessageType]::Text,$true,$cancel.Token).GetAwaiter().GetResult()
        do {
            $stream=[IO.MemoryStream]::new();$buffer=New-Object byte[] 65536
            try {
                do {$received=$socket.ReceiveAsync([ArraySegment[byte]]::new($buffer),$cancel.Token).GetAwaiter().GetResult();$stream.Write($buffer,0,$received.Count)}until($received.EndOfMessage)
                $answer=[Text.Encoding]::UTF8.GetString($stream.ToArray())|ConvertFrom-Json
            } finally {$stream.Dispose()}
        }until($answer.id -eq $id)
        if($answer.error){throw "CDP $method failed: $($answer.error.message)"};return $answer.result
    } finally {$cancel.Dispose()}
}
function Eval([string]$expression){$result=Cdp 'Runtime.evaluate' @{expression=$expression;returnByValue=$true;awaitPromise=$true};if($result.exceptionDetails){throw 'Browser JavaScript evaluation failed.'};return $result.result.value}
function Navigate([string]$url){[void](Cdp 'Page.navigate' @{url=$url});for($attempt=0;$attempt -lt 80;$attempt++){Start-Sleep -Milliseconds 150;if((Eval 'document.readyState') -eq 'complete'){[void](Eval 'document.fonts.ready.then(()=>true)');return}};throw 'Browser page load timed out.'}
function Shot([string]$name){$shot=Cdp 'Page.captureScreenshot' @{format='png';captureBeyondViewport=$false};[IO.File]::WriteAllBytes((Join-Path $outFolder $name),[Convert]::FromBase64String($shot.data))}

function WaitState([string]$state){
    for($i=0;$i -lt 70;$i++){if((Eval 'document.querySelector(".payment-return")?.dataset.state') -eq $state){return};Start-Sleep -Milliseconds 150}
    throw "Unexpected result state; wanted $state"
}
try {
    $profile=Join-Path $outFolder 'payment-edge-profile'
    $browser=Start-Process -FilePath $edgePath -ArgumentList @('--headless','--no-first-run','--no-default-browser-check','--disable-background-networking','--disable-extensions','--disable-sync','--remote-debugging-port=9228',('--user-data-dir="'+$profile+'"'),'about:blank') -WindowStyle Hidden -PassThru -RedirectStandardError (Join-Path $outFolder 'payment-edge-error.log')
    $target=$null
    for($i=0;$i -lt 40;$i++){try {$targets=Invoke-RestMethod http://127.0.0.1:9228/json/list -TimeoutSec 1;$target=$targets|Where-Object type -eq 'page'|Select-Object -First 1;if($target){break}}catch{};Start-Sleep -Milliseconds 150}
    if(-not $target){throw 'Owned Edge did not start.'}
    $socket=[Net.WebSockets.ClientWebSocket]::new();$socket.ConnectAsync([Uri]$target.webSocketDebuggerUrl,[Threading.CancellationToken]::None).GetAwaiter().GetResult()
    [void](Cdp 'Network.enable');[void](Cdp 'Page.enable')
    [void](Cdp 'Network.setCookie' @{name='BookUs.Frontend.Session';value=$context.cookie;url='https://localhost:7497/';httpOnly=$true;secure=$true;sameSite='Lax'})
    $results=@()
    foreach($width in @(1440,390,320)){
        [void](Cdp 'Emulation.setDeviceMetricsOverride' @{width=$width;height=1000;deviceScaleFactor=1;mobile=($width -lt 600)})
        foreach($case in @(@{name='success';id=$context.paid},@{name='failed';id=$context.failed},@{name='cancelled';id=$context.cancelled},@{name='pending';id=$context.pending},@{name='unavailable';id=9223372036854775807})){
            Navigate ("https://localhost:7497/Orders/PaymentReturn?orderId="+$case.id);WaitState $case.name
            $measurement=Eval '(()=>{const c=document.querySelector(".payment-return__code");return {pageFits:document.documentElement.scrollWidth<=innerWidth+1,codeFits:!c||c.scrollWidth<=c.clientWidth+1,codeWhiteSpace:c?getComputedStyle(c).whiteSpace:null,heading:document.querySelector("h1").innerText,bodyFont:getComputedStyle(document.body).fontFamily,buttonTargets:[...document.querySelectorAll(".payment-return .btn")].every(x=>x.getBoundingClientRect().height>=42)};})()'
            if(-not $measurement.pageFits -or -not $measurement.codeFits -or -not $measurement.buttonTargets){throw "Responsive result failed: $width $($case.name)"}
            if($measurement.codeWhiteSpace -and $measurement.codeWhiteSpace -ne 'nowrap'){throw 'Order code must stay on one line.'}
            Shot ("payment-"+$case.name+"-"+$width+".png")
            $results+=@{state=$case.name;width=$width;measurement=$measurement}
        }
    }
    [void](Cdp 'Emulation.setDeviceMetricsOverride' @{width=1440;height=1000;deviceScaleFactor=1;mobile=$false})
    Navigate ("https://localhost:7497/Orders/PaymentReturn?orderId="+$context.pending);WaitState 'pending'
    [void](Eval 'window.__pollReads=[];window.__originalFetch=window.fetch;window.fetch=(url,options)=>{if(String(url).includes("handler=Status"))window.__pollReads.push(options?.method||"GET");return window.__originalFetch(url,options);};true')
    $deadline=[DateTime]::UtcNow.AddSeconds(43);$bounded=$false
    while([DateTime]::UtcNow -lt $deadline){
        $bounded=Eval 'window.__pollReads.length===6 && document.querySelector("[data-check-payment]").disabled && document.querySelector("[data-poll-message]").textContent.startsWith("Ch\u01b0a c\u00f3 k\u1ebft qu\u1ea3 m\u1edbi")'
        if($bounded){break};Start-Sleep -Milliseconds 1000
    }
    $pollEvidence=Eval '({reads:window.__pollReads,message:document.querySelector("[data-poll-message]")?.textContent,disabled:document.querySelector("[data-check-payment]")?.disabled,resources:performance.getEntriesByType("resource").filter(x=>x.name.includes("payment-return")||x.name.includes("handler=Status")).map(x=>({name:x.name,status:x.responseStatus}))})'
    $pollEvidence|ConvertTo-Json -Depth 6|Set-Content (Join-Path $outFolder 'poll-evidence.json') -Encoding UTF8
    if(-not $bounded -or -not (Eval 'window.__pollReads.every(x=>x==="GET")')){throw 'Polling did not stop at six read-only requests.'}
    Navigate ("https://localhost:7497/Orders/PaymentReturn?orderId="+$context.pending);WaitState 'pending'
    $ipn=Invoke-RestMethod ("https://localhost:7286/api/payments/vnpay/ipn?"+$context.pendingIpn)
    if($ipn.RspCode -ne '00'){throw 'Isolated fixture IPN was rejected.'}
    WaitState 'success'
    Shot 'payment-poll-transition.png'
    @{screens=$results;boundedPollingSixGets=$true;pollingStopsAtLimit=$true;authenticatedPendingToPaid=$true;certificateVerificationDisabled=$false}|ConvertTo-Json -Depth 10|Set-Content (Join-Path $outFolder 'payment-browser-results.json') -Encoding UTF8
    Write-Host 'PASS Edge: five states at1440/390/320px; unbroken code, six GET maximum, pending-to-paid refresh.'
}finally{
    if($socket){try{[void](Cdp 'Browser.close')}catch{};$socket.Dispose()}
    if($browser -and -not $browser.HasExited){Stop-Process -Id $browser.Id}
}
