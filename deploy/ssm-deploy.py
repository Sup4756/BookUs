"""Send a small, non-secret release bundle through SSM; no repository token on EC2."""
import argparse,base64,io,json,re,subprocess,tarfile,time
p=argparse.ArgumentParser();p.add_argument('--region',required=True);p.add_argument('--instance',required=True);p.add_argument('--sha',required=True);p.add_argument('--prefix',required=True);a=p.parse_args()
assert re.fullmatch(r'[a-f0-9]{40}',a.sha) and re.fullmatch(r'i-[a-f0-9]+',a.instance)
assert re.fullmatch(r'ghcr.io/[a-z0-9._/-]+',a.prefix)
buffer=io.BytesIO()
with tarfile.open(fileobj=buffer,mode='w:gz') as tar:
    for name in ['docker-compose.yml','deploy/Caddyfile','deploy/deploy.sh','deploy/compose.sh','deploy/backup.sh','deploy/create-app-login.sh','deploy/restore.sql.example','deploy/validate-env.py']:
        tar.add(name,arcname=name)
encoded=base64.b64encode(buffer.getvalue()).decode();assert len(encoded)<18000,'Release command exceeds the conservative SSM bundle budget'
root='/opt/bookus';release=root+'/releases/'+a.sha
commands=['set -eu',f'install -d -m 755 {release}',f"printf '%s' '{encoded}' | base64 -d | tar -xzf - -C {release}",f'chmod 755 {release}/deploy/*.sh',f'bash {release}/deploy/deploy.sh {root} {a.sha} {a.prefix}']
def aws(*args,allow_failure=False):
    r=subprocess.run(['aws','--region',a.region,*args,'--output','json'],capture_output=True,text=True)
    if r.returncode:
        if allow_failure:return None
        raise RuntimeError('AWS command failed; verify OIDC role, instance ID and SSM access. '+r.stderr)
    return json.loads(r.stdout)
sent=aws('ssm','send-command','--instance-ids',a.instance,'--document-name','AWS-RunShellScript','--timeout-seconds','900','--parameters',json.dumps({'commands':commands}))
cid=sent['Command']['CommandId'];print('SSM command:',cid,flush=True)
for attempt in range(120):
    result=aws('ssm','get-command-invocation','--command-id',cid,'--instance-id',a.instance,allow_failure=True)
    if result and result['Status'] not in ['Pending','InProgress','Delayed']:
        print(result.get('StandardOutputContent',''));print(result.get('StandardErrorContent',''))
        if result['Status']!='Success':raise SystemExit('Deployment failed: '+result['Status'])
        break
    time.sleep(5)
else:raise SystemExit('SSM deployment timeout; check Run Command in AWS. No blind retry or database reset.')
