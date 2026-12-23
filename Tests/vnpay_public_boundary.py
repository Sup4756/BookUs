"""User-triggered tunnel boundary probe; unsigned IPN only, no order or payment creation."""
import argparse,json,ssl,urllib.request,urllib.error,subprocess
from pathlib import Path
parser=argparse.ArgumentParser();parser.add_argument('--confirm-tunnel',action='store_true');parser.add_argument('--transport',choices=['urllib','curl'],default='urllib');parser.add_argument('--output');args=parser.parse_args()
if not args.confirm_tunnel:parser.error('Review the runbook, start the restricted tunnel, then pass --confirm-tunnel. This script never initiates a payment.')
class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self,*args,**kwargs):return None
opener=urllib.request.build_opener(NoRedirect(),urllib.request.HTTPSHandler(context=ssl.create_default_context()))
base='https://footprint-shorty-drove.ngrok-free.dev';passed=0;results=[]
def probe(method,path,expected):
    global passed
    if args.transport=='curl':
        command=['curl.exe','--silent','--show-error','--max-time','15','--request',method,'--write-out','\n%{http_code}','--header','User-Agent: BookUs-IPN-Boundary-Probe/1.0',base+path]
        if method=='HEAD':command.insert(1,'--head')
        result=subprocess.run(command,capture_output=True,timeout=20)
        if result.returncode:raise RuntimeError(f'{method} {path}: curl transport failed (exit {result.returncode}); stop ngrok and investigate.')
        body,_,code=result.stdout.rpartition(b'\n');status=int(code)
    else:
        req=urllib.request.Request(base+path,method=method,headers={'User-Agent':'BookUs-IPN-Boundary-Probe/1.0'})
        try:
            with opener.open(req,timeout=20) as response:status=response.status;body=response.read()
        except urllib.error.HTTPError as error:status=error.code;body=error.read()
    assert status==expected,f'{method} {path}: expected {expected}, got {status}. Stop ngrok and investigate; do not pay.'
    passed+=1;print(f'PASS {method} {path}: {status}')
    results.append({'method':method,'path':path,'status':status})
    return body
for method,path in [('GET','/'),('GET','/health'),('GET','/api/books'),('GET','/api/auth/me'),('GET','/openapi/v1.json'),('GET','/api/admin/orders'),('GET','/api/payments/vnpay/return'),('POST','/api/payments/vnpay/ipn'),('HEAD','/api/payments/vnpay/ipn'),('OPTIONS','/api/payments/vnpay/ipn'),('GET','/api/payments/vnpay/ipn/'),('GET','/api/payments/vnpay/%69pn')]:probe(method,path,404)
response=json.loads(probe('GET','/api/payments/vnpay/ipn',200))
assert response['RspCode']=='97','Unsigned IPN must be rejected, not acknowledged as a payment.'
if args.output:Path(args.output).write_text(json.dumps({'checksPassed':passed,'unsignedIpnCode':response['RspCode'],'transport':args.transport,'tlsVerification':True,'results':results},indent=2),encoding='utf-8')
print(f'BOUNDARY CHECKS PASSED: {passed}; unsigned IPN rejected with 97; no payment initiated.')
