"""Offline configuration/launcher checks. Never start ngrok or make a payment."""
import json,re,subprocess,sys
from pathlib import Path

root=Path(__file__).resolve().parents[1];out=root/'artifacts/vnpay-sandbox-20261222';checks=0
def check(condition,name):
    global checks
    assert condition,name
    checks+=1;print('PASS '+name,flush=True)
policy=json.loads((root/'scripts/vnpay-ipn-policy.json').read_text())
rules=policy['on_http_request'];deny=rules[0]
check(deny['actions']==[{'type':'deny','config':{'status_code':404}}],'unexpected Internet requests terminate with 404')
clauses=[]
for term in deny['expressions'][0].split('||'):
    match=re.fullmatch(r"\s*(req\.method|req\.url\.(?:path|raw_path|scheme)) != '([^']*)'\s*",term)
    assert match,'Unreviewed policy expression; update checks before using it.'
    clauses.append(match.groups())
check(len(clauses)==4,'policy constrains method, parsed path, raw path and HTTPS')
def blocked(method,path,raw=None,scheme='https'):
    request={'req.method':method,'req.url.path':path,'req.url.raw_path':path if raw is None else raw,'req.url.scheme':scheme}
    return any(request[key]!=value for key,value in clauses)
check(not blocked('GET','/api/payments/vnpay/ipn'),'only exact HTTPS GET IPN is allowed by the policy expression')
for method,path in [('GET','/'),('GET','/health'),('GET','/api/books'),('GET','/api/auth/me'),('GET','/openapi/v1.json'),('GET','/api/admin/orders'),('GET','/api/payments/vnpay/return'),('POST','/api/payments/vnpay/ipn'),('HEAD','/api/payments/vnpay/ipn'),('OPTIONS','/api/payments/vnpay/ipn'),('GET','/api/payments/vnpay/ipn/'),('GET','/API/payments/vnpay/ipn')]:
    check(blocked(method,path),f'policy denies {method} {path}')
check(blocked('GET','/api/payments/vnpay/ipn',raw='/api/payments/vnpay/%69pn'),'encoded aliases do not broaden the route')
check(blocked('GET','/api/payments/vnpay/ipn',scheme='http'),'public HTTP IPN is denied')
check(rules[1]['actions']==[{'type':'add-headers','config':{'headers':{'host':'localhost:7296'}}}],'upstream Host matches Backend AllowedHosts without allowing public Backend hosts')
# Agent schema parsing is local; it is not proof that a cloud plan accepts/enforces the policy.
validation=out/'ngrok-validation.json'
validation.write_text(json.dumps({'version':'3','endpoints':[{'name':'bookus-vnpay-ipn','url':'https://footprint-shorty-drove.ngrok-free.dev','upstream':{'url':'https://localhost:7296'},'traffic_policy':policy}]}),encoding='utf-8')
result=subprocess.run(['ngrok','config','check','--config',str(validation)],capture_output=True,text=True,cwd=root)
(out/'ngrok-validation.log').write_text(result.stdout+result.stderr,encoding='utf-8')
check(result.returncode==0,'installed ngrok accepts the local endpoint/policy configuration schema')
for mode in ['Backend','Ngrok','All']:
    result=subprocess.run(['powershell','-NoProfile','-ExecutionPolicy','Bypass','-File','scripts/Start-VnpaySandbox.ps1','-Mode',mode],capture_output=True,text=True,cwd=root)
    check(result.returncode!=0 and 'explicitly pass -ConfigurationConfirmed' in result.stderr,f'{mode} refuses startup without explicit configuration confirmation')
settings_path=out/'appsettings.Local.json'
check(subprocess.run(['git','check-ignore','--quiet','--',str(settings_path)],cwd=root).returncode==0,'Sandbox secrets file is Git-ignored')
check(subprocess.run(['git','check-ignore','--quiet','--','ProjectContext/VNPAY/Mail.md'],cwd=root).returncode==0,'merchant email is Git-ignored')
launcher=(root/'scripts/Start-VnpaySandbox.ps1').read_text(encoding='utf-8')
check('--upstream-tls-verify' in launcher and '--inspect=false' in launcher,'ngrok launch requires upstream certificate verification and disables local request inspection')
check('^BookUs_VnpaySandbox_[0-9]{8}_[0-9]{6}$' in launcher,'database guard requires the dedicated Sandbox database name')
result=subprocess.run(['powershell','-NoProfile','-ExecutionPolicy','Bypass','-File','scripts/Start-VnpaySandbox.ps1','-TargetEnvironment','Main','-Mode','Prepare'],capture_output=True,text=True,cwd=root)
check(result.returncode!=0 and 'Prepare is forbidden for BookUs_Demo' in result.stderr,'Main cannot migrate or seed through Prepare')
main_path=root/'Backend/appsettings.Local.json'
main_settings=json.loads(main_path.read_text(encoding='utf-8-sig')) if main_path.exists() else {}
if main_settings.get('Vnpay',{}).get('HashSecret'):
    result=subprocess.run(['powershell','-NoProfile','-ExecutionPolicy','Bypass','-File','scripts/Start-VnpaySandbox.ps1','-TargetEnvironment','Main','-Mode','Check'],capture_output=True,text=True,cwd=root)
    check(result.returncode==0 and 'BookUs_Demo' in result.stdout and 'https://localhost:7286/' in result.stdout and 'BookUs_VnpaySandbox_' not in result.stdout,'Main selects the group database and port7286 independently of Sandbox')
    check(main_settings['Vnpay']['HashSecret'] not in result.stdout+result.stderr,'Main configuration check does not reveal the merchant secret')
    for mode in ['Backend','Ngrok','All']:
        result=subprocess.run(['powershell','-NoProfile','-ExecutionPolicy','Bypass','-File','scripts/Start-VnpaySandbox.ps1','-TargetEnvironment','Main','-Mode',mode],capture_output=True,text=True,cwd=root)
        check(result.returncode!=0 and 'explicitly pass -ConfigurationConfirmed' in result.stderr,f'Main {mode} refuses startup without explicit configuration confirmation')
main_policy=root/'artifacts/vnpay-main/ipn-policy.json'
if main_policy.exists():
    expected=json.loads(json.dumps(policy))
    expected['on_http_request'][1]['actions'][0]['config']['headers']['host']='localhost:7286'
    check(json.loads(main_policy.read_text(encoding='utf-8-sig'))==expected,'Main policy changes only the upstream Host and preserves every Internet deny rule')
result={'checksPassed':checks,'gatewayCalled':False,'tunnelStarted':False,'cloudPolicyEnforcementVerified':False}
(out/'preparation-checks.json').write_text(json.dumps(result,indent=2),encoding='utf-8')
print('PREPARATION CHECKS PASSED:',checks)
