param([Parameter(Mandatory=$true)][string]$ContextPath)
$ErrorActionPreference='Stop'
$context=Get-Content -LiteralPath $ContextPath -Raw|ConvertFrom-Json
$outFolder=Split-Path (Resolve-Path -LiteralPath $ContextPath).Path -Parent
$edgePath='C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe'
if(-not (Test-Path -LiteralPath $edgePath)){throw 'Edge is required for this local visual probe.'}
if(Get-NetTCPConnection -LocalPort 9227 -State Listen -ErrorAction SilentlyContinue){throw 'CDP port occupied; not touching another browser.'}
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
try {
    $profile=Join-Path $outFolder 'edge-profile'
    $browserArgs=@('--headless','--no-first-run','--no-default-browser-check','--disable-background-networking','--disable-extensions','--disable-sync','--remote-debugging-port=9227',('--user-data-dir="'+$profile+'"'),'about:blank')
    $browser=Start-Process -FilePath $edgePath -ArgumentList $browserArgs -WindowStyle Hidden -PassThru -RedirectStandardError (Join-Path $outFolder 'edge-error.log')
    $target=$null;for($attempt=0;$attempt -lt 30;$attempt++){if($browser.HasExited){throw 'Owned browser exited before CDP became ready.'};try{$targets=Invoke-RestMethod http://127.0.0.1:9227/json/list -TimeoutSec 1;$target=$targets|Where-Object type -eq 'page'|Select-Object -First 1;if($target){break}}catch{};Start-Sleep -Milliseconds 200}
    if(-not $target){throw 'Headless Edge did not start.'}
    $socket=[Net.WebSockets.ClientWebSocket]::new();$socket.ConnectAsync([Uri]$target.webSocketDebuggerUrl,[Threading.CancellationToken]::None).GetAwaiter().GetResult()
    [void](Cdp 'Network.enable');[void](Cdp 'Page.enable')
    [void](Cdp 'Network.setCookie' @{name='BookUs.Frontend.Session';value=$context.cookie;url='https://localhost:7486/';httpOnly=$true;secure=$true;sameSite='Lax'})
    [void](Cdp 'Emulation.setDeviceMetricsOverride' @{width=1280;height=900;deviceScaleFactor=1;mobile=$false})
    Navigate 'https://localhost:7486/Checkout'
    $selection=Eval "(()=>{const saved=document.getElementById('saved-address');const option=[...saved.options].find(x=>x.textContent.includes('Browser address'));if(!option)return null;saved.value=option.value;saved.dispatchEvent(new Event('change',{bubbles:true}));return document.getElementById('Input_Address').value;})()"
    if($selection -ne 'Browser address'){throw 'Saved address selection did not update the actual checkout inputs.'}
    Shot 'checkout-desktop.png'
    [void](Cdp 'Emulation.setDeviceMetricsOverride' @{width=390;height=844;deviceScaleFactor=1;mobile=$true})
    Navigate 'https://localhost:7486/Books'
    $overflow=Eval 'document.documentElement.scrollWidth > innerWidth + 1'
    if($overflow){throw 'Catalog overflows at390px.'}
    Shot 'catalog-mobile.png'
    @{savedAddressSelection=$true;catalogMobileNoHorizontalOverflow=$true;desktopWidth=1280;mobileWidth=390}|ConvertTo-Json|Set-Content (Join-Path $outFolder 'browser-results.json') -Encoding UTF8
    Write-Host 'PASS actual Edge: saved address change event, desktop checkout, mobile catalog.'
} finally {
    if($socket){try{[void](Cdp 'Browser.close')}catch{};$socket.Dispose()}
    if($browser -and -not $browser.HasExited){Stop-Process -Id $browser.Id}
}
